using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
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
                if(!Lan)throw new InvalidOperationException("Это партия на одном ПК.");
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
            if(ip.AddressFamily!=AddressFamily.InterNetwork)return false;
            var b=ip.GetAddressBytes();
            return IPAddress.IsLoopback(ip) || b[0]==10 || (b[0]==192 && b[1]==168) ||
                (b[0]==172 && b[1]>=16 && b[1]<=31) || (b[0]==169 && b[1]==254);
        }
        internal static IPAddress[] Addresses()
        {
            return NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up)
                .SelectMany(n=>n.GetIPProperties().UnicastAddresses.Select(a=>a.Address))
                .Where(a=>Local(a) && !IPAddress.IsLoopback(a)).Distinct().Concat(new[]{IPAddress.Loopback}).ToArray();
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

        internal LanHost(Session session,IPAddress address,int port)
        {
            if(address!=null && !Frames.Local(address))throw new ArgumentException("Выберите локальный IPv4-адрес.");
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
                Invites=session.Codes().Select(code=>"HO1|"+location+"|"+Frames.Pin(cert)+"|"+code).ToArray();
                var thread=new Thread(Listen) { IsBackground=true,Name="HockeyOffice LAN" };
                thread.Start();
            }
            catch { listener?.Stop();cert.Dispose();throw; }
        }

        NamedPipeServerStream NewPipe()
        {
            return new NamedPipeServerStream(pipeName,PipeDirection.InOut,12,PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,65536,65536);
        }

        Stream AcceptStream()
        {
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
            if(!Frames.Local(((IPEndPoint)client.Client.RemoteEndPoint).Address))
            { client.Close(); return null; }
            client.NoDelay=true;
            client.ReceiveTimeout=client.SendTimeout=10000;
            return client.GetStream();
        }

        void Listen()
        {
            while(!stopped)
            {
                try
                {
                    var client=AcceptStream();
                    if(client==null) continue;
                    lock(sockets)
                    {
                        if(stopped || active.Count>=10) { client.Close(); continue; }
                        active.Add(client);
                    }
                    Task.Run(()=>Serve(client));
                }
                catch(SocketException) { if(!stopped)Thread.Sleep(120); }
                catch(ObjectDisposedException) { return; }
                catch(IOException) { if(!stopped)Thread.Sleep(120); }
            }
        }

        void Serve(Stream client)
        {
            Authority auth=null;
            try
            {
                using(var ssl=new SslStream(client,false))
                {
                    ssl.AuthenticateAsServer(cert,false,SslProtocols.Tls12,false);
                    string code=Frames.Receive(ssl,96);
                    auth=session.Identify(code);
                    if(auth==null) { Frames.Send(ssl,"denied",96);return; }
                    lock(sockets)
                    {
                        Stream old;
                        if(connected.TryGetValue(auth.Slot,out old))old.Close();
                        connected[auth.Slot]=client;
                    }
                    Frames.Send(ssl,"HO1",96);
                    if(client.CanTimeout)client.ReadTimeout=120000;
                    var json=Wire.Json();
                    while(!stopped)
                    {
                        string request=Frames.Receive(ssl,8192);
                        Query query=json.Deserialize<Query>(request);
                        lock(sockets)
                        {
                            Stream current;
                            if(stopped || !connected.TryGetValue(auth.Slot,out current) || client!=current)return;
                        }
                        var answer=session.Handle(auth,query);
                        Frames.Send(ssl,json.Serialize(answer),Wire.Limit);
                    }
                }
            }
            catch(Exception e)
            {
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
            stopped=true; listener?.Stop();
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
        readonly IPAddress address;
        readonly int port;
        readonly string pin, token, pipeName;
        TcpClient client;
        NamedPipeClientStream pipe;
        SslStream stream;
        bool disposed;
        readonly object serial=new object();
        internal string LastJson { get; private set; }
        internal LanPeer(string invitation)
        {
            var fields=invitation.Trim().Split('|');
            var endpoint=fields.Length==4 ? fields[1].Split(':') : new string[0];
            Guid room;
            bool pc=endpoint.Length==2 && endpoint[0]=="pc" && Guid.TryParseExact(endpoint[1],"N",out room);
            if(endpoint.Length!=2 || fields[0]!="HO1" || fields[2].Length!=43 || fields[3].Length!=32 ||
               (!pc && (!IPAddress.TryParse(endpoint[0],out address) || !Frames.Local(address) ||
                !int.TryParse(endpoint[1],out port) || port<1 || port>65535)))
                throw new ArgumentException("Нужно полное приглашение HO1 от хоста в вашей сети.");
            if(pc)pipeName="HockeyOffice-G2-"+endpoint[1];
            pin=fields[2];token=fields[3];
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
        void Connect()
        {
            Stream channel;
            if(pipeName==null)
            {
                client=new TcpClient(AddressFamily.InterNetwork) { NoDelay=true, ReceiveTimeout=20000, SendTimeout=8000 };
                var connect=client.ConnectAsync(address,port);
                if(!((IAsyncResult)connect).AsyncWaitHandle.WaitOne(5000))throw new IOException("Хост не отвечает.");
                connect.GetAwaiter().GetResult();
                channel=client.GetStream();
            }
            else
            {
                pipe=OpenLocal();channel=pipe;
            }
            stream=new SslStream(channel,false,(s,c,chain,errors)=>c!=null && Frames.Pin(c)==pin);
            stream.AuthenticateAsClient("HockeyOffice-G2",null,SslProtocols.Tls12,false);
            Frames.Send(stream,token,96);
            if(Frames.Receive(stream,96)!="HO1")throw new UnauthorizedAccessException("Приглашение не подходит.");
        }
        internal Response Call(Query q)
        {
            lock(serial)
            {
                if(disposed)throw new ObjectDisposedException("LAN");
                try
                {
                    if(stream==null)Connect();
                    var json=Wire.Json();
                    Frames.Send(stream,json.Serialize(q),8192);
                    LastJson=Frames.Receive(stream,Wire.Limit);
                    return json.Deserialize<Response>(LastJson);
                }
                catch
                {
                    Disconnect();throw;
                }
            }
        }
        internal void Disconnect()
        {
            lock(serial)
            {
                client?.Close();pipe?.Dispose();pipe=null;client=null;stream=null;
            }
        }
        public void Dispose() { lock(serial){disposed=true;Disconnect();} }
    }
}
