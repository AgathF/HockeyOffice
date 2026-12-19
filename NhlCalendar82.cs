using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // The pairings and dates here are generated from the competition matrix.
    // Never import a schedule feed (or its scores) into a career.
    internal static class NhlCalendar82
    {
        private static readonly string[] Divisions = { "Pacific", "Central", "Atlantic", "Metropolitan" };
        private static readonly string[] Labels = { "Тихоокеанский", "Центральный", "Атлантический", "Столичный" };
        private static int Group(int team) => Array.IndexOf(Divisions, NhlData82.Divisions[team - Nhl82.First]);
        internal static bool West(int team) => Group(team) < 2;
        internal static string Division(int team) => Labels[Group(team)];

        private static int[][] Pools()
        {
            var groups = Enumerable.Range(0, 4).Select(n => Nhl82.Teams.Where(t => Group(t) == n)
                .OrderBy(Registry7.Lon).ThenBy(t => t).ToArray()).ToArray();
            if (groups.Any(g => g.Length != 8)) throw new InvalidOperationException("НХЛ должна иметь четыре дивизиона по восемь клубов.");
            return groups;
        }

        private static Fixture Pair(int a, int b, bool first) =>
            new Fixture { Home = first ? a : b, Away = first ? b : a };

        // Seven rotations of a fixed pivot. Reverse the venues on each return leg.
        private static IEnumerable<Fixture> Local(int[][] groups, int round, bool reverse)
        {
            int r = round % 7;
            foreach (var group in groups)
            {
                yield return Pair(group[7], group[r], (r % 2 == 0) != reverse);
                for (int i = 1; i < 4; i++)
                    yield return Pair(group[(r + i) % 7], group[(r + 7 - i) % 7], (i % 2 == 0) != reverse);
            }
        }

        private static IEnumerable<Fixture> Cross(int[] first, int[] second, int offset, bool home)
        {
            for (int i = 0; i < 8; i++) yield return Pair(first[i], second[(i + offset) % 8], home);
        }

        internal static Fixture[] Exhibition(int year)
        {
            int first = (new DateTime(year, 9, 19) - Fixture.Start).Days;
            var groups = Pools();
            var games = new List<Fixture>(64);
            foreach (var group in groups)
            for (int side = 0; side < 2; side++)
            for (int r = 0; r < 4; r++)
            {
                // Two regional opponents, home and away, with a rest day
                // between games and no need to split a club's roster.
                for (int i = 0; i < 2; i++)
                {
                    int offset = 4 * side;
                    var f = Pair(group[offset + i], group[offset + 2 + (i + r + year) % 2], r == 0 || r == 3);
                    f.Day = first + 2 * r + side;
                    games.Add(f);
                }
            }
            return games.OrderBy(f => f.Day).ThenBy(f => f.Home).ToArray();
        }

        private static IEnumerable<Fixture[]> Rounds(int year)
        {
            var groups = Pools();
            int season = year - 2026, local = 0, conference = 0, other = 0;
            // Four quarters of seven division, six non-division and eight
            // interconference games. Four-game trips visit a single division.
            for (int quarter = 0; quarter < 4; quarter++)
            foreach (char type in "DDCCIIIIDDDCCIIIICCDD")
            {
                if (type == 'D')
                {
                    yield return Local(groups, season + local++, (quarter + season) % 2 == 1).ToArray();
                }
                else if (type == 'C')
                {
                    int offset = (conference + 2 * season) % 8;
                    int leg = conference++ / 8;
                    // The odd game alternates its city across successive seasons.
                    bool home = (offset + (leg < 2 ? leg : season)) % 2 == 0;
                    yield return Cross(groups[0], groups[1], offset, home)
                        .Concat(Cross(groups[2], groups[3], offset, !home)).ToArray();
                }
                else
                {
                    int east = 2 + (quarter + season) % 2;
                    int offset = (other + season) % 8;
                    bool home = (other++ % 8 < 4) != (quarter >= 2);
                    yield return Cross(groups[0], groups[east], offset, home)
                        .Concat(Cross(groups[1], groups[5 - east], offset, !home)).ToArray();
                }
            }
        }

        private static IEnumerable<int> Dates(int year)
        {
            var end = new DateTime(year + 1, 4, 10);
            for (var date = new DateTime(year, 9, 29); date <= end; date = date.AddDays(1))
            {
                if (date.Month == 11 && (date.Day == 20 || date.Day == 26)) continue;
                if (date.Month == 12 && date.Day >= 23 && date.Day <= 25) continue;
                if (date.Month == 2 && date.Day >= 4 && date.Day <= 7) continue;
                yield return (date - Fixture.Start).Days;
            }
        }

        private static bool ShortTrip(int a, int b) => a == b ||
            (Math.Abs(Arena.All[a].Zone - Arena.All[b].Zone) <= 1 && LeagueData.Distance(a, b) <= 1500);

        internal static Fixture[] Regular(int year)
        {
            var days = Dates(year).ToArray();
            var rounds = Rounds(year).ToArray();
            var random = new Random(year * 109 + 82);
            var history = Nhl82.Teams.ToDictionary(t => t, t => new List<Fixture>(84));
            var consecutive = Nhl82.Teams.ToDictionary(t => t, t => 0);
            // Full slates on Oct 13 and Apr 10. Divide the remaining playing
            // dates into disjoint windows of two or three dates per round.
            int Window(int r) => r <= 6 ? r * 14 / 6 : r == 84 ? days.Length : 15 + (r - 7) * (days.Length - 16) / 76;
            for (int r = 0; r < rounds.Length; r++)
            {
                int start = Window(r), end = Window(r + 1);
                int first = days[start];
                bool Back(int t) => r > 0 && history[t][r - 1].Day == first - 1;
                bool Feasible(int t, int venue) =>
                    (r < 3 || history[t][r - 3].Day <= first - 5) &&
                    (r < 2 || history[t][r - 2].Day <= first - 3) &&
                    (!Back(t) || ShortTrip(history[t][r - 1].Home, venue));
                int Load(int team) => Back(team) ? consecutive[team] : r / 8 - 1;
                var early = rounds[r].Where(f => Feasible(f.Home, f.Home) && Feasible(f.Away, f.Home))
                    .OrderBy(f => Load(f.Home) + Load(f.Away) + 6 * random.NextDouble()).ToArray();
                int count = Math.Min(early.Length, end - start == 1 ? 16 : r == 0 ? 5 :
                    end - start == 2 ? random.Next(6, 11) : random.Next(4, 7));
                foreach (var f in early.Take(count))
                {
                    f.Day = first;
                    if (Back(f.Home)) consecutive[f.Home]++;
                    if (Back(f.Away)) consecutive[f.Away]++;
                }
                var late = rounds[r].Except(early.Take(count)).OrderBy(x => random.Next()).ToArray();
                if (end - start == 1 && late.Length > 0)
                    throw new InvalidOperationException("НХЛ · Недостаточно времени на переезд к общему туру.");
                foreach (var f in late) f.Day = days[start + 1];
                if (end - start == 3)
                {
                    // The preceding window can use its last day only when
                    // both teams can travel to the next full slate overnight.
                    bool Nearby(int venue, int team) => (r != 5 && r != 82) ||
                        ShortTrip(venue, rounds[r + 1].First(g => g.Home == team || g.Away == team).Home);
                    foreach (var f in late.Where(g => Nearby(g.Home, g.Home) && Nearby(g.Home, g.Away)).Take(late.Length / 2))
                        f.Day = days[start + 2];
                }
                foreach (var f in rounds[r])
                {
                    history[f.Home].Add(f);
                    history[f.Away].Add(f);
                }
            }
            return rounds.SelectMany(r => r).OrderBy(f => f.Day).ThenBy(f => f.Home).ToArray();
        }

        // NHL tie-breaker 5 is relative to the whole tied group, not a
        // pairwise string of comparisons. Remove the first game in the city
        // with an extra home date for each odd series in the group.
        private static IEnumerable<TableRow> Resolve(TableRow[] tied, PeriodGame[] results)
        {
            if (tied.Length == 1) return tied;
            var points = tied.ToDictionary(r => r.Club, r => 0);
            var games = tied.ToDictionary(r => r.Club, r => 0);
            var pairs = results.Where(g => points.ContainsKey(g.Home) && points.ContainsKey(g.Visitors))
                .GroupBy(g => new { A = Math.Min(g.Home, g.Visitors), B = Math.Max(g.Home, g.Visitors) });
            foreach (var pair in pairs)
            {
                PeriodGame odd = null;
                if (pair.Count() % 2 == 1)
                {
                    int host = pair.Count(g => g.Home == pair.Key.A) * 2 > pair.Count() ? pair.Key.A : pair.Key.B;
                    odd = pair.Where(g => g.Home == host).OrderBy(g => g.Day).First();
                }
                foreach (var g in pair.Where(g => g != odd))
                {
                    for (int side = 0; side < 2; side++)
                    {
                        games[g.TeamAt(side)]++;
                        points[g.TeamAt(side)] += g.MatchPoints[side];
                    }
                }
            }
            return tied.OrderByDescending(r => (decimal)points[r.Club] / (2 * Math.Max(1, games[r.Club])))
                .ThenByDescending(r => r.For - r.Against).ThenByDescending(r => r.For).ThenBy(r => r.Club);
        }

        internal static TableRow[] Rank(IEnumerable<PeriodGame> season)
        {
            var games = season.Where(g => g.Stage == 1 && g.Period == 3 && g.MatchPoints != null &&
                Nhl82.Is(g.Home) && Nhl82.Is(g.Visitors)).ToArray();
            var rows = Nhl82.Teams.Select(t => new TableRow { Club = t, West = West(t) }).ToArray();
            var byId = rows.ToDictionary(r => r.Club);
            foreach (var g in games)
            for (int side = 0; side < 2; side++)
            {
                var row = byId[g.TeamAt(side)];
                row.Played++;
                row.Points += g.MatchPoints[side];
                row.For += g.Score[side];
                row.Against += g.Score[1 - side];
                if (g.Score[side] <= g.Score[1 - side]) continue;
                if (g.Shootout) row.Shootouts++;
                else if (g.OvertimeSeconds > 0) row.Overtime++;
                else row.Wins++;
            }
            return rows.GroupBy(r => new { r.Points, r.Played, r.Wins, r.Overtime, r.Shootouts })
                .OrderByDescending(g => g.Key.Points).ThenBy(g => g.Key.Played)
                .ThenByDescending(g => g.Key.Wins).ThenByDescending(g => g.Key.Overtime)
                .ThenByDescending(g => g.Key.Shootouts)
                .SelectMany(g => Resolve(g.ToArray(), games)).ToArray();
        }

        internal static int[] Seeds(TableRow[] standings)
        {
            var seeds = new List<int>(16);
            foreach (bool west in new[] { true, false })
            {
                var clubs = standings.Where(r => r.West == west).Select(r => r.Club).ToArray();
                // GroupBy preserves the order of the two division winners.
                var groups = clubs.GroupBy(Group).Select(g => g.Take(3).ToArray()).ToArray();
                var wild = clubs.Except(groups.SelectMany(g => g)).Take(2).ToArray();
                for (int i = 0; i < 2; i++)
                    seeds.AddRange(new[] { groups[i][0], wild[1 - i], groups[i][1], groups[i][2] });
            }
            return seeds.ToArray();
        }

        internal static void AddRound(List<CupSeries> bracket, TableRow[] standings, int firstDay)
        {
            int stage = bracket.Count == 0 ? 2 : bracket.Max(s => s.Stage) + 1;
            if (stage > 5) return;
            // Keep the bracket in insertion order. Do not reseed after an upset.
            int[] teams = stage == 2 ? Seeds(standings) :
                bracket.Where(s => s.Stage == stage - 1).Select(s => s.Champion()).ToArray();
            if (teams.Any(t => t < 0)) return;
            var order = standings.Select(r => r.Club).ToArray();
            for (int i = 0; i < teams.Length; i += 2)
            {
                int a = teams[i], b = teams[i + 1];
                // In the division bracket the wild card has seed 4, including
                // when it crossed over from the other division. Conference
                // finals and the Cup final use the regular-season ranking.
                bool first = stage == 2 || (stage == 3 ? bracket[i].Home == a :
                    Array.IndexOf(order, a) < Array.IndexOf(order, b));
                bracket.Add(new CupSeries { Stage = stage, Home = first ? a : b, Away = first ? b : a,
                    FirstDay = firstDay + i / 2 % 2 });
            }
        }

        internal static Fixture Next(CupSeries series)
        {
            int home = series.Venue();
            return new Fixture { Day = series.NextDay(), Home = home, Away = home == series.Home ? series.Away : series.Home };
        }
    }

    public partial class Career
    {
        // Only the playoff bracket is stateful. Rebuild regular-season and
        // exhibition schedules from their season key after loading a save.
        public List<SeasonBook> NhlCups82 = new List<SeasonBook>();
        public bool ShouldSerializeNhlCups82() => NhlCups82.Count != 0;
        private readonly Dictionary<int, Fixture[]> nhlDates82 = new Dictionary<int, Fixture[]>();
        private readonly Dictionary<int, Fixture[]> nhlCamp82 = new Dictionary<int, Fixture[]>();

        internal Fixture[] NhlSchedule82(int year)
        {
            Fixture[] dates;
            if (!nhlDates82.TryGetValue(year, out dates)) nhlDates82[year] = dates = NhlCalendar82.Regular(year);
            return dates;
        }

        internal Fixture[] NhlPreseason82(int year)
        {
            Fixture[] dates;
            if (!nhlCamp82.TryGetValue(year, out dates)) nhlCamp82[year] = dates = NhlCalendar82.Exhibition(year);
            return dates;
        }

        internal TableRow[] NhlStandings82(int year = 0) => NhlCalendar82.Rank(SeasonMatches(year == 0 ? SeasonYear : year));
        internal List<CupSeries> NhlBracket82(int year) => NhlCups82.Find(b => b.Year == year)?.Series ?? new List<CupSeries>();
        internal int NhlChampion82(int year) => NhlBracket82(year).FirstOrDefault(s => s.Stage == 5)?.Champion() ?? -1;

        internal Fixture NhlNextCup82(int team)
        {
            var series = NhlCups82.Find(b => b.Year == SeasonYear)?.Series
                .Find(s => s.Champion() < 0 && (s.Home == team || s.Away == team));
            return series == null ? null : NhlCalendar82.Next(series);
        }

        internal Fixture[] NhlToday82()
        {
            var dates = NhlSchedule82(SeasonYear);
            if (Day <= dates.Last().Day)
                return (Day < dates[0].Day ? NhlPreseason82(SeasonYear) : dates).Where(f => f.Day == Day).ToArray();
            return NhlBracket82(SeasonYear).Where(s => s.Champion() < 0 && s.NextDay() == Day)
                .Select(NhlCalendar82.Next).ToArray();
        }

        internal int NhlStage82(Fixture f)
        {
            var dates = NhlSchedule82(SeasonYear);
            if (f.Day < dates[0].Day) return 0;
            if (f.Day <= dates.Last().Day) return 1;
            var series = NhlBracket82(SeasonYear).LastOrDefault(s => s.FirstDay <= f.Day &&
                (s.Home == f.Home && s.Away == f.Away || s.Home == f.Away && s.Away == f.Home));
            return series?.Stage ?? 1;
        }

        internal void AdvanceNhlCup82()
        {
            int end = NhlSchedule82(SeasonYear).Last().Day;
            if (Day < end) return;
            var book = NhlCups82.Find(b => b.Year == SeasonYear);
            if (book == null)
            {
                book = new SeasonBook { Year = SeasonYear };
                NhlCalendar82.AddRound(book.Series, NhlStandings82(), Day + 3);
                NhlCups82.Add(book);
                Log("НХЛ · Сформированы восемь пар первого раунда Кубка Стэнли.");
                return;
            }
            var bracket = book.Series;
            int stage = bracket.Max(s => s.Stage);
            foreach (var s in bracket.Where(s => s.Stage == stage && s.Champion() < 0 && s.NextDay() == Day))
            {
                var f = NhlCalendar82.Next(s);
                var game = MatchesOn(Day).FirstOrDefault(g => g.Stage == stage && g.Period == 3 &&
                    g.Home == f.Home && g.Visitors == f.Away);
                if (game == null || game.Score[0] == game.Score[1])
                {
                    // No winner in a double forfeit. Reschedule instead of
                    // assigning a fictitious victory to the visiting team.
                    s.FirstDay++;
                    continue;
                }
                s.Winners.Add(game.Score[0] > game.Score[1] ? f.Home : f.Away);
                if (s.Champion() < 0) continue;
                Log("НХЛ · " + (stage == 5 ? "Кубок Стэнли выиграл клуб «" : "Победитель серии «") +
                    Hockey.Clubs[s.Champion()] + "» · 4:" + (s.Winners.Count - 4));
                if (stage == 5) CloseNhlStats82();
            }
            if (stage < 5 && bracket.Where(s => s.Stage == stage).All(s => s.Champion() >= 0))
                NhlCalendar82.AddRound(bracket, NhlStandings82(), Day + 3);
        }
    }
}
