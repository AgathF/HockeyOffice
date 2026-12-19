using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Checks use synthetic score lines and pre-populated series, never a season simulation.
    public static class NhlCalendar82Checks
    {
        private static void Check(bool test, string message)
        {
            if (!test) throw new InvalidOperationException("G8.2 calendar · " + message);
        }

        private static void Matrix()
        {
            var pre = NhlCalendar82.Exhibition(2026);
            var reg = NhlCalendar82.Regular(2026);
            Check(pre.Length == 64 && reg.Length == 1344, "number of games");
            Check(pre.First().Day == 49 && pre.Last().Day == 56 && reg.First().Day == 59 &&
                Fixture.Start.AddDays(reg.Last().Day) == new DateTime(2027, 4, 10), "calendar range");
            var dates = reg.GroupBy(g => g.Day).ToArray();
            Check(dates.Length == 185 && dates.Count(d => d.Count() == 16) == 2, "playing dates");
            Check(dates.All(g => {
                var date = Fixture.Start.AddDays(g.Key);
                return !(date.Month == 11 && (date.Day == 20 || date.Day == 26)) &&
                    !(date.Month == 12 && date.Day >= 23 && date.Day <= 25) &&
                    !(date.Month == 2 && date.Day >= 4 && date.Day <= 7);
            }), "blackout dates");
            foreach (int team in Nhl82.Teams)
            {
                var camp = pre.Where(f => f.Home == team || f.Away == team).ToArray();
                Check(camp.Length == 4 && camp.Count(f => f.Home == team) == 2, "camp");
                var games = reg.Where(f => f.Home == team || f.Away == team).ToArray();
                Check(games.Length == 84 && games.Count(f => f.Home == team) == 42 &&
                    games.Count(f => f.Day < reg[0].Day + 30) >= 12, "home and away balance");
                var opponents = games.GroupBy(f => f.Home == team ? f.Away : f.Home).ToArray();
                Check(opponents.Length == 31 && opponents.All(g => g.Key != team), "every opponent");
                foreach (var g in opponents)
                {
                    int expected = NhlCalendar82.Division(team) == NhlCalendar82.Division(g.Key) ? 4 :
                        NhlCalendar82.West(g.Key) == NhlCalendar82.West(team) ? 3 : 2;
                    Check(g.Count() == expected && Math.Abs(2 * g.Count(f => f.Home == team) - expected) <= 1,
                        "4 / 3 / 2 matrix");
                }
                int back = 0;
                for (int i = 1; i < games.Length; i++)
                {
                    Check(games[i].Day > games[i - 1].Day, "no double booking");
                    if (i >= 2) Check(games[i].Day >= games[i - 2].Day + 3, "three games in three nights");
                    if (i >= 3) Check(games[i].Day >= games[i - 3].Day + 5, "four games in five nights");
                    if (games[i].Day != games[i - 1].Day + 1) continue;
                    back++;
                    int a = games[i].Home, b = games[i - 1].Home;
                    Check(Math.Abs(Arena.All[a].Zone - Arena.All[b].Zone) <= 1 && LeagueData.Distance(a, b) <= 1500,
                        "travel on consecutive dates");
                }
                Check(back > 0, "back-to-back games");
            }
            Check(reg.Select(f => new { f.Day, f.Home, f.Away }).SequenceEqual(
                NhlCalendar82.Regular(2026).Select(f => new { f.Day, f.Home, f.Away })), "reproducible schedule");
            var next = NhlCalendar82.Regular(2027);
            Check(next.Length == 1344 && next[0].Day == 424, "second season");
            foreach (var odd in reg.GroupBy(f => new { A = Math.Min(f.Home, f.Away), B = Math.Max(f.Home, f.Away) })
                .Where(g => g.Count() == 3))
                Check(odd.Count(f => f.Home == odd.Key.A) + next.Count(f => f.Home == odd.Key.A && f.Away == odd.Key.B) == 3,
                    "the odd venue must alternate");
        }

        private static PeriodGame Result(int day, int home, int away, int a, int b, int tie = 0) =>
            new PeriodGame { Home = home, Away = away, Day = day, Period = 3, Stage = 1, Score = new[] { a, b },
                MatchPoints = new[] { a > b ? 2 : tie == 0 ? 0 : 1, b > a ? 2 : tie == 0 ? 0 : 1 },
                Shootout = tie == 2, OvertimeSeconds = tie == 2 ? 300 : tie == 1 ? 17 : 0 };

        private static void Table()
        {
            int a = Nhl82.First, b = a + 1, c = b + 1, d = c + 1;
            var rows = NhlCalendar82.Rank(new[] {
                Result(1, a, b, 9, 0), Result(2, b, a, 3, 0), Result(3, a, b, 1, 3),
                Result(4, a, c, 1, 0), Result(4, b, d, 0, 1), Result(1, 0, 1, 5, 0)
            });
            Check(rows[0].Club == b && rows[1].Club == a && rows[0].Points == 4 &&
                rows[1].Played == 4 && rows[1].For == 11, "odd home game excluded only for tie-break");
            rows = NhlCalendar82.Rank(new[] {
                Result(1, a, b, 4, 3, 1), Result(2, b, c, 1, 0, 2), Result(3, c, a, 2, 1)
            });
            Check(rows[0].Club == c && rows[0].Wins == 1 && rows[1].Club == b && rows[1].Points == 3 && rows[1].Shootouts == 1 &&
                rows.Single(x => x.Club == a).Overtime == 1 &&
                rows.Sum(x => x.Points) == 8, "2–1 overtime and shootout, 2–0 regulation");
        }

        private static void Cup()
        {
            var standings = Nhl82.Teams.OrderByDescending(NhlCalendar82.West)
                .ThenBy(NhlCalendar82.Division, StringComparer.Ordinal).ThenBy(t => t)
                .Select(t => new TableRow { Club = t, West = NhlCalendar82.West(t) }).ToArray();
            int[] seeds = NhlCalendar82.Seeds(standings);
            Check(seeds.Distinct().Count() == 16 && seeds[0] == standings[0].Club && seeds[1] == standings[4].Club &&
                seeds[4] == standings[8].Club && seeds[5] == standings[3].Club, "five qualifiers from one division");
            var series = new List<CupSeries>();
            NhlCalendar82.AddRound(series, standings, 255);
            Check(series.Count == 8 && series[0].Home == seeds[0] && series[0].Away == seeds[1], "round of 16");
            var upset = series[0];
            for (int i = 0; i < 7; i++)
            {
                var f = NhlCalendar82.Next(upset);
                Check(f.Day == 255 + 2 * i && f.Home == ("HHAAHAH"[i] == 'H' ? seeds[0] : seeds[1]),
                    "playoff home ice 2–2–1–1–1");
                upset.Winners.Add(i % 2 == 0 ? upset.Away : upset.Home);
            }
            for (int stage = 2; stage <= 5; stage++)
            {
                foreach (var s in series.Where(s => s.Stage == stage && s.Champion() < 0))
                    s.Winners.AddRange(Enumerable.Repeat(s.Home, 4));
                NhlCalendar82.AddRound(series, standings, 255 + 16 * (stage - 1));
                if (stage == 2) Check(series[8].Away == seeds[1] && series[8].Home == seeds[2],
                    "no reseeding after upset");
            }
            Check(series.Count == 15 && series.Last().Stage == 5 && series.Last().Champion() >= 0 &&
                NhlCalendar82.West(series.Last().Home) != NhlCalendar82.West(series.Last().Away), "Stanley Cup final");
        }

        public static void Run()
        {
            Matrix();
            Table();
            Cup();
            Console.WriteLine("G8.2 · NHL matrix, dates, standings, tie-breaks and prepared Stanley Cup bracket passed");
        }
    }
}
