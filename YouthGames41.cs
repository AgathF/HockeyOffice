using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Store final results, cumulative player totals and the compact public box score.
    // Stage: 0 regular, 1 play-in, 2 round of 16, 3 quarter, 4 semi, 5 final.
    [XmlType("JGame")]
    public sealed class JuniorGame41
    {
        [XmlAttribute] public int Year, Day, Stage, Home, Away, A, B;
        [XmlAttribute] public int Extra; // 0 regulation, 1 overtime, 2 shootout
        internal Box21 Box=new Box21();
        public string Sheet82 { get => Box.Legacy; set => Box=new Box21(value); }
        // The match sheet also lists unused substitutes. They never enter Sheet82.
        [XmlAttribute] public string BenchHome9,BenchAway9;
        [XmlAttribute,System.ComponentModel.DefaultValue(0)] public int Missing9;
        internal int Winner { get { return A > B ? Home : Away; } }
    }

    [XmlType("JStat")]
    public sealed class JuniorStat41
    {
        [XmlAttribute] public string Id, Name;
        [XmlAttribute] public int Year, Team, Stage, Games, Goals, Assists, Minutes, Shots, Against;
        [XmlAttribute] public string Position;
        public GoalieLog5 Decisions5;
        [XmlAttribute] public int OnAgainst9,TeamAgainst9,TeamGoals9,Observed9,Recent9;
    }

    public partial class Career
    {
        [XmlArrayItem("J")] public List<JuniorGame41> JuniorGames41 = new List<JuniorGame41>();
        [XmlArrayItem("S")] public List<JuniorStat41> JuniorStats41 = new List<JuniorStat41>();
        public int JuniorProcessed41 = -1;

        private static class JuniorData41
        {
            internal static readonly Dictionary<int,string[]> Clubs =
                LeagueData.ReadRows("YouthClubs.csv").ToDictionary(r => int.Parse(r[0]));
            internal static readonly ILookup<int,int[]> Calendar =
                LeagueData.ReadRows("YouthCalendar.csv").Select(r => r.Select(s => int.Parse(s)).ToArray()).ToLookup(r => r[0]);
            internal static readonly string[] Stages = { "Регулярный чемпионат", "Плей-ин", "1/8 финала", "1/4 финала", "Полуфинал", "Финал" };
            // Month/day from the 2026/27 MHL calendar. Extra dates are used only
            // if the series has not yet been decided.
            internal static readonly int[][][] Dates = {
                null,
                new[] {new[] {325,328,329}, new[] {326,329,330}},
                new[] {new[] {402,403,406,407,409}, new[] {403,404,407,408,410}},
                new[] {new[] {413,414,417,418,421}, new[] {414,415,418,419,422}},
                new[] {new[] {425,427,429,501,503,505,507}, new[] {426,428,430,502,504,506,508}},
                new[] {new[] {512,514,516,518,520,522,524}}
            };
        }

        // Recreated on load. Keys include the team to keep mid-season moves separate.
        private int juniorCacheYear41;
        private Dictionary<string,JuniorStat41> juniorCache41;
        private JuniorStat41 JuniorRecord41(Player p, int team, int stage)
        {
            if (juniorCache41 == null || juniorCacheYear41 != SeasonYear)
            {
                juniorCacheYear41 = SeasonYear;
                juniorCache41 = JuniorStats41.Where(s => s.Year == SeasonYear)
                    .ToDictionary(s => s.Id + "/" + s.Team + "/" + s.Stage);
            }
            stage = Math.Min(2,stage);
            string key = p.Id + "/" + team + "/" + stage;
            JuniorStat41 stat;
            if (!juniorCache41.TryGetValue(key,out stat))
            {
                stat = new JuniorStat41 { Year=SeasonYear, Team=team, Id=p.Id, Name=p.Name, Position=p.Position, Stage=stage };
                JuniorStats41.Add(stat);
                juniorCache41.Add(key,stat);
            }
            return stat;
        }

        private sealed class JuniorShift41
        {
            internal Player Player;
            internal bool Defence, Goalie;
            internal int Minutes;
            internal double Quality;
            internal JuniorStat41 Stat;
            internal int PriorGoals82,PriorAssists82,PriorShots82,PriorAgainst82;
        }

        private List<JuniorShift41> JuniorRoster41(IEnumerable<Player> available, Random rnd)
        {
            var roster=new List<JuniorShift41>(21);
            int senior=0;
            bool Add(Player p,bool bench=false)
            {
                if(p.AgeIn(SeasonYear)==20 && senior>=5)return false;
                if(p.AgeIn(SeasonYear)==20)senior++;
                roster.Add(new JuniorShift41{Player=p,Goalie=Keeper42(p),Defence=p.Position=="Защитник",
                    Quality=p.Overall*p.Efficiency(),Minutes=bench?-1:0});
                return true;
            }
            var ordered=available.Where(ReadyMhl9).GroupBy(p=>p.Id).Select(x=>x.First())
                .OrderByDescending(p=>MarketRating36(p.Team,p)+YouthTrust9(p)+rnd.NextDouble()*7
                    -p.Fatigue*.13-(Keeper42(p) && p.LastFarmGame>=0 && p.LastFarmGame>=Day-2?10:0)).ToList();
            foreach(var p in ordered.Where(Keeper42))
            {
                Add(p,roster.Count!=0);
                if(roster.Count==2)break;
            }
            if(roster.Count<2)return null;
            foreach(string role in new[]{"Защитник","Нападающий"})
            {
                int n=RoleSlots(role);
                foreach(var p in ordered.Where(x=>x.Position==role))
                    if(Add(p) && --n==0)break;
            }
            foreach(var p in ordered.Where(x=>!Keeper42(x) && roster.All(s=>s.Player!=x)))
            {
                if(roster.Count>=20)break;
                Add(p);
            }
            if(roster.Count<15)return null;
            // Keep a third keeper on the sheet when eligible, without a fictitious appearance.
            var extra=ordered.FirstOrDefault(x=>Keeper42(x) && roster.All(s=>s.Player!=x));
            if(extra!=null)Add(extra,true);
            roster[0].Minutes=60;
            var ice=roster.Where(s=>!s.Goalie).OrderByDescending(s=>s.Defence).ToArray();
            int split=Math.Min(6,Math.Max(4,ice.Length/3));
            int[] d={23,23,20,20,17,17}, f={19,19,19,16,16,16,14,14,14,11,11,11};
            for(int i=0;i<120;i++)ice[i%split].Minutes++;
            for(int i=0;i<180;i++)ice[split+i%(ice.Length-split)].Minutes++;
            if(split==6)for(int i=0;i<6;i++)ice[i].Minutes=d[i];
            if(ice.Length-split==12)for(int i=0;i<12;i++)ice[split+i].Minutes=f[i];
            foreach(var bench in roster.Where(s=>s.Minutes<0))bench.Minutes=0;
            return roster;
        }

        private static double JuniorStrength41(List<JuniorShift41> roster)
        {
            return roster.Sum(s => s.Quality * s.Minutes * (s.Goalie ? 1.65 : 1)) / 399.0;
        }

        private static JuniorShift41 JuniorPick41(List<JuniorShift41> ice, Random rnd, JuniorShift41 first, JuniorShift41 second)
        {
            // Weighted sampling without replacement. A defender is relatively
            // more likely to assist than to finish.
            JuniorShift41 pick = null;
            double total = 0;
            foreach (var s in ice)
            {
                if (s.Goalie || s==first || s==second) continue;
                double weight = s.Minutes * Math.Max(0.35,1+(s.Quality-60)*0.043)
                    * (s.Defence ? first==null ? 0.30 : 0.78 : 1);
                total += weight;
                if (rnd.NextDouble()*total < weight) pick=s;
            }
            return pick;
        }

        private void JuniorBox41(List<JuniorShift41> roster, int team, int stage, int goals, int allowed,
            int overtime, Random rnd, double opposition)
        {
            // Three-on-three before a shootout. Playoff overtime uses five skaters.
            var field=roster.Where(s=>!s.Goalie).ToArray();
            for(int i=0;i<overtime;i++)
            {
                roster[0].Minutes++;
                for(int j=0;j<(stage>=2?5:3);j++)field[(i*5+j)%field.Length].Minutes++;
            }
            foreach (var shift in roster)
            {
                var p = shift.Player;
                if(shift.Minutes==0)continue;
                JuniorStat41 stat = shift.Stat = JuniorRecord41(p,team,stage);
                shift.PriorGoals82=stat.Goals;shift.PriorAssists82=stat.Assists;
                shift.PriorShots82=stat.Shots;shift.PriorAgainst82=stat.Against;
                stat.Games++;
                stat.Observed9++;
                stat.TeamGoals9+=goals;
                stat.TeamAgainst9+=allowed;
                stat.Minutes += shift.Minutes;
                if(shift.Goalie)
                {
                    GoalieLog5.Record(ref stat.Decisions5,JuniorGames41.Last().Winner==team,allowed);
                    stat.Against += allowed;
                    stat.Shots += allowed + rnd.Next(20,35) + overtime/2;
                }
                p.LastFarmGame=Day;
                LoadAndLearn33(p,shift.Minutes,League33.Mhl,opposition);
            }
            // Sample the defending unit for each actual conceded goal. No
            // blocked shots, penalties, plus-minus or individual shots inferred.
            for(int goal=0;goal<allowed;goal++)
            {
                int count=stage<2 && goal==allowed-1 && allowed>goals && overtime>0?3:5;
                foreach(var s in field.OrderBy(x=>-Math.Log(1-rnd.NextDouble())*
                    Math.Max(.55,1+.012*(x.Quality-60))/x.Minutes).Take(count))s.Stat.OnAgainst9++;
            }
            for(int goal=0;goal<goals;goal++)
            {
                var scorer=JuniorPick41(roster,rnd,null,null);
                if(scorer.Stat!=null) scorer.Stat.Goals++;
                if(rnd.NextDouble()>=0.88) continue;
                var first=JuniorPick41(roster,rnd,scorer,null);
                if(first.Stat!=null) first.Stat.Assists++;
                if(rnd.NextDouble()>=0.60) continue;
                var second=JuniorPick41(roster,rnd,scorer,first);
                if(second.Stat!=null) second.Stat.Assists++;
            }
            foreach(var shift in roster.Where(x=>x.Minutes>0))FormMhl9(shift);
        }

        private void JuniorMatch41(ILookup<int,Player> squads, int home, int away, int stage)
        {
            var rnd = new Random(unchecked(BargainingSeed + Day*16979 + home*631 + away*3701 + stage*10501));
            var h=JuniorRoster41(squads[1000+home],rnd);
            var a=JuniorRoster41(squads[1000+away],rnd);
            if(h==null || a==null)
            {
                int missing=(h==null?1:0)+(a==null?2:0);
                bool host=h!=null || missing==3 && home<away;
                JuniorGames41.Add(new JuniorGame41{Year=SeasonYear,Day=Day,Stage=stage,Home=home,Away=away,
                    A=host?1:0,B=host?0:1,Missing9=missing});
                return;
            }
            string Bench(List<JuniorShift41> side)=>string.Join("|",side.Where(s=>s.Minutes==0).Select(s=>s.Player.Id));
            double diff = Math.Min(0.42,Math.Max(-0.42,0.048*(JuniorStrength41(h)-JuniorStrength41(a))));
            double pace = stage>=2 ? 0.94 : 1;
            int x=GoalsVhl(rnd,pace*2.99*Math.Exp(diff));
            int y=GoalsVhl(rnd,pace*2.73*Math.Exp(-diff));
            int extra=0, minutes=0;
            if(x==y)
            {
                int limit = stage==0 ? 5 : 10;
                minutes=1+(int)(-Math.Log(1-rnd.NextDouble())*(stage>=2 ? 11 : 6));
                extra=stage<2 && minutes>limit ? 2 : 1;
                if(extra==2) minutes=limit;
                if(rnd.NextDouble() < 0.52+diff*(extra==2 ? 0.10 : 0.34)) x++; else y++;
            }
            JuniorGames41.Add(new JuniorGame41 { Year=SeasonYear, Day=Day, Stage=stage, Home=home, Away=away, A=x, B=y, Extra=extra, BenchHome9=Bench(h), BenchAway9=Bench(a) });
            // The shootout decider is in the result only, never a goal or a save on the player card.
            if(extra==2) { if(x>y) x--; else y--; }
            JuniorBox41(h,home,stage,x,y,minutes,rnd,JuniorStrength41(a));
            JuniorBox41(a,away,stage,y,x,minutes,rnd,JuniorStrength41(h));
            JuniorGames41.Last().Box=Box21.Create(JuniorNames21,JuniorSheet82(h,0).Concat(JuniorSheet82(a,1)));
            foreach (var p in squads[1000+home].Concat(squads[1000+away]))
                if(p.LastFarmGame!=Day && p.AssignedDay<=Day) Development33.Opportunity(p,SeasonYear,Day,0);
        }

        private sealed class JuniorStanding41
        {
            internal int Id, Points, Played, RW, OTW, SOW, For, Against, Lot, Seed;
            internal bool Gold, East;
            internal void Record(int a,int b,int extra)
            {
                Played++;
                For+=a;
                Against+=b;
                if(a>b)
                {
                    Points+=2;
                    if(extra==0) RW++; else if(extra==1) OTW++; else SOW++;
                }
                else if(extra!=0) Points++;
            }
        }

        // Article 18. The final lot is stable after saving and reopening a career.
        private List<JuniorStanding41> JuniorStandings41(int year, IEnumerable<JuniorGame41> games)
        {
            var rows=JuniorData41.Clubs.ToDictionary(k=>k.Key,k=>new JuniorStanding41 {
                Id=k.Key, Gold=k.Value[4]=="Золотой", East=k.Value[3]=="Восток",
                Lot=new Random(unchecked(BargainingSeed+year*1009+k.Key*6719)).Next()
            });
            foreach(var game in games.Where(g=>g.Stage==0))
            {
                rows[game.Home].Record(game.A,game.B,game.Extra);
                rows[game.Away].Record(game.B,game.A,game.Extra);
            }
            return rows.Values.OrderByDescending(r=>r.Points).ThenByDescending(r=>r.RW)
                .ThenByDescending(r=>r.OTW).ThenByDescending(r=>r.SOW)
                .ThenByDescending(r=>r.For-r.Against).ThenByDescending(r=>r.For).ThenBy(r=>r.Lot).ToList();
        }

        private static int JuniorTarget41(int stage)
        {
            return stage==1 ? 2 : stage<4 ? 3 : 4;
        }

        private static HashSet<int> JuniorWinners41(IEnumerable<JuniorGame41> games, int stage)
        {
            return new HashSet<int>(games.Where(g=>g.Stage==stage).GroupBy(g=>g.Winner)
                .Where(series=>series.Count()>=JuniorTarget41(stage)).Select(series=>series.Key));
        }

        private void JuniorSeries41(ILookup<int,Player> squads, List<JuniorGame41> games,
            int stage, int gameNo, int hi, int lo)
        {
            if(gameNo<1) return;
            var played=games.Where(g=>g.Stage==stage && (g.Home==hi || g.Away==hi)).ToList();
            int target=JuniorTarget41(stage);
            if(played.Count!=gameNo-1 || played.Count(g=>g.Winner==hi)>=target || played.Count(g=>g.Winner==lo)>=target) return;
            bool highHome = stage==1 ? gameNo!=1 : gameNo<=2 || gameNo==5 || gameNo==7;
            JuniorMatch41(squads,highHome ? hi : lo,highHome ? lo : hi,stage);
        }

        // Articles 25–27. Rebuild the bracket from recorded winners so a saved
        // game needs neither a second copy of the bracket nor a hidden RNG state.
        private void JuniorPlayoffs41(ILookup<int,Player> squads, int md, int stage)
        {
            var games=JuniorGames41.Where(g=>g.Year==SeasonYear).ToList();
            // A partial season imported from an older version has no reliable seeds.
            if(games.Count(g=>g.Stage==0)!=918) return;
            var rows=JuniorStandings41(SeasonYear,games);
            var playIn=JuniorWinners41(games,1);
            var advanced=JuniorWinners41(games,stage-1);
            var brackets=new List<JuniorStanding41>[2];
            int[][] schedule=JuniorData41.Dates[stage];
            for(int side=0;side<2;side++)
            {
                var conf=rows.Where(r=>r.East==(side==1));
                var gold=conf.Where(r=>r.Gold).ToList();
                var silver=conf.Where(r=>!r.Gold).ToList();
                if(stage==1)
                {
                    int number=Array.IndexOf(schedule[side],md)+1;
                    for(int i=0;i<3;i++) JuniorSeries41(squads,games,stage,number,gold[5+i].Id,silver[2-i].Id);
                    continue;
                }
                var teams=gold.Take(5).Concat(gold.Concat(silver).Where(r=>playIn.Contains(r.Id))).ToList();
                if(teams.Count!=8) return;
                for(int i=0;i<teams.Count;i++) teams[i].Seed=i+1;
                if(stage>=3) teams=teams.Where(r=>advanced.Contains(r.Id)).ToList();
                if(stage==2 || stage==3)
                {
                    if(teams.Count!=(stage==2 ? 8 : 4)) return;
                    int number=Array.IndexOf(schedule[side],md)+1;
                    for(int i=0;i<teams.Count/2;i++) JuniorSeries41(squads,games,stage,number,teams[i].Id,teams[teams.Count-i-1].Id);
                }
                brackets[side]=teams;
            }
            if(stage<4) return;
            var remaining=rows.Where(r=>advanced.Contains(r.Id)).OrderBy(r=>r.Seed).ToList();
            if(stage==4 && brackets[0].Count==2 && brackets[1].Count==2)
            {
                for(int side=0;side<2;side++)
                {
                    var pair=remaining.Where(r=>r==brackets[side][0] || r==brackets[1-side][1]).ToList();
                    JuniorSeries41(squads,games,stage,Array.IndexOf(schedule[side],md)+1,pair[0].Id,pair[1].Id);
                }
            }
            if(stage==5 && remaining.Count==2)
                JuniorSeries41(squads,games,stage,Array.IndexOf(schedule[0],md)+1,remaining[0].Id,remaining[1].Id);
        }

        internal void YouthDay41()
        {
            if(Day<YouthStartDay41 || Day<=JuniorProcessed41 || Youth41==null || Youth41.Count==0) return;
            JuniorProcessed41=Day;
            MonthSchools9();
            // The opening import can have just one registered keeper. Select
            // from the ordinary academy pool once, never from fictitious shifts.
            if(Date.Month==8 && Day<=Math.Max(YouthStartDay41,August(SeasonYear))+1)
            {
                int size=Youth41.Count;
                foreach(var group in Youth41.GroupBy(x=>x.JuniorClub41).ToArray())
                {
                    if(group.Count(x=>Keeper42(x) && YouthAllowed9(x))>=2)continue;
                    AcademyIntake9(group.Key,"Игорь Павел Олег Максим Семён Виктор".Split(' '),
                        "Чернов Белкин Елисеев Жуков Ручьёв Пахомов Зыков Уваров Иванов Черкасов".Split(' '));
                }
                if(size!=Youth41.Count)RegisterYouth9();
            }
            YouthSchedule9();
            YouthTraining9();
            YouthReview9();
        }

        void YouthSchedule9()
        {
            int day=Day-August(SeasonYear);
            var date=new DateTime(SeasonYear,8,1).AddDays(day);
            // Copy 2026/27 by calendar date, leaving February 29 open.
            if(date.Month==2 && date.Day==29) return;
            if(date.Year>SeasonYear && date.Month>2 && DateTime.IsLeapYear(date.Year)) day--;
            if(JuniorData41.Calendar.Contains(day))
            {
                var squads=Youth41.ToLookup(p=>p.AffiliateId);
                foreach(var match in JuniorData41.Calendar[day]) JuniorMatch41(squads,match[1],match[2],0);
                return;
            }
            if(date.Month<3 || date.Month>5) return;
            int md=date.Month*100+date.Day;
            for(int stage=1;stage<=5;stage++)
                if(JuniorData41.Dates[stage].Any(s=>Array.IndexOf(s,md)>=0))
                {
                    JuniorPlayoffs41(Youth41.ToLookup(p=>p.AffiliateId),md,stage);
                    return;
                }
        }

        internal static string[][] JuniorClubs41()
        {
            return JuniorData41.Clubs.OrderBy(pair=>pair.Key).Select(pair=>pair.Value).ToArray();
        }

        internal static string JuniorPhase41(int stage)
        {
            return JuniorData41.Stages[stage];
        }

        // Upcoming fixtures are projections and are never written to the save.
        internal IEnumerable<JuniorGame41> JuniorCalendar41(int year, int team)
        {
            foreach(var match in JuniorGames41.Where(g=>g.Year==year && (g.Home==team || g.Away==team)))
                yield return match;
            if(year!=SeasonYear) yield break;
            foreach(var day in JuniorData41.Calendar)
            {
                int when=August(year)+day.Key+(DateTime.IsLeapYear(year+1) && day.Key>=212 ? 1 : 0);
                if(when<YouthStartDay41 || when<Day || when<=JuniorProcessed41) continue;
                foreach(var fixture in day.Where(row=>row[1]==team || row[2]==team))
                    yield return new JuniorGame41 { Year=year, Day=when, Home=fixture[1], Away=fixture[2], A=-1, B=-1 };
            }
        }

        internal string JuniorTable41(int year)
        {
            var games=JuniorGames41.Where(g=>g.Year==year).ToList();
            int total=games.Count(g=>g.Stage==0);
            var rows=JuniorStandings41(year,games);
            var sb=new StringBuilder();
            sb.AppendLine("МХЛ  ·  "+SeasonName(year)+"  ·  "+total+" из 918 матчей регулярного чемпионата");
            if(YouthStartDay41>=August(year+1)) return sb.AppendLine("В этом сезоне статистика МХЛ ещё не велась.").ToString();
            if(YouthStartDay41>August(year)+36)
                sb.AppendLine("Неполный сезон. Учтены только игры после подключения МХЛ. Плей-офф доступен со следующего сезона.");
            else
                sb.AppendLine("В плей-офф проходят 5 лучших из Золотого. Места 6–8 играют с тройкой Серебряного в плей-ин.");
            var champions=JuniorWinners41(games,5);
            if(champions.Count==1) sb.AppendLine("Обладатель Кубка Харламова — "+JuniorData41.Clubs[champions.First()][1]);
            for(int i=0;i<4;i++)
            {
                bool east=i>=2, gold=i%2==0;
                sb.AppendLine().AppendLine((east ? "ВОСТОК" : "ЗАПАД")+"  ·  "+(gold ? "Золотой" : "Серебряный")+" дивизион");
                sb.AppendLine(" №  Клуб                      И   В   Шайбы       О");
                int rank=0;
                foreach(var r in rows.Where(r=>r.Gold==gold && r.East==east))
                {
                    string club=JuniorData41.Clubs[r.Id][1];
                    sb.AppendFormat("{0,2}  {1,-24} {2,2}  {3,2}   {4,3}–{5,-3}   {6,3}",++rank,club,r.Played,r.RW+r.OTW+r.SOW,r.For,r.Against,r.Points).AppendLine();
                }
            }
            foreach(var stage in games.Where(g=>g.Stage>0).GroupBy(g=>g.Stage).OrderBy(g=>g.Key))
            {
                sb.AppendLine().AppendLine(JuniorData41.Stages[stage.Key]+"  ·  до "+JuniorTarget41(stage.Key)+" побед");
                foreach(var pair in stage.GroupBy(g=>Math.Min(g.Home,g.Away)))
                {
                    int a=pair.First().Home, b=pair.First().Away;
                    sb.AppendLine(JuniorData41.Clubs[a][1]+" — "+JuniorData41.Clubs[b][1]+"   "+pair.Count(g=>g.Winner==a)+":"+pair.Count(g=>g.Winner==b));
                }
            }
            foreach(var stage in JuniorStats41.Where(s=>s.Year==year && s.Shots==0).GroupBy(s=>s.Stage).OrderBy(s=>s.Key))
            {
                sb.AppendLine().AppendLine("Лучшие бомбардиры  ·  "+(stage.Key==2 ? "Плей-офф" : JuniorData41.Stages[stage.Key]));
                foreach(var player in stage.GroupBy(s=>s.Id).OrderByDescending(l=>l.Sum(s=>s.Goals+s.Assists)).ThenByDescending(l=>l.Sum(s=>s.Goals)).Take(5))
                {
                    int goals=player.Sum(s=>s.Goals), assists=player.Sum(s=>s.Assists);
                    sb.AppendLine(player.First().Name+"  ·  "+JuniorData41.Clubs[player.Last().Team][1]+"  ·  "+(goals+assists)+" ("+goals+"+"+assists+")");
                }
            }
            return sb.ToString();
        }

        internal string JuniorLine41(Player p, int year)
        {
            var lines=new List<string>();
            foreach(var stage in JuniorStats41.Where(s=>s.Year==year && s.Id==p.Id).GroupBy(s=>s.Stage).OrderBy(s=>s.Key))
            {
                int games=stage.Sum(s=>s.Games), goals=stage.Sum(s=>s.Goals), assists=stage.Sum(s=>s.Assists);
                int shots=stage.Sum(s=>s.Shots), allowed=stage.Sum(s=>s.Against);
                string stats=shots>0 ? (100.0*(shots-allowed)/shots).ToString("F1")+"% ОБ  ·  пропущено "+allowed :
                    (goals+assists)+" очк. ("+goals+"+"+assists+")";
                string phase=stage.Key==0 ? "Рег." : stage.Key==1 ? "Плей-ин" : "Плей-офф";
                if(shots==0 && stage.Any(s=>s.Observed9>0))
                    stats+=" · на льду при "+stage.Sum(s=>s.OnAgainst9)+" пропущенных за "+stage.Sum(s=>s.Observed9)+" игр.";
                lines.Add(phase+"  "+games+" игр.  ·  "+stats+"  ·  "+stage.Sum(s=>s.Minutes)+" мин");
            }
            return lines.Count==0 ? "Нет игр" : string.Join("   /   ",lines);
        }
    }
}
