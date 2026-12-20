using System;
using System.IO;
using System.Linq;
using System.Text;
using static CoopChecks;
using static HockeyOffice.CheckClub23;

namespace HockeyOffice
{
    // One prepared mixed room. Uses no listener or client and advances no matches.
    internal static class Rc5Money
    {
        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                string root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                Check(!string.IsNullOrEmpty(root) && Directory.Exists(root),"isolated HOCKEY_HOME");
                string slot=Path.Combine(root,"rc5-money-"+Guid.NewGuid().ToString("N")+".hcoop");
                var people=People(3);
                int team=NhlRules82.Team("CHI"),v=Registry7.Lower.First();
                Check(Career.StaffCredit86(team,0,3)==30000000 && Career.StaffCredit86(0,team,30)==3000000,
                    "staff buyout conversion in both directions");
                people[0].Club=0;people[1].Club=team;people[2].Club=v;
                long balance,monthly;
                using(var s=Session.Create(slot,3,false,people,4204))
                {
                    var c=s.Model;
                    var who=s.Enter(1,people[1].Pin);
                    var lower=s.Enter(2,people[2].Pin);
                    Check(!s.Lan && c.Offices7.Distinct().Count()==84,"three leagues in memory");
                    var a=c.Accounts[team];
                    var h=c.SnapshotFor62(team);
                    Check(c.BudgetDate86(team)=="30.06.2027" && c.BudgetDate86(v)=="31.05.2027" &&
                        h.Reserve.Length==c.Reserve82.Count(p=>p.Team==team) &&
                        h.Horizon[0].Floor==769 && h.Horizon[1].Floor==839 && h.Horizon[0].Ceiling==1040 &&
                        Math.Abs(h.Horizon[0].Payroll*1e6-c.AnnualWages(team))<1 &&
                        c.Forecast41(team).Payroll==c.AnnualWages(team),"calendar, reserve and USD forecast");
                    Check(a.Retail6.Currency=="USD" && c.Accounts[v].Retail6.Currency=="RUB" &&
                        a.Retail6.Items.Count(x=>x.Kind==1)==c.Players.Count(p=>p.Team==team),"opening named merchandise");
                    var works=Read(s,who,"works");
                    var project=works.Rows.Single(x=>x.Cells[0]==Career.Projects[Plan63.Lab]);
                    Check(works.Team==team && project.Cells[3]==ClubMoney86.M(team,12000000) &&
                        project.Info.Contains(ClubMoney86.Cash(team,12000000)) &&
                        Read(s,who,"budget").Rows[0].Info.Contains("USD") &&
                        Read(s,lower,"budget").Rows[0].Info.Contains("₽") &&
                        !s.Handle(lower,new Query{Kind="club23",Target="budget/0",Year=c.SeasonYear,Club=team}).Result.Ok,
                        "private budget and correct project price");
                    Check(Read(s,lower,"works").Rows.Single(x=>x.Cells[0]==Career.Projects[3]).Key==null,
                        "tenant cannot expand alone");
                    Console.WriteLine("PASS "+Hockey.Clubs[team]+" / "+c.Funds86(team)+"\n"+c.SeasonPlan86(team,h.Horizon[1]));
                    var gate=Read(s,who,"gate").Rows.Single(x=>x.Key=="gate/rates");
                    Send(s,who,Choose(s,who,gate,1400));
                    Check(a.Ticket==1400 && Read(s,who,"gate").Rows.Any(x=>x.Cells.Contains(ClubMoney86.Cash(team,1400))),
                        "ticket persistence");
                    var stock=a.Retail6.Items.First(x=>x.Kind==0);
                    long old=c.Money(team);
                    var buy=Choose(s,who,Read(s,who,"store").Rows.Single(x=>x.Key=="store/"+ClubBoard23.ItemKey231(stock)),
                        stock.Price,0,2,1);
                    Send(s,who,buy);
                    Check(Send(s,who,buy).Repeat && c.Money(team)==old-stock.Unit*2,"inventory charged once");
                    var sponsor=Read(s,who,"partners").Rows.First(x=>x.Key!=null && x.Key.StartsWith("partners/deal-"));
                    Send(s,who,Choose(s,who,sponsor));
                    Check(a.Retail6.Deals.Any(x=>x.Name==sponsor.Cells[1]),"sponsorship commitment");
                    var rookie=c.Reserve82.FirstOrDefault(x=>x.Team==team && x.AgeIn(c.SeasonYear)<23);
                    Check(rookie!=null,"young NHL reserve");
                    double before=c.Practice63(rookie);
                    var school=Read(s,who,"health").Rows.First(x=>x.Key!=null && x.Key.StartsWith("health/school-"));
                    Send(s,who,Choose(s,who,school));
                    Check(c.Practice63(rookie)>before,"real reserve drill effect");
                    var cost=c.EstimateWork63(team,Plan63.Lab);
                    balance=c.Money(team)-cost.Now;
                    monthly=c.MonthlyUpkeep(team)+cost.Monthly;
                    long cap=c.Limits41(team,registered:true).Cap;
                    var command=Choose(s,who,project);
                    Send(s,who,command);
                    Check(Send(s,who,command).Repeat && c.Money(team)==balance && c.Limits41(team,registered:true).Cap==cap,
                        "project once and no salary cap effect");
                    Console.WriteLine("PASS ticket "+ClubMoney86.Cash(team,a.Ticket)+", stock, "+sponsor.Cells[1]+
                        ", reserve "+rookie.Name+" "+before.ToString("F3")+" -> "+c.Practice63(rookie).ToString("F3")+
                        ", diagnostics "+ClubMoney86.Cash(team,cost.Now)+", "+cost.Days+" days");
                    Saves.Write(c,slot);
                }
                using(var s=Session.Load(slot))
                {
                    var c=s.Model;var a=c.Accounts[team];
                    Check(!s.Lan && a.Work==Plan63.Lab && a.Ticket==1400 && c.Money(team)==balance,"saved project");
                    c.Day=2;c.FinanceDay();
                    int ai=Nhl82.Teams.First(t=>t!=team && c.SchoolSpent41[t]>0);
                    long aiCash=c.Money(ai);c.FinanceDay();
                    Check(c.Money(ai)==aiCash && c.Accounts[ai].Journal.Count(e=>e.Description!=null &&
                        e.Description.StartsWith("Академия") && e.Day==2)==1,"single AI payment");
                    Console.WriteLine("PASS AI "+Hockey.Clubs[ai]+" "+ClubMoney86.Amount(ai,c.SchoolSpent41[ai]*1000000L));
                    // The morning can include legitimate shop operations. Measure only
                    // the commissioning step and count project invoices separately.
                    long prior=c.Money(team);
                    c.Day=a.Completion;c.CompleteWorks(team);c.CompleteWorks(team);
                    Console.WriteLine($"commission {a.Work} stage {c.Level63(team,Plan63.Lab)} monthly {c.MonthlyUpkeep(team)}/{monthly} balance {c.Money(team)}/{prior} issued {balance}");
                    Check(a.Work==-1 && c.Level63(team,Plan63.Lab)==1 && c.MonthlyUpkeep(team)==monthly &&
                        c.Money(team)==prior && a.Journal.Count(x=>x.Investment>0 && x.Description==Career.Projects[Plan63.Lab])==1,
                        "commission once after load");
                    var skater=c.Players.First(x=>x.Team==team);
                    skater.ReturnDay=c.Day+125;
                    c.AsManager(team,()=>{
                        int w=c.Window63(skater);c.Day+=90;
                        Check(c.Window63(skater)<w,"narrower recovery estimate");
                        Console.WriteLine("PASS diagnostics "+w+" -> "+c.Window63(skater)+" days");
                    });
                    var match=c.Fixtures7(team,c.SeasonYear).First(f=>f.Home==team);
                    c.Day=match.Day-1;
                    Check(!c.EventAllowed(team),"NHL arena in use");
                    c.Day=(new DateTime(2027,6,6)-Fixture.Start).Days;
                    Check(c.SnapshotFor62(team).Year==2026 && c.PayrollYear86(v)==2027,"June payroll boundary");
                    Console.WriteLine("PASS venue calendar and June rollover");
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
