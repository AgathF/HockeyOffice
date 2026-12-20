using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    // One public DTO. Never serialise a Player, a rating key, source URLs, or archive files.
    internal sealed class SeasonLine51
    {
        public string League,Stage,Team,Source;
        public int Year,Games,Stint;
        public int? Goals,Assists,Penalty,Shots,Plus,Seconds,Starts,Saves,Against,Shutouts;
        public double? ReportedPct,ReportedGaa;
        public bool Partial,Total;
        // Verified aggregate-only fields never appear as an individual club's numbers.
        internal int? StageShots,StageSeconds,StagePlus,StagePenalty,StageStarts,StageShutouts;
        internal double? Percentage => Shots>0 && Saves.HasValue ? 100.0*Saves/ Shots : ReportedPct;
        internal double? Average => Seconds>0 && Against.HasValue ? 3600.0*Against/Seconds : ReportedGaa;

        internal static SeasonLine51 Sum(SeasonLine51[] a)
        {
            // LINQ's nullable Sum treats missing measurements as known zeroes.
            int? All(Func<SeasonLine51,int?> field) =>
                a.All(r=>field(r).HasValue) ? (int?)a.Sum(r=>field(r).Value) : null;
            return new SeasonLine51{Year=a[0].Year,League=a[0].League,Stage=a[0].Stage,Total=true,
                Team="Итого",Partial=a.Any(x=>x.Partial),Source="Итог по всем командам на этой стадии соревнования",
                Games=a.Sum(x=>x.Games),Goals=All(x=>x.Goals),Assists=All(x=>x.Assists),
                Shots=All(x=>x.Shots)??a[0].StageShots,Plus=All(x=>x.Plus)??a[0].StagePlus,
                Penalty=All(x=>x.Penalty)??a[0].StagePenalty,Seconds=All(x=>x.Seconds)??a[0].StageSeconds,
                Starts=All(x=>x.Starts)??a[0].StageStarts,Saves=All(x=>x.Saves),
                Against=All(x=>x.Against),Shutouts=All(x=>x.Shutouts)??a[0].StageShutouts};
        }

        internal static SeasonLine51 Live(Line5 x)
        {
            bool feeder=x.League==History5.M || x.League==History5.V;
            bool decisions=x.Goalie && x.GoalieGames==x.Games;
            return new SeasonLine51{Year=x.Year,League=x.League,Stage=x.Stage==0?"Контрольные":x.StageName,
                Team=x.TeamName,Games=x.Games,Stint=1,Source="Матчи этой карьеры",
                Goals=x.Goals,Assists=x.Assists,Penalty=feeder?null:(int?)x.Pim,
                Shots=x.Goalie?x.Faced:feeder?null:(int?)x.Shots,Plus=x.Tracked==x.Games?(int?)x.Plus:null,
                Seconds=x.Seconds>0?(int?)x.Seconds:null,Starts=decisions?(int?)x.Starts:null,
                Saves=x.Saves,Against=x.Against,Shutouts=decisions?(int?)x.Shutouts:null};
        }
    }

    // The host can seed RC6 club service once from dated club observations.
    // Market wages, rookie criteria and awards retain their own versioned inputs.
    internal static class Archive51
    {
        const string Regular="Регулярка";
        sealed class Package
        {
            internal readonly Dictionary<string,string> Aliases=new Dictionary<string,string>();
            internal readonly Dictionary<string,List<SeasonLine51>> Data=new Dictionary<string,List<SeasonLine51>>();
            internal void Add(string id,SeasonLine51 r)
            {
                if(!Data.TryGetValue(id,out var rows))Data[id]=rows=new List<SeasonLine51>();
                rows.Add(r);
            }
        }
        static readonly Lazy<Package> File51=new Lazy<Package>(Load);
        // Verify the joins once on the host. A save is never re-seeded from a pack.
        internal static void VerifyOpening82(string personId,string canonicalId)
        {
            var pack=File51.Value;
            if(pack==null)throw new InvalidDataException("Для новой карьеры нужен архив хозяина History51.gz.");
            string Resolve(string id)=>pack.Aliases.TryGetValue(id,out var target)?target:id;
            string key=Resolve(personId);
            if(key!=Resolve(canonicalId) || !pack.Data.ContainsKey(key))
                throw new InvalidDataException("Нет однозначной истории G5.1 · "+personId);
        }
        static int? N(string value)=>value==""?null:(int?)Int32.Parse(value,CultureInfo.InvariantCulture);
        static double? Fraction(string value)=>value==""?null:(double?)Double.Parse(value,CultureInfo.InvariantCulture);
        static string Source(string feed,string league)
        {
            switch(feed)
            {
                case "Протоколы":return "Индивидуальные протоколы";
                case "Драфтовый отчёт":return "NHL Central Scouting на дату отчёта";
                case "NHL · по клубам":return "НХЛ, данные по клубам";
                case "K25":return "Спорт-Экспресс";
                case "K25+goalie_toi":case "K25+club_match_centre":return "Спорт-Экспресс и матч-центр клуба";
                case "Championat24":case "PreviousRegular":return "Чемпионат";
                case "Матч-центр Авангарда":case "Hawk_REG":return "Матч-центр «Авангарда»";
                case "VHL_annual":return "Сезонная таблица ВХЛ";
                case "PricePlayoffs":return league==History5.V?"Плей-офф ВХЛ":"Спорт-Экспресс";
                case "InitialSeasons":return "Сезонная таблица МХЛ";
                case "АХЛ · 05.04.2026":return "АХЛ по 5 апреля 2026 г.";
                case "SecondAhl":return "Индивидуальные данные по сезону";
                case "RuSchool":return "Протоколы юношеского первенства";
                case "RuBelarus":return "Экстралига Беларуси, архив Forchecking";
                case "HistoryExtra":return league=="АХЛ"?"Статистика АХЛ":league=="DEL"?"Архив DEL":"Студенческий хоккей США";
                case "HistoryReviewExtra":return league==History5.K?"Матч-центр «Авангарда»":"Архив клуба и Elite Prospects";
                case "RuSeasons":return "Индивидуальная статистика из архива клуба или лиги";
                default:return "Архив соревнования";
            }
        }
        static Package Load()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"History51.gz");
            if(!File.Exists(path))return null;
            var result=new Package();
            using(var file=File.OpenRead(path))
            using(var zip=new GZipStream(file,CompressionMode.Decompress))
            using(var reader=new StreamReader(zip,new UTF8Encoding(false,true)))
            {
                if(reader.ReadLine()!="G51/1")throw new InvalidDataException("Версия архива статистики не поддерживается.");
                string line;
                while((line=reader.ReadLine())!=null)
                {
                    var x=line.Split('\t');
                    if(x.Length==3 && x[0]=="@"){result.Aliases.Add(x[1],x[2]);continue;}
                    if(x.Length!=27)throw new InvalidDataException("Неверная запись в архиве статистики.");
                    var r=new SeasonLine51{Year=N(x[1]).Value,League=x[2],Stage=x[3],Team=x[4],
                        Stint=N(x[5]).Value,Partial=x[6]=="1",Source=Source(x[7],x[2]),Games=N(x[8]).Value,
                        Goals=N(x[9]),Assists=N(x[10]),Penalty=N(x[11]),Shots=N(x[12]),Plus=N(x[13]),
                        Seconds=N(x[14]),Starts=N(x[15]),Saves=N(x[16]),Against=N(x[17]),Shutouts=N(x[18]),
                        ReportedPct=Fraction(x[19]),ReportedGaa=Fraction(x[20]),
                        StageShots=N(x[21]),StageSeconds=N(x[22]),StagePlus=N(x[23]),
                        StagePenalty=N(x[24]),StageStarts=N(x[25]),StageShutouts=N(x[26])};
                    if(r.Year>2025 || r.Year<1900 || r.Games<1 || r.Stint<1 ||
                        r.Saves.HasValue && r.Shots.HasValue && r.Against.HasValue && r.Saves+r.Against!=r.Shots)
                        throw new InvalidDataException("Неверные итоговые показатели архива.");
                    result.Add(x[0],r);
                }
            }
            return result;
        }

        internal static IEnumerable<SeasonLine51> For(string id,bool goalie)
        {
            var pack=File51.Value;
            if(pack!=null)
            {
                if(pack.Aliases.TryGetValue(id,out var canonical))id=canonical;
                if(pack.Data.TryGetValue(id,out var data))return data;
                return Array.Empty<SeasonLine51>();
            }
            // Source-only builds without the optional host archive still expose the G3.4.1 facts.
            var rows=new List<SeasonLine51>();
            string Part(string s)=>s=="РЧ"?Regular:s=="ПО"?"Плей-офф":s;
            if(goalie)foreach(var x in PositionStats.History[id].Where(r=>N(r[4])>0))
                rows.Add(new SeasonLine51{Year=int.Parse(x[1].Substring(0,4)),League=History5.K,Team=x[2],
                    Stage=Part(x[3]),Games=N(x[4]).Value,Shots=N(x[5]),Saves=N(x[6]),Against=N(x[5])-N(x[6]),
                    Seconds=N(x[7]),Source="Архив вратарей"});
            foreach(var x in LeagueData.ReadRows("PlayerHistory.csv").Where(r=>r[0]==id && N(r[5])>0))
            {
                int y=int.Parse(x[1].Substring(0,4));
                if(goalie && rows.Any(r=>r.Year==y && r.League==x[3] && r.Stage==Part(x[4]) && r.Team==x[2]))continue;
                rows.Add(new SeasonLine51{Year=y,League=x[3],Team=x[2],Stage=Part(x[4]),Games=N(x[5]).Value,
                    Goals=N(x[6]),Assists=N(x[7]),Penalty=N(x[8]),Against=N(x[9]),Source="Архив игрока"});
            }
            if(!goalie && !rows.Any(r=>r.Year==2025 && r.League==History5.K && r.Stage==Regular)
                && Career.PreviousRegular.TryGetValue(id,out var previous) && N(previous[7])>0)
                rows.Add(new SeasonLine51{Year=2025,League=History5.K,Team=previous[2],Stage=Regular,
                    Games=N(previous[7]).Value,Goals=N(previous[5]),Assists=N(previous[6]),Source="Чемпионат"});
            return rows;
        }
    }

    internal sealed partial class Response
    {
        public SeasonLine51[] Seasons51;
    }

    internal static partial class Projection
    {
        // Use the compact G1 player sheets for friendlies and returns to a
        // former club, which are coalesced in the year/club totals in G5.
        static IEnumerable<Line5> Parts51(Career c,int year,Player player,int stage,string league,Line5[] source)
        {
            var parts=new List<Line5>();
            foreach(var game in c.SeasonMatches(year).Where(g=>g.Period==3 && !g.Forfeit &&
                Math.Min(2,g.Stage)==stage).OrderBy(g=>g.Day))
            {
                foreach(var p in game.AppearancesG1(player.Id))
                {
                    int t=game.TeamAt(p.Side);
                    var baseRow=source.FirstOrDefault(x=>x.Team==t);
                    if(stage>0 && baseRow==null)continue;
                    var name=baseRow?.TeamName??History5.Club(t);
                    var row=parts.LastOrDefault();
                    if(row==null || row.Team!=t)
                    {
                        row=new Line5{Team=t,Year=year,Stage=stage,League=stage!=0?league:
                            Nhl82.Is(t)?History5.N:c.Lower7(t,year)?History5.V:History5.K,
                            TeamName=name,Role=player.Position};
                        parts.Add(row);
                    }
                    var keepers=p.Goalie?(game.SummaryOnly?game.SummaryRoster():game.Squad)
                        .Where(a=>a.Played && a.Goalie && a.Side==p.Side).ToArray():Array.Empty<MatchPlayer>();
                    bool won=game.Score[p.Side]>game.Score[1-p.Side];
                    row.Add(p,won,keepers.FirstOrDefault()?.Id==p.Id,keepers.LastOrDefault()?.Id==p.Id,
                        keepers.Length==1,game.Score[1-p.Side]==0 || game.Shootout && game.Score[1-p.Side]==1 && !won);
                }
            }
            if(stage==0)return parts;
            if(source.Any(x=>parts.Where(p=>p.Team==x.Team).Sum(p=>p.Games)!=x.Games))return source;
            foreach(var part in parts.Where(p=>parts.Count(x=>x.Team==p.Team)==1))
            {
                var old=source.First(x=>x.Team==part.Team);
                part.Plus=old.Plus;part.Tracked=old.Tracked;
            }
            return parts;
        }

        internal static SeasonLine51[] Seasons51(Career c,Player p)
        {
            var rows=new List<SeasonLine51>(Archive51.For(p.Id,p.Position=="Вратарь"));
            var balances=new Dictionary<Tuple<int,string,string>,int>();
            foreach(int y in c.Years5())
            {
                foreach(var g in c.Stats5(y).Rows.Where(x=>x.Id==p.Id && x.Games>0).GroupBy(x=>new{x.League,x.Stage}))
                {
                    var group=g.ToArray();
                    var parts=group.Length>1 && g.Key.League!=History5.V && g.Key.League!=History5.M?
                        Parts51(c,y,p,g.Key.Stage,g.Key.League,group):group;
                    int i=0;
                    foreach(var part in parts)
                    {
                        var r=SeasonLine51.Live(part);r.Stint=++i;rows.Add(r);
                    }
                    if(group.All(x=>x.Tracked==x.Games))
                        balances[Tuple.Create(y,g.Key.League,group[0].StageName)]=group.Sum(x=>x.Plus);
                }
                rows.AddRange(Parts51(c,y,p,0,History5.K,Array.Empty<Line5>()).Select(SeasonLine51.Live));
            }
            var result=new List<SeasonLine51>();
            foreach(var g in rows.OrderByDescending(x=>x.Year).ThenBy(x=>x.League)
                .ThenBy(x=>x.Stage=="Регулярка"?0:x.Stage=="Плей-офф"?1:2)
                .GroupBy(x=>Tuple.Create(x.Year,x.League,x.Stage)))
            {
                result.AddRange(g);
                if(g.Count()<2)continue;
                var total=SeasonLine51.Sum(g.ToArray());
                if(balances.TryGetValue(g.Key,out var balance))total.Plus=balance;
                result.Add(total);
            }
            return result.ToArray();
        }
    }
}
