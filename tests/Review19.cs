using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Review19
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try
            {
                string root=Directory.CreateDirectory("artifacts/review19-"+Guid.NewGuid().ToString("N")).FullName;
                Console.WriteLine(root);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                var game=Career.NewOffice31(0,5126,solo73:true);
                var opening=new HashSet<string>(game.Youth41.Select(x=>x.Id));
                if(args.Length>0 && args[0]!="new")
                {
                    File.Copy(args[0],Path.Combine(root,"input.xml"));
                    game=Saves.Read(Path.Combine(root,"input.xml"));
                }
                game.ReviewCareer19(root,args.Length>1?int.Parse(args[1]):0,args.Contains("opening5126")?opening:null);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        void Snapshot19()
        {
            Console.WriteLine("day {0} year {1} graduates {2} retired {3} staff {4}",Day,SeasonYear,Graduates.Count,Retirements,PeopleMarket.Count());
            foreach(var group in new[]{Players.Where(x=>!x.Retired && x.Team>=0 && !Nhl82.Is(x.Team) && !Lower7(x.Team)),
                Players.Where(x=>!x.Retired && x.Team>=0 && Lower7(x.Team)),Farm,Youth41,Players.Where(x=>x.Team<0 && !x.Retired)})
            {
                var a=group.OrderBy(x=>x.Overall).ToArray();
                if(a.Length==0)continue;
                Console.WriteLine("n {0} p50 {1} p95 {2} 69+ {3} 77+ {4} school {5} free {6} search {7} playedV {8}",
                    a.Length,a[a.Length/2].Overall,a[95*a.Length/100].Overall,a.Count(x=>x.Overall>=69),a.Count(x=>x.Overall>=77),
                    a.Count(Alumnus9),a.Count(x=>x.Team<0 && !x.Signed && !x.InSystem && !x.JuniorRights),a.Count(x=>x.Search9>0),
                    a.Count(x=>VhlStats.Any(v=>v.Id==x.Id && v.Games>0)));
            }
            var free=Players.Where(x=>x.Team<0 && !x.Retired && x.Search9==0).ToArray();
            Console.WriteLine("other {0} held {1} block {2} signed {3} term {4} age<=23 {5} under 69 {6}",
                free.Length,free.Count(Committed9),free.Count(BlockMarket82),free.Count(x=>x.Signed),free.Count(x=>x.ContractEnd41>FinanceYear41 || x.NextTerm41>0),free.Count(x=>x.AgeIn(SeasonYear)<=23),free.Count(x=>x.Overall<69));
        }

        static void SameJournal19(Career a,Career b)
        {
            var fields=typeof(ClubEntry).GetFields();
            void Same(object x,object y)
            {
                if(ReferenceEquals(x,y))return;
                if(x==null || y==null)throw new InvalidDataException("missing receipt");
                if(x is Bill65 || x is Receipt6){
                    foreach(var f in x.GetType().GetFields())Same(f.GetValue(x),f.GetValue(y));
                }
                else if(!x.Equals(y))throw new InvalidDataException("ledger value changed");
            }
            int n=0;
            foreach(int t in a.Offices7)
            {
                var old=a.Accounts[t].Journal;
                var copy=b.Accounts[t].Journal;
                if(copy.Count!=old.Count || a.Money(t)!=b.Money(t))throw new InvalidDataException("ledger balance");
                for(int i=0;i<old.Count;i++)
                    foreach(var f in fields)Same(f.GetValue(old[i]),f.GetValue(copy[i]));
                n+=copy.Count;
            }
            Console.WriteLine("ledger rows equal "+n);
        }

        internal void ReviewCareer19(string root,int days,HashSet<string> original)
        {
            if(Room!=null)throw new InvalidDataException("solo only");
            DelegateDepth=true;
            var ids=original??new HashSet<string>(Youth41.Select(x=>x.Id));
            var listed=new Dictionary<string,int>();
            bool WasListed(string id,int day)=>id!=null && listed.TryGetValue(id,out int seen) && seen<day;
            var watch=new Stopwatch();
            long priorMs=0;
            int priorDay=Day;
            int first=Transactions41.Count,start=Day;
            foreach(int t in Vhl7().Where(t=>Shortage15(DomesticPool15(t))!=""))
            {
                var ready=DomesticPool15(t);
                Console.WriteLine("short "+Hockey.Clubs[t]+" "+Shortage15(ready)+" cash "+Money(t)+
                    " available "+Available14(t)+" debt "+Accounts[t].Unpaid73+" payroll "+AnnualWages(t)+
                    " room "+LowerBudget15(t)+" parent "+Parent14(t));
                foreach(var pos in FarmRoles.Where(pos=>ready.Count(x=>x.Position==pos)<MinimumSide15(pos)))
                {
                    var mine=Farm.Where(p=>p.Team==t && !p.Retired && p.Position==pos).ToArray();
                    Console.WriteLine(pos+" reserve "+mine.Length+" blockers "+string.Join(" | ",mine.GroupBy(p=>
                        !RecallReady18(p,Day)?"unready":!RosterRoom18(t,p,p.Wage,p.Years,true)?"calendar":
                        YouthMoney9(t,TutorPay9(p,p.Wage,p.Years))!=null?"tutor fee":
                        Issue41(t,p,p,p.Wage,p.Years,automated:true)??"OK").Select(g=>g.Count()+" "+g.Key)));
                    var free=Players.Where(p=>p.Team<0 && p.Position==pos && !p.InSystem && !p.JuniorRights &&
                        Available15(p) && !p.Relief && !Cooling41(p) && !Reserved85(p.Id) && CanRegister(t,p))
                        .Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,0).Ask}).ToArray();
                    Console.WriteLine("FA "+free.Length+" floor "+free.Select(x=>x.Ask).DefaultIfEmpty().Min()+
                        " low bids "+string.Join(" | ",free.Where(x=>x.Ask<=3).GroupBy(x=>
                        BidIssue41(x.P,t,x.Ask,1,0)??"OK").Select(g=>g.Count()+" "+g.Key)));
                }
            }
            Snapshot19();
            for(int i=days==0?0:1;i<=days;i++)
            {
                if(i>0){
                    watch.Start();
                    Advance();
                    watch.Stop();
                    if(Day!=start+i)throw new InvalidDataException("calendar stopped on "+Day);
                    if(i<=35)foreach(var p in Players.Where(x=>x.Team>=1 && x.Team<=21 && ListedByAi62(x)))
                        if(!listed.ContainsKey(p.Id))listed.Add(p.Id,Day);
                    if(i==35 || i==days && i<35)
                    {
                        var deals=Transactions41.Skip(first).Where(d=>d.Buyer>=1 && d.Buyer<=21 && d.Day<=start+35).ToArray();
                        Console.WriteLine("KHL operations "+string.Join(" ",deals.GroupBy(d=>d.Kind).Select(g=>g.Key+"="+g.Count()))+
                            " AI listed at day end "+listed.Count+" involved "+deals.Count(d=>WasListed(d.Player,d.Day)||WasListed(d.Other,d.Day)));
                        foreach(var d in deals.Where(d=>WasListed(d.Player,d.Day)||WasListed(d.Other,d.Day)))Console.WriteLine("matched "+d.Day+" "+d.Kind);
                    }
                    if(i%90==0)Console.WriteLine("day "+Day+" ms/d "+(watch.Elapsed.TotalMilliseconds/i).ToString("F1"));
                    if(i!=days && Day!=August(SeasonYear))continue;
                    Console.WriteLine("days {0} ms/d {1:F2} interval {2:F2}",i,watch.Elapsed.TotalMilliseconds/i,
                        (watch.Elapsed.TotalMilliseconds-priorMs)/(Day-priorDay));
                    priorDay=Day;
                    priorMs=watch.ElapsedMilliseconds;
                    Snapshot19();
                }
                for(int y=2026;y<SeasonYear;y++)
                {
                    var all=SeasonMatches(y).Where(g=>g.Stage>0 && (g.Period==3 || g.Forfeit)).ToArray();
                    var kh=all.Where(g=>!Lower7(g.Home,y) && !Nhl82.Is(g.Home)).ToArray();
                    var nh=all.Where(g=>Nhl82.Is(g.Home)).ToArray();
                    var vh=VhlGames.Where(g=>g.Year==y).ToArray();
                    var mh=JuniorGames41.Where(g=>g.Year==y).ToArray();
                    foreach(var league in new[]{kh,nh})
                        foreach(var group in league.Where(g=>g.Forfeit).GroupBy(g=>g.Score[0]==0?g.Home:g.Away))
                            Console.WriteLine("short results {0} {1} {2}",y,Hockey.Clubs[group.Key],group.Count());
                    foreach(var group in vh.Where(g=>g.Forfeit24).GroupBy(g=>g.Reason15))
                        Console.WriteLine("short V {0} {1} {2}",y,group.Key,group.Count());
                    Console.WriteLine("technical {0} K {1}/{2} V {3}/{4} N {5}/{6} M {7}/{8}",y,
                        kh.Count(g=>g.Forfeit),kh.Length,vh.Count(g=>g.Forfeit24),vh.Length,
                        nh.Count(g=>g.Forfeit),nh.Length,mh.Count(g=>g.Missing9!=0),mh.Length);
                }
                var major=new HashSet<string>();
                var khl=new Dictionary<string,int>();
                var vhl=new HashSet<string>(VhlStats.Where(x=>x.Games>0 && ids.Contains(x.Id)).Select(x=>x.Id));
                foreach(var g in Games.Where(x=>x.Stage>0 && x.Period==3 && !x.Forfeit))
                    foreach(var a in g.SummaryOnly?g.SummaryRoster():g.Squad)
                        if(a.Played && ids.Contains(a.Id)){
                            major.Add(a.Id);
                            if(Lower7(g.Home))vhl.Add(a.Id);
                            else if(!Nhl82.Is(g.Home)){
                                khl.TryGetValue(a.Id,out int n);
                                khl[a.Id]=n+1;
                            }
                        }
                Console.WriteLine("KHL {0} KHL20 {1} any adult {2} pension {3} staff alumni {4} certified {5} free >2y {6}",
                    khl.Count,khl.Values.Count(x=>x>=20),major.Union(vhl).Count(),Pensions19.Count,Graduates.Count(x=>x.FromId!=null),
                    Graduates.Count(x=>x.FromId!=null && x.Certified9),Players.Count(x=>x.FreeFrom19>0 && Day-x.FreeFrom19>=730));
                Console.WriteLine("cohort {0} left {1} major {2} VHL {3} farm {4} retired {5}",ids.Count,
                    ids.Count-Youth41.Count(x=>ids.Contains(x.Id)),major.Count,vhl.Count,
                    Farm.Count(x=>ids.Contains(x.Id)),Exits9.Count(x=>ids.Contains(x.Id))+Players.Count(x=>x.Retired && ids.Contains(x.Id)));
                var path=Path.Combine(root,Day+".xml");
                var io=Stopwatch.StartNew();
                Saves.Write(this,path);
                long write=io.ElapsedMilliseconds;
                io.Restart();
                var copy=Saves.Read(path);
                long read=io.ElapsedMilliseconds;
                if(copy.Day!=Day || copy.Players.Count!=Players.Count || copy.Exits9.Count!=Exits9.Count ||
                    copy.Pensions19.Count!=Pensions19.Count || copy.Pensions19.Any(x=>copy.NamedStaff41(x.Name)!=null))
                    throw new InvalidDataException("roundtrip");
                SameJournal19(this,copy);
                Console.WriteLine("PASS {0} bytes {1} write_ms {2} read_ms {3}",Day,new FileInfo(path).Length,write,read);
            }
        }
    }
}
