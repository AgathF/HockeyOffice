using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using static CoopChecks;
using static HockeyOffice.CheckClub23;

namespace HockeyOffice
{
    // One deterministic club and a local host. Never creates a transport or uses an existing slot.
    internal static class ClubParity232
    {
        const int Seed=42191;
        static string Rates(Career c)
        {
            var a=c.Accounts[0];
            return string.Join("/",a.Ticket,a.Food,a.Drink,a.ParkingFee,a.PricePlan,a.Discount);
        }
        static string Posting(Career c)
        {
            var p=c.Accounts[0].Journal.Last();
            return string.Join("/",p.Day,p.Net,p.StaffCost,p.Investment,p.DebtFlow,p.Description);
        }
        static void Agree(Career solo,Career host,string label)
        {
            Check(solo.Money(0)==host.Money(0) && Posting(solo)==Posting(host),label+" posting");
            Console.WriteLine("OK "+label+" "+Posting(host));
        }
        static void Fixture(Career c)
        {
            c.Cash[0]=900;c.Accounts[0].Remainder=0;c.Reconcile(0);
            var d=c.Post23(0,1);
            d.Salary=10;d.Until=c.Day+365;
        }

        static void Staff(Career solo,Session s,Authority owner)
        {
            var c=s.Model;
            var p=StaffCandidate.Pool.First(x=>x.Role==1);
            var row=Read(s,owner,"market",p.Name).Rows.Single(x=>x.Cells[0]==p.Name);
            var preview=solo.Hire232(solo.Local232(),p,null,p.Price,0,false);
            var bid=c.Hire232(c.Owner232(c.Room.Members[0]),p,null,p.Price,0,false);
            long start=c.Money(0);
            Check(preview.Ok && !preview.Applied && bid.Pending && !bid.Applied && bid.Delta==0 &&
                preview.Cost==bid.Cost && c.StaffBids23.Count==0 && start==solo.Money(0),"staff preview");
            var key=ClubBoard23.StaffKey231(solo,p,null);
            Check(row.Key==key && Decision231.Local(solo,Order.ClubLocal231(solo,key,p.Price,0)).Ok,"same staff command");
            var order=Choose(s,owner,row,p.Price,0);
            Send(s,owner,order);
            Check(Send(s,owner,order).Repeat && c.Money(0)==start && c.StaffBids23.Count==1,"one pending bid");
            c.ResolveStaff23();c.ResolveStaff23();
            var a=solo.Post23(0,p.Role);var b=c.Post23(0,p.Role);
            Check(a.Name==p.Name && a.Name==b.Name && a.Until==b.Until && a.Salary==b.Salary &&
                solo.Staff[0].PowerPlay==c.Staff[0].PowerPlay && start-c.Money(0)==bid.Cost &&
                c.StaffBids23.Count==0,"same staff and cost");
            Agree(solo,c,"hire");
            Console.WriteLine("FORMULA solo="+(start-solo.Money(0))+" host="+(start-c.Money(0)));
        }

