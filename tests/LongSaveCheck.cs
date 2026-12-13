// Optional I/O-only stress test. Duplicate complete sheets in memory to measure
// the effect of archive size. This is not a simulation of multiple seasons.
// ./compile <source> LongSave.exe LongSave tests/LongSaveCheck.cs
// mono LongSave.exe old.xml 56
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Xml.Serialization;
using HockeyOffice;

internal static class LongSave
{
    static void Main(string[] args)
    {
        string sample = args.Length > 0 ? args[0] : "old.xml";
        int copies = args.Length > 1 ? int.Parse(args[1]) : 56;
        if (copies < 1) throw new ArgumentOutOfRangeException("copies");
        string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var c = Saves.Read(sample);
            var serializer = new XmlSerializer(typeof(Career));
            Career source;
            using (var file = File.OpenRead(sample)) source = (Career)serializer.Deserialize(file);
            var classic = source.OfficialSheets.ToArray();
            var modern = c.OfficialSheets.ToArray();
            if (classic.Length == 0 || classic.Length != modern.Length) throw new Exception("Need a 0.40 slot with games");
            for (int i = 1; i < copies; i++)
            {
                source.OfficialSheets.AddRange(classic);
                c.OfficialSheets.AddRange(modern);
            }
            Console.WriteLine("Synthetic {0} sheets, old compressed {1} vs new {2} per game",
                source.OfficialSheets.Count, classic.Average(s => s.Length), modern.Average(s => s.Length));
            var a = Path.Combine(dir, "a.xml");
            var b = Path.Combine(dir, "b.xml");
            var sw = Stopwatch.StartNew();
            using (var f = File.Create(a)) serializer.Serialize(f, source);
            Console.WriteLine("Old {0} B, write {1} ms", new FileInfo(a).Length, sw.ElapsedMilliseconds);
            sw.Restart();
            Saves.Write(c, b);
            Console.WriteLine("New {0} B, write {1} ms", new FileInfo(b).Length, sw.ElapsedMilliseconds);
            sw.Restart();
            int team, day;
            for (int i = 0; i < 100; i++)
            {
                Saves.Preview41(b, false, out team, out day);
                if (team != c.Club || day != c.Day) throw new Exception("Preview mismatch");
            }
            Console.WriteLine("100 previews {0} ms", sw.ElapsedMilliseconds);
            sw.Restart();
            Saves.Write(c, b);
            Console.WriteLine("New replace {0} B, write {1} ms", new FileInfo(b).Length, sw.ElapsedMilliseconds);
            if (new FileInfo(a).Length <= new FileInfo(b).Length) throw new Exception("Unexpected save growth");
        }
        finally { Directory.Delete(dir, true); }
    }
}
