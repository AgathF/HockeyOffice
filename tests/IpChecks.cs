using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using HockeyOffice;

internal static class IpChecks
{
    static void Check(bool ok,string detail) { if(!ok)throw new Exception(detail); }
    static void Refusal(string expected,Action action)
    {
        try {action();}
        catch(IpErrors e) { Check(e.Code==expected,"instead of "+expected+" got "+e.Code);return; }
        throw new Exception("missing refusal "+expected);
    }
    static Query Sync() {return new Query {Kind="sync"};}
    static void Deny(string code,IpTicket key)
    {
        using(var peer=new LanPeer(null,0,key))Refusal(code,()=>peer.Call(Sync()));
    }
    internal static Session Create(string path,int n=2)
    {
        return Session.Create(path,n,true,CoopChecks.People(1),42191,true);
    }
    public static void Main()
    {
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");
        IpTicket ticket,back;
        using(var s=Create(path))
        using(var server=new LanHost(s,null,0,true))
        {
            ticket=server.Issue(1);
            Check(s.Identify(ticket.Secret)==null && server.Invites.Length==0,"legacy bypass");
            Check(IpTicket.Parse(ticket.Encode()).Slot==1,"ticket");
            Refusal("address",()=>IpErrors.Address("127.1",41532));
            Refusal("address",()=>IpErrors.Address("0.0.0.0",41532));
            Refusal("address",()=>IpErrors.Address("127.0.0.1",65536));
            Refusal("version",()=>IpTicket.Parse(ticket.Encode().Replace(IpTicket.Hello,"HO2")));
            Refusal("timeout",()=>{throw IpErrors.Map(new TimeoutException());});
            Deny("pin",new IpTicket(ticket.Room,1,new string('X',43),ticket.Secret,false));
            Deny("denied",new IpTicket(ticket.Room,1,ticket.Pin,Wire.Token(),false));
            using(var peer=new LanPeer(null,0,ticket))
            {
                Check(peer.Call(Sync()).Lobby.Length==1,"lobby");
                var occupied=peer.Call(new Query {Kind="join",Name="Guest",Club=0});
                Check(occupied.Lobby!=null && !occupied.Result.Ok && occupied.Result.Text.Contains("занят"),"occupied");
                var r=peer.Call(new Query {Kind="join",Name="Guest",Club=1});
                Check(r.View.Club==1 && r.View.League.Seats.Length==2,"joined");
                Check(!peer.Call(new Query {Kind="join",Name="Guest",Club=2}).Result.Ok,"switch");
                peer.Disconnect();
                Check(peer.Call(Sync()).View.Club==1,"reconnect");
                back=GuestKeys.Load().First(t=>t.Room==ticket.Room);
                Check(back.Secret!=ticket.Secret && back.Returning,"separate key");
                Deny("denied",ticket);
                Check(peer.Call(Sync()).View.Club==1,"rejected reuse kept current user");
            }
        }
        using(var s=Session.Load(path))
        using(var host=new LanHost(s,null,0,true))
        using(var peer=new LanPeer(null,0,back))
        {
            Check(host.Fingerprint==ticket.Pin && peer.Call(Sync()).View.Club==1,"restart");
            Check(!s.Model.Room.Invitations.Any(),"no LAN keys");
            var now=peer.Call(Sync()).View;
            var ready=Order.Make(now,"ready");
            Check(peer.Call(new Query {Kind="act",Command=ready}).Result.Ok,"ready");
            var owner=s.Enter(0,"6100");
            CoopChecks.Send(s,owner,CoopChecks.Act(s,owner,"ready"));
            var next=peer.Call(Sync()).View;
            Check(next.League.Day==1 && next.League.Seats.All(seat=>!seat.Ready) &&
                IpAudit.Public(next.League)==LanSeries.Public(CoopChecks.See(s,owner)),"host and guest after day");
        }
        Console.WriteLine("PASS IP entry via Windows pipes + TLS: version, pin, invalid, occupied, join, distinct return, replay denied, restart");
    }
}
