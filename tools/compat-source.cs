using System;
using System.IO;
using System.Linq;
using HockeyOffice;

// Compile this source *with* each original engine, never with a reimplementation.
// The fixture destination must be new and is supplied by the isolated test runner.
internal static class CompatSource
{
    static void Main(string[] args)
    {
        if (args.Length != 1 || File.Exists(args[0])) throw new IOException("Need a fresh sample path");
        var c = Career.New(0, 42191);
        c.DelegateDepth = true;
        c.CareerName = "СКА & КХЛ <контроль>";
        c.SaveLabel = "Копия · 1";
        while (c.Day < 54) c.Advance();
        if (c.OfficialSheets.Count < 3) throw new Exception("Missing fixture history");
        Saves.Write(c, Path.GetFullPath(args[0]));
        var saved = Saves.Read(args[0]);
        if (saved.Day != c.Day || saved.OfficialSheets.Count != c.OfficialSheets.Count)
            throw new Exception("Invalid source snapshot");
        Console.WriteLine("{0}: day {1}, {2} games, {3} frames", Path.GetFileName(args[0]), c.Day,
            c.OfficialSheets.Count, c.OfficialSheets.Sum(x => Career.ReadOfficial(x).FrameCount));
    }
}
