using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class ReleaseQuote42
    {
        internal Player Player;
        internal int Team, Day, Rate, Ask, Percent;
        internal bool Mutual, Farm;
        internal long Unpaid, Later, Guaranteed, Now, Future, Bonus, Cash, Cap, Floor, Low;
        internal string Issue;
        internal Departure41 Departure;
        internal long Cost => Now + Bonus + Future;
        internal string Terms => (Mutual ? "Соглашение сторон" : "Инициатива клуба")
            + " · пособие " + Career.Amount41(Now + Future) + " млн ₽"
            + (Future > 0 ? ", в том числе в рассрочку " + Career.Amount41(Future) : "")
            + (Bonus > 0 ? " · заработанная премия " + Career.Amount41(Bonus) : "")
            + " · НСА, права свободны";
    }

    public partial class Career
    {
        internal long Due42(int team, DateTime date)
        {
            long due = 0;
            foreach (var d in Departures41)
                if (d.Team == team) due += d.Instalment(date);
            return due;
        }

        void PayDeferred42(int team)
        {
            foreach (var d in Departures41.Where(x => x.Team == team))
            {
                long part = d.Instalment(Date);
                if (part <= 0) continue;
                Post(team,new ClubEntry { Day=Day, Settlement=part,
                    Description="Выходное пособие · " + (FindPro(d.Player)?.Name ?? d.Player) + " · " + Date.ToString("MM.yyyy") });
                d.Paid42 += part;
            }
        }

        static long PaidSeason42(Departure41 d, int year)
        {
            if (!d.FloorEligible42 || year <= d.Year || year >= d.End) return 0;
            long previous = d.Deferred42 * (year-d.Year-1)/(d.End-d.Year-1);
            return Math.Max(0, Math.Min(d.SeasonCharge(year), d.Paid42-previous));
        }

        // Article 57, clause 7.6. Compare individual seasons, even for an extension.
        long Reentry42(int team, Player p, int year, long charge)
        {
            if (Date < new DateTime(2026,8,4) || p.AgeIn(year) < 21 || charge <= 0) return charge;
            foreach (var d in Departures41)
            {
                if (d.Team != team || d.Player != p.Id || year >= d.End || year < d.Year) continue;
                int index = year - d.Year;
                long old = d.Original42 != null && index < d.Original42.Length ? d.Original42[index] : d.OldCap;
                charge = Math.Max(charge, old - (year == d.Year ? d.Retained : 0));
            }
            return charge;
        }

        long Committed42(int team, Player p, int year)
        {
            if (p.AgeIn(year) <= 20 || p.ContractEnd41+p.NextTerm41 <= year) return 0;
            long amount = WageRub29(p,year);
            if (year < p.ContractEnd41) amount += Package41.Read(p).BonusReserve;
            return Reentry42(team,p,year,amount);
        }

        bool SecondRate42(Player p)
        {
            if (!p.TwoWay) return false;
            var played = SeasonMatches(FinanceYear41).Where(m => m.Stage > 0 && m.Period == 3 && !m.Forfeit
                && (m.Home == p.Team || m.Visitors == p.Team)).ToList();
            return played.Count == 0 || played.Count(m => m.Squad.Any(s => s.Id == p.Id && s.Played
                && m.TeamAt(s.Side) == p.Team))*10 < played.Count;
        }

        internal ReleaseQuote42 ReleaseTerms42(Player p, bool mutual, int percent)
        {
            var q = new ReleaseQuote42 { Player=p, Day=Day, Team=p?.Team ?? -1, Mutual=mutual, Percent=percent };
            int t = q.Team, y = FinanceYear41;
            if(p!=null && Reserved85(p.Id))
            {
                q.Issue="Согласовано международное освобождение. Сначала отмените запрос.";
                return q;
            }
            if(Nhl82.Is(t))
            {
                q.Issue="В НХЛ доступны обмен и перевод в резерв. Досрочный выкуп пока не моделируется.";
                return q;
            }
            if (t < 0 || !Offices7.Contains(t) || !Players.Contains(p) || p.Retired ||
                p.JuniorRights || p.InSystem || p.Relief || p.ContractEnd41 <= y || p.WaiverUntil > Day)
            {
                q.Issue = "Нужен действующий договор игрока основы КХЛ вне списка отказов.";
                return q;
            }
            var schedule = Schedule(y);
            var first = Fixture.Start.AddDays(schedule.First().Day);
            var cutoff = new DateTime(y+1,1,25);
            int playoffs = Series.Where(s => s.Stage==2 && s.FirstDay >= schedule.First().Day)
                .Select(s => s.FirstDay).DefaultIfEmpty(schedule.Last().Day+3).Min();
            q.Rate = Date < first.AddDays(-14) ? 25 : Date < cutoff.AddDays(-14) ? 50 : 100;
            var pkg = Package41.Read(p);
            q.Farm = SecondRate42(p);
            int days = KhlRules41.Days(y);
            int elapsed = (Date-KhlRules41.Start(y)).Days+1;
            long basis = q.Farm ? pkg.Farm : pkg.Base;
            q.Unpaid = basis - basis*elapsed/days;
            q.Guaranteed = pkg.Guarantee - pkg.Guarantee*elapsed/days;
            int end = p.ContractEnd41+p.NextTerm41;
            var original = new long[end-y];
            original[0] = pkg.Cap;
            for (int year=y+1; year<end; year++)
            {
                int ad;
                WageYear41(p,year+1,out ad);
                long total=WageRub29(p,year);
                long salary = Math.Max(0,total-(ad+(year<p.ContractEnd41 ? p.TermsG41?.Extra ?? 0 : 0))*Million41);
                q.Later += q.Farm && year<p.ContractEnd41 && p.TermsG41?.FarmRub > 0 ? pkg.Farm : salary;
                q.Guaranteed += total;
                original[year-y] = total + (year < p.ContractEnd41 ? pkg.BonusReserve : 0);
            }
            long current = q.Unpaid*q.Rate/100;
            long later = q.Later/5;
            q.Ask = (int)Measurements.Bound(76 + (p.Morale-50)*.24 + (p.Wage-MarketWage(p))*.55
                + (p.ReturnDay>Day ? 28 : 0) + (p.AgeIn(y)>=33 ? 8 : 0), 35, 115);
            q.Now = mutual ? (current+later)*Math.Max(0,Math.Min(100,percent))/100 : current;
            q.Future = mutual ? 0 : later;
            var terms = p.TermsG41;
            Production41 record;
            if (ContractPolicy42.Bonuses && terms != null && terms.PointsTarget>0 && terms.IndividualPaidYear!=y &&
                regular41.TryGetValue(p.Id,out record) && record.Points>=terms.PointsTarget)
                q.Bonus = terms.IndividualMax*Million41;
            var d = DepartureFor41(p,q.Now);
            d.End=end;
            d.Original42=original;
            d.Deferred42=q.Future;
            d.FloorEligible42=d.EligibleSeverance>0;
            d.Retained+=q.Bonus;
            q.Departure=d;
            var after=Limits41(t,drop:p,registered:true);
            q.Cap=after.Cap+q.Now+q.Bonus;
            q.Floor=after.Floor+d.EligibleSeverance;
            q.Cash=Money(t)-q.Now-q.Bonus;
            q.Low=Forecast41(t,after.Payroll-AnnualWages(t),outgoing:new[]{p},settlement:q.Now+q.Bonus).Low;
            if (Day== (KhlRules41.End(y)-Fixture.Start).Days-1 && FloorChecks41.Any(r=>r.Year==y && r.Team==t && r.Closed))
                q.Issue="Годовая ведомость закрыта. Проверьте условия 1 июня.";
            else if (!mutual && Day>=playoffs) q.Issue="С начала плей-офф до 31 мая возможно только соглашение сторон.";
            else if (!mutual && p.ReturnDay>Day) q.Issue="До восстановления игрока клуб не может расторгнуть договор в одностороннем порядке.";
            else if (p.Position=="Вратарь" && Players.Count(x=>x.Team==t && !x.Retired && x.Position==p.Position)<=1)
                q.Issue="Сначала найдите замену последнему вратарю.";
            else if (mutual && (percent<q.Ask || percent>100))
                q.Issue=q.Ask>100 ? "Агент хочет сохранить договор." : "Агент просит "+q.Ask+"% предельного пособия.";
            else if (Available14(t)<q.Now+q.Bonus && q.Now+q.Bonus>0) q.Issue="В бюджете недостаточно денег на расчёт.";
            else if (q.Cap>SalaryCap*Million41 || Limits41(t,drop:p).Cap+q.Now+q.Bonus>SalaryCap*Million41)
                q.Issue="Пособие не помещается под потолок.";
            else if (q.Floor<Minimum41(t) && q.Floor<Limits41(t).Floor)
                q.Issue="Сначала закройте дефицит зарплат до 90% пола.";
            for (int year=y+1; year<end && q.Issue==null; year++)
                if (FutureCap41(t,year,drop:p)+d.SeasonCharge(year)>KhlRules41.Ceiling(year)*Million41)
                    q.Issue="Рассрочка превышает потолок сезона "+year+"/"+(year+1)+".";
            return q;
        }

        internal string Release42(ReleaseQuote42 offer, bool automatic=false)
        {
            lock (Transactions41) return CompleteRelease42(offer,automatic);
        }

        string CompleteRelease42(ReleaseQuote42 offer, bool automatic)
        {
            if (offer==null || offer.Team<0 || offer.Day!=Day || offer.Player?.Team!=offer.Team ||
                (automatic ? Managed(offer.Team) : offer.Team!=Club)) return "Условия изменились.";
            var p=offer.Player;
            int t=p.Team;
            var q=ReleaseTerms42(p,offer.Mutual,offer.Percent);
            if (q.Issue!=null) return q.Issue;
            if (q.Cost!=offer.Cost || q.Cap!=offer.Cap || q.Cash!=offer.Cash) return "Необходимо обновить расчёт.";
            var record=Begin41("расторжение",p,-1,automatic:automatic);
            if (Transactions41.Any(x=>x.Id==record.Id)) return "Расчёт уже зарегистрирован.";
            record.Public5.Conditions=q.Terms;
            int market=MarketWage(p);
            EndPlayerCommitments(p);
            var line=Line41(t,p);
            if (line!=null) { line.ReleasedCap=line.EarnedCap; line.ReleasedAd=line.Ad; }
            Departures41.Add(q.Departure);
            Post(t,new ClubEntry { Day=Day, Settlement=q.Now, Bonus=q.Bonus, Description="Расторжение "+record.Id+" · "+p.Name });
            ClearContract20(p,market);
            ClearNegotiations42(new[]{p});
            ConfirmRelease5(record.Id,p,t,record.Actor,record);
            string result=Hockey.Clubs[t]+" · "+p.Name+" · "+q.Terms;
            Log(result);
            return result;
        }

        static void ClearContract20(Player p,int market)
        {
            p.Team=-1;
            p.Spell64=null;p.Included64=p.NextIncluded64=0;
            p.Signed=p.OpeningExempt=p.TwoWay=false;
            p.Years=p.ContractEnd41=p.ContractStartSeason=p.TopThreeBonus41=p.PaidBonus41=p.OpeningCommercial=0;
            p.NextCut29=p.NextWage41=p.NextTerm41=p.NextRole41=p.WaiverUntil=p.ShortUntil=p.Cooldown41=0;
            p.TermsG41=null;
            p.Claims.Clear();
            p.ReviewFrom=p.ClubEntryDay=-1;
            p.Role=p.RoleReview=null;
            p.AppearanceDays.Clear();
            p.Wage=market;
        }

        void ReviewRelease42()
        {
            foreach (int team in Playing16.Where(t=>!Nhl82.Is(t) && !Managed(t)))
            {
                var outlook=Forecast41(team);
                if (outlook.Low>=0) continue;
                var roster=Players.Where(p=>p.Team==team && !p.Relief && !p.Retired).ToList();
                var spare=roster.GroupBy(p=>p.Position)
                    .SelectMany(g=>g.OrderByDescending(p=>Rank419(p,team)).Skip(RoleSlots(g.Key)+1))
                    .Where(p=>p.ReturnDay<=Day && !Cooling41(p) && p.Wage>MarketWage(p)+4)
                    .OrderByDescending(p=>p.Wage-MarketWage(p)).FirstOrDefault();
                if (spare==null) continue;
                var offer=ReleaseTerms42(spare,false,100);
                if (offer.Ask<=100) offer=ReleaseTerms42(spare,true,offer.Ask);
                if (offer.Issue==null && offer.Floor>=Floor7(team)*Million41 && offer.Low>outlook.Low+Million41 &&
                    offer.Cost<offer.Guaranteed*.65) Release42(offer,true);
            }
        }
    }
}
