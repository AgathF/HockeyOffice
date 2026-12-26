using System;
using System.IO;
using System.Linq;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Promotion21
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/entry21-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                Console.WriteLine(Rosters15.Root);
                if(args.Length==0){Career.Desk21();Career.Unit21();}
                bool follow=args.FirstOrDefault()=="follow";
                foreach(string file in args.Skip(follow?1:0))
                {
                    var c=Saves.Read(file);
                    c.Replay21(follow);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        // In-process views only. No listener or client.
        internal static void Desk21()
        {
            int t=Registry7.Slot(105);
            var people=CoopChecks.People(2);people[0].Club=t;
            using(var pair=HockeyOffice.Session.Create(Path.Combine(Rosters15.Root,"two.hcoop"),2,false,people,5126))
            {
                var c=pair.Model;
                var m=c.Room.Members.First(a=>a.Club==t);var other=c.Room.Members.First(a=>a.Club!=t);
                c.Enable7(true);
                Assert15(c.History72.Count==0 && c.Window72(t).Length==3,"opening archive");
                var one=Projection.Personal(c,m,0);var two=Projection.Personal(c,other,0);
                Assert15(one.Leagues24.CanSupport21 && one.Leagues24.Review.Contains("Сальдо за") &&
                    !two.Leagues24.CanSupport21 && !Wire.Json().Serialize(two).Contains("Сальдо за") &&
                    !Wire.Json().Serialize(one.League).Contains("Сальдо за"),"private forecast");
                var order=Order.Make(one,"license24","support21").Confirmed();
                order.Arg=one.Leagues24.LicenseKey16;
                Assert15(Rules23.Allowed(order,true,"act"),"common order");
            }
            Console.WriteLine("PASS two local manager projections");
        }

        internal static void Unit21()
        {
            int t=Registry7.Slot(105);
            var c=Fresh15(t);c.Enable7(true);
            bool Order(string id)=>Decision231.Local(c,c.LicenseOrder16(id)).Ok;
            Assert15(Order("support21") && c.File7(t).Wants && Order("bid"),"opening history and withdrawal");
            c.End20();
            // This summer test skips the matches. Supply one completed observation
            // and set its sporting mark so the average with both archive years is 75.
            var h=c.History72.Single(s=>s.Key==105);
            h.Played=58;
            double sport=225-c.Window72(t).Where(s=>s.Archive23).Sum(s=>s.Mark[1]);
            h.Mark=Enumerable.Repeat(74.99,7).ToArray();h.Mark[1]=sport;
            Assert15(!Order("support21"),"below threshold");
            h.Mark=Enumerable.Repeat(75d,7).ToArray();h.Mark[1]=sport;
            Assert15(c.Evaluate7(t).Index72==75,"exact threshold with archive");
            c.Enable7(false);
            Assert15(!Order("support21"),"fixed");
            c.Enable7(true);
            c.Adjust14(t,50*Million);
            Assert15(Order("bid") && !c.File7(t).Support21 && !c.Evaluate7(t).Ready,"no involuntary loan");
            var token=c.LicenseOrder16("support21");
            Assert15(Decision231.Local(c,token).Ok && !Decision231.Local(c,token).Ok && c.File7(t).Support21,"request, stale action");
            Assert15(Order("support21") && c.File7(t).Wants && !c.File7(t).Support21 && Order("bid") &&
                !c.File7(t).Wants && Order("support21"),"withdraw and reapply");
            // A signed contract, not an assumed renewal, covers a marginal case.
            var marginal=c.Evaluate7(t);
            Assert15(!marginal.Ready && marginal.Entry.Stress[2]<0 && marginal.Entry.Net[2]>0,"stress before signed contract");
            var deal=new Sponsor6{Name="Партнёр тестового клуба",Slot=2,Annual=20*Million,From=c.SeasonYear+1,
                Until=c.SeasonYear+3,Start=August(c.SeasonYear+1)};
            c.Accounts[t].Retail6.Deals.Add(deal);
            var quote=c.Evaluate7(t);
            Console.WriteLine(c.CaseText16(quote));
            Assert15(quote.Ready && quote.Entry.Approved && quote.Funds<quote.Plan && c.FundDebt16(t)==0,"support preview");
            Assert15(quote.Coverage21==quote.Plan && quote.Entry.Loan==(quote.Plan-quote.Funds)/4 &&
                quote.Entry.Region==quote.Entry.Total*40/100 && quote.Entry.Region+quote.Entry.Owner+quote.Entry.Loan==quote.Entry.Total,
                "only documented gap, integer split");
            long old=quote.Plan;
            quote.Plan+=80*Million;
            var risk=c.Forecast21(quote,true);
            Assert15(risk.Net[2]>=0 && risk.Stress[2]<0 && risk.Reason!=null,"downside is binding");
            quote.Plan=old;
            var held=new FundRequest16{Team=0,Reserved=c.Fund16.Free};
            c.Fund16.Requests.Add(held);
            Assert15(!c.Evaluate7(t).Ready,"reserved funds unavailable");
            c.Fund16.Requests.Remove(held);
            var linked=c.Vhl7().First(i=>c.LinkFor73(i)!=null);
            var farm=c.History72.Single(s=>s.Key==Registry7.Keys[linked]);
            farm.Played=58;farm.Mark=Enumerable.Repeat(100d,7).ToArray();
            c.ApplyAI21(c.Evaluate7(linked));
            Assert15(!c.File7(linked).Support21 && !c.Evaluate7(linked).Ready,"farm");
            var rival=c.Vhl7().First(i=>i!=t && c.LinkFor73(i)==null);
            var r=new Review7{Year=c.SeasonYear};
            foreach(int i in new[]{rival,t})r.Cases.Add(new Verdict7{Candidate=true,Team=i,Offered=true,Ready=true,
                Index72=i==t?78:77,Score=i==t?50:90});
            foreach(int i in new[]{0,1})
            {
                c.Finance65[i].Control=new Control20{Year=c.SeasonYear,Since=c.Day,Phase=Phase20.Demotion};
                r.Cases.Add(new Verdict7{Team=i});
            }
            c.Decide7(r);
            Assert15(r.Plan.K.Except(c.Khl7()).SequenceEqual(new[]{t}) && r.Plan.V.Contains(0) && r.Plan.V.Contains(1),"one place after two exits");
            foreach(int i in new[]{0,1})c.Finance65[i].Control=null;
            c.HearingDate16(1,15);c.HearingDate16(3,1);c.HearingDate16(3,15);
            Assert15(!Order("support21"),"deadline");
            c.HearingDate16(4,15);
            Assert15(c.Review7Now.Plan.K.Contains(t) && c.FundDebt16(t)==0,"conditional April approval");
            c=Reload15(c,"april");
            var broken=Saves.Read(Path.Combine(Rosters15.Root,"april.xml"));
            broken.File7(t).Overdue=5000000;
            broken.End20();
            Assert15(broken.Lower7(t) && broken.FundDebt16(t)==0 && !broken.Loans16(t).Any() &&
                broken.Accounts[t].Journal.Sum(Capital21)==0,"withdraw on final arrears");
            c.End20();
            Assert15(c.Member16(t) && c.Case20(t)==null && c.FundPlanOk16(t) && c.FundApprovals16(t,c.SeasonYear)==0 &&
                !c.Attempted16(t),"ordinary admission without emergency control");
            var entry=c.Loans16(t).Single();
            int y=c.SeasonYear;
            c.ApplyField7(c.FieldFor7());
            Assert15(c.Accounts[t].Journal.Sum(Capital21)==entry.Gap && c.FundDebt16(t)==entry.Issued &&
                c.FundService16(t,y)==0 && c.FundService16(t,y+1)==entry.Parts[0].Amount &&
                c.Finance65[t].Bills.Where(b=>b.From=="Региональная реклама КХЛ").Sum(b=>b.Value)==entry.Entry.Media,
                "one combined payment, grace period, media");
            c=Reload15(c,"entry");
            var tamper=c.Loans16(t).Single().Parts[0];
            tamper.Due++;
            bool rejected=false;
            try{c.Validate65();}catch(InvalidDataException){rejected=true;}
            tamper.Due--;
            Assert15(rejected,"bad maturity rejected");
            var other=Saves.Read(Path.Combine(Rosters15.Root,"entry.xml"));
            other.Finance65[t].Control=new Control20{Year=y,Since=other.Day,Phase=Phase20.Demotion};
            other.End20();
            Assert15(other.Lower7(t) && other.Agreement21(t)==null &&
                !other.Finance65[t].Bills.Any(b=>b.From=="Региональная реклама КХЛ") &&
                other.FundDebt16(t)==0 && other.Fund16.Journal.Where(e=>e.Contract==entry.Contract).Sum(e=>e.Amount)==0,
                "recovery settles principal and ends rights");
            c.Enable7(false);
            for(int i=0;i<4;i++)
            {
                c.End20();
                if(i==0)Assert15(c.Finance65[t].Bills.Where(b=>b.Source=="owner" || b.Source=="region").Sum(b=>b.Value)==entry.Entry.Base,
                    "new recurring budget replaces old amount");
                var d=c.Loans16(t).Single().Parts[i];
                c.Day=d.Due;
                long before=c.FundDebt16(t);
                if(i==0)
                {
                    c.Adjust14(t,0);c.Collect16(t);c.Day++;
                    Assert15(c.FundPastDue16(t)==d.Amount,"arrears");
                }
                c.Adjust14(t,500*Million);
                c.Collect16(t);c.Collect16(t);
                Assert15(c.FundDebt16(t)==before-d.Amount && d.Left==0,"repay once "+i);
                c.Validate65();
            }
            c=Reload15(c,"paid");
            Assert15(c.FundDebt16(t)==0 && c.Fund16.Journal.Where(e=>e.Contract==entry.Contract).Sum(e=>e.Amount)==0,"zero interest");
            Console.WriteLine("PASS thresholds, one place, applications, downside, refusal, grants, rights, four returns and reload");
        }

        internal void Replay21(bool follow)
        {
            Scan21();
            int t=Registry7.Slot(105);
            Assert15(Day+1==August(SeasonYear+1) && Dynamic7 && !Managed(t),"dynamic July");
            var r=Review7Now;
            var old=r.Cases.Single(a=>a.Team==t);
            Console.WriteLine("before "+old.Index72+" "+old.Reason+" plan "+old.Plan+" funds "+old.Funds);
            ApplyAI21(Evaluate7(t));
            var v=Evaluate7(t);
            Console.WriteLine("after "+v.Decision+" "+Details21(v.Entry));
            Assert15(v.Ready && v.Entry.Approved,"live candidate");
            r.Cases.Remove(old);r.Cases.Add(v);r.Plan=null;r.Summary=null;
            Decide7(r);
            Console.WriteLine("plan "+r.Summary);
            Assert15(r.Plan.K.Contains(t),"plan");
            Advance();
            Console.WriteLine("field "+SeasonYear+" "+LeagueName7(t)+" debt "+FundDebt16(t));
            Assert15(Member16(t) && FundDebt16(t)>0,"promoted");
            var copy=Reload15(this,"replay");
            SameJournal19(this,copy);
            Console.WriteLine("PASS July replay with new decision");
            if(follow)
            {
                copy.DelegateDepth=true;
                int start=copy.Day;
                for(int i=1;i<=60;i++)
                {
                    copy.Advance();
                    Assert15(copy.Day==start+i,"day "+i);
                    if(i%10==0)Console.WriteLine("day "+i+" cash "+copy.Money(t)+" payroll "+copy.AnnualWages(t)+
                        " late "+copy.Accounts[t].Unpaid73+" control "+copy.Case20(t)?.Phase);
                }
                var games=copy.SeasonMatches(copy.SeasonYear).Where(m=>m.Stage==1 && (m.Home==t || m.Visitors==t)).ToArray();
                var rights=copy.Finance65[t].Bills.Where(b=>b.From=="Региональная реклама КХЛ").Sum(b=>b.Paid);
                Console.WriteLine("matches "+games.Length+" tech "+games.Count(m=>m.Forfeit)+" rights "+rights);
                Assert15(games.Length>0 && rights>0 && copy.FundDebt16(t)==FundDebt16(t),"early season");
                SameJournal19(copy,Reload15(copy,"autumn"));
            }
        }

        internal void Scan21()
        {
            Console.WriteLine(Date+" K="+Khl7().Length+" dyn="+Dynamic7+" history="+History72.Count);
            foreach(var v in Vhl7().Select(Evaluate7).OrderByDescending(x=>x.Index72))
            {
                int t=v.Team;
                if(v.Index72<75 && t!=50 && t!=34 && !v.Ready)continue;
                Console.WriteLine("{0} {1} {2:0.00} {3} seats={4}/{5} pot={6} carry={7} funds={8} plan={9} gates={10} floor={11} region={12} {13} {14}",
                    t,Hockey.Clubs[t],v.Index72,string.Join("/",Average72(v,Window72(t)).Select(x=>x.ToString("0"))),v.Seats,v.MinSeats,v.Potential,
                    v.Finance16.Carry/Million,v.Funds/Million,v.Plan/Million,v.Receipts/Million,v.Floor/Million,t<Registry7.First?0:Registry7.Budget(t),v.Offered,v.Reason);
            }
        }
    }
}
