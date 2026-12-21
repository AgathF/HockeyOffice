using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;

namespace HockeyOffice
{
    internal static class CheckEconomy41
    {
        static int checks;
        internal static void Verify(bool ok,string name)
        {
            if(!ok) throw new Exception("FAIL "+name);
            Console.WriteLine("OK "+(++checks)+" "+name);
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                if(args.Length!=1 || !Directory.Exists(args[0])) throw new Exception("Supply a private test directory");
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.GetFullPath(args[0]));
                Application.EnableVisualStyles();
                var c=Career.New(1,42191);
                c.EconomyCases41(args[0]);
                using(var f=new Office(i=>Path.Combine(args[0],"g41-"+i+".xml")))
                {
                    f.Show();Application.DoEvents();
                    f.CheckBudgetG41(args[0]);f.Close();
                }
                Console.WriteLine("PASS G4.1 "+checks);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void CheckBudgetG41(string dir)
        {
            pages.SelectedTab=economyPage;
            section=8;
            RenderEconomy();
            Application.DoEvents();
            CheckEconomy41.Verify(game!=null && economyBody.Controls.Count>0 && game.BudgetText41(game.Club).Contains("Зарплаты основы"),"Windows budget view");
            using(var bmp=new Bitmap(Width,Height))
            {
                DrawToBitmap(bmp,new Rectangle(Point.Empty,Size));
                bmp.Save(Path.Combine(dir,"budget.png"));
            }
        }
    }

