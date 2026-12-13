using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml.Serialization;
using HockeyOffice;

// Standalone verifier. Separate process per checkpoint so loads and GC cannot
// influence the simulation. Runtime and reader must match the measured version.
internal static class ReadG1
{
    static string Hash(Stream stream)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    static string CareerHash(ZipArchive zip)
    {
        using (var sr = new StreamReader(zip.GetEntry("career.xml").Open(), Encoding.UTF8))
        {
            string body = sr.ReadToEnd();
            const string tag = "<Badges><Key>";
            int pos = body.IndexOf(tag, StringComparison.Ordinal);
            if (pos < 0) throw new InvalidDataException("Missing achievement key");
            pos += tag.Length;
            Guid key;
            if (!Guid.TryParseExact(body.Substring(pos,32), "N", out key) ||
                body.IndexOf("</Key>",pos,StringComparison.Ordinal) != pos + 32)
                throw new InvalidDataException("Unexpected achievement key");
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(body.Remove(pos,32))))
                return Hash(stream);
        }
    }

    static void Check(string path, StreamWriter io, StreamWriter replays)
    {
        var clock = Stopwatch.StartNew();
        var c = Saves.Read(path);
        double seconds = clock.Elapsed.TotalSeconds;
        long bytes;
        using (var proc = Process.GetCurrentProcess()) bytes = proc.WorkingSet64;
        int year = c.SeasonYear - 1;
        var all = c.Games.Where(m => m.Stage > 0).ToArray();
        var full = all.Where(m => m.ArchivedSheet != null).ToArray();
        if (full.Length < 3 || full.Length != c.OfficialSheets.Count || c.Day != Career.August(year + 1))
            throw new InvalidDataException("Checkpoint date or number of matches");
        long count = all.Sum(g => (long)g.FrameCount);
        var codec = new XmlSerializer(typeof(PeriodGame));
        foreach (var retained in new [] { full[0], full[full.Length / 2], full[full.Length - 1] })
        {
            int i = Array.IndexOf(all, retained);
            var g = all[i];
            bool parked = g.FramesParked;
            clock.Restart();
            int squad = g.Squad.Count, events = g.Events.Count, shots = g.ShotLog.Count;
            double detailsMs = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            byte[] frames = g.PositionFrames;
            double framesMs = clock.Elapsed.TotalMilliseconds;
            if (frames.Length != g.FrameCount * 48 || (!g.Forfeit && (frames.Length == 0 || !parked)))
                throw new InvalidDataException("Missing or preloaded frames at " + i);
            using (var protocol = new MemoryStream())
            using (var track = new MemoryStream(frames, false))
            {
                codec.Serialize(protocol, g);
                protocol.Position = 0;
                replays.WriteLine("{0};{1};{2};{3};{4};{5};{6};{7};{8};{9};{10:F4};{11:F4};{12};{13}",
                    year, i, g.Day, g.Home, g.Visitors, string.Join("-", g.Score), squad, events, shots,
                    g.FrameCount, detailsMs, framesMs, Hash(protocol), Hash(track));
            }
            g.ParkReplay();
            if (!frames.SequenceEqual(g.PositionFrames)) throw new InvalidDataException("Replay differs after reopening");
            g.ParkReplay();
        }
        using (var zip = ZipFile.OpenRead(path))
        using (var sheets = zip.GetEntry("sheets.bin").Open())
        {
            io.WriteLine("{0};{1};{2};{3};{4:F4};{5};{6};{7};{8}", year, all.Length, count, new FileInfo(path).Length,
                seconds, bytes, zip.GetEntry("results.bin")?.Length ?? zip.GetEntry("calendar-g1.bin")?.Length ?? 0L, Hash(sheets), CareerHash(zip));
        }
    }

    public static void Main(string[] args)
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        string folder = Path.GetFullPath(args[0]);
        bool append = args[1] != "season.xml" && args[1] != "year-2026.xml";
        if (args.Length > 2) append = bool.Parse(args[2]);
        using (var io = new StreamWriter(Path.Combine(folder, "loads.csv"), append, new UTF8Encoding(true)))
        using (var replays = new StreamWriter(Path.Combine(folder, "replays.csv"), append, new UTF8Encoding(true)))
        {
            if (!append)
            {
                io.WriteLine("Year;Matches;Frames;Bytes;LoadSeconds;LoadedWorkingSetBytes;IndexBytes;SheetsSHA256;CareerSHA256");
                replays.WriteLine("Year;Index;Day;Home;Away;Score;Squad;Events;Shots;Frames;DetailsMs;FramesMs;ProtocolSHA256;FramesSHA256");
            }
            Check(Path.Combine(folder, args[1]), io, replays);
        }
    }
}
