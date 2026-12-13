using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static class TestLines
{
    static void Check(bool ok, string issue)
    {
        if (!ok) throw new Exception(issue);
    }

    static void Verify(Career career, string[] forward, string[] defence)
    {
        Check(career.DepthChart("Нападающий").Skip(9).Take(3).Select(p => p.Id).SequenceEqual(forward), "depth chart F");
        Check(career.DepthChart("Защитник").Skip(4).Take(2).Select(p => p.Id).SequenceEqual(defence), "depth chart D");
        var squad = career.ClubSelection();
        Check(squad.All.Distinct().Count() == squad.All.Count(), "duplicate in match roster");
        Check(squad.All.Count(career.IsForeign) <= 5, "foreign player limit");
        var match = career.CreateMatch(0, 1, new[]{career.SystemFor(0), career.SystemFor(1)}, new Player[2], true, 7741);
        Check(match.Squad.Where(p => p.Side == 0 && !p.Goalie && !p.Defender).OrderBy(p => p.Order)
            .Skip(9).Take(3).Select(p => p.Id).SequenceEqual(forward), "match F");
        Check(match.Squad.Where(p => p.Side == 0 && !p.Goalie && p.Defender).OrderBy(p => p.Order)
            .Skip(4).Take(2).Select(p => p.Id).SequenceEqual(defence), "match D");
        Console.WriteLine("OK - line and pair simultaneously used in depth chart and match");
    }

    [STAThread]
    static void Main()
    {
        var c = Career.New(0, 42191);
        var initial = c.ClubSelection();
        string[] f = initial.Forwards.Skip(9).Take(3).Reverse().Select(p => p.Id).ToArray();
        string[] d = initial.Defenders.Skip(4).Take(2).Reverse().Select(p => p.Id).ToArray();
        c.ProposeLine(false, 1, new[] { f[0], f[1], f[0] });
        c.ProposeLine(false, 1, new[] { f[0], d[1], f[2] });
        c.ProposeLine(true, 4, d);
        c.ProposeLine(false, 1, new[] { f[0], f[1], "unknown" });
        var test = c.Players.Single(p => p.Id == f[0]);
        test.ReturnDay = c.Day + 1;
        c.ProposeLine(false, 4, f);
        test.ReturnDay = 0;
        Check(c.CurrentAgreement(false) == null && c.CurrentAgreement(true) == null, "invalid line consumed cooldown");
        Console.WriteLine(c.ProposeLine(false, 4, f));
        Console.WriteLine(c.ProposeLine(true, 3, d));
        Check(c.ForwardLine.Accepted && c.DefencePair.Accepted, "accept similar group");
        c.ProposeLine(false, 3, f);
        Verify(c, f, d);
        string file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            Saves.Write(c, file);
            c = Saves.Read(file);
            Verify(c, f, d);
        }
        finally { File.Delete(file); }
        var skater = c.Players.Single(p => p.Id == f[0]);
        skater.ReturnDay = c.Day + 1;
        Check(!c.ClubSelection().All.Contains(skater), "injured selected");
        Console.WriteLine(c.LineStatus(false, c.ClubSelection()));
        c.Day++;
        Verify(c, f, d);
        skater.TwoWay = true;
        Console.WriteLine(c.SendDown(skater, c.ReserveClub(c.Club)));
        Check(c.ForwardLine == null, "farm transition left plan");
        Check(c.CurrentAgreement(true) != null, "farm transition cancelled unrelated plan");
        c.WithdrawLine(true);
        Check(c.CurrentAgreement(true) == null, "withdraw");

        c = Career.New(0, 42191);
        var weak = c.ClubSelection().Forwards.Take(3).ToArray();
        foreach (var p in weak) {
            p.Overall = 25;
            for (int i = 0; i < p.Attributes.Length; i++) p.Attributes[i] = 25;
        }
        var before = c.ClubSelection().Forwards;
        Console.WriteLine(c.ProposeLine(false, 1, weak.Select(p => p.Id).ToArray()));
        Check(c.ForwardLine != null && !c.ForwardLine.Accepted, "poor group approved");
        Check(c.ClubSelection().Forwards.SequenceEqual(before), "rejection changed roster");
        c.Day += 6;
        Check(c.CurrentAgreement(false) != null, "early expiration");
        c.Day++;
        Check(c.CurrentAgreement(false) == null, "late expiration");
        Console.WriteLine("OK - validations, simultaneous plans, XML, injury, return, transfer, withdrawal, denial, expiration");
    }
}
