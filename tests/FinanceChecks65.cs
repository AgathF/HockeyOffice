using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using static CoopChecks;
using static HockeyOffice.CheckClub23;

namespace HockeyOffice
{
    internal static class FinanceChecks65
    {
        static string root;
        static bool integration;
        static string Slot(string name)=>Path.Combine(root,name+".xml");
        static Career Fresh()=>Career.NewOffice31(0,42191,true);
        static void Validate(Career c)
        {
            Check(c.Active65 && c.Finance65.Length==84 && c.Offices7.Distinct().Count()==84,"84 offices");
            c.Validate65();
            for(int t=0;t<84;t++)
            {
                var a=c.Accounts[t];var p=Terms65.All[t];var b=c.Finance65[t];
                Check(p.Slot==t && Registry7.Keys[t]==p.Key && b.Club==p.Id && b.Opening==p.Reserve,"binding "+t);
                Check(c.Money(t)==b.Opening+a.Journal.Sum(x=>x.Net),"cash "+p.Id);
                Check(a.Journal.Sum(e=>e.Due73-e.Salary)==a.Unpaid73,"due "+p.Id);
                Check(a.Journal.All(e=>e.Trace65.Value==e.Net && e.Trace65.Paid==e.Net),"posting");
            }
        }

        static void Terms(Career c)
        {
            Validate(c);
            var all=c.Finance65.SelectMany(b=>b.Bills).ToArray();
            foreach(var p in Terms65.All)
            {
                int t=p.Slot;
                var b=c.Finance65[t];var a=c.Accounts[t];
                long category(string source)=>b.Bills.Where(x=>x.Source==source).Sum(x=>x.Value);
                Check(a.Retail6.LegacyArenaUntil<2026 && c.Offers6(t).Select(x=>x.Slot).Distinct().Count()==4,"four free slots "+p.Id);
                Check(a.Ticket==p.Ticket && a.Journal.All(x=>x.Founder==0) && b.Drawn==0 && c.AdvanceDeduction7(t)==0,"opening "+p.Id);
                long core=c.Lower7(t)?Base14.Support(p):p.Core;
                Check(category("owner")+category("region")+Math.Max(0,category("farm"))==core,"core "+p.Id);
                Check(-category("staff")==p.Staff && -category("operations")==p.Operations,"costs "+p.Id);
                long share=c.Khl7().Contains(t)?p.League*15/100:0;
                Check(category("national")+category("local")+category("other")==p.NetMedia && category("league")==p.League-share,"media");
                Check(b.Bills.All(x=>x.Remaining==x.Value && x.Year==2026) && category("ad")==0,"no speculative ads "+p.Id);
                Check(b.Income==core+p.League-share+p.NetMedia,"no budget receipt");
            }
            Check(all.Select(x=>x.Id).Distinct().Count()==all.Length,"contract IDs");
            var pairs=all.Where(x=>x.Source=="farm").GroupBy(x=>x.Contract+"/"+x.Due).ToList();
            Check(pairs.Count==44 && pairs.All(g=>g.Count()==2 && g.Sum(x=>x.Value)==0),"44 farm instalments");
            Check(Terms65.Part(101,4,3)==26 && Terms65.Part(-101,4,3)==-26,"rounding");
            Check(Career.Cost85(82,100)==10000000 && Career.Cost85(0,100)==100000000 &&
                10000000/ClubMoney86.Scale(82)==1000000 && Terms65.All[82].Ticket/ClubMoney86.Scale(82)==108.8m,"FX / seat");
            Check(NhlRules82.Year(new DateTime(2027,7,1))==2027 && Career.August(2027)>Terms65.Due(2026,11,1),"CBA");
            long line(long l,long a,long b,long used=0)=>Terms65.Line(l,a,b,used,0,80,false);
            var l1=line(100,0,0);var l2=line(100,l1,0);var l3=line(100,l2,l1);
            Check(l1+l2+l3==150 && l3==0 && line(100,70,20,30)==30 && line(50,70,20)==0 &&
                line(200,70,20,20)==180 && Terms65.Line(100,0,0,0,2,80,false)==0 &&
                Terms65.Line(100,0,0,0,0,39,false)==0,"rolling aid");
            var bills=new List<Bill65>();
            Terms65.Split(bills,2026,0,"owner",101,4,3);
            var p0=Terms65.All[0];
            Check(p0.Plan(2026,false,-1,p0.Children,p0.External,150000000).Where(x=>x.Source=="owner").Sum(x=>x.Value)
                ==p0.External-150000000,"advance offsets receipts once");
            Console.WriteLine("PASS 84 plans, 11 farm pairs, final remainder, advance, FX, ticket, July, line 100+50+0");
        }