        static void Consent(Session s,Authority owner,Authority guest)
        {
            var c=s.Model;
            var seller=c.Room.Members[1];
            var d=c.StaffDeals.First(x=>x.Club==seller.Club && x.Role==1);
            var p=c.PeopleMarket.First(x=>x.Name==d.Name);
            int salary=(int)Math.Ceiling(Math.Max(c.Request23(p,d),73)),fee=13;
            var viewer=c.Owner232(c.Room.Members[0]);
            long start=c.Money(0),revenue=c.Money(seller.Club);
            long cost=c.Hire232(viewer,p,d,salary,fee,false).Cost;
            Check(cost>0 && !c.Hire232(viewer,p,d,salary,Career.FeeMax232+1,true).Ok,"invalid offer");
            Func<ClubRow23> request=()=>{
                var row=Read(s,owner,"market",p.Name.Substring(0,Math.Min(24,p.Name.Length)).Trim()).Rows.Single(x=>x.Cells[0]==p.Name);
                Send(s,owner,Choose(s,owner,row,salary,fee));
                var bid=c.StaffBids23.Single();
                Check(!c.AnswerBid232(viewer,bid,true,true).Ok,"buyer cannot consent for seller");
                var answer=Read(s,guest,"staff").Rows.Single(x=>x.Key=="staff/answer-"+bid.Id);
                Check(answer.Cells[3]=="—" && !answer.Info.Contains(salary+" млн"),"private offered salary");
                return answer;
            };
            request();
            c.ResolveStaff23();
            Check(c.Money(0)==start && c.Money(seller.Club)==revenue && c.StaffDeals.Contains(d),"no consent");
            var consent=Choose(s,guest,request(),1);
            Send(s,guest,consent);
            Check(Send(s,guest,consent).Repeat && c.Money(0)==start,"no debit before settlement");
            c.ResolveStaff23();c.ResolveStaff23();
            Check(c.Post23(0,d.Role).Name==p.Name && !c.StaffDeals.Contains(d) && c.Money(0)==start-cost &&
                c.Money(seller.Club)==revenue+fee*1000000L,"seller and buyer settled exactly once");
            Console.WriteLine("OK owner consent, private salary, single debit and seller receipt");
        }

        static void Parity(Career solo,Session s,Authority owner)
        {
            var c=s.Model;var local=solo.Local232();
            var prices=new Rates232(1375,430,210,610,2,18);
            string old=Rates(solo);
            var preview=solo.Prices232(local,prices,false);
            Check(preview.Ok && !preview.Applied && Rates(solo)==old,"ticket preview");
            var localRates=Order.ClubLocal231(solo,"gate/rates",Order.RateFields231(prices));
            Check(Decision231.Local(solo,localRates).Ok,"solo ticket");
            var gate=Read(s,owner,"gate").Rows.Single(x=>x.Key=="gate/rates");
            Send(s,owner,Choose(s,owner,gate,1375,430,210,610,2,18));
            Check(Rates(solo)==Rates(c) && c.Money(0)==solo.Money(0),"same prices");
            var actor=c.Owner232(c.Room.Members[0]);
            var quote=solo.GateForecast232(local,prices);
            var report=c.GateForecast232(actor,prices);
            Check(quote.Passes==report.Passes && quote.Sales==report.Sales && report.Sales==c.PassSales(0,prices.Discount) && report.Match!=null &&
                report.Match.Food==quote.Match.Food && report.Match.Tickets==quote.Match.Tickets,"gate forecast");
            Console.WriteLine("OK rates "+Rates(c)+" passes "+quote.Passes+" match "+quote.Match.Tickets);
            Send(s,owner,Act(s,owner,"price",null,3));
            Check(Decision231.Local(solo,Order.Local(solo,"price").With(3)).Ok && Rates(c)==Rates(solo),"legacy price shortcut");

            int journal=c.Accounts[0].Journal.Count;
            var estimate=solo.Project232(local,5,false);
            Check(estimate.Ok && !estimate.Applied && solo.Accounts[0].Work<0 && solo.Money(0)==c.Money(0),"work preview");
            var work=Read(s,owner,"works").Rows.Single(x=>x.Key!=null && x.Key.StartsWith("works/work-5-"));
            var project=Choose(s,owner,work);
            var localProject=Order.Local(solo,"club23",work.Key);
            var estimateLocal=Decision231.Estimate(solo,localProject);
            var draft=Act(s,owner,"club23",work.Key);
            var json=Wire.Json();
            var estimateHost=s.Handle(owner,IpQuery.Parse(json,json.Serialize(DeskCommands231.Request(draft,true))));
            Check(estimateHost.Result.Ok && estimateLocal.Result.Ok && estimateHost.Preview==estimateLocal.Preview &&
                c.Money(0)==solo.Money(0) && c.Accounts[0].Journal.Count==journal && c.Accounts[0].Work<0 &&
                solo.Accounts[0].Work<0 && See(s,owner).Next==project.Number,"same project preview without debit or receipt");
            Check(!Decision231.Local(solo,Order.Local(solo,"club23",work.Key)).Ok,"reject unconfirmed project");
            Send(s,owner,project);
            Check(Decision231.Local(solo,localProject.Confirmed()).Ok &&
                Decision231.Local(solo,localProject).Repeat,"apply local project once");
            Check(Send(s,owner,project).Repeat && c.Accounts[0].Journal.Count==journal+1 &&
                !solo.Project232(local,5,true).Ok && c.Accounts[0].Completion==estimate.Until &&
                solo.Accounts[0].Completion==estimate.Until && c.Capacity(21)==solo.Capacity(21) &&
                c.Capacity(21)<c.Physical63(21) && c.Accounts[0].Site63.Paid==-estimate.Delta,"one shared project");
            Agree(solo,c,"shared arena");

            var loan=Choose(s,owner,Read(s,owner,"budget").Rows.Single(r=>r.Key=="budget/loan"));
            var plan=solo.Borrow232(local,false);
            Check(plan.Ok && plan.Delta==120000000 && solo.Accounts[0].Debt==0,"loan preview");
            Check(Decision231.Local(solo,Order.ClubLocal231(solo,"budget/loan")).Ok,"local loan");
            Send(s,owner,loan);
            Check(Send(s,owner,loan).Repeat && !solo.Borrow232(local,true).Ok && c.Accounts[0].Debt==plan.Delta &&
                solo.Accounts[0].Debt==c.Accounts[0].Debt && solo.Accounts[0].DebtMonths==c.Accounts[0].DebtMonths &&
                c.Accounts[0].Journal.Count==journal+2,"one loan");
            Agree(solo,c,"credit");
        }

