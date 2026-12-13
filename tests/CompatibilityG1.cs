using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml.Serialization;
using HockeyOffice;

// Standalone entry point. Run tools/compat.ps1 to compare the same script and samples
// against the untouched 0.41 reader, including the days following the migration.
internal static class CompatibilityG1
{
    static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidDataException(detail);
    }

    static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
    }

    static string Digest(Action<BinaryWriter> emit)
    {
        using (var sha = new SHA256CryptoServiceProvider())
        using (var stream = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write))
        using (var writer = new BinaryWriter(stream))
        {
            emit(writer);
            writer.Flush();
            stream.FlushFinalBlock();
            return BitConverter.ToString(sha.Hash).Replace("-", "");
        }
    }

    static void Xml<T>(BinaryWriter writer, T data)
    {
        writer.Flush();
        new XmlSerializer(typeof(T)).Serialize(writer.BaseStream, data);
    }

    // Hash complete signed protocols, all players' snapshots and all frame bytes.
    // The compressed bytes alone would miss differences in the reader or its lazy state.
    static string Replay(PeriodGame game)
    {
        byte[] frames = game.PositionFrames;
        Require(frames.Length == game.FrameCount * PeriodGame.FrameSize, "frame length");
        string result = Digest(w => Xml(w, game)) + ";" + Hash(frames);
        game.ParkReplay();
        return result;
    }

    static void CheckHistory(Career saved, IList<byte[]> original, bool packed)
    {
        var games = saved.Games.Where(g => g.Stage > 0).ToArray();
        Require(games.Length == original.Count && saved.OfficialSheets.Count == games.Length, "lost games");
        long count = 0;
        for (int i = 0; i < original.Count; ++i)
        {
            var expected = Career.ReadOfficial(original[i]);
            count += expected.FrameCount;
            if (packed) Require(original[i].SequenceEqual(saved.OfficialSheets[i]), "0.41 bytes changed at " + i);
            Require(Replay(games[i]) == Replay(expected), "protocol or frames changed at " + i);
        }
        foreach (int i in new[] { 0, games.Length / 2, games.Length - 1 })
        {
            var game = games[i];
            Require(game.FramesParked && game.FrameCount > 0, "parked replay " + i);
            var expected = Career.ReadOfficial(original[i]);
            Require(game.FrameValue(0, 0) == expected.FrameValue(0, 0) && !game.FramesParked, "open replay " + i);
            Require(game.PositionFrames.SequenceEqual(expected.PositionFrames), "reopen frames " + i);
            game.ParkReplay();
        }
        Console.WriteLine("OK protocols={0} frames={1} reopened=0,{2},{3}", games.Length, count, games.Length / 2, games.Length - 1);
    }

    // Parse the sample archive independently of Saves.Read so missing or reordered games
    // cannot pass merely because both reads used the same changed method.
    static List<byte[]> SampleSheets(string file, bool packed)
    {
        if (!packed)
            using (var stream = File.OpenRead(file))
                return ((Career)new XmlSerializer(typeof(Career)).Deserialize(stream)).OfficialSheets;
        using (var zip = ZipFile.OpenRead(file))
        using (var reader = new BinaryReader(zip.GetEntry("sheets.bin").Open()))
        {
            Require(reader.ReadInt32() == 0x31344D48, "expected HM41");
            var list = new List<byte[]>();
            int count = reader.ReadInt32();
            Require(count >= 3 && count <= 10000, "invalid fixture size");
            for (int i = 0; i < count; ++i)
            {
                int n = reader.ReadInt32();
                Require(n > 0 && n <= 64000000, "invalid fixture sheet");
                var bytes = reader.ReadBytes(n);
                Require(bytes.Length == n, "short fixture");
                list.Add(bytes);
            }
            Require(reader.BaseStream.ReadByte() == -1, "trailing data");
            return list;
        }
    }

    static string State(Career c)
    {
        string matches = Digest(w => {
            foreach (var sheet in c.OfficialSheets) { w.Write(sheet.Length); w.Write(sheet); }
            foreach (var row in c.Standings())
            {
                w.Write(row.Club); w.Write(row.Played); w.Write(row.Points); w.Write(row.For); w.Write(row.Against);
            }
            Xml(w, c.VhlGames); Xml(w, c.VhlStats); Xml(w, c.JuniorGames41); Xml(w, c.JuniorStats41);
        });
        string rosters = Digest(w => {
            var ids = new HashSet<string>();
            foreach (var group in new[] { c.Players, c.Farm, c.Independent41, c.Youth41 })
            {
                w.Write(group.Count);
                foreach (var p in group)
                {
                    Require(ids.Add(p.Id), "duplicate ID " + p.Id);
                    w.Write(p.Id); w.Write(p.Team); w.Write(p.AffiliateId); w.Write(p.Wage);
                    w.Write(p.Overall); w.Write(p.Years); w.Write(p.Retired);
                }
            }
        });
        string finances = Digest(w => { Xml(w, c.Accounts); Xml(w, c.Cash); });
        return string.Join(";", c.Day, c.PendingFixtures, c.OfficialSheets.Count, matches, rosters, finances);
    }

    static void DamageTests(string dir, string slot, Career c)
    {
        byte[] original = File.ReadAllBytes(slot);
        bool failed = false;
        using (File.Open(slot, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            try { Saves.Write(c, slot); }
            catch (IOException) { failed = true; }
        }
        Require(failed && File.ReadAllBytes(slot).SequenceEqual(original), "replacement of locked slot");
        Require(!Directory.EnumerateFiles(dir, "*.tmp").Any(), "temporary file left behind");
        string broken = Path.Combine(dir, "bad.xml");
        for (int n = 0; n < 2; ++n)
        {
            if (n == 0) File.WriteAllBytes(broken, original.Take(original.Length / 2).ToArray());
            else
            {
                File.WriteAllBytes(broken, original);
                using (var zip = ZipFile.Open(broken, ZipArchiveMode.Update))
                using (var part = zip.GetEntry("sheets.bin").Open()) part.WriteByte(0);
            }
            failed = false;
            try { Saves.Read(broken); }
            catch (InvalidDataException) { failed = true; }
            Require(failed, "broken slot accepted: " + n);
        }
        Require(State(Saves.Read(slot)) == State(c), "last good slot cannot be restored");
    }

    static void Check(string input, bool packed, string output)
    {
        string version = packed ? "041" : "040";
        string before = Hash(File.ReadAllBytes(input));
        var sheets = SampleSheets(input, packed);
        string dir = Directory.CreateDirectory(Path.Combine(output, version)).FullName;
        string slot = Path.Combine(dir, "scratch.xml");
        string backup = slot + ".pre-041.bak";
        File.Copy(input, slot);
        var c = Saves.Read(slot);
        Require(before == Hash(File.ReadAllBytes(slot)) && !File.Exists(backup), "non-passive load");
        string original = State(c);
        Saves.Write(c, slot);
        if (!packed)
        {
            Require(before == Hash(File.ReadAllBytes(backup)), "lost 0.40 backup");
            Require(State(Saves.Read(backup)) == original, "backup does not restore 0.40");
        }
        var copy = Saves.Read(slot);
        Require(copy.CareerName == c.CareerName && copy.SaveLabel == c.SaveLabel && copy.DelegateDepth, "slot metadata");
        Require(copy.Games.Where(g => g.Stage > 0 && g.FrameCount > 0).All(g => g.FramesParked), "eager replay");
        CheckHistory(copy, sheets, packed);
        Require(State(copy) == original, "first round trip: " + original + " => " + State(copy));
        DamageTests(dir, slot, copy);
        int target = copy.Schedule(copy.SeasonYear).Where(f => f.Day > copy.Day).Min(f => f.Day);
        while (copy.Day < target) copy.AdvanceToward(target);
        Require(copy.PendingFixtures && copy.OfficialSheets.Count == sheets.Count, "did not stop before fixtures");
        Saves.Write(copy, slot);
        var pending = Saves.Read(slot);
        Require(State(pending) == State(copy) && pending.PendingFixtures, "pending fixtures lost");
        int scheduled = copy.Schedule(copy.SeasonYear).Count(f => f.Day == target);
        pending.Advance();
        Require(!pending.PendingFixtures && pending.Day == target && pending.OfficialSheets.Count == sheets.Count + scheduled,
            "fixtures not played exactly once");
        for (int i = 0; i < 6; ++i) pending.Advance();
        while (c.Day < target + 6) c.Advance();
        Require(State(c) == State(pending), "reloading changed continuation: " + State(c) + " vs " + State(pending));
        Saves.Write(pending, slot);
        string portable = Path.Combine(output, "portable" + version + ".xml");
        File.Copy(slot, portable);
        var last = Saves.Read(portable);
        Require(last.Day == target + 6 && State(last) == State(pending), "portable save changed");
        if (!packed) Require(before == Hash(File.ReadAllBytes(backup)), "overwritten 0.40 backup");
        Require(before == Hash(File.ReadAllBytes(input)), "source touched");
        File.WriteAllLines(Path.Combine(output, version + ".txt"), new[] { original, State(last) });
        Console.WriteLine("OK {0} → day {1} stop, {2} fixtures, day {3} after continue, {4} games; locked, short, damaged, rollback", version, target, scheduled, last.Day, last.OfficialSheets.Count);
    }

    // Include real UI statistics for each season, club and stage. Recalculate before
    // opening the replays so that the lazy path cannot hide missing archive fields.
    static string HistoryStats(Career c)
    {
        return Digest(w => {
            Xml(w, c.PastSeasons);
            foreach (var book in c.PastSeasons)
            {
                foreach (var row in c.Standings(book.Year))
                {
                    w.Write(row.Club); w.Write(row.Played); w.Write(row.Points); w.Write(row.Wins);
                    w.Write(row.Overtime); w.Write(row.Shootouts); w.Write(row.For); w.Write(row.Against);
                }
                foreach (int team in Hockey.Teams)
                foreach (bool cup in new[] { false, true })
                {
                    var t = c.TeamStats41(team, book.Year, cup);
                    w.Write(t.Team); w.Write(t.Games); w.Write(t.Goals); w.Write(t.Against); w.Write(t.Shots);
                    w.Write(t.Overtime); w.Write(t.Regulation); w.Write(t.RegAgainst); w.Write(t.Chances);
                    w.Write(t.GoalsPP); w.Write(t.ChancesAgainst); w.Write(t.ConcededPP); w.Write(t.GoalsSH);
                    w.Write(t.AgainstSH); w.Write(t.PowerTime); w.Write(t.KillTime);
                    foreach (bool pairs in new[] { false, true })
                    {
                        var lines = c.LineStats41(team, book.Year, cup, pairs);
                        w.Write(lines.Length);
                        foreach (var line in lines)
                        {
                            foreach (string id in line.Ids) w.Write(id);
                            foreach (string name in line.Names) w.Write(name);
                            w.Write(line.Games); w.Write(line.Seconds); w.Write(line.Scored); w.Write(line.Against);
                            w.Write(line.Shots); w.Write(line.Faced); w.Write(line.RecentSeconds);
                            w.Write(line.PreviousSeconds); w.Write(line.RecentScored); w.Write(line.PreviousScored);
                        }
                    }
                }
            }
        });
    }

    static void Archive(string file, string dir, bool migrate)
    {
        if (Directory.Exists(dir)) throw new IOException("Use a fresh archive-check folder");
        Directory.CreateDirectory(dir);
        string slot = Path.Combine(dir, "career.xml");
        File.Copy(file, slot);
        var c = Saves.Read(slot);
        Require(c.Club == 0 && c.BargainingSeed == 42191 && c.DelegateDepth && c.PastSeasons.Count == 5 &&
            c.Day == Career.August(2031) && c.OfficialSheets.Count == 4147, "need original 0.41 SKA five-year control");
        string initial = State(c);
        if (migrate)
        {
            Saves.Write(c, slot);
            string moved = Path.Combine(Directory.CreateDirectory(Path.Combine(dir, "moved")).FullName, "portable.xml");
            using (var zip = ZipFile.OpenRead(slot))
                Require(zip.GetEntry("calendar-g1.bin") != null, "missing G1 index");
            File.Copy(slot, moved);
            c = Saves.Read(moved);
            Require(initial == State(c), "migration changed league data");
        }
        var games = c.Games.Where(g => g.Stage > 0).ToArray();
        Require(games.Length == c.OfficialSheets.Count && games.All(g => g.FramesParked), "lazy frame state");
        var stats = HistoryStats(c);
        Require(games.All(g => g.FramesParked), "stats opened frames");
        Console.WriteLine("OK history of {0} seasons, {1} clubs; SHA256 {2}", c.PastSeasons.Count, Hockey.Teams.Count(), stats);
        string report = Path.Combine(dir, "replays.csv");
        long count = 0;
        using (var lines = new StreamWriter(report, false, new UTF8Encoding(true)))
        {
            lines.WriteLine("Index;Day;Home;Away;Frames;ProtocolSHA256;FramesSHA256");
            for (int i = 0; i < games.Length; ++i)
            {
                var game = games[i];
                string signature = Replay(game);
                count += game.FrameCount;
                string row = string.Join(";", i, game.Day, game.Home, game.Away, game.FrameCount, signature);
                lines.WriteLine(row);
                if (i == 0 || i == games.Length / 2 || i == games.Length - 1)
                {
                    Require(game.FramesParked && signature == Replay(game), "reopened game " + i);
                    Console.WriteLine("OK replay " + row);
                }
            }
        }
        var digest = Hash(File.ReadAllBytes(report));
        Console.WriteLine("OK {0} signed matches, {1} frames; SHA256 {2}", games.Length, count, digest);
        int target = c.Schedule(c.SeasonYear).Min(f => f.Day);
        while (c.Day < target) c.Advance();
        Require(c.OfficialSheets.Count == games.Length + c.Schedule(c.SeasonYear).Count(f => f.Day == target), "next season");
        string continued = State(c);
        File.WriteAllLines(Path.Combine(dir, "state.txt"), new[] { initial, stats, digest, continued });
        if (migrate) Saves.Write(c, Path.Combine(dir, "continued.xml"));
        Console.WriteLine("OK first matchday of season 6, day {0}, games {1}", c.Day, c.OfficialSheets.Count);
    }

    static int Main(string[] args)
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            if (args.Length == 3 && (args[0] == "--origin" || args[0] == "--migrate"))
            {
                Archive(args[1], args[2], args[0] == "--migrate");
                return 0;
            }
            if (args.Length == 2 && args[0] == "--restore")
            {
                var c = Saves.Read(Path.Combine(args[1], "continued.xml"));
                Require(State(c) == File.ReadAllLines(Path.Combine(args[1], "state.txt")).Last(), "rollback long save");
                c.Advance();
                Console.WriteLine("OK original reader continued G1 career to day {0}, {1} games", c.Day, c.OfficialSheets.Count);
                return 0;
            }
            if (args.Length == 2 && args[0] == "--rollback")
            {
                foreach (string version in new[] { "040", "041" })
                {
                    var c = Saves.Read(Path.Combine(args[1], "portable" + version + ".xml"));
                    Require(State(c) == File.ReadAllLines(Path.Combine(args[1], version + ".txt")).Last(), "rollback " + version);
                    c.Advance();
                    Console.WriteLine("OK 0.41 reader after G1 ({0} → day {1})", version, c.Day);
                }
                return 0;
            }
            if (args.Length != 3 || Directory.Exists(args[2]))
                throw new ArgumentException("Expected 0.40.xml 0.41.xml fresh-output-directory");
            Check(args[0], false, args[2]);
            Check(args[1], true, args[2]);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
