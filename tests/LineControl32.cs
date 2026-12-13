using System;
using System.IO;
using System.Linq;
using System.Text;
using HockeyOffice;

// Compiles unmodified against Opening v2. Output is aggregate only.
internal static class LineControl32
{
    internal static string Row(Career game)
    {
        int team = game.Club;
        var s = game.ClubSelection();
        var ids = s.All.Select(p => p.Id).ToArray();
        if (ids.Distinct().Count() != ids.Length || s.All.Select(ForeignQuota.Key).Distinct().Count() != ids.Length ||
            s.All.Any(p => p.Team != team || p.ReturnDay > game.Day || p.Retired || p.InSystem) ||
            s.Forwards.Length > 12 || s.Defenders.Length > 6 || s.Keepers.Length > 2 ||
            (ForeignQuota.Applies(team) && (s.All.Count(game.IsForeign) > 5 || s.Keepers.Count(game.IsForeign) > 1)))
            throw new InvalidDataException("Illegal automatic squad " + team);
        int away = (team + 1) % 22;
        var g = game.CreateMatch(team, away, new[] { game.Style, game.SystemFor(away) }, new Player[2], true, 42191);
        if (!ids.SequenceEqual(g.Squad.Where(p => p.Side == 0).Select(p => p.Id)))
            throw new InvalidDataException("Mismatch in game " + team);
        while (g.NextPeriod()) {}
        return string.Join(",", team, s.Forwards.Length, s.Defenders.Length, s.Keepers.Length,
            OpeningControl.Hash(Encoding.UTF8.GetBytes(string.Join("|", ids))), OpeningControl.Hash(Saves.PackOfficial41(g)));
    }

    public static void Main(string[] args)
    {
        using (var file = new StreamWriter(args[0], false, new UTF8Encoding(false)))
        {
            file.WriteLine("team,forwards,defenders,keepers,roster_sha256,match_sha256");
            foreach (int team in Hockey.Teams) file.WriteLine(Row(Career.New(team, 42191)));
        }
        Console.WriteLine("PASS " + Hockey.Teams.Count() + " clubs, automatic squads and packed matches");
    }
}
