using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    // These are public, read-only season reports. Club numbers are positions within
    // one historical table, never office keys, player affiliations or replay IDs.
    internal static class Archive22
    {
        internal const int First=2023,Start=2026;
        internal static bool Has(int year)=>year>=First && year<Start;
        internal static int[] Years(Career c)=>c.Years5().Concat(Enumerable.Range(First,Start-First).Reverse()).ToArray();

        static readonly Lazy<Dictionary<int,Division24[]>> seasons=new Lazy<Dictionary<int,Division24[]>>(Load);

        internal static SeasonData Year(Career c,int year)
        {
            if(!Has(year))throw new ArgumentOutOfRangeException(nameof(year));
            return new SeasonData{Year=year,CurrentYear=c.SeasonYear,Years=Years(c),
                Divisions=seasons.Value[year],Through=(new DateTime(year+1,7,31)-Fixture.Start).Days};
        }

        // Match against the opening registry, not the current division or the
        // club's rank in a season. A missing participant has no observation.
        internal static Season72 Result23(int t,int year)
        {
            if(!Has(year) || Nhl82.Is(t))return null;
            int key=Registry7.Keys[t];
            string league=t<Registry7.First?History5.K:History5.V;
            string name=Registry7.Locations[t][0];
            if(key==12)name="Металлург Мг";
            if(key==21)name=year<2025?"Куньлунь Ред Стар":"Шанхай Дрэгонс";
            if(key==96 && year<2025)name="СКА-Нева";
            var d=seasons.Value[year].Single(x=>x.League==league);
            int club=Array.IndexOf(d.Names22,name);
            if(club<0)return null;
            var row=d.Table[club];
            if(row.Played<=0)return null;
            var h=new Season72{Key=key,League=league,Year=year,Rank=club+1,Teams=d.Table.Length,
                Played=row.Played,Points=row.Points,SeriesWon=d.Bracket.Count(s=>s.Winner==club),Archive23=true};
            h.Mark[1]=Career.Sport23(h);
            return h;
        }

        internal static IEnumerable<string[]> Finals(string league)
        {
            if(league==History5.M)return Array.Empty<string[]>();
            return seasons.Value[Start-1].Single(d=>d.League==league).Champions86;
        }

        static Dictionary<int,Division24[]> Load()
        {
            var result=new Dictionary<int,Division24[]>();
            var past=new Dictionary<string,List<string[]>>();
            var clubs=new List<string>();
            var ranks=new List<RankRow>();
            var groups=new List<Group82>();
            var games=new List<GameRow>();
            var divisions=new List<Division24>();
            int year=0;
            string league=null;
            void Finish()
            {
                if(league==null)return;
                var series=games.Where(g=>g.Stage>1)
                    .GroupBy(g=>new{g.Stage,X=Math.Min(g.Home,g.Away),Y=Math.Max(g.Home,g.Away)})
                    .OrderBy(set=>set.Key.Stage).ThenBy(set=>set.First().Day).Select(set=>{
                        var first=set.First();
                        int a=set.Count(g=>(g.Goals>g.Against?g.Home:g.Away)==first.Home),b=set.Count()-a;
                        if(Math.Max(a,b)!=4 || a==b)throw new InvalidDataException("Незавершённая серия в архиве.");
                        return new Series82{Stage=first.Stage,Home=first.Home,Away=first.Away,A=a,B=b,
                            Next=-1,Winner=a>b?first.Home:first.Away};
                    }).ToArray();
                var final=series.Single(s=>s.Stage==5);
                int runner=final.Winner==final.Home?final.Away:final.Home;
                if(!past.TryGetValue(league,out var winners))past[league]=winners=new List<string[]>();
                winners.Insert(0,new[]{Career.SeasonName(year),clubs[final.Winner],"4:"+Math.Min(final.A,final.B),clubs[runner]});
                divisions.Add(new Division24{League=league,Stage86=-2,Names22=clubs.ToArray(),
                    Cup=league==History5.K?"Кубок Гагарина":league==History5.N?"Кубок Стэнли":
                        year==2023?"Кубок Петрова":"Кубок Чемпиона России",
                    Groups=groups.ToArray(),Table=ranks.ToArray(),Calendar=games.ToArray(),Bracket=series,
                    Champions86=winners.ToArray(),Players=Array.Empty<StatRow>()});
                clubs.Clear();groups.Clear();ranks.Clear();games.Clear();
            }
            foreach(var r in LeagueData.ReadRows("Seasons22.csv"))
            {
                int n(int column)=>int.Parse(r[column],CultureInfo.InvariantCulture);
                switch(r[0])
                {
                    case "L":
                        Finish();
                        if(year!=0 && year!=n(1)){result.Add(year,divisions.ToArray());divisions.Clear();}
                        year=n(1);league=r[2];break;
                    case "T":
                        int t=clubs.Count;
                        clubs.Add(r[1]);
                        groups.Add(new Group82{Club=t,Conference=r[2],Division=r[3],Seed=r[4]});
                        if(n(10)!=2*n(6)+n(7))throw new InvalidDataException("Очки в архиве не сходятся.");
                        ranks.Add(new RankRow{Club=t,Played=n(5),Wins=n(6),Goals=n(8),Against=n(9),Points=n(10)});
                        break;
                    case "G":
                        var date=DateTime.ParseExact(r[1],"yyyyMMdd",CultureInfo.InvariantCulture);
                        games.Add(new GameRow{Day=(date-Fixture.Start).Days,Stage=n(2),Home=n(3),Away=n(4),
                            Goals=n(5),Against=n(6),Forfeit=r[8]!="",Finish22=r[8]+r[7]});
                        break;
                    default:throw new InvalidDataException("Неизвестный тип строки архива.");
                }
            }
            Finish();result.Add(year,divisions.ToArray());
            return result;
        }
    }
}
