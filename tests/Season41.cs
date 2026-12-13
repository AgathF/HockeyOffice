// Study.exe 5 42191 <output-directory> [club=0] [delegateDepth=true] [keepSlots=false]
// One career, normal Advance() for every day. No edits to match results or player data.
// Snapshot league totals before 1 August, then save after the annual review.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using HockeyOffice;

internal static class Season41
{
    static string Csv(object value)
    {
        string s = value is double ? ((double)value).ToString("0.###") : Convert.ToString(value);
        return s.IndexOfAny(new[] {';', '"', '\r', '\n'}) < 0 ? s : "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    static double Rate(int n, int d) { return d <= 0 ? double.NaN : 1.0 * n / d; }
    static string Ratio(int n, int d, double factor = 1.0)
    {
        return d <= 0 ? "" : (Rate(n, d) * factor).ToString("0.###");
    }

    sealed class Output
    {
        readonly List<string> keys = new List<string>(), cells = new List<string>();
        internal void Add(string name, object value)
        {
            keys.Add(name);
            cells.Add(Csv(value));
        }
        internal void Flush(StreamWriter w)
        {
            if (w.BaseStream.Position <= 3) w.WriteLine(string.Join(";", keys));
            w.WriteLine(string.Join(";", cells));
            w.Flush();
        }
        internal void Games(string tag, PeriodGame[] raw)
        {
            var games = raw.Where(g => !g.Forfeit && g.Period == 3).ToArray();
            int n = games.Length, pp = games.Sum(g => g.PowerGoals.Sum());
            int chances = games.Sum(g => g.PowerHome41 + g.PowerAway41);
            int goals = games.Sum(g => g.Score.Sum() - (g.Shootout ? 1 : 0));
            Add(tag + "Fixtures", raw.Length);
            Add(tag + "Played", n);
            Add(tag + "Forfeit", raw.Count(g => g.Forfeit));
            Add(tag + "Goals", goals);
            Add(tag + "GoalsPerGame", Ratio(goals, n));
            Add(tag + "GoalsFirst60", Ratio(games.Sum(g => (g.Regulation ?? g.Score).Sum()), n));
            Add(tag + "ShotsPerGame", Ratio(games.Sum(g => g.Squad.Sum(p => p.Shots)), n));
            Add(tag + "Overtimes", games.Count(g => g.OvertimeSeconds > 0));
            Add(tag + "Shootouts", games.Count(g => g.Shootout));
            Add(tag + "PPGoals", pp);
            Add(tag + "Opportunities", chances);
            Add(tag + "OpportunitiesPerGame", Ratio(chances, n));
            Add(tag + "PPpct", Ratio(pp, chances, 100));
            Add(tag + "PKpct", Ratio(chances - pp, chances, 100));
            Add(tag + "SHGoals", games.Sum(g => g.ShortGoals.Sum()));
            Add(tag + "Fights", games.Sum(g => g.Fights));
            Add(tag + "Untracked", games.Count(g => g.PowerHome41 < 0));
        }
    }

    static IEnumerable Get(Career c, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var field = typeof(Career).GetField(name, flags);
        if (field != null) return field.GetValue(c) as IEnumerable;
        var prop = typeof(Career).GetProperty(name, flags);
        return prop == null ? null : prop.GetValue(c, null) as IEnumerable;
    }

    static int Count(Career c, string name)
    {
        var list = Get(c, name);
        return list == null ? -1 : list.Cast<object>().Count();
    }

    static int Mhl(Career c, int year, bool cup)
    {
        var games = Get(c, "JuniorGames41");
        if (games == null) return -1;
        return games.Cast<object>().Count(g => (int)g.GetType().GetField("Year").GetValue(g) == year &&
            ((int)g.GetType().GetField("Stage").GetValue(g) > 0) == cup);
    }

    static Player[] Roster(Career c)
    {
        return c.Players.Where(p => p.Team >= 0 && !p.Retired).ToArray();
    }

    static void RosterStats(Output row, string tag, Player[] players, int year)
    {
        row.Add(tag + "Players", players.Length);
        row.Add(tag + "OVR", players.Select(p => p.Overall).DefaultIfEmpty().Average());
        row.Add(tag + "OVRmax", players.Select(p => p.Overall).DefaultIfEmpty().Max());
        row.Add(tag + "86plus", players.Count(p => p.Overall >= 86));
        row.Add(tag + "90plus", players.Count(p => p.Overall >= 90));
        row.Add(tag + "U25stars", players.Count(p => p.AgeIn(year) <= 25 && p.Overall >= 86));
        row.Add(tag + "U22", players.Count(p => p.AgeIn(year) <= 22));
        row.Add(tag + "Age", players.Select(p => p.AgeIn(year)).DefaultIfEmpty().Average());
        for (int i = 0; i < 6; i++)
            row.Add(tag + "Attr" + (i + 1), players.Where(p => !p.IsGoalie41() && p.Attributes != null && p.Attributes.Length > i)
                .Select(p => p.Attributes[i]).DefaultIfEmpty().Average());
    }

    static bool IsGoalie41(this Player p) { return p.Position == "Вратарь"; }
    static readonly string[] Role = { "G", "D", "F" };
    static readonly int[] Need = { 2, 6, 12 };

    static void Run(Career c, int count, int seed, string directory, StreamWriter summary, StreamWriter clubs, StreamWriter progress, bool keepSlots)
    {
        var total = Stopwatch.StartNew();
        var file = Path.Combine(directory, "season.xml");
        for (int season = 0; season < count; ++season)
        {
            var clock = Stopwatch.StartNew();
            var days = new List<double>(366);
            int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2);
            int year = c.SeasonYear, first = Career.August(year), end = Career.August(year + 1);
            int emergency = c.EmergencyCalls, calls = c.FarmCalls, sent = c.FarmSends;
            int filed = c.WaiversFiled, claimed = c.WaiversWon, retired = c.Retirements;
            int hires = c.StaffMoves, heads = c.HeadMoves, graduates = c.Graduates.Count;
            int[] min = { 100, 100, 100 }, fit = { 100, 100, 100 }, shortages = new int[3];
            int overCap = 0, belowFloor = 0, peak = 0, under = int.MaxValue;
            var row = new Output();
            row.Add("Seed", seed);
            row.Add("ManagedClub", c.Club);
            row.Add("DelegateDepth", c.DelegateDepth);
            row.Add("Clubs", Hockey.Teams.Count());
            row.Add("Year", year);
            RosterStats(row, "Opening", Roster(c), year);
            progress.WriteLine("START " + year + " " + DateTime.UtcNow.ToString("o"));
            while (c.Day < end - 1)
            {
                long tick = Stopwatch.GetTimestamp();
                c.Advance();
                days.Add((Stopwatch.GetTimestamp() - tick) * 1000.0 / Stopwatch.Frequency);
                if ((c.Day - first) % 30 == 0)
                {
                    string msg = year + " +" + (c.Day - first) + " days   " + clock.Elapsed.TotalSeconds.ToString("F1") +
                        " s   KHL " + c.SeasonMatches(year).Count(g => g.Stage > 0);
                    progress.WriteLine(msg);
                    Console.Error.WriteLine(msg);
                }
                var byTeam = Roster(c).ToLookup(p => p.Team);
                foreach (int t in Hockey.Teams)
                {
                    int pay = c.Payroll(t);
                    peak = Math.Max(peak, pay);
                    under = Math.Min(under, pay);
                    if (pay > c.SalaryCap) overCap++;
                    if (pay < c.SalaryFloor) belowFloor++;
                    for (int i = 0; i < 3; i++)
                    {
                        int registered = 0, healthy = 0;
                        foreach (var p in byTeam[t])
                        {
                            if (p.Position != Career.FarmRoles[i]) continue;
                            registered++;
                            if (p.ReturnDay <= c.Day) healthy++;
                        }
                        min[i] = Math.Min(min[i], registered);
                        fit[i] = Math.Min(fit[i], healthy);
                        if (healthy < Need[i]) shortages[i]++;
                    }
                }
            }
            var regular = c.SeasonMatches(year).Where(g => g.Stage == 1).ToArray();
            var playoffs = c.SeasonMatches(year).Where(g => g.Stage >= 2).ToArray();
            var final = c.Series.LastOrDefault(s => s.Stage == 5);
            int winner = final == null ? -1 : final.Champion();
            row.Add("Cup", winner < 0 ? "" : Hockey.Clubs[winner]);
            row.Games("REG", regular);
            row.Games("PO", playoffs);
            row.Add("VHLreg", c.VhlGames.Count(g => g.Year == year && g.Stage == 0));
            row.Add("VHLpo", c.VhlGames.Count(g => g.Year == year && g.Stage > 0));
            row.Add("MHLreg", Mhl(c, year, false));
            row.Add("MHLpo", Mhl(c, year, true));
            row.Add("Emergency", c.EmergencyCalls - emergency);
            row.Add("Callups", c.FarmCalls - calls);
            row.Add("Assignments", c.FarmSends - sent);
            row.Add("Waivers", c.WaiversFiled - filed);
            row.Add("Claims", c.WaiversWon - claimed);
            row.Add("Exchanges", c.News.Count(x => x.Day >= first && x.Day < end &&
                (x.Text.StartsWith("Обмен · ") || x.Text.StartsWith("Обмен: "))));
            row.Add("Transfers", c.News.Count(x => x.Day >= first && x.Day < end && x.Text.StartsWith("Переход · ")));
            for (int i = 0; i < 3; i++)
            {
                row.Add(Role[i] + "Min", min[i]);
                row.Add(Role[i] + "FitMin", fit[i]);
                row.Add(Role[i] + "Under" + Need[i] + "FitClubDays", shortages[i]);
            }
            var all = Roster(c);
            var rich = Hockey.Teams.OrderByDescending(c.AnnualSupport).Take(5).ToArray();
            var standings = c.Standings();
            row.Add("Rich5Stars", all.Count(p => rich.Contains(p.Team) && p.Overall >= 86));
            row.Add("Rich5Points", standings.Where(t => rich.Contains(t.Club)).Average(t => t.Points));
            row.Add("OtherPoints", standings.Where(t => !rich.Contains(t.Club)).Average(t => t.Points));
            row.Add("FloorM", c.SalaryFloor);
            row.Add("CapM", c.SalaryCap);
            row.Add("MinPayrollM", under);
            row.Add("MaxPayrollM", peak);
            row.Add("OverCapClubDays", overCap);
            row.Add("BelowFloorClubDays", belowFloor);
            row.Add("InDebt", Hockey.Teams.Count(t => c.Accounts[t].Debt > 0));
            row.Add("DebtRUB", c.Accounts.Sum(a => a.Debt));
            row.Add("NegativeCash", Hockey.Teams.Count(t => c.Money(t) < 0));
            row.Add("CashRUB", Hockey.Teams.Sum(c.Money));
            int mismatches = 0;
            foreach (var team in standings)
            {
                int t = team.Club;
                c.Reconcile(t);
                var account = c.Accounts[t];
                if (account.OpeningMillions * 1000000L + account.Journal.Sum(j => j.Net) != c.Money(t)) mismatches++;
                var p = all.Where(x => x.Team == t).ToArray();
                var log = account.Journal.Where(j => j.Day >= first && j.Day < end).ToArray();
                var tr = new Output();
                tr.Add("Seed", seed);
                tr.Add("ManagedClub", c.Club);
                tr.Add("Year", year);
                tr.Add("Club", Hockey.Clubs[t]);
                tr.Add("Head", c.HeadName(t));
                tr.Add("StaffPP", c.Staff[t].PowerPlay);
                tr.Add("StaffPK", c.Staff[t].PenaltyKill);
                tr.Add("StaffGoalie", c.Staff[t].Goalkeeping);
                tr.Add("StaffPsychology", c.Staff[t].Psychology);
                var totals = c.TeamStats41(t, year, false);
                tr.Add("RegularPPpct", Ratio(totals.GoalsPP, totals.Chances, 100));
                tr.Add("RegularPKpct", Ratio(totals.ChancesAgainst - totals.ConcededPP, totals.ChancesAgainst, 100));
                tr.Add("Played", team.Played);
                tr.Add("Points", team.Points);
                tr.Add("WonCup", t == winner ? 1 : 0);
                tr.Add("Team", t);
                tr.Add("Rich5", rich.Contains(t) ? 1 : 0);
                tr.Add("SupportRUB", c.AnnualSupport(t));
                tr.Add("CashRUB", c.Money(t));
                tr.Add("DebtRUB", account.Debt);
                tr.Add("PayrollM", c.Payroll(t));
                tr.Add("PayrollPaidRUB", log.Sum(j => j.Salary));
                tr.Add("TicketsRUB", log.Sum(j => j.Tickets));
                tr.Add("Crowd", log.Sum(j => j.Crowd));
                tr.Add("StaffCostRUB", log.Sum(j => j.StaffCost));
                tr.Add("NetRUB", log.Sum(j => j.Net));
                for (int i = 0; i < 3; i++) tr.Add(Role[i], p.Count(x => x.Position == Career.FarmRoles[i]));
                RosterStats(tr, "Closing", p, year);
                tr.Flush(clubs);
            }
            row.Add("BalanceMismatch", mismatches);
            row.Add("PreReviewWallSeconds", clock.Elapsed.TotalSeconds);
            long transition = Stopwatch.GetTimestamp();
            c.Advance();
            double augustMs = (Stopwatch.GetTimestamp() - transition) * 1000.0 / Stopwatch.Frequency;
            days.Add(augustMs);
            double runMs = days.Sum();
            row.Add("SimulationSeconds", runMs / 1000.0);
            row.Add("Days", days.Count);
            row.Add("DayMeanMs", runMs / days.Count);
            row.Add("MsPerKHLMatch", runMs / (regular.Length + playoffs.Length));
            days.Sort();
            row.Add("DayMedianMs", (days[(days.Count - 1) / 2] + days[days.Count / 2]) / 2);
            row.Add("DayP95Ms", days[(int)Math.Ceiling(days.Count * .95) - 1]);
            row.Add("AugustMs", augustMs);
            row.Add("ArchiveCount", c.Games.Count(g => g.Stage > 0));
            row.Add("GC0", GC.CollectionCount(0) - gc0);
            row.Add("GC2", GC.CollectionCount(2) - gc2);
            using (var proc = Process.GetCurrentProcess()) {
                row.Add("WorkingSetBytes", proc.WorkingSet64);
                row.Add("PeakWorkingSetBytes", proc.PeakWorkingSet64);
            }
            if (c.SeasonYear != year + 1 || c.Day != end) throw new Exception("Season transition failed " + year);
            row.Add("Retired", c.Retirements - retired);
            row.Add("StaffGraduates", c.Graduates.Count - graduates);
            row.Add("StaffMoves", c.StaffMoves - hires);
            row.Add("HeadMoves", c.HeadMoves - heads);
            row.Add("HeadVacancies", Hockey.Teams.Count(t => !c.StaffDeals.Any(d => d.Club == t && d.Role == 0)));
            row.Add("Farm", c.Farm.Count);
            row.Add("Youth", Count(c, "Youth41"));
            row.Add("Independent", Count(c, "Independent41"));
            row.Add("Free", c.Players.Count(p => !p.Retired && p.Team < 0));
            row.Add("DuplicatePlayerIDs", c.Players.Concat(c.Farm).Concat((Get(c, "Youth41") ?? new Player[0]).Cast<Player>())
                .Concat((Get(c, "Independent41") ?? new Player[0]).Cast<Player>()).GroupBy(p => p.Id).Count(g => g.Count() > 1));
            RosterStats(row, "Next", Roster(c), c.SeasonYear);
            var save = Stopwatch.StartNew();
            Saves.Write(c, file);
            row.Add("SaveSeconds", save.Elapsed.TotalSeconds);
            row.Add("SaveBytes", new FileInfo(file).Length);
            if (keepSlots && season + 1 < count)
                File.Copy(file, Path.Combine(directory, "year-" + year + ".xml"), true);
            row.Add("WallSeconds", clock.Elapsed.TotalSeconds);
            row.Add("CumulativeSeconds", total.Elapsed.TotalSeconds);
            row.Flush(summary);
            string done = string.Format("{0} complete   {1} REG, {2} PO   {3} bytes   {4:F1} s", year, regular.Length, playoffs.Length, new FileInfo(file).Length, clock.Elapsed.TotalSeconds);
            progress.WriteLine(done);
            Console.WriteLine(done);
            if (regular.Length != c.Schedule(year).Length || winner < 0 || mismatches > 0)
                progress.WriteLine("WARNING incomplete calendar, no winner or journal discrepancy in " + year);
        }
    }