        static void Privacy(Session s,Authority guest)
        {
            var c=s.Model;
            var owner=c.Room.Members[0];var other=c.Room.Members[1];
            c.Accounts[0].Review="PRIVATE_232";
            c.Accounts[0].Retail6.Note("PRIVATE_232");
            c.Receive("PRIVATE_232","PRIVATE_232","PRIVATE_232",c.Day);
            c.Log("PRIVATE_232");
            owner.Feed.Add("PRIVATE_232");
            var forged=c.Owner232(new Manager{Club=0,Id=owner.Id,Slot=0});
            Check(!c.CanRead232(forged) && !c.Campaign232(forged,true).Ok && !c.Campaign232(c.Local232(),true).Ok &&
                !c.Contract232(c.Owner232(owner),c.Post23(other.Club,1),false,true).Ok,"forged authority");
            Check(!s.Handle(guest,new Query{Kind="club23",Target="budget/0",Year=c.SeasonYear,Club=0}).Result.Ok,"other team");
            foreach(string page in new[]{"budget","partners","mail","news","staff","wages","career","awards","players","moves"})
            {
                var response=Read(s,guest,page);
                Check(response.Team==other.Club && response.Rows.Count<=ClubBoard23.Size &&
                    !Wire.Json().Serialize(response).Contains("PRIVATE_232"),"privacy "+page);
            }
            Check(ClubBoard23.Public232(c,"wages",c.SeasonYear,"",0)==null &&
                ClubBoard23.Public232(c,"news",c.SeasonYear,"",0)==null &&
                ClubBoard23.Public232(c,"clubs",c.SeasonYear,"",0).Team==-1,"public allowlist");
            var seat=c.Owner232(owner);
            c.AsManager(other.Club,()=>{
                var target=c.Owner232(other);
                Check(!c.CanRead232(seat) && !c.Seen232(target,owner.Private.Mail.Last(),true).Ok,"inactive desk");
                Check(!c.Merchandise232(target,c.Shop6(0).Items.First(),1500,0,1,false,true).Ok,"foreign inventory");
            });
            owner.Ready=true;
            Check(!c.Campaign232(seat,true).Ok && c.CanRead232(seat),"ready blocks mutation");
            owner.Ready=false;
            Console.WriteLine("OK private projections, ready state and foreign objects");
        }

