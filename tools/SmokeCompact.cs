// Load the distributed Windows executable. The normal Office constructor accepts
// a save-path delegate so the test never reads or writes the user's profile.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

internal static class SmokeCompact
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly DateTime Epoch = new DateTime(2026, 8, 1);
    static Type officeType;
    static string root, output;
    static volatile string step;

    static object Get(object obj, string name)
    {
        Type t = obj.GetType();
        var field = t.GetField(name, Flags);
        if (field != null) return field.GetValue(obj);
        var property = t.GetProperty(name, Flags);
        if (property == null) throw new MissingMemberException(t.FullName, name);
        return property.GetValue(obj, null);
    }

    static int Number(object obj, string name) { return (int)Get(obj, name); }
    static bool Summary(object match) { return (bool)Get(match, "SummaryOnly"); }
    static IEnumerable<object> Rows(object obj, string name) { return ((IEnumerable)Get(obj, name)).Cast<object>(); }
    static bool Empty(object obj, string name)
    {
        var items = (ICollection)Get(obj, name);
        return items == null || items.Count == 0;
    }
    static void Check(bool success, string issue)
    {
        if (!success) throw new InvalidDataException(step + ": " + issue);
    }

    static void Call(object obj, string name, params object[] args)
    {
        obj.GetType().GetMethod(name, Flags).Invoke(obj, args);
        Application.DoEvents();
    }

    static IEnumerable<Control> Controls(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (Control sub in Controls(child)) yield return sub;
        }
    }

    static Form Child(Action open)
    {
        var before = Application.OpenForms.Cast<Form>().ToArray();
        open();
        Application.DoEvents();
        return Application.OpenForms.Cast<Form>().Single(f => f.Visible && !before.Contains(f));
    }

    static Stopwatch Start(string name)
    {
        step = name;
        Console.WriteLine("START " + name);
        return Stopwatch.StartNew();
    }

    static void Finish(Stopwatch sw)
    {
        Application.DoEvents();
        Console.WriteLine("OK {0} {1} ms", step, sw.ElapsedMilliseconds);
    }

    static void Capture(Form f, string name)
    {
        f.BringToFront();
        f.Refresh();
        Application.DoEvents();
        using (var bitmap = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(bitmap, new Rectangle(0, 0, f.Width, f.Height));
            bitmap.Save(Path.Combine(output, name + ".png"), ImageFormat.Png);
        }
        Console.WriteLine("PNG {0} {1}x{2}", name, f.Width, f.Height);
    }

    static Form Open(string folder)
    {
        var clock = Start("Office " + folder);
        string dir = Directory.CreateDirectory(Path.Combine(root, folder)).FullName;
        Func<int,string> slot = i => Path.Combine(dir, "club-" + i + ".xml");
        var office = (Form)Activator.CreateInstance(officeType, Flags, null, new object[] {slot, null}, null);
        office.Show();
        Application.DoEvents();
        Check(Number(Get(office, "game"), "Club") == 0, "expected SKA");
        Check(Path.GetDirectoryName((string)Get(office, "activeSave")) == dir, "slot isolation");
        Finish(clock);
        return office;
    }

    static void Advance(Form office)
    {
        var game = Get(office, "game");
        int day = Number(game, "Day");
        var clock = Start("manual day and autosave " + day);
        ((Button)Get(office, "advanceDay")).PerformClick();
        do { Application.DoEvents(); }
        while (Number(game, "Day") == day && clock.ElapsedMilliseconds < 10000);
        Check(Number(game, "Day") == day + 1, "did not advance exactly one day");
        Finish(clock);
    }

    static string Archive(object game)
    {
        int season = Number(game, "SeasonYear");
        int until = (new DateTime(season, 8, 1) - Epoch).Days;
        Check(season >= 2028 && Number(game, "Day") >= until, "need a multi-season career");
        var closed = Rows(game, "Games").Where(m => Number(m, "Day") < until).ToArray();
        Check(closed.Length >= 748 * (season - 2026), "missing completed seasons");
        // A single rolling window across the entire archive. Friendlies and
        // technical results count. A match can appear in both clubs' windows.
        var recent = closed.Reverse().ToArray();
        var retained = new HashSet<object>(Enumerable.Range(0, 22).SelectMany(t => recent.Where(m =>
            Number(m, "Home") == t || Number(m, "Visitors") == t).Take(5)));
        foreach (var group in closed.GroupBy(m => Epoch.AddDays(Number(m, "Day")).AddMonths(-7).Year))
        {
            int keep = group.Count(retained.Contains);
            Console.WriteLine("Season {0}, full {1}, summaries {2}", group.Key, keep, group.Count() - keep);
        }
        var bytes = new StringBuilder();
        foreach (var m in closed)
        {
            Check(Summary(m) == !retained.Contains(m), "wrong last-five membership, day " + Number(m, "Day"));
            if (Summary(m))
                // Squad projects historical stats on demand. Check the real
                // backing lists rather than materialising that projection.
                Check(Number(m, "FrameCount") == 0 && Empty(m, "PositionFrames") &&
                    Empty(m, "events") && Empty(m, "squad"), "summary still contains a replay or protocol");
            else if (Number(m, "Stage") > 0 && !(bool)Get(m, "Forfeit"))
                Check(Number(m, "FrameCount") > 0, "missing retained replay");
            bytes.AppendLine(string.Join("|", Number(m, "Day"), Number(m, "Stage"), Number(m, "Home"),
                Number(m, "Visitors"), Score(m), Get(m, "Shootout"), Number(m, "OvertimeSeconds"),
                Summary(m), Number(m, "FrameCount")));
        }
        using (var sha = SHA256.Create())
        {
            string digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(bytes.ToString()))).Replace("-", "");
            Console.WriteLine("Closed games {0}, calendar SHA-256 {1}", closed.Length, digest);
            return digest;
        }
    }

    static string Score(object m)
    {
        int[] score = (int[])Get(m, "Score");
        return score[0] + ":" + score[1];
    }

    static void News(Form office, object game)
    {
        var clock = Start("news and date selection");
        var pages = (TabControl)Get(office, "pages");
        var days = (ComboBox)Get(office, "newsDay");
        var panel = ((LinkLabel)Get(office, "journal")).Parent;
        pages.SelectedIndex = 4;
        foreach (int offset in new[] { 0, 1, 0 })
        {
            days.SelectedIndex = offset;
            Application.DoEvents();
            int date = Number(game, "Day") - offset;
            string expected = string.Join("\r\n\r\n", Rows(game, "News").Where(n => Number(n, "Day") == date)
                .Reverse().Select(n => "•  " + Get(n, "Text")));
            if (expected.Length == 0) expected = "Событий за этот день пока нет.";
            var links = panel.Controls.OfType<LinkLabel>().ToArray();
            Check(string.Concat(links.Select(l => l.Text)) == expected, "daily news text");
            Check(links.All(l => l.Links.Count <= 30), "news link overflow");
            Console.WriteLine("Day {0}, blocks {1}, links {2}", date, links.Length, links.Sum(l => l.Links.Count));
        }
        Finish(clock);
        var zoom = (ComboBox)Get(office, "zoom");
        office.ClientSize = new Size(1040, 690);
        zoom.SelectedIndex = 1;
        Capture(office, "news-100");
        office.ClientSize = new Size(1280, 800);
        zoom.SelectedIndex = 2;
        Capture(office, "news-125");
        var past = Rows(game, "Games").First(m => Number(m, "Stage") > 0 && Summary(m));
        days.SelectedIndex = Number(game, "Day") - Number(past, "Day");
        Application.DoEvents();
        var picker = (ComboBox)Get(office, "newsResults");
        var action = (Button)Get(office, "newsResultButton");
        int index = Array.IndexOf(Rows(office, "newsMatches").ToArray(), past);
        Check(index >= 0 && picker.Visible && action.Visible, "no historical match in news");
        picker.SelectedIndex = index;
        using (var report = Child(() => action.PerformClick()))
        {
            Check(report.Name == "SeasonMatchSummary" && report.Text.Contains(Score(past)), "news report mismatch");
            Capture(report, "news-summary");
            report.Close();
        }
        days.SelectedIndex = 0;
        pages.SelectedIndex = 0;
    }

    static void History(Form office, object game)
    {
        var clock = Start("player history");
        int season = Number(game, "SeasonYear");
        // A summer promotion can be the new team's games leader with all
        // appearances in VHL. Choose an actual KHL regular in the closed year.
        int from = (new DateTime(season - 1, 8, 1) - Epoch).Days;
        int until = (new DateTime(season, 8, 1) - Epoch).Days;
        var played = Rows(game, "Games").Where(m => Number(m, "Day") >= from && Number(m, "Day") < until &&
            Number(m, "Stage") > 0 && !(bool)Get(m, "Forfeit"))
            .SelectMany(m => Rows(m,"Squad")).Where(s => (bool)Get(s,"Played"))
            .GroupBy(s => (string)Get(s,"Id")).ToDictionary(g => g.Key, g => g.Count());
        var player = Rows(game, "Players").Where(p => Number(p, "Team") == 0 && played.ContainsKey((string)Get(p, "Id")))
            .OrderByDescending(p => played[(string)Get(p, "Id")]).First();
        int expected = played[(string)Get(player, "Id")];
        Check(expected == Number(player,"LastSeasonGames"), "roster vs KHL appearances");
        using (var form = Child(() => Call(office, "OpenPlayerHistory", player)))
        {
            var table = Controls(form).OfType<ListView>().Single();
            var rows = table.Items.Cast<ListViewItem>().Where(r => r.Text == (season - 1) + "/" + season &&
                r.SubItems[2].Text == "Карьера" && (r.SubItems[3].Text == "РЧ" || r.SubItems[3].Text == "ПО"));
            int total = rows.Sum(r => int.Parse(r.SubItems[4].Text));
            if (total != expected)
                foreach(ListViewItem r in table.Items)
                    Console.WriteLine("History row " + string.Join("|",r.SubItems.Cast<ListViewItem.ListViewSubItem>().Take(5).Select(x=>x.Text)));
            Check(expected > 0 && total == expected, "player games " + total + " vs " + expected);
            Console.WriteLine("Player {0}, previous season {1} games", Get(player, "Id"), total);
            Finish(clock);
            Capture(form, "history");
            form.Close();
        }
    }

    static void Stats(Form office, int season)
    {
        var clock = Start("archived team statistics");
        using (var form = Child(() => Call(office, "OpenStats41")))
        {
            var years = Controls(form).OfType<ComboBox>().Single(c => c.Items.Count > 1 && c.Items[0].ToString().StartsWith(season + "/"));
            years.SelectedIndex = 1;
            Application.DoEvents();
            var table = Controls(form).OfType<ListView>().Single();
            Check(table.Items.Count == 22 && table.Items.Cast<ListViewItem>().All(r => r.SubItems[1].Text == "68"),
                "expected 22 clubs and 68 regular games per club");
            Finish(clock);
            Capture(form, "stats");
            form.Close();
        }
    }

    static void OpenMatch(ListView grid, ListViewItem row, bool summary, string name)
    {
        var clock = Start("calendar " + name);
        object m = row.Tag;
        string score = Score(m);
        Check(Summary(m) == summary && row.SubItems[3].Text.StartsWith(score), "calendar status or score");
        grid.SelectedItems.Clear();
        row.Selected = true;
        row.Focused = true;
        row.EnsureVisible();
        grid.Focus();
        Application.DoEvents();
        using (var form = Child(() => Call(grid, "OnDoubleClick", EventArgs.Empty)))
        {
            string text = string.Join("\n", Controls(form).Select(c => c.Text));
            var replay = Controls(form).OfType<Button>().SingleOrDefault(b => b.Text.Contains("повтор"));
            Check(text.Contains(score), "wrong final score " + score);
            if (summary)
            {
                Check(form.Name == "SeasonMatchSummary" && text.Contains("пяти последних матчей")
                    && text.Contains("Броски в створ"), "missing summary figures or archive explanation");
                Check((replay == null || !replay.Enabled) && !Controls(form).OfType<TrackBar>().Any(), "closed replay enabled");
                Check((form.Text + text).Contains(row.SubItems[1].Text) && (form.Text + text).Contains(row.SubItems[2].Text),
                    "wrong participants");
                Finish(clock);
                Capture(form, name);
            }
            else
            {
                Check(replay != null && replay.Enabled && !Empty(m, "Squad") && !Empty(m, "Events"), "missing protocol");
                int frames = Number(m, "FrameCount");
                Check(frames > 20 && ((byte[])Get(m, "PositionFrames")).Length == 48 * frames, "bad frames");
                Capture(form, name + "-report");
                using (var rink = Child(() => replay.PerformClick()))
                {
                    var bar = Controls(rink).OfType<TrackBar>().Single();
                    var board = Controls(rink).Single(c => c.GetType().Name == "RinkBoard");
                    Check(bar.Maximum == frames - 1 && Get(board, "Game") == m, "wrong game or replay length");
                    foreach (int frame in new[] { 0, frames / 2, frames - 1 })
                    {
                        bar.Value = frame;
                        Application.DoEvents();
                        Check(Number(board, "Frame") == frame, "replay position");
                        Capture(rink, name + "-frame-" + frame);
                    }
                    Console.WriteLine("{0} replay {1} frames", name, frames);
                    Finish(clock);
                    rink.Close();
                }
            }
            form.Close();
        }
    }

    static void League(Form office, bool past, string suffix = "")
    {
        var clock = Start(past ? "past standings and calendar" : "current calendar");
        using (var form = Child(() => Call(office, "OpenLeague")))
        {
            var tabs = form.Controls.OfType<TabControl>().Single();
            var years = form.Controls.OfType<ComboBox>().Single();
            var grid = tabs.TabPages[0].Controls.OfType<ListView>().Single();
            tabs.SelectedIndex = 0;
            if (!grid.Visible) Controls(tabs.TabPages[0]).OfType<Button>().Single(b => b.Text == "Списком").PerformClick();
            var club = tabs.TabPages[0].Controls.OfType<ComboBox>().Single();
            club.SelectedIndex = 0;
            Application.DoEvents();
            Check(grid.Visible, "list calendar hidden");
            if (past)
            {
                Check(years.Items.Count >= 3, "missing years");
                foreach (int index in new[] { years.Items.Count - 1, years.Items.Count / 2, 1 }.Distinct())
                {
                    years.SelectedIndex = index;
                    tabs.SelectedIndex = 1;
                    Application.DoEvents();
                    var table = Controls(tabs.SelectedTab).OfType<DataGridView>().Single();
                    Check(table.Rows.Count == 22 && table.Rows.Cast<DataGridViewRow>().All(r => Convert.ToInt32(r.Cells[3].Value) == 68),
                        "standings missing regular games");
                    if (index == 1) Capture(form, "standings");
                    tabs.SelectedIndex = 0;
                    Application.DoEvents();
                    var rows = grid.Items.Cast<ListViewItem>().Where(r => r.Tag != null).ToArray();
                    var compact = rows.Where(r => Summary(r.Tag) && !(bool)Get(r.Tag, "Forfeit")).ToArray();
                    Check(rows.Length > 748 && compact.Length > 0, "incomplete archived calendar");
                    int pick = index == 1 ? compact.Length - 1 : (index == years.Items.Count - 1 ? 0 : compact.Length / 2);
                    OpenMatch(grid, compact[pick], true, "summary-" + years.Items[index].ToString().Split('/')[0]);
                    if (index == 1)
                        OpenMatch(grid, rows.Last(r => !Summary(r.Tag) && Number(r.Tag, "FrameCount") > 20), false, "retained");
                }
            }
            else
            {
                var current = grid.Items.Cast<ListViewItem>().FirstOrDefault(r => r.Tag != null && !Summary(r.Tag) && Number(r.Tag, "FrameCount") > 20);
                Check(current != null, "provide a current-season save with a completed KHL match");
                var older = grid.Items.Cast<ListViewItem>().First(r => r.Tag != null && Summary(r.Tag));
                Check(older.SubItems[6].Text=="Итоги" && current.SubItems[6].Text=="Повтор","archive column");
                Finish(clock);
                foreach(var size in new[]{ new Size(800,650),new Size(1120,800) })
                {
                    form.Size = size;
                    Application.DoEvents();
                    Check(grid.Columns[6].DisplayIndex==4 && grid.Columns[6].Width>0,"archive not next to score");
                    Capture(form,"live-calendar-"+size.Width+suffix);
                    OpenMatch(grid,older,true,"live-summary-"+size.Width+suffix);
                }
                OpenMatch(grid, current, false, "live"+suffix);
                tabs.SelectedIndex=4;
                Application.DoEvents();
                var coaches=Controls(tabs.SelectedTab).OfType<ListView>().Single();
                Check(coaches.Items.Count >= 22 && coaches.Items.Cast<ListViewItem>().All(r=>r.SubItems.Count==3 &&
                    r.SubItems[2].Text.Length>=4),"coach values missing");
                var expected=(string[][])Get(Get(Get(office,"game"),"CurrentImpact"),"Rows");
                Check(expected.Length==coaches.Items.Count,"coach count");
                for(int i=0;i<expected.Length;i++)
                for(int j=0;j<3;j++)
                    Check(coaches.Items[i].SubItems[j].Text.Replace(',','.')==expected[i][j],"coach data");
                Capture(form,"live-coaches"+suffix);
                Console.WriteLine("OK current coach ratings: "+coaches.Items.Count);
            }
            form.Close();
        }
    }

    static void Exercise()
    {
        using (var fresh = Open("new"))
        {
            Check(Number(Get(fresh, "game"), "Day") == 0, "new career");
            Advance(fresh);
            fresh.Close();
        }
        using (var past = Open("past"))
        {
            var game = Get(past, "game");
            string digest = Archive(game);
            News(past, game);
            History(past, game);
            Stats(past, Number(game, "SeasonYear"));
            League(past, true);
            Check(Archive(game) == digest, "viewing forms changed archive");
            Advance(past);
            File.WriteAllLines(Path.Combine(root, "checkpoint.txt"), new[] { Number(game, "Day").ToString(), digest });
            past.Close();
        }
        using (var live = Open("live"))
        {
            var zoom=(ComboBox)Get(live,"zoom");
            zoom.SelectedIndex=1;
            League(live, false);
            zoom.SelectedIndex=2;
            League(live, false, "-125");
            live.Close();
        }
    }

    static void Restart()
    {
        var expected = File.ReadAllLines(Path.Combine(root, "checkpoint.txt"));
        using (var fresh = Open("new"))
        {
            Check(Number(Get(fresh, "game"), "Day") == 1, "fresh autosave");
            fresh.Close();
        }
        using (var past = Open("past"))
        {
            var game = Get(past, "game");
            Check(Number(game, "Day") == int.Parse(expected[0]), "restored day");
            Check(Archive(game) == expected[1], "calendar changed across restart");
            Console.WriteLine("Reloaded day " + expected[0]);
            past.Close();
        }
    }

    [STAThread] static int Main(string[] args)
    {
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            root = Path.GetFullPath(args[1]);
            output = Directory.CreateDirectory(args[2]).FullName;
            var executable = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            Console.WriteLine("EXE " + executable.FullName);
            officeType = executable.GetType("HockeyOffice.Office", true);
            using (new System.Threading.Timer(o => { Console.Error.WriteLine("Timeout in " + step); Environment.Exit(4); }, null, 120000, -1))
            {
                if (args[3] == "exercise") Exercise();
                else if (args[3] == "restart") Restart();
                else throw new ArgumentException("Expected exercise or restart.");
            }
            Console.WriteLine("PASS " + args[3]);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
