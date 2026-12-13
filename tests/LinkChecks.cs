using System;
using System.IO;
using System.Linq;
using System.Net;
using HockeyOffice;

internal static class LinkChecks
{
    static void Check(bool success,string what) { CoopChecks.Check(success,what); }
    public static void Main(string[] args)
    {
        var address=args.Length>0 && args[0]=="tcp" ? IPAddress.Loopback : null;
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");
        string invite;
        using(var s=Session.Create(path,2,true,CoopChecks.People(1),42191))
        using(var host=new LanHost(s,address,0))
        {
            invite=host.Invites[0];
            Console.WriteLine((address==null?"Named pipe. PID ":"TCP loopback. PID ")+System.Diagnostics.Process.GetCurrentProcess().Id);
            using(var peer=new LanPeer(invite))
            {
                var r=peer.Call(new Query{Kind="sync"});
                Check(!peer.Call(new Query{Kind="join",Name="Old",Club=1,Protocol=2}).Result.Ok,"reject 0.41.5 before join");
                Check(r.Lobby.Length==1 && r.View==null,"join scope");
                var reject=peer.Call(new Query{Kind="join",Name="Guest",Club=0});
                Check(!reject.Result.Ok && reject.View==null,"occupied");
                var joined=peer.Call(new Query{Kind="join",Name="Guest",Club=1});
                Check(joined.View.Club==1,"seat");
                Console.WriteLine("TLS join OK "+peer.LastJson.Length+" chars");
                var q=new Query{Kind="sync",Version=joined.View.League.Version,After=joined.View.Total};
                Check(peer.Call(q).View==null,"idle");
                Console.WriteLine("idle "+peer.LastJson.Length+" chars");
                Check(!peer.Call(new Query{Kind="sync",Protocol=1}).Result.Ok,"bad protocol");
                string bad=invite.Substring(0,invite.Length-1)+(invite.Last()=='a'?"b":"a");
                bool denied=false;
                try { using(var other=new LanPeer(bad))other.Call(q); }
                catch(UnauthorizedAccessException){denied=true;}
                Check(denied,"token");
                bool failed=false;
                string[] fields=invite.Split('|');fields[2]=new string('a',43);
                try { using(var other=new LanPeer(string.Join("|",fields)))other.Call(q); }
                catch(System.Security.Authentication.AuthenticationException){failed=true;}
                Check(failed,"certificate pin");
            }
        }
        using(var s=Session.Load(path))
        using(var host=new LanHost(s,address,0))
        {
            Check(host.Invites[0].Split('|').Skip(2).SequenceEqual(invite.Split('|').Skip(2)),"changed credentials");
            using(var guest=new LanPeer(host.Invites[0]))
                Check(guest.Call(new Query{Kind="sync"}).View.Club==1,"guest after restart");
            Console.WriteLine("PASS TLS host identity, token, club, version, reconnect");
        }
    }
}