    public partial class Career
    {
        internal void EconomyCases41(string dir)
        {
            Action<bool,string> check=CheckEconomy41.Verify;
            var leivo=FindPro("sim100024");
            var lp=Package41.Read(leivo);
            check(lp.Guarantee==70000000 && lp.Base==20000000 && leivo.TopThreeBonus41==0 &&
                DealText41(leivo).Contains("70") && MinimumOffer41(leivo,1,2,2)>=70,"Leivo 20 + 50 = 70, UI and AI");
            check(Players.Count(x=>x.TermsG41?.Url!=null)==64,"64 dated amounts");
            check(FindPro("sim100347").Wage==30 && FindPro("khl42766").Wage==45,"inclusive sum, no second ad");
            check(FindPro("korotky").AgeIn(2026)==21 && FindPro("sim100314").TermsG41.FarmRub==4800000,"age and alternate VHL rate");
            var ad=leivo.TermsG41;
            long old=Limits41(4,registered:true).Cap;
            ad.SponsorAd=50;
            check(Package41.Read(leivo).Club==20000000 && Limits41(4,registered:true).Cap==old,"payer is independent of cap");
            ad.QualifiedAd=50;
            check(Limits41(4,registered:true).Cap==old-50000000,"qualified marketing only");
            var moved=Limits41(Club,leivo,registered:true);
            check(moved.Payroll-AnnualWages(Club)==70000000 && moved.Cap-Limits41(Club,registered:true).Cap==70000000,"sponsor and exemption stay with old club");
            ad.SponsorAd=ad.QualifiedAd=0;
            var ads=Players.Where(x=>x.Team==3 && x.OpeningCommercial>0).ToArray();
            var cap=Limits41(3,registered:true).Cap;
            foreach(var p in ads)p.TermsG41.QualifiedAd=p.OpeningCommercial;
            check(ads.Length>=2 && cap-Limits41(3,registered:true).Cap==50000000,"one shared marketing limit");
            foreach(var p in ads)p.TermsG41.QualifiedAd=0;
            Console.WriteLine("Opening (registered): "+string.Join(" ",Hockey.Teams.Select(t=>t+"="+Amount41(Limits41(t,registered:true).Cap))));
            check(Hockey.Teams.All(t=>Limits41(t,registered:true).Cap<=950000000 && Limits41(t,registered:true).Floor>=472500000),
                "initial registration");
            var reg=Registration41(Club,2026);
            var jan=new DateTime(2027,1,25);
            check(KhlRules41.Minimum(reg.AddDays(-1),reg)==0 && KhlRules41.Minimum(reg,reg)==472500000 &&
                KhlRules41.Minimum(reg.AddDays(1),reg)==472500000,"registration -1/0/+1");
            check(KhlRules41.Minimum(jan.AddDays(-1),reg)==472500000 && KhlRules41.Minimum(jan,reg)==472500000 &&
                KhlRules41.Minimum(jan.AddDays(1),reg)==0,"January 24/25/26");
            check(KhlRules41.Ceiling(KhlRules41.Year(new DateTime(2027,5,31)))==950 &&
                KhlRules41.Ceiling(KhlRules41.Year(new DateTime(2027,6,1)))==1000 && KhlRules41.Floor(2027)==600,"June rollover");
            var teen=new Player{Id="test20",Team=Club,Wage=18,Signed=true,BirthYear=2006,TwoWay=true};
            check(WindowG41(jan) && !WindowG41(jan.AddDays(1)) && WindowG41(new DateTime(2027,6,1)),"exchange deadline");
            check(Charge41(teen,2026,false,true)==0 && Charge41(teen,2027,false,true)==18000000 && Charge41(teen,2027,false,false)==0,"signed U20, two-way before registration");
            var known=FindPro("sim100314");
            check(Package41.Read(known,true).Club==4800000 && Package41.Read(known).Club==8000000,"VHL replaces, never stacks");
            var terms=Package41.Create(70,50,new PayTerms41{Extra=4,IndividualMax=5,TeamMax=3},false);
            check(terms.Base==16000000 && terms.Guarantee==70000000 && terms.Cap==70000000 && terms.BonusReserve==0,"guaranteed supplements vs conditional maxima");
            var own=Players.Where(p=>p.Team==Club && p.Position=="Нападающий").OrderByDescending(x=>x.Overall).First();
            int original=own.Wage;
            var hidden=Players.First(x=>x.Team>=0 && x.Team!=Club && x.TermsG41?.Evidence=="model");
            check(VisibleWage41(hidden).Contains("–") && !VisibleWage41(own).Contains("–"),"private wage band");
            var salary=Accounts[Club].Accrued;AccrueRoster();ReviewPayroll();
            check(Accounts[Club].Accrued==salary && own.Wage==original,"no second payroll or forced raise");
            var pro=new Player{Id="projection",Attributes=new[]{80,80,80,80,80,80},Team=Club,Position="Нападающий",Overall=80,Ceiling=95,Wage=4,BirthYear=2006,ContractEnd41=2030,Years=4};
            var prospect=PriceG41(pro,Club);
            pro.Wage=145;pro.BirthYear=1989;pro.Ceiling=80;
            var veteran=PriceG41(pro,Club);
            Console.WriteLine("Projected transfers "+prospect.Transfer+" / "+veteran.Transfer);
            check(prospect.Transfer>prospect.Fair && prospect.Surplus>0 && veteran.Transfer<0,"prospect surplus / veteran liability");
            var defence=new Production41{Games=35,Ice=35*1200,Takes=110,Recovers=96,Short=3000};
            var keeper=new Production41{Games=35,Ice=35*3500,Saves=940,Against=60};
            check(defence.Performance(new Player{Position="Защитник"},false)>0 &&
                keeper.Performance(new Player{Position="Вратарь"},false)>0,"defensive work and saves without points or wins");
            var fair=MarketWage(own);own.Rhythm=99;own.Fatigue=95;
            check(fair==MarketWage(own),"short form isolated");own.Overall+=3;
            check(MarketWage(own)>fair && own.Wage==original,"growth reprices next contract only");
            own.Overall-=3;own.Rhythm=50;own.Fatigue=0;
            var ask=RenewalAsk41(own,2,1);
            check(Renew41(own,2,ask-1,1).Contains("Встречное"),"renewal counter");
            string reply=Renew41(own,2,ask,1);
            check(own.NextWage41==ask && own.Wage==original && !Renew41(own,2,ask,1).Contains("Вступит"),"one future renewal "+reply);
            var free=Players.Where(p=>p.Team<0 && !p.Retired && p.Position=="Нападающий").OrderByDescending(p=>p.Overall).First();
            int bid=Math.Min(240,Math.Max(65,Demand41(free,Club,2,2,false)*2));
            const int signing=0;
            var before=Limits41(Club);
            check(SubmitFreeAgentOffer(free,Club,1,2,2).Contains("не согласовал") && !AgentOffers.Any(o=>o.PlayerId==free.Id && o.Club==Club),"lowball rejected");
            var forecast=Limits41(Club,free,null,bid,signing);
            var money=Money(Club);
            reply=Offer(free,bid,2,2,0,signing);
            Console.WriteLine(reply);
            check(AgentOffers.Any(o=>o.PlayerId==free.Id && o.Due==Day+2),"two-day competition");
            int rival=Hockey.Teams.Where(t=>t!=Club).First(t=>{
                int value=Demand41(free,t,2,1,false)+14;
                SubmitFreeAgentOffer(free,t,value,2,1,automatic:true);
                return AgentOffers.Any(o=>o.PlayerId==free.Id && o.Club==t);
            });
            var bids=AgentOffers.Where(o=>o.PlayerId==free.Id).ToList();
            check(bids.Count==2 && bids.All(o=>o.Due==Day+2) && Ranked(free,bids,Day+2).Count==2,"two eligible bidders, shared deadline");
            Advance();
            check(free.Team<0 && AgentOffers.Any(o=>o.PlayerId==free.Id),"decision postponed");
            Advance();
            check(free.Team==Club && free.Wage==bid && Money(Club)==money,"FA signed without upfront payment");
            check(Limits41(Club).Cap==forecast.Cap && Limits41(Club).Payroll==forecast.Payroll &&
                Limits41(Club).Payroll-before.Payroll==bid*Million41,"forecast matches actual payroll");
            check(Cooling41(free) && !BuyingPrice(free,2).Available,"no immediate resale");
            int count=Transactions41.Count;
            Player get=null,give=null;
            foreach(var a in Players.Where(x=>x.Team>=0 && x.Team!=Club && x.Position=="Нападающий" && x.AgeIn(2026)>22 && !x.TwoWay))
            {
                var b=Players.FirstOrDefault(x=>x.Team==Club && x!=own && x!=free && x.Position==a.Position && !x.TwoWay &&
                    x.AgeIn(2026)>22 && Math.Abs(a.Overall-x.Overall)<4 && CanSwap(a,x) && SwapNeed41(a,x)<35 && RivalPremium(a,Club)==0);
                if(b!=null){get=a;give=b;break;}
            }
            check(get!=null,"eligible trade");
            int seller=get.Team;
            var post=Limits41(Club,get,give);
            var counterpart=Limits41(seller,give,get);
            long combined=Money(Club)+Money(seller);
            int fee=Math.Max(4,SwapNeed41(get,give)+3);
            Console.WriteLine(Preview41(get,give,0,0,0,fee));
            reply=ProposeSwap(get,give,fee);
            check(get.Team==Club && give.Team==seller && Transactions41.Count==count+1 && Transactions41.Last().Other==give.Id,"one exchange "+reply);
            check(Money(Club)+Money(seller)==combined && Limits41(Club).Cap==post.Cap && Limits41(seller).Cap==counterpart.Cap &&
                Departures41.Any(d=>d.Summer && d.Certified && d.Retained>0),"both caps, cash and prior accrual");
            var actual=Transactions41.Last();
            check(actual.CashAfter==actual.CashBefore-fee*Million41 && actual.SellerCashAfter==actual.SellerCashBefore+fee*Million41 && actual.PayrollAfter==post.Payroll && actual.Actor=="менеджер","bilateral settlement and actor");
            Console.WriteLine("Exchange RUB "+actual.Fee*Million41+" | cash "+actual.CashBefore+" -> "+actual.CashAfter+" | cap "+actual.Before+" -> "+actual.After+" | seller "+actual.SellerBefore+" -> "+actual.SellerAfter);
            check(Hockey.Teams.All(t=>Money(t)==Accounts[t].OpeningMillions*Million41+Accounts[t].Journal.Sum(e=>e.Net)),"money matches journal");
            var slot=Path.Combine(dir,"case.xml");
            Saves.Write(this,slot);
            var copy=Saves.Read(slot);
            check(copy.Transactions41.Count==Transactions41.Count && copy.Limits41(Club).Cap==post.Cap &&
                copy.Money(Club)==Money(Club) && copy.FindPro(own.Id).NextWage41==ask && copy.FindPro(free.Id).Wage==bid &&
                copy.FindPro(leivo.Id).Wage==70 && copy.SeasonPay41.Count==SeasonPay41.Count,"save and load");
            copy.Advance();
            check(copy.Accounts[Club].Journal.All(e=>e.Signing==0 && e.Bonus==0),"no signing bonus after load");
            var limitCase=copy.FindPro(get.Id);
            var sold=copy.FindPro(give.Id);
            check(copy.SwapIssue41(sold,limitCase,0)?.Contains("28 дней")==true,"immediate reverse refused after reload");
            int saveDay=copy.Day;
            copy.Day=actual.Day+28;
            var reverse=copy.TradeCase419(sold,limitCase);
            Console.WriteLine("Forward fee "+fee+" / reverse minimum "+reverse.Minimum+" after 28 days");
            check(!copy.Cooling41(limitCase) && reverse.Minimum>=-fee,"repriced reverse has no automatic profit");
            copy.Day=saveDay;
            var baseline=copy.Limits41(Club,registered:true);
            copy.Day=(reg-Fixture.Start).Days;
            var oldWages=copy.Players.Where(x=>x.Team==Club && x!=limitCase).ToDictionary(x=>x,x=>x.Wage);
            foreach(var pair in oldWages) pair.Key.Wage=pair.Key.OpeningCommercial+1;
            var budget=copy.Limits41(Club,registered:true);
            check(copy.Issue41(Club,null,limitCase)?.Contains("90%")==true && budget.Floor<472500000,"floor prevents release");
            foreach(var pair in oldWages)pair.Key.Wage=pair.Value;
            check(copy.Limits41(Club).Cap==baseline.Cap,"registration including retained salary");
            copy.Day=(new DateTime(2026,12,10)-Fixture.Start).Days;
            var departure=copy.DepartureFor41(copy.FindPro(own.Id),5000000);
            check(departure.EligibleSeverance==5000000 && departure.Certified,"severance and accrued obligation");
            copy.Day=3;
            copy.OtherPayroll[Club]=1000;
            check(copy.Issue41(Club,null).Contains("Потолок"),"cap diagnostic");
            check(copy.Issue41(Club,limitCase,limitCase,250,2)!=null,"registration rejected at cap");
            Day=Schedule(SeasonYear).Last().Day;
            regular41.Clear();
            regular41[leivo.Id]=new Production41{Goals=20,Assists=40,Games=59};
            var extras=own.TermsG41;
            extras.TeamMax=4;extras.IndividualMax=5;extras.PointsTarget=25;
            regular41[own.Id]=new Production41{Goals=10,Assists=15,Games=51};
            long cash=Money(Club);
            SettleExtras41(false);SettleExtras41(true,Club);SettleExtras41(false);SettleExtras41(true,Club);
            check(!ContractPolicy42.Bonuses && Money(Club)==cash && own.PaidBonus41==0,"legacy bonus fields cannot create a payment");
            long initial=Money(leivo.Team);
            TopBonus41();TopBonus41();
            check(Money(leivo.Team)==initial && leivo.PaidBonus41==0 && leivo.Wage==70,"Leivo 70, no conditional award");
            Saves.Write(this,Path.Combine(dir,"top.xml"));
            var top=Saves.Read(Path.Combine(dir,"top.xml"));top.TopBonus41();
            check(top.Money(leivo.Team)==initial && top.FindPro(leivo.Id).PaidBonus41==0,"top-3 persisted");
            copy.Day=Day;copy.regular41.Clear();
            for(int i=1;i<=3;i++)copy.regular41["other"+i]=new Production41{Goals=80};
            copy.regular41[leivo.Id]=new Production41{Goals=50};
            copy.TopBonus41();
            check(copy.FindPro(leivo.Id).PaidBonus41==0,"fourth receives nothing");
            var expiring=top.FindPro(own.Id);
            int end=expiring.ContractEnd41;
            top.Day=(new DateTime(2027,6,1)-Fixture.Start).Days;
            top.ReviewDeals41();
            int decisions=top.Transactions41.Count;top.ReviewDeals41();
            check(top.Transactions41.Count==decisions && top.SalaryFloor==600 && top.SalaryCap==1000 &&
                (end==2027 ? expiring.Wage==ask && expiring.NextWage41==0 : expiring.NextWage41==ask),"June renewal once");
            check(top.FindPro("khl19034").Wage==60 && top.FindPro("khl19034").OpeningCommercial==0,"no carryover of included ad");
        }
    }
}
