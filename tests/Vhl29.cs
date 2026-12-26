using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Vhl29
    {
        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=System.Text.Encoding.UTF8;
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Directory.CreateDirectory("artifacts/depth29-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                if(args.Length==0)Career.Verify29(root);
                else if(args[0]=="ui")
                {
                    CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
                    Application.EnableVisualStyles();
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    using(var office=new Office(i=>Path.Combine(root,"case"+i+".xml"),openingSeed:42191))
                    {
                        office.ShowInTaskbar=false;office.Opacity=0;office.Show();Application.DoEvents();
                        office.CheckPayUi29(root);office.Close();
                    }
                }
                else if(args[0]=="review")
                {
                    for(int i=1;i<args.Length;i+=2)
                        Saves.Read(Path.GetFullPath(args[i])).Review29(int.Parse(args[i+1]));
                }
                else if(args[0]=="inspect")
                {
                    for(int i=1;i<args.Length;i+=3)
                        Saves.Read(Path.GetFullPath(args[i])).Inspect29(int.Parse(args[i+1]),args[i+2]);
                }
                else if(args[0]=="replay" && args.Length==4)
                    Saves.Read(Path.GetFullPath(args[1])).Replay29(int.Parse(args[2]),int.Parse(args[3]),root);
                else throw new ArgumentException("Expected ui / review / inspect / replay.");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void CheckPayUi29(string root)
        {
            var sample=Career.NewOffice31(22,42191,true);
            Player SelectAgent(Career c,int t)=>c.Players.FirstOrDefault(p=>p.Team<0 && c.Domestic82(t,p) && !p.InSystem && !p.Retired &&
                !p.JuniorRights && !p.Relief && c.Block87(p,t)==null);
            int team=sample.Vhl7().First(t=>SelectAgent(sample,t)!=null);
            Activate(team==22?sample:Career.NewOffice31(team,42191,true),Path.Combine(root,"ui.xml"));
            ApproachPlayer(SelectAgent(game,team));
            Application.DoEvents();
            if(Selected==null || !wage.Enabled || wage.Minimum!=.6m || wage.Increment!=.1m || wage.DecimalPlaces!=1)
                throw new InvalidDataException("Market editor");
            wage.Value=.6m;years.Value=2;
            if(!terms.Text.Contains("1,2 млн ₽"))throw new InvalidDataException("Decimal preview "+terms.Text);
            var active=game.Players.First(p=>p.Team==game.Club && !p.Relief && !p.InSystem && !p.JuniorRights);
            OpenRenewal41(active);
            Application.DoEvents();
            var view=Desks.Last();
            var cash=view.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<NumericUpDown>().Single(x=>x.Maximum==250);
            if(cash.Increment!=.1m || cash.DecimalPlaces!=1)throw new InvalidDataException("Renewal editor");
            cash.Value=12.7m;
            if(!cash.Text.Contains("12,7"))throw new InvalidDataException("RU input");
            view.Close();
            Console.WriteLine("PASS market and renewal editors, ru-RU");
        }
    }

    public partial class Career
    {
        internal static void Verify29(string root)
        {
            void Check(bool ok,string s)
            {
                if(!ok)throw new InvalidDataException(s);
                Console.WriteLine("OK "+s);
            }
            Career Load(Career world,string name)
            {
                string slot=Path.Combine(root,name+".xml");
                Saves.Write(world,slot);
                return Saves.Read(slot);
            }
            var c=Fresh15(0);
            int t=c.Club;
            var free=c.Players.Where(p=>p.Team<0 && c.Domestic82(t,p) && p.Position=="Нападающий" &&
                    !p.Retired && !p.InSystem && !p.JuniorRights && p.AgeIn(c.SeasonYear)>21 &&
                    c.Available15(p) && !c.Reserved85(p.Id))
                .First(p=>c.Quote(p,t,false,2,0,0).Accept<13 && c.BuyingIssue(p,t,p.Team,13,2,0,0,0,3)==null);
            var offer=Order.Local(c,"offer",free.Id).Salary29(-1,12.7m,2,0);
            long start=c.AnnualWages(t);
            long withOffer=c.Limits41(t,free,null,offer.Amount,cut29:offer.Cut29).Payroll;
            Check(withOffer==start+12700000 && DeskCommands231.Cost21(offer).Contains("25.4") &&
                Decision231.Estimate(c,offer).Result.Ok && c.AnnualWages(t)==start,"exact preview, no debit");
            var invalid=Order.Local(c,"offer",free.Id).Salary29(-1,12.7m,2,0).Confirmed();
            invalid.Arg="10";
            Check(!Rules23.Allowed(invalid,false,"act"),"reject malformed precision");
            invalid.Arg="3";invalid.Club=Nhl82.First;
            Check(!Rules23.Allowed(invalid,true,"act"),"domestic precision cannot modify NHL offers");
            Check(!Rules23.Allowed(Order.Local(c,"offer",free.Id).Salary29(-1,.5m,1,0).Confirmed(),false,"act"),"minimum");
            var reply=Decision231.Local(c,offer.Confirmed());
            Check(reply.Ok && c.AgentOffers.Any(o=>o.PlayerId==free.Id && o.Rub29==12700000) &&
                c.AnnualWages(t)==start,"two-day offer "+reply.Text);
            c=Load(c,"offer");
            Check(c.Storage21==2 && c.AgentOffers.Single(o=>o.PlayerId==free.Id).Rub29==12700000 &&
                c.Calendar18(t).Sheets.First().Offers==12700000,"pending offer reload, exact reserve");
            c.Advance();c.Advance();
            var hired=c.Players.Single(p=>p.Id==free.Id);
            Check(hired.Team==t && Package41.Read(hired).Club==12700000 && c.VisibleWage41(hired)=="12.7" &&
                c.WageRub29(hired,c.FinanceYear41+1)==12700000 && c.Transactions41.Any(d=>d.Player==hired.Id &&
                d.Kind=="свободный агент" && d.PayrollAfter-d.PayrollBefore==12700000),"actual contract and next year");
            var own=c.Players.First(p=>p.Team==t && p!=hired && p.AgeIn(c.FinanceYear41)>=22 &&
                p.ContractEnd41>c.FinanceYear41 && c.RenewalAsk41(p,1,0)<180 &&
                c.RenewalIssue86(p,1,c.RenewalAsk41(p,1,0)+1,0,5)==null);
            int ask=c.RenewalAsk41(own,1,0),from=own.ContractEnd41;
            long basePay=Package41.Read(own).Club,next=c.FutureCap41(t,from);
            long agreed=ask*Million41+500000;
            var renew=Order.Local(c,"renew",own.Id).Salary29(t,ask+.5m,1,0);
            Check(Decision231.Estimate(c,renew).Result.Ok && Decision231.Local(c,renew.Confirmed()).Ok &&
                c.WageRub29(own,from)==agreed && c.FutureCap41(t,from)-next==agreed &&
                Package41.Read(own).Club==basePay,"future extension, present salary unchanged");
            c=Load(c,"renew");
            own=c.Players.Single(p=>p.Id==own.Id);
            Check(c.WageRub29(own,from)==agreed && Package41.Read(c.Players.Single(p=>p.Id==free.Id)).Club==12700000,
                "signed deal and extension reload");
            c.ActivateExtension64(own,from);
            Check(Package41.Read(own).Club==agreed && own.NextCut29==0,"extension activation");
            c=Fresh15(22);
            t=c.Club;
            int offers=c.AgentOffers.Count;
            c.StaffVhl29(t);
            Check(c.AgentOffers.Count==offers && !c.YouthOffers9.Any(o=>o.Buyer==t),"manager control");
            Check(c.OverPlan29(31,Math.Max(c.AnnualWages(31),c.LowerBudget15(31))+Million41) &&
                !c.OverPlan29(31,c.AnnualWages(31)),"VHL AI rejects growth over budget but can reduce expenses");
            var junior=c.Youth41.First(p=>p.Owner9<0 && p.AgeIn(c.SeasonYear)>=18 && p.Registered9 &&
                c.YouthDepth9(p) && c.ConsentYouth9(t,p) && c.CanRegister(t,p) && c.YouthTenths29(t,p)==8 &&
                c.YIssue9(t,p,"youthBid")==null);
            string id=junior.Id;
            long cash=c.Money(t),price=c.YouthCost9(junior)*Million41;
            Check(c.YDecision9(t,id,"youthBid").Ok && !c.YDecision9(t,id,"youthBid").Ok,"one youth negotiation");
            c.Day++;c.YouthDayMarket9();
            Check(junior.Owner9==t && !c.YDecision9(t,id,"youthSign").Ok && c.Youth41.Contains(junior),"rights before contract");
            c.Day++;
            int years=c.YouthYears9(junior);
            long annual=c.AnnualWages(t);
            var result=c.YDecision9(t,id,"youthSign");
            Check(result.Ok && !c.YDecision9(t,id,"youthSign").Ok && c.Money(t)==cash-price-800000L*years/20 &&
                c.AnnualWages(t)==annual+800000 && c.Everyone31().Count(q=>q.Id==id)==1,"MHL 0.8, fee and mentors "+result.Text);
            c=Load(c,"entry");
            Check(c.AnnualWages(t)==annual+800000,"first salary reload");
            var roster=c.Players.Single(p=>p.Id==id);
            c.Day++;
            long before=c.Accounts[t].Accrued;
            c.AccrueRoster();
            long due=c.Accounts[t].Accrued;
            c.AccrueRoster();
            int y=c.FinanceYear41;
            Check(c.Line41(t,roster).Cost==Portion41(800000,(c.Date-KhlRules41.Start(y)).Days,KhlRules41.Days(y)) &&
                due>before && due==c.Accounts[t].Accrued,"one exact daily accrual");
            c.Mature65(t);
            long money=c.Money(t);
            c.PayWages65(t,false);c.PayWages65(t,false);
            Check(c.Money(t)==money-due && c.Accounts[t].Unpaid73==0,"one actual payment");
        }

        internal void Replay29(int t,int end,string root)
        {
            int start=Day,first=Transactions41.Count;
            int id=Registry7.VId(t);
            while(Day<end)
            {
                int day=Day;
                Advance();
                if(Day!=day+1)throw new InvalidDataException("Stopped on "+day);
                var bids=AgentOffers.Where(o=>o.Club==t).ToArray();
                var ready=Ready20(t);
                if(Day==start+1 || Day==end || Day%10==0 || bids.Length!=0 || YouthOffers9.Any(o=>o.Buyer==t))
                    Console.WriteLine("day {0} pool {1} bids {2} youth {3} annual {4} headroom {5} unpaid {6}",Day,
                        string.Join("/",FarmRoles.Select(r=>ready.Count(p=>p.Position==r))),string.Join("/",bids.Select(o=>o.Rub29)),
                        YouthOffers9.Count(o=>o.Buyer==t),AnnualWages(t),LowerBudget15(t)-AnnualWages(t),Accounts[t].Unpaid73);
            }
            var games=VhlGames.Where(g=>g.Day>start && (g.Home==id || g.Away==id)).ToArray();
            int losses=games.Count(g=>g.Forfeit24 && (g.A==g.B || (g.A==0?g.Home:g.Away)==id));
            Console.WriteLine("Own forfeits {0} of {1} games (including playoff)",losses,games.Length);
            foreach(var g in games.Where(g=>g.Forfeit24))Console.WriteLine("forfeit {0} {1}",g.Day,g.Reason15);
            Review29(start);
            var moves=Transactions41.Skip(first).Where(d=>Lower7(d.Buyer) &&
                (d.Kind=="свободный агент" || d.Kind=="первый договор")).ToArray();
            foreach(var d in moves.Where(d=>d.Buyer==t || d.Kind=="первый договор"))
                Console.WriteLine("move {0} {1} {2} {3}",d.Day,Hockey.Clubs[d.Buyer],d.Kind,d.PayrollAfter-d.PayrollBefore);
            string file=Path.Combine(root,"end.xml");
            Saves.Write(this,file);
            var loaded=Saves.Read(file);
            if(loaded.Day!=Day || Vhl7().Any(q=>AnnualWages(q)!=loaded.AnnualWages(q)))throw new InvalidDataException("Reload");
            Console.WriteLine("SUMMARY {0} {1}-{2}: club {3}/{4}, VHL {5}/{6}, FA {7}, sub-M {8}, first {9}, reload OK",
                Hockey.Clubs[t],start,Day,games.Count(g=>g.Forfeit24),games.Length,VhlGames.Count(g=>g.Day>start && g.Forfeit24),
                VhlGames.Count(g=>g.Day>start),moves.Count(d=>d.Kind=="свободный агент"),
                moves.Count(d=>d.Kind=="свободный агент" && d.PayrollAfter-d.PayrollBefore<Million41),moves.Count(d=>d.Kind=="первый договор"));
        }

        internal void Review29(int start)
        {
            foreach(var group in VhlGames.Where(g=>g.Day>start && g.Forfeit24)
                .GroupBy(g=>Registry7.VSlot(g.A==0?g.Home:g.Away)))
            {
                int t=group.Key;
                Console.WriteLine("{0} forfeits {1} {2} payroll {3} plan {4}, low35 {5}, funds {6}, parent {7}, state {8}",
                    Hockey.Clubs[t],string.Join("/",group.Select(g=>g.Day)),group.First().Reason15,
                    AnnualWages(t),LowerBudget15(t),Calendar18(t).Low35,Available14(t),Parent14(t),Case20(t)?.Phase);
            }
        }

        internal void Inspect29(int t,string pos)
        {
            foreach(var d in Transactions41.Where(d=>(d.Buyer==t || d.Seller==t) && d.Day>Day-115))
                Console.WriteLine("paid {0} {1} {2} {3} seller {4} {5} / {6}",d.Day,d.Kind,d.PayrollBefore,d.PayrollAfter,d.Seller,d.SellerBefore,d.SellerAfter);
            foreach(var p in Players.Where(p=>p.Team==t && p.ClubEntryDay>Day-115))
                Console.WriteLine("joined {0} {1} {2}",p.ClubEntryDay,p.Position,Package41.Read(p).Club);
            var pool=Ready20(t);
            Console.WriteLine("{0} {1:d} {2} {3} count {4} pay {5} budget {6} cash {7} room {8} unpaid {9} state {10}",Day,Date,Hockey.Clubs[t],
                pos,pool.Count(p=>p.Position==pos),AnnualWages(t),LowerBudget15(t),Money(t),YouthRoom9(t),Accounts[t].Unpaid73,Case20(t)?.Phase);
            var cal=Calendar18(t);
            Console.WriteLine("cash35 {0} low {1} available {2} head {3} plan {4} cap {5} charged {6} limit {7} M {8} spent {9} bids {10}",cal.Low35,cal.Low,Available14(t),cal.HeadPlan,AiLimit41(t),Cap73(t),Limits41(t).Cap,Limited20(t)?Limit20(t):0,Limited20(t)?Single20(t):0,Limited20(t)?Spent20(t):0,string.Join(" ",AgentOffers.Where(x=>x.Club==t).Select(x=>x.Wage)));
            Console.WriteLine("pool "+string.Join(" ",FarmRoles.Select(r=>r+" "+pool.Count(p=>p.Position==r)+"/"+Players.Count(p=>p.Team==t && p.Position==r))));
            var free=Players.Where(p=>p.Team<0 && p.Position==pos && !p.InSystem && !p.JuniorRights &&
                Available15(p) && !p.Relief && !Cooling41(p) && !Reserved85(p.Id) && Domestic82(t,p)).ToArray();
            var ok=free.Where(p=>CanRegister(t,p)).Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,0).Ask,Pay=Quote(p,t,false,1,0,2).Accept}).ToArray();
            Console.WriteLine("FA {0} register {1} ask<=3 {2} payable by wage {3}",free.Length,ok.Length,ok.Count(x=>x.Ask<=3),
                string.Join(" | ",ok.Where(x=>x.Pay<=6).GroupBy(x=>AgentFloor29(x.P,t,x.Pay,0)/1e6+"M "+(Issue41(t,x.P,null,x.Pay,1,automated:true,cut29:EntryCut29(x.P,t,x.Pay,0))??"OK")).Select(g=>g.Count()+" "+g.Key)));
            Console.WriteLine("Sub-million candidates "+ok.Count(x=>AgentFloor29(x.P,t,x.Pay,0)<Million41));
            var juniors=Youth41.Where(p=>p.Position==pos && p.Owner9<0 && p.Registered9 && p.AgeIn(SeasonYear)>=18 && YouthDepth9(p)).ToArray();
            Console.WriteLine("MHL {0} threshold {1}",juniors.Length,juniors.Count(p=>MarketRating36(t,p)+YouthTrust9(p)>=67));
            StaffVhl29(t);
            Console.WriteLine("proposals "+string.Join(" ",AgentOffers.Where(o=>o.Club==t).Select(o=>o.Rub29+" "+AgentIssue42(Players.Find(p=>p.Id==o.PlayerId),o))));
        }
    }
}
