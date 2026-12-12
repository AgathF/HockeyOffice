using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public sealed class SeasonBook
    {
        public int Year;
        public List<CupSeries> Series = new List<CupSeries>();
    }

    public partial class Career
    {
        public int SeasonYear = 2026;
        public List<SeasonBook> PastSeasons = new List<SeasonBook>();
        int cachedCalendarYear;
        Fixture[] cachedCalendar;
        internal static int August(int year) { return (new DateTime(year,8,1)-Fixture.Start).Days; }
        internal static string SeasonName(int year) { return year+"/"+((year+1)%100).ToString("00"); }
        internal Fixture[] Schedule(int year)
        {
            if(cachedCalendarYear==year)return cachedCalendar;
            int shift=year-Fixture.Start.Year;
            bool reverse=(shift%2)!=0;
            cachedCalendar=Fixture.Regular.Select(f=>new Fixture {
                Day=(Fixture.Start.AddDays(f.Day).AddYears(shift)-Fixture.Start).Days,
                Home=reverse?f.Away:f.Home,Away=reverse?f.Home:f.Away
            }).ToArray();
            cachedCalendarYear=year;
            return cachedCalendar;
        }
        internal IEnumerable<PeriodGame> SeasonMatches(int year)
        {
            int from=August(year),until=August(year+1);
            return Games.Where(g=>g.Day>=from && g.Day<until);
        }
        internal List<CupSeries> Bracket(int year)
        {
            return year==SeasonYear?Series:PastSeasons.First(b=>b.Year==year).Series;
        }
        internal void OpenNewSeason(bool develop)
        {
            var final=Series.FirstOrDefault(s=>s.Stage==5 && s.Champion()>=0);
            var games=SeasonMatches(SeasonYear).Where(m=>m.Period==3 && !m.Forfeit && m.Stage>0).ToArray();
            var appearances=games.SelectMany(m=>m.Squad.Where(s=>s.Played)).ToLookup(p=>p.Id);
            var winners=final==null?new HashSet<string>():new HashSet<string>(games.Where(m=>m.Stage>=2)
                .SelectMany(m=>m.Squad.Where(s=>s.Played && m.TeamAt(s.Side)==final.Champion())).Select(s=>s.Id));
            int from=August(SeasonYear),until=August(SeasonYear+1);
            var absences=Injuries.Where(i=>i.ReturnDay>from && i.Day<until).ToLookup(i=>i.PlayerId);
            foreach(var p in Players.Where(p=>!p.Retired)){
                var record=appearances[p.Id];
                p.LastSeasonGames=record.Count();
                p.LastSeasonMissed=Math.Min(365,absences[p.Id].Sum(i=>Math.Max(0,Math.Min(until,i.ReturnDay)-Math.Max(from,i.Day+1))));
                p.LastSeasonPerformance=new MarketRecord{Games=p.LastSeasonGames,Points=record.Sum(s=>s.Assists+s.Goals),
                    Saves=record.Sum(s=>s.Saves),Against=record.Sum(s=>s.Against),KillSeconds=record.Sum(s=>s.KillSeconds)}.Performance(p);
                if(winners.Contains(p.Id)){
                    p.CareerCups.Add(SeasonYear+1);
                    p.Leadership=Math.Min(99,p.Leadership+2);
                }
                if(develop && p.LastSeasonGames>=20 && (p.Role==Hockey.Roles[2] ||
                    record.Average(s=>s.IceSeconds)>=(p.Position=="Вратарь"?3000:1080)))
                    p.Leadership=Math.Min(99,p.Leadership+1);
            }
            if(develop)EvaluateStaff();
            foreach(var match in games)match.ParkReplay();
            PastSeasons.Add(new SeasonBook{Year=SeasonYear,Series=Series});
            Series=new List<CupSeries>();SeasonYear++;NextStartingGoalie=null;
            ResetMarketSeason();
            if(develop){
                DevelopPlayers();
                foreach(var p in Players.Where(p=>p.Signed && p.Team>=0 && p.Years>0).ToArray()){
                    if(p.ContractStartSeason>=SeasonYear || --p.Years>0 || RetainStarter(p))continue;
                    int previous=p.Team;EndPlayerCommitments(p);p.Team=-1;p.Signed=false;p.Role=null;p.ReviewFrom=-1;p.ClubEntryDay=-1;
                    p.AppearanceDays.Clear();ContinueGenerated(p,previous);if(p.Retired||p.InSystem)continue;Log("Истёк контракт · "+p.Name+" вышел на рынок.");
                }
                FarmYear();RenewRosters();FillGaps();ReviewPayroll();RebuildDepartments();
                if(Payroll(Club)<SalaryFloor)Receive("Правление","Проверка ведомости","До пола зарплат не хватает "+(SalaryFloor-Payroll(Club))+" млн ₽. Рассмотрите усиление состава.",Day);
            }
            CaptureSeason();
            Log("Началась предсезонка "+SeasonName(SeasonYear)+". Календарь доступен в матч-центре.");
        }
    }
    public partial class Player
    {
        public int LastSeasonGames,LastSeasonMissed,ContractStartSeason;
        public double LastSeasonPerformance;
        public List<int> CareerCups=new List<int>();
    }
}
