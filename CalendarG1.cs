using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Gameplay appends matches in chronological order. RestoreCalendar replaces
        // the list after merging friendlies and signed fixtures. No persistent index.
        private List<PeriodGame> indexedCalendar;
        private int indexedCount;
        private bool chronological;

        private bool InOrder()
        {
            if (indexedCalendar != Games || indexedCount > Games.Count)
            {
                indexedCalendar = Games;
                indexedCount = 0;
                chronological = true;
            }
            while (indexedCount < Games.Count)
            {
                if (indexedCount > 0 && Games[indexedCount].Day < Games[indexedCount - 1].Day)
                    chronological = false;
                indexedCount++;
            }
            return chronological;
        }

        private int FirstIndexOnOrAfter(int day)
        {
            int low = 0, high = Games.Count;
            while (low < high)
            {
                int mid = low + (high - low) / 2;
                if (Games[mid].Day < day) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        private IEnumerable<PeriodGame> MatchesBetween(int from, int until)
        {
            if (!InOrder())
            {
                foreach (var g in Games)
                    if (g.Day >= from && g.Day < until) yield return g;
                yield break;
            }
            for (int i = FirstIndexOnOrAfter(from); i < Games.Count && Games[i].Day < until; i++)
                yield return Games[i];
        }

        internal IEnumerable<PeriodGame> MatchesOn(int day)
        {
            return MatchesBetween(day, day + 1);
        }

        private bool CountsForRole(int day)
        {
            bool empty = true;
            foreach (var game in MatchesOn(day))
            {
                if (game.Home == Club || game.Visitors == Club) return true;
                empty = false;
            }
            return empty;
        }

        // A price comparison varies only the ticket price. Evaluate identical
        // demand factors once for that comparison, never across matches or days.
        internal sealed class GateDemand
        {
            internal double Home, Away, Form;
            internal int? Reserved6;
        }

        private GateDemand DemandFor(int team, int opponent, int day)
        {
            int start = August(SeasonYear);
            int count = 0, wins = 0;
            bool ordered = InOrder();
            int end = ordered ? FirstIndexOnOrAfter(day) : Games.Count;
            for (int i = end - 1; i >= 0 && count < 8; i--)
            {
                var match = Games[i];
                if (ordered && match.Day < start) break;
                if (match.Day < start || match.Day >= day || match.Stage <= 0 || match.Forfeit ||
                    (match.Home != team && match.Visitors != team)) continue;
                count++;
                if (match.Home == team ? match.Score[0] > match.Score[1] : match.Score[1] > match.Score[0]) wins++;
            }
            return new GateDemand {
                Home = DrawPower(team, day), Away = DrawPower(opponent, day),
                Form = (2 * wins - count) * 0.014
            };
        }
    }
}
