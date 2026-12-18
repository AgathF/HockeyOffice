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
                var chars=new char[128*1024];
                int n=reader.ReadBlock(chars,0,chars.Length);
                if(n==chars.Length)throw new InvalidDataException("Слишком большой протокол.");
                return Wire.Json().Deserialize<PublicSkater[]>(new string(chars,0,n));
            }
        }
    }

    internal sealed class Division24
    {
        public string League,Cup;
        public RankRow[] Table;
        public StatRow[] Players;
        public GameRow[] Calendar;
        public string[][] Moves,Honours,Coaches;
    }

    internal static partial class Projection
    {
        static string Key24(VhlGame g)=>"v/"+g.Year+"/"+g.Day+"/"+g.Home+"/"+g.Away;
        static GameRow LowerGame24(VhlGame g)=>new GameRow{Key=Key24(g),Day=g.Day,Home=Registry7.VSlot(g.Home),
            Away=Registry7.VSlot(g.Away),Stage=g.Stage+1,Goals=g.A,Against=g.B,Forfeit=g.Forfeit24,Full24=g.Full24};
        static RankRow[] LowerRank24(Career c,int year)=>c.VhlTable(year).Select(x=>new RankRow{Club=Registry7.VSlot(x.Id),
            Played=x.Games,Wins=x.Wins,Goals=x.For,Against=x.Against,Points=x.Points}).ToArray();
        internal static SeasonData Year(Career c,int year)
        {
            var stats=c.Stats5(year);
            var results=c.SeasonMatches(year).Where(g=>g.Period==3).ToArray();
            var moves=History5.Moves(c,year).OrderByDescending(x=>x.Day).ToArray();
            var gameDays=new List<GameRow>(results.Select(Summary));
            var lower=c.VhlGames.Where(g=>g.Year==year).Select(LowerGame24).ToList();
            lower.AddRange(gameDays.Where(x=>x.Stage==0 && c.Lower7(x.Home,year)));
            gameDays.RemoveAll(x=>x.Stage==0 && c.Lower7(x.Home,year));
            if(year==c.SeasonYear)
            {
                foreach(var f in c.Schedule(year).Where(f=>f.Day>c.Day || f.Day==c.Day && c.PendingFixtures))
                    gameDays.Add(new GameRow{Day=f.Day,Home=f.Home,Away=f.Away,Stage=1,Future24=true});
                foreach(var series in c.Series.Where(x=>x.Champion()<0))
                {
                    int h=series.Venue();
                    gameDays.Add(new GameRow{Day=series.NextDay(),Home=h,Away=h==series.Home?series.Away:series.Home,Stage=series.Stage,Future24=true});
                }
                var scheduled=c.VhlSchedule41(year).Where(g=>g.Day>c.Day || g.Day==c.Day && c.LastVhlDay41<c.Day);
                var cup=c.Vhl7(year).Select(t=>c.NextCup73(t)).Where(g=>g!=null);
                foreach(var g in scheduled.Concat(cup).GroupBy(Key24).Select(x=>x.First()))
                {
                    var r=LowerGame24(g);r.Future24=true;r.Key=null;lower.Add(r);
                }
            }
            Division24 League(string code,string cupName,bool v)
            {
                var lines=stats.Rows.Where(x=>x.League==code && x.Games>0).ToArray();
                var honours=new List<string[]>();
                if(!v)
                {
                    var end=c.Closed5(year);
                    if(end!=null)
                    {
                        honours.Add(new[]{cupName,end.Name(end.Champion),end.Score});
                        honours.Add(new[]{"Кубок Континента",end.Name(end.First),"Регулярка"});
                        foreach(var p in end.Prizes)honours.Add(new[]{p.Title,p.Name,p.Result});
                    }
                    foreach(var r in Records5.Book(c,year))honours.Add(new[]{r.Title,r.Name,r.Result});
                }
                else
                {
                    var champion=c.VhlGames.Where(x=>x.Year==year && x.Stage==4).GroupBy(x=>x.Winner).FirstOrDefault(x=>x.Count()>=4);
                    if(champion!=null)honours.Add(new[]{cupName,Hockey.Clubs[Registry7.VSlot(champion.Key)],"Победитель финала"});
                    foreach(int part in new[]{1,2})
                    {
                        var pool=stats.Totals.Where(x=>x.League==code && x.Stage==part).ToArray();
                        var title=part==1?"Регулярка":"Плей-офф";
                        void Best(string label,Func<Line5,int> value,bool keeper=false)
                        {
                            var eligible=pool.Where(x=>x.Goalie==keeper && value(x)>0).ToArray();
                            int high=eligible.Select(value).DefaultIfEmpty().Max();
                            foreach(var x in eligible.Where(x=>value(x)==high))
                                honours.Add(new[]{title+" · "+label,x.Name,value(x).ToString()});
                        }
                        Best("очки",x=>x.Points);Best("голы",x=>x.Goals);Best("передачи",x=>x.Assists);
                        Best("победы вратаря",x=>x.Wins,true);Best("сухие матчи",x=>x.Shutouts,true);
                    }
                }
                return new Division24{League=code,Cup=cupName,
                    Table=v?LowerRank24(c,year):stats.Table.Select(x=>new RankRow{Club=x.Club,Played=x.Played,Wins=x.Wins+x.Overtime+x.Shootouts,
                        Points=x.Points,Goals=x.For,Against=x.Against}).ToArray(),
                    Calendar=(v?lower:gameDays).OrderBy(g=>g.Day).ThenBy(g=>g.Home).ToArray(),
                    Players=lines.OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).Select(x=>new StatRow{
                        Id=x.Id,Name=x.Name,Cup=x.Stage>1,Club=v?Registry7.VSlot(x.Team):x.Team,Games=x.Games,Goals=x.Goals,Assists=x.Assists,
                        Shots=x.Shots,Ice=x.Seconds,Saves=x.Goalie?x.Saves:0,Against=x.Against,Penalty=x.Pim,Keeper=x.Goalie}).ToArray(),
                    Moves=moves.Where(x=>x.HasLeague(code)).Select(x=>new[]{ClubUi.Date(x.Day),x.Kind,x.Side(false),x.Side(true),x.Route,x.Amount}).ToArray(),
                    Honours=honours.ToArray(),Coaches=v?null:CoachImpact.Rows(results.Where(g=>g.Stage>0).ToArray(),true).Select(x=>x.ToArray()).ToArray()};
            }
            var sections=new List<Division24>{League(History5.K,"Кубок Гагарина",false)};
            if(c.World73)sections.Add(League(History5.V,"Кубок Петрова",true));
            return new SeasonData{Year=year,Divisions=sections.ToArray()};
        }
    }
}
