using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml.Serialization;
using HockeyOffice;

internal static class TestPlayoff
{
    static void Check(bool valid, string message)
    {
        if (!valid) throw new Exception(message);
    }

    static PeriodGame Roundtrip(PeriodGame game)
    {
        var xml = new XmlSerializer(typeof(PeriodGame));
        using (var stream = new MemoryStream())
        {
            xml.Serialize(stream, game);
            stream.Position = 0;
            return (PeriodGame)xml.Deserialize(stream);
        }
    }

    static void SamplePenalties()
    {
        var g = new PeriodGame { UnitMovement = true };
        Action<int> tick = t =>
        {
            var held = new[] { g.Serving(0, t), g.Serving(1, t) };
            int down = held[0].Length == held[1].Length ? -1 : held[0].Length > held[1].Length ? 0 : 1;
            g.TrackShift41(null, t, down, held);
        };
        tick(0);
        g.BoxVisits.Add(new PenaltyVisit { Side = 1, Start = 5, Released = 245, Minutes = 4 });
        tick(5);
        tick(10);
        Check(g.Chances41(0) == 1, "same advantage counted more than once");
        g.ReleasePenalty(15, 1);
        tick(15);
        Check(g.Chances41(0) == 2, "second minor after a goal");
        g = Roundtrip(g);
        tick(20);
        Check(g.Chances41(0) == 2, "mid-game save reopened the same advantage");
        g.BoxVisits.Add(new PenaltyVisit { Side = 1, Start = 25, Released = 145 });
        tick(25);
        Check(g.Chances41(0) == 3, "5v3 should add one");
        g.BoxVisits.Add(new PenaltyVisit { Side = 0, Start = 30, Released = 150 });
        tick(30);
        tick(135);
        tick(145);
        Check(g.Chances41(0) == 3 && g.Chances41(1) == 1, "overlap and reversed advantage");
        g.BoxVisits.Add(new PenaltyVisit { Side = 1, Start = 160, Released = 280, Coincidental = true });
        tick(160);
        Check(g.Chances41(0) == 3, "coincidental penalties");
        g.BoxVisits.Add(new PenaltyVisit { Side = 0, Start = 300, Released = 600, Minutes = 5 });
        tick(300);
        g.ReleasePenalty(310, 0);
        tick(310);
        Check(g.Chances41(1) == 3 && g.Serving(0, 315).Length == 1, "major continues after goal");
        g.BoxVisits.Add(new PenaltyVisit { Side = 1, Start = 610, Released = 850, Minutes = 4 });
        tick(610);
        tick(730);
        Check(g.Chances41(0) == 5, "uninterrupted double minor");
        Check(PeriodGame.RefereeFactor41(1) == 1 && PeriodGame.RefereeFactor41(2) < 1, "referee effect");
        Check(g.PpFinish41 == 1 && g.PpVolume41 == 1, "friendly match should keep old tuning");
        Console.WriteLine("OK: opportunities, double minors, major, 5v3, offset penalties, reload");
    }

    static void SampleLines()
    {
        var c = new Career();
        for (int i = 0; i < 10; i++)
        {
            var g = new PeriodGame { Home = 0, Away = 1, Stage = 1, UnitMovement = true,
                Day = Career.August(2026) + i, Period = 3 };
            var ice = new MatchPlayer[2][];
            for (int side = 0; side < 2; side++)
            {
                ice[side] = Enumerable.Range(0, 5).Select(n => new MatchPlayer {
                    Side = side, Defender = n >= 3, Id = side + "-" + n, Name = "Игрок " + n,
                    Order = 10 - n
                }).ToArray();
                if (i % 2 == 1) Array.Reverse(ice[side]);
                g.Squad.AddRange(ice[side]);
            }
            g.TrackShift41(ice, 0, -1, null);
            g.UnitShot41(0, i < 5);
            g.UnitShot41(1, false);
            g.EmptyNet[1] = true;
            g.TrackShift41(ice, 5, -1, null);
            g.UnitShot41(1, true);
            c.Games.Add(g);
        }
        var a = c.LineStats41(0, 2026, false).Single();
        var d = c.LineStats41(1, 2026, false, true).Single();
        Check(a.Games == 10 && a.Shots == 10 && a.Seconds == 50 && a.Scored == 5 && a.Against == 0,
            "stable trio regardless of sheet order, no empty-net goals");
        Check(a.RecentScored == 0 && a.PreviousScored == 5 && d.Against == a.Scored, "trend and pair");
        Check(c.LineStats41(0, 2026, false, false, 5).Single().Games == 5, "last five");
        Check(c.LineStats41(0, 2026, true).Length == 0 && c.LineStats41(0, 2027, false).Length == 0, "season filter");
        c.Games.Add(new PeriodGame { Home = 0, Away = 1, Stage = 1, Day = 11, Period = 3 });
        Check(c.TeamStats41(0, 2026, false).Games == 10, "legacy match excluded from denominator");
        Console.WriteLine("OK: actual players on ice, stable IDs, empty net, recent form and season filters");
    }

