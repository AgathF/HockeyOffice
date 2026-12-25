using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public enum Direction62 { Stable, Cup, Playoffs, Youth, Rebuild, Recovery }

    // Only decisions and clocks survive a save. The projections are derived, not a second ledger.
    public sealed class OfficePlan62
    {
        [XmlAttribute] public int Team, Since=-1, Review=-100, Confirm, LastMarket=-100, Listing=-100;
        [XmlAttribute] public int PublicDay=-100, StaffDay=-100, Warnings, RenewDay=-100;
        [XmlAttribute] public int Dialogue, RequestDay=-100, DeferUntil=-1, DeferCount;
        [XmlAttribute] public int Points, Games, Year, LastCheck=-1;
        [XmlAttribute] public Direction62 Course, Pending;
        [XmlAttribute] public string Reason, Coach, Topic, Deferred, DeferredPlayer;
        [XmlAttribute] public bool Urgent;
        public Manager62 Manager;
    }

    public sealed class Manager62
    {
        [XmlAttribute] public int Risk, Patience, Thrift, Youth, Veterans, Stars, Activity, Loyalty, Trade, Tolerance, Term;
        internal static Manager62 Create(int seed,int t,ClubProfile club)
        {
            // Different salts, no draws from the simulation or contract RNG.
            Func<string,double,int> trait=(key,shift)=>(int)Measurements.Bound(
                Health.Risk("gm/"+seed+"/"+t+"/"+key)+shift,5,95);
            double win=11-club.Target;
            return new Manager62 {
                Risk=trait("risk",win), Patience=trait("patience",-win),
                Thrift=trait("thrift",(75-club.Media)*.35), Youth=trait("youth",-1.6*win),
                Veterans=trait("experience",win), Stars=trait("draw",(club.Media-70)*.6),
                Activity=trait("activity",win*.7), Loyalty=trait("loyalty",0),
                Trade=trait("trades",0), Tolerance=trait("bench",-win), Term=trait("term",0)
            };
        }
    }

    internal sealed class Season62
    {
        internal int Year, Floor, Ceiling, Expiring, Aging, Graduates;
        internal double Payroll, Cap, Replacements, Staff, Income, Operations, DebtService, Space, FreeCash;
    }

    internal sealed class Snapshot62
    {
        internal int Team, Day, Year, Rank, Games, Points, Target, Injured, Young, Shallow, Expiring;
        internal double Strength, Age, Low, Debt, Balance, Trend, Mood, Climate;
        internal Player[] Roster, Reserve;
        internal Season62[] Horizon;
        internal Need62 Needs;
    }

    public partial class Career
    {
        public List<OfficePlan62> Offices62=new List<OfficePlan62>();
        readonly Dictionary<int,Snapshot62> snapshots62=new Dictionary<int,Snapshot62>();
        internal readonly Queue<string> Decisions62=new Queue<string>();
        internal void Trace62(int t,string text)
        {
            if(Decisions62.Count>=96) Decisions62.Dequeue();
            Decisions62.Enqueue(Date.ToString("dd.MM.yyyy")+" · "+Hockey.Clubs[t]+" · "+text);
        }

        internal OfficePlan62 Office62(int t)
        {
            var s=Offices62.Find(x=>x.Team==t);
            if(s==null) { s=new OfficePlan62 {Team=t}; Offices62.Add(s); }
            if(s.Manager==null) s.Manager=Manager62.Create(BargainingSeed,t,ProfileFor(t));
            return s;
        }

        void Changed62(int t,bool urgent=false)
        {
            if(t<0) return;
            board62=null;
            snapshots62.Remove(t);
            if(urgent && !Managed(t)) Office62(t).Urgent=true;
        }

        internal Snapshot62 SnapshotFor62(int t,TableRow[] table=null)
        {
            Snapshot62 s;
            int fiscal=PayrollYear86(t);
            if(table==null && snapshots62.TryGetValue(t,out s) && s.Year==fiscal &&
                Day==s.Day) return s;
            var state=Office62(t);
            var team=Players.Where(p=>p.Team==t && !p.Relief && !p.Retired && !p.InSystem)
                .OrderByDescending(p=>p.Overall).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            var reserve=(Nhl82.Is(t)?Reserve82:Farm).Where(p=>p.Team==t && !p.Relief && !p.Retired).ToArray();
            var core=team.Take(12).ToArray();
            if(Nhl82.Is(t)) table=NhlStandings82(SeasonYear);
            else if(Lower7(t)) table=VhlTable(SeasonYear).Select(x=>new TableRow{Club=Registry7.VSlot(x.Id),Played=x.Games,Points=x.Points}).ToArray();
            else if(table==null) table=Standings();
            var row=table.First(x=>x.Club==t);
            var a=Accounts[t];
            int interval=state.Year==SeasonYear ? row.Played-state.Games : 0;
            s=new Snapshot62 {
                Team=t, Day=Day, Year=fiscal, Roster=team, Reserve=reserve, Target=ProfileFor(t).Target,
                Strength=core.Select(p=>p.Overall).DefaultIfEmpty(62).Average(),
                Age=core.Select(p=>p.AgeIn(fiscal)).DefaultIfEmpty(26).Average(),
                Young=team.Concat(reserve).Count(p=>p.AgeIn(fiscal)<=23 && p.Overall>=73),
                Shallow=FarmRoles.Sum(pos=>Math.Max(0,RoleSlots(pos)-team.Count(p=>p.Position==pos && p.ReturnDay<=Day))),
                Expiring=core.Count(p=>p.ContractEnd41+p.NextTerm41==fiscal+1),
                Injured=core.Count(p=>p.ReturnDay>Day),
                Rank=Array.IndexOf(table,row)+1, Games=row.Played, Points=row.Points,
                Trend=interval>=4 ? (row.Points-state.Points)/(2.0*interval)-.50 : 0,
                Mood=team.Select(p=>(double)p.Morale).DefaultIfEmpty(50).Average(), Climate=TeamClimate(t),
                Balance=Money(t)/1e6, Debt=a.Debt/1e6
            };
            var forecast=Forecast41(t);
            s.Low=(forecast.Low-forecast.Bids)/1e6;
            s.Horizon=Budget62(s,forecast);
            s.Needs=Needs62(s);
            snapshots62[t]=s;
            return s;
        }

        // Millions of ledger units. The wage book is in whole USD for NHL clubs.
        Season62[] Budget62(Snapshot62 s,Outlook41 forecast)
        {
            int t=s.Team;
            var a=Accounts[t];
            bool nhl=Nhl82.Is(t);
            var contracts=(nhl?Main82(t).Concat(Subs82(t)):ContractsOf41(t)).ToArray();
            var gates=a.Journal.Where(e=>e.Capacity>0 && e.Day<=Day).Reverse().Take(12).ToArray();
            double gate=gates.Length==0 ? (a.Ticket*Math.Max(0,Math.Min(Arena.All[t].Seats,Physical63(t))-PassDemand(t,a.Discount))*.78-MatchRent(t))/1e6
                : gates.Average(e=>GateNet65(t,e))/1e6;
            double support=AnnualSupport(t)/1e6;
            double partners=(Active65?Finance65[t].Bills.Where(x=>x.Source=="ad" && x.Year==SeasonYear).Sum(x=>x.Value):12*PartnerMonth6(t))/1e6;
            double loans=s.Debt, cash=s.Balance;
            var result=new Season62[3];
            for(int i=0;i<3;i++)
            {
                int y=s.Year+i;
                var r=result[i]=new Season62 {Year=y,Floor=nhl?(int)(NhlRules82.Lower(y)/100000):
                    Lower7(t)?0:KhlRules41.Floor(y),Ceiling=Cap73(t,y)};
                if(nhl)
                {
                    var ledger=Count82(t,y);
                    r.Payroll=ledger.Cash/1e5;
                    r.Cap=Math.Max(0,ledger.Used-ledger.Relief)/1e5;
                }
                else
                {
                    r.Payroll=i==0 ? AnnualWages(t)/1e6 : OtherPayroll[t]+contracts.Sum(p=>WageAt41(p,y));
                    r.Cap=(i==0 ? Limits41(t,registered:true).Cap : FutureCap41(t,y))/1e6;
                }
                r.Expiring=contracts.Count(p=>p.ContractEnd41+p.NextTerm41==y+1);
                r.Aging=s.Roster.Count(p=>p.AgeIn(y)>=(Keeper42(p)?34:32));
                foreach(string pos in FarmRoles)
                {
                    var group=s.Roster.Where(p=>p.Position==pos).Take(RoleSlots(pos)+1).ToArray();
                    var open=group.Where(p=>p.ContractEnd41+p.NextTerm41<=y).ToArray();
                    int vacancies=Math.Max(0,RoleSlots(pos)-group.Length);
                    var ready=s.Reserve.Where(p=>p.Position==pos && p.AgeIn(y)<=25 && p.Overall>=70 &&
                        p.ReturnDay<=Day && (p.JuniorRights || p.ContractEnd41+p.NextTerm41>y))
                        .OrderByDescending(p=>p.Overall).Take(vacancies+open.Count(p=>p.AgeIn(y)>=32)).ToArray();
                    r.Graduates+=ready.Length;
                    int covered=ready.Length;
                    double replacement=Lower7(t) ? (pos=="Вратарь"?5:4) : (pos=="Вратарь"?16:12);
                    r.Replacements+=ready.Sum(p=>p.JuniorRights?Math.Max(3,p.Wage):0);
                    foreach(var p in open.OrderByDescending(p=>p.AgeIn(y)))
                    {
                        int age=p.AgeIn(y);
                        if(age>=32 && covered>0) { covered--; continue; }
                        double growth=age<=24 ? 1+.08*i : age>=(Keeper42(p)?34:32) ? 1-.08*i : 1;
                        r.Replacements+=Math.Max(3,(age>=35 ? replacement : Math.Max(p.Wage,LeagueWage42(p,t))*growth)*r.Ceiling/Cap73(t,s.Year));
                    }
                    r.Replacements+=replacement*Math.Max(0,vacancies-covered);
                }
                // Named hires are prepaid by the signing entry. Only plan renewals when due.
                int start=(PayrollStart86(t,y)-Fixture.Start).Days, end=(PayrollEnd86(t,y)-Fixture.Start).Days;
                r.Staff=AnnualStaff(t)/1e6+StaffDeals.Where(d=>d.Club==t && d.Until<end &&
                    (d.Until>=Math.Max(start,Day) || i>0)).Sum(d=>d.Salary);
                double committed=(a.Retail6?.Deals.Where(d=>d.Covers(y)).Sum(d=>d.Annual)??0)/1e6;
                r.Income=support+(i==0 ? partners : AdvanceDeduction7(t)/1e6+committed+.65*Math.Max(0,partners-committed))+
                    gate*HomeCount7(t)+PassSales(t,a.Discount)/1e6;
                r.Operations=(AnnualOperations(t)+AnnualSiteCost63(t,start,end))/1e6+HomeCount7(t)*3.1+CampCost(t,a.CampMode)/1e6;
                if(Active65)r.Operations+=Finance65[t].Affiliate/1e6;
                r.DebtService=i==0 ? forecast.LoanService/1e6 : Math.Min(60,loans)+
                    Enumerable.Range(0,12).Sum(m=>Math.Max(0,loans-5*m)*.01);
                if(Active65)r.DebtService+=(i==0?forecast.FundService:
                    Parts16(t).Where(p=>p.Due>=start && p.Due<end).Sum(p=>p.Left))/1e6;
                loans=i==0 ? forecast.Debt/1e6 : Math.Max(0,loans-60);
                r.Space=r.Ceiling-r.Cap-r.Replacements;
                cash=i==0 ? (forecast.End-forecast.Bids)/1e6 :
                    cash+r.Income-r.Staff-r.Operations-r.DebtService-(Active65?1+Terms65.All[t].Bps/10000.0:1.14)*Math.Max(r.Floor,r.Payroll+r.Replacements);
                r.FreeCash=cash;
            }
            return result;
        }

        internal Direction62 Recommend62(Snapshot62 s,out string why)
        {
            var gm=Office62(s.Team).Manager;
            int gap=s.Games>=14 ? s.Rank-s.Target : 0;
            bool aging=s.Age>=29.4 || s.Horizon[1].Aging>=8;
            bool fragile=s.Horizon.Skip(1).Any(x=>x.Space<0 || x.FreeCash< -120);
            if(s.Balance<0 || Accounts[s.Team].RedDays>7 || s.Balance-s.Debt< -45 ||
                (s.Low< -120 && fragile && s.Balance-s.Debt<50+gm.Thrift))
            {
                why="Дефицит средств с учётом долга и будущих договоров";
                return Direction62.Recovery;
            }
            if((s.Games>=24 && gap>=6 && (aging || s.Expiring>=6)) ||
                (s.Target>=15 && s.Strength<78.5 && (aging || s.Expiring>=7)))
            {
                why="Слабая отдача ядра и необходимость обновлять договоры";
                return Direction62.Rebuild;
            }
            if(s.Strength>=81.5 && s.Shallow<=2 && gap<=5 &&
                (s.Target<=5 || s.Games>=24 && s.Rank<=4))
            {
                why="Ядро соответствует задаче бороться за Кубок";
                return Direction62.Cup;
            }
            if((aging || s.Expiring>=7 || gm.Youth>=67) && s.Young>=3 && (gap>=3 || s.Target>=11))
            {
                why="В резерве есть кандидаты для смены поколений";
                return Direction62.Youth;
            }
            if(s.Target<=12 && gap<7 || s.Games>=18 && s.Rank<=15 && s.Strength>=79)
            {
                why="Задача клуба и положение в таблице позволяют бороться за плей-офф";
                return Direction62.Playoffs;
            }
            why="Сохраняем ядро и закрываем отдельные вакансии";
            return Direction62.Stable;
        }

        internal void Revisit62(Snapshot62 s)
        {
            var a=Office62(s.Team);
            if(Day-a.Review<21) return;
            string reason;
            var next=Recommend62(s,out reason);
            a.Confirm=next==a.Pending ? a.Confirm+1 : 1;
            a.Pending=next;
            if(a.Since<0 || (next!=a.Course && a.Confirm>=2 && Day-a.Since>=35+a.Manager.Patience/3))
            {
                a.Course=next; a.Since=Day; a.Reason=reason;
                Trace62(s.Team,"курс "+next+" · "+reason);
            }
            a.Review=Day;
        }

        ClubPlan419 StrategyWeights62(int t,ClubPlan419 basePlan)
        {
            var state=Offices62.Find(x=>x.Team==t);
            if(state?.Manager==null || state.Since<0 || Managed(t)) return basePlan;
            var g=state.Manager;
            var d=state.Course;
            double win=d==Direction62.Cup ? .93 : d==Direction62.Playoffs ? .67 : d==Direction62.Stable ? .45 : .17;
            double youth=d==Direction62.Rebuild ? .96 : d==Direction62.Youth ? .84 : d==Direction62.Cup ? .14 : .41;
            return new ClubPlan419 {
                Win=Measurements.Bound(.65*win+.2*basePlan.Win+.0015*g.Risk,0,1),
                Youth=Measurements.Bound(.72*youth+.0028*g.Youth,0,1),
                Budget=d==Direction62.Recovery ? .99 : Measurements.Bound(.62*basePlan.Budget+.0038*g.Thrift,0,1)
            };
        }
    }
}
