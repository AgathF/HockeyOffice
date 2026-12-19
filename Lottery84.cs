using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Both orders contain original franchise IDs. A protected pick can change
    // hands based on its final position. Count gains against the beneficiary.
    public sealed class LotteryResult84
    {
        [XmlAttribute] public int Year;
        [XmlAttribute] public bool SeedOnly;
        public int[] BaseOrder, FirstRound;
        public int[] Drawn, Owners;

        internal int From(int i) => Array.IndexOf(BaseOrder, Drawn[i]);
        internal int To(int i) => Array.IndexOf(FirstRound, Drawn[i]);
        internal int Advances(int team)
        {
            int n = 0;
            for (int i = 0; i < 2; i++)
                if (Owners[i] == team && To(i) < From(i)) n++;
            return n;
        }
    }

    public partial class Career
    {
        public List<LotteryResult84> LotteryResults84 = new List<LotteryResult84>();
        public bool ShouldSerializeLotteryResults84() => LotteryResults84.Count > 0;

        // The odds of drawing the first seed are 18.5%. Its additional 7%
        // chance to retain #1 comes from the move limit, not extra tickets.
        static readonly int[] Tickets84 = {185,135,115,95,85,75,65,60,50,35,30,25,20,15,5,5};

        int[] BaseOrder84(int season, out bool seedOnly)
        {
            var table = NhlStandings82(season);
            var bracket = NhlBracket82(season);
            var finalists = bracket.FirstOrDefault(s => s.Stage == 5);
            int champion = finalists?.Champion() ?? -1;
            seedOnly = champion < 0;
            // A prepared date can lack a bracket. Fill only missing seeds
            // without inserting played games, a champion or a series result.
            var playoff = new HashSet<int>(bracket.SelectMany(s => new[] { s.Home, s.Away })
                .Concat(NhlCalendar82.Seeds(table)).Where(Nhl82.Is).Distinct().Take(16));
            var lastFour = new HashSet<int>(bracket.Where(s => s.Stage >= 4)
                .SelectMany(s => new[] { s.Home, s.Away }));
            var winners = new HashSet<int>(table.GroupBy(r => NhlCalendar82.Division(r.Club))
                .Select(g => g.First().Club));
            int Group(int t)
            {
                if (!playoff.Contains(t)) return 0;
                if (t == champion) return 5;
                if (finalists != null && (finalists.Home == t || finalists.Away == t)) return 4;
                if (lastFour.Contains(t)) return 3;
                return winners.Contains(t) ? 2 : 1;
            }
            // Stable sorting preserves inverse regular-season rank within a group.
            return table.Reverse().Select(r => r.Club).OrderBy(Group).ToArray();
        }

        // Seeds are zero-based. The first draw can lock both the first slot
        // and a later slot. The default holder of #1 remains in the second draw.
        internal static int[] PlaceLottery84(int[] basis, int first, int second = -1)
        {
            if (basis.Length != 32 || first < 0 || first >= 16 || second < -1 ||
                second >= 16 || second == first)
                throw new ArgumentException("Некорректный посев лотереи НХЛ.");
            var result = (int[])basis.Clone();
            for (int i = 0; i < 16; i++) result[i] = -1;
            int target = Math.Max(0, first - 10);
            result[target] = basis[first];
            if (target > 0) result[0] = basis[0];
            if (second >= 0 && !(target > 0 && second == 0))
            {
                int next = Math.Max(1, second - 10);
                if (next == target) next++;
                result[next] = basis[second];
            }
            var locked = new HashSet<int>(result.Take(16));
            int cursor = 0;
            for (int i = 0; i < 16; i++)
                if (!locked.Contains(basis[i]))
                {
                    while (result[cursor] >= 0) cursor++;
                    result[cursor] = basis[i];
                }
            return result;
        }

        internal int PriorAdvances84(int year, int owner)
        {
            string code = NhlData82.Codes[owner - Nhl82.First];
            int earliest = year - 4;
            int before = 0;
            // Official moves only. Keeping the same pick in 2024 does not count.
            if (earliest <= 2023 && year > 2023 && code == "CHI") before++;
            if (earliest <= 2025 && year > 2025 && (code == "NYI" || code == "UTA")) before++;
            if (earliest <= 2026 && year > 2026 && (code == "TOR" || code == "SJS")) before++;
            return before + LotteryResults84.Where(x => x.Year >= earliest && x.Year < year)
                .Sum(x => x.Advances(owner));
        }

        LotteryResult84 DrawLottery84(int year, Func<int,int,int,int> past)
        {
            var basis = BaseOrder84(year - 1, out bool seedOnly);
            var counts = Nhl82.Teams.ToDictionary(t => t, t => PriorAdvances84(year, t));
            var rng = new Random(unchecked(BargainingSeed ^ (year * 104729) ^ 0x4c6f7438));
            int Draw(int prior)
            {
                var weight = new int[16];
                for (int i = 0; i < weight.Length; i++)
                {
                    if (i == prior) continue;
                    var hypothetical = prior < 0 ? PlaceLottery84(basis, i) : PlaceLottery84(basis, prior, i);
                    int slot = Array.IndexOf(hypothetical, basis[i]);
                    // Resolve protections on the *result*, including picks the
                    // original club would have relinquished without this draw.
                    if (slot < i && counts[PickOwners84.Resolve(year, 1, hypothetical, past)[slot]] >= 2)
                        continue;
                    weight[i] = Tickets84[i];
                }
                int ticket = rng.Next(weight.Sum());
                for (int i = 0; i < weight.Length; i++)
                    if ((ticket -= weight[i]) < 0) return i;
                throw new InvalidOperationException("В лотерее НХЛ нет доступного пика.");
            }
            int first = Draw(-1);
            var locked = PlaceLottery84(basis, first);
            int slot1 = Array.IndexOf(locked, basis[first]);
            int owner1 = PickOwners84.Resolve(year, 1, locked, past)[slot1];
            if (slot1 < first) counts[owner1]++;
            int second = Draw(first);
            var order = PlaceLottery84(basis, first, second);
            var owners = PickOwners84.Resolve(year, 1, order, past);
            int slot2 = Array.IndexOf(order, basis[second]);
            if (order[slot1] != basis[first] || owners[slot1] != owner1)
                throw new InvalidOperationException("Первый результат лотереи изменился.");
            return new LotteryResult84 { Year = year, SeedOnly = seedOnly,
                BaseOrder = basis, FirstRound = order, Drawn = new[] { basis[first], basis[second] },
                Owners = new[] { owner1, owners[slot2] } };
        }

        internal List<Pick84> OrderDraft84(int year)
        {
            if (year < 2027) throw new ArgumentOutOfRangeException(nameof(year));
            int Past(int y, int r, int original) => Draft84?.Picks?.Find(p =>
                p.Year == y && p.Round == r && p.Original == original)?.Owner ?? -1;
            var saved = LotteryResults84.Find(x => x.Year == year);
            var lottery = saved ?? DrawLottery84(year, Past);
            var picks = new List<Pick84>(224);
            for (int round = 1; round <= 7; round++)
            {
                var order = round == 1 ? lottery.FirstRound : lottery.BaseOrder;
                var owners = PickOwners84.Resolve(year, round, order, Past);
                for (int i = 0; i < order.Length; i++)
                    picks.Add(new Pick84 { Year = year, Round = round, Number = picks.Count + 1,
                        Original = order[i], Owner = owners[i] });
            }
            if (saved == null) LotteryResults84.Add(lottery);
            return picks;
        }

        internal string LotterySummary84(int year)
        {
            var result = LotteryResults84.Find(x => x.Year == year);
            if (result == null) return "Лотерея " + year + " ещё не проведена";
            string Code(int t) => NhlData82.Codes[t - Nhl82.First];
            string Detail(int i) => Code(result.Owners[i]) +
                (result.Owners[i] == result.Drawn[i] ? "" : " от " + Code(result.Drawn[i])) +
                " " + (result.From(i) + 1) + "→" + (result.To(i) + 1);
            return "Лотерея " + year + " · " + Detail(0) + " · " + Detail(1) +
                (result.SeedOnly ? " · по посеву" : "");
        }
    }
}
