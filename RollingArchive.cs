using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HockeyOffice
{
    public partial class Career
    {
        // Indices into the append-only calendar. An expired game can never
        // re-enter either team's last five. The candidate set is <= 5*clubs+1.
        private readonly List<int> retained = new List<int>();
        private int processed, activeStart;
        internal CoachImpact.Accumulator CurrentImpact = new CoachImpact.Accumulator();
        internal const int BlockLength = 128;
        internal readonly List<byte[]> CurrentBlocks = new List<byte[]>();
        private int packedCount;
        internal List<PeriodGame> ImportedCurrent;

        private static bool Finished(PeriodGame m) { return m.Period == 3 || m.Forfeit; }

        internal void TrackCompleted()
        {
            while (processed < Games.Count)
            {
                var m = Games[processed];
                if (!Finished(m))
                {
                    if (m.Stage != 0 || processed + 1 != Games.Count)
                        throw new InvalidDataException("Неверное место незавершённого матча в календаре.");
                    return;
                }
                if (m.SummaryOnly || (m.Stage != 0 && !Saves.IsSheet41(m.ArchivedSheet)))
                    throw new InvalidDataException("Нет полного протокола нового матча.");
                if (processed > 0 && Games[processed-1].Day > m.Day)
                    throw new InvalidDataException("Нарушена хронология матчей.");
                CurrentImpact.Add(m);
                m.LiveImpact = CurrentImpact;
                retained.Add(processed++);
                var keep = LastGames(retained.Select(i => Games[i]).ToArray());
                for (int j = keep.Length - 1; j >= 0; --j)
                {
                    if (keep[j]) continue;
                    int index = retained[j];
                    var old = Games[index];
                    var summary = CompactYear.Summarize(old);
                    if (old.Stage != 0 && !OfficialSheets.Remove(old.ArchivedSheet))
                        throw new InvalidDataException("Не найден протокол для свёртки.");
                    Games[index] = summary;
                    retained.RemoveAt(j);
                }
            }
        }

        // Full blocks are immutable even when a replay later expires. Only
        // the final partial block needs to be encoded again after a match.
        internal void PrepareResults()
        {
            TrackCompleted();
            int count = processed - activeStart;
            if (count == packedCount) return;
            int first = packedCount / BlockLength;
            if (CurrentBlocks.Count > first) CurrentBlocks.RemoveRange(first, CurrentBlocks.Count - first);
            for (int offset = first * BlockLength; offset < count; offset += BlockLength)
            {
                var block = Games.GetRange(activeStart + offset, Math.Min(BlockLength, count - offset));
                CurrentBlocks.Add(CompactYear.Encode(SeasonYear, block.ToArray(), true));
            }
            packedCount = count;
        }

        // The results contain every completed fixture in its original order.
        // Match the independent friendly and signed-sheet streams by identity.
        private void AttachReplays(List<PeriodGame> results, int start, bool rolling)
        {
            var keep = LastGames(results);
            var signed = new Queue<PeriodGame>();
            var friendly = new Queue<PeriodGame>();
            var tail = new List<PeriodGame>();
            int cutoff = August(SeasonYear);
            foreach (var m in Games)
            {
                if (rolling ? !Finished(m) : m.Day >= cutoff) { tail.Add(m); continue; }
                if (!m.SummaryOnly) (m.Stage == 0 ? friendly : signed).Enqueue(m);
            }

            retained.Clear();
            for (int i = 0; i < results.Count; ++i)
            {
                var m = results[i];
                if (i > 0 && m.Day < results[i-1].Day)
                    throw new InvalidDataException("Нарушен порядок итогов.");
                if (i >= start) m.LiveImpact = CurrentImpact;
                if (!keep[i]) continue;
                var queue = m.Stage == 0 ? friendly : signed;
                if (queue.Count == 0) throw new InvalidDataException("В сохранении отсутствует выбранный повтор.");
                var g = queue.Dequeue();
                if (g.Day != m.Day || g.Stage != m.Stage || g.Home != m.Home || g.Away != m.Away ||
                    g.Seed != m.Seed || g.Forfeit != m.Forfeit || g.Period != m.Period || !g.Score.SequenceEqual(m.Score))
                    throw new InvalidDataException("Повтор не соответствует результату матча.");
                g.SavedCoachRows = m.SavedCoachRows;
                g.LiveImpact = m.LiveImpact;
                if (g.DetailsParkedG1) { int unused = g.Squad.Count; }
                retained.Add(i);
                results[i] = g;
            }
            if (signed.Count != 0 || friendly.Count != 0) throw new InvalidDataException("Лишний повтор в архиве.");
            activeStart = start;
            processed = results.Count;
            packedCount = processed - start;
            results.AddRange(tail);
            Games = results;
            indexedCalendar = null;
            ClosedCalendarG1 = null;
            IndexSheetsG1 = null;
            IndexDataG1 = null;
            TrackCompleted();
        }

        private void RestoreSeasons()
        {
            var results = ClosedYears.SelectMany(y => y.Matches).ToList();
            int start = results.Count;
            if (ImportedCurrent != null)
            {
                results.AddRange(ImportedCurrent);
                ImportedCurrent = null;
                AttachReplays(results, start, true);
            }
            else if (ClosedYears.Count > 0)
            {
                // HM42 retained last-five replays for the closed years only.
                // Rebuild the live totals once from the original full season.
                AttachReplays(results, start, false);
            }
            else CompactSeasons();
        }

        internal void CompactSeasons()
        {
            int from = ClosedYears.Count == 0 ? 2026 : ClosedYears.Last().Year + 1;
            var batches = new List<Tuple<int, PeriodGame[]>>();
            for (int year = from; year < SeasonYear; year++)
            {
                var games = SeasonMatches(year).ToArray();
                if (games.Length > 0) batches.Add(Tuple.Create(year, games));
            }
            if (batches.Count == 0 && from >= SeasonYear) { TrackCompleted(); return; }
            var prepared = new CompactYear[batches.Count];
            Action<int> convert = i => {
                var b = batches[i];
                prepared[i] = CompactYear.Create(b.Item1, b.Item2);
            };
            if (batches.Count == 1) convert(0);
            else Parallel.For(0, batches.Count, new ParallelOptions { MaxDegreeOfParallelism = 3 }, convert);

            // HM41 imports may still contain every full game. Discard redundant
            // sheets only after the archived tables have been decoded successfully.
            var results = ClosedYears.Concat(prepared).SelectMany(y => y.Matches).ToList();
            int cutoff = August(SeasonYear);
            if (results.Count != Games.Count(g => g.Day < cutoff))
                throw new InvalidDataException("Расхождение итогов сезона и календаря.");
            var keep = LastGames(results);
            for (int i = 0; i < results.Count; ++i)
            {
                var g = Games[i];
                var m = results[i];
                if (m.Day != g.Day || m.Home != g.Home || m.Away != g.Away || m.Stage != g.Stage || m.Seed != g.Seed)
                    throw new InvalidDataException("Порядок матчей в архиве изменился.");
                if (!keep[i]) Games[i] = m;
            }
            ClosedYears.AddRange(prepared);
            OfficialSheets = Games.Where(g => !g.SummaryOnly && g.Stage != 0).Select(g => g.ArchivedSheet).ToList();
            CurrentBlocks.Clear();
            CurrentImpact = new CoachImpact.Accumulator();
            AttachReplays(results, results.Count, false);
        }
    }
}
