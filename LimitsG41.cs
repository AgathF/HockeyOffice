using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class KhlRules41
    {
        internal static int Ceiling(int year) { return year==2026 ? 950 : year<2026 ? 900 : 1000; }
        internal static int Floor(int year) { return year==2026 ? 525 : year<2026 ? 475 : 600; }
        internal static int Year(DateTime date) { return date.Year-(date.Month<6 ? 1 : 0); }
        internal static DateTime Start(int year) { return new DateTime(year,year==2026 ? 8 : 6,1); }
        internal static DateTime End(int year) { return new DateTime(year+1,6,1); } // exclusive
        internal static int Days(int year) { return (End(year)-Start(year)).Days; }
        internal static long Minimum(DateTime date,DateTime registration)
        {
            int y=Year(date);
            return date>=registration && date<=new DateTime(y+1,1,25) ? Floor(y)*900000L : 0L;
        }
    }

    public sealed class PayLine41
    {
        [XmlAttribute] public string Player;
        [XmlAttribute] public int Team, Year, LastDay = -1;
        [XmlAttribute] public long Cost, Base, EarnedCap, Ad;
        [XmlAttribute] public bool Seconded;
        [XmlAttribute] public long ReleasedCap, ReleasedAd;
    }
    public sealed class FloorLog41
    {
        [XmlAttribute] public int Team, Year, LegacyDays, InterimDays, CapDays, LastDay = -1;
        [XmlAttribute] public long FinalBase, Levy;
        [XmlAttribute] public bool Closed;
    }
    public sealed class Departure41
    {
        [XmlAttribute] public string Player;
        [XmlAttribute] public int Team, Year, End, Day;
        [XmlAttribute] public long OldCap, Retained, Qualified, Severance, EligibleSeverance;
        [XmlAttribute] public bool Summer, Certified;
        [XmlAttribute] public long Deferred42, Paid42;
        [XmlAttribute] public bool FloorEligible42;
        [XmlElement("AnnualCap")] public long[] Original42;

        internal long Instalment(DateTime date)
        {
            if (Deferred42 <= Paid42 || date.Day != 1) return 0;
            int months = 12 * (End-Year-1);
            int k = (date.Year-Year-1)*12 + date.Month-5;
            if (k < 1 || k > months) return 0;
            long previous = Deferred42*(k-1)/months;
            return Math.Max(0, Deferred42*k/months-Math.Max(previous,Paid42));
        }

        internal long SeasonCharge(int year)
        {
            if (year <= Year || year >= End || Deferred42 == 0) return 0;
            return Career.Portion41(Deferred42, year-Year-1, End-Year-1);
        }
    }
    internal struct Limit41
    {
        internal long Cap, Floor, Payroll, EligibleAd, Next, Bonus;
        internal void Complete()
        {
            Cap-=Math.Min(50000000L,EligibleAd);
        }
    }

    public partial class Career
    {
        const long Million41=Package41.M;
        public List<Departure41> Departures41=new List<Departure41>();
        public List<PayLine41> SeasonPay41=new List<PayLine41>();
        public List<FloorLog41> FloorChecks41=new List<FloorLog41>();
        public int[] RegistrationDays41;
        public int LastAccrual41=-1, PartialHistory41;
        internal void RestoreFinance41()
        {
            if(LastAccrual41<0)
            {
                PartialHistory41=FinanceYear41;
                LastAccrual41=Day;
            }
        }
        Dictionary<string,PayLine41> payIndex41;
        internal static string Amount41(long rub) { return (rub/1000000m).ToString("0.##"); }
        internal int FinanceYear41 { get {return KhlRules41.Year(Date);} }
        internal DateTime Registration41(int team,int year)
        {
            if(Nhl82.Is(team))return NhlRules82.Filing(year);
            if (RegistrationDays41!=null && team<RegistrationDays41.Length && RegistrationDays41[team]>0)
            {
                var d=Fixture.Start.AddDays(RegistrationDays41[team]);
                if(KhlRules41.Year(d)==year) return d;
            }
            return Fixture.Start.AddDays(Schedule(year)[0].Day-2);
        }
        internal bool Registered41(int team) {return Date>=Registration41(team,FinanceYear41);}
        internal long Minimum41(int team)
        {
            if(Nhl82.Is(team))return Date<NhlRules82.Filing(CapYear82)?0:10*NhlRules82.Lower(CapYear82);
            return Lower7(team)?0:KhlRules41.Minimum(Date,Registration41(team,FinanceYear41));
        }
        static string Key41(int team,string id) {return team+"/"+id;}
        PayLine41 Line41(int team,Player p,bool create=false)
        {
            if(payIndex41==null)payIndex41=SeasonPay41.ToDictionary(x=>Key41(x.Team,x.Player));
            string key=Key41(team,p.Id);
            PayLine41 line;
            if(!payIndex41.TryGetValue(key,out line) && create)
            {
                line=new PayLine41{Year=FinanceYear41,Player=p.Id,Team=team};
                payIndex41.Add(key,line);SeasonPay41.Add(line);
            }
            return line!=null && line.Year==FinanceYear41 ? line : null;
        }
        internal static long Portion41(long annual,int day,int days)
        {
            return annual*(day+1)/days-annual*day/days;
        }
        void AccrueEconomy41()
        {
            if(LastAccrual41>=Day)return;
            int y=FinanceYear41, days=KhlRules41.Days(y), d=(Date-KhlRules41.Start(y)).Days;
            if(SeasonPay41.Count>0 && SeasonPay41[0].Year!=y){SeasonPay41.Clear();payIndex41=null;}
            foreach(int team in Offices7)
                {
                long other=Nhl82.Is(team)?Accrual82(team):Portion41(OtherPayroll[team]*Million41,d,days);
                Accounts[team].Accrued+=other;
                if(World73 || Room!=null)Accounts[team].Accrued73+=other;
            }
            foreach(var p in Players.Concat(Farm))
            {
                if(p.Team<0 || p.Retired || p.Relief || p.JuniorRights || Nhl82.Is(p.Team))continue;
                int team=p.Team;
                var line=Line41(team,p,true);
                var pkg=Package41.Read(p,p.InSystem);
                long cash=Portion41(pkg.Club,d,days);
                Accounts[team].Accrued+=cash;
                if(World73 || Room!=null)Accounts[team].Accrued73+=cash;
                line.Cost+=cash;line.LastDay=Day;
                if(!p.InSystem || p.ShortUntil>Day)
                {
                    line.Base+=Portion41(pkg.Base,d,days);
                    line.EarnedCap+=Portion41(pkg.Guarantee,d,days);
                    line.Ad+=Portion41(pkg.Qualified,d,days);
                }
                else line.Seconded=true;
            }
            LastAccrual41=Day;
        }

        static bool DailyRate41(Player p,int year,Package41 pkg)
        {
            return p.TwoWay && p.TermsG41!=null && p.TermsG41.SecondTeamCertified &&
                p.AgeIn(year)>=21 && p.AgeIn(year)<=23 && pkg.Farm+pkg.BonusReserve<=4000000;
        }
        internal long Charge41(Player p,int y,bool farm,bool registered,int newWage=0,int payer=-1,int cut29=0)
        {
            if(Nhl82.Is(payer<0?p.Team:payer))
            {
                var rate=Rate82(p,y,newWage);
                return 10*(registered?rate.Charge(farm):rate.SummerLow);
            }
            if(p.AgeIn(y)<=20 || (newWage==0 && (p.JuniorRights || p.Relief || p.Retired))) return 0;
            if(!registered && (newWage>0 ? NewTwoWay41(p,newWage) : p.TwoWay)) return 0;
            var pkg=Package41.Read(p,false,newWage,cut29:cut29);
            int recipient=payer<0 ? p.Team : payer;
            if(newWage>0)return Reentry42(recipient,p,y,pkg.Cap);
            if((payer<0 || payer==p.Team) && p.TermsG41?.InjuryCertificate==true && p.ReturnDay>Day && Fixture.Start.AddDays(p.ReturnDay)>=KhlRules41.End(y))
                return Line41(p.Team,p)?.EarnedCap ?? 0;
            if(farm && registered && p.ShortUntil<=Day)
            {
                var line=Line41(p.Team,p);
                if(DailyRate41(p,y,pkg))return (line?.Base ?? 0)+pkg.Cap-pkg.Base;
                if(line==null || line.Base==0)return 0;
            }
            return Reentry42(recipient,p,y,pkg.Cap);
        }
        bool NewTwoWay41(Player p,int wage,int? firstSeason=null)
        {
            return p.Id.StartsWith("rookie-") || (p.AgeIn(firstSeason??FinanceYear41)<=23 && wage<=18);
        }

        // Section 57.10. A simulated statement uses accruals already posted in
        // this career. Unknown historical balances never produce an automatic credit.
        internal Departure41 DepartureFor41(Player p, long severance=0)
        {
            int y=FinanceYear41;
            var line=Line41(p.Team,p);
            var pkg=Package41.Read(p);
            bool cert=(line!=null && PartialHistory41!=y) || (p.ClubEntryDay==Day && Day>0);
            bool summer=!Registered41(p.Team) && p.AgeIn(y)>=22 && !p.TwoWay;
            long old=p.AgeIn(y)<=20 ? 0 : pkg.Cap;
            long earned=line==null ? 0 : line.EarnedCap-line.ReleasedCap;
            long ad=line==null ? 0 : line.Ad-line.ReleasedAd;
            int start=Math.Max((KhlRules41.Start(Math.Max(2026,p.ContractStartSeason))-Fixture.Start).Days,p.ClubEntryDay);
            return new Departure41 {
                Player=p.Id,Team=p.Team,Day=Day,Year=y,End=p.ContractEnd41,OldCap=old,Summer=summer,
                Certified=cert, Retained=old==0 ? 0 : cert ? earned : old,
                Qualified=old==0 ? 0 : cert ? ad : pkg.Qualified,
                Severance=severance, EligibleSeverance=Fixture.Start.AddDays(start).AddMonths(3)<=Date ? severance : 0
            };
        }

        void Leave41(Player p)
        {
            var departure=DepartureFor41(p);
            var line=Line41(p.Team,p);
            if(line!=null){line.ReleasedCap=line.EarnedCap;line.ReleasedAd=line.Ad;}
            Departures41.Add(departure);
        }

        internal int WageAt41(Player p,int year)
        {
            if(year==FinanceYear41 && p.ContractEnd41>year)return p.Wage;
            int ad;
            return WageYear41(p,year+1,out ad);
        }

        internal long FutureCap41(int team,int year,Player add=null,Player drop=null,int wage=0,int years=0,int cut29=0)
        {
            if(Nhl82.Is(team))return Projection82(team,year,add,drop,wage,years);
            long tally=OtherPayroll[team]*Million41 + Departures41.Where(d=>d.Team==team).Sum(d=>d.SeasonCharge(year));
            foreach(var q in ContractsOf41(team))
            {
                if(q==drop || q==add || q.AgeIn(year)<=20) continue;
                tally+=Committed42(team,q,year);
            }
            if(add!=null && add.AgeIn(year)>20)
                tally+=wage>0 ? (year<FinanceYear41+years ? Reentry42(team,add,year,Pay29.Rub(wage,cut29)) : 0) :
                    Committed42(team,add,year);
            return tally;
        }

        // Single projection for registration, UI and execution. Drop and add may
        // denote the same player when moving between the first and second teams.
        internal Limit41 Limits41(int team,Player add=null,Player drop=null,int wage=0,int bonus=0,
            bool? registered=null,bool sendDown=false,bool rehab=false,Player[] leaving=null,Player[] joining=null,Func<Player,int> agreed24=null,int cut29=0)
        {
            if(Nhl82.Is(team))return Limits82(team,add,drop,wage,registered,sendDown,leaving,joining);
            bool active=registered ?? Registered41(team);
            int y=FinanceYear41;
            var v=new Limit41 { Cap=OtherPayroll[team]*Million41,Payroll=OtherPayroll[team]*Million41 };
            int start=(KhlRules41.Start(y)-Fixture.Start).Days;
            if(Accounts!=null && Accounts[team]!=null)
                foreach(var e in Accounts[team].Journal)
                    if(e.Day>=start) v.Bonus+=e.Signing>0 ? (e.ExemptSigning41 ? 0 : e.Signing*Million41) :
                        e.Description=="Командная премия за победу" ? e.Bonus : 0;
            v.Cap+=v.Bonus;
            foreach(var d in Departures41)
                if(d.Team==team)
                {
                    if(d.Year==y)
                    {
                        v.Cap+=d.Retained+d.Severance;
                        v.EligibleAd+=d.Qualified;
                        v.Floor+=d.EligibleSeverance;
                    }
                    else
                    {
                        v.Cap+=d.SeasonCharge(y);
                        v.Floor+=PaidSeason42(d,y);
                    }
                }
            if (leaving!=null)
                foreach (var p in leaving)
                {
                    var departure = DepartureFor41(p);
                    v.Cap += departure.Retained;
                    v.EligibleAd += departure.Qualified;
                }
            if (joining!=null)
                foreach (var p in joining) AddLine41(ref v,p,false,active,team,agreed24?.Invoke(p)??0);
            if(drop!=null && drop!=add && !drop.JuniorRights)
            {
                var d=DepartureFor41(drop);
                v.Cap+=d.Retained;v.EligibleAd+=d.Qualified;
            }
            foreach(var q in ContractsOf41(team))
            {
                if(q==drop || q==add || leaving!=null && leaving.Contains(q))continue;
                AddLine41(ref v,q,q.InSystem,active,team,0);
            }
            if(add!=null)
            {
                AddLine41(ref v,add,sendDown && !rehab,active,team,wage,cut29);
                if(sendDown && rehab)v.Floor-=Package41.Read(add).Base;
                if(!sendDown && add==drop && add.InSystem && add.ShortUntil>Day)v.Floor+=Package41.Read(add).Base;
                if(add.AgeIn(y)>20)v.Cap+=ContractPolicy42.Signing(bonus)*Million41;
            }
            v.Complete();
            if(World73 && Lower7(team))v.Cap=v.Payroll;
            return v;
        }
        void AddLine41(ref Limit41 v,Player p,bool farm,bool active,int team,int wage,int cut29=0)
        {
            var pkg=Package41.Read(p,farm,wage,team,cut29);
            long cap=Charge41(p,FinanceYear41,farm,active,wage,team,cut29);
            v.Cap+=cap;
            v.EligibleAd+=Math.Min(cap,pkg.Qualified);
            v.Payroll+=pkg.Club;
            if(!farm && !(p.InSystem && p.ShortUntil>Day && p.Team==team))v.Floor+=pkg.Base;
        }

        internal long FinalFloor41(int team)
        {
            if(Nhl82.Is(team))return Count82(team,CapYear82).Floor*10;
            var played=new Dictionary<string,int>();
            foreach(var g in SeasonMatches(FinanceYear41).Where(m=>m.Stage>0 && m.Period>=3 && !m.Forfeit && (m.Home==team || m.Visitors==team)))
                foreach(var p in g.Squad.Where(s=>s.Played && g.TeamAt(s.Side)==team))
                {
                    int n; played.TryGetValue(p.Id,out n); played[p.Id]=n+1;
                }
            return SeasonPay41.Where(l=>l.Team==team && l.Year==FinanceYear41 &&
                (l.Seconded || (played.ContainsKey(l.Player) && played[l.Player]>=3))).Sum(l=>l.Base)
                + Departures41.Where(d=>d.Team==team && d.Year==FinanceYear41).Sum(d=>d.EligibleSeverance)
                + Departures41.Where(d=>d.Team==team).Sum(d=>PaidSeason42(d,FinanceYear41));
        }
        internal int LegacyPayroll41(int team)
        {
            var players=ContractsOf41(team).ToArray();
            return OtherPayroll[team]+SigningCharge(team)+players.Sum(p=>p.Signed ? p.Wage :
                p.AgeIn(FinanceYear41)<=20 || p.OpeningExempt && FinanceYear41==2026 ? 0 : p.Wage-p.OpeningCommercial)
                +Math.Max(0,players.Where(x=>!x.Signed).Sum(x=>x.OpeningCommercial)-50);
        }
        internal void CheckFinanceDay41()
        {
            foreach(int t in Khl7())
            {
                int year=FinanceYear41;
                var row=FloorChecks41.LastOrDefault(x=>x.Team==t && x.Year==year);
                if(row==null){row=new FloorLog41{Team=t,Year=year};FloorChecks41.Add(row);}
                if(row.LastDay>=Day)continue;
                row.LastDay=Day;
                var now=Limits41(t);
                if(LegacyPayroll41(t)<SalaryFloor)row.LegacyDays++;
                if(now.Floor<Minimum41(t))row.InterimDays++;
                if(now.Cap>SalaryCap*Million41)row.CapDays++;
                if(Date==KhlRules41.End(year).AddDays(-1) && !row.Closed)
                {
                    row.Closed=true;row.FinalBase=FinalFloor41(t);
                    var shortfall=Math.Max(0,SalaryFloor*Million41-row.FinalBase);
                    bool repeat=FloorChecks41.Any(r=>r.Team==t && r.Year==year-1 && r.Levy>0);
                    row.Levy=repeat ? shortfall : shortfall/2;
                    if(PartialHistory41==year)row.Levy=0;
                    if(row.Levy>0 && Active65)AssessFloor16(row);
                    else if(row.Levy>0)Post(t,new ClubEntry {Day=Day,Settlement=row.Levy,Description="Взнос за годовой пол · ст. 60"});
                }
                if(Date==Registration41(t,year).AddDays(-10) || Date==Registration41(t,year) ||
                    Date==new DateTime(year+1,1,10) || Date.Day==1 && Date.Month%3==0)
                {
                    if(Managed(t) && (now.Floor<SalaryFloor*Million41 || now.Cap>SalaryCap*Million41 || Forecast41(t).Low<0))
                        MailTo(t,"Финансовая служба","Риски бюджета и заявки",BudgetText41(t),Day);
                    if((!Managed(t)||Assisted(t)) && now.Floor<SalaryFloor*Million41) SeekFloor41(t);
                }
            }
        }
    }
}
