using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One file per season. Unknown payroll arrears are distinct from accrued
    // but not yet payable salary. The G6.3 adapter can supply evidence here.
    public sealed class Application7
    {
        [XmlAttribute] public int Year,Team,Base=75,School=8;
        [XmlAttribute] public bool Wants,Youth=true,Venue=true,Rented,Economy,Rescheduled,Independent=true;
        [XmlAttribute] public long WageArrears=-1,Overdue,Backing;
        [XmlAttribute] public int OfferedSeats;
    }

    public sealed class Verdict7
    {
        [XmlAttribute] public int Team,Rank,Seats,MinSeats,Potential,Skaters,Goalies,Base;
        [XmlAttribute] public long Funds,Plan,Debt,Flow,Payroll,Future,Receipts,Cash,Floor,Arrears,Due;
        [XmlAttribute] public bool Hard,CanV,Candidate,Ready,Offered,Conditional;
        [XmlAttribute] public double Score,Condition;
        public string Decision,Reason,Advice,VenueInfo;
        [XmlAttribute] public double Index72=-1;
        [XmlAttribute] public int Seasons72;
        [XmlAttribute] public bool Warning72,Review72;
    }

    public sealed class Review7
    {
        [XmlAttribute] public int Year,Stage;
        public List<Verdict7> Cases=new List<Verdict7>();
        public int[] Warned=new int[0];
        public string Summary;
        public Field7 Plan;
    }

    public partial class Career
    {
        internal Review7 Review7Now => Leagues?.Reviews.Find(r=>r.Year==SeasonYear);
        internal DateTime Deadline7 => new DateTime(SeasonYear+1,3,15);
        internal Application7 File7(int team)
        {
            var existing=Leagues.Files.Find(x=>x.Team==team && x.Year==SeasonYear);
            if(existing!=null)return existing;
            var a=new Application7{Team=team,Year=SeasonYear};
            var last=Leagues.Files.Where(x=>x.Team==team && x.Year<SeasonYear).OrderByDescending(x=>x.Year).FirstOrDefault();
            if(last!=null)
            {
                a.Overdue=last.Overdue;
                a.WageArrears=last.WageArrears;
            }
            var parent=Farms7().FirstOrDefault(f=>f.Id==Registry7.VId(team));
            a.Independent=parent==null || parent.Parent<0;
            int roll=Health.Risk("application/"+BargainingSeed+"/"+Registry7.Keys[team]+"/"+SeasonYear);
            bool senior=Offices7.Contains(team);
            a.Wants=team!=Club && (roll-15)*100/71<(senior?82:60);
            if(!senior)
            {
                var region=Registry7.Region(team);
                a.Backing=Registry7.Budget(team)*Million;
                a.Youth=region[8]=="1";
                a.School=a.Youth?8:6;
                a.Base=int.Parse(region[7]);
                a.OfferedSeats=int.Parse(region[9]);
                a.Venue=Arena.All[team].Seats>=2500;
            }
            else
            {
                var site=Infrastructure63(team);
                a.Base=Math.Min(100,65+Accounts[team].Medics*3+SchoolSpent41[team]/3+(int)(site.Training*15));
                a.Venue=Rights63(team)<=1 || Accounts[team].Lease>=0;
                // Existing tenants can renew their fallback arena for the same price.
                if(Alternative7(team) && team!=Club && Money(team)>60*Million) a.OfferedSeats=Seats7(team);
            }
            if(World73 && senior)
            {
                a.WageArrears=Accounts[team].Unpaid73;
                if(team>=Registry7.First)
                {
                    var r=Registry7.Region(team);
                    a.School=r[8]=="1" || Level63(team,Plan63.School)>0?8:6;a.Youth=a.School>=8;
                    if(Lower7(team))a.OfferedSeats=int.Parse(r[9]);
                }
            }
            Leagues.Files.Add(a);
            return a;
        }

        long Sponsorship7(int t,int year)
        {
            var a=Accounts[t];
            var deals=a.Retail6?.Deals.Where(x=>x.Covers(year)).ToArray()??new Sponsor6[0];
            return deals.Sum(d=>d.Annual)+(deals.Any(d=>d.Slot==0) || a.ThroughSeason<year?0:a.Guaranteed);
        }

        static int SeatsRequired7(int t,bool entrant)
        {
            if(!entrant)return Market6.Population(t)<100?2500:5500;
            if(t>=Registry7.First && Registry7.Keys[t]==105)return 7500;
            return Market6.Population(t)>500 || Arena.All.Take(Registry7.First).Count(a=>a.City==Arena.All[t].City)>1?9000:7500;
        }

        internal Verdict7 Evaluate7(int t)
        {
            int rank=Lower7(t)?Array.FindIndex(VhlTable(SeasonYear),x=>x.Id==Registry7.VId(t))+1:
                Array.FindIndex(Standings(),x=>x.Club==t)+1;
            return Assess7(t,rank);
        }

        Verdict7 Assess7(int t,int rank)
        {
            var f=File7(t);
            bool senior=Offices7.Contains(t), lower=Lower7(t);
            int next=SeasonYear+1;
            var rule=Competition7.K(next);
            var stadium=Arena.All[t];
            var b=senior?Accounts[t]:null;
            var site=senior?Infrastructure63(t):null;
            if(World73 && senior)
            {
                f.WageArrears=b.Unpaid73;
                f.Base=Math.Min(100,65+b.Medics*3+SchoolSpent41[t]/3+(int)(site.Training*15));
                if(Level63(t,Plan63.School)>0){f.School=8;f.Youth=true;}
            }
            bool rented=f.Rented || f.OfferedSeats>0;
            var v=new Verdict7{Team=t,Rank=rank,Candidate=lower,Offered=f.Wants,Base=f.Base,
                MinSeats=SeatsRequired7(t,lower),Seats=f.Rented?Seats7(t):f.OfferedSeats>0?f.OfferedSeats:
                    senior?Math.Min(site.Seats,Available63(t,August(next))):stadium.Seats,
                VenueInfo=senior?site.Arena+" · "+site.Rights+(site.Project==null?"":" · "+site.Project+" до "+DateOf(site.Completion)):"Региональная заявка",
                Condition=rented?86:senior?site.Condition:stadium.Condition,Debt=b?.Debt??0,
                Floor=rule.Floor*Million,Arrears=f.WageArrears,Due=f.Overdue,
                Cash=senior?Money(t):0};
            var pool=(senior?Players.Where(p=>p.Team==t):
                Independent41.Where(p=>p.AffiliateId==Registry7.VId(t))).Where(p=>!p.Retired && !p.Relief).ToArray();
            v.Skaters=pool.Count(p=>p.Position!="Вратарь");
            v.Goalies=pool.Length-v.Skaters;
            v.Potential=(int)(v.Seats*stadium.Demand*(senior?(.8+.003*b.Loyalty):1));
            var recent=senior?b.Journal.Where(e=>e.Day>=Math.Max(0,Day-364) && e.Day<=Day).ToArray():new ClubEntry[0];
            v.Flow=recent.Sum(e=>e.Net-e.DebtFlow+e.Investment-e.Other);
            v.Payroll=senior?AnnualWages(t):pool.Sum(p=>(long)p.Wage)*Million;
            v.Future=senior?ContractsOf41(t).Sum(p=>{
                int ad;return (long)Math.Max(0,WageYear41(p,next+1,out ad))*Million;
            })+OtherPayroll[t]*Million:v.Payroll;
            long dues=f.Overdue+Math.Max(0,f.WageArrears)+(b?.Accrued??0);
            long debt=Math.Min(v.Debt,12*Principal7(t))+v.Debt*12/100;
            long signed=senior?Sponsorship7(t,next):0;
            v.Funds=(senior?AnnualSupport(t)+AdvanceDeduction7(t)+signed:f.Backing)+v.Cash-dues;
            // Do not count projected ticket sales as signed sponsor guarantees.
            v.Receipts=(long)v.Potential*stadium.Ticket*34*65/100;
            long fixedCost=senior?AnnualStaff(t)+AnnualOperations(t)+AnnualSiteCost63(t,August(next),August(next+1))+34*site.MatchRent:245*Million;
            long roster=Math.Max(v.Future,Math.Max(v.Floor,rule.Cap*55*Million/100));
            long travel=(b?.Transport==1?70:96)*Million;
            v.Plan=roster*114/100+fixedCost+debt+travel+(f.OfferedSeats>0 && !f.Rented?45*Million:0);
            if(senior)fixedCost-=(34-(Vhl7().Length-1))*site.MatchRent;
            long vPlan=Math.Max(200*Million,Math.Max(v.Future,70*Million)*114/100+fixedCost+debt+65*Million);
            bool venue=(f.Venue||rented) && v.Seats>=v.MinSeats && v.Condition>=55;
            bool school=(t==8||t==9||t==21) || (f.School>=8 && f.Youth);
            bool depth=v.Goalies>=2 && v.Skaters>=16 && pool.Count(p=>p.Position=="Защитник")>=4;
            bool weak=v.Funds+v.Receipts<v.Plan;
            var prior=Leagues.Reviews.Find(r=>r.Year==SeasonYear-1)?.Cases.FirstOrDefault(x=>x.Team==t);
            bool losses=prior!=null && prior.Flow<0 && v.Flow<0 && v.Cash+v.Flow<0;
            bool chronic=senior && (losses || b.OverdraftDays>=60 || b.RedDays>=90 || v.Debt>Math.Max(200*Million,v.Funds/2));
            bool late=f.WageArrears>0 || f.Overdue>0;
            bool conflict=!f.Independent || Farms7().Any(a=>a.Id==Registry7.VId(t) && a.Parent>=0);
            bool lowCash=v.Funds<Math.Max(v.Floor,rule.Cap*55*Million/100);
            bool insolvent=(weak && (chronic || v.Funds+v.Receipts<v.Plan*65/100)) ||
                (lowCash && v.Cash<=0 && weak);
            v.CanV=(f.Venue||rented) && v.Seats>=2500 && v.Condition>=38 && f.School>=8 && !late && depth && !conflict &&
                v.Funds>=200*Million && v.Funds+v.Receipts*55/100>=vPlan;
            var issues=new List<string>();
            var action=new List<string>();
            if(conflict){issues.Add("зависимость от основной команды");action.Add("завершить фарм-договор и обеспечить собственную заявку");}
            if(!venue){issues.Add(!f.Venue&&!rented?"нет прав на домашний лёд":v.Seats<v.MinSeats?
                "арена "+v.Seats+" из "+v.MinSeats+" мест":"состояние арены "+v.Condition.ToString("0")+"/100");
                action.Add("арендовать запасную арену или закончить ремонт");}
            if(!school||f.Base<45){issues.Add("школа, молодёжная команда или база не готовы");action.Add("обеспечить подготовку молодёжи");}
            if(late){issues.Add("просрочено "+Amount41(f.Overdue+Math.Max(0,f.WageArrears))+" млн ₽");action.Add("погасить задолженность");}
            if(weak||lowCash){issues.Add("не хватает покрытия бюджета или гарантий на пол");
                action.Add("заключить спонсорский договор, продать дорогой контракт или сократить расходы");}
            if(chronic){issues.Add("длительный дефицит или высокая долговая нагрузка");action.Add("пересмотреть график долга и бюджет");}
            if(!depth){issues.Add("недостаточно глубины состава");action.Add("усилить основу и вратарскую позицию");}
            if(v.Flow<0 && senior && !weak)issues.Add("отрицательный поток покрыт запасом средств");
            if(v.Future>rule.Cap*Million){issues.Add("заявка требует сокращения обязательств");action.Add("проверить зачёт под потолком");}
            double strength=pool.OrderByDescending(p=>p.Overall).Take(15).Select(p=>(double)p.Overall).DefaultIfEmpty().Average();
            v.Score=100-rank*2+Math.Min(26,v.Potential/350.0)+Math.Min(25,25.0*v.Funds/v.Plan)+strength*.35+v.Base*.20;
            v.Hard=!venue || !school || late || insolvent || f.Base<35 || (!depth && weak && chronic);
            v.Conditional=!v.Hard && (weak || chronic || !depth || f.Base<45 || v.Funds<v.Plan || v.Future>rule.Cap*Million);
            v.Ready=!v.Hard && !conflict && f.Base>=45 && depth && !weak && !lowCash &&
                v.Funds>=v.Plan && v.Potential>=3200 && strength>=61 && v.Future<=rule.Cap*Million;
            if(lower && v.Potential<3200)issues.Add("низкий потенциальный спрос");
            if(lower && !depth && conflict){issues.Clear();issues.Add("фарм-соглашение, нет независимого состава");}
            if(lower && !v.Ready && !v.Hard && !conflict && v.Funds<v.Plan)issues.Add("нет полных финансовых гарантий");
            if(lower && strength<61 && !conflict)issues.Add("неконкурентоспособная основа");
            if(!lower && v.Conditional && issues.Count==0)issues.Add("часть бюджета зависит от продаж билетов");
            AssessHistory72(v,issues,action);
            v.Decision=lower?(!f.Wants?"Заявка не подана":v.Ready?"Кандидат допущен":"Отказ кандидату"):
                v.Hard?"Оздоровление":v.Conditional?"Условный допуск":"Лицензия подтверждена";
            v.Reason=issues.Count==0?"Условия выполнены":string.Join(" · ",issues);
            v.Advice=action.Count==0?"Сохранить резерв до регистрации состава.":string.Join(". ",action)+".";
            return v;
        }

        long Principal7(int team)
        {
            bool spread=Leagues!=null && Leagues.Files.Any(f=>f.Team==team && f.Rescheduled && f.Year>=SeasonYear-1);
            return spread?2500000L:5000000L;
        }

        internal string Relief7(string kind)
        {
            if(!Dynamic7 || Review7Now?.Stage==4 || Review7Now==null && Date>new DateTime(SeasonYear+1,3,1))return "Приём документов завершён.";
            var f=File7(Club);
            var b=Accounts[Club];
            if(kind=="bid" && Lower7(Club))
            {
                if(Date>new DateTime(SeasonYear+1,3,1))return "Приём заявок завершён 1 марта.";
                if(!f.Wants && !f.Independent)return "Сначала урегулируйте зависимость и прекратите соглашение.";
                f.Wants=!f.Wants;
                return f.Wants?"Заявка на вступление в КХЛ подана.":"Клуб отказался от повышения.";
            }
            if(kind=="economy" && !f.Economy)
            {
                f.Economy=true;b.CampMode=0;b.Transport=1;b.PricePlan=2;
                return "Выбраны своя база, экономичный проезд и тариф на максимальную выручку.";
            }
            if(kind=="loan")return Borrow();
            if(kind=="reschedule" && b.Debt>0 && !Leagues.Files.Any(x=>x.Team==Club && x.Rescheduled))
            {
                if(Money(Club)<2*Million)return "Недостаточно денег на комиссию.";
                Post(Club,new ClubEntry{Day=Day,Costs=2*Million,Description="Перенос платежей по кредиту"});
                f.Rescheduled=true;b.DebtMonths=(int)Math.Ceiling(b.Debt/2500000.0);
                return "Основной платёж снижен до 2,5 млн ₽ на текущий и следующий сезоны. Проценты и весь долг сохранены.";
            }
            if(kind=="rent" && !f.Rented)
            {
                if(Money(Club)<45*Million)return "Для аренды нужно 45 млн ₽.";
                Post(Club,new ClubEntry{Day=Day,Rent=45*Million,Description="Запасная арена · "+SeasonName(SeasonYear+1)});
                f.Rented=true;
                return "Запасная арена на "+Seats7(Club)+" мест закреплена на следующий сезон.";
            }
            if(kind=="pay" && World73 && b.Unpaid73>0)
            {
                PayDue73(Club,false);
                return PayInfo73(Club);
            }
            if(kind=="pay" && (f.Overdue>0 || f.WageArrears>0))
            {
                long cost=f.Overdue+Math.Max(0,f.WageArrears);
                if(Money(Club)<cost)return "Не хватает средств на погашение.";
                Post(Club,new ClubEntry{Day=Day,Settlement=cost,Description="Погашение подтверждённой просрочки"});
                f.Overdue=0;f.WageArrears=0;
                return "Задолженность погашена.";
            }
            return "Решение уже использовано или не требуется.";
        }
    }
}
