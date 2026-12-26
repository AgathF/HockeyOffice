using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Vhl20
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/control20-"+Guid.NewGuid().ToString("N")).FullName;
            Console.WriteLine(Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                if(args.Length==0)Career.Check20();
                else if(args[0]=="licence")Career.Licence20();
                else if(args[0]=="dynamic")Saves.Read(args[1]).DynamicTest20();
                else if(args[0]=="history")foreach(string file in args.Skip(1))Saves.Read(file).History20();
                else if(args[0]=="baseline")
                {
                    var c=Saves.Read(args[1]);
                    c.Interval20(1096,1166,27);c.Interval20(1461,1571,24);
                }
                else if(args[0]=="owner")Saves.Read(args[1]).OwnerTest20();
                else
                {
                    var c=args[0]=="new"?Career.NewOffice31(0,5126,solo73:true):Saves.Read(args[0]);
                    c.Replay20(int.Parse(args[1]),int.Parse(args[2]));
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal void Replay20(int days,int t)
        {
            DelegateDepth=true;
            var watch=Stopwatch.StartNew();
            int first=Transactions41.Count,start=Day;
            for(int i=0;i<=days;i++)
            {
                if(i>0)Advance();
                Assert15(Day==start+i,"day");
                if(i>10 && i%10!=0 && i!=days)continue;
                Console.WriteLine("day {0} {1} {2} {3} pay {4} cash {5} debt {6} aid {7} bids {8} sold {9} offices {10}",
                    Day,Hockey.Clubs[t],Case20(t)?.Phase,Shortage15(Ready20(t)),AnnualWages(t),Money(t),Accounts[t].Unpaid73,
                    Accounts[t].Journal.Sum(Aid20),AgentOffers.Count(o=>o.Club==t),Transactions41.Skip(first).Count(q=>q.Seller==t && q.Buyer>=0 && q.Buyer!=t),
                    string.Join("/",Offices7.Where(j=>Case20(j)!=null).GroupBy(j=>Case20(j).Phase).Select(g=>g.Key+"="+g.Count())));
            }
            long ms=watch.ElapsedMilliseconds;
            foreach(var j in Khl7().Concat(Vhl7()).Where(q=>Case20(q)!=null))
                Console.WriteLine(Hockey.Clubs[j]+" "+Status20(j)+" "+Shortage15(Ready20(j)));
            foreach(var pos in FarmRoles.Where(r=>Ready20(t).Count(p=>p.Position==r)<MinimumSide15(r)))
            {
                var free=Players.Where(p=>p.Team<0 && p.Position==pos && !p.InSystem && !p.JuniorRights &&
                    Available15(p) && !p.Relief && !Cooling41(p) && !Reserved85(p.Id) && CanRegister(t,p))
                    .Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,2).Accept}).ToArray();
                Console.WriteLine("FA "+free.Length+" floor "+free.Select(x=>x.Ask).DefaultIfEmpty().Min()+
                    " low bids "+string.Join(" | ",free.Where(x=>x.Ask<=6).GroupBy(x=>
                    BidIssue41(x.P,t,x.Ask,1,0)??"OK").Select(g=>g.Count()+" "+g.Key)));
            }
            var games=VhlGames.Where(g=>g.Day>start && (g.Home==Registry7.VId(t) || g.Away==Registry7.VId(t))).ToArray();
            Console.WriteLine("tech {0}/{1} all {2}/{3} time {4}ms",games.Count(g=>g.Forfeit24),games.Length,
                VhlGames.Count(g=>g.Day>start && g.Forfeit24),VhlGames.Count(g=>g.Day>start),ms);
            Console.WriteLine("up "+string.Join(" ",Khl7().Except(Khl7(SeasonYear-1)).Select(i=>Hockey.Clubs[i])));
            var copy=Reload15(this,"after");
            SameJournal19(this,copy);
            Console.WriteLine("PASS bytes "+new FileInfo(Path.Combine(Rosters15.Root,"after.xml")).Length);
        }

        internal void Interval20(int start,int end,int club)
        {
            int id=Registry7.VId(club);
            var all=VhlGames.Where(g=>g.Day>start && g.Day<=end).ToArray();
            var own=all.Where(g=>g.Home==id || g.Away==id).ToArray();
            Console.WriteLine("{0}-{1} {2} tech {3}/{4} all {5}/{6}",start,end,Hockey.Clubs[club],
                own.Count(g=>g.Forfeit24),own.Length,all.Count(g=>g.Forfeit24),all.Length);
        }

        internal void History20()
        {
            int changes=0,up=0,down=0,requests=0,insufficient=0;
            foreach(var old in Leagues.Seasons.OrderBy(s=>s.Year))
            {
                var next=FieldFor7(old.Year+1);
                var r=Leagues.Reviews.SingleOrDefault(x=>x.Year==old.Year);
                if(next==null || r?.Stage!=4)continue;
                changes++;
                foreach(int i in next.K.Intersect(old.V))
                {
                    up++;
                    Console.WriteLine("up "+next.Year+" "+Hockey.Clubs[i]+" charterK="+Registry7.Opening.Contains(i));
                }
                down+=old.K.Intersect(next.V).Count();
                var a=r.Cases.Where(x=>old.V.Contains(x.Team) && x.Candidate && x.Offered).ToArray();
                requests+=a.Length;insufficient+=a.Count(x=>x.Funds<x.Plan);
            }
            Console.WriteLine("history dynamic={0} changes={1} up={2} down={3} applications={4} below={5}",
                Dynamic7,changes,up,down,requests,insufficient);
        }

        // Force one failure on the eve of a real promotion. Exercise a full August
        // barrier with development, an active farm agreement and an existing plan.
        internal void DynamicTest20()
        {
            Assert15(Dynamic7 && Day+1==August(SeasonYear+1) && Review7Now?.Plan!=null,"use a dynamic July 31");
            var expected=Approved7().K.Except(Khl7()).ToArray();
            Assert15(expected.Any(),"requires approved promotion");
            var v=Vhl7().Where(i=>Parent14(i)>=0 && !Managed(i) && !expected.Contains(i))
                .OrderByDescending(i=>Farm.Count(p=>Loan24(p,i))).First();
            var loans=Farm.Where(p=>Loan24(p,v)).ToDictionary(p=>p.Id,p=>p.Team);
            var staff=StaffDeals.Count(d=>d.Club==v);
            var released=ContractsOf41(v).Count();
            Finance65[v].Control=new Control20{Year=SeasonYear,Since=Day-110,Failure=Day-100,Phase=Phase20.Finish};
            Advance();
            Assert15(Suspended16(v) && expected.All(Khl7().Contains) && !StaffDeals.Any(d=>d.Club==v) &&
                !ContractsOf41(v).Any() && Finance65[v].Bills.All(q=>q.Year!=SeasonYear) &&
                !FieldFor7().Links.Any(l=>Registry7.VSlot(l.Affiliate)==v),"calendar, staff, funding");
            Assert15(loans.All(x=>Farm.Concat(Players).Any(p=>p.Id==x.Key && p.Team==x.Value && p.AffiliateId!=Registry7.VId(v))),
                "loan returned to real employer");
            var copy=Reload15(this,"dynamic");
            copy.Advance();copy.Validate65();
            Console.WriteLine("PASS dynamic promotion {0}, paused {1}, released {2}, staff {3}, loans {4}",
                string.Join(",",expected.Select(t=>Hockey.Clubs[t])),Hockey.Clubs[v],released,staff,loans.Count);
        }

        internal void OwnerTest20()
        {
            int t=Vhl7().Single(i=>Case20(i)?.NewOwner==true);
            Assert15(!ContractsOf41(t).Any(),"empty");
            int start=Day;
            Replay20(50,t);
            var games=VhlGames.Where(g=>g.Day>start && (g.Home==Registry7.VId(t) || g.Away==Registry7.VId(t))).ToArray();
            Assert15(games.Length>0 && !games.Any(g=>g.Forfeit24) && Shortage15(Ready20(t))=="" &&
                AnnualWages(t)+Spent20(t)<=Limit20(t),"return to competitive play");
            Console.WriteLine("PASS rebuilt, paid and eligible");
        }

        void End20()
        {
            Day=August(SeasonYear+1)-1;
            foreach(int i in Offices7)Payments65(i);
            Sweep14();
            Day++;OpenNewSeason(false);Validate65();CheckRegistry7();
        }

        void Fail20(int t)
        {
            TestMaturity65(t,60000000,-10000000);
            Day=Case20(t).Since+7;
            ControlDay20();
            Assert15(Case20(t).Failure==Day,"start persistent shortfall");
            Day+=91;ControlDay20();
        }

        internal static void Check20()
        {
            var c=Fresh15(0);c.Enable7(false);c.Day=10;
            int k=0,v=24;
            foreach(int t in new[]{k,v})c.TestMaturity65(t,60000000,-10000000);
            c.ControlDay20();
            Assert15(c.Case20(k).Phase==Phase20.Warning && c.Case20(v).Phase==Phase20.Warning,"warning");
            c=Reload15(c,"warning");
            c.Day=Math.Max(c.Case20(k).Deadline,c.Case20(v).Deadline);c.ControlDay20();
            foreach(int t in new[]{k,v})
            {
                var a=c.Accounts[t];
                Assert15(c.Case20(t).Phase==Phase20.Workout && a.Unpaid73==0 && a.Journal.Count(e=>Aid20(e)>0)==1,"one grant");
                Assert15(c.Room20(t,c.AnnualWages(t),c.Single20(t)+1,0)!=null &&
                    c.Room20(t,c.Limit20(t)+1,1,1)!=null && c.Room20(t,c.AnnualWages(t)-1,1,0)==null,"limits");
            }
            Assert15(!c.Borrow232(c.Local232(),true).Ok,"bank");
            var healthy=Fresh15(0);healthy.Day=6;
            healthy.TestMaturity65(v,6000000,-1000000);healthy.ControlDay20();
            healthy.Adjust14(v,100000000);healthy.PayWages65(v,false);
            healthy.Day=healthy.Case20(v).Deadline;healthy.ControlDay20();
            Assert15(healthy.Case20(v)==null && healthy.Accounts[v].Journal.Sum(Aid20)==0,"warning resolved without support");
            c=Reload15(c,"control");c.ControlDay20();
            Assert15(c.Accounts[k].Journal.Count(e=>Aid20(e)>0)==1,"no second grant");
            c.TestMaturity65(v,60000000,-10000000);
            c.Fail20(k);
            Assert15(c.Case20(k).Phase==Phase20.Demotion && c.Case20(v).Phase==Phase20.Finish &&
                c.Khl7().Contains(k) && c.Lower7(v),"play to end");
            var leaving=c.ContractsOf41(v).Select(p=>p.Id).ToArray();
            Assert15(leaving.Length>=10,"fixture roster");
            c=Reload15(c,"finish");
            c.End20();
            Assert15(c.Suspended16(v) && c.Case20(v).Phase==Phase20.Paused && !c.StaffDeals.Any(d=>d.Club==v) &&
                !c.ContractsOf41(v).Any() && c.Fixtures7(v,c.SeasonYear).Length==0 &&
                c.Players.Count(p=>leaving.Contains(p.Id) && p.Team<0 && !p.Signed)==leaving.Length &&
                c.Lower7(k) && c.Case20(k).Strict && c.Case20(k).Phase==Phase20.Workout && c.Accounts[k].Unpaid73==0,"first August");
            c=Reload15(c,"paused");
            c.Fail20(k);
            Assert15(c.Case20(k).Phase==Phase20.Finish && c.BudgetPct20(c.Case20(k))==75 &&
                c.SinglePct20(c.Case20(k))==7,"strict failure");
            c.End20();
            Assert15(c.Lower7(v) && c.Case20(v).NewOwner && c.Suspended16(k) && c.Club==k &&
                c.Fixtures7(v,c.SeasonYear).Length>0 && c.Fixtures7(k,c.SeasonYear).Length==0,"second August");
            c=Reload15(c,"owner");c.End20();
            Assert15(c.Lower7(k) && c.Case20(k).NewOwner && c.Club==k && c.Offices7.Count()==84,"third August");
            Console.WriteLine("PASS warning, limits, FIFO, KHL to VHL, bankruptcy, season off, return and reload");
        }

        internal static void Licence20()
        {
            var c=ThreeYears16();
            c.HearingDate16(1,15);c.HearingDate16(3,1);c.HearingDate16(3,15);
            c.HearingDate16(4,15);
            Assert15(c.Case20(0)!=null && c.Approved7().K.Contains(0),"no bypass");
            c.ControlDay20();c.Validate65();
            Assert15(c.FundDebt16(0)==0 && c.Accounts[0].Unpaid73==0,"fund repayment");
            Console.WriteLine("PASS insolvency hearing, fund repayment");
        }
    }
}
