using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml.Serialization;
using HockeyOffice;

// Same verifier and same gameplay calls in two separate processes. The fixture
// and executable live outside the game save directory. No instrumentation in Advance.
internal static partial class VerifyCompact
{
    const int Days = 42;

    static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidDataException(reason);
    }

    static string Hash(Action<BinaryWriter> write)
    {
        using (var sha = new SHA256CryptoServiceProvider())
        using (var stream = new CryptoStream(Stream.Null, sha, CryptoStreamMode.Write))
        using (var buffer = new BufferedStream(stream, 65536))
        using (var w = new BinaryWriter(buffer, Encoding.UTF8))
        {
            write(w);
            w.Flush();
            stream.FlushFinalBlock();
            return BitConverter.ToString(sha.Hash).Replace("-", "");
        }
    }

    static void Xml<T>(BinaryWriter w, T obj)
    {
        w.Flush();
        new XmlSerializer(typeof(T)).Serialize(w.BaseStream, obj);
    }

    static void Strings(BinaryWriter w, string[] cells)
    {
        w.Write(cells == null ? -1 : cells.Length);
        if (cells != null) foreach (string s in cells) w.Write(s ?? "");
    }

    static void Numbers(BinaryWriter w, int[] cells)
    {
        w.Write(cells == null ? -1 : cells.Length);
        if (cells != null) foreach (int i in cells) w.Write(i);
    }

    static void Scores(BinaryWriter w, PeriodGame[] games)
    {
        foreach (var m in games)
        {
            w.Write(m.Day); w.Write(m.Home); w.Write(m.Visitors); w.Write(m.Stage);
            w.Write(m.Period); w.Write(m.Forfeit); w.Write(m.OvertimeSeconds); w.Write(m.Shootout);
            Numbers(w, m.Score); Numbers(w, m.Regulation); Numbers(w, m.MatchPoints);
            Numbers(w, m.PowerGoals); Numbers(w, m.ShortGoals); Numbers(w, m.PowerSeconds);
            Numbers(w, m.Penalties); Strings(w, m.MatchCoaches);
            w.Write(m.PowerHome41); w.Write(m.PowerAway41);
            w.Write(m.TeamShotsG1(0)); w.Write(m.TeamShotsG1(1));
        }
    }

    // Hash individual rows rather than just season totals. The slot number matters:
    // Units41 refers to the signed squad order, including holes for unused players.
    static void Players(BinaryWriter w, PeriodGame[] games)
    {
        foreach (var m in games)
        {
            w.Write(m.Day); w.Write(m.Home); w.Write(m.Visitors);
            var squad = m.Squad;
            for (int i = 0; i < squad.Count; ++i)
            {
                var p = squad[i];
                if (!p.Played) continue;
                w.Write(i); w.Write(p.Id); w.Write(p.Name); w.Write(p.Side);
                w.Write(p.Goalie); w.Write(p.Defender); w.Write(p.WinningShootout);
                w.Write(p.Goals); w.Write(p.Assists); w.Write(p.Shots); w.Write(p.Minutes);
                w.Write(p.Against); w.Write(p.Saves); w.Write(p.IceSeconds);
                w.Write(p.PPG41); w.Write(p.SHG41); w.Write(p.PowerSeconds);
                w.Write(p.KillSeconds); w.Write(p.BodyChecks);
                // The profile uses a different path in the G1 index.
                var row = m.AppearancesG1(p.Id).Single(a => a.Side == p.Side);
                Check(row.Goals == p.Goals && row.Assists == p.Assists && row.Shots == p.Shots &&
                    row.Minutes == p.Minutes && row.Against == p.Against && row.Saves == p.Saves &&
                    row.IceSeconds == p.IceSeconds && row.PowerSeconds == p.PowerSeconds &&
                    row.KillSeconds == p.KillSeconds && row.WinningShootout == p.WinningShootout &&
                    row.BodyChecks == p.BodyChecks, "profile mismatch " + p.Id + " day " + m.Day);
            }
            w.Write(-1);
        }
    }

    static void Table(BinaryWriter w, Career c, int year)
    {
        Xml(w, c.Bracket(year));
        foreach (var t in c.Standings(year))
        {
            w.Write(t.Club); w.Write(t.Played); w.Write(t.Points); w.Write(t.Wins);
            w.Write(t.Overtime); w.Write(t.Shootouts); w.Write(t.For); w.Write(t.Against); w.Write(t.DrawLot);
        }
    }

    static void Teams(BinaryWriter w, Career c, int year, bool cup)
    {
        foreach (int last in new[] { 0, 10, 5 })
        foreach (int club in Hockey.Teams)
        {
            var t = c.TeamStats41(club, year, cup, last);
            w.Write(t.Team); w.Write(t.Games); w.Write(t.Goals); w.Write(t.Against); w.Write(t.Shots);
            w.Write(t.Overtime); w.Write(t.Regulation); w.Write(t.RegAgainst); w.Write(t.Chances);
            w.Write(t.GoalsPP); w.Write(t.ChancesAgainst); w.Write(t.ConcededPP); w.Write(t.GoalsSH);
            w.Write(t.AgainstSH); w.Write(t.PowerTime); w.Write(t.KillTime);
        }
    }

    static void Lines(BinaryWriter w, Career c, int year, bool cup, bool pairs)
    {
        foreach (int last in new[] { 0, 10, 5 })
        foreach (int club in Hockey.Teams)
        {
            var units = c.LineStats41(club, year, cup, pairs, last);
            w.Write(units.Length);
            foreach (var u in units)
            {
                Strings(w, u.Ids); Strings(w, u.Names);
                w.Write(u.Games); w.Write(u.Seconds); w.Write(u.Scored); w.Write(u.Against);
                w.Write(u.Shots); w.Write(u.Faced); w.Write(u.RecentSeconds); w.Write(u.PreviousSeconds);
                w.Write(u.RecentScored); w.Write(u.PreviousScored);
            }
        }
    }

    static void Selection(BinaryWriter w, Career c)
    {
        w.Write(c.Day);
        foreach (var p in c.Players.Where(p => p.Team >= 0 && !p.Retired))
        {
            w.Write(p.Team); w.Write(p.Id); w.Write(c.RecentSelection(p, p.Team));
        }
    }

    // Select the union independently. The 0.41.2 historical check uses only
    // closed seasons. The rolling check covers the entire calendar.
    static int Retained(BinaryWriter w, Career c, int opening)
    {
#if ROLLING_STUDY
        var closed = c.Games.Where(m => m.Period == 3 || m.Forfeit).ToArray();
#else
        var closed = c.Games.Where(m => m.Day < opening && m.Period == 3).ToArray();
#endif
        var keep = new HashSet<PeriodGame>();
        foreach (var team in Hockey.Teams)
            keep.UnionWith(closed.Reverse().Where(m => m.Home == team || m.Visitors == team).Take(5));
        foreach (var m in closed)
        {
#if VERIFY_COMPACT
            Check(m.SummaryOnly != keep.Contains(m), "incorrect last-five retention on " + m.Day);
#endif
            if (!keep.Contains(m)) continue;
            bool parked = m.FramesParked;
            if (m.Stage > 0) Check(Saves.IsSheet41(m.ArchivedSheet), "missing retained HS41");
            byte[] frames = m.PositionFrames;
            Check(frames.Length == m.FrameCount * PeriodGame.FrameSize, "retained frame count");
            w.Write(m.Day); w.Write(m.Home); w.Write(m.Visitors);
            Xml(w, m);
            w.Write(frames.Length); w.Write(frames);
            if (parked) m.ParkReplay();
        }
        return keep.Count;
    }

    static void Report(StreamWriter file, string stage, Career c, int opening)
    {
        Action<int, string, Action<BinaryWriter>> add = (year, name, emit) =>
            file.WriteLine("{0};{1};{2};{3};{4}", stage, c.Day, year, name, Hash(emit));
        add(0, "selection", w => Selection(w, c));
        add(0, "accounts", w => { Xml(w, c.Accounts); Xml(w, c.Cash); });
        add(0, "khl", w => Xml(w, c.Players));
        add(0, "farm", w => { Xml(w, c.Farm); Xml(w, c.Independent41); Xml(w, c.Youth41); });
        add(0, "staff", w => { Xml(w, c.Staff); Xml(w, c.StaffDeals); Xml(w, c.StaffRecords); });
        add(0, "otherLeagues", w => {
            Xml(w, c.VhlGames); Xml(w, c.VhlStats); Xml(w, c.JuniorGames41); Xml(w, c.JuniorStats41);
        });
        add(0, "badges", w => Xml(w, c.Badges.Earned));
        int retained = 0, played = 0;
        add(0, "lastFive", w => retained = Retained(w, c, opening));
#if ROLLING_STUDY
        MoreChecks(c, add);
#else
        add(0, "newHS41", w => {
            foreach (var m in c.Games.Where(m => m.Stage > 0 && m.Day > opening))
            {
#if VERIFY_COMPACT
                Check(!m.SummaryOnly, "new match is compacted on " + m.Day);
#endif
                Check(Saves.IsSheet41(m.ArchivedSheet), "missing live HS41 on " + m.Day);
                w.Write(m.Day); w.Write(m.ArchivedSheet.Length); w.Write(m.ArchivedSheet);
                ++played;
            }
        });
        if (c.Day > opening)
            Check(played > 0 && played == c.Schedule(c.SeasonYear).Count(f => f.Day > opening && f.Day <= c.Day),
                "not all new regular fixtures were played");
#endif
        foreach (int year in c.PastSeasons.Select(b => b.Year).Concat(new[] { c.SeasonYear }))
        {
            var matches = c.SeasonMatches(year).ToArray();
            add(year, "table", w => Table(w, c, year));
            add(year, "scores", w => Scores(w, matches));
            add(year, "players", w => Players(w, matches));
            add(year, "honours", w => { foreach (var row in SeasonHonours.Rows(matches)) Strings(w, row); });
            add(year, "coaches", w => { foreach (var row in CoachImpact.Rows(matches)) Strings(w, row); });
            foreach (bool cup in new[] { false, true })
            {
                string prefix = cup ? "PO." : "REG.";
                add(year, prefix + "teams", w => Teams(w, c, year, cup));
                add(year, prefix + "lines", w => Lines(w, c, year, cup, false));
                add(year, prefix + "pairs", w => Lines(w, c, year, cup, true));
            }
        }
        file.Flush();
        Console.WriteLine("{0} day={1} official={2} newHS41={3} retained={4}", stage, c.Day, c.Games.Count(m => m.Stage > 0), played, retained);
    }

    static void Run(string dir)
    {
        string source = Path.Combine(dir, "source.xml"), save = Path.Combine(dir, "roundtrip.xml");
        string next = Path.Combine(dir, "continued.xml");
        if (File.Exists(save) || File.Exists(next)) throw new IOException("Fresh output directory required");
        using (var file = new StreamWriter(Path.Combine(dir, "hashes.csv"), false, new UTF8Encoding(true)))
        {
            file.WriteLine("Stage;Day;Year;Category;SHA256");
            var c = Saves.Read(source);
            int start = c.Day;
            Check(c.Club == 0 && c.PastSeasons.Count > 0 && start == Career.August(c.SeasonYear),
                "expected SKA career on 1 August with completed seasons");
            Report(file, "open", c, start);
            Saves.Write(c, save);
            c = Saves.Read(save);
            Report(file, "reload", c, start);
            string days = Hash(w => {
                for (int d = 1; d <= Days; ++d)
                {
                    c.Advance();
                    Check(c.Day == start + d, "unexpected day");
                    Selection(w, c);
                }
            });
            file.WriteLine("advance;{0};0;dailySelection;{1}", c.Day, days);
            Report(file, "day42", c, start);
            Saves.Write(c, next);
            c = Saves.Read(next);
            Report(file, "reload42", c, start);
        }
    }

    static int Main(string[] args)
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
#if ROLLING_STUDY
        try { Rolling(args); return 0; }
#else
        try { Run(args.Single()); return 0; }
#endif
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
