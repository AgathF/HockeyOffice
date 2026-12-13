using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using HockeyOffice;

namespace HockeyOffice
{
    internal sealed partial class LanPeer
    {
        internal void WrongVersion(string marker="HO21.0")
        {
            using(var channel=OpenLocal())
            using(var secure=new SslStream(channel,false,(s,c,h,e)=>c!=null && Frames.Pin(c)==pin))
            {
                secure.AuthenticateAsClient("HockeyOffice-G2",null,SslProtocols.Tls12,false);
                Frames.Send(secure,marker,96);
                if(Frames.Receive(secure,96)!="version")throw new Exception("old entry version");
            }
        }
        internal void RejectedFrame(string json)
        {
            if(stream==null)Connect();
            if(json==null)stream.Write(BitConverter.GetBytes(IPAddress.HostToNetworkOrder(8193)),0,4);
            else Frames.Send(stream,json,8192);
            try {Frames.Receive(stream,Wire.Limit);}
            catch(IOException) {Disconnect();return;}
            throw new Exception("invalid frame accepted");
        }
    }
}

internal static class IpGuardChecks
{
    static void Check(bool ok,string test){if(!ok)throw new Exception(test);}
    static void Fail<T>(Action action,string test) where T:Exception
    {
        try{action();}catch(T){return;}throw new Exception(test);
    }
    static string Fresh(){return Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");}
    static Query Sync(){return new Query {Kind="sync"};}
    static Query Join(){return new Query {Kind="join",Name="GuestOne",Club=1};}
    static string Connect(IpTicket ticket)
    {
        using(var peer=new LanPeer(null,0,ticket))
        {
            try {peer.Call(Sync());return "ok";}
            catch(IpErrors e){return e.Code;}
        }
    }
    static IpTicket Back(IpTicket t){return GuestKeys.Load().First(x=>x.Room==t.Room && x.Slot==t.Slot);}
    static void CheckCredentials()
    {
        string path=Fresh(),other=Fresh();
        IpTicket ticket,ret;
        using(var room=IpChecks.Create(path,3))
        {
            using(var h=new LanHost(room,null,0,true))
            {
                var old=h.Issue(1);
                h.RemoveAccess(1,false);
                Check(Connect(old)=="denied","revoked");
                var exp=h.Issue(1);
                room.Model.Room.Direct[0].ExpiresUtc=DateTime.UtcNow.AddSeconds(-1).Ticks;
                Check(Connect(exp)=="expired","expired");
                ticket=h.Issue(1);
                using(var guest=new LanPeer(null,0,ticket)) {guest.WrongVersion();guest.WrongVersion("HO21.1.2.2.2");}
                Check(Connect(new IpTicket(ticket.Room,2,ticket.Pin,ticket.Secret,false))=="denied","other slot");
                string result;
                var wrongRoom=new IpTicket(Wire.NewId(),1,ticket.Pin,ticket.Secret,false);
                Check(room.Admit(wrongRoom.Proof(ticket),out result)==null && result=="denied","other room");
                Check(room.Admit(ticket.Proof(null),out result)==null,"no return key");
                var race=new[]{Task.Run(()=>Connect(ticket)),Task.Run(()=>Connect(ticket))};
                Task.WaitAll(race);
                Check(race.Count(t=>t.Result=="ok")==1 && race.Count(t=>t.Result=="denied")==1,"one redemption");
                ret=Back(ticket);
                Check(!Encoding.UTF8.GetString(File.ReadAllBytes(ret.LocalFile)).Contains(ret.Secret),"plaintext guest key");
                Fail<InvalidOperationException>(()=>h.RemoveAccess(1,false),"racing revoke");
                using(var peer=new LanPeer(null,0,ret))
                {
                    var r=peer.Call(Join());
                    Check(r.View.Club==1 && IpAudit.Public(r.View.League)==LanSeries.Public(r.View),"audit identity");
                    foreach(var secret in new[]{ticket.Secret,ret.Secret,room.Model.Room.Certificate,room.Model.Room.Key,
                        room.Model.Room.Direct[0].ReturnHash,room.Model.Room.Members[0].Credential})
                        Check(!peer.LastJson.Contains(secret),"private bytes in projection");
                    h.RemoveAccess(1,true);
                    Fail<IpErrors>(()=>peer.Call(Sync()),"live connection after kick");
                    Check(Connect(ret)=="denied","kicked key");
                }
                var replacement=h.Issue(1);
                using(var peer=new LanPeer(null,0,replacement))
                {
                    Check(peer.Call(Sync()).View.Club==1,"recovery without changing club");
                    ret=Back(replacement);
                }
                h.Issue(2);
                Session.CopyBackup(path+".bak",other);
            }
            using(var fork=Session.Load(other))
            using(var server=new LanHost(fork,null,0,true))
            {
                Check(server.Fingerprint!=ticket.Pin && fork.Model.Room.Id!=ticket.Room && !fork.MayReturn(1),"backup identity");
                Check(!fork.Pending(2),"backup ticket");
            }
            using(var h=new LanHost(room,null,0,true))
            {
                Check(Connect(ret)=="ok","pause and reopen");
                h.RemoveAccess(1,true);
            }
        }
        using(var room=Session.Load(path))
        {
            using(var h=new LanHost(room,null,0,true))Check(Connect(ret)=="denied","persistent exclusion");
            room.EndInternet();
        }
        using(var room=Session.Load(path))
        {
            Check(room.Closed && room.Model.Room.Certificate==null && room.Model.Room.Key==null,"persistent close");
            Check(room.Model.Room.Direct.All(s=>s.InviteHash==null && s.ReturnHash==null),"credential wipe");
            Fail<InvalidOperationException>(()=>{using(var h=new LanHost(room,null,0,true)){}}, "reopen closed");
            Fail<InvalidOperationException>(()=>{using(var h=new LanHost(room,null,0)){}}, "LAN downgrade");
            Fail<IOException>(()=>room.Handle(room.Enter(0,"6100"),Sync()),"mutate closed");
        }
        Console.WriteLine("PASS revoke / expiry / version / wrong room and slot / simultaneous redemption / protected return key / disconnect and exclude / reissue / isolated backup / restart / final close");
    }
    static void FramesAndLimits()
    {
        var limits=new IpLimits();
        Check(Enumerable.Range(0,12).All(i=>limits.Accept("A")) && !limits.Accept("A") && limits.Accept("B"),"connect rate");
        Check(Enumerable.Range(0,35).All(i=>limits.Accept(i.ToString())) && !limits.Accept("Z"),"global rate");
        Check(Enumerable.Range(0,60).All(i=>limits.Request(1)) && !limits.Request(1) && limits.Request(2),"per-seat rate");
        using(var room=IpChecks.Create(Fresh()))
        using(var host=new LanHost(room,null,0,true))
        {
            var ticket=host.Issue(1);
            using(var peer=new LanPeer(null,0,ticket))
            {
                var r=peer.Call(Join());
                Check(r.View!=null,"joined for frame validation");
                long before=r.View.League.Version;
                peer.RejectedFrame(null);
                peer.RejectedFrame("{\"Protocol\":3,\"Kind\":\"sync\",\"Authority\":0}");
                peer.RejectedFrame("{\"Protocol\":3,\"Kind\":\"sync\",\"Kind\":\"act\"}");
                peer.RejectedFrame("{\"Protocol\":3,\"Kind\":\"act\",\"Command\":{\"Kind\":\"kick\"}}");
                peer.RejectedFrame("{\"Kind\":\"sync\"}");
                peer.RejectedFrame("{\"Protocol\":3,\"Kind\":\"sync\",\"After\":\"0\"}");
                peer.RejectedFrame("{\"Protocol\":3,\"Kind\":\"sync\",\"After\":-1}");
                Check(peer.Call(Sync()).View.League.Version==before,"no side effects");
                bool limited=false;
                for(int i=0;i<65 && !limited;i++)
                {
                    var q=Sync();q.Version=before;q.After=r.View.Total;
                    var reply=peer.Call(q);
                    limited=!reply.Result.Ok && reply.Result.Text==IpErrors.Refused("busy").Message;
                }
                Check(limited,"request limiter in transport");
            }
        }
        Console.WriteLine("PASS malformed frames fail closed / size / type / duplicate / missing version / manager forgery / connection and request rates");
    }
    static void LostReply()
    {
        using(var room=IpChecks.Create(Fresh()))
        using(var h=new LanHost(room,null,0,true))
        {
            var invite=h.Issue(1);
            var ret=new IpTicket(invite.Room,1,invite.Pin,Wire.Token(),true);
            string result;
            var first=room.Admit(invite.Proof(ret),out result);
            Check(first!=null && result=="ok","exchange");
            var second=room.Admit(ret.Proof(null),out result);
            Check(second!=null && !room.Handle(first,Join()).Result.Ok,"stale connection cannot join");
            room.Left(first);
            Check(room.Handle(second,Join()).View.Club==1,"pre-join recovery");
            var r=room.Handle(second,Sync());
            var ready=Order.Make(r.View,"ready");
            Check(room.Handle(second,new Query{Kind="act",Command=ready}).Result.Ok,"ready before kick");
            h.RemoveAccess(1,true);
            Check(!room.Roster().Single(x=>x.Slot==1).Ready && !room.Handle(second,Sync()).Result.Ok,"revoke authority and readiness");
        }
        Console.WriteLine("PASS loss before club selection / superseded authority / readiness cleared on exclusion");
    }
    public static void Main()
    {
        CheckCredentials();
        FramesAndLimits();
        LostReply();
    }
}