        static void Commerce(Career c,int mode,List<string> csv)
        {
            var a=c.Accounts[0];var shop=a.Retail6;
            Check(shop.Items.All(x=>x.Stock==0) && !shop.DelegateDeals && !shop.DelegatePrices && !shop.AutoStock,"manual start");
            var page=ClubBoard23.Read232(c.Local232(),"budget",2026,"",0);
            Check(page.Rows.Count(x=>x.Key=="budget/stock"||x.Key=="budget/sponsors"||x.Key=="budget/prices")==3 &&
                page.Rows.Any(r=>r.Info.Contains("Склад пуст")) && page.Rows.Any(r=>r.Cells[0].Contains("60 дней")),"desk");
            var old=Order.ClubLocal231(c,"budget/stock",1);
            if(mode==1)
            {
                foreach(string action in new[]{"sponsors","stock","prices"})
                {
                    var order=Order.ClubLocal231(c,"budget/"+action,1);
                    Check(Decision231.Local(c,order).Ok && Decision231.Local(c,order).Repeat,"shared order "+action);
                }
            }
            if(mode==2){c.Club=1;shop.AutoStock=shop.DelegateDeals=true;}
            for(int day=1;day<=30;day++)
            {
                c.Day=day;c.AccrueRoster();c.FinanceDay();
                if(day==1)Check(!Decision231.Local(c,old).Ok,"stale day");
                if(new[]{1,9,11,24,27,30}.Contains(day))
                {
                    long partnerships=a.Journal.Sum(e=>e.Partners),stock=a.Journal.Sum(e=>e.Detail6?.StockPaid??0);
                    csv.Add(string.Join(",",mode,c.Date.ToString("yyyy-MM-dd"),shop.Deals.Count,a.Ticket,partnerships,stock,
                        a.Journal.Sum(e=>e.Merch),a.Journal.Where(e=>e.Detail6!=null).Sum(e=>e.Net),c.Money(0),a.Unpaid73));
                }
            }
            Validate(c);
            var books=c.Finance65;
            Check(books[0].Bills.Where(b=>b.Source=="farm").Sum(b=>b.Paid)==-(Base14.Farm(Terms65.All[41],0)/4) &&
                books[41].Bills.Where(b=>b.Source=="farm").Sum(b=>b.Paid)==(Base14.Farm(Terms65.All[41],0)/4),"SKA -> VMF");
            Check(a.Journal.Sum(e=>e.Founder)==126000000 && a.Journal.Sum(e=>e.StaffCost)==Terms65.All[0].Staff/12,"one month");
            Check((mode==0 && shop.Deals.Count==0 && a.Journal.Sum(e=>e.Partners+(e.Detail6?.StockPaid??0))==0) ||
                (mode!=0 && shop.Deals.Count==4 && a.Journal.Sum(e=>e.Partners)>0 && a.Journal.Sum(e=>e.Detail6?.StockPaid??0)>0),"commerce "+mode);
            Console.WriteLine("PASS K1 "+csv.Last());
            if(mode==1)
            {
                Saves.Write(c,Slot("delegated"));
                var copy=Saves.Read(Slot("delegated"));copy.FinanceDay();Validate(copy);
                var s=copy.Accounts[0].Retail6;
                Check(s.AutoStock && s.DelegatePrices && s.DelegateDeals && s.Deals.Count==4 && copy.Money(0)==c.Money(0),"reload");
                var founder=a.Journal.Single(e=>e.Trace65.Source=="owner");
                var farm=a.Journal.Single(e=>e.Trace65.Source=="farm");
                var peer=c.Accounts[41].Journal.Single(e=>e.Trace65.Source=="farm");
                var ads=a.Journal.Where(e=>e.Trace65.Source=="ad").ToArray();
                Check(founder.Day==9 && founder.Net==126000000 && farm.Day==11 && peer.Day==11 &&
                    farm.Net==-(Base14.Farm(Terms65.All[41],0)/4) && farm.Net+peer.Net==0 && farm.Trace65.Contract==peer.Trace65.Contract &&
                    farm.Salary==0 && peer.Salary==0 && ads.Length==4 && ads.All(e=>e.Day==27 && e.Partners>0) &&
                    ads.Select(e=>e.Trace65.Contract).Distinct().Count()==4,"dated money flows");
                Console.WriteLine("PASS 10 Aug owner, 12 Aug both farm legs, 28 Aug every partner once");
                if(!integration){copy.TestTenant65();copy.TestPayer65();}
            }
        }

