using System;
using System.IO;
using System.Linq;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Fund16Checks
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/qa16-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                foreach(string id in args.DefaultIfEmpty("all"))
                {
                    if(id=="all" || id=="income")Career.IncomeTest16();
                    if(id=="all" || id=="loans")Career.LoanTest16();
                    if(id=="all" || id=="rules")Career.RulesTest16();
                    if(id=="all" || id=="queue")Career.QueueTest16();
                    if(id=="all" || id=="legacy")Career.TestRecovery15();
                }
                Console.WriteLine("PASS "+Rosters15.Root);return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        void BalanceTest16(string name)
        {
            Validate65();
            var b=Fund16;
            long total(string kind)=>b.Journal.Where(e=>e.Source==kind).Sum(e=>e.Amount);
            long supplied=FundSeed16+total("league")+total("return16")+total("floor16");
            long paid=Offices7.Sum(t=>Accounts[t].Journal.Where(x=>x.Trace65.WageFund16!=null).Sum(x=>x.Salary));
            long owed=Offices7.Sum(FundDebt16);
            Assert15(total("seed")==FundSeed16 && b.Cash==supplied-paid && b.Reserved+b.Free==b.Cash &&
                b.Free>=0 && paid==-total("issue16") && paid-total("return16")==owed,name);
            Console.WriteLine("PASS {0}: in={1} wages={2} cash={3} reserved={4} returned={5} debt={6}",
                name,supplied,paid,b.Cash,b.Reserved,total("return16"),owed);
        }

        internal static void IncomeTest16()
        {
            var c=Fresh15(0);
            c.InitFund16();
            var bills=c.Finance65.SelectMany(b=>b.Bills).Where(x=>x.Source=="league").ToArray();
            Assert15(bills.Length==22 && bills.Sum(x=>x.Value+x.Held16)==1957248527 && bills.Sum(x=>x.Held16)==293587270 &&
                bills.Sum(x=>x.Value)==1663661257 && c.Fund16.Free==500000000,"CF1");
            var ska=c.Finance65[0].Bills.Single(x=>x.Source=="league");
            Assert15(ska.Held16==13291630 && ska.Value==75319242 && c.Finance65.SelectMany(b=>b.Bills)
                .All(x=>x.Source=="league" || x.Held16==0),"SKA and scope");
            c.Day=ska.Due-1;c.Payments65(0);
            var forecast=c.Project65(0,1);
            Assert15(forecast.Parts[1]==ska.Value && c.AnnualSupport(0)==c.Finance65[0].Income,"net forecast");
            c.Day++;
            foreach(int i in c.Offices7){c.Payments65(i);c.Payments65(i);}
            Assert15(c.Fund16.Free==793587270 && c.Fund16.Journal.Count==23 &&
                c.Accounts.Sum(a=>a.Journal.Where(x=>x.Trace65.Source=="league").Sum(x=>x.League))==1663661257,"net cash");
            c.BalanceTest16("CF1 22 teams, 15%, no extra receipt");
            c=Reload15(c,"cf1");
            c.InitFund16();c.Payments65(0);
            Assert15(c.Fund16.Free==793587270,"seed and distribution replay");
            bool corrupt=false;
            c.Fund16.Journal[1].Amount++;
            try{c.Validate65();}catch(InvalidDataException){corrupt=true;}
            Assert15(corrupt,"broken contribution");c.Fund16.Journal[1].Amount--;
            c=Fresh15(0);
            c.Day=(new DateTime(2027,5,31)-Fixture.Start).Days;
            c.Adjust14(0,0);
            c.CheckFinanceDay41();c.CheckFinanceDay41();
            var fine=c.Fund16.Fines.Single(x=>x.Team==0);
            Assert15(fine.Assessed==(525000000-c.FinalFloor41(0))/2 && fine.Assessed>0,"first levy");
            c.Collect16(0);
            Assert15(fine.Paid==0 && c.Fund16.Free==FundSeed16,"unpaid");
            c.Adjust14(0,c.Reserved14(0)+c.Accounts[0].Accrued+c.Charge65(0,c.Accounts[0].Accrued)+1234567);
            c.Collect16(0);c.Collect16(0);
            Assert15(fine.Paid==1234567 && c.Fund16.Free==FundSeed16+1234567,"partial fine");
            c.BalanceTest16("first floor levy, partial payment");
            c=Reload15(c,"fine");
            c.Adjust14(0,900000000);c.Collect16(0);
            Assert15(c.UnpaidFine16(0)==0 && c.Fund16.Free==FundSeed16+fine.Assessed,"fine balance");
            c.RollTest16();
            c.Day=(new DateTime(2028,5,31)-Fixture.Start).Days;
            c.CheckFinanceDay41();c.CheckFinanceDay41();
            Assert15(c.Fund16.Fines.Single(x=>x.Team==0 && x.Year==2027).Assessed==600000000-c.FinalFloor41(0),"repeat levy");
            c.BalanceTest16("second annual floor levy");
        }

        void RollTest16()
        {
            var field=FieldFor7();
            Day=August(SeasonYear+1);CloseAugust14();SeasonYear++;
            Leagues.Seasons.Add(new Field7{Year=SeasonYear,K=field.K.ToArray(),V=field.V.ToArray(),West=field.West,
                Alternative=field.Alternative,ManagedLinks=true,Links=field.Links});
            NewYear65();NewYear65();
        }

        string KeyTest16(string action)=>ClubBoard23.Read232(Local232(),"fund",SeasonYear,null,0)
            .Rows.Single(r=>r.Key!=null && r.Key.StartsWith("fund/"+action+"-")).Key;
        void CutsTest16()
        {
            if(!Economy16(Club))Assert15(Decision231.Local(this,Order.ClubLocal231(this,KeyTest16("economy"))).Ok,"economy");
        }

        internal static void LoanTest16()
        {
            var c=Fresh15(0);c.Leagues.Enabled=false;
            c.Day=30;c.TestMaturity65(0,100000000,-91000000);
            c.Day=45;c.TestMaturity65(0,70000000,-91000000);
            c.Day=60;
            int n=c.Accounts[0].Journal.Count;
            var old=c.KeyTest16("apply");
            c.CutsTest16();
            var input=c.KeyTest16("apply");
            var quote=ClubBoard23.Quote232(c.Local232(),"fund",new[]{319000000,0,0,0,0,0});
            Assert15(!c.Dynamic7 && c.Economy16(0) && quote.Ok && !c.Attempted16(0) && n==c.Accounts[0].Journal.Count &&
                c.Fund16.Free==FundSeed16 && c.QuoteFund16(0,319000000).Amount==170000000,"preview "+quote.Text);
            Assert15(!Decision231.Local(c,Order.ClubLocal231(c,old,319000000)).Ok &&
                !Decision231.Local(c,Order.ClubLocal231(c,input,0)).Ok &&
                !c.ApplyFund16(new ClubActor232(c,1,null,false),1,true).Applied &&
                !c.ApplyFund16(c.Computer232(0),100,true).Applied && ClubBoard23.Public232(c,"fund",2026,null,0)==null &&
                !c.Attempted16(0),"ownership, invalid and stale");
            var order=Order.ClubLocal231(c,input,319000000);
            Assert15(Decision231.Local(c,order).Ok && c.Fund16.Requests.Count==1,"submit");
            Decision231.Local(c,order);
            Assert15(!c.ApplyFund16(c.Local232(),1,true).Applied && c.Fund16.Requests.Count==1,"repeat");
            c=Reload15(c,"pending");
            c.DecideFundDay16();c.DecideFundDay16();
            var r=c.Requests16(0).Single();
            Assert15(r.Issued==170000000 && c.Money(0)==-91000000 && c.Accounts[0].Unpaid73==0 &&
                c.Accounts[0].Debt==0 && c.FundApprovals16(0,2026)==1 && c.FundPlanOk16(0) &&
                c.Accounts[0].Journal.Where(x=>x.Trace65.WageFund16!=null).Select(x=>x.Salary)
                    .SequenceEqual(new long[]{100000000,70000000}),"targeted FIFO "+r.Reason);
            c.BalanceTest16("170m, two bills, no cash left, fixed league");
            c=Reload15(c,"loan");r=c.Requests16(0).Single();
            Assert15(r.Parts.Select(p=>p.Amount).SequenceEqual(new long[]{56666666,56666666,56666668}) &&
                c.FundService16(0,2026)==0 && c.FundService16(0,2027)==56666666 && c.FundPastDue16(0)==0,"parts");
            var day=c.Date;
            for(int j=0;j<3;j++)
            {
                c.RollTest16();
                var part=r.Parts[j];
                Assert15(Fixture.Start.AddDays(part.Due)==day.AddMonths(12*(j+1)),"anniversary");
                c.Day=part.Due-1;c.Adjust14(0,c.Reserved14(0)+20000000);
                c.Collect16(0);
                Assert15(part.Paid==0 && part.Reminder && c.Project65(0,1).Plan.FundService==part.Amount,"eve");
                c.Day++;c.Collect16(0);c.Collect16(0);
                Assert15(part.Paid==20000000 && c.FundPastDue16(0)==0 && c.FundService16(0,c.SeasonYear)==part.Left,"due");
                c.Day++;c.Collect16(0);
                Assert15(c.FundPastDue16(0)==part.Left && part.Late && !c.FundPlanOk16(0) &&
                    c.FundService16(0,c.SeasonYear)==0 && c.Project65(0,1).Plan.FundService==part.Left,"late");
                c.Adjust14(0,c.Reserved14(0)+part.Left);c.Collect16(0);
                Assert15(part.Left==0 && c.FundPastDue16(0)==0,"cure");
                c.BalanceTest16("instalment "+(j+1)+" eve/due/late/settled");
            }
            Assert15(c.Fund16.Free==FundSeed16 && c.FundDebt16(0)==0 && c.FundApprovals16(0,2029)==1 &&
                c.FundApprovals16(0,2030)==0,"history");
        }

        internal static void RulesTest16()
        {
            var c=Fresh15(0);c.CutsTest16();
            for(int i=0;i<5;i++)
            {
                if(i!=0)c.RollTest16();
                if(i==3)continue;
                int y=c.SeasonYear;
                c.Day=August(y)+30;c.TestMaturity65(0,60000000,-1);c.Day+=30;
                Assert15(c.ApplyFund16(c.Local232(),60000000,true).Applied,"record application");
                c.DecideFundDay16();
                var r=c.Requests16(0).Last();
                if(i==2)
                {
                    Assert15(r.Approved==0 && r.Reason.Contains("Два одобрения") && c.FundApprovals16(0,y)==2 &&
                        !c.ApplyFund16(c.Local232(),60000000,true).Applied,"third refused");
                    c.Adjust14(0,60000000);c.PayWages65(0,false);
                }
                else
                {
                    Assert15(r.Issued==60000000 && r.Repeat==(i!=0) && c.FundPlanOk16(0),"approval "+i+" "+r.Reason);
                    if(i==0)
                    {
                        c.Travel232(c.Local232(),0,true);
                        Assert15(!c.FundPlanOk16(0),"plan broken");c.CutsTest16();
                        int other=c.Vhl7().First();
                        var field=c.FieldFor7();
                        int[] k=field.K,v=field.V;
                        field.K=k.Select(t=>t==0?other:t).ToArray();
                        field.V=v.Select(t=>t==other?0:t).ToArray();
                        Assert15(!c.Member16(0) && c.Member16(other) && c.FundDebt16(0)==60000000 &&
                            !c.ApplyFund16(c.Local232(),500,true).Applied &&
                            c.Schedule14(0,y,0).All(x=>x.Source!="league") &&
                            c.Schedule14(other,y,Terms65.All[other].External).Single(x=>x.Source=="league").Held16==13050000,
                            "promotion and demotion");
                        c.Adjust14(0,c.Reserved14(0)+20000000);
                        Assert15(c.Repay16(c.Local232(),20000000,true).Applied && c.FundDebt16(0)==40000000,"return after relegation");
                        field.K=k;field.V=v;
                        c.Club=other;c.TakeOffice232(other);c.Club=0;c.TakeOffice232(0);
                        Assert15(c.FundApprovals16(0,y)==1 && c.Attempted16(0),"manager switch");
                    }
                    c.Adjust14(0,c.Reserved14(0)+c.FundDebt16(0));
                    var key=c.KeyTest16("return");
                    int debt=(int)c.FundDebt16(0);
                    Assert15(Decision231.Local(c,Order.ClubLocal231(c,key,debt)).Ok &&
                        !Decision231.Local(c,Order.ClubLocal231(c,key,debt)).Ok && c.FundDebt16(0)==0 && c.Attempted16(0),"early return");
                }
                c.BalanceTest16("window "+y);
            }
            Assert15(c.FundApprovals16(0,2030)==2 && c.FundApprovals16(0,2031)==1,"rolling");
            c=Fresh15(0);
            c.Day=28;c.CutsTest16();c.Adjust14(0,-1000000);
            Assert15(c.ApplyFund16(c.Local232(),1000000,true).Applied,"reserve request");
            c.DecideFundDay16();
            Assert15(c.FundDebt16(0)==0 && c.Fund16.Reserved==1000000 && c.Fund16.Free==499000000,"reserve before pay");
            c.BalanceTest16("reserved");
            c=Reload15(c,"reservation");c.Day=30;
            c.TestMaturity65(0,500000,200000);c.PayWages65(0,false);
            c.SettleFundDay16();c.SettleFundDay16();
            Assert15(c.FundDebt16(0)==300000 && c.Requests16(0).Single().IssuedOn==30 && c.Fund16.Free==499700000 &&
                c.Fund16.Reserved==0 && c.Accounts[0].Unpaid73==0 && c.Money(0)==0,"partial unmet balance");
            c.BalanceTest16("released remainder");
            c=Fresh15(0);c.Leagues.Enabled=false;c.CutsTest16();
            c.Day=28;c.Adjust14(0,-1);
            c.ApplyFund16(c.Local232(),1000000,true);c.DecideFundDay16();
            c.Day=30;c.TestMaturity65(0,1000000,-1);
            Assert15(c.Support232(c.Local232(),true).Applied,"owner paid first");
            c.SettleFundDay16();
            Assert15(c.Fund16.Free==FundSeed16 && c.FundApprovals16(0,2026)==1 && c.FundDebt16(0)==0 &&
                c.Accounts[0].Unpaid73==0,"released all");
            c.BalanceTest16("no duplicate owner + fund");
        }

        internal static void QueueTest16()
        {
            foreach(bool reversed in new[]{false,true})
            {
                var c=Fresh15(0);c.CutsTest16();
                c.Day=15;c.TestMaturity65(3,240000000,-500000000);
                c.Day=20;c.TestMaturity65(2,319000000,-500000000);
                c.Day=25;c.TestMaturity65(0,175000000,-3000000);
                c.Day=55;
                int[] clubs={0,2,3};
                if(reversed)Array.Reverse(clubs);
                foreach(int i in clubs)
                {
                    var actor=i==0?c.Local232():c.Computer232(i);
                    c.Economy16(actor,true);
                    Assert15(c.ApplyFund16(actor,319000000,true).Applied,"queue "+i+" "+c.QuoteFund16(i,319000000).Denial);
                }
                c.DecideFundDay16();c.DecideFundDay16();
                Assert15(c.FundDebt16(3)==240000000 && c.FundDebt16(2)==250000000 && c.FundDebt16(0)==10000000 &&
                    c.Accounts[2].Unpaid73==69000000 && c.Fund16.Free==0 && c.Money(2)==-500000000,"priority and cap");
                c.Club=4;c.TakeOffice232(4);c.CutsTest16();
                c.TestMaturity65(4,100000000,-1000000);c.Day+=30;
                Assert15(c.ApplyFund16(c.Local232(),100000000,true).Applied,"empty request");
                c.DecideFundDay16();
                Assert15(c.Requests16(4).Single().Reason.Contains("Свободных средств нет") && c.FundApprovals16(4,2026)==0 &&
                    !c.ApplyFund16(c.Local232(),1,true).Applied,"empty refused");
                c.BalanceTest16("priority reversed="+reversed);
            }
            var a=Fresh15(0);
            a.Day=10;a.Adjust14(0,2000000000);a.CutsTest16();
            Assert15(a.QuoteFund16(0,1000000).Amount==0 && !a.Attempted16(0),"no need");
            foreach(int i in a.Offices7.Except(a.Khl7()))
                Assert15(!a.ApplyFund16(a.Computer232(i),500,true).Applied && a.FundPlanOk16(i) && a.FundDebt16(i)==0,"other leagues");
            a.Day=30;a.TestMaturity65(1,10000000,-1);
            a.Day=60;a.DecideFundDay16();
            Assert15(a.FundDebt16(1)==10000000 && !a.Attempted16(0),"AI only");
            a.BalanceTest16("AI, protected leagues and solvent manager");
        }
    }
}
