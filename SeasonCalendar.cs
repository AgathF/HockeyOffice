using System;
using System.Threading.Tasks;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal delegate Task<PeriodGame> OfficialViewer(Func<string,PeriodGame> lineup);
    internal sealed class Fixture
    {
        internal int Day,Home,Away;
        internal static readonly DateTime Start=new DateTime(2026,8,1);
        internal static readonly Fixture[] Regular=LeagueData.ReadRows("Calendar.csv").Select(r=>new Fixture{
            Day=(DateTime.ParseExact(r[0],"yyyy-MM-dd",CultureInfo.InvariantCulture)-Start).Days,
            Home=Array.IndexOf(Hockey.Clubs,r[1]),Away=Array.IndexOf(Hockey.Clubs,r[2])}).ToArray();
        internal static readonly HashSet<int> West=new HashSet<int>{0,1,2,9,10,11,16,17,18,20,21};
    }
    public sealed class CupSeries
    {
        public int Stage,Home,Away,FirstDay;
        public List<int> Winners=new List<int>();
        public int Wins(int club){return Winners.Count(t=>t==club);}
        public int Champion(){return Wins(Home)==4?Home:Wins(Away)==4?Away:-1;}
        public int NextDay(){return FirstDay+2*Winners.Count;}
        public int Venue(){int n=Winners.Count+1;return n==1||n==2||n==5||n==7?Home:Away;}
    }
    internal sealed class TableRow
    {
        internal int Club,Played,Points,Wins,Overtime,Shootouts,For,Against,DrawLot;
    }
    public partial class Career
    {
        public bool HasCalendar;
        public string NextStartingGoalie;
        public List<CupSeries> Series=new List<CupSeries>();
        // Completed official sheets never change. Compress each once, keeping the career XML compatible.
        [XmlElement("OfficialSheet",DataType="base64Binary")] public List<byte[]> OfficialSheets=new List<byte[]>();
        static readonly XmlSerializer SheetSerializer=new XmlSerializer(typeof(PeriodGame));
        internal static PeriodGame ReadOfficial(byte[] bytes)
        {
            using(var stream=new MemoryStream(bytes))
            using(var gzip=new GZipStream(stream,CompressionMode.Decompress))
                return (PeriodGame)SheetSerializer.Deserialize(gzip);
        }
        internal void RestoreCalendar()
        {
            foreach(var bytes in OfficialSheets){
                var match=ReadOfficial(bytes);
                match.ArchivedSheet=bytes;
                if(match.Day<August(SeasonYear))match.ParkReplay();
                Games.Add(match);
            }
            if(!HasCalendar && Day>=Fixture.Regular[0].Day){
                var previous=Career.New(Club);previous.BargainingSeed=BargainingSeed;
                while(previous.Day<Day)previous.Advance();
                Games.AddRange(previous.Games.Where(m=>m.Stage!=0));OfficialSheets=previous.OfficialSheets;Series=previous.Series;SeasonYear=previous.SeasonYear;PastSeasons=previous.PastSeasons;
                Log("В старой карьере восстановлены сыгранные туры с начала сезона. Нагрузка за прошлые даты повторно не начислялась.");
            }
            HasCalendar=true;Games=Games.OrderBy(m=>m.Day).ToList();
            while(Day>=August(SeasonYear+1))OpenNewSeason(false);
        }
        internal TableRow[] Standings(int year=0)
        {
            var rows=Hockey.Teams.Select(t=>new TableRow{Club=t,DrawLot=new Random(unchecked(BargainingSeed+t*7919)).Next()}).ToArray();
            foreach(var m in SeasonMatches(year==0?SeasonYear:year).Where(g=>g.Stage==1)){
                for(int s=0;s<2;s++){
                    var row=rows[m.TeamAt(s)];row.Played++;row.Points+=m.MatchPoints[s];row.For+=m.Score[s];row.Against+=m.Score[1-s];
                    if(m.Score[s]<=m.Score[1-s])continue;
                    if(m.Shootout)row.Shootouts++;else if(m.OvertimeSeconds>0)row.Overtime++;else row.Wins++;
                }
            }
            return rows.OrderByDescending(r=>r.Points).ThenByDescending(r=>r.Wins).ThenByDescending(r=>r.Overtime).ThenByDescending(r=>r.Shootouts)
                .ThenByDescending(r=>r.For-r.Against).ThenByDescending(r=>r.For).ThenBy(r=>r.DrawLot).ToArray();
        }
        void AddRound(int stage,IEnumerable<int> ordered,int first)
        {
            var teams=ordered.ToArray();
            for(int i=0;i<teams.Length/2;i++)Series.Add(new CupSeries{Stage=stage,Home=teams[i],Away=teams[teams.Length-1-i],FirstDay=first});
        }
        internal static string StageName(int stage){return new[]{"Контрольные","Регулярный чемпионат","1/8 финала","Четвертьфинал","Полуфинал","Финал"}[stage];}
        async Task PlayLeagueDay(OfficialViewer viewer)
        {
            var schedule=Schedule(SeasonYear);
            if(Day<schedule[0].Day)return;
            foreach(var f in schedule.Where(x=>x.Day==Day))await OfficialMatch(1,f.Home,f.Away,viewer);
            if(Day<schedule.Last().Day)return;
            if(Series.Count==0){
                var table=Standings().Select(r=>r.Club).ToArray();
                foreach(bool west in new[]{true,false})AddRound(2,table.Where(t=>Fixture.West.Contains(t)==west).Take(8),Day+3);
            }
            foreach(var series in Series.Where(s=>s.Champion()<0 && s.NextDay()==Day).ToArray()){
                int home=series.Venue(),away=home==series.Home?series.Away:series.Home;
                CoverGoal(home);CoverGoal(away);
                if(!EligibleOfficial(home) && !EligibleOfficial(away)){series.FirstDay++;continue;}
                var m=await OfficialMatch(series.Stage,home,away,viewer);
                series.Winners.Add(m.Score[0]>m.Score[1]?home:away);
                if(series.Stage==5 && series.Champion()>=0){
                    Log("Кубок Гагарина выиграл клуб "+Hockey.Clubs[series.Champion()]+".");
                    foreach(var award in SeasonHonours.Rows(SeasonMatches(SeasonYear)))Log(award[0]+" · "+award[1]+" · "+award[2]);
                }
            }
            int stage=Series.Max(s=>s.Stage);
            var round=Series.Where(s=>s.Stage==stage).ToArray();
            if(stage<5 && round.All(s=>s.Champion()>=0)){
                var qualified=new HashSet<int>(round.Select(s=>s.Champion()));
                AddRound(stage+1,Standings().Select(r=>r.Club).Where(qualified.Contains),Day+3);
            }
        }
        async Task<PeriodGame> OfficialMatch(int stage,int home,int away,OfficialViewer viewer)
        {
            int seed=unchecked(BargainingSeed+Day*7919+home*193+away*499+stage*65537);
            var g=new PeriodGame{Day=Day,Home=home,Away=away,Stage=stage,Seed=seed,Period=3};
            CoverGoal(home);CoverGoal(away);
            if(CanPlay(home,away)){
                bool mine=home==Club||away==Club;
                Func<string,PeriodGame> lineup=goalieId=>{
                    var keepers=new Player[2];
                    if(mine)keepers[home==Club?0:1]=Players.FirstOrDefault(p=>p.Id==goalieId&&p.Team==Club&&p.Position=="Вратарь"&&p.ReturnDay<=Day);
                    var match=CreateMatch(home,away,new[]{SystemFor(home),SystemFor(away)},keepers,true,seed);
                    match.Stage=stage;return match;
                };
                g=mine && viewer!=null?await viewer(lineup):lineup(NextStartingGoalie);
                Arrive(g);while(g.NextPeriod()){}Games.Add(g);FinishPlayedMatch(g);
            }else{
                bool homeReady=EligibleOfficial(home),awayReady=EligibleOfficial(away);
                int w=homeReady?0:awayReady?1:-1;
                g.Forfeit=true;g.MatchPoints=new int[2];if(w>=0){g.Score[w]=5;g.MatchPoints[w]=2;}g.Regulation=(int[])g.Score.Clone();Games.Add(g);
                Log("Технический результат · "+Hockey.Clubs[home]+" "+g.Score[0]+":"+g.Score[1]+" "+Hockey.Clubs[away]);
            }
            SettleGate(g);PlayedForAwards(g);
            if(home==Club||away==Club)NextStartingGoalie=null;
            using(var bytes=new MemoryStream()){
                using(var gzip=new GZipStream(bytes,CompressionMode.Compress,true))SheetSerializer.Serialize(gzip,g);
                g.ArchivedSheet=bytes.ToArray();OfficialSheets.Add(g.ArchivedSheet);
            }
            return g;
        }
        bool EligibleOfficial(int team){
            var ready=Players.Where(p=>p.Team==team && !p.Retired && p.ReturnDay<=Day);
            return ready.Any(p=>p.Position=="Вратарь") &&
                ready.Where(p=>p.Position!="Вратарь").Select(ForeignQuota.Key).Distinct().Take(2).Count()==2;
        }
    }
}
