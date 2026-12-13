// Check the actual release assembly in a separate Framework process per build.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Security.Cryptography;

class LineResources32
{
    static void Check(bool ok, string issue) { if (!ok) throw new InvalidDataException(issue); }

    static void Verify(Assembly game, string name, bool expected, string hash)
    {
        using (var resource = game.GetManifestResourceStream(name))
        {
            Check((resource != null) == expected, name + " presence");
            if (resource == null) return;
            using (var sha = SHA256.Create())
                Check(BitConverter.ToString(sha.ComputeHash(resource)).Replace("-", "") == hash, name + " hash");
        }
    }

    static void Main(string[] args)
    {
        var a = Assembly.LoadFrom(Path.GetFullPath(args[0]));
        bool positions = args[1].Contains("P"), sides = args[1].Contains("S");
        Verify(a, "PublicPositions32.csv", positions, "27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA");
        Verify(a, "OpeningSides32.dat", sides, "D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443");
        Check(a.GetType("HockeyOffice.LineEditor32") != null && a.GetType("OpeningTrial") == null, "release types");
        var type = a.GetType("HockeyOffice.Career");
        var game = type.GetMethod("New", new[] {typeof(int)}).Invoke(null, new object[] { 0 });
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var view = type.GetMethod("View31", flags);
        var squad = type.GetMethod("ClubSelection", flags).Invoke(game, null);
        var unit = ((IEnumerable)squad.GetType().GetField("Forwards", flags).GetValue(squad)).Cast<object>().Take(3);
        var ids = unit.Select(x => (string)x.GetType().GetField("Id").GetValue(x)).ToArray();
        var pick = a.GetType("HockeyOffice.LineAdvice32").GetMethod("Review", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { game, squad, false, 1, ids, new bool[3] });
        Check(pick != null, "no advice");
        int seen = 0, missing = 0;
        foreach (object p in (IEnumerable)type.GetField("Players").GetValue(game))
        {
            int club = (int)p.GetType().GetField("Team").GetValue(p);
            if (club < 0) continue;
            type.GetField("Club").SetValue(game, club);
            object card = view.Invoke(game, new object[] { p });
            if ((string)card.GetType().GetField("Hand").GetValue(card) == "?") missing++;
            seen++;
        }
        Check(seen == 554 && missing == (positions ? (sides ? 4 : 12) : 554), "unknown sides " + missing);
        Console.WriteLine("PASS EXE resources {0}, cards={1}, unknown={2}, suggestion OK", args[1], seen, missing);
    }
}
