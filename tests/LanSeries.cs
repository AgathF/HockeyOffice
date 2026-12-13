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
    static string Receive() { var line=Console.ReadLine();return line==null?"quit":Decode(line); }
    static string Json(object o) {return Wire.Json().Serialize(o);}
    static void Child(string role)
    {
        string config=Receive();
        if(role=="host")
        {
            var args=config.Split('|');
            string save=args[0];
            var owner=new Registration { Name="Owner",Club=2,Pin="TEST-G2" };
            using(var s=File.Exists(save)?Session.Load(save):Session.Create(save,int.Parse(args[1]),true,new[]{owner},42191))
            using(var h=new LanHost(s,args[2]=="pipe"?null:IPAddress.Parse(args[2]),int.Parse(args[3])))
            {
                var a=s.Enter(0,owner.Pin);
                if(s.Model.Day==0)
                {
                    var sample=s.Model.Players.First(x=>x.Team==1 && x.Position=="Нападающий" && !x.InSystem && !x.Retired && !x.Relief);
                    sample.Profile31.Map="3120??";
                    sample.Profile31.Shoots="R";
                }
                Say(Json(h.Invites));
                for(;;)
                {
                    var input=Receive();
                    if(input=="quit")break;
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
            using(var client=new LanPeer(config))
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

    sealed class Node : IDisposable
    {
        readonly Process p;
        internal string Reply,Raw;
        internal int Id { get {return p.Id;} }
        internal Node(string role,string config)
        {
            var psi=new ProcessStartInfo(typeof(LanSeries).Assembly.Location,role) {
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
            };
            var dir=Directory.CreateDirectory(Path.Combine(root,Wire.NewId())).FullName;
            foreach(string k in new[]{"HOCKEY_HOME","TEMP","TMP"})psi.EnvironmentVariables[k]=dir;
            p=Process.Start(psi);
            try{Reply=Send(config);}catch{Dispose();throw;}
        }
        internal string Send(string line)
        {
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
                "Locker","Invitations","Receipts","Reports","FinalTerms","Attributes","OpeningCommercial","PracticePlan","TrustOwner","Trackers","PositionFrames","Profile31","Scan31","PositionSource","PriorMask","Original","ShotChance","Duel321","Read321","Battle321","Grip321","FaceoffRating","KeeperRating","Pending","Evidence","OpeningHash31","Sources","Estimates"};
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
            Check(reply.Result.Ok && reply.View!=null,"missing overview "+i);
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
        var o=New(i,"offer","free-verba");o.Amount=amount;o.Years=2;o.Role=1;o.Bonus=i==1?7:2;o.Seller=-1;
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
            nodes[0]=new Node("host",path+"|"+n+"|"+mode+"|0");
            var codes=Wire.Json().Deserialize<string[]>(nodes[0].Reply);
            if(mode=="pipe")Check(codes.All(x=>x.Split('|')[1].StartsWith("pc:")),"expected pipe endpoint");
            else Check(codes.All(x=>x.Split('|')[1].StartsWith("127.0.0.1:")),"expected TCP endpoint");
            Console.WriteLine("START "+mode+" TLS 1.2 host="+nodes[0].Id+" guests="+(n-1));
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
            Check(legit.View.League.Schema==2 && legit.View.League.Policy==2 && legit.Protocol==2 &&
                legit.Card.Skills.Count==34 && legit.Card.Hand=="R" && legit.Card.Positions["LD"]=="0" &&
                legit.View.Ice[subject.Id]=="3120??R","private ice");
            Check(nodes[1].Call(new Query {Kind="card",Target=keeper.Id}).Card.Skills.Count==24,"goalie class");
            var deniedCard=nodes[0].Call(new Query { Kind="card",Target=subject.Id,Club=1 });
            Check(deniedCard.Card.Positions.Count==6 && deniedCard.Card.Positions.Values.All(x=>x=="?") &&
                deniedCard.Card.Hand=="?" && !deniedCard.View.Ice.ContainsKey(subject.Id),"forged viewer");
            Check(nodes[1].Call(new Query{Kind="card",Target=Skills31.Hold}).Card==null,"no HOLD in query");
            Check(!nodes[1].Call(new Query{Kind="card",Protocol=1,Target=subject.Id}).Result.Ok,"protocol downgrade");
            var grid=nodes[0].Call(new Query{Kind="compare",Target=subject.Id,Club=1}).Comparison.Single(x=>x.Id==subject.Id);
            Check(grid.Hand=="?" && grid.Positions.Values.All(x=>x=="?") && grid.Focus==null,"comparison projection");
            Console.WriteLine("PASS 34 / 24, six slots, hand, comparison, HOLD and forged manager");
            var forged=New(1,"load",null,3);forged.Club=2;
            Apply(1,forged,false);
            var force=New(1,"skip",null,4);force.Confirm=true;
            Apply(1,force,false);
            Apply(0,New(0,"skip",null,2),false);
            Apply(1,Bid(1,900),false);
            var pay=New(1,"offer",views[1].League.Players.First(x=>x.Team==3 && x.Position=="Нападающий").Id);
            pay.Seller=3;pay.Amount=20;pay.Fee=400;pay.Years=2;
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
            Check(views[1].Offers.Single().Bonus==7 && views[competitor].Offers.Single().Bonus==2 &&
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
            Check(closed[4]=="1" && closed[5]=="72" && closed[6]=="1" && closed[7]=="0",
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
            Console.WriteLine("PASS two simultaneous FA offers, one winner, one bonus, loss before send / after commit, repeat final ready, ordered catch-up "+missed.View.Feed.Length);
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
            int previous=nodes[0].Id;
            nodes[0].Crash();
            nodes[0].Dispose();nodes[0]=null;
            for(int i=1;i<n;i++)
                Check(nodes[i].Send(Json(new Query{Kind="sync"})).StartsWith("offline:"),"host loss not detected");
            string port=mode=="pipe"?"0":codes[0].Split('|')[1].Split(':')[1];
            nodes[0]=new Node("host",path+"|"+n+"|"+mode+"|"+port);
            Check(codes.SequenceEqual(Wire.Json().Deserialize<string[]>(nodes[0].Reply)),"invitation continuity");
            Sync("restart");
            Check(nodes[1].Call(new Query{ Kind="card",Target=subject.Id }).Card.Hand=="R" &&
                nodes[0].Call(new Query{ Kind="card",Target=subject.Id }).Card.Hand=="?","rejoined projection");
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
    public static int Main(string[] args)
    {
        bool child=args.Length>0 && (args[0]=="host" || args[0]=="guest");
        try
        {
            if(child){ Child(args[0]);return 0; }
            root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"g2-"+Wire.NewId())).FullName;
            mode=args.Length==0 || args[0]=="tcp"?"127.0.0.1":args[0];
            string output=args.Length>1?args[1]:"lan-check.csv";
            using(csv=new StreamWriter(output,false,Encoding.UTF8))
            {
                csv.WriteLine("transport;participants;operation;seat;pid;day;version;public_sha256;offers;mail;events;bytes");
                Run(2);Run(4);
            }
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
