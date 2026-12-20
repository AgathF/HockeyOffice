using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    // Synthetic snapshots only. No simulated games and no transport.
    internal static class Rc6Finance
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static void Inspect(Career c,Manager who)
        {
            int t=c.Club;
            string team=Hockey.Clubs[t];
            var a=c.Accounts[t];
            c.Day=3;
            c.StaffDeals.RemoveAll(x=>x.Role==5 && x.Club==t);
            Check(c.FinanceSignal64()==null,"vacancy · "+team);
            int entries=a.Journal.Count;
            FinanceFixture64.Prepare(c);
            long cash=c.Money(t);
            var signal=c.FinanceSignal64();
            Check(signal?.Key=="finance-budget" && signal.Body.Contains(ClubMoney86.Unit(t)) &&
                signal.Body.Contains(c.BudgetDate86(t)) && signal.Options.Any(x=>x.Action=="budget") &&
                signal.Options.Any(x=>x.Action=="sponsors") && signal.Options.Any(x=>x.Detail.Contains("учредитель")),
                "reserve, emergency support and sponsor · "+team);
            Console.WriteLine(signal.Body+"\r\n"+signal.Options.First(x=>x.Action=="sponsors").Detail);
            Check(c.FinanceSignal64().Signature==signal.Signature && c.Money(t)==cash &&
                a.Journal.Count==entries,"no duplicate commitment · "+team);
            int prior=a.RescueYear73;
            a.RescueYear73=c.SeasonYear;
            Check(!c.FinanceSignal64().Options.Any(x=>x.Detail.Contains("учредитель")),"annual rescue limit · "+team);
            a.RescueYear73=prior;
            c.Post23(t,5).Until=c.Day;
            Check(c.FinanceSignal64()==null,"expired contract · "+team);
            c.Post23(t,5).Until=c.Day+365;
            c.Cash[t]=a.LastCash=2000;
            c.Day=Career.August(2026)+52;
            Check(c.FinanceSignal64()==null,"no issue · "+team);

            c.Day=(new DateTime(2027,4,19)-Fixture.Start).Days;
            var renewal=c.FinanceSignal64();
            Check(renewal!=null && renewal.Options.Count(x=>x.Action=="renew")==2,"renewal options · "+team);
            var first=renewal.Options.First(x=>x.Action=="renew");
            var p=c.Players.Single(x=>x.Id==first.PlayerId);
            Console.WriteLine(renewal.Subject+" · "+first.Detail);
            int role=c.RenewalRole64(p),ask=c.RenewalAsk41(p,1,role);
            Check(first.Years==1 && first.Detail.Contains(Hockey.Roles[role]) && first.Detail.Contains(ClubMoney86.Amount(t,ask*1000000L)) &&
                c.RenewalIssue86(p,1,ask,role)==null && p.NextWage41==0,"live quote, no signing · "+team);
            p.WaiverUntil=c.Day+2;
            Check(c.FinanceSignal64()?.Options.Any(x=>x.PlayerId==p.Id)!=true,"waivers remove prior option · "+team);
            p.WaiverUntil=0;
            if(!Nhl82.Is(t))return;

            c.Day=c.Fixtures7(t,2026).First(x=>x.Home==t && x.Day>Career.August(2026)+90 && c.NhlStage82(x)>0).Day-1;
            a.PassYear=2026;
            a.PricePlan=0;
            a.Ticket=4200;
            a.Retail6.DelegatePrices=false;
            a.Retail6.AutoStock=false;
            for(int i=1;i<=5;i++)
                a.Journal.Add(new ClubEntry{Day=c.Day-i,Crowd=1000,Price=2000,Capacity=c.Capacity(t)});
            var gate=c.FinanceSignal64();
            Check(gate!=null && gate.Options.Any(x=>x.Action=="tickets") && a.Ticket==4200,
                "tariff consultation without changing the sale price");
            var option=gate.Options.First(x=>x.Action=="tickets");
            Console.WriteLine(option.Detail);
            a.PricePlan=1;
            var project=c.FinanceSignal64();
            Check(project!=null && project.Options.Any(x=>x.Action=="projects") && a.Work<0,
                "eligible project, no advance");
            Console.WriteLine(project.Body+"\r\n"+project.Options.First(x=>x.Action=="projects").Detail);
            a.PricePlan=0;
            var next=c.HomeDates6(t).Single(x=>x.Item1.Day==gate.GateDay);
            int rate=new[]{.85,.90,1.10,1.15}.Select(v=>25*(int)Math.Round(a.Ticket*v/25))
                .Single(x=>option.Detail.Contains("→ "+ClubMoney86.Cash(t,x)));
            var terms=new Rates232(rate,a.Food,a.Drink,a.ParkingFee,a.PricePlan,a.Discount);
            Check(c.Prices232(c.Owner232(who),terms,true).Applied,"manager confirms a tariff");
            var f=next.Item1;
            c.Day=f.Day;
            var forecast=c.Preview6(t,f,next.Item2,rate);
            var game=new PeriodGame { Home=t,Away=f.Away,Day=f.Day,Stage=next.Item2,Period=3,Score=new[]{1,2} };
            cash=c.Money(t);
            c.SettleGate(game);
            c.SettleGate(game);
            var actual=a.Journal.Single(x=>x.Day==f.Day && x.Capacity>0);
            var review=c.GateReview64(new StaffThread64 { Key=gate.Key,GateDay=gate.GateDay });
            Check(actual.Price==rate && actual.Detail6.Expected==forecast.Crowd &&
                actual.Detail6.ExpectedGate==forecast.Tickets && actual.Net==c.Money(t)-cash &&
                review.Contains(ClubMoney86.Cash(t,actual.Tickets)) && c.GateReview64(null)=="",
                "prepared gate posted once · expected/actual crowd "+forecast.Crowd+"/"+actual.Crowd+
                " · ticket revenue "+ClubMoney86.Cash(t,forecast.Tickets)+"/"+ClubMoney86.Cash(t,actual.Tickets));
        }

        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                string home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                if(string.IsNullOrEmpty(home) || !Directory.Exists(home))
                    throw new InvalidOperationException("Run the isolated RC6 study.");
                var members=CoopChecks.People(3);
                members[0].Club=0;
                members[1].Club=NhlRules82.Team("CHI");
                members[2].Club=Registry7.Lower.First();
                var slot=Path.Combine(home,"finance-"+Guid.NewGuid().ToString("N")+".hcoop");
                using(var session=Session.Create(slot,3,false,members,4204))
                {
                    Check(!session.Lan,"in-memory session");
                    foreach(var who in session.Model.Room.Members)
                        session.Model.AsManager(who.Club,()=>Inspect(session.Model,who));
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