        static void Local(Career c)
        {
            var actor=c.Local232();var ai=c.Computer232(0);var a=c.Accounts[0];
            var before=c.Money(0);string rates=Rates(c);
            var item=c.Shop6(0).Items.First(x=>x.Kind==0);
            int price=item.Price,count=item.Stock;
            c.SetPrices6(0,1);
            Check(rates==Rates(c) && !c.Academy232(ai,15,true).Ok && !c.Contract232(ai,c.Post23(0,1),false,true).Ok &&
                !c.Merchandise232(ai,item,price,0,2,false,true).Ok,"AI cannot act for human");
            Check(c.Delegate232(actor,Delegation232.Prices,true,true).Ok,"delegate prices");
            c.SetPrices6(0,1);
            Check(rates!=Rates(c) && !c.Merchandise232(ai,item,item.Price,0,2,false,true).Ok &&
                !c.Sponsor232(ai,c.Offers6(0).First(),true).Ok && c.Money(0)==before,"narrow mandate");
            c.Delegate232(actor,Delegation232.Prices,false,true);
            price=item.Price;
            Check(!c.Merchandise232(actor,item,price+100,10,10001,true,true).Ok && item.Price==price &&
                item.Stock==count && !item.Manual && c.Money(0)==before,"no partial writes");
            var offer=c.Offers6(0).First();
            Check(c.Sponsor232(actor,offer,false).Ok && c.Sponsor232(actor,offer,true).Applied &&
                !c.Sponsor232(actor,offer,true).Ok,"sponsor once");
            a.PassYear=c.SeasonYear;
            Check(!c.Prices232(actor,Rates232.From(a,discount:a.Discount+1),true).Ok,"locked discount");
            Check(c.Medicine232(actor,1,true).Applied && !c.Medicine232(actor,2,true).Ok,"90 day medical lock");
            var decisions=new ClubResult232[2];
            Parallel.Invoke(()=>decisions[0]=c.Academy232(actor,15,true),()=>decisions[1]=c.Academy232(actor,15,true));
            Check(decisions.Count(x=>x.Applied)==1 && before-c.Money(0)==15000000,"concurrent school cost");
            a.Unpaid73=18000000;c.Cash[0]=-10;a.Remainder=0;c.Reconcile(0);
            var quote=c.Support232(actor,false);
            Check(quote.Delta==15000000 && a.Unpaid73==18000000 && c.Money(0)==-10000000,"support preview");
            Check(c.Support232(actor,true).Applied && a.Unpaid73==0 && c.Money(0)==5000000 &&
                !c.Arrears232(actor,true).Ok && !c.Support232(actor,true).Ok,"pay arrears once");
            Console.WriteLine("OK delegation, atomic order, discount, medicine, concurrent academy, debt and support");
        }

        [STAThread] static int Main(string[] args)
        {
            string root=Path.GetFullPath("artifacts/parity-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            try
            {
                Application.EnableVisualStyles();
                var solo=Career.NewOffice31(0,Seed,true);
                var people=People(2);people[1].Club=21;
                using(var s=Session.Create(Path.Combine(root,"parity.hcoop"),2,false,people,Seed))
                {
                    var owner=s.Enter(0,people[0].Pin);var guest=s.Enter(1,people[1].Pin);
                    Fixture(solo);Fixture(s.Model);
                    if(args.Contains("staff")){Consent(s,owner,guest);return 0;}
                    if(args.Contains("formula")){Staff(solo,s,owner);return 0;}
                    Parity(solo,s,owner);
                    Staff(solo,s,owner);
                    Privacy(s,guest);
                }
                using(var form=new ClubWindow232(solo,"budget",f=>f()){Opacity=0,ShowInTaskbar=false})
                {
                    form.Show();Application.DoEvents();
                    foreach(var section in ClubBoard23.Sections)
                    {
                        form.Panel232.SelectSection(section);
                        Check(form.Panel232.Current?.Section==section && form.Panel232.Current.Team==solo.Club,"solo window "+section);
                    }
                    form.Close();
                    Console.WriteLine("OK "+ClubBoard23.Sections.Length+" local sections");
                }
                Local(solo);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
