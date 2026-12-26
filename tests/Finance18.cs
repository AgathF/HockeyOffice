using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Finance18
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/finance18-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                foreach(string mode in args)
                {
                    if(mode=="calendar")Career.CalendarTest18();
                    else if(mode=="market")Career.Margins18();
                    else if(mode=="window")Career.WindowTest18();
                    else if(mode=="queue")Career.PaidQueue18();
                    else if(mode.EndsWith(".xml"))Career.Continue18(mode);
                    else if(Directory.Exists(mode))Career.Copies18(mode);
                    else throw new ArgumentException(mode);
                }
                Console.WriteLine("PASS "+Rosters15.Root);return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        // Test harness only. Keep the same intervention date when reopening a test slot.
        [ThreadStatic] static int? startB18;
        partial void PaidWindow18(ref int firstDay){firstDay=startB18??int.MaxValue;}

        internal static void PaidQueue18()
        {
            startB18=0;
            try{QueueTest16();LoanTest16();}
            finally{startB18=null;}
        }

        internal static void WindowTest18()
        {
            foreach(bool b in new[]{false,true})
            foreach(long cash in new long[]{0,200000,500000})
            {
                startB18=b?(int?)0:null;
                try
                {
                    var c=Fresh15(0);c.CutsTest16();c.Day=28;c.Adjust14(0,-1000000);
                    Assert15(c.ApplyFund16(c.Local232(),500000,true).Applied,"submit");
                    c.DecideFundDay16();c.DecideFundDay16();
                    Assert15(c.Fund16.Reserved==500000 && c.FundPlaces18(0,2026)==1 &&
                        c.Fund16.Free==499500000 && c.FundDebt16(0)==0,"open request");
                    c=Reload15(c,"held"+b+cash);c.InitFund16();
                    c.Day=30;c.TestMaturity65(0,500000,cash);c.PayWages65(0,false);
                    c.SettleFundDay16();c.SettleFundDay16();
                    c=Reload15(c,"issued"+b+cash);c.SettleFundDay16();
                    long issue=500000-cash;
                    int count=b && issue==0?0:1;
                    Assert15(c.Fund16.Reserved==0 && c.Fund16.Free==FundSeed16-issue &&
                        c.FundDebt16(0)==issue && c.FundPlaces18(0,2029)==count && c.FundPlaces18(0,2030)==0 &&
                        c.Accounts[0].Unpaid73==0 && !c.ApplyFund16(c.Local232(),1,true).Applied &&
                        c.Fund16.Journal.Count(x=>x.Source=="seed")==1,"one application and place");
                    c.BalanceTest16($"B={b} places={count} issued={issue}");
                }
                finally{startB18=null;}
            }
        }

        internal static void Margins18()
        {
            var c=Fresh15(0);
            for(int i=0;i<7;i++)c.Advance();
            foreach(int t in c.Khl7())
            {
                var v=c.Calendar18(t);
                var s=v.Sheets.Last();
                var q=c.SnapshotFor62(t).Cash17;
                Console.WriteLine($"{t} low={v.Low/1000000} cash={v.Cash/1000000} gap={q.Gap/1000000} first={v.First} salary={s.Signed/1000000} ads={c.Finance65[t].Bills.Where(x=>x.Source=="ad").Sum(x=>x.Value)/1000000} beforeAug={v.Events.Where(x=>x.Day<August(c.SeasonYear+1)).Sum(x=>x.Net)/1000000+v.Cash/1000000}");
            }
        }

        internal static void CalendarTest18()
        {
            var c=Fresh15(0);
            foreach(int t in c.Khl7())
            {
                var b=c.Finance65[t];var p=Terms65.All[t];
                var league=b.Bills.Single(x=>x.Source=="league");
                var v=c.Calendar18(t);
                long first=b.Bills.Where(x=>x.Source=="owner" || x.Source=="region").Sum(x=>x.Value);
                Assert15(first==p.Core && p.Currency=="RUB" && league.Value+league.Held16==p.League &&
                    v.Farm==c.Reserved14(t) && v.Low==v.Cash-v.Reserve &&
                    v.Free==Math.Max(0,v.Cash-v.Reserve) &&
                    v.Events.Count(x=>x.What==league.Title && x.Net==league.Value)==1,"schedule "+p.Id);
            }
            int club=11;
            Console.WriteLine("Unmodified KHL positive strict margins on day 0: "+
                string.Join(",",c.Khl7().Where(i=>c.Calendar18(i).Free>0)));
            var book=c.Finance65[club];var a=c.Accounts[club];
            var dates=book.Bills.Where(x=>x.Source=="region" || x.Source=="owner").ToArray();
            Assert15(dates.Length==8 && dates.GroupBy(x=>x.Due).Count()==4 && dates.Sum(x=>x.Value)==1080000000,"split CF1");
            var before=c.Calendar18(club);
            var model=Fresh15(0);
            long start=model.Money(club);
            var prices=model.Accounts[club];
            int old=prices.Ticket;
            model.SetPrices6(club,3);
            long noDeal=model.Calendar18(club).Low;
            model.ChooseDeals6(club,3);
            var ad=model.Finance65[club].Bills.Where(x=>x.Source=="ad" && x.Remaining>0).ToArray();
            int delayed=model.Decide63(club);
            Assert15(start==model.Money(club) && delayed<0 && noDeal==before.Low,"no advance, defer investment");
            Console.WriteLine($"K11 ticket {old}/{prices.Ticket} signed ads {ad.Sum(x=>x.Remaining)} next {ad.Select(x=>x.Due).DefaultIfEmpty(-1).Min()} low {noDeal}/{model.Calendar18(club).Low} project {delayed}");
            int n=a.Journal.Count;
            var shifted=dates.OrderBy(x=>x.Due).First();
            int due=shifted.Due;
            shifted.Due=Career.August(c.SeasonYear+1)-1;
            var delay=c.Calendar18(club);
            Assert15(delay.Receipts==before.Receipts && delay.Low<=before.Low &&
                c.Money(club)==before.Cash && a.Journal.Count==n,"delay without new income");
            shifted.Due=due;
            Console.WriteLine($"K11 opening reserve {before.Reserve} low {before.Low} delay {delay.Low} first {before.First}/{delay.First}");
            // An alternate confirmation date on an isolated model. Pay a confirmed
            // claim once at its later date. A non-renewal preserves the earned bill.
            var early=new CashCalendar18{Until=35,Cash=50};
            var late=new CashCalendar18{Until=35,Cash=50};
            foreach(var x in new[]{early,late})
            {
                x.Add(0,0,-10,"arrears");x.Add(x==early?12:13,1,100,"confirmed");
                x.Add(12,5,-95,"salary");x.Add(28,5,-15,"salary");x.Close(0);
            }
            Assert15(early.Reserve==20 && early.Free==30 && late.Reserve==105 && late.Short==55 &&
                late.First==12 && early.Receipts==late.Receipts && late.Costs==early.Costs,"same day priority");
            var paid=c.Finance65[club].Bills.Where(x=>x.Source=="owner").OrderBy(x=>x.Due).First();
            int day=paid.Due;paid.Due+=5;c.Day=day;c.Payments65(club);
            Assert15(paid.Paid==0,"delayed");
            c.Day+=5;c.Payments65(club);c.Payments65(club);
            Assert15(paid.Paid==paid.Value && paid.LastPayment==day+5 && a.Journal.Count(x=>x.Trace65.Contract==paid.Contract)==1,"single delayed posting");
            var d=new Sponsor6{Name="Control",Slot=1,Annual=12000000,From=c.SeasonYear,Until=c.SeasonYear,Start=0};
            var bills=new List<Bill65>();
            Terms65.Sponsor(bills,club,c.SeasonYear,d);
            long earned=bills.Sum(x=>x.Value);
            Terms65.Sponsor(bills,club,c.SeasonYear+1,d);
            Assert15(earned==d.Annual && bills.Sum(x=>x.Value)==earned,"no renewal, accrued preserved");
            d.Until++;
            Terms65.Sponsor(bills,club,c.SeasonYear+1,d);
            Assert15(bills.Sum(x=>x.Value)==2*earned,"signed next year once");
            c=Fresh15(0);
            int team=4;
            c.Adjust14(team,3000000000);c.Changed62(team);
            var snap=c.SnapshotFor62(team);
            var offer=snap.Roster.First(x=>x.NextTerm41==0 && x.ContractEnd41==snap.Year+1 && x.Wage>4 && x.ReturnDay<=c.Day);
            var next=snap.Cash17.Calendar.Sheets.Last();
            // Hold position coverage fixed. The old wage will expire.
            next.Missing[Side18(offer.Position)]=0;
            next.Vacancies=next.Missing.Sum(x=>Math.Max(0,x))*3*Million41;
            long same=c.Added18(team,next,offer,offer.Wage,null,true);
            long less=c.Added18(team,next,offer,offer.Wage-1,null,true);
            Assert15(same==offer.Wage*Million41 && less==same-Million41,"expiring wage "+same+" "+less+" "+offer.Wage);
            next.Missing[Side18(offer.Position)]=1;next.Vacancies+=3*Million41;
            Assert15(c.Added18(team,next,offer,offer.Wage,null,true)==same-3*Million41,"one vacancy");
            Assert15(c.Room17(snap,offer,offer.Wage,0,renewal:true),"affordable renewal");
            snap.Cash17.Calendar.Low=0;
            Assert15(!c.Room17(snap,offer,offer.Wage,0,renewal:true) &&
                !c.Room17(snap,offer,offer.Wage-1,0,renewal:true),"no free renewal");
            var player=c.Players.First(x=>x.Team<0 && !x.Retired);
            var bid=new AgentOffer{PlayerId=player.Id,Wage=48,Years=2,Due=3,Club=team};
            c.AgentOffers.Add(bid);
            var held=c.Calendar18(team);
            Assert15(held.Sheets.All(x=>x.Offers==48000000),"bid wage once");
            c.AgentOffers.Remove(bid);
            Assert15(c.Calendar18(team).Sheets.All(x=>x.Offers==0),"withdrawal");
            c=Fresh15(0);
            foreach(int t in new[]{11,13,17})
            {
                c.Adjust14(t,3000000000);c.Changed62(t);
                int project=c.Decide63(t);
                Console.WriteLine($"model investment {t} project {project} free {c.Calendar18(t).Free}");
            }
            Assert15(new[]{11,13,17}.Any(x=>c.SiteData63(x).LastOrder==c.Day),"solvent project");
            Console.WriteLine($"PASS 22 CF1, equal totals {early.Free}/{late.Short}, maturity, renewal {same}/{less}, bids, investment");
        }

        static string Stamp18(Career c)
        {
            return string.Join("|",c.Offices7.Select(t=>t+"/"+c.Money(t)+"/"+c.Accounts[t].Unpaid73+"/"+c.Accounts[t].Accrued+
                "/"+c.Accounts[t].Journal.Count+"/"+c.FundDebt16(t)+"/"+c.Offices62.Find(o=>o.Team==t)?.Board17?.Sequence))+
                "|"+c.Fund16.Free+"|"+c.Fund16.Reserved+"|"+string.Join(",",c.Transactions41.Select(d=>d.Day+"/"+d.Player+"/"+d.Kind+"/"+d.Wage+"/"+d.Fee))+
                "|"+string.Join(",",c.Fund16.Requests.Select(r=>r.Contract+"/"+r.Approved+"/"+r.Issued+"/"+r.Reserved));
        }

        internal static void Continue18(string path)
        {
            var c=Saves.Read(path);
            Assert15(c.Room==null && c.Active65,"single");
            var copy=Reload15(c,"paired-"+Guid.NewGuid().ToString("N"));
            Assert15(Stamp18(c)==Stamp18(copy),"before reload");
            c.Advance();copy.Advance();
            c.Validate65();copy.Validate65();
            Assert15(Stamp18(c)==Stamp18(copy) && c.Calendar18(11).Reserve==copy.Calendar18(11).Reserve,"after reload");
            Console.WriteLine("PASS continuous "+c.Day+" calendar "+c.Calendar18(11).Reserve);
        }

        internal static void Copies18(string dir)
        {
            foreach(string item in new[]{"K1-0","K1-30","K1-300","K1-330","K1-695","K1-1061","K1-1366","K1-1396","K1-1426","K1-1460","N1-1460"})
            {
                var c=Saves.Read(Path.Combine(dir,item+".xml"));
                c.Validate65();
                foreach(int t in item.StartsWith("N")?new[]{8,11,15,16}:new[]{11,13,17})
                {
                    var v=c.Calendar18(t);
                    var b=c.Finance65[t];
                    var p=c.Project65(t,35).Plan;
                    long gap=c.Suspended16(t)?0:c.SnapshotFor62(t).Cash17.Gap;
                    Console.WriteLine($"{item} {t} cash {v.Cash} near {p.Low-p.Bids} low {v.Low} at {v.LowDay} reserve {v.Reserve} first {v.First} {v.Risk.What} farm {v.Farm} fine {v.PotentialFine} annualGap {gap} arrears {c.Accounts[t].Unpaid73}");
                    if(c.Suspended16(t))Assert15(!v.Events.Any(x=>x.What=="аренда на матч" || x.What=="следующие сборы, оценка" && c.FieldFor7().Paused16.Contains(t) && c.Review7Now?.Plan==null),"dormant");
                }
            }
            foreach(bool b in new[]{false,true})
            {
                startB18=b?(int?)1091:null;
                try
                {
                    var c=Saves.Read(Path.Combine(dir,"K3-1091.xml"));
                    var q=c.QuoteFund16(11,FundMax16);
                    Console.WriteLine($"K3 B={b} day={c.Day} eligible={q.Amount} places={q.Count} need={q.Gap} backing={q.Backing} free={c.Fund16.Free} {q.Denial}");
                    while(c.Day<1095)c.Advance();
                    c.BalanceTest16("K3");
                    var r=c.Requests16(11).FirstOrDefault(x=>x.Year==c.SeasonYear);
                    foreach(var x in c.Fund16.Requests.Where(x=>x.Day>=1091))
                        Console.WriteLine($"queue {b} {x.Team} {x.Day} {x.Approved} {x.Issued} {x.Debt}");
                    Console.WriteLine($"K3 B={b} day={c.Day} asked={r?.Day} approved={r?.Approved} issued={r?.Issued} arrears={c.Accounts[11].Unpaid73} free={c.Fund16.Free} debt={c.FundDebt16(11)}");
                    Assert15((!b && r==null) || (b && r!=null && r.Issued>0 && c.FundPlaces18(11,c.SeasonYear)==2),"K3 result");
                    c=Reload15(c,"k3-"+b);
                    c.InitFund16();c.SettleFundDay16();c.BalanceTest16("K3 reloaded "+b);
                }
                finally{startB18=null;}
            }
        }
    }
}
