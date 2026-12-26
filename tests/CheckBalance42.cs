using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace HockeyOffice
{
    internal static class CheckBalance42
    {
        static readonly string root=Directory.CreateDirectory("artifacts/balance42-"+Wire.NewId()).FullName;
        internal static void Check(bool valid,string name)
        {
            if(!valid)throw new Exception(name);
            Console.WriteLine("OK "+name);
        }
        static Session Room(string path)=>Session.Create(path,3,false,Enumerable.Range(0,3).Select(i=>
            new Registration{Club=i,Name="office"+i,Pin="TEST"+i}).ToArray(),42191);
        static Authority Who(Session s,int i)=>s.Enter(i,"TEST"+i);
        static Response Call(Session s,Authority a,Query q)=>s.Handle(a,IpQuery.Parse(Wire.Json(),Wire.Json().Serialize(q)));
        static Overview View(Session s,Authority a)=>Call(s,a,new Query{Kind="sync"}).View;
        static Order Send(Session s,Authority a,Order o)
        {
            var r=Call(s,a,new Query{Kind="act",Command=o});
            if(!r.Result.Ok)throw new Exception(o.Kind+" "+r.Result.Text);
            return o;
        }
        static Order Offer(Session s,Authority a,Player p,int cash,int salary,int years=3,int role=1)
        {
            var o=Order.Make(View(s,a),"offer",p.Id);o.Amount=salary;o.Years=years;o.Seller=p.Team;
            o.Role=role;o.Fee=cash;o.Confirm=true;
            return Send(s,a,o);
        }
        static void Close(Session s,Authority a)=>Send(s,a,Order.Make(View(s,a),"skip").With(1,true));

        static void Competition()
        {
            string file=Path.Combine(root,"compete.hcoop");
            string id;Order second;
            using(var s=Room(file))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);var z=Who(s,2);
                var p=c.Players.Where(x=>x.Team==3 && c.Available42(x,3) && x.Position=="Нападающий")
                    .OrderBy(x=>x.Overall).First(x=>c.BuyingIssue(x,0,3,50,4,1,55,0)==null &&
                    c.BuyingIssue(x,1,3,50,4,1,64,0)==null && c.Protection42(3,new[]{x},Array.Empty<Player>())==null);
                id=p.Id;
                long start=c.Money(0)+c.Money(1)+c.Money(3);
                Offer(s,a,p,55,50,4);
                second=Offer(s,b,p,64,50,4);
                Check(c.LeagueBids24.Count==2 && p.Team==3 && start==c.Money(0)+c.Money(1)+c.Money(3),
                    "both bids on an AI player wait, no cash changes");
                Check(View(s,z).Offers.Length==0 && View(s,a).Offers.Single().Fee==55 &&
                    View(s,b).Offers.Single().Fee==64,"sealed bids");
                var leader=c.Ordered42().First().Buyer;
                c.LeagueBids24.Reverse();
                Check(leader==1 && c.Ordered42().First().Buyer==leader,"seller ranking independent of submission order");
            }
            using(var s=Session.Load(file))
            {
                var c=s.Model;var b=Who(s,1);var a=Who(s,0);
                Check(Call(s,b,new Query{Kind="act",Command=second}).Result.Repeat && c.LeagueBids24.Count==2,
                    "saved acceptance and command retry");
                Close(s,a);
                var ledger=c.Transactions41.Single(x=>x.Player==id);
                Check(ledger.Buyer==1 && ledger.Fee==64 && c.Players.Single(x=>x.Id==id).Team==1 &&
                    ledger.CashBefore-ledger.CashAfter==64000000 && ledger.SellerCashAfter-ledger.SellerCashBefore==64000000,
                    "higher valid compensation wins once, ledgers reconcile");
                Check(c.LeagueBids24.Count==0 && c.Cooling41(c.Players.Single(x=>x.Id==id)) &&
                    c.Inbox.Any(x=>x.PlayerId==id && x.Subject=="Сделка закрыта"),"loser informed, immediate resale blocked");
            }
        }

        static void Funds()
        {
            using(var s=Room(Path.Combine(root,"funds.hcoop")))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);
                var ps=c.Players.Where(x=>x.Team==3 && c.Available42(x,3) && x.Position=="Нападающий")
                    .OrderBy(x=>x.Overall).Where(x=>c.Protection42(3,new[]{x},Array.Empty<Player>())==null &&
                    c.BuyingIssue(x,1,3,40,4,1,70,0)==null).Take(2).ToArray();
                foreach(var p in ps)Offer(s,b,p,70,40,4);
                Offer(s,a,ps[0],52,40,4);
                Check(c.LeagueBids24.Count==3,"three overlapping proposals");
                c.Cash[1]=0;c.Accounts[1].Remainder=0;c.Reconcile(1);
                long total=c.Money(0)+c.Money(1)+c.Money(3);
                c.SettleLeague24();c.SettleLeague24();
                Check(ps[0].Team==0 && ps[1].Team==3 && c.Money(1)==0 && c.Transactions41.Count(d=>d.Player==ps[0].Id)==1 &&
                    !c.Transactions41.Any(d=>d.Player==ps[1].Id) && total==c.Money(0)+c.Money(1)+c.Money(3),
                    "stale budget, next bidder, no second debit or orphan registration");
            }
        }

        static void Capacity()
        {
            using(var s=Room(Path.Combine(root,"capacity.hcoop")))
            {
                var c=s.Model;var b=Who(s,1);
                var targets=c.Players.Where(x=>x.Team==3 && c.Available42(x,3) && x.Position=="Нападающий")
                    .OrderBy(x=>x.Overall).Where(x=>c.Protection42(3,new[]{x},Array.Empty<Player>())==null &&
                    c.BuyingIssue(x,1,3,40,4,1,70,0)==null).Take(2).ToArray();
                foreach(var p in targets)Offer(s,b,p,70,40,4);
                c.Cash[1]=100;c.Accounts[1].Remainder=0;c.Reconcile(1);
                long before=c.Money(1),seller=c.Money(3);
                Check(before==100000000 && c.LeagueBids24.Count==2,"cash for one of two transfers");
                c.SettleLeague24();c.SettleLeague24();
                Check(targets.Count(x=>x.Team==1)==1 && targets.Count(x=>x.Team==3)==1 &&
                    c.Money(1)==before-70000000 && c.Money(3)==seller+70000000 && c.LeagueBids24.Count==0,
                    "one affordable transfer settles, no overdraft, money conserved");
                // The same human player cannot be promised on opposite sides of approved packages.
                var approved=new LeagueBid24{Buyer=1,Seller=0,Approved=true,Take=new[]{new Leg24{Id="A"}},Give=new[]{new Leg24{Id="B"}}};
                c.LeagueBids24.Add(approved);
                Check(c.PromisedElsewhere42(new LeagueBid24{Buyer=2,Seller=1,Take=approved.Give,Give=Array.Empty<Leg24>()}),
                    "previously offered return player is already committed");
            }
        }

        static void Sale()
        {
            using(var s=Room(Path.Combine(root,"sale.hcoop")))
            {
                var c=s.Model;var b=Who(s,1);
                Player player=null;ClubBid bid=null;
                c.AsManager(1,()=>{
                    foreach(var p in c.Players.Where(x=>c.Available42(x,1)).OrderByDescending(x=>x.Overall))
                    {
                        bid=c.Offices7.Where(t=>!c.Managed(t) && !c.Lower7(t)).Select(t=>Decision231.SalePrice(c,p,t)).FirstOrDefault(d=>d.Available);
                        if(bid!=null){player=p;break;}
                    }
                });
                Check(player!=null,"AI buyer with a usable slot and approved funding");
                long before=c.Money(1),buyer=c.Money(bid.Buyer);
                Order sale()
                {
                    var o=Order.Make(View(s,b),"sell",player.Id);
                    o.Seller=bid.Buyer;o.Fee=bid.Value;o.Confirm=true;
                    return Send(s,b,o);
                }
                sale();
                var pending=View(s,b).Offers.Single();
                Check(player.Team==1 && pending.Approved24 && pending.Sender23==1 && c.Money(1)==before,"sale waiting for end of day");
                Send(s,b,Order.Make(View(s,b),"recall",pending.Id));
                Check(c.LeagueBids24.Count==0 && player.Team==1 && c.Money(1)==before,"recall without debit");
                sale();c.SettleLeague24();
                Check(player.Team==bid.Buyer && c.Money(1)==before+1000000L*bid.Value &&
                    c.Money(bid.Buyer)==buyer-1000000L*bid.Value,"outgoing sale settled at agreed price");
            }
        }

        static void Agents()
        {
            using(var s=Room(Path.Combine(root,"free.hcoop")))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);var z=Who(s,2);
                var p=c.Players.Where(x=>x.Team<0 && !x.Retired && !x.InSystem && !x.Relief && x.Position!="Вратарь")
                    .OrderBy(x=>x.Overall).First();
                int wage=c.MarketWage(p),floor=c.MinimumOffer41(p,1,3,1);
                Offer(s,a,p,0,35);
                Check(wage==c.MarketWage(p) && floor==c.MinimumOffer41(p,1,3,1),"no price increase from a sealed bid");
                Offer(s,b,p,0,40);
                Check(c.AgentOffers.Count(x=>x.PlayerId==p.Id)==2 && c.AgentOffers.All(x=>x.PlayerId!=p.Id || x.Due==c.Day+2) &&
                    View(s,z).Offers.Length==0 && p.Team<0,"two day window, no disclosure to third club");
                c.AgentComparison42(p);
                Close(s,a);
                Check(p.Team<0 && c.AgentOffers.Any(x=>x.PlayerId==p.Id),"day one remains open");
                Close(s,a);
                Check(p.Team>=0 && c.Transactions41.Count(x=>x.Player==p.Id && x.Kind=="свободный агент")==1 &&
                    !c.AgentOffers.Any(x=>x.PlayerId==p.Id) && !ContractPolicy42.Bonuses,"day two one registration, no bonus");
                var mail=p.Team==0 ? c.Desk(1).Mail : c.Inbox;
                Check(mail.Any(x=>x.PlayerId==p.Id && x.Body.Contains("Решающий фактор") && !x.Body.Contains("млн")),"personal loss reason without rival pay");
            }
        }

        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try
            {
                foreach(string mode in args)
                    switch(mode)
                    {
                        case "trade":Competition();break;
                        case "funds":Funds();break;
                        case "capacity":Capacity();break;
                        case "sale":Sale();break;
                        case "free":Agents();break;
                        case "cash":Career.NewOffice31(0,42191,true).FinanceCheck42();break;
                        case "growth":Career.NewOffice31(0,42191,true).GrowthCheck42();break;
                        case "value":Career.NewOffice31(0,42191,true).ValueCheck42();break;
                        case "pace":Career.NewOffice31(0,42191,true).FastCheck42();break;
                        default:throw new ArgumentException(mode);
                    }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        static void Require42(bool ok,string name)=>CheckBalance42.Check(ok,name);
        internal void AgentComparison42(Player p)
        {
            var offers=AgentOffers.Where(x=>x.PlayerId==p.Id).ToArray();
            int winner=Ranked(p,offers,Day+2).First().Offer.Club;
            Require42(Ranked(p,offers.Reverse(),Day+2).First().Offer.Club==winner,"agent choice independent of arrival");
            var example=Players.Where(x=>x.Team<0 && !x.Retired && !x.InSystem && !x.Relief)
                .SelectMany(x=>new[]{0,1,2}.Select(t=>new {p=x,t})).FirstOrDefault(q=>{
                    double w=MarketWage(q.p);
                    var own=new AgentOffer{Club=q.t,Wage=(int)w,Role=CredibleRole42(q.p,q.t),Years=3};
                    var other=new AgentOffer{Club=(q.t+1)%3,Wage=(int)w+1,Role=0,Years=1};
                    return EvaluateOffer(q.p,own).Total>EvaluateOffer(q.p,other).Total;
                });
            Require42(example!=null,"at least one lower annual offer wins on other terms");
        }

        internal void FinanceCheck42()
        {
            Leagues.Enabled=true;
            var actor=Local232();var a=Accounts[0];var f=File7(0);
            // The current ledger only settles actual bills. RC10 had a counter alone.
            if(Active65)TestMaturity65(0,9000000,Money(0)-Charge65(0,9000000));
            else a.Unpaid73=9000000;
            f.WageArrears=9000000;f.Overdue=3000000;
            long money=Money(0),paid=a.Paid73;
            var preview=Relief232(actor,f,"pay",false);
            Require42(preview.Ok && preview.Delta==-12000000 && Money(0)==money,"license preview is read only");
            var result=Relief232(actor,f,"pay",true);
            Require42(result.Applied && a.Unpaid73==0 && a.Paid73-paid==9000000 &&
                f.WageArrears==0 && f.Overdue==0 && Money(0)==money-12000000,"one salary payment plus separate creditor");
            f.WageArrears=9000000;
            PayDue73(0,false);
            Require42(!Relief232(actor,f,"pay",true).Applied && !Arrears232(actor,true).Applied &&
                Money(0)==money-12000000,"stale application cannot debit twice");
            int count=a.Journal.Count;
            IssuePasses(0);IssuePasses(0);
            Require42(a.Journal.Count==count+1,"passes posted once");
            Require42(Borrow232(actor,true).Applied && !Borrow232(actor,true).Applied,"one active loan");
            Day=30;PayMonth(0);
            long balance=Money(0),debt=a.Debt;
            int entries=a.Journal.Count;
            PayMonth(0);
            Require42(Money(0)==balance && a.Debt==debt && debt==115000000 && entries==a.Journal.Count,
                "same month replay does not duplicate debt, subsidies or sponsors");
            var game=new PeriodGame{Day=Day,Home=0,Away=1,Stage=1,Period=3};
            SettleGate(game);
            var shop=Shop6(0);
            long stock=StockValue6(0),after=Money(0);
            int journal=a.Journal.Count;
            SettleGate(game);
            Require42(journal>entries && a.Journal.Count==journal && StockValue6(0)==stock && Money(0)==after,
                "same gate, food and shop settled once");
        }

        internal void GrowthCheck42()
        {
            Require42(Math.Abs(Development33.Form(80.01)-Development33.Form(79.99))<.0002,"continuous form");
            var p=Players.Where(x=>x.Team==0 && x.Position=="Нападающий" && x.ReturnDay<=Day).OrderBy(x=>x.AgeIn(2026)).First();
            p.Ceiling=98;p.Rhythm=95;p.Fatigue=10;
            LoadAndLearn33(p,16,League33.Khl,78);
            double credit=p.MinutesCredit,wear=p.Fatigue;
            LoadAndLearn33(p,16,League33.Vhl,69);
            Require42(p.MinutesCredit==credit && wear==p.Fatigue && p.Progress33.SecondsK==960 && p.Progress33.SecondsV==0,
                "one load on a KHL/VHL transfer day");
            p.ReturnDay=Day+10;int missed=p.Progress33.Misses;
            Development33.Opportunity(p,SeasonYear,Day+1,0);IceGrowth33(p,15,League33.Vhl,69);
            Require42(p.Progress33.Misses==missed && p.MinutesCredit==credit,"no healthy inactivity or growth while injured");
            double stack=Development33.Teaching42(1.42,.16,1.10,.24,1.18);
            Require42(stack<1.8 && stack>Development33.Teaching42(1.42,.16,1.10,.24),"staff, mentoring and building returns "+stack);
            Require42(Development33.Trainability(p,2026)>Development33.Trainability(p,2045),"age-dependent growth");
            var test=Players.Where(x=>x.Team==0 && !x.Retired && x!=p).Take(2).ToArray();
            for(int i=0;i<2;i++)
            {
                test[i].Rhythm=95;test[i].Fatigue=40;
                Development33.Recover(test[i],2026,1,i,0,0,false);
            }
            Require42(test[0].Rhythm<test[1].Rhythm && test[0].Fatigue<test[1].Fatigue,"rest vs light training at high form");
        }

        internal void ValueCheck42()
        {
            var p=Players.First(x=>x.Team==3 && !x.Retired && !x.InSystem);
            p.Ceiling=99;double high=Rank419(p,4);int cost=Price73(p,4);
            p.Ceiling=1;
            Require42(high==Rank419(p,4) && cost==Price73(p,4) && Sporting418(p,4).VisiblePotential=="Неизвестен","AI cannot see ceiling");
            var club=Vhl7().First();
            var rights=Farm.First(x=>Rights73(x));
            var d=Draft73(rights,0);
            Require42(Price73(rights,rights.Team)>0 && d.Wage==0 && d.Years==0 && !rights.Signed,"rights have value but no contract");
            Require42(RegistrationWindow42(club,new DateTime(2027,2,1)) && !RegistrationWindow42(club,new DateTime(2027,2,2))
                && !RegistrationWindow42(0,new DateTime(2027,1,26)),"separate registration deadlines");
            var reserve=SnapshotFor62(club).Horizon[1];
            Require42(reserve.Replacements>0 && reserve.Ceiling==Cap73(club,2027),"VHL reserve "+reserve.Replacements);
            var star=Players.Where(x=>x.Team==4 && x.Position=="Нападающий" && Available42(x,4)).OrderByDescending(x=>x.Overall).First();
            var spare=Players.Where(x=>x.Team==0 && x.Position=="Нападающий" && Available42(x,0)).OrderBy(x=>x.Overall).Take(3).ToArray();
            var package=Quote42(4,new[]{star},spare,0);
            Require42(!package.Accepted,"three spares do not buy a star for free");
            var listed=Players.Where(x=>x.Team==club && !x.Retired && !x.InSystem).OrderByDescending(x=>x.Overall).First();
            var bid=ValueBid42(Draft73(listed,0,spare[0]));
            int low=LeaguePrice42(bid);
            int old=spare[0].Wage,end=spare[0].ContractEnd41;
            spare[0].Wage=200;spare[0].ContractEnd41+=2;
            Require42(LeaguePrice42(bid)==low,"old terms cannot inflate incoming compensation");
            spare[0].Wage=old;spare[0].ContractEnd41=end;
            bid.Give[0].Wage=250;bid.Give[0].Years=4;
            Require42(LeaguePrice42(bid)>low,"salary burden included in countervalue");

            var group=Players.Where(x=>x.Team==4 && x.Position=="Нападающий" && Available42(x,4) &&
                x.ReturnDay<=Day && !ListedByAi62(x) && !WantsTrade42(x)).ToArray();
            var centers=group.Where(x=>"23".Contains(Map419(x,4)[1])).ToArray();
            var center=centers.First();
            var wing=group.First(x=>!"123".Contains(Map419(x,4)[1]));
            foreach(var x in Players.Concat(Farm).Where(x=>x.Team==4 && x.Position==center.Position))x.Overall=70;
            center.Overall=wing.Overall=88;
            var extra=group.First(x=>x!=wing && x!=center && !"123".Contains(Map419(x,4)[1]));
            extra.Overall=88;
            Require42(Protection42(4,new[]{center},Array.Empty<Player>())?.Contains("центр")==true &&
                Protection42(4,new[]{wing},Array.Empty<Player>())==null,"scarce center vs surplus equal winger");
            centers.Skip(1).First().Overall=88;
            Require42(Protection42(4,new[]{center},Array.Empty<Player>())==null,"comparable center restores sale option");
        }

        internal void FastCheck42()
        {
            Day=40;
            var teams=Vhl7().Select(t=>{
                int id=Registry7.VId(t);
                var roster=Eligible73(t).Where(p=>p.ReturnDay<=Day && p.AssignedDay<Day).ToArray();
                var squad=FarmRoles.SelectMany(pos=>roster.Where(p=>p.Position==pos).OrderByDescending(p=>p.Overall)
                    .Take(pos=="Вратарь"?1:RoleSlots(pos))).ToArray();
                double old=69+(Health.Risk("vhl-"+id)-50)*.066+squad.Sum(p=>(p.Overall-69)*(Keeper42(p)?.14:.05));
                return new {old,now=LowerStrength42(id,squad),t};
            }).ToArray();
            // Exact expectation of capped independent Poisson scores plus one deciding goal.
            double total(double a,double b)
            {
                double x=Math.Exp(-a),y=Math.Exp(-b),rx=1,ry=1,sum=0;
                for(int i=0;i<12;i++)
                {
                    sum+=i*(x+y)+x*y;rx-=x;ry-=y;x*=a/(i+1);y*=b/(i+1);
                }
                return sum+12*(rx+ry)+rx*ry;
            }
            double mean(bool orig)
            {
                var values=from a in teams from b in teams where a.t!=b.t
                    let diff=Measurements.Bound(.048*(orig?a.old-b.old:a.now-b.now),-.32,.32)
                    select total((orig?2.65:LowerHome42)*Math.Exp(diff),(orig?2.4:LowerAway42)*Math.Exp(-diff));
                return values.Average();
            }
            double baseline=mean(true),candidate=mean(false);
            Require42(Math.Abs(candidate-4932.0/992)<.12 && Math.Abs(candidate-4932.0/992)<Math.Abs(baseline-4932.0/992),
                "VHL analytical reference, 30 starting rosters, no match replay "+baseline+" -> "+candidate);
        }
    }
}
