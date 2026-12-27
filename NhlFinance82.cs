using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private to the host. One row per effective season, in integral USD. For
    // external/withheld players only the financial obligation survives import.
    public sealed class NhlPay82
    {
        [XmlAttribute] public string Id, Name, Clause, Kind;
        [XmlAttribute] public int Year, Team, Start, End, Retainer=-1;
        [XmlAttribute] public bool TwoWay, Proxy, UnknownCash, Medical, LongTerm, Outside;
        [XmlAttribute] public long Base, Cash, Minor, Aav, Cap, Kept, Bonus, SummerLow, SummerHigh;
        // Keep the source cents through changes of assignment and a save/load.
        // Old slots only recorded whole dollars and default to zero residue.
        [XmlAttribute] public int SummerCents;
        public bool ShouldSerializeSummerCents()=>SummerCents!=0;
        internal long Net => Cap-Kept;
        internal long Due => Cap<=0 ? Cash : Cash-(long)Math.Round((decimal)Cash*Kept/Cap);
        internal long Charge(bool down) => !down || Medical ? Net : Math.Max(0,(TwoWay?Minor:Net)-NhlRules82.Buried(Year));
        internal long Cost(bool down) => down && TwoWay && !Medical ? Minor : Due;
    }

    public sealed class NhlOffice82
    {
        [XmlAttribute] public int Team, Year, Filed;
        [XmlAttribute] public long SummerMin, SummerMax, InitialCap;
        [XmlAttribute] public int LastChargeDay=-1, ChargeDays;
        [XmlAttribute] public long ChargeTotal;
        public List<string> Exempt=new List<string>();
        public GoalieOffice88 Emergency88;
    }

    internal static class NhlRules82
    {
        internal const long Ordinary=3973228;
        internal static long Upper(int year)=>year<=2026 ? 104000000 : 113500000;
        internal static long SummerLimit(int year)=>Upper(year)*11/10;
        internal static long Lower(int year)=>year<=2026 ? 76900000 : 83900000;
        internal static long Minimum(int year)=>year<=2026 ? 850000 : year==2027 ? 900000 : year==2028 ? 950000 : 1000000;
        internal static int MinOffer(int year)=>(int)((Minimum(year)+99999)/100000);
        internal static long Buried(int year)=>Minimum(year)+375000;
        internal static DateTime Filing(int year)=>new DateTime(year,9,28);
        internal static DateTime Deadline(int year)=>new DateTime(year+1,4,10).AddDays(-40);
        internal static int Year(DateTime date)=>date.Year-(date.Month<7?1:0);
        internal static string Usd(long n)=>n.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" $";
        internal static int Team(string code)
        {
            int index=Array.IndexOf(NhlData82.Codes,code);
            return index<0?-1:52+index;
        }
        internal static long Amount(Dictionary<string,string> r,string field,long fallback=0)
        {
            string s;
            if(!r.TryGetValue(field,out s)||string.IsNullOrWhiteSpace(s))return fallback;
            return (long)Math.Round(decimal.Parse(s,NumberStyles.Float,CultureInfo.InvariantCulture));
        }
    }

    internal sealed class NhlTotals82
    {
        internal long Salary, Kept, Bought, Over, Bonuses, Relief, Cash, Low, High, Carry, Exception;
        internal int Active, Goalies, Defenders, Forwards;
        internal long Floor=>Salary+Kept+Bought-Exception;
        internal long Used=>Floor+Over+Bonuses;
        internal long SummerCharge=>Math.Max(0,Low+Carry-Relief);
        internal long SummerGap(int year)=>SummerCharge-NhlRules82.SummerLimit(year);
        internal long Limit(int year)=>NhlRules82.Upper(year)+Relief-Carry;
    }

    public partial class Career
    {
        public List<NhlPay82> NhlPayBook82=new List<NhlPay82>();
        public List<NhlOffice82> NhlPayroll82=new List<NhlOffice82>();
        public bool ShouldSerializeNhlPayBook82()=>NhlPayBook82.Count!=0;
        public bool ShouldSerializeNhlPayroll82()=>NhlPayroll82.Count!=0;
        Dictionary<int,Dictionary<string,NhlPay82>> bySeason82;
        ILookup<int,NhlPay82> otherCosts82;
        int CapYear82=>NhlRules82.Year(Date);
        static int ContractYear82(string s)=>int.Parse(s.Substring(0,4),CultureInfo.InvariantCulture);

        void LoadCap82()
        {
            var names=NhlData82.Rows("PlayerAvailability").ToDictionary(r=>r["nhl_id"],r=>r["name_ru"]);
            var players=Players.Concat(Reserve82).Where(p=>Nhl82.Is(p.Team)&&!string.IsNullOrEmpty(p.NhlId82)).ToDictionary(p=>p.NhlId82);
            var opening=new Dictionary<string,NhlPay82>();
            foreach(var r in NhlData82.Rows("ContractObligations"))
            {
                string key=r["nhl_id"];
                Player p;
                players.TryGetValue(key,out p);
                int t=NhlRules82.Team(r["club"]);
                bool medical=r["duty"]=="medical_hold";
                if(t<0 || (p!=null && p.Team!=t))throw new InvalidOperationException("НХЛ · проверьте владельца договора "+key);
                var a=new NhlPay82 { Year=2026,Team=t,End=ContractYear82(r["end_season"])+1,
                    Start=(int)(NhlRules82.Amount(r,"start_season")/10000),
                    Id=p?.Id??"hold:"+key,Name=p?.Name??names[key],Outside=p==null,
                    Medical=medical,LongTerm=medical && r["ltir_status"]=="reported",
                    TwoWay=r["one_way"]=="0",Clause=r["clauses"],Proxy=r["cap_method"]=="aav_proxy",
                    Cap=NhlRules82.Amount(r,"planning_cap_usd"),Aav=NhlRules82.Amount(r,"aav_usd"),
                    Cash=NhlRules82.Amount(r,"planning_cash_usd"),UnknownCash=string.IsNullOrEmpty(r["nhl_cash_usd"]),
                    Base=NhlRules82.Amount(r,"base_usd"),Minor=Math.Max(NhlRules82.Amount(r,"minor_salary_usd"),NhlRules82.Amount(r,"guaranteed_min_usd")),
                    Bonus=NhlRules82.Amount(r,"performance_bonus_usd"),Retainer=NhlRules82.Team(r["retaining_club"]),
                    Kept=NhlRules82.Amount(r,"retained_cap_usd"),SummerLow=NhlRules82.Amount(r,"offseason_min_usd"),
                    SummerHigh=NhlRules82.Amount(r,"offseason_max_usd") };
                a.SummerCents=(int)((decimal.Parse(r["offseason_min_usd"],CultureInfo.InvariantCulture)-a.SummerLow)*100m);
                if(a.Net!=NhlRules82.Amount(r,"net_cap_usd") || (a.Kept>0 && a.Retainer<0))throw new InvalidOperationException("НХЛ · удержание "+key);
                if(a.TwoWay && a.Minor<=0)a.Minor=90000;
                opening.Add(key,a);
                NhlPayBook82.Add(a);
            }
            foreach(var r in NhlData82.Rows("ContractYears"))
            {
                int year=ContractYear82(r["season"]);
                NhlPay82 current;
                if(year<2027 || !opening.TryGetValue(r["nhl_id"],out current))continue;
                long aav=NhlRules82.Amount(r,"aav_usd",current.Aav);
                long cap=NhlRules82.Amount(r,"cap_hit_usd",aav>0?aav:current.Cap);
                var a=new NhlPay82 {Id=current.Id,Name=current.Name,Team=current.Team,Year=year,
                    Start=current.Start,End=year+1,Outside=current.Outside,Medical=current.Medical,Clause=r["clauses"],
                    TwoWay=string.IsNullOrEmpty(r["one_way"])?current.TwoWay:r["one_way"]=="0",
                    Aav=aav,Cap=cap,Proxy=string.IsNullOrEmpty(r["cap_hit_usd"]),Base=NhlRules82.Amount(r,"base_usd"),
                    UnknownCash=string.IsNullOrEmpty(r["cash_usd"]),Cash=NhlRules82.Amount(r,"cash_usd",cap),
                    Minor=NhlRules82.Amount(r,"minor_salary_usd",90000),Bonus=NhlRules82.Amount(r,"performance_bonus_usd"),
                    Retainer=NhlRules82.Team(r["retaining_club"]),Kept=NhlRules82.Amount(r,"retained_cap_usd")};
                current.End=Math.Max(current.End,year+1);
                a.SummerHigh=a.Net;a.SummerLow=a.TwoWay?0:a.Net;
                NhlPayBook82.Add(a);
            }
            foreach(var r in NhlData82.Rows("EffectiveCapAdjustments"))
            {
                NhlPayBook82.Add(new NhlPay82{Year=ContractYear82(r["season"]),Team=NhlRules82.Team(r["club"]),
                    Kind=r["kind"],Name=r["player_name"],Cap=NhlRules82.Amount(r,"amount_usd")});
            }
            var regular=NhlData82.Rows("RegularSeasonCap").ToDictionary(r=>r["club"]);
            foreach(var r in NhlData82.Rows("OffseasonCap"))
            {
                NhlPayroll82.Add(new NhlOffice82 {Year=2026,Team=NhlRules82.Team(r["club"]),
                    InitialCap=NhlRules82.Amount(regular[r["club"]],"projected_usd"),
                    SummerMin=NhlRules82.Amount(r,"scenario_min_usd"),SummerMax=NhlRules82.Amount(r,"scenario_max_usd")});
            }
            foreach(var p in players.Values)
            {
                var a=opening[p.NhlId82];
                p.ContractEnd41=a.End;p.ContractStartSeason=2026;p.Years=a.End-2026;
                p.Wage=p.StartingMarketWage=(int)Math.Round(a.Net/100000m,MidpointRounding.AwayFromZero);
                p.TwoWay=a.TwoWay;
            }
        }

        // Irrespective of transfers these two obligations stay with their
        // original identifiers. Like bySeason82, rebuild only from the slot.
        Dictionary<string,int> externalThrough82,retainedThrough82;
        bool Obligation82(string id,bool outside)
        {
            IndexCap82();
            return id!=null && (outside?externalThrough82:retainedThrough82).TryGetValue(id,out int end) && end>=CapYear82;
        }
        void IndexCap82()
        {
            if(bySeason82!=null)return;
            bySeason82=NhlPayBook82.Where(a=>a.Kind==null&&!a.Outside).GroupBy(a=>a.Year)
                .ToDictionary(g=>g.Key,g=>g.ToDictionary(a=>a.Id));
            externalThrough82=NhlPayBook82.Where(a=>a.Outside && a.Id!=null)
                .GroupBy(a=>a.Id).ToDictionary(g=>g.Key,g=>g.Max(a=>a.Year));
            retainedThrough82=NhlPayBook82.Where(a=>a.Kept>0 && a.Id!=null)
                .GroupBy(a=>a.Id).ToDictionary(g=>g.Key,g=>g.Max(a=>a.Year));
            otherCosts82=NhlPayBook82.Where(a=>a.Kind!=null||a.Outside||a.Kept>0).ToLookup(a=>a.Year);
        }

        internal void ValidateFinance82()
        {
            if(NhlPayroll82.Count!=32 || NhlPayroll82.Any(b=>b==null || !Nhl82.Is(b.Team) || b.Year<2026 ||
                b.Exempt==null || b.Exempt.Any(string.IsNullOrEmpty) || b.Exempt.Distinct().Count()!=b.Exempt.Count) ||
                NhlPayroll82.Select(b=>b.Team).Distinct().Count()!=32 ||
                NhlPayBook82.Any(a=>a==null || !Nhl82.Is(a.Team) || a.Year<2026 ||
                    a.Cap<0 || a.Cap>100000000 || a.Cash<0 || a.Cash>100000000 ||
                    a.SummerCents < -50 || a.SummerCents>50 || a.Kept<0 || a.Kept>a.Cap || a.Kept>0 && !Nhl82.Is(a.Retainer) ||
                    a.Kind==null && string.IsNullOrEmpty(a.Id)) ||
                NhlPayBook82.Count(a=>a.Year==2026 && a.Kind==null)!=1306 ||
                NhlPayBook82.Where(a=>a.Kind==null).GroupBy(a=>new {a.Year,a.Id}).Any(g=>g.Count()!=1))
                throw new System.IO.InvalidDataException("Проверьте обязательства и регистрацию НХЛ в сохранении.");
            bySeason82=null;
            IndexCap82();
        }

        NhlPay82 Known82(Player p,int year)
        {
            IndexCap82();
            Dictionary<string,NhlPay82> yearBook;
            NhlPay82 a;
            return p.LastMarket85==0 && p.ContractStartSeason<=2026 && bySeason82.TryGetValue(year,out yearBook) && yearBook.TryGetValue(p.Id,out a)?a:null;
        }

        internal bool NextDeal82(Player p,int year)
        {
            var a=Known82(p,year);
            if(a==null)return false;
            p.ContractEnd41=Math.Max(p.ContractEnd41,year+1);
            p.Years=p.ContractEnd41-year;
            p.Wage=(int)Math.Round(a.Net/100000m,MidpointRounding.AwayFromZero);
            p.TwoWay=a.TwoWay;
            return true;
        }

        // The type of a future deal depends on the first season of that
        // deal. Its reserve rate must not inherit the current ELC rate.
        NhlPay82 ExtensionRate86(Player p,int year,int wage)
        {
            long amount=100000L*wage;
            bool two=NewTwoWay41(p,wage,p.ContractEnd41);
            long charge=year<p.ReturnUntil85?Math.Max(amount,p.ReturnCap85):amount;
            return new NhlPay82{Id=p.Id,Name=p.Name,Team=p.Team,Year=year,End=p.ContractEnd41+p.NextTerm41,
                Aav=amount,Cap=charge,Cash=amount,Base=amount,Minor=two?90000:0,TwoWay=two,
                SummerLow=two?0:charge,SummerHigh=charge};
        }

        long ExtensionSpaceYear86(Player p,int y,int wage,bool reserve)=>
            NhlRules82.Upper(y)-Carry88(p.Team,y)-FutureCap41(p.Team,y,drop:p)/10-
            ExtensionRate86(p,y,wage).Charge(reserve);

        long ExtensionSpace86(Player p,int years,int wage,bool reserve)=>
            Enumerable.Range(p.ContractEnd41,years).Min(y=>ExtensionSpaceYear86(p,y,wage,reserve));

        NhlPay82 Rate82(Player p,int year,int offer=0)
        {
            if(offer<=0)
            {
                var a=Known82(p,year);
                if(a!=null)return a;
                if(year>=p.ContractEnd41 && year<p.ContractEnd41+p.NextTerm41 && p.NextWage41>0)
                    return ExtensionRate86(p,year,p.NextWage41);
            }
            long amount=100000L*(offer>0?offer:year<p.ContractEnd41?p.Wage:0);
            long charge=amount>0 && year<p.ReturnUntil85?Math.Max(amount,p.ReturnCap85):amount;
            bool two=amount>0 && p.TwoWay && offer<=0;
            return new NhlPay82 {Id=p.Id,Name=p.Name,Team=p.Team,Year=year,End=p.ContractEnd41+p.NextTerm41,
                Aav=amount,Cap=charge,Cash=amount,Base=amount,Minor=two?Minor84(p):0,TwoWay=two,
                SummerLow=two?0:charge,SummerHigh=charge};
        }

        IEnumerable<Player> Main82(int t)=>Players.Where(p=>p.Team==t && !p.Retired && !p.Relief && !p.JuniorRights);
        IEnumerable<Player> Subs82(int t)=>Reserve82.Where(p=>p.Team==t && !p.Retired && !p.JuniorRights);
        NhlOffice82 Book82(int t)=>NhlPayroll82.FirstOrDefault(b=>b.Team==t);
        IEnumerable<NhlPay82> Other82(int t,int y)
        {
            IndexCap82();
            return otherCosts82[y].Where(a=>((a.Outside||a.Kind!=null) && a.Team==t) || (a.Kept>0 && a.Retainer==t));
        }

        NhlTotals82 Count82(int t,int y,IEnumerable<Player> active=null,IEnumerable<Player> reserve=null,
            Player signing=null,int wage=0,int? asOf=null,ICollection<string> proposed=null)
        {
            int day=asOf??Day;
            var v=new NhlTotals82 {Carry=Carry88(t,y)};
            long exemptSalary=0, cents=0, maximumBonus=0;
            decimal minimumBonus=0;
            // Summer includes all contracts, independent of camp assignments.
            // Weight existing contingent charges by the same prior-service bounds.
            void Summer(NhlPay82 a)
            {
                cents+=100*a.SummerLow+a.SummerCents;
                v.High+=a.SummerHigh;
                if(a.Bonus>0 && a.Net>0)
                {
                    minimumBonus+=a.Bonus*(a.SummerLow+a.SummerCents/100m)/a.Net;
                    if(a.SummerHigh>0)maximumBonus+=a.Bonus;
                }
            }
            var office=Book82(t);
            foreach(var a in Other82(t,y))
            {
                if(a.Retainer==t)
                {
                    v.Kept+=a.Kept;v.Cash+=a.Cash-a.Due;
                }
                else if(a.Kind=="prior_overage")v.Over+=a.Cap;
                else if(a.Kind!=null)v.Bought+=a.Cap;
                else
                {
                    v.Salary+=a.Charge(true);v.Cash+=a.Cost(true);
                    Summer(a);
                    if(a.LongTerm && office?.Year==y && (office.Exempt.Contains(a.Id) || proposed?.Contains(a.Id)==true))
                        v.Relief+=a.Net;
                }
            }
            foreach(var p in active??Main82(t))
            {
                var a=Rate82(p,y,p==signing?wage:0);
                if(!OnIr88(p,y,day))v.Active++;
                if(office?.Year==y && office.Emergency88!=null &&
                    office.Emergency88.Calls.Any(c=>c.Id==p.Id && c.Exception))
                    exemptSalary+=a.Net;
                if(p.Position=="Вратарь")v.Goalies++;else if(p.Position=="Защитник")v.Defenders++;else v.Forwards++;
                v.Salary+=a.Net;v.Cash+=a.Due;v.Bonuses+=a.Bonus;
                Summer(a);
                if(office?.Year==y && (office.Exempt.Contains(p.Id) || proposed?.Contains(p.Id)==true) && p.ReturnDay>day)
                    v.Relief+=Math.Min(a.Net,NhlRules82.Ordinary);
            }
            foreach(var p in reserve??Subs82(t))
            {
                var a=Rate82(p,y,p==signing?wage:0);
                v.Salary+=a.Charge(true);v.Cash+=a.Cost(true);
                Summer(a);
            }
            long cushion=NhlRules82.Upper(y)*75/1000;
            v.Bonuses=Math.Max(0,v.Bonuses-cushion);
            // The uncovered part is a charge to next season, never a cash discount.
            v.Exception=Math.Min(exemptSalary,Math.Max(0,v.Used-v.Limit(y)));
            long fixedCost=v.Kept+v.Bought+v.Over;
            v.Low=fixedCost+(long)Math.Round(cents/100m)+Math.Max(0,(long)Math.Round(minimumBonus)-cushion);
            v.High+=fixedCost+Math.Max(0,maximumBonus-cushion);
            return v;
        }

        // Shared G41 accounts store 10 units per USD. Use exact whole dollars
        // here and only convert on the boundary, never via rounded Player.Wage.
        internal long AnnualCash82(int t)=>Count82(t,CapYear82).Cash*10;
        long Accrual82(int t)
        {
            int y=CapYear82;
            return Portion41(AnnualCash82(t),(Date-PayrollStart86(t,y)).Days,PayrollDays86(t,y));
        }

        internal string RenewalWindow82(Player p)
        {
            if(!Nhl82.Is(p.Team))return null;
            int start=Known82(p,CapYear82)?.Start??p.ContractStartSeason;
            var earliest=start==p.ContractEnd41-1?new DateTime(p.ContractEnd41,1,1):new DateTime(p.ContractEnd41-1,7,1);
            return Date<earliest?"Продление доступно с "+earliest.ToString("dd.MM.yyyy")+".":null;
        }
        long Projection82(int t,int y,Player add,Player drop,int wage,int years)
        {
            var list=Main82(t).Where(p=>p!=add && p!=drop);
            if(add!=null && (wage<=0 || y<CapYear82+years))list=list.Concat(new[]{add});
            return (Count82(t,y,list,Subs82(t).Where(p=>p!=add && p!=drop),add,wage).Used+Carry88(t,y))*10;
        }

        Limit41 Limits82(int t,Player add,Player drop,int wage,bool? registered,bool down,Player[] leaving,Player[] joining)
        {
            int y=CapYear82;
            var active=Main82(t).Where(p=>p!=add && p!=drop && (leaving==null || !leaving.Contains(p)));
            var reserve=Subs82(t).Where(p=>p!=add && p!=drop && (leaving==null || !leaving.Contains(p)));
            if(joining!=null)active=active.Concat(joining);
            if(add!=null)
            {
                if(down)reserve=reserve.Concat(new[]{add});else active=active.Concat(new[]{add});
            }
            var v=Count82(t,y,active,reserve,add,wage);
            bool summer=!(registered??Date>=NhlRules82.Filing(y));
            long used=summer?v.SummerCharge:Math.Max(0,v.Used-v.Relief+v.Carry);
            return new Limit41 {Cap=10*used,Floor=10*v.Floor,Payroll=10*v.Cash};
        }
    }
}
