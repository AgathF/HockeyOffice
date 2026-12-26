using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Sheets24
    {
        // Public box scores only, no match simulation state or additional replay buffers.
        internal static string Pack(IEnumerable<PublicSkater> players)
        {
            using(var output=new MemoryStream())
            {
                using(var zip=new GZipStream(output,CompressionLevel.Fastest,true))
                using(var writer=new StreamWriter(zip,Encoding.UTF8))writer.Write(Wire.Json().Serialize(players.ToArray()));
                return Convert.ToBase64String(output.ToArray());
            }
        }
        internal static PublicSkater[] Unpack(string sheet)
        {
            if(string.IsNullOrEmpty(sheet))return Array.Empty<PublicSkater>();
            using(var input=new MemoryStream(Convert.FromBase64String(sheet)))
            using(var zip=new GZipStream(input,CompressionMode.Decompress))
            using(var reader=new StreamReader(zip,Encoding.UTF8))
            {
                var chars=new char[8192];
                var text=new StringBuilder();
                int n;
                while((n=reader.Read(chars,0,chars.Length))>0)
                {
                    if(text.Length+n>=128*1024)throw new InvalidDataException("Слишком большой протокол.");
                    text.Append(chars,0,n);
                }
                return Wire.Json().Deserialize<PublicSkater[]>(text.ToString());
            }
        }
    }

    internal sealed class Division24
    {
        public string League,Cup;
        public string[] Names22;
        public string[][] Champions86;
        public int[] CurrentTeams86;
        public int Stage86; // -2 closed, -1 break, otherwise the competition stage
        public RankRow[] Table;
        public Group82[] Groups;
        public StatRow[] Players;
        public GameRow[] Calendar;
        public string[][] Moves,Honours,Coaches;
        public JuniorRow82[] Youth;
        public Series82[] Bracket;
    }

    // Public classification only. School identifiers have a separate namespace
    // and must never be treated as office indices or loan destinations.
    internal sealed class Group82
    {
        public int Club;
        public string Conference,Division,Seed;
    }
    internal sealed class JuniorRow82
    {
        public int Club,Age;
        public string Id,Name,Position;
    }
    internal sealed class Series82
    {
        public int Stage,Home,Away,A,B,Next,Winner;
    }

    internal static partial class Projection
    {
        static string Key24(VhlGame g)=>"v/"+g.Year+"/"+g.Day+"/"+g.Home+"/"+g.Away;
        static GameRow LowerGame24(VhlGame g)=>new GameRow{Key=Key24(g),Day=g.Day,Home=Registry7.VSlot(g.Home),
            Away=Registry7.VSlot(g.Away),Stage=g.Stage+1,Goals=g.A,Against=g.B,Forfeit=g.Forfeit24,Full24=g.Full24};
        static RankRow[] LowerRank24(Career c,int year)=>c.VhlTable(year).Select(x=>new RankRow{Club=Registry7.VSlot(x.Id),
            Played=x.Games,Wins=x.Wins,Goals=x.For,Against=x.Against,Points=x.Points}).ToArray();
        static RankRow[] MajorRanks82(TableRow[] table)=>table.Select(x=>new RankRow{Club=x.Club,Played=x.Played,
            Wins=x.Wins+x.Overtime+x.Shootouts,Points=x.Points,Goals=x.For,Against=x.Against}).ToArray();
        internal static RankRow[] NhlRank82(Career c,int year)=>c.HasNhl82?MajorRanks82(c.NhlStandings82(year)):Array.Empty<RankRow>();
        static GameRow JuniorGame82(JuniorGame41 g)=>new GameRow{Day=g.Day,Home=g.Home,Away=g.Away,Stage=g.Stage+1,Goals=g.A,Against=g.B,
            Future24=g.A<0,Key=g.A<0?null:"m/"+g.Day+"/"+g.Home+"/"+g.Away+"/"+g.Extra};
        static BroadcastData JuniorReplay82(Career c,string id)
        {
            var g=c.JuniorGames41.LastOrDefault(x=>JuniorGame82(x).Key==id);
            return g==null?null:new BroadcastData{Game=JuniorGame82(g),Squad=g.Box.Read()};
        }
        static GameRow[] JuniorCalendar82(Career c,int year)
        {
            // JuniorCalendar41 includes both sides' games. Count each once, under its home club.
            return History5.Junior.Keys.SelectMany(t=>c.JuniorCalendar41(year,t).Where(g=>g.Home==t))
                .Select(JuniorGame82)
                .OrderBy(x=>x.Day).ThenBy(x=>x.Home).ToArray();
        }

        static Group82[] Regions82(Career c,int year,string league,RankRow[] table,TableRow[] north)
        {
            if(league==History5.V)return table.Select(x=>new Group82{Club=x.Club}).ToArray();
            if(league==History5.M)return Career.JuniorClubs41().Select(x=>new Group82{Club=int.Parse(x[0]),
                Conference=x[3],Division=x[4]}).ToArray();
            if(league==History5.K)return table.Select(x=>new Group82{Club=x.Club,
                Conference=c.West7(x.Club,year)?"Запад":"Восток",
                Division=c.FieldFor7(year)?.Division(x.Club).Split('·').Last().Trim()}).ToArray();
            int[] seeds=north.Any(x=>x.Played>0)?NhlCalendar82.Seeds(north):Array.Empty<int>();
            return table.Select(x=>{
                int n=Array.IndexOf(seeds,x.Club);
                return new Group82{Club=x.Club,Conference=NhlCalendar82.West(x.Club)?"Запад":"Восток",
                    Division=NhlCalendar82.Division(x.Club),Seed=n<0?"—":n%4==1?"Уайлд-кард":"Топ-3"};
            }).ToArray();
        }

        static string[][] Honours82(Career c,int year,string league,string cup,GameRow[] calendar)
        {
            var honours=new List<string[]>();
            var season=c.Closed5(year,league);
            if(season!=null)
                foreach(var p in season.Prizes.Where(p=>!p.Medal))honours.Add(new[]{p.Title,p.Name,p.Result});
            if(league==History5.V || league==History5.M)
            {
                bool junior=league==History5.M;
                var champion=calendar.Where(g=>!g.Future24 && g.Stage==(junior?6:5))
                    .GroupBy(g=>g.Goals>g.Against?g.Home:g.Away).FirstOrDefault(g=>g.Count()>=4);
                if(champion!=null)honours.Add(new[]{cup,junior?History5.School(champion.Key):History5.Club(champion.Key),"Победитель финала"});
            }
            foreach(var r in Records5.Book(c,year,league))
            {
                string stage=r.Stage==1?"РЧ · ":r.Stage==2?"ПО · ":"";
                honours.Add(new[]{stage+r.Category+" · "+r.Title,r.Name,r.Result});
            }
            return honours.ToArray();
        }

        internal static SeasonData Year(Career c,int year)
        {
            if(Archive22.Has(year))return Archive22.Year(c,year);
            var stats=c.Stats5(year);
            var results=c.SeasonMatches(year).Where(g=>g.Period==3).ToArray();
            var moves=History5.Moves(c,year).OrderByDescending(x=>x.Day).ToArray();
            var rookies=c.Rookies82(year);
            var north=c.HasNhl82?c.NhlStandings82(year):Array.Empty<TableRow>();
            var gameDays=new List<GameRow>(results.Where(g=>!Nhl82.Is(g.Home)).Select(Summary));
            var nhl=new List<GameRow>(results.Where(g=>Nhl82.Is(g.Home)).Select(Summary));
            var lower=c.VhlGames.Where(g=>g.Year==year).Select(LowerGame24).ToList();
            lower.AddRange(gameDays.Where(x=>x.Stage==0 && c.Lower7(x.Home,year)));
            gameDays.RemoveAll(x=>x.Stage==0 && c.Lower7(x.Home,year));
            if(year==c.SeasonYear)
            {
                void AddDates(List<GameRow> output,IEnumerable<Fixture> dates,int stage)
                {
                    var played=new HashSet<string>(output.Where(g=>g.Day==c.Day && !g.Future24).Select(g=>g.Home+"/"+g.Away));
                    foreach(var f in dates.Where(f=>f.Day>c.Day || f.Day==c.Day && !played.Contains(f.Home+"/"+f.Away)))
                        output.Add(new GameRow{Day=f.Day,Home=f.Home,Away=f.Away,Stage=stage,Future24=true});
                }
                void AddSeries(List<GameRow> output,IEnumerable<CupSeries> series)
                {
                    foreach(var s in series.Where(x=>x.Champion()<0))
                    {
                        int h=s.Venue();
                        output.Add(new GameRow{Day=s.NextDay(),Home=h,Away=h==s.Home?s.Away:s.Home,Stage=s.Stage,Future24=true});
                    }
                }
                AddDates(gameDays,c.Schedule(year),1);
                AddSeries(gameDays,c.Series);
                if(c.HasNhl82)
                {
                    AddDates(nhl,c.NhlPreseason82(year),0);
                    AddDates(nhl,c.NhlSchedule82(year),1);
                    AddSeries(nhl,c.NhlBracket82(year));
                }
                var scheduled=c.VhlSchedule41(year).Where(g=>g.Day>c.Day || g.Day==c.Day && c.LastVhlDay41<c.Day);
                foreach(var g in scheduled.GroupBy(Key24).Select(x=>x.First()))
                {
                    var r=LowerGame24(g);r.Future24=true;r.Key=null;lower.Add(r);
                }
            }

            Division24 League(string code,string cupName,RankRow[] table,IEnumerable<GameRow> dates,List<CupSeries> bracket=null)
            {
                var calendar=dates.OrderBy(g=>g.Day).ThenBy(g=>g.Home).ToArray();
                var lines=stats.Rows.Where(x=>x.League==code && x.Games>0);
                var champions=Champions86(c,code,year).Concat(Archive22.Finals(code)).ToArray();
                bool closed=champions.Any(r=>r[0]==Career.SeasonName(year));
                int played=calendar.Where(g=>!g.Future24).Select(g=>g.Stage).DefaultIfEmpty(0).Max();
                int next=calendar.Where(g=>g.Future24).Select(g=>g.Stage).DefaultIfEmpty(-1).First();
                return new Division24{League=code,Cup=cupName,Table=table,Groups=Regions82(c,year,code,table,north),
                    Calendar=calendar,Champions86=champions,
                    CurrentTeams86=code==History5.K?c.Khl7():code==History5.V?c.Vhl7():null,
                    Stage86=closed?-2:year<c.SeasonYear?-1:played>1?Math.Max(played,next):
                        played==0?0:next<0?-1:next,
                    Bracket=bracket?.Select(s=>new Series82{Stage=s.Stage,Home=s.Home,Away=s.Away,A=s.Wins(s.Home),B=s.Wins(s.Away),
                        Next=s.Champion()<0 && year==c.SeasonYear?s.NextDay():-1,Winner=s.Champion()}).ToArray(),
                    Players=lines.OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).Select(x=>new StatRow{
                        Id=x.Id,Name=x.Name,Cup=x.Stage>1,Club=code==History5.V?Registry7.VSlot(x.Team):x.Team,
                        Games=x.Games,Goals=x.Goals,Assists=x.Assists,Shots=x.Shots,Ice=x.Seconds,Saves=x.Goalie?x.Saves:0,
                        Against=x.Against,Penalty=x.Pim,Keeper=x.Goalie,Defender=x.Defence,Rookie=rookies.Contains(code+"/"+x.Id),
                        Starts=x.Starts,Shutouts=x.Shutouts,Wins=x.Wins,Decisions=x.GoalieGames,
                        Ppg=x.PPG,Shg=x.SHG,Power=x.Power,Kill=x.Kill}).ToArray(),
                    Moves=moves.Where(x=>x.HasLeague(code)).Select(x=>new[]{History5.Date(x.Day),x.Kind,x.Side(false),x.Side(true),x.Route,x.Amount}).ToArray(),
                    Honours=Honours82(c,year,code,cupName,calendar),
                    Youth=code==History5.M?c.Youth41.Where(p=>!p.Retired).Select(p=>new JuniorRow82{Id=p.Id,Club=p.JuniorClub41,
                        Age=p.AgeIn(c.SeasonYear),Name=p.Name,Position=p.Position}).ToArray():null,
                    Coaches=code==History5.K?CoachImpact.Rows(results.Where(g=>g.Stage>0 && !Nhl82.Is(g.Home)).ToArray(),true)
                        .Where(row=>!stats.NorthCoaches82.Any(x=>x.Name==row[0]) || stats.Coaches.Any(x=>x.Name==row[0])).ToArray():null};
            }
            var sections=new List<Division24>{League(History5.K,"Кубок Гагарина",MajorRanks82(stats.Table),gameDays,stats.Series)};
            if(c.World73)
            {
                sections.Add(League(History5.V,"Кубок Петрова",LowerRank24(c,year),lower));
                sections.Add(League(History5.M,"Кубок Харламова",c.JuniorRanks82(year),JuniorCalendar82(c,year)));
            }
            if(c.HasNhl82)sections.Add(League(History5.N,"Кубок Стэнли",MajorRanks82(north),nhl,c.NhlBracket82(year)));
            return new SeasonData{Year=year,CurrentYear=c.SeasonYear,Through=c.Day,Years=Archive22.Years(c),Divisions=sections.ToArray()};
        }
    }
}
