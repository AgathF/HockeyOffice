using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HockeyOffice
{
    internal sealed partial class Session
    {
        internal X509Certificate2 ServerIdentity()
        {
            lock(gate)
            {
                if(!Lan || Closed)throw new InvalidOperationException("Это партия на одном ПК.");
                if(Data.Certificate==null)
                {
                    using(var rsa=new RSACng(2048))
                    {
                        var request=new CertificateRequest("CN=HockeyOffice-G2",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
                        using(var cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddYears(10)))
                            Data.Certificate=Convert.ToBase64String(cert.Export(X509ContentType.Pfx,Data.Key));
                    }
                    Persist();
                }
                return new X509Certificate2(Convert.FromBase64String(Data.Certificate),Data.Key,X509KeyStorageFlags.UserKeySet);
            }
        }
        internal string[] Codes()
        {
            lock(gate)return Data.Invitations.ToArray();
        }
    }

    internal static class Frames
    {
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        internal static void Send(Stream stream,string json,int max)
        {
            byte[] data=Utf8.GetBytes(json);
            if(data.Length==0 || data.Length>max)throw new InvalidDataException("Слишком большое сообщение.");
            byte[] prefix=BitConverter.GetBytes(IPAddress.HostToNetworkOrder(data.Length));
            stream.Write(prefix,0,4);stream.Write(data,0,data.Length);stream.Flush();
        }
        static byte[] Read(Stream stream,int length)
        {
            byte[] b=new byte[length];
            for(int n=0;n<length;)
            {
                int count=stream.Read(b,n,length-n);
                if(count==0)throw new EndOfStreamException("Хост отключился.");
                n+=count;
            }
            return b;
        }
        internal static string Receive(Stream stream,int max)
        {
            int length=IPAddress.NetworkToHostOrder(BitConverter.ToInt32(Read(stream,4),0));
            if(length<1 || length>max)throw new InvalidDataException("Неверная длина сообщения.");
            return Utf8.GetString(Read(stream,length));
        }
        internal static bool Local(IPAddress ip)
        {
            if(ip==null || ip.AddressFamily!=AddressFamily.InterNetwork)return false;
            var b=ip.GetAddressBytes();
            return IPAddress.IsLoopback(ip) || b[0]==10 || (b[0]==192 && b[1]==168) ||
                (b[0]==172 && b[1]>=16 && b[1]<=31) || (b[0]==169 && b[1]==254);
        }
        internal static IPAddress[] Addresses()
        {
            return LanRoutes.Windows.List().Where(a=>a.Ip!=null).Select(a=>a.Ip).Distinct().ToArray();
        }
        internal static string Pin(X509Certificate certificate)
        {
            using(var h=SHA256.Create())
                return Convert.ToBase64String(h.ComputeHash(certificate.GetRawCertData())).TrimEnd('=').Replace('+','-').Replace('/','_');
        }
    }

    internal sealed class LanHost : IDisposable
    {
        readonly Session session;
        readonly IpLimits limits=new IpLimits();
        readonly TcpListener listener;
        readonly X509Certificate2 cert;
        readonly object sockets=new object();
        readonly HashSet<Stream> active=new HashSet<Stream>();
        readonly string pipeName;
        NamedPipeServerStream awaiting;
        readonly Dictionary<int,Stream> connected=new Dictionary<int,Stream>();
        volatile bool stopped;
        internal readonly string[] Invites;
        internal readonly IPEndPoint Endpoint;

        readonly LanAdapter binding;
        internal LanHost(Session session,IPAddress address,int port,bool direct=false,LanAdapter selected=null)
        {
            if(direct!=session.Direct)throw new InvalidOperationException("Режим подключения не соответствует партии.");
            if(direct && address!=null) IpErrors.Address(address.ToString(),port==0?1:port);
            if(!direct)
            {
                binding=selected==null?LanRoutes.Windows.Host(address):LanRoutes.Windows.Check(selected);
                if(!Equals(binding.Ip,address))throw new LanFault("changed");
            }
            this.session=session;
            cert=session.ServerIdentity();
            if(address!=null) listener=new TcpListener(address,port);
            try
            {
                string location;
                if(listener!=null)
                {
                    listener.ExclusiveAddressUse=true;
                    listener.Start(8);
                    Endpoint=(IPEndPoint)listener.LocalEndpoint;
                    location=Endpoint.ToString();
                }
                else
                {
                    pipeName="HockeyOffice-G2-"+session.Model.Room.Id;
                    location="pc:"+session.Model.Room.Id;
                    awaiting=NewPipe();
                }
                Invites=direct ? new string[0] : session.Codes().Select(code=>LanInvite.Encode(location,Frames.Pin(cert),code)).ToArray();
                var thread=new Thread(Listen) { IsBackground=true,Name="HockeyOffice LAN" };
                thread.Start();
                IpAudit.Record(IpEvent.Open,true,listener==null);
            }
            catch { listener?.Stop();cert.Dispose();throw; }
        }

        internal string Fingerprint { get {return Frames.Pin(cert);} }
        internal IpTicket Issue(int slot)
        {
            if(stopped)throw new InvalidOperationException("Приём закрыт.");
            var ticket=session.Issue(slot,Fingerprint);
            IpAudit.Record(IpEvent.Invite,true,listener==null,slot);
            return ticket;
        }

        internal void RemoveAccess(int slot,bool exclude)
        {
            lock(sockets)
            {
                session.RemoveAccess(slot,exclude);
                IpAudit.Record(exclude?IpEvent.Exclude:IpEvent.Revoke,true,listener==null,slot);
                Stream client;
                if(connected.TryGetValue(slot,out client))
                {
                    connected.Remove(slot);
                    client.Close();
                }
            }
        }

        NamedPipeServerStream NewPipe()
        {
            return new NamedPipeServerStream(pipeName,PipeDirection.InOut,12,PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,65536,65536);
        }

        Stream AcceptStream(out IPAddress source)
        {
            source=null;
            if(listener==null)
            {
                var ready=awaiting;
                ready.WaitForConnection();
                lock(sockets)
                {
                    if(stopped) { ready.Dispose();throw new ObjectDisposedException("LAN"); }
                    awaiting=NewPipe();
                }
                return ready;
            }
            var client=listener.AcceptTcpClient();
            try
            {
                source=((IPEndPoint)client.Client.RemoteEndPoint).Address;
                if(!session.Direct)
                {
                    var local=(IPEndPoint)client.Client.LocalEndPoint;
                    if(!Endpoint.Equals(local))throw new LanFault("changed");
                    LanRoutes.Windows.To(source,binding,local.Address);
                }
                if((session.Direct || binding.Virtual) && !limits.Accept(source.ToString()))
                {client.Close();return null;}
                client.NoDelay=true;
                client.ReceiveTimeout=client.SendTimeout=10000;
                return client.GetStream();
            }
            catch {client.Close();throw;}
        }

        void Listen()
        {
            while(!stopped)
            {
                try
                {
                    IPAddress source;
                    var client=AcceptStream(out source);
                    if(client==null) continue;
                    lock(sockets)
                    {
                        if(stopped || active.Count>=10) { client.Close(); continue; }
                        active.Add(client);
                    }
                    Task.Run(()=>Serve(client,source));
                }
                catch(SocketException) { if(!stopped)Thread.Sleep(120); }
                catch(ObjectDisposedException) { return; }
                catch(IOException) { if(!stopped)Thread.Sleep(120); }
            }
        }

        void CheckRoute(IPAddress source)
        {
            if(source!=null && !session.Direct && !binding.LocalPC)
                LanRoutes.Windows.To(source,binding,Endpoint.Address);
        }
        void Serve(Stream client,IPAddress source)
        {
            Authority auth=null;
            try
            {
                using(var ssl=new SslStream(client,false))
                {
                    using(var timeout=new Timer(_=>{try{client.Close();}catch(IOException){}},null,15000,Timeout.Infinite))
                    {
                        ssl.AuthenticateAsServer(cert,false,SslProtocols.Tls12,false);
                        string code=Frames.Receive(ssl,96);
                        string result="HO2";
                        if(session.Direct)
                        {
                            if(listener==null && !limits.Accept("local")){Frames.Send(ssl,"busy",96);return;}
                            if(code!=IpTicket.Hello){Frames.Send(ssl,"version",96);return;}
                            Frames.Send(ssl,IpTicket.Hello+"|"+session.Model.Room.Id,96);
                            code=Frames.Receive(ssl,128);
                        }
                        else
                        {
                            if(code!=Wire.LanHello){Frames.Send(ssl,"version",96);return;}
                            Frames.Send(ssl,Wire.LanHello,96);
                            code=Frames.Receive(ssl,96);
                        }
                        CheckRoute(source);
                        lock(sockets)
                        {
                            if(stopped)return;
                            auth=session.Direct ? session.Admit(code,out result) : session.Identify(code);
                            if(auth==null && !session.Direct)result="denied";
                            if(auth!=null)
                            {
                                Stream old;
                                if(connected.TryGetValue(auth.Slot,out old))old.Close();
                                connected[auth.Slot]=client;
                            }
                        }
                        IpAudit.Record(auth==null?IpAudit.Failure(result):IpEvent.Accepted,true,listener==null,auth?.Slot??0);
                        Frames.Send(ssl,result,96);
                        if(auth==null)return;
                    }
                    if(client.CanTimeout)client.ReadTimeout=120000;
                    var json=Wire.Json();
                    while(!stopped)
                    {
                        string request=Frames.Receive(ssl,8192);
                        CheckRoute(source);
                        if((session.Direct || binding.Virtual) && !limits.Request(auth.Slot))
                        {
                            IpAudit.Record(IpEvent.Busy,true,listener==null,auth.Slot);
                            Frames.Send(ssl,json.Serialize(new Response {Result=Answer.No(IpErrors.Refused("busy").Message)}),Wire.Limit);
                            return;
                        }
                        Query query=session.Direct?IpQuery.Parse(json,request):json.Deserialize<Query>(request);
                        lock(sockets)
                        {
                            Stream current;
                            if(stopped || !connected.TryGetValue(auth.Slot,out current) || client!=current)return;
                        }
                        var answer=session.Handle(auth,query);
                        IpAudit.Record(IpEvent.State,true,listener==null,auth.Slot,answer.View);
                        Frames.Send(ssl,json.Serialize(answer),Wire.Limit);
                    }
                }
            }
            catch(Exception e)
            {
                if(auth!=null)IpAudit.Record(e is InvalidDataException?IpEvent.Invalid:IpEvent.Disconnected,true,listener==null,auth.Slot);
                // A failed peer cannot end the accept loop. No private payloads in diagnostics.
                System.Diagnostics.Trace.WriteLine("G2 connection closed: "+e.GetType().Name);
            }
            finally
            {
                lock(sockets)
                {
                    Stream current;
                    if(auth!=null && connected.TryGetValue(auth.Slot,out current) && current==client)
                    {
                        connected.Remove(auth.Slot);session.Left(auth);
                    }
                    active.Remove(client);Monitor.PulseAll(sockets);
                }
                client.Close();
            }
        }
        public void Dispose()
        {
            if(stopped)return;
            stopped=true; listener?.Stop();
            IpAudit.Record(IpEvent.Stop,true,listener==null);
            lock(sockets)
            {
                awaiting?.Dispose();
                foreach(var c in active)c.Close();
                while(active.Count>0)Monitor.Wait(sockets,500);
            }
            cert.Dispose();
        }
    }

    internal sealed partial class LanPeer : IDisposable
    {
        IPAddress address;
        int port;
        readonly string pin, token, pipeName;
        LanAdapter selected;
        internal LanAdapter Binding {get {return selected;}}
        TcpClient client;
        NamedPipeClientStream pipe;
        SslStream stream;
        bool disposed;
        readonly object serial=new object();
        internal string LastJson { get; private set; }
        internal LanPeer(string invitation):this(new LanInvite(invitation)){}
        internal LanPeer(LanInvite invitation,LanAdapter confirmed=null)
        {
            selected=confirmed??invitation.Resolve(LanRoutes.Windows);
            address=invitation.Address;port=invitation.Port;
            if(invitation.PipeRoom!=null)pipeName="HockeyOffice-G2-"+invitation.PipeRoom;
            pin=invitation.Pin;token=invitation.Token;
        }
        // Called only after the user confirms the displayed path. The next
        // Call still verifies routing, TLS, the fingerprint and the protocol.
        internal void Rebind(LanInvite next,LanAdapter confirmed,LanRoutes routes)
        {
            lock(serial)
            {
                if(disposed || IsInternet || pipeName!=null)throw new LanFault("seat");
                next.CheckReturn(pin,token);
                if(confirmed==null)throw new LanFault("select");
                var current=routes.To(next.Address,confirmed,confirmed.Ip);
                Disconnect();
                selected=current;address=next.Address;port=next.Port;
            }
        }
        IpTicket ticket;
        internal bool IsInternet { get {return ticket!=null;} }
        internal LanPeer(IPAddress ip,int port,IpTicket ticket)
        {
            if(ip!=null)address=IpErrors.Address(ip.ToString(),port);
            else pipeName="HockeyOffice-G2-"+ticket.Room;
            this.port=port;this.ticket=ticket;pin=ticket.Pin;
        }
        void AuthenticateIp()
        {
            Frames.Send(stream,IpTicket.Hello,96);
            var hello=Frames.Receive(stream,96).Split('|');
            if(hello.Length==1 && hello[0]=="busy")throw IpErrors.Refused("busy");
            if(hello.Length!=2 || hello[0]!=IpTicket.Hello)throw IpErrors.Refused("version");
            if(hello[1]!=ticket.Room)throw IpErrors.Refused("denied");
            IpTicket next=null;
            string saved=null;
            if(!ticket.Returning)
            {
                next=new IpTicket(ticket.Room,ticket.Slot,pin,Wire.Token(),true);
                try { saved=GuestKeys.Save(next); }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is CryptographicException)
                {throw IpErrors.Refused("key");}
            }
            // If the ACK is lost the guest still holds the pre-saved return key.
            Frames.Send(stream,ticket.Proof(next),128);
            string result=Frames.Receive(stream,96);
            if(result!="ok")
            {
                if(saved!=null)File.Delete(saved);
                throw IpErrors.Refused(result);
            }
            IpAudit.Record(ticket.Returning?IpEvent.Return:IpEvent.Accepted,false,pipeName!=null,ticket.Slot);
            if(next!=null)ticket=next;
        }

        // Framework 4.8 Connect waits for availability before opening. Open the
        // local pipe directly, and retry ERROR_PIPE_BUSY / FILE_NOT_FOUND only.
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafePipeHandle CreateFile(string name,uint access,uint share,IntPtr security,int mode,int flags,IntPtr template);
        NamedPipeClientStream OpenLocal()
        {
            for(int i=0;i<50;i++)
            {
                const int IdentificationOnly=0x100000 | 0x10000;
                var h=CreateFile(@"\\.\pipe\"+pipeName,0xC0000000,0,IntPtr.Zero,3,IdentificationOnly,IntPtr.Zero);
                if(!h.IsInvalid)return new NamedPipeClientStream(PipeDirection.InOut,false,true,h);
                int error=Marshal.GetLastWin32Error();
                h.Dispose();
                if(error!=231 && error!=2) throw new IOException("Канал Windows недоступен. Код "+error);
                Thread.Sleep(60);
            }
            throw new IOException("Хост на этом ПК не запущен.");
        }
        void VerifyPath()
        {
            if(ticket==null && address!=null)
                LanRoutes.Windows.To(address,selected,client==null?null:((IPEndPoint)client.Client.LocalEndPoint).Address);
        }

        // Explicit diagnostic only. The caller never sends the seat token or
        // any query, so this cannot occupy a slot or kick an active manager.
        internal void Probe()
        {
            if(IsInternet || pipeName!=null)throw new InvalidOperationException();
            try {Connect(true);} finally {Disconnect();}
        }
        void Connect(bool probe=false)
        {
            Stream channel;
            if(pipeName==null)
            {
                VerifyPath();
                client=new TcpClient(AddressFamily.InterNetwork) { NoDelay=true, ReceiveTimeout=probe?5000:20000, SendTimeout=8000 };
                if(ticket==null)client.Client.Bind(new IPEndPoint(selected.Ip,0));
                var connect=client.ConnectAsync(address,port);
                using(var wait=((IAsyncResult)connect).AsyncWaitHandle)
                    if(!wait.WaitOne(5000))throw new TimeoutException("Хост не отвечает.");
                connect.GetAwaiter().GetResult();
                VerifyPath();
                channel=client.GetStream();
            }
            else
            {
                pipe=OpenLocal();channel=pipe;
            }
            bool mismatch=false;
            stream=new SslStream(channel,false,(s,c,chain,errors)=>{
                mismatch=c==null || Frames.Pin(c)!=pin;
                return !mismatch;
            });
            try {stream.AuthenticateAsClient("HockeyOffice-G2",null,SslProtocols.Tls12,false);}
            catch(AuthenticationException) when(ticket!=null && mismatch) {throw IpErrors.Refused("pin");}
            if(ticket!=null){AuthenticateIp();return;}
            Frames.Send(stream,Wire.LanHello,96);
            if(Frames.Receive(stream,96)!=Wire.LanHello)throw IpErrors.Refused("version");
            if(probe)return;
            VerifyPath();
            Frames.Send(stream,token,96);
            var answer=Frames.Receive(stream,96);
            if(answer!="HO2")throw new LanRefusal(answer=="full"?"full":"denied");
        }
        internal Response Call(Query q)
        {
            lock(serial)
            {
                if(disposed)throw new ObjectDisposedException("LAN");
                try
                {
                    if(stream==null)Connect();
                    else VerifyPath();
                    var json=Wire.Json();
                    Frames.Send(stream,json.Serialize(q),8192);
                    LastJson=Frames.Receive(stream,Wire.Limit);
                    var result=json.Deserialize<Response>(LastJson);
                    if(result==null || result.Protocol!=Wire.Protocol)throw IpErrors.Refused("version");
                    if(result.View!=null)
                    {
                        var league=result.View.League;
                        if(league==null || league.Schema!=Wire.Fields || league.Policy!=Wire.Visibility ||
                            (ticket!=null && league.Room!=ticket.Room))throw IpErrors.Refused("version");
                        var seat=league.Seats.SingleOrDefault(x=>x.Club==result.View.Club);
                        if(seat==null || (ticket!=null && seat.Slot!=ticket.Slot))throw IpErrors.Refused("version");
                        IpAudit.Record(IpEvent.State,false,pipeName!=null,seat.Slot,result.View);
                    }
                    return result;
                }
                catch(Exception error)
                {
                    Disconnect();
                    if(ticket!=null)
                    {
                        var mapped=IpErrors.Map(error);
                        IpAudit.Record(IpAudit.Failure(mapped.Code),false,pipeName!=null,ticket.Slot);
                        throw mapped;
                    }
                    throw;
                }
            }
        }
        internal void Disconnect()
        {
            lock(serial)
            {
                client?.Close();pipe?.Dispose();
                try {stream?.Dispose();} catch(IOException) {}
                pipe=null;client=null;stream=null;
            }
        }
        public void Dispose() { lock(serial){disposed=true;Disconnect();} }
    }
}
