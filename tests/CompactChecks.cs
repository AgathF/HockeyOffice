using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;
using HockeyOffice;

internal static class CompactChecks
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static string Hash(string path)
    {
        using (var input = File.OpenRead(path))
        using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(input));
    }

    static void VerifySelection(Career c)
    {
        var before = c.Games.Where(m => m.Period == 3 || m.Forfeit).ToArray();
        var wanted = new HashSet<PeriodGame>();
        foreach (var t in Hockey.Teams)
            wanted.UnionWith(before.Reverse().Where(m => m.Home == t || m.Visitors == t).Take(5));
        foreach (var m in before)
        {
            Check(wanted.Contains(m) != m.SummaryOnly, "retention window");
            if (m.SummaryOnly)
            {
                Check(m.ArchivedSheet == null && m.FrameCount == 0 && m.PositionFrames.Length == 0 &&
                    m.ShotLog.Count == 0 && m.BoxVisits.Count == 0 && m.Events.Count == 0, "details in summary");
                Check(m.History != null, "lost statistics");
            }
        }
        Check(!c.Games.Any(g => g.Period != 3 && !g.Forfeit && g.SummaryOnly), "unfinished game trimmed");
        var sheets = c.Games.Where(m => m.Stage != 0 && !m.SummaryOnly).Select(m => m.ArchivedSheet);
        Check(sheets.SequenceEqual(c.OfficialSheets), "orphan or missing sheet");
        Console.WriteLine("OK {0} season {1} completed {2} retained {3} summaries {4} live",
            c.SeasonYear, before.Length, wanted.Count, before.Length-wanted.Count, c.Games.Count-before.Length);
    }

    static void Damage(string file, string dest, string part)
    {
        File.Copy(file, dest, true);
        using (var zip = ZipFile.Open(dest, ZipArchiveMode.Update))
        using (var s = zip.GetEntry(part).Open())
        {
            s.Position = s.Length - 7;
            int value = s.ReadByte();
            --s.Position;
            s.WriteByte((byte)(value ^ 64));
        }
        bool failed = false;
        try { Saves.Read(dest); } catch (InvalidDataException) { failed = true; }
        Check(failed, "accepted damaged " + part);
    }

    static void Roundtrip(Career c, string dir)
    {
        var path = Path.Combine(dir, "current.xml");
        VerifySelection(c);
        Saves.Write(c, path);
        var loaded = Saves.Read(path);
        VerifySelection(loaded);
        Check(c.Games.Count == loaded.Games.Count, "calendar size");
        for (int i = 0; i < c.Games.Count; ++i)
        {
            var a = c.Games[i]; var b = loaded.Games[i];
            Check(a.Day == b.Day && a.Stage == b.Stage && a.Seed == b.Seed &&
                a.Score.SequenceEqual(b.Score) && a.Forfeit == b.Forfeit && a.SummaryOnly == b.SummaryOnly,
                "different calendar row " + i);
            if (!a.SummaryOnly) Check(a.PositionFrames.SequenceEqual(b.PositionFrames) &&
                a.Events.SequenceEqual(b.Events), "different replay " + i);
        }
        string original = Hash(path);
        bool failed = false;
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            try { Saves.Write(loaded, path); } catch (IOException) { failed = true; }
        }
        Check(failed && Hash(path) == original, "locked file changed");
        string damaged = Path.Combine(dir, "bad.xml");
        Damage(path, damaged, "results.bin");
        Damage(path, damaged, "sheets.bin");
        Check(!Directory.EnumerateFiles(dir, "*.tmp").Any(), "leftover temp");
        Console.WriteLine("PASS roundtrip, frame bytes, rejected corrupt results and replays, locked file unchanged");
    }

    static void Fixture(Career c, int stage, int day, int home, int away, bool forfeit = false)
    {
        var m = new PeriodGame { Home=home, Away=away, Day=day, Stage=stage, Period=forfeit?0:3,
            Score = new[]{1,0}, Seed = day+home*10, Spatial = true, Forfeit = forfeit, MatchPoints = new[]{2,0},
            Regulation = new[]{1,0}, MatchCoaches = new[]{"Coach A","Coach B"} };
        if (!forfeit)
        {
            m.Events.Add("goal " + day);
            m.PositionFrames = Enumerable.Repeat((byte)(day%255), 48).ToArray();
        }
        if (stage > 0)
        {
            m.ArchivedSheet = Saves.PackOfficial41(m);
            c.OfficialSheets.Add(m.ArchivedSheet);
        }
        c.Games.Add(m);
        c.TrackCompleted();
    }

    static void Synthetic(string dir)
    {
        var c = Career.New(0,42191);
        // Same-day fixtures, a friendly, a technical result, distinct club
        // windows, and a club with fewer than five fixtures in the next year.
        for (int i = 0; i < 9; i++)
        {
            Fixture(c, i == 1 || i == 7 ? 0 : 1, i+30, 0, 1, i == 6);
            Fixture(c, 1, i+30, 2, 3);
        }
        Fixture(c, 5, 245, 0, 2);
        c.SeasonYear = 2027; c.Day = Career.August(2027);
        c.CompactSeasons();
        VerifySelection(c);
        Check(c.Games.Count(m => !m.SummaryOnly) == 11, "duplicate match counted twice");
        for (int i = 0; i < 8; ++i) Fixture(c, 1, c.Day+35+i, 0, 1);
        c.Day += 42;
        Roundtrip(c, dir);
        c = Saves.Read(Path.Combine(dir,"current.xml"));
        c.SeasonYear++; c.Day=Career.August(c.SeasonYear);
        c.CompactSeasons();
        Roundtrip(c, dir);
    }

    static void Migrate(string input, string dir)
    {
        var path = Path.Combine(dir, "legacy.xml");
        string backup = path + ".pre-0413.bak";
        File.Copy(input, path);
        var original=Hash(path);
        var timer=Stopwatch.StartNew();
        var c = Saves.Read(path);
        Console.WriteLine("First read + migration {0} ms", timer.ElapsedMilliseconds);
        Check(Hash(path)==original && !File.Exists(backup), "non-passive migration");
        VerifySelection(c);
        Saves.Write(c,path);
        Check(File.Exists(backup) && Hash(backup)==original,"original backup");
        timer.Restart();
        var loaded=Saves.Read(path);
        Console.WriteLine("Compact load {0} ms, {1} bytes",timer.ElapsedMilliseconds,new FileInfo(path).Length);
        Saves.Write(loaded,path);
        Check(Hash(backup)==original && Directory.GetFiles(dir,"*.bak*").Length==1,"backup replaced or duplicated");
        Roundtrip(loaded,dir);
        Console.WriteLine("PASS original untouched, single byte-identical .pre-0413.bak on in-place conversion");
    }

    public static void Main(string[] args)
    {
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        try
        {
            if (args.Length == 0) Synthetic(dir.FullName);
            else if (args.Length == 1) Roundtrip(Saves.Read(args[0]),dir.FullName);
            else if (args.Length == 2 && args[0] == "--migrate") Migrate(args[1],dir.FullName);
            else throw new ArgumentException("Expected no arguments, a compact slot or --migrate old-slot.xml");
        }
        finally { dir.Delete(true); }
    }
}
