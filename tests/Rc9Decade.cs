using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;

namespace HockeyOffice
{
    public partial class Career
    {
        // Test manager, explicitly opted in after a failed automatic filing.
        // Use the public asking wage, one year and rotation. Never inspect a
        // competing bid, take an unsigned player or apply the deal directly.
        internal string DeskBid9(bool depth)
        {
            int t=Club,y=CapYear82;
            int left=(NhlRules82.Filing(y)-Date).Days;
            if(!Nhl82.Is(t) || left>(depth?58:10) || left<3 || Date<new DateTime(y,8,1))return null;
            var v=Count82(t,y);
            long gap=NhlRules82.Lower(y)-v.Floor;
            var own=AgentOffers.Where(o=>o.Club==t).ToArray();
            if(gap<=0 || v.Active+own.Length>=23 || own.Any(o=>!o.Automatic41))return null;
            int places=23-v.Active-own.Length;
            long waiting=own.Sum(o=>o.Wage)*100000L;
            if(depth && waiting>=gap)return null;
            int target=(int)Math.Ceiling(depth?(gap-waiting)/(100000m*places):gap/100000m);
            var positions=CapPositions82.Where(k=>Main82(t).Count(p=>p.Position==k)<RoleSlots(k)).ToArray();
            var candidates=Players.Where(p=>p.Team<0 && !p.InSystem && !p.Relief && !p.Retired && !p.JuniorRights &&
                p.ReturnDay<=Day && Domestic82(t,p) && FitsRoster62(t,p) && !own.Any(o=>o.PlayerId==p.Id))
                .OrderByDescending(p=>MarketRating36(t,p)-Math.Max(0,p.AgeIn(y)-32))
                .ThenBy(p=>p.Id,StringComparer.Ordinal);
            // The summer desk divides the remaining gap over the remaining
            // slots. Include veterans, prioritize missing positions, and do
            // not change any quoted price to fit the floor.
            var pool=depth?candidates.Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,0).Ask})
                .OrderByDescending(x=>positions.Contains(x.P.Position))
                .ThenByDescending(x=>x.Ask>=target)
                .ThenByDescending(x=>MarketRating36(t,x.P))
                .ThenBy(x=>x.Ask>=target?x.Ask:-x.Ask)
                .ThenBy(x=>x.P.Id,StringComparer.Ordinal).Select(x=>x.P):candidates.Take(32);
            foreach(var p in pool)
            {
                int ask=Quote(p,t,false,1,0,0).Ask;
                if((!depth && ask<target) || ask>250 || v.Used+(ask+own.Sum(o=>o.Wage))*100000L>NhlRules82.Upper(y))continue;
                var r=Decision231.Local(this,Order.Local(this,"offer",p.Id).Terms(-1,ask,1,0,0).Confirmed());
                var sent=AgentOffers.FirstOrDefault(o=>o.PlayerId==p.Id && o.Club==t);
                if(!r.Ok || sent==null)continue;
                if(sent.Automatic41 || sent.Wage!=ask || sent.Years!=1 || sent.Due<=Day)
                    throw new InvalidDataException("Expected pending ordinary offer");
                return "manager bid "+p.Id+" gapUSD "+gap+" askUSD "+ask*100000L+" due "+sent.Due;
            }
            return "no ordinary offer at current asking wages, gapUSD "+gap;
        }
    }

    // One world per process. Daily commands, Advance and slot I/O are the production paths.
    internal static class Rc9Decade
    {
        static bool desk,depth,commerce;
        static string root;
        static Career c;
        static StreamWriter log;
        static void Line(string name,params object[] fields)
        {
            string row=string.Join(";",fields.Select(o=>Convert.ToString(o).Replace(';',',').Replace('\n',' ').Replace('\r',' ')));
            File.AppendAllText(Path.Combine(root,name+".csv"),row+"\n",Encoding.UTF8);
        }
        static void Trace(string message)
        {
            log.WriteLine(DateTime.UtcNow.ToString("o")+" "+c?.Date.ToString("yyyy-MM-dd")+" "+message);
        }
        internal static string Ledger(Career g)
        {
            var pool=g.Everyone31().Concat(g.Reserve82).Concat(g.DeferredAgents84).Concat(g.Draft84.Unsigned).OrderBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            if(pool.Select(p=>p.Id).Distinct().Count()!=pool.Length)throw new Exception("Duplicate player id");
            return string.Join("|",pool.Select(p=>string.Join(",",p.Id,p.Team,p.AffiliateId,p.Wage,p.ContractEnd41,
                p.Profile31?.Origin341?.RatingId,p.Profile31?.Origin341?.Used100343,p.Profile31?.Origin341?.Lost343,
                p.MinutesCredit,p.PracticeProgress,p.Profile31==null?"":Convert.ToBase64String(p.Profile31.Points))));
        }
        static void Validate(Career other)
        {
            if(c.Day!=other.Day || c.SeasonYear!=other.SeasonYear || c.Club!=other.Club ||
                c.OfficialSheets.Count!=other.OfficialSheets.Count || c.VhlGames.Count!=other.VhlGames.Count ||
                !c.Offices7.All(t=>c.Money(t)==other.Money(t)) || Ledger(c)!=Ledger(other))
                throw new Exception("Roundtrip mismatch");
        }
        static void Commands()
        {
            if(commerce)Rc10Checks.DelegateCommerce(c);
            if(!Nhl82.Is(c.Club))return;
            if(!c.AutoDraft84)
            {
                var o=Order.Local(c,"auto84").With(1);
                o.Years=c.Draft84.Year;
                var r=Decision231.Local(c,o);
                if(!r.Ok)throw new Exception(r.Text);
            }
            if(desk)
            {
                var message=c.DeskBid9(depth);
                if(message!=null)Trace(message);
            }
            var issue=c.CheckRegistration82(c.Club);
            if(issue==null)return;
            Saves.Write(c,Path.Combine(root,"issue-"+c.Day+".xml"));
            var answer=c.LocalCap82("auto",null);
            Trace("registration "+issue+" / "+(answer??"OK"));
            if(c.CheckRegistration82(c.Club)!=null)
            {
                foreach(var group in c.Players.Concat(c.Reserve82).Where(p=>p.Team==c.Club).GroupBy(p=>p.Position))
                    Trace(group.Key+" active "+group.Count(p=>c.Players.Contains(p)&&p.ReturnDay<=c.Day)+
                        " reserve "+group.Count(p=>c.Reserve82.Contains(p)&&p.ReturnDay<=c.Day)+
                        " injured "+string.Join(",",group.Where(p=>p.ReturnDay>c.Day).Select(p=>p.ReturnDay-c.Day)));
                throw new InvalidOperationException(answer??issue);
            }
        }
        static void Sample(string tag)
        {
            var sb=new StringBuilder();
            foreach(int t in c.Offices7.Distinct())
            {
                var a=c.Accounts[t];
                var lim=c.Limits41(t);
                var cap=c.Cap73(t)*1000000L;
                long min=c.Minimum41(t);
                sb.AppendLine(string.Join(";",c.Day,c.Date.ToString("yyyy-MM-dd"),tag,t,Hockey.Clubs[t],c.LeagueName7(t),
                    c.Money(t),a.Debt,a.Unpaid73,c.AnnualWages(t),lim.Cap,cap,lim.Floor,min,
                    a.OpeningMillions*1000000L+a.Journal.Sum(x=>x.Net)-c.Money(t),
                    Nhl82.Is(t)?c.CheckRegistration82(t)?.Replace(';',','):""));
            }
            File.AppendAllText(Path.Combine(root,"budget.csv"),sb.ToString(),Encoding.UTF8);
        }
        static void Season()
        {
            int y=c.SeasonYear,until=Career.August(y+1);
            var days=new List<double>();
            var path=Path.Combine(root,"year-"+y+".xml");
            if(File.Exists(path))throw new IOException("Choose a fresh continuation directory");
            Trace("start "+y+" "+Hockey.Clubs[c.Club]+" seed "+c.BargainingSeed+" dynamic "+c.Dynamic7);
            Sample(c.Day==Career.August(y)?"aug":"resume");
            while(c.Day<until)
            {
                if(Nhl82.Is(c.Club) && c.Date==NhlRules82.Filing(y).AddDays(-10))
                    Saves.Write(c,Path.Combine(root,"camp-"+y+".xml"));
                Commands();
                var watch=Stopwatch.StartNew();
                int before=c.Day;
                c.Advance();
                days.Add(watch.Elapsed.TotalMilliseconds);
                Line("daily",y,c.Day,days.Last());
                if(c.Day!=before+1)throw new Exception("Day interrupted");
                foreach(var m in c.Inbox.Where(m=>m.Staff64!=null && m.Staff64.LastSent==c.Day))
                    Line("mail",c.Day,m.Staff64.Author,m.Staff64.Key,m.Staff64.Severity,m.Staff64.Until);
                if(days.Count%15==0 || days.Count==1)Trace("day "+c.Day+" sim "+(days.Sum()/1000).ToString("F1"));
                if(c.Day<until && (c.Date.Day==1 || (c.Date.Month==1 && c.Date.Day>=24 && c.Date.Day<=26)
                    || c.Date==NhlRules82.Filing(y) || c.Date==c.Registration41(c.Khl7()[0],y)
                    || c.Date==new DateTime(y+1,5,31) || c.Date==new DateTime(y+1,6,30) || c.Day==until-1))
                    Sample("day");
            }
            if(c.SeasonYear!=y+1 || c.Day!=until)throw new Exception("Season rollover");
            var timer=Stopwatch.StartNew();
            Saves.Write(c,path);
            double save=timer.Elapsed.TotalSeconds;
            timer.Restart();
            var restored=Saves.Read(path);
            double read=timer.Elapsed.TotalSeconds;
            Validate(restored);
            double august=days.Last();
            days.Sort();
            using(var proc=Process.GetCurrentProcess())
                Line("timing",y,c.Day,days.Count,days.Sum()/1000,(days[(days.Count-1)/2]+days[days.Count/2])/2,
                    days[(int)Math.Ceiling(days.Count*.95)-1],august,save,read,new FileInfo(path).Length,
                    proc.WorkingSet64,proc.PeakWorkingSet64,c.OfficialSheets.Count,c.VhlGames.Count,c.Money(c.Club));
            Trace("validated "+path);
            c=restored;
        }
        static int Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Encoding.UTF8;
            commerce=args.Contains("commerce10");
            depth=args.Length>6 && args[6]=="summer";
            desk=depth || (args.Length>6 && args[6]=="desk");
            root=Path.GetFullPath(args[0]);
            if(Directory.Exists(root))throw new IOException("New directory required");
            Directory.CreateDirectory(root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            using(log=new StreamWriter(Path.Combine(root,"progress.log"),false,Encoding.UTF8){AutoFlush=true})
            try
            {
                File.WriteAllLines(Path.Combine(root,"config.txt"),args);
                int t=int.TryParse(args[2],out int id)?id:NhlRules82.Team(args[2]);
                bool dynamic=args[3]=="1";
                if(args.Length>5 && args[5]!="commerce10")c=Saves.Read(args[5]);
                else
                {
                    c=Career.NewOffice31(t,int.Parse(args[1]),true);
                    c.DelegateDepth=true;
                    if(dynamic && !Decision231.Local(c,Order.Local(c,"dynamic24").With(1).Confirmed()).Ok)
                        throw new Exception("League setting");
                    Commands();
                    string start=Path.Combine(root,"opening.xml");
                    Saves.Write(c,start);
                    Validate(Saves.Read(start));
                }
                if(c.BargainingSeed!=int.Parse(args[1]) || c.Club!=t || !c.HasNhl82 || !c.World73 ||
                    c.Dynamic7!=dynamic || c.Offices7.Distinct().Count()!=84 || !c.DelegateDepth ||
                    c.Day<Career.August(c.SeasonYear) || c.Day>=Career.August(c.SeasonYear+1) || ContractPolicy42.Bonuses)throw new Exception("Wrong world");
                Trace("verified "+Hockey.Clubs[c.Club]);
                while(c.SeasonYear<2026+int.Parse(args[4]))
                {
                    if(File.Exists(Path.Combine(root,"stop-after-season")))return 0;
                    Season();
                }
                return 0;
            }
            catch(Exception e){Trace(e.ToString());Console.Error.WriteLine(e);return 1;}
        }
    }
}
