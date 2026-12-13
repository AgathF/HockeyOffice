using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using HockeyOffice;

internal static class TestSaves
{
    static readonly XmlSerializer SheetXml = new XmlSerializer(typeof(PeriodGame));

    static void Check(bool ok, string issue)
    {
        if (!ok) throw new Exception(issue);
    }

    static byte[] AsXml(PeriodGame g)
    {
        using (var buffer = new MemoryStream()) {
            SheetXml.Serialize(buffer, g);
            return buffer.ToArray();
        }
    }

    static void Preview(string path, Career c)
    {
        int team, day;
        string name = Saves.Preview41(path, false, out team, out day);
        Check(team == c.Club && day == c.Day && name == c.CareerName, "preview auto");
        name = Saves.Preview41(path, true, out team, out day);
        Check(team == c.Club && day == c.Day && name == c.SaveLabel, "preview manual");
    }

    static void Main(string[] args)
    {
        string old = args.Length == 0 ? "old.xml" : args[0];
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string slot = Path.Combine(dir, "career.xml");
            string backup = slot + ".pre-041.bak";
            File.Copy(old, slot);
            var careerXml = new XmlSerializer(typeof(Career));
            Career source;
            using (var data = File.OpenRead(slot)) source = (Career)careerXml.Deserialize(data);
            Check(source.OfficialSheets.Count > 0, "test requires matches");
            Preview(slot, source);
            var sw = Stopwatch.StartNew();
            var legacy = Saves.Read(slot);
            Console.WriteLine("Read and upgrade {0} old sheets in {1} ms", source.OfficialSheets.Count, sw.ElapsedMilliseconds);
            Check(!File.Exists(backup), "read must not write");
            legacy.CareerName = "Авто · А&Б <2026>";
            legacy.SaveLabel = "Копия · 1";
            sw.Restart();
            Saves.Write(legacy, slot);
            Console.WriteLine("Save in {0} ms", sw.ElapsedMilliseconds);
            long start = new FileInfo(old).Length, end = new FileInfo(slot).Length;
            Console.WriteLine("Before {0} after {1} saving {2:P1}", start, end, 1d - end / (double)start);
            Check(end < start && File.Exists(backup), "compressed file and legacy backup");
            Check(File.ReadAllBytes(old).SequenceEqual(File.ReadAllBytes(backup)), "backup changed");
            Preview(slot, legacy);
            var backupTime = File.GetLastWriteTimeUtc(backup);
            Saves.Write(legacy, slot);
            Check(backupTime == File.GetLastWriteTimeUtc(backup), "overwrote backup");
            sw.Restart();
            var saved = Saves.Read(slot);
            Console.WriteLine("Read new in {0} ms", sw.ElapsedMilliseconds);
            Check(saved.Club == legacy.Club && saved.Day == legacy.Day && saved.CareerName == legacy.CareerName &&
                saved.Players.Count == legacy.Players.Count && saved.Farm.Count == legacy.Farm.Count &&
                saved.News.Count == legacy.News.Count && saved.Inbox.Count == legacy.Inbox.Count, "career data lost");
            Check(saved.OfficialSheets.Count == source.OfficialSheets.Count && saved.Games.Count == legacy.Games.Count, "history length");
            Check(saved.OfficialSheets.Zip(legacy.OfficialSheets, (a, b) => a.SequenceEqual(b)).All(b => b), "sheet changed on second save");
            Check(saved.Games.Where(g => g.FrameCount > 0).All(g => g.FramesParked), "eager frames");
            long frames = 0;
            for (int i = 0; i < source.OfficialSheets.Count; i++)
            {
                var oldMatch = Career.ReadOfficial(source.OfficialSheets[i]);
                var replay = Career.ReadOfficial(saved.OfficialSheets[i]);
                frames += replay.FrameCount;
                Check(oldMatch.FrameCount == replay.FrameCount && oldMatch.PositionFrames.SequenceEqual(replay.PositionFrames), "replay " + i);
                Check(AsXml(oldMatch).SequenceEqual(AsXml(replay)), "period log " + i);
                replay.ParkReplay();
                Check(oldMatch.PositionFrames.SequenceEqual(replay.PositionFrames), "second replay " + i);
            }
            Console.WriteLine("OK - {0} complete games and {1} frames, {2} raw replay bytes", saved.OfficialSheets.Count, frames, frames * 48);
            Check(saved.Games.First().PositionFrames.SequenceEqual(legacy.Games.First().PositionFrames), "history replay");
            var noReplay = new PeriodGame { Forfeit = true, Period = 3 };
            var empty = Career.ReadOfficial(Saves.PackOfficial41(noReplay));
            Check(empty.Forfeit && empty.FrameCount == 0 && empty.PositionFrames.Length == 0, "forfeit with no frames");
            byte[] generated = new byte[48 * 173];
            new Random(7).NextBytes(generated);
            var noisy = new PeriodGame { PositionFrames = generated, Spatial = true };
            Check(Career.ReadOfficial(Saves.PackOfficial41(noisy)).PositionFrames.SequenceEqual(generated), "byte overflow in deltas");

            sw.Restart();
            for (int i = 0; i < 10; i++) {
                var doc = new XmlDocument { XmlResolver = null };
                doc.Load(old);
                Check(doc.DocumentElement["Club"] != null, "old menu");
            }
            Console.WriteLine("Old menu 10 reads {0} ms", sw.Elapsed.TotalMilliseconds);
            sw.Restart();
            for (int i = 0; i < 100; i++) Preview(slot, saved);
            Console.WriteLine("New menu 200 reads {0} ms", sw.Elapsed.TotalMilliseconds);
            sw.Restart();
            for (int i = 0; i < 5; i++) Preview(old, source);
            Console.WriteLine("New menu on old files 10 reads {0} ms", sw.Elapsed.TotalMilliseconds);

            byte[] good = File.ReadAllBytes(slot);
            legacy.OfficialSheets.Add(null);
            bool error = false;
            try { Saves.Write(legacy, slot); } catch (InvalidDataException) { error = true; }
            Check(error && File.ReadAllBytes(slot).SequenceEqual(good), "failed write changed slot");
            Check(!Directory.EnumerateFiles(dir, "*.tmp").Any(), "unfinished write");
            string invalid = Path.Combine(dir, "short.xml");
            File.WriteAllBytes(invalid, good.Take(good.Length / 2).ToArray());
            error = false;
            try { Saves.Read(invalid); } catch (InvalidDataException) { error = true; }
            Check(error, "partial file accepted");
            Console.WriteLine("OK - backup, preview, atomic write, invalid and truncated data");
        }
        finally { Directory.Delete(dir, true); }
    }
}
