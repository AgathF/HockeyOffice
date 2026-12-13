using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using HockeyOffice;

internal static class RollingChecks
{
    static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidDataException(reason);
    }

    static string[] Ratings(IEnumerable<PeriodGame> games)
    {
        return CoachImpact.Rows(games, true).Select(row => string.Join("|", row)).ToArray();
    }

    static void Inspect(Career career)
    {
        var complete = career.Games.Where(m => m.Period == 3 || m.Forfeit).Reverse().ToArray();
        var expected = new HashSet<PeriodGame>();
        foreach (int club in Hockey.Teams)
            expected.UnionWith(complete.Where(g => g.Home == club || g.Visitors == club).Take(5));
        Check(complete.All(g => expected.Contains(g) != g.SummaryOnly), "incorrect window");
        Check(complete.Count(g => g.Stage != 0 && !g.SummaryOnly) == career.OfficialSheets.Count, "orphan sheets");
        Check(career.CurrentImpact.RegularGames == complete.Count(m => m.Stage == 1), "double-counted game");
    }

    static Career Reload(Career c, string slot)
    {
        var rows = Ratings(c.Games);
        Saves.Write(c, slot);
        var original = c.CurrentImpact.Pack();
        var blocks = c.CurrentBlocks.ToArray();
        Saves.Write(c, slot);
        Check(blocks.SequenceEqual(c.CurrentBlocks) && object.ReferenceEquals(original, c.CurrentImpact.Pack()),
            "unchanged save repacked cached blocks");
        var loaded = Saves.Read(slot);
        Inspect(loaded);
        Check(loaded.CurrentImpact.Pack().SequenceEqual(original) && Ratings(loaded.Games).SequenceEqual(rows),
            "coach totals changed across reload");
        return loaded;
    }

    public static void Main()
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "HockeyOffice-" + Guid.NewGuid().ToString("N")));
        try
        {
            string slot = Path.Combine(dir.FullName, "rolling.xml");
            var c = Reload(Career.New(0, 42191), slot);
            c.DelegateDepth = true;
            for (int i = 0; i < 7; ++i)
            {
                var game = c.CreateMatch(0, 1, new int[2], new Player[2], true, 80+i);
                Check(c.PlayPeriod(game), "friendly did not start");
                if (i == 5)
                {
                    var partial = game.PositionFrames;
                    c = Reload(c, slot);
                    game = c.Games.Last();
                    Check(game.Period == 1 && c.Games.Count(m => !m.SummaryOnly) == 6 &&
                        game.PositionFrames.SequenceEqual(partial), "unfinished match displaced a replay");
                }
                while (game.Period < 3) Check(c.PlayPeriod(game), "friendly did not advance");
                Inspect(c);
                Check(c.Games.Count(m => !m.SummaryOnly) == Math.Min(i+1, 5), "friendly did not expire");
                c.Advance();
            }
            c = Reload(c, slot);
            Check(c.Games.Count == 7 && c.FriendlyGames.Length == 5 && Ratings(c.Games).Length == 0,
                "friendly counted in regular season");
            Console.WriteLine("PASS empty slot, seven friendlies, mid-period save, resumed match and eviction");

            int first = c.Schedule(c.SeasonYear).Min(f => f.Day);
            while (c.Day < first) c.AdvanceToward(first);
            c = Reload(c, slot);
            Check(c.PendingFixtures && c.Games.Count == 7, "pre-match pause");
            var raw = new List<byte[]>();
            int applied = 0;
            byte[] frozen = null;
            while (raw.Count < 275)
            {
                int old = c.Games.Count;
                c.Advance();
                foreach (var m in c.Games.Skip(old)) raw.Add(m.ArchivedSheet);
                Inspect(c);
                if (raw.Count - applied >= 54 || old == 7)
                {
                    c = Reload(c, slot);
                    Check(Ratings(c.Games).SequenceEqual(Ratings(raw.Select(Career.ReadOfficial).ToArray())),
                        "coach estimate differs from full archive");
                    applied = raw.Count;
                }
                if (c.Games.Count >= Career.BlockLength)
                {
                    c.PrepareResults();
                    if (frozen != null) Check(frozen.SequenceEqual(c.CurrentBlocks[0]), "sealed block changed");
                    else frozen = c.CurrentBlocks[0];
                }
            }
            c = Reload(c, slot);
            Check(c.CurrentBlocks.Count == 3 && c.CurrentImpact.RegularGames == raw.Count, "block boundary");
            Check(Ratings(c.Games).SequenceEqual(Ratings(raw.Select(Career.ReadOfficial).ToArray())), "final rating");
            Console.WriteLine("PASS pending fixtures, {0} regular matches, daily window, raw coach recomputation, cache and reload", raw.Count);
            var missing = Path.Combine(dir.FullName, "missing.xml");
            File.Copy(slot, missing);
            using (var zip = ZipFile.Open(missing, ZipArchiveMode.Update)) zip.GetEntry("results.bin").Delete();
            bool failed = false;
            try { Saves.Read(missing); } catch (InvalidDataException) { failed = true; }
            Check(failed, "accepted absent results");
            Console.WriteLine("PASS refused a rolling slot without results");
        }
        finally { dir.Delete(true); }
    }
}
