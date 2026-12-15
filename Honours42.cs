using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // One signal per player and season. Old slots have cup years and a single
        // honour year, while new slots retain the actual award and minutes played.
        internal double HonourImpact42(Player player, int[] cupYears, int currentGames)
        {
            var cups = new HashSet<int>(cupYears.Select(year => year - 1));
            double impact = 0;
            bool legacy = player.LastHonour41 > 0;
            foreach (var season in Seasons5.Where(s => s.League == History5.K && s.Year >= SeasonYear - 7))
            {
                var codes = Achievements5(player.Id, season.Year);
                if (season.Year == player.LastHonour41) legacy = false;
                if (codes.Length == 0) continue;
                double best = 0;
                foreach (string code in codes)
                {
                    if (code == "cup-player") continue;
                    double weight = code == "mvp" || code == "playoff" ? .105 :
                        code == "star" ? .041 : code == "assists" || code == "cup-points" ? .048 : .069;
                    best = Math.Max(best, weight);
                }
                // A scoring title and MVP often describe the same performance.
                double merit = best;
                if (codes.Contains("star") && best > .041) merit += .009;
                if (codes.Contains("cup-player"))
                {
                    cups.Remove(season.Year);
                    var prize = season.Prizes.First(x => x.Id == player.Id && x.Code == "cup-player");
                    int games = prize.Games;
                    if (games == 0) int.TryParse((prize.Result ?? "").Split(' ')[0], out games);
                    double workload = prize.Seconds > 0
                        ? prize.Seconds / (player.Position == "Вратарь" ? 54000.0 : 16000.0)
                        : games / 16.0;
                    merit += .012 + .073 * Math.Min(1, workload);
                }
                impact += merit * Math.Pow(.55, Math.Max(0, SeasonYear - season.Year));
            }
            foreach (int year in cups)
                impact += year == SeasonYear ? .085 * Math.Min(1, currentGames / 16.0)
                    : .052 * Math.Pow(.55, Math.Max(0, SeasonYear - year - 1));
            if (legacy) impact += .06 * Math.Pow(.55, Math.Max(0, SeasonYear - player.LastHonour41));
            double age = 1 - Math.Min(.35, Math.Max(0, player.AgeIn(SeasonYear) - 30) * .035);
            return Math.Min(.20, impact * age);
        }
    }
}