    static void CheckForm(Career c)
    {
        string tmp = Path.Combine(Path.GetTempPath(), "PO-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            using (var form = new Office(i => Path.Combine(tmp, "save" + i + ".xml")))
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Office).GetField("game", flags).SetValue(form, c);
                typeof(Office).GetMethod("OpenStats41", flags).Invoke(form, null);
                Application.DoEvents();
                var f = Application.OpenForms.Cast<Form>().Single(x => x.Text.Contains("Сочетания и спецбригады"));
                var list = f.Controls.OfType<ListView>().Single();
                var boxes = f.Controls.OfType<FlowLayoutPanel>().SelectMany(p => p.Controls.Cast<Control>()).OfType<ComboBox>().ToArray();
                Check(boxes.Length == 5 && list.Items.Count == 2, "club ranking");
                f.Width = 645;
                for (int i = 0; i < 5; i++)
                {
                    boxes[0].SelectedIndex = i;
                    for (int j = 0; j < 2; j++)
                    {
                        boxes[2].SelectedIndex = j;
                        Application.DoEvents();
                        Check(list.Columns.Count >= 9 && list.Items.Count > 0 && list.Height > 100, "stats view " + i + " stage " + j);
                        list.Items[0].Selected = true;
                        Application.DoEvents();
                    }
                }
                f.Close();
                Console.WriteLine("OK: stats form, five tabs, two stages, narrow window");
            }
        }
        finally { Directory.Delete(tmp, true); }
    }

    [STAThread]
    public static void Main(string[] args)
    {
        SamplePenalties();
        SampleLines();
        var career = Career.New(0, 177);
        for (int stage = 1; stage <= 2; stage++)
        {
            for (int i = 0; i < 15; i++)
            {
                var g = career.CreateMatch(0, 1, new[] { 1, 2 }, new Player[2], true, i * 751 + 161);
                g.Stage = stage;
                g.Day = Career.August(career.SeasonYear) + 10 + i;
                while (g.NextPeriod()) { }
                Check(g.PowerGoals.Sum() == g.Squad.Sum(p => p.PPG41), "PP shooter vs team");
                Check(g.ShortGoals.Sum() == g.Squad.Sum(p => p.SHG41), "SH shooter vs team");
                Check(g.Units41.Count > 0 && g.Units41.All(u => u.Seconds > 0 && u.Scored <= u.Shots), "real units");
                Check(g.Chances41(0) >= g.PowerGoals[0] && g.Chances41(1) >= g.PowerGoals[1], "conversion ratio");
                if (i == 0)
                {
                    var copy = Roundtrip(g);
                    Check(copy.Units41.Sum(u => u.Seconds) == g.Units41.Sum(u => u.Seconds), "archived shifts");
                    Check(copy.PowerHome41 == g.PowerHome41 && copy.PowerAway41 == g.PowerAway41, "archived special teams");
                    g = copy;
                }
                career.Games.Add(g);
            }
            var home = career.TeamStats41(0, career.SeasonYear, stage == 2);
            var away = career.TeamStats41(1, career.SeasonYear, stage == 2);
            Check(home.Games == 15 && home.GoalsPP == away.ConcededPP && home.Chances == away.ChancesAgainst, "PP and PK totals");
            Check(home.Goals == career.Detailed41(0, career.SeasonYear, stage == 2, 0)
                .Sum(g => g.Squad.Where(p => p.Side == 0).Sum(p => p.Goals)), "exclude shootouts");
            Console.WriteLine("OK: stage {0}, games {1}, PP {2}/{3}, PK {4}, real match and XML", stage, home.Games, home.GoalsPP, home.Chances, home.PK);
        }
        if (!args.Contains("--headless")) CheckForm(career);
    }
}
