// .\build.ps1 -Study ArchiveCheckG1
// .\artifacts\tests\Study.exe artifacts\study\season.xml
// Input must contain at least one full season, saved after the August rollover.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using HockeyOffice;

internal static class ArchiveCheckG1
{
    static void Check(bool success, string issue)
    {
        if (!success) throw new InvalidDataException(issue);
    }

    static bool SameRow(MatchPlayer a, MatchPlayer b)
    {
        return a.Id == b.Id && a.Played == b.Played && a.Side == b.Side &&
            a.Goals == b.Goals && a.Assists == b.Assists && a.Shots == b.Shots &&
            a.Minutes == b.Minutes && a.Against == b.Against && a.Saves == b.Saves &&
            a.IceSeconds == b.IceSeconds && a.PowerSeconds == b.PowerSeconds &&
            a.KillSeconds == b.KillSeconds && a.WinningShootout == b.WinningShootout &&
            a.BodyChecks == b.BodyChecks;
    }

    static void Damage(string good, string bad, string entry)
    {
        File.Copy(good, bad, true);
        using (var zip = ZipFile.Open(bad, ZipArchiveMode.Update))
        using (var bytes = zip.GetEntry(entry).Open())
        {
            // Damage a byte inside the compressed member, then allow .NET to
            // re-seal the ZIP. A ZIP-level integrity check alone cannot catch it.
            bytes.Position = bytes.Length - 12;
            int value = bytes.ReadByte();
            bytes.Position--;
            bytes.WriteByte((byte)(value ^ 0x40));
        }
    }

    static void Verify(string input, string dir)
    {
        var c = Saves.Read(input);
        int start = Career.August(c.SeasonYear);
        string file = Path.Combine(dir, "index.xml"), damaged = Path.Combine(dir, "damaged.xml");
        Saves.Write(c, file);
        var loaded = Saves.Read(file);
        var games = loaded.Games.Where(m => m.Stage > 0 && m.Day < start).ToArray();
        Check(games.Length > 0 && loaded.IndexDataG1 != null, "missing closed season");
        Check(loaded.IndexSheetsG1.Length == games.Length, "index length");

        long appearances = 0;
        foreach (var m in games)
        {
            Check(m.DetailsParkedG1 && (m.FrameCount == 0 || m.FramesParked), "eager read " + m.Day);
            PeriodGame full = Career.ReadOfficial(m.ArchivedSheet);
            Check(full.Day == m.Day && full.Seed == m.Seed && full.Home == m.Home &&
                full.Away == m.Away && full.Stage == m.Stage && full.FrameCount == m.FrameCount &&
                full.Score.SequenceEqual(m.Score), "calendar mismatch " + m.Day);
            for (int side = 0; side < 2; ++side)
                Check(full.Squad.Where(p => !p.Goalie && p.Side == side).Sum(p => p.Shots)
                    == m.TeamShotsG1(side), "shot total " + m.Day);
            Check(m.History.Players.Length == full.Squad.Count(p => p.Played), "appearance count");
            foreach (var group in full.Squad.GroupBy(p => p.Id))
            {
                var expected = group.Where(p => p.Played).ToArray();
                var actual = m.AppearancesG1(group.Key).ToArray();
                Check(expected.Length == actual.Length && expected.Zip(actual, SameRow).All(equal => equal),
                    "history " + m.Day + " " + group.Key);
                appearances += actual.Length;
            }
            Check(m.DetailsParkedG1 && (m.FrameCount == 0 || m.FramesParked), "summary opened replay");
        }
        foreach (var s in c.PastSeasons)
        {
            loaded.Standings(s.Year);
            foreach (var club in Hockey.Teams)
            {
                loaded.TeamStats41(club, s.Year, false);
                loaded.TeamStats41(club, s.Year, true);
            }
        }
        Check(games.All(m => m.DetailsParkedG1), "team totals opened detail");
        Console.WriteLine("OK {0} lazy protocols, {1} player history rows, {2} team shot totals; {3} index bytes",
            games.Length, appearances, 2 * games.Length, loaded.IndexDataG1.Length);

        foreach (int i in new[] { 0, games.Length / 2, games.Length - 1 })
        {
            var game = games[i];
            var expected = Career.ReadOfficial(game.ArchivedSheet);
            Check(game.PositionFrames.SequenceEqual(expected.PositionFrames) && game.DetailsParkedG1,
                "frame access " + i);
            game.ParkReplay();
            Check(game.Events.SequenceEqual(expected.Events) && !game.DetailsParkedG1 &&
                (game.FrameCount == 0 || game.FramesParked), "protocol access " + i);
            game.ParkDetailsG1();
            Check(game.DetailsParkedG1 && game.Squad.Count == expected.Squad.Count &&
                game.ShotLog.Count == expected.ShotLog.Count && game.BoxVisits.Count == expected.BoxVisits.Count,
                "detail reopen " + i);
            game.ParkDetailsG1();
        }

        Saves.Write(loaded, file);
        Check(games.All(m => m.DetailsParkedG1), "saving opened detail");
        Damage(file, damaged, "calendar-g1.bin");
        var fallback = Saves.Read(damaged);
        Check(fallback.IndexDataG1 == null && fallback.Games.Count == loaded.Games.Count,
            "damaged index was trusted");
        Check(fallback.OfficialSheets.Zip(loaded.OfficialSheets, (a, b) => a.SequenceEqual(b)).All(ok => ok),
            "fallback changed protocols");
        Console.WriteLine("OK optional index damage: full calendar recovered from unchanged HM41");
        Damage(file, damaged, "sheets.bin");
        bool rejected = false;
        try { Saves.Read(damaged); }
        catch (InvalidDataException) { rejected = true; }
        Check(rejected, "corrupt replay loaded");
        Console.WriteLine("OK damaged replay rejected before decompression");
    }

    static int Main(string[] args)
    {
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            if (args.Length != 1) throw new ArgumentException("Expected a complete season slot.");
            using (var zip = ZipFile.OpenRead(args[0]))
            {
                if (zip.GetEntry("results.bin") != null)
                {
                    CompactChecks.Main(args);
                    return 0;
                }
            }
            Verify(args[0], dir);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { Directory.Delete(dir, true); }
    }
}