        static void Debt(Career c)
        {
            c.TestMaturity65(0,130000000,10000000);
            var a=c.Accounts[0];var b=c.Finance65[0];
            Check(a.Unpaid73==130000000,"maturity");
            Saves.Write(c,Slot("due"));c=Saves.Read(Slot("due"));
            c.PayDue73(0,false);a=c.Accounts[0];
            Check(a.Unpaid73==120000000 && c.Money(0)==0,"partial");
            var f=c.Project65(0,30);
            Check(f.Plan.FirstShort==c.Date && f.Reason=="просроченная зарплата" && f.Parts.Take(8).Sum()==f.Plan.End &&
                f.Parts[4]+f.Plan.Payroll+f.Plan.Charges+f.Plan.Severance==
                    -120000000-Terms65.All[0].Staff/12-Terms65.All[0].Operations/12-(Base14.Farm(Terms65.All[41],0)/4),
                "opening debt reconciliation "+f.Reason+" "+string.Join("/",f.Parts)+" payroll "+f.Plan.Payroll+" tax "+f.Plan.Charges);
            Saves.Write(c,Slot("partial"));c=Saves.Read(Slot("partial"));
            c.PayDue73(0,false);a=c.Accounts[0];b=c.Finance65[0];
            var partial=b.Bills.Single(x=>x.Source=="pay");
            long posted=partial.Paid;
            partial.Paid=0;
            bool rejected=false;
            try{c.Validate65();}catch(InvalidDataException){rejected=true;}
            partial.Paid=posted;
            Check(rejected,"payment flag integrity");
            var actor=c.Local232();
            long cap=c.Limits41(0).Cap,floor=c.Limits41(0).Floor;
            var order=Order.ClubLocal231(c,"budget/rescue");
            Check(c.Support232(actor,false).Ok && b.Drawn==0 && a.Trust==80,"preview");
            Check(Decision231.Local(c,order).Ok && Decision231.Local(c,order).Repeat && a.Unpaid73==0 &&
                b.Drawn==120000000 && !c.Support232(actor,true).Ok && a.Trust==66,"one relief");
            Check(a.Journal.Sum(x=>x.Insurance)==23400000 && c.Money(0)==0 && c.Limits41(0).Cap==cap && c.Limits41(0).Floor==floor,"no duplicate insurance / cap");
            Saves.Write(c,Slot("aid"));c=Saves.Read(Slot("aid"));Validate(c);
            Check(!c.Support232(c.Local232(),true).Ok && c.Finance65[0].Drawn==120000000,"aid restored");
            c.TestMore65(integration);
            Console.WriteLine("PASS maturity -> partial -> grant -> reload, no duplicate insurance, credit, year switch");
        }

        static void Room()
        {
            var people=People(2);
            using(var s=Session.Create(Slot("room"),2,false,people,42191))
            {
                var host=s.Enter(0,people[0].Pin);var guest=s.Enter(1,people[1].Pin);
                var c=s.Model;Check(!s.Lan && c.Active65,"offline");
                c.TestMaturity65(0,40000000,0);c.TestMaturity65(1,30000000,0);
                c.Accounts[0].Review="SECRET_65";
                Check(!s.Handle(guest,new Query{Kind="club23",Target="budget/0",Year=2026,Club=0}).Result.Ok &&
                    !Read(s,guest,"budget").Rows.Any(x=>x.Info.Contains("SECRET_65")),"private");
                var o1=Choose(s,host,Read(s,host,"budget").Rows.Single(x=>x.Key=="budget/rescue"));
                var o2=Choose(s,guest,Read(s,guest,"budget").Rows.Single(x=>x.Key=="budget/rescue"));
                Send(s,guest,o1,false);
                var stale=Act(s,guest,"club23","budget/loan").Confirmed();stale.Revision++;
                Send(s,guest,stale,false);
                Parallel.Invoke(()=>Send(s,host,o1),()=>Send(s,guest,o2));
                Check(Send(s,host,o1).Repeat && Send(s,guest,o2).Repeat && c.Finance65[0].Drawn==40000000 &&
                    c.Finance65[1].Drawn==30000000 && c.Accounts[1].Unpaid73==0 && c.Accounts[0].Unpaid73==0,"competing requests");
                Validate(c);
            }
            Console.WriteLine("PASS in-memory concurrent managers, private orders, stale revision, replay");
        }

