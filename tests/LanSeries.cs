// Driver -> child standard streams carry test instructions and observations only.
// Guests negotiate and play exclusively via the same LanPeer, TLS and host as WinForms.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HockeyOffice;

namespace HockeyOffice
{
    internal sealed partial class LanPeer
    {
        internal void SendWithoutReading(Query q)
        {
            if(stream==null)Connect();
            Frames.Send(stream,Wire.Json().Serialize(q),8192);
            Disconnect();
        }
    }
}

internal static class LanSeries
{
    static string Encode(string s) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(s)); }
    static string Decode(string s) { return Encoding.UTF8.GetString(Convert.FromBase64String(s)); }
    static void Say(string s) { Console.WriteLine(Encode(s));Console.Out.Flush(); }
    static void Check(bool yes,string message) { if(!yes)throw new InvalidOperationException(message); }
    // The parent's redirected stdin writer can prefix the very first Base64
    // line with a UTF-8 BOM. Detect it at the stream boundary, before decoding.
    static StreamReader Reader(Stream s) { return new StreamReader(s,new UTF8Encoding(false,true),true); }
    static readonly Lazy<StreamReader> Input=new Lazy<StreamReader>(()=>Reader(Console.OpenStandardInput()));
    static void CheckInput()
    {
        foreach(bool bom in new[]{false,true})
        {
            var enc=new UTF8Encoding(bom,true);
            var data=enc.GetPreamble().Concat(enc.GetBytes(Encode("проверка")+"\r\n"+Encode("next")+"\n")).ToArray();
            using(var input=Reader(new MemoryStream(data)))
                Check(Decode(input.ReadLine())=="проверка" && Decode(input.ReadLine())=="next","UTF-8 control input");
        }
        Console.WriteLine("PASS child input with and without BOM");
    }
    static string Receive() { var line=Input.Value.ReadLine();return line==null?"quit":Decode(line); }
    static string Json(object o) {return Wire.Json().Serialize(o);}
    static void Child(string role)
    {
        string config=Receive();
        if(role=="host")
        {
            var args=config.Split('|');
            string save=args[0];
            bool ip=args.Length>4 && args[4]=="IP";
            bool resumed=File.Exists(save);
            var owner=new Registration { Name="Owner",Club=args.Length>5?1:2,Pin="TEST-G2" };
            using(var s=resumed?Session.Load(save):Session.Create(save,int.Parse(args[1]),true,new[]{owner},42191,ip))
            using(var h=new LanHost(s,args[2]=="pipe"?null:IPAddress.Parse(args[2]),int.Parse(args[3]),ip))
            {
                var a=s.Enter(0,owner.Pin);
                if(s.Model.Day==0)
                {
                    var sample=s.Model.Players.First(x=>x.Team==1 && x.Position=="Нападающий" && !x.InSystem && !x.Retired && !x.Relief);
                    sample.Profile31.Map="3120??";
                    sample.Profile31.Shoots="R";
                }
                if(ip)
                {
                    string location=h.Endpoint==null ? "pc:"+s.Model.Room.Id : h.Endpoint.ToString();
                    Say(Json(Enumerable.Range(1,s.Capacity-1).Select(slot=>"IP|"+location+"|"+
                        (resumed?s.Model.Room.Id+"|"+h.Fingerprint:h.Issue(slot).Encode())).ToArray()));
                }
                else Say(Json(h.Invites));
                for(;;)
                {
                    var input=Receive();
                    if(input=="quit")break;
                    if(input=="trade")
                    {
                        var c=s.Model;
                        var player=c.Players.Single(p=>p.Id=="nedop");
                        Say(player.Team+"|"+c.Cash[1]+"|"+s.Model.Room.Transfers.Count(t=>t.Player=="nedop"));
                        continue;
                    }
                    if(input=="inspect")
                    {
                        CoopChecks.Inspect(s.Model);
                        var c=s.Model;
                        var p=c.Players.Single(x=>x.Id=="free-verba");
                        var count=c.Accounts.SelectMany(x=>x.Journal).Count(x=>x.Signing==7);
                        Say(c.Day+" "+c.Games.Count+" "+c.CurrentImpact.RegularGames+" "+c.Games.Count(x=>!x.SummaryOnly)
                            +" "+p.Team+" "+p.Wage+" "+count+" "+c.AgentOffers.Count(o=>o.PlayerId==p.Id)
                            +" "+Wire.Hash(Convert.ToBase64String(c.CurrentImpact.Pack())));
                        continue;
                    }
                    var q=Wire.Json().Deserialize<Query>(input);
                    Say(Json(s.Handle(a,q)));
                }
            }
        }
        else
        {
            using(var client=Client(config))
            {
                Say("boot");
                for(;;)
                {
                    var input=Receive();
                    if(input=="quit")break;
                    if(input=="drop"){client.Disconnect();Say("closed");continue;}
                    bool lose=input.StartsWith("lose:");
                    try
                    {
                        var q=Wire.Json().Deserialize<Query>(lose?input.Substring(5):input);
                        if(lose) { client.SendWithoutReading(q); Say("dropped"); }
                        else { client.Call(q); Say(client.LastJson); }
                    }
                    catch(Exception ex) { Say("offline:"+ex.GetBaseException().Message); }
                }
            }
        }
    }

    static LanPeer Client(string config)
    {
        if(!config.StartsWith("IP|"))return new LanPeer(config);
        var parts=config.Split(new[]{'|'},3);
        var endpoint=parts[1].Split(':');
        var ticket=parts[2]=="saved" ? GuestKeys.Load().Single() : IpTicket.Parse(parts[2]);
        return endpoint[0]=="pc"?new LanPeer(null,0,ticket):
            new LanPeer(IPAddress.Loopback,int.Parse(endpoint[1]),ticket);
    }

    sealed class Node : IDisposable
    {
        readonly Process p;
        readonly bool paced;
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Queue<long> sent=new Queue<long>();
        internal string Reply,Raw;
        internal int Id { get {return p.Id;} }
        internal Node(string role,string config,string profile=null)
        {
            paced=role=="guest" && direct;
            var psi=new ProcessStartInfo(typeof(LanSeries).Assembly.Location,role) {
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
            };
            var dir=Directory.CreateDirectory(profile??Path.Combine(root,Wire.NewId())).FullName;
            foreach(string k in new[]{"HOCKEY_HOME","TEMP","TMP"})psi.EnvironmentVariables[k]=dir;
            p=Process.Start(psi);
            try{Reply=Send(config);}catch{Dispose();throw;}
        }
        internal string Send(string line)
        {
            // Pace the unattended IP test below the host's 60 requests per 5 s.
            // Include dropped commands. Never retry a failed assertion or response.
            if(paced)
            {
                if(sent.Count>=48)
                {
                    long delay=5100+sent.Dequeue()-clock.ElapsedMilliseconds;
                    if(delay>0)Thread.Sleep((int)delay);
                }
                sent.Enqueue(clock.ElapsedMilliseconds);
            }
            p.StandardInput.WriteLine(Encode(line));p.StandardInput.Flush();
            var op=p.StandardOutput.ReadLineAsync();
            if(!op.Wait(40000))throw new TimeoutException("child "+Id+" timeout");
            if(op.Result==null)throw new Exception("child exited "+Id);
            string raw=Decode(op.Result);
            if(raw.StartsWith("ERROR:"))throw new Exception(raw);
            return raw;
        }
        internal Response Call(Query q)
        {
            Raw=Send(Json(q));
            Check(!Raw.StartsWith("offline:"),Raw.StartsWith("offline:")?Raw:"unexpected disconnect");
            string[] forbidden={"Ceiling","BargainingSeed","AudienceSeed","Private","Credential","Certificate","AgentOffers",
                "Locker","Invitations","Receipts","Reports","FinalTerms","Attributes","OpeningCommercial","PracticePlan","TrustOwner","Trackers","PositionFrames","Profile31","Scan31","PositionSource","PriorMask","Original","ShotChance","Duel321","Read321","Battle321","Grip321","FaceoffRating","KeeperRating","Pending","State321","Evidence","OpeningHash31","Sources","Estimates","ReturnHash","InviteHash","Secret","Direct","ExpiresUtc","Career"};
            // Only the four-part public match identifier may be called Key.
            Check(!System.Text.RegularExpressions.Regex.IsMatch(Raw,"\"Key\":(?!\"[0-9]+-[0-9]+-[0-9]+-[0-9]+\")"),"non-match key");
            foreach(string name in forbidden)Check(!Raw.Contains("\""+name+"\":"),"leaked "+name);
            return Wire.Json().Deserialize<Response>(Raw);
        }
        internal void Crash() { p.Kill();p.WaitForExit(); }
        public void Dispose()
        {
            if(!p.HasExited)
            {
                try {p.StandardInput.WriteLine(Encode("quit"));p.StandardInput.Flush();} catch(IOException){}
                if(!p.WaitForExit(3500))p.Kill();
            }
            p.Dispose();
        }
    }
    static string root,mode;
    static bool direct;
    static Node[] nodes;
    static Overview[] views;
    static int checks;
    static StreamWriter csv;
    // Compare every field, including future additions. Object key order is irrelevant in JSON.
    static object Normalize(object x)
    {
        var d=x as IDictionary<string,object>;
        if(d!=null) return d.OrderBy(z=>z.Key,StringComparer.Ordinal).Select(z=>new object[]{z.Key,Normalize(z.Value)}).ToArray();
        var a=x as object[];
        return a==null?x:a.Select(Normalize).ToArray();
    }
    static string Canonical321(object data) {return Json(Normalize(Wire.Json().DeserializeObject(Json(data))));}
    internal static string Public(Overview v)
    {
        return Wire.Hash(Json(Normalize(Wire.Json().DeserializeObject(Json(v.League)))));
    }
    static void Sync(string op, int omit=-1)
    {
        string digest=null;
        foreach(int i in Enumerable.Range(0,nodes.Length))
        {
            if(i==omit || nodes[i]==null)continue;
            var reply=nodes[i].Call(new Query{Kind="sync"});
            Check(reply.Result.Ok && reply.View!=null,"missing overview "+op+" "+i+" busy="+(reply.Result.Text==IpErrors.Refused("busy").Message));
            var view=views[i]=reply.View;
            string h=Public(view);
            if(digest==null)digest=h;else Check(h==digest,"public mismatch on "+op+" node "+i);
            Check(view.League.Seats.Any(s=>s.Club==view.Club && s.Slot==i),"seat identity");
            csv.WriteLine(string.Join(";",mode,nodes.Length,op,i,nodes[i].Id,view.League.Day,view.League.Version,h,
                view.Offers.Length,view.Mail.Length,view.Total,Encoding.UTF8.GetByteCount(nodes[i].Raw)));
            checks++;
        }
        csv.Flush();
    }
    static Order New(int i,string kind,string id=null,int k=0)
    {
        var o=Order.Make(views[i],kind,id);o.Option=k;return o;
    }
    static Query Command(Order o) { return new Query { Kind="act",Command=o }; }
    static Response Apply(int i,Order o,bool ok=true,int omit=-1)
    {
        var r=nodes[i].Call(Command(o));
        Check(r.Result.Ok==ok,"unexpected "+o.Kind+" result "+r.Result.Text);
        Sync(o.Kind+(r.Result.Repeat?"-repeat":ok?"":"-denied"),omit);
        return r;
    }
    static Order Bid(int i,int amount)
    {
        var o=New(i,"offer","free-verba");o.Amount=amount;o.Years=2;o.Role=1;o.Confirm=true;o.Seller=-1;
        return o;
    }
    static Order Skip(int n)
    {
        var o=New(0,"skip",null,n);o.Confirm=true;return o;
    }
    static void Run(int n)
    {
        string path=Path.Combine(root,"world-"+n+".hcoop");
        var owners=new[]{2,1,3,6};
        nodes=new Node[n];views=new Overview[n];
        try
        {
            nodes[0]=new Node("host",path+"|"+n+"|"+mode+"|0"+(direct?"|IP":""));
            var codes=Wire.Json().Deserialize<string[]>(nodes[0].Reply);
            if(mode=="pipe")Check(codes.All(x=>x.Split('|')[1].StartsWith("pc:")),"expected pipe endpoint");
            else Check(codes.All(x=>x.Split('|')[1].StartsWith("127.0.0.1:")),"expected TCP endpoint");
            Console.WriteLine("START "+(direct?"G21 ":"G2 ")+mode+" target TLS 1.2 host="+nodes[0].Id+" guests="+(n-1));
            Sync("open");
            for(int i=1;i<n;i++)
            {
                var node=new Node("guest",codes[i-1]);
                nodes[i]=node;
                Console.WriteLine("guest "+i+" pid="+node.Id);
                var lobby=node.Call(new Query { Kind="sync" });
                Check(lobby.View==null && lobby.Lobby.Length==i && !node.Raw.Contains("Players"),"lobby privacy");
                Check(!node.Call(new Query { Kind="join",Name="No",Club=2 }).Result.Ok,"occupied");
                Sync("occupied",i);
                Check(node.Call(new Query { Kind="join",Name="Guest"+i,Club=owners[i] }).View.Club==owners[i],"join");
                nodes[i]=node;
                Sync("join-"+i);
            }
            Check(nodes.Select(p=>p.Id).Distinct().Count()==n,"distinct processes");
            var subject=views[1].League.Players.First(p=>p.Team==1 && p.Position=="Нападающий");
            var keeper=views[1].League.Players.First(p=>p.Team==1 && p.Position=="Вратарь");
            var legit=nodes[1].Call(new Query { Kind="card",Target=subject.Id });
            Check(legit.View.League.Schema==Wire.Fields && legit.View.League.Policy==Wire.Visibility && legit.Protocol==Wire.Protocol &&
                legit.Card.Skills.Count==Skills31.For(false).Length && PrivacyDesk9Test.ExactValues(legit.Card) &&
                legit.Card.Hand=="R" && legit.Card.Positions["LD"]=="0" &&
                legit.View.Ice[subject.Id]=="3120??R","private ice");
            Check(nodes[1].Call(new Query {Kind="card",Target=keeper.Id}).Card.Skills.Count==Skills31.For(true).Length,"goalie class");
            var deniedCard=nodes[0].Call(new Query { Kind="card",Target=subject.Id,Club=1 });
            Check(PrivacyDesk9Test.Intervals(deniedCard.Card) && deniedCard.Card.Positions.Count==6 && deniedCard.Card.Positions.Values.All(x=>x=="?") &&
                deniedCard.Card.Hand=="R" && deniedCard.View.Ice[subject.Id]=="??????R","forged viewer");
            Check(nodes[1].Call(new Query{Kind="card",Target=Skills31.Hold}).Card==null,"no HOLD in query");
            Check(!nodes[1].Call(new Query{Kind="card",Protocol=1,Target=subject.Id}).Result.Ok,"protocol downgrade");
            Check(!nodes[1].Call(new Query{Kind="sync",Protocol=2}).Result.Ok,"0.41.5 client");
            var grid=nodes[0].Call(new Query{Kind="compare",Target=subject.Id,Club=1}).Comparison.Single(x=>x.Id==subject.Id);
            Check(grid.Hand=="R" && grid.Positions.Values.All(x=>x=="?") && grid.Focus==null && grid.Traits342==null,"comparison projection");
            Console.WriteLine("PASS observed skills, six slots, hand, comparison, HOLD and forged manager");
            var forged=New(1,"load",null,3);forged.Club=2;
            Apply(1,forged,false);
            var force=New(1,"skip",null,4);force.Confirm=true;
            Apply(1,force,false);
            Apply(0,New(0,"skip",null,2),false);
            Apply(1,Bid(1,900),false);
            var pay=New(1,"offer",views[1].League.Players.First(x=>x.Team==3 && x.Position=="Нападающий").Id);
            pay.Seller=3;pay.Amount=20;pay.Fee=400;pay.Years=2;pay.Confirm=true;
            Check(Apply(1,pay,false).Result.Text.Contains("бюджет"),"cash gate");
            var stale=New(1,"price",null,2);
            Apply(1,New(1,"ready"));
            Apply(1,New(1,"price",null,3),false);
            Apply(1,New(1,"cancel"));
            Apply(1,stale,false);
            Apply(1,New(1,"scout","free-verba",0));
            Console.WriteLine("PASS permissions, budget, salary cap, ready lock, cancel, stale sequence");
            var before=Bid(1,72);
            nodes[1].Send("drop");
            Check(nodes[0].Send("inspect").Split(' ')[7]=="0","offer before send");
            Sync("loss-before",1);
            var competitor=n==4?2:0;
            var rival=Bid(competitor,41);
            var t1=Task.Run(()=>nodes[1].Call(Command(before)));
            var t2=Task.Run(()=>nodes[competitor].Call(Command(rival)));
            Task.WaitAll(t1,t2);
            Check(t1.Result.Result.Ok && t2.Result.Result.Ok,"concurrent bids");
            Check(t1.Result.View.Offers.Single().Salary==72 && t2.Result.View.Offers.Single().Salary==41,"own bid only");
            Sync("simultaneous-bids");
            Check(views[1].Offers.Single().Bonus==0 && views[competitor].Offers.Single().Bonus==0 &&
                views.Sum(v=>v.Offers.Length)==2,"bid privacy");
            Check(!nodes[competitor].Raw.Contains("\"Salary\":72") && !nodes[1].Raw.Contains("\"Salary\":41"),"offer detail leaked");
            Check(Apply(1,before).Result.Repeat,"idempotence");
            var modified=Wire.Json().Deserialize<Order>(Json(before));modified.Amount=73;
            Apply(1,modified,false);
            Check(nodes[0].Send("inspect").Split(' ')[7]=="2","duplicate offers");
            for(int i=0;i<n;i++)if(i!=1)Apply(i,New(i,"ready"));
            var all=New(1,"ready");
            int after=views[1].Total;
            Check(nodes[1].Send("lose:"+Json(Command(all)))=="dropped","drop");
            for(int k=0;k<50 && nodes[0].Send("inspect").Split(' ')[0]!="1";k++)Thread.Sleep(60);
            Sync("loss-after-commit",1);
            Check(views[0].League.Day==1 && views[0].League.Seats.All(x=>!x.Ready),"day crossed once");
            var closed=nodes[0].Send("inspect").Split(' ');
            Check(closed[4]=="1" && closed[5]=="72" && closed[6]=="0" && closed[7]=="0",
                "award/charge "+string.Join(" ",closed));
            Apply(0,Skip(1),true,1);
            var missed=nodes[1].Call(new Query{Kind="sync",After=after});
            Check(missed.View.After==after && missed.View.Feed.Length==missed.View.Total-after &&
                  missed.View.Feed.Any(e=>e.Contains("принудительно")) && missed.View.Feed.Any(e=>e.Contains("Решение по контракту")),"missing events");
            Sync("rejoin");
            Check(missed.View.Feed.SequenceEqual(views[1].Feed.Skip(after)),"ordered catch-up");
            Check(Apply(1,all).Result.Repeat && views[0].League.Day==2,"repeat final ready");
            Check(Apply(1,before).Result.Repeat && views[0].League.Day==2,"repeat bid after signing");
            var oldDay=New(1,"price",null,2);oldDay.Day=0;Apply(1,oldDay,false);
            Console.WriteLine("PASS two simultaneous FA offers, one winner, no bonus, loss before send / after commit, repeat final ready, ordered catch-up "+missed.View.Feed.Length);
            for(int i=0;i<n;i++)
            {
                var info=nodes[i].Call(new Query { Kind="card",Target="free-verba" });
                Check((info.Card.Scout!=null)==(i==1),"scout detail");
                Check(info.View.Mail.Any(x=>x.Subject=="Отчёт готов")== (i==1),"scout mail");
                if(i!=1)Check(!nodes[i].Raw.Contains("Отчёт готов") && !nodes[i].Raw.Contains("изучает игрока"),"scout stream");
                if(i==competitor)Check(!nodes[i].Raw.Contains("Альтернатива:"),"losing salary");
            }
            Sync("private-card");
            var member=views[1].League.Players.First(x=>x.Team==1 && x.Position=="Вратарь");
            Apply(0,New(0,"goalie",member.Id),false);
            Apply(1,New(1,"goalie",member.Id));
            Apply(0,Skip(31));
            Apply(0,Skip(2));
            Check(views.All(v=>v.League.Day==35),"first fixture");
            var first=views[0].League.Games.First(g=>g.Home==2);
            var second=views[0].League.Games.First(g=>g.Home==1);
            Check(first.Day==second.Day && first.Key!=second.Key,"two simultaneous games");
            var replay=nodes[1].Call(new Query { Kind="game",Target=second.Key }).Broadcast;
            var other=nodes[0].Call(new Query { Kind="game",Target=first.Key }).Broadcast;
            var copy=nodes[0].Call(new Query { Kind="game",Target=second.Key }).Broadcast;
            Check(replay.Tracks==copy.Tracks && replay.Tracks!=other.Tracks && replay.ForBoard().FrameCount>=720,
                "replay delivery");
            Check(views[1].Goalie==null && replay.Squad.Any(x=>x.Id==member.Id && x.Ice>0),"goalie selection");
            Check(copy.Decisions!=null && copy.Decisions.Version==1 && copy.Decisions.Log.Length>0,"decisions v1");
            foreach(var node in nodes)
            {
                var response=node.Call(new Query {Kind="game",Target=second.Key}).Broadcast;
                Check(Canonical321(response.Decisions)==Canonical321(copy.Decisions) && response.Tracks==copy.Tracks,"public calls differ");
            }
            Sync("two-replays");
            Console.WriteLine("PASS private scout reports, independent matches "+first.Key+" / "+second.Key+", same tracks, goalie");
            Apply(0,Skip(31));
            var summary=nodes[1].Call(new Query {Kind="game",Target=second.Key}).Broadcast;
            Check(!summary.Game.Replay && summary.Tracks==null && summary.Squad.Length==replay.Squad.Length,"summary after eviction");
            Check(summary.Decisions==null,"decisions after eviction");
            foreach(var node in nodes)
            {
                var old=node.Call(new Query{Kind="game",Target=second.Key}).Broadcast;
                Check(Canonical321(summary.Game)==Canonical321(old.Game) && Canonical321(summary.Squad)==Canonical321(old.Squad) && old.Decisions==null,"public summary");
            }
            int seriesCount=0;
            foreach(var row in views[0].League.Games.Where(x=>x.Replay && Math.Abs(x.Goals-x.Against)==1))
            {
                var shot=nodes[0].Call(new Query{Kind="game",Target=row.Key}).Broadcast;
                if(shot.Decisions?.Winner()==null)continue;
                foreach(var node in nodes.Skip(1))
                {
                    var game=node.Call(new Query{Kind="game",Target=row.Key}).Broadcast;
                    Check(Canonical321(game.Decisions)==Canonical321(shot.Decisions) && game.ForBoard().DecidingShooter==shot.Decisions.Winner() &&
                        Canonical321(game.Game)==Canonical321(shot.Game) && Canonical321(game.Squad)==Canonical321(shot.Squad),"series not identical");
                }
                seriesCount++;
                Console.WriteLine("PASS G321 all "+n+" clients, public shootout "+row.Key+" hash "+Wire.Hash(Canonical321(shot.Decisions)));
                break;
            }
            Check(seriesCount>0,"missing deciding shootout");
            Console.WriteLine("PASS G321 events, replay and summary "+n+" participants, series="+seriesCount);
            Sync("summary");
            var totals=nodes[1].Call(new Query { Kind="season",Year=2026 }).Year;
            Check(totals.Calendar.Length==views[1].League.Games.Length && totals.Coaches.Length>=22 && totals.Players.Length>100,"guest season");
            Check(!nodes[1].Raw.Contains("Tracks"),"tracks in stats");
            Sync("season");
            Console.WriteLine("PASS season, coach rows="+totals.Coaches.Length+" without replay tracks");
            Apply(1,New(1,"ready"));
            var digest=Public(views[0]);
            string stats=nodes[0].Send("inspect");
            var preCrash=nodes[0].Call(new Query{ Kind="card",Target=subject.Id,Club=1 }).Card;
            int previous=nodes[0].Id;
            nodes[0].Crash();
            nodes[0].Dispose();nodes[0]=null;
            for(int i=1;i<n;i++)
                Check(nodes[i].Send(Json(new Query{Kind="sync"})).StartsWith("offline:"),"host loss not detected");
            string port=mode=="pipe"?"0":codes[0].Split('|')[1].Split(':')[1];
            nodes[0]=new Node("host",path+"|"+n+"|"+mode+"|"+port+(direct?"|IP":""));
            var restored=Wire.Json().Deserialize<string[]>(nodes[0].Reply);
            if(direct)
            {
                Check(codes.Select(c=>c.Split('|')).Select(f=>"IP|"+f[1]+"|"+f[3]+"|"+f[5])
                    .SequenceEqual(restored),"G21 endpoint, room and pin continuity");
            }
            else Check(codes.SequenceEqual(restored),"invitation continuity");
            Sync("restart");
            Check(nodes[1].Call(new Query{ Kind="card",Target=subject.Id }).Card.Hand=="R" &&
                nodes[0].Call(new Query{ Kind="card",Target=subject.Id }).Card.Hand=="R","rejoined projection");
            var rejoined=nodes[0].Call(new Query{ Kind="card",Target=subject.Id,Club=1 }).Card;
            Check(rejoined.Focus==null && rejoined.Positions.Values.All(x=>x=="?") && rejoined.Skills.Values.All(x=>x=="?" || x.Contains("–")) && Canonical321(rejoined)==Canonical321(preCrash),"rejoined private card");
            Console.WriteLine("PASS rejoined ice and hand permissions");
            Check(Public(views[0])==digest && nodes[0].Send("inspect")==stats && views[0].League.Seats[1].Ready,"state after crash");
            Check(Apply(1,before).Result.Repeat,"persistent deduplication");
            for(int i=0;i<n;i++)if(i!=1)Apply(i,New(i,"ready"));
            Check(views.All(v=>v.League.Day==67 && v.League.Seats.All(x=>!x.Ready)),"resumed game");
            Console.WriteLine("PASS crash host "+previous+" -> "+nodes[0].Id+" all peers paused, recovered, played to day 67");
            Console.WriteLine("PASS totals day, games, regular, full, winner, wage, charges, pending, impact SHA256: "+stats);
        }
        finally { foreach(var proc in nodes.Reverse())if(proc!=null)proc.Dispose(); }
    }
    static void GuestRestart()
    {
        string save=Path.Combine(root,"three.hcoop"),profile=Path.Combine(root,"returning");
        using(var host=new Node("host",save+"|3|"+mode+"|0|IP"))
        {
            var codes=Wire.Json().Deserialize<string[]>(host.Reply);
            using(var first=new Node("guest",codes[0],profile))
            {
                Check(first.Call(new Query {Kind="join",Name="First",Club=1}).View.Club==1,"first registration");
                first.Crash();
            }
            // No invitation or plaintext return secret passes to the new process.
            using(var resumed=new Node("guest","IP|"+codes[0].Split('|')[1]+"|saved",profile))
            using(var second=new Node("guest",codes[1]))
            {
                Check(resumed.Call(new Query {Kind="sync"}).View.Club==1,"guest profile after restart");
                Check(second.Call(new Query {Kind="join",Name="Second",Club=3}).View.Club==3,"third manager");
                string digest=null;
                foreach(var n in new[]{host,resumed,second})
                {
                    var q=n.Call(new Query {Kind="sync"});
                    Check(q.View.League.Day==0,"early advance");
                    var ready=Order.Make(q.View,"ready");
                    Check(n.Call(Command(ready)).Result.Ok,"ready with three");
                    Check(n.Call(Command(ready)).Result.Repeat,"replayed ready with three");
                }
                foreach(var n in new[]{host,resumed,second})
                {
                    var view=n.Call(new Query {Kind="sync"}).View;
                    Check(view.League.Day==1 && view.League.Seats.All(seat=>!seat.Ready),"three managers day");
                    string next=Public(view);
                    Check(digest==null || digest==next,"three managers diverged");
                    digest=next;
                }
            }
        }
        Console.WriteLine("PASS G21 three managers, new guest process via protected profile only, all ready twice, one day, public equality");
    }

    static void Trade()
    {
        string path=Path.Combine(root,"trade.hcoop");
        using(var host=new Node("host",path+"|2|"+mode+"|0|IP|trade"))
        using(var guest=new Node("guest",Wire.Json().Deserialize<string[]>(host.Reply).Single()))
        {
            var seller=guest.Call(new Query{Kind="join",Name="Seller",Club=0}).View;
            var buyer=host.Call(new Query{Kind="sync"}).View;
            var proposal=Order.Make(buyer,"offer","nedop");
            proposal.Seller=0;proposal.Amount=85;proposal.Years=2;proposal.Role=2;proposal.Fee=12;proposal.Confirm=true;
            Check(host.Call(Command(proposal)).Result.Ok,"bilateral offer");
            seller=guest.Call(new Query{Kind="sync"}).View;
            var accept=Order.Make(seller,"accept",seller.Offers.Single().Id);
            Check(seller.Offers.Single().Salary==0,"seller cannot see private terms");
            string before=host.Send("trade");
            guest.Send("drop");
            Check(before==host.Send("trade") && before.StartsWith("0|") && before.EndsWith("|0"),"before consent");
            guest.Call(new Query{Kind="sync"});
            guest.Send("lose:"+Json(Command(accept)));
            string now=null;
            for(int i=0;i<100;i++)
            {
                now=host.Send("trade");
                if(now!=before)break;
                Thread.Sleep(50);
            }
            Check(now.StartsWith("1|") && now.EndsWith("|1") &&
                int.Parse(before.Split('|')[1])-int.Parse(now.Split('|')[1])==12,"charge and one transfer");
            var repeat=guest.Call(Command(accept));
            Check(repeat.Result.Ok && repeat.Result.Repeat && host.Send("trade")==now,"accepted exactly once");
            var latest=host.Call(new Query{Kind="sync"});
            Check(Public(repeat.View)==Public(latest.View),"public state after trade");
            var owner=host.Call(new Query{Kind="card",Target="nedop"}).Card;
            var former=guest.Call(new Query{Kind="card",Target="nedop",Club=1}).Card;
            Check(owner.Positions.Values.Any(x=>x=="1" || x=="2" || x=="3") && PrivacyDesk9Test.ExactValues(owner) &&
                former.Hand==owner.Hand && PrivacyDesk9Test.Intervals(former) && former.Focus==null,"trade visibility without scouting");
            Console.WriteLine("PASS G21 bilateral sale, guest drop before consent + lost ACK, replay, one transfer and one charge, public state agrees");
        }
    }

    public static int Main(string[] args)
    {
        bool child=args.Length>0 && (args[0]=="host" || args[0]=="guest");
        try
        {
            if(child){ Child(args[0]);return 0; }
            CheckInput();
            root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"g2-"+Wire.NewId())).FullName;
            mode=args.Length==0 || args[0]=="tcp"?"127.0.0.1":args[0];
            if(mode!="pipe" && mode!="127.0.0.1")throw new ArgumentException("Local tests only");
            direct=args.Length>2 && args[2]=="ip";
            string output=args.Length>1?args[1]:"lan-check.csv";
            using(csv=new StreamWriter(output,false,Encoding.UTF8))
            {
                csv.WriteLine("transport;participants;operation;seat;pid;day;version;public_sha256;offers;mail;events;bytes");
                Run(2);Run(4);
            }
            if(direct){Trade();GuestRestart();}
            Console.WriteLine("PASS "+checks+" public state / privacy checks, 2 and 4 processes");
            return 0;
        }
        catch(Exception ex)
        {
            if(child)Say("ERROR:"+ex.ToString());else Console.WriteLine("FAILED "+ex);
            return 1;
        }
    }
}
