using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Integration419
    {
        static int passed;
        internal static void Verify(bool ok,string detail)
        {
            if(!ok)throw new Exception(detail);
            Console.WriteLine("OK "+(++passed)+" "+detail);
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                if(args.Length<1)throw new ArgumentException("Supply an isolated folder");
                string home=Directory.CreateDirectory(args[0]).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                if(args.Contains("window"))
                {
                    Application.EnableVisualStyles();
                    using(var office=new Office(i=>Path.Combine(home,"desk-"+i+".xml")))
                    {
                        office.Show();Application.DoEvents();
                        office.Windows419(home);office.Close();
                    }
                }
                else
                {
                    var c=Career.New(20,42191);
                    c.Career419(home);
                    c.Decisions419();
                    Career.New(20,42191).CrossTrade419();
                }
                Console.WriteLine("PASS 0.41.9 checks "+passed); return 0;
            }
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void Windows419(string home)
        {
            var p=game.Players.First(x=>x.Team==game.Club && !x.Relief);
            var target=game.Players.First(x=>x.Team>=0 && x.Team!=game.Club && !x.Retired && x.Position==p.Position);
            var msg=new ClubMessage {Sender=Hockey.Clubs[target.Team], PlayerId=p.Id, OfferedId=target.Id,Subject="Предложение обмена", Day=game.Day};
            game.Inbox.Add(msg);
            foreach(string screen in new[]{"swap","renew","counter"})
            {
                if(screen=="swap")OpenSwap(target);
                if(screen=="renew")OpenRenewal41(p);
                if(screen=="counter")OpenCounter(msg);
                Application.DoEvents();
                var f=Desks.Last();
                foreach(int n in new[]{100,125})
                {
                    if(n==125){f.Scale(new SizeF(1.25f,1.25f));f.Font=new Font(Font.FontFamily,Font.Size*1.25f);}
                    Application.DoEvents();
                    string text=string.Join(" ",Labels419(f));
                    Integration419.Verify(text.Contains(screen=="renew"?"Запрос агента":"Место под потолком") &&
                        text.Contains(screen=="renew"?"следующий сезон":"2027/28"),screen+" forecast "+n);
                    using(var bmp=new Bitmap(f.Width,f.Height))
                    {
                        f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));
                        bmp.Save(Path.Combine(home,screen+n+".png"));
                    }
                }
                f.Close();
            }
            Integration419.Verify(game.Transactions41.Count==0,"windows do not execute transactions");
        }
        static System.Collections.Generic.IEnumerable<string> Labels419(Control parent)
        {
            yield return parent.Text;
            foreach(Control child in parent.Controls)foreach(string text in Labels419(child))yield return text;
        }
    }
    public partial class Career
    {
        internal void Career419(string folder)
        {
            Action<bool,string> check=Integration419.Verify;
            var played=CreateMatch(Club,1,new[]{Style,SystemFor(1)},new Player[2],true,7501);
            while(played.Period<3)if(!PlayPeriod(played))throw new Exception("friendly");
            var sk=played.Squad.First(x=>!x.Goalie && x.IceSeconds>0 && played.TeamAt(x.Side)==Club);
            var p=FindPro(sk.Id);
            MarketWage(p);
            var initial=Observe41(p,Club);
            check(initial.Games==0 && initial.Seconds==0 && initial.LoggedK==sk.IceSeconds && initial.Practice==0,
                "friendly counts once for development and never as an official game");
            int count=p.Progress33.Appearances;double before=p.Fatigue,credit=p.MinutesCredit;
            MatchLoad(played);MarketSummary(p);PriceG41(p,Club);MarketSummary(p);RenewalAsk41(p,2,1);
            check(p.Progress33.Appearances==count && before==p.Fatigue && credit==p.MinutesCredit,"no second exposure, development or load");
            var forecast=Limits41(Club);long accrued=Accounts[Club].Accrued;
            AccrueRoster();CheckFinanceDay41();CheckFinanceDay41();
            check(Accounts[Club].Accrued==accrued && forecast.Payroll==AnnualWages(Club),"no second payroll");
            var training=Players.First(x=>x.Team==Club && x.Ceiling>x.Overall && x.ReturnDay<=Day && !x.Retired);
            Prescribe418(training,2);
            for(int d=0;d<11;d++)Advance();
            check(LastAccrual41==Day && Day==11 && training.Progress33.Practices>0,"11 days with training and AI market dates");
            check(Transactions41.Select(x=>x.Id).Distinct().Count()==Transactions41.Count && Hockey.Teams.All(t=>
                Money(t)==Accounts[t].OpeningMillions*Million41+Accounts[t].Journal.Sum(x=>x.Net)), "cash and distinct decisions after advances");
            Console.WriteLine("days=11 decisions="+Transactions41.Count+" bids="+AgentOffers.Count+
                " AI="+Transactions41.Count(x=>x.Actor=="ИИ")+" completed AI swaps="+Transactions41.Count(x=>x.Kind=="обмен"));
            var slot=Path.Combine(folder,"career.xml");Saves.Write(this,slot);
            var copy=Saves.Read(slot);
            int entries=copy.Transactions41.Count;long payroll=copy.Accounts[Club].Accrued;
            copy.AccrueRoster();copy.CheckFinanceDay41();
            check(copy.Transactions41.Count==Transactions41.Count && payroll==Accounts[Club].Accrued && payroll==copy.Accounts[Club].Accrued &&
                copy.FindPro(training.Id).Intensity418==2 && copy.FindPro(training.Id).Progress33.Practices==training.Progress33.Practices &&
                copy.Limits41(Club).Cap==Limits41(Club).Cap,"reload keeps wages, training and event IDs");
            check(copy.SeasonPay41.GroupBy(x=>x.Team+"/"+x.Player).All(x=>x.Count()==1) &&
                copy.SeasonPay41.Where(x=>x.Team==Club).Sum(x=>x.Cost)==payroll,"one player line per team, accrued to rouble");
            // Play only one scheduled official match on a detached branch of this career.
            var fixture=copy.Schedule(2026).First(x=>x.Home==Club || x.Away==Club);
            copy.Day=fixture.Day;
            var official=copy.OfficialMatch(1,fixture.Home,fixture.Away,null).GetAwaiter().GetResult();
            var shifts=official.Squad.Where(x=>official.TeamAt(x.Side)==Club && x.Played && x.IceSeconds>0).ToArray();
            check(official.Stage==1 && !official.Forfeit && shifts.Length>0 && official.Units418.Length==8,"one official match with G3 units");
            bool ok=true;
            foreach(var shift in shifts)
            {
                var player=copy.FindPro(shift.Id);
                var view=copy.Observe41(player,Club);
                copy.MarketWage(player);copy.MarketWage(player);
                ok&=view.Games==1 && view.Seconds==shift.IceSeconds && view.Power==shift.PowerSeconds &&
                    view.Kill==shift.KillSeconds && view.Power+view.Kill<=view.Seconds;
            }
            check(ok && shifts.Sum(x=>x.KillSeconds+x.PowerSeconds)>0,"official KHL seconds and PP/PK exactly once");
            var subject=copy.FindPro(shifts.OrderByDescending(x=>x.KillSeconds+x.PowerSeconds).First().Id);
            var current=copy.PriceG41(subject,Club);
            subject.Progress33=null;
            check(copy.PriceG41(subject,Club).Fair==current.Fair && copy.Observe41(subject,Club).Games==1,"missing legacy practice is neutral");
            var farm=copy.FindPro(training.Id);
            var log=farm.Log33(SeasonYear);
            double raw=copy.Observe41(farm,Club).Practice;
            log.SecondsM+=60*160;double mhl=copy.Observe41(farm,Club).Practice;
            log.SecondsV+=60*160;double vhl=copy.Observe41(farm,Club).Practice;
            check(vhl>mhl && mhl>raw,"VHL / MHL experience with no additional KHL minutes");
            int price=copy.MarketWage(farm);
            var minutes=copy.Observe41(farm,Club);
            string replay=Path.Combine(folder,"official.xml");Saves.Write(copy,replay);
            var restored=Saves.Read(replay);var r=restored.FindPro(farm.Id);
            check(restored.MarketWage(r)==price && restored.Observe41(r,Club).Seconds==minutes.Seconds &&
                restored.Observe41(r,Club).Power==minutes.Power && restored.Transactions41.Count==entries,"reload of official sheets does not double stats or transfers");
        }
        // Control for payroll and rating. Each AI has a surplus in a different position.
        internal void CrossTrade419()
        {
            Action<bool,string> check=Integration419.Verify;
            Func<int,string,Player> surplus=(t,pos)=>{
                var skaters=Players.Where(p=>p.Team==t && !p.InSystem && !p.Relief && !p.Retired && p.Position!="Вратарь").ToArray();
                var x=skaters.First(p=>p.Position==pos && p.TermsG41.Evidence=="model" && !p.TwoWay);
                foreach(var q in skaters)q.Overall=q.Position==pos?86:64;
                x.BirthYear=1999;x.Overall=81;x.Wage=24;x.ContractEnd41=FinanceYear41+1;x.Years=1;
                return x;
            };
            var d=surplus(0,"Защитник");var f=surplus(1,"Нападающий");
            var proposed=TradeCase419(d,f);
            Console.WriteLine("AI cross-role, bilateral change "+(-proposed.Seller.Required).ToString("F2")+" / "+(-proposed.Buyer.Required).ToString("F2")+" | "+(SwapIssue41(d,f,0)??"eligible"));
            check(proposed.Seller.Required<0 && proposed.Buyer.Required<0 && proposed.Fits(0),"both clubs gain by filling different holes");
            int count=Transactions41.Count;
            check(ExchangeDepth(new[]{d,f}) && d.Team==1 && f.Team==0 && Transactions41.Count==count+1 && Transactions41.Last().Actor=="ИИ","AI accepts mutually beneficial exchange once");
            check(!ExchangeDepth(new[]{d,f}) && Transactions41.Count==count+1,"no instant AI loop");
        }
        internal void Decisions419()
        {
            Action<bool,string> check=Integration419.Verify;
            var local=Players.Where(x=>x.Team==Club && x.Position=="Нападающий").OrderByDescending(x=>x.Overall).ToArray();
            var other=Players.Where(x=>x.Team==1 && x.Position=="Нападающий").OrderByDescending(x=>x.Overall).ToArray();
            var closed=other.First(x=>PrivatePay41(x) && Best(x)==null);
            int saved=closed.Wage;closed.Wage=21;double quote=PriceG41(closed,Club).Club;double exact=PriceG41(closed,Club,true).Club;string band=VisibleWage41(closed);
            closed.Wage=40;
            check(band==VisibleWage41(closed) && quote==PriceG41(closed,Club).Club && Package41.Read(closed,payer:Club).Club==40000000,"same hidden wage range, actual ledger still exact");
            check(PriceG41(closed,Club,true).Club<exact,"approval checks the real contract before commitment");
            closed.Wage=saved;
            var talent=FindPro("sim100112");var vet=FindPro("sim100448");
            var before=Transactions41.Count;
            var offer=TradeCase419(talent,vet);
            string failed=ProposeSwap(talent,vet,5);
            check(talent.Team!=Club && vet.Team==Club && Transactions41.Count==before && offer.Minimum>5,"Ufa keeps prospect, no public rejected offer");
            Console.WriteLine("Ufa-CSKA "+offer.Minimum+" / "+offer.Maximum+" | "+failed);
            double sale=Assess419(talent.Team,talent,vet).Required;
            talent.Fatigue=100;talent.Rhythm=1;talent.Log33(SeasonYear).Acute=5;
            check(Assess419(talent.Team,talent,vet).Required==sale,"temporary form cannot reduce rights price");
            var model=FindPro("sim100448");int guarantee=model.Wage;
            model.BirthYear=2003;model.Overall=76;model.Ceiling=92;
            int market=MarketWage(model),ask=RenewalAsk41(model,2,1);
            double trade=PriceG41(model,Club).Club;
            model.Overall=85;
            int risen=MarketWage(model),renew=RenewalAsk41(model,2,1);
            Console.WriteLine("growth "+market+" -> "+risen+", renewal "+ask+" -> "+renew+", guarantee "+guarantee);
            check(risen>market && renew>ask && PriceG41(model,Club).Club>trade && model.Wage==guarantee,"growth changes market and renewal only");
            var basePrice=PriceG41(model,Club);
            regular41[model.Id]=new Production41 { Games=48, Ice=48000, Goals=23, Assists=30, Shots=150,Team=Club };
            var strong=PriceG41(model,Club);int successful=RenewalAsk41(model,2,1);
            model.LastHonour41=SeasonYear;
            check(strong.Fair>basePrice.Fair && PriceG41(model,Club).Fair>strong.Fair && successful>renew &&
                model.Wage==guarantee,"performance and achievement affect new terms");
            model.ContractEnd41=FinanceYear41+1;
            double single=PriceG41(model,Club).Surplus;
            model.ContractEnd41+=2;
            check(PriceG41(model,Club).Surplus>single,"more years of favourable control");
            model.BirthYear=1989;model.Wage=145;
            double decline=PriceG41(model,Club).Club;
            model.ContractEnd41-=2;
            check(PriceG41(model,Club).Club>decline,"long overpriced veteran contract is a liability");
            var player=local[0];var wing=other[1];
            foreach(var q in local){q.Profile31.Map="3?3???";q.Overall=79;}
            foreach(var q in Farm.Where(x=>x.Team==Club && x.Position==player.Position))q.Overall=61;
            player.Overall=wing.Overall=90;player.Profile31.Map="?3????";
            var report=new Report {PlayerId=wing.Id,ReadyDay=Day,Author="Test",Span=4};
            Reports.Add(report);Observe31(wing,report);
            report.Scan31.Map="3?3???";int costWing=ReplacementG41(player,wing);
            report.Scan31.Map="?3????";int costCentre=ReplacementG41(player,wing);
            Console.WriteLine("same OVR 90 wing / centre "+costWing+" / "+costCentre);
            check(costWing>costCentre && costCentre<=1,"role-specific replacement among forwards");
            var viewed=Sporting418(wing,Club);var outsider=Sporting418(wing,3);
            check(viewed.Permanent==null && viewed.Base==null && viewed.Positions=="?3????" && outsider.Positions=="??????",
                "observer isolation, no private arrays in projected snapshot");
            var package=other.Take(3).ToArray();foreach(var q in package)q.Overall=63;
            var weak=DepthSet419(Club,player,package);
            check(weak.Cost>0 && Math.Abs(weak.Cost-DepthSet419(Club,player,package.Reverse().ToArray()).Cost)<.00001,"three bench players cannot replace a star by summing their ratings");
            bool duplicate=false;try{DepthSet419(Club,player,new[]{wing,wing});}catch(ArgumentException){duplicate=true;}
            check(duplicate,"reject duplicate in group quote");
            check(Assignment419.Best(new double[,]{{100,99},{97,1}})==196,"a multi-role player takes one slot");
            var bid=BuyingPrice(player,1);
            check(bid.Value<=Math.Max(0,-Assess419(1,null,player).Required) && bid.Value<=Math.Max(0,Cash[1]-ProtectedFunds(1)),"buyer protects reservation and cash");
            var bidCase=TradeCase419(wing,player);
            check(!bidCase.Fits(bidCase.Minimum-1) && !bidCase.Fits(bidCase.Maximum+1),"two-sided decision limits");
            var q1=SwapQuote(wing,player,80,2);
            check(q1.Accept>=80 && q1.Ask>=q1.Accept,"negotiations cannot undercut reservation");
            var same=Plan419(Club);
            check(same.Win!=Plan419(1).Win && same.Youth!=Plan419(1).Youth,"club goals differ");
        }
    }
}