        [STAThread] static int Main(string[] args)
        {
            try
            {
                Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;Console.OutputEncoding=Encoding.UTF8;
                root=Directory.CreateDirectory(Path.Combine("artifacts","finance-"+Guid.NewGuid().ToString("N"))).FullName;
                Console.WriteLine(root);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
                integration=args.Contains("rc12");
                var c=Fresh();Terms(c);
                Saves.Write(c,Slot("seed"));
                if(args.Contains("commerce"))
                {
                    var csv=new List<string>{"mode,date,contracts,ticket,partner_cash,stock_paid,merch,retail_net,cash,arrears"};
                    foreach(int mode in integration?new[]{0,1}:new[]{0,1,2})Commerce(Saves.Read(Slot("seed")),mode,csv);
                    File.WriteAllLines(Path.Combine(root,"Commerce-RC11.csv"),csv);
                }
                if(args.Contains("debt"))
                {
                    Debt(Saves.Read(Slot("seed")));
                    if(!integration)c.TestNhl65();
                }
                if(args.Contains("room"))Room();
                if(args.Contains("legacy"))
                {
                    Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10","1");
                    var old=Fresh();Check(!old.Active65 && old.Money(0)==340000000 && old.Money(82)==120000000,"RC10 mode");
                    Saves.Write(old,Slot("old"));Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
                    var copy=Saves.Read(Slot("old"));Check(!copy.Active65 && copy.Money(82)==120000000,"old slots");
                    if(integration)Check(copy.Format84==Career.CurrentFormat84 && copy.ValidData11 &&
                        copy.DataStamp11==c.DataStamp11 && copy.SkillsHash341==Snapshots11.Full &&
                        copy.OpeningHash11==Snapshots11.Delta && Rc11Checks.Signature(c)==Rc11Checks.Signature(copy),
                        "control changed sporting start");
                    Console.WriteLine("PASS RC10 new-world control, no migration on load");
                }
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal void TestMaturity65(int t,long total,long afterCharge)
        {
            var a=Accounts[t];a.Accrued73+=total-a.Accrued;a.Accrued=total;
            Post(t,new ClubEntry{Day=Day,Costs=Money(t)-afterCharge-Charge65(t,total),Description="Test expense"});
            Mature65(t);
        }
        internal void TestTenant65()
        {
            Day=40;
            var match=new PeriodGame{Day=Day,Home=21,Away=1,Stage=1,Period=3};
            var expected=Gate(21,1,Day,1,false);
            long start=Money(21);
            SettleGate(match);SettleGate(match);
            Check(Money(21)-start==expected.Net && Accounts[21].Journal.Sum(e=>e.Rent)==6000000 &&
                Accounts[0].Journal.Single(e=>e.Trace65.Source=="rent").Events==6000000 &&
                Accounts[0].Journal.Single(e=>e.Trace65.Source=="share").Events==expected.Settlement,"tenant");
            var seats=Gate(21,1,Day+1,1,false,null,0.0);
            Check(seats.Crowd==Accounts[21].PassCount && seats.Crowd<=seats.Capacity,"reserved seats");
            Check(Gate(21,1,Day+1,2,false,null,0.0).Crowd==0,"regular seats released in playoffs");
            Console.WriteLine("PASS Shanghai rent 6000000, share "+expected.Settlement);
        }
        internal void TestPayer65()
        {
            var p=Farm.First(x=>x.Team>=0&&!x.JuniorRights&&!x.Retired&&!x.Relief&&x.AffiliateId>0);
            int parent=p.Team,other=Registry7.VSlot(p.AffiliateId);
            long Before(int t)=>Line41(t,p)?.Cost??0;
            long old=Before(parent);
            Day++;AccrueRoster();long loan=Before(parent);
            Check(loan>old && Before(other)==0,"one payer for secondment");
            Farm.Remove(p);Players.Add(p);p.AffiliateId=0;
            Day++;AccrueRoster();long back=Before(parent);
            Check(back>loan && Before(other)==0,"return");
            p.Team=other;Day++;AccrueRoster();AccrueRoster();
            Check(Before(parent)==back && Before(other)>0,"rights transfer");
            Console.WriteLine("PASS payer on loan, return, transfer and repeat accrual");
        }
        internal void TestNhl65()
        {
            int t=NhlRules82.Team("WPG");
            var emergency=Book82(t).Emergency88;
            emergency.Deferred=3000000;
            long next=Carry88(t,2027);
            var prior=Count82(t,2026);
            Check(next>0 && AnnualCash82(t)==prior.Cash*10,"USD CBA ledger");
            TestMaturity65(t,10000000,0);
            Check(Support232(Computer232(t),true).Ok,"NHL draw");
            var now=Count82(t,2026);
            Check(now.Used==prior.Used && now.Active==prior.Active && now.Cash==prior.Cash &&
                now.Floor==prior.Floor && now.Exception==prior.Exception && Carry88(t,2027)==next &&
                emergency.Deferred==3000000 && Finance65[t].Drawn==10000000,"no cap/floor/roster/exception override");
            long opening=Money(t);
            var offer=Borrow232(Computer232(t),false);
            Check(offer.Ok && offer.Text.Contains("12.00 млн USD") && offer.Text.Contains("0.50 млн USD") &&
                !offer.Text.Contains("₽") && Money(t)==opening && offer.Delta==120000000 &&
                Borrow232(Computer232(t),true).Applied && Money(t)==opening+offer.Delta,"credit USD "+offer.Text);
            Console.WriteLine("PASS WPG salary rescue, credit, USD roundtrip, registration, 50.10(e) carry "+next);
        }
        internal void TestMore65(bool firstOnly=false)
        {
            var a=Accounts[0];var actor=Local232();
            Check(Borrow232(actor,true).Ok,"loan");
            a.Debt=0;Check(!Borrow232(actor,true).Ok,"no repeat credit");
            Day++;TestMaturity65(0,320000000,0);
            Check(Support232(Local232(),true).Ok && a.Trust==66 && Finance65[0].Drawn==Terms65.All[0].Limit && a.Unpaid73>0,"cap second draw");
            Day++;Post(1,new ClubEntry{Day=Day,Other=-1000000,Description="Test purchase"});
            TestMaturity65(1,50000000,0);
            Check(Draw65(1)==0 && !Support232(Computer232(1),true).Ok,"no rescue after purchase");
            var book=Finance65[0];long money=Money(0);
            int farm=Registry7.Slot(96);var field=FieldFor7();
            Day=August(2027);SeasonYear++;
            Leagues.Seasons.Add(new Field7{Year=SeasonYear,K=field.K.Where(t=>t!=1).Concat(new[]{farm}).ToArray(),
                V=field.V.Where(t=>t!=farm).Concat(new[]{1}).ToArray(),ManagedLinks=true});
            NewYear65();NewYear65();
            Check(book.History.Count==1 && book.History[0].Drawn==Terms65.All[0].Limit && book.Bad==1 && book.Drawn==0 &&
                Money(0)==money && book.Affiliate==0 && Finance65[farm].Key==96 && Finance65[farm].Bills.Any(x=>x.Source=="league") &&
                !Finance65[1].Bills.Any(x=>x.Year==SeasonYear && x.Source=="league"),"year switch "+string.Join("/",book.History.Count,book.Drawn,book.Bad,Money(0)-money,book.Affiliate,Finance65[farm].Key));
            Check(book.Left(a.Trust)==book.Limit+book.Limit/2-book.History[0].Drawn,"carry");
            if(firstOnly)return;
            for(int i=0;i<2;i++)
            {
                var current=FieldFor7();
                Day=August(++SeasonYear);
                Leagues.Seasons.Add(new Field7{Year=SeasonYear,K=current.K,V=current.V,Links=current.Links,ManagedLinks=true});
                PlanYear65(0);
            }
            Check(book.Bad==3 && book.Decision.Contains("рассмотрит") && Club==0 && Draw65(0)==0,"board review only");
        }
    }
}
