using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // A season remains one Career. The two major championships share the box-score
    // accumulator, but award votes, scoring races and record books stay independent.
    public partial class Career
    {
        // Read the same deltas applied by JuniorBox41; the projection does not
        // draw random numbers or award the deciding shootout to a skater.
        static IEnumerable<PublicSkater> JuniorSheet82(IEnumerable<JuniorShift41> squad,int side)
        {
            foreach(var shift in squad.Where(x=>x.Stat!=null))
            {
                var row=shift.Stat;
                int allowed=row.Against-shift.PriorAgainst82;
                yield return new PublicSkater{Id=row.Id,Name=row.Name,Side=side,Goalie=shift.Goalie,
                    Ice=shift.Minutes*60,Goals=row.Goals-shift.PriorGoals82,Assists=row.Assists-shift.PriorAssists82,
                    Shots=-1,Saves=shift.Goalie?row.Shots-shift.PriorShots82-allowed:0,Against=allowed};
            }
        }

        internal RankRow[] JuniorRanks82(int year)
        {
            return JuniorStandings41(year,JuniorGames41.Where(g=>g.Year==year))
                .Select(x=>new RankRow{Club=x.Id,Played=x.Played,Wins=x.RW+x.OTW+x.SOW,
                    Goals=x.For,Against=x.Against,Points=x.Points}).ToArray();
        }

        // Calculate only from prior regular seasons. Ids stay stable across clubs.
        // On the opening snapshot the local pack may cover just five seasons.
        internal HashSet<string> Rookies82(int year)
        {
            var people=History5.People(this);
            var prior=Years5().Where(y=>y<year).SelectMany(y=>Stats5(y).Totals)
                .Where(x=>x.Games>0 && x.Stage==1).ToLookup(x=>x.League+"/"+x.Id);
            var selected=new HashSet<string>();
            foreach(var x in Stats5(year).Totals)
            {
                if(x.Age<=0)continue;
                string key=x.League+"/"+x.Id;
                if(x.League==History5.N)
                {
                    if(x.Age>25 || prior[key].Any(past=>past.Games>25))continue;
                    Player p;
                    people.TryGetValue(x.Id,out p);
                    if(p?.NhlPriorKnown82==true && p.NhlPriorGames82>25)continue;
                    if(prior[key].Count(past=>past.Games>=6)+(p?.NhlPriorSixYears82??0)>=2)continue;
                }
                else if(x.Age>(x.League==History5.M?18:21) || prior[key].Any() ||
                    x.League==History5.K && Awards5.KnownKhl82(x.Id))continue;
                selected.Add(key);
            }
            return selected;
        }

        internal void CloseNhlStats82()
        {
            int y=SeasonYear;
            if(Closed5(y,History5.N)!=null)return;
            var final=NhlBracket82(y).FirstOrDefault(s=>s.Stage==5 && s.Champion()>=0);
            if(final==null)return;
            int winner=final.Champion(),runner=winner==final.Home?final.Away:final.Home;
            var table=NhlStandings82(y);
            var season=new Season5{League=History5.N,Year=y,Day=Day,Champion=winner,Runner=runner,
                First=table.FirstOrDefault(x=>x.Played>0)?.Club??-1,Score=final.Wins(winner)+":"+final.Wins(runner)};
            foreach(var team in table)
            {
                season.Clubs.Add(new Club5{Team=team.Club,Name=History5.Club(team.Club),
                    Rank=Array.IndexOf(table,team)+1,
                    Conference=table.TakeWhile(t=>t.Club!=team.Club).Count(t=>t.West==team.West)+1});
            }
            var prizes=season.Prizes;
            prizes.Add(new Prize5{Code="stanley",Title="Кубок Стэнли",Team=winner,Name=season.Name(winner),Stage=2,Result=season.Score});
            if(season.First>=0)prizes.Add(new Prize5{Code="presidents",Title="Президентский кубок",Team=season.First,Stage=1,
                Name=season.Name(season.First),Result=table.First(x=>x.Club==season.First).Points+" очк."});
            var stats=Stats5(y);
            var rookies=Rookies82(y);
            foreach(var p in stats.Rows.Where(x=>x.League==History5.N && x.Team==winner && x.Stage==2 && x.Games>0))
                prizes.Add(new Prize5{Code="cup-player",Title="Кубок Стэнли",Team=winner,Stage=2,Id=p.Id,Name=p.Name,
                    Games=p.Games,Seconds=p.Seconds,Result=p.Games+" игр в плей-офф"});
            var coach=stats.NorthCoaches82.Where(x=>x.Games>=30).OrderByDescending(x=>x.Merit)
                .ThenBy(x=>x.Name,StringComparer.Ordinal).FirstOrDefault();
            if(coach!=null)prizes.Add(new Prize5{Code="coach",Title="Джек Адамс · тренер",Name=coach.Name,Team=coach.Team,Id=coach.Name,
                Result=coach.Wins+" побед в "+coach.Games+" играх"});
            foreach(int part in new[]{1,2})
            {
                var lines=stats.Totals.Where(x=>x.League==History5.N && x.Stage==part).ToArray();
                var keepers=lines.Where(x=>x.Goalie);
                double baseline=keepers.Sum(x=>x.Saves)/(double)Math.Max(1,keepers.Sum(x=>x.Faced));
                var scores=lines.Where(Awards5.Qualified).ToDictionary(x=>x,x=>Awards5.Score(x,baseline));
                var votes=scores.Keys.GroupBy(x=>x.Role).SelectMany(group=>{
                    double avg=group.Average(x=>scores[x]);
                    double sd=Math.Max(1,Math.Sqrt(group.Average(x=>Math.Pow(scores[x]-avg,2))));
                    return group.Select(x=>new{Line=x,Value=(scores[x]-avg)/sd});
                }).OrderByDescending(v=>v.Value).ThenByDescending(v=>v.Line.Seconds)
                    .ThenBy(v=>v.Line.Id,StringComparer.Ordinal).Select(v=>v.Line).ToArray();
                void Grant(Line5 p,string code,string title)
                {
                    if(p==null)return;
                    prizes.Add(new Prize5{Code=code,Title=title,Team=p.Team,Id=p.Id,Name=p.Name,Stage=part,
                        Games=p.Games,Seconds=p.Seconds,Result=p.Result+" · "+p.Games+" игр"});
                }
                if(part==2)
                {
                    Grant(votes.FirstOrDefault(),"smythe","Конн Смайт · MVP плей-офф");
                    continue;
                }
                Grant(lines.Where(x=>!x.Goalie && x.Points>0).OrderByDescending(x=>x.Points)
                    .ThenByDescending(x=>x.Goals).ThenBy(x=>x.Games).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault(),
                    "ross","Арт Росс · очки");
                int high=lines.Where(x=>!x.Goalie).Select(x=>x.Goals).DefaultIfEmpty().Max();
                foreach(var p in lines.Where(x=>!x.Goalie && high>0 && x.Goals==high))Grant(p,"richard","Морис Ришар · голы");
                Grant(votes.FirstOrDefault(),"hart","Харт · MVP регулярки");
                Grant(votes.FirstOrDefault(p=>p.Goalie),"vezina","Везина · вратарь");
                Grant(votes.FirstOrDefault(p=>p.Defence),"norris","Норрис · защитник");
                Grant(votes.FirstOrDefault(p=>rookies.Contains(History5.N+"/"+p.Id)),"calder","Колдер · новичок (оценка)");
            }
            ForManagers(()=>{
                if(Nhl82.Is(Club))season.Clubs.First(x=>x.Team==Club).Owner=Badges.Key;
            });
            Seasons5.Add(season);
            string summary="Кубок Стэнли   ·   "+season.Headline+"\r\n"+
                string.Join("\r\n",prizes.Where(x=>!x.Medal && x.Code!="stanley").Select(x=>x.Title+"   ·   "+x.Name+"   ·   "+x.Result));
            Log("НХЛ · "+SeasonName(y)+"\r\n"+summary);
            ForManagers(()=>Receive("НХЛ","Итоги сезона · "+SeasonName(y),summary,Day));
        }
    }

    internal sealed partial class HistoryDesk5
    {
        Result5 NorthRow82(SortableTable grid,int y,int t)
        {
            var stats=c.Stats5(y);
            var standings=c.NhlStandings82(y);
            var team=standings.FirstOrDefault(r=>r.Club==t);
            if(team==null)return null;
            var season=c.Closed5(y,History5.N);
            var series=c.NhlBracket82(y).Where(s=>s.Home==t || s.Away==t).OrderByDescending(s=>s.Stage).FirstOrDefault();
            string round=series==null?"—":Career.StageName(series.Stage)+"   "+series.Wins(t)+":"+series.Wins(series.Home==t?series.Away:series.Home);
            int wins=team.Wins+team.Overtime+team.Shootouts;
            var honours=season?.Prizes.Where(x=>x.Team==t && !x.Medal).Select(x=>x.Title+" · "+x.Name).ToArray()??Array.Empty<string>();
            var deals=moves.Where(x=>x.Year==y && x.HasClub(t)).ToArray();
            var facts=new List<string>{"НХЛ   /   "+History5.Club(t)+"   /   "+Career.SeasonName(y),
                "Лидеры регулярки   ·   "+string.Join("    /    ",stats.Rows.Where(x=>x.League==History5.N && x.Stage==1 && x.Team==t && !x.Goalie)
                    .OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).Take(3).Select(x=>x.Label).DefaultIfEmpty("—")),
                "Тренеры   ·   "+string.Join(", ",stats.NorthCoaches82.Where(x=>x.Team==t).Select(x=>x.Name).DefaultIfEmpty("—"))};
            facts.AddRange(honours);
            facts.AddRange(deals.Take(5).Select(x=>History5.Date(x.Day)+"   ·   "+x.Side(false)+"   ·   "+x.Route));
            var item=new Result5{Team=t,Year=y,Text=string.Join("\r\n",facts)};
            Row(grid,item,Career.SeasonName(y),History5.Club(t),team.Played>0?(Array.IndexOf(standings,team)+1).ToString():"—",
                (team.West?"Запад":"Восток")+" · "+NhlCalendar82.Division(t),team.Played,wins,team.Played-wins,team.For+":"+team.Against,
                team.Points,round,deals.Length,"—",string.Join(", ",honours.DefaultIfEmpty("—")));
            return item;
        }
    }
}