    public static void Main(string[] args)
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        int n = args.Length > 0 ? int.Parse(args[0]) : 5;
        int seed = args.Length > 1 ? int.Parse(args[1]) : 42191;
        string folder = Path.GetFullPath(args.Length > 2 ? args[2] : "study41");
        Directory.CreateDirectory(folder);
        using (var seasons = new StreamWriter(Path.Combine(folder, "seasons.csv"), false, new UTF8Encoding(true)))
        using (var clubs = new StreamWriter(Path.Combine(folder, "clubs.csv"), false, new UTF8Encoding(true)))
        using (var progress = new StreamWriter(Path.Combine(folder, "progress.log"), false, new UTF8Encoding(true)))
        {
            progress.AutoFlush = true;
            try
            {
                var c = Career.New(args.Length > 3 ? int.Parse(args[3]) : 0, seed);
                c.DelegateDepth = args.Length < 5 || bool.Parse(args[4]);
                progress.WriteLine("seasons={0} seed={1} club={2} depth={3} runtime={4} x64={5} os={6}",
                    n, seed, c.Club, c.DelegateDepth, Environment.Version, Environment.Is64BitProcess, Environment.OSVersion);
                Run(c, n, seed, folder, seasons, clubs, progress, args.Length > 5 && bool.Parse(args[5]));
            }
            catch (Exception ex) { progress.WriteLine(ex.ToString()); throw; }
        }
    }
}
