using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class LineScreens32
    {
        [STAThread] public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            PositionChecks.output = Directory.CreateDirectory(args[0]).FullName;
            string temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;
            using (var office = new Office(i => Path.Combine(temp, "club-" + i + ".xml")))
            {
                office.Show();
                Application.DoEvents();
                office.LineWindows32(temp);
                office.Close();
            }
        }
    }

    internal partial class Office
    {
        private static void CheckLayout32(Control parent)
        {
            var controls = parent.Controls.Cast<Control>().Where(c => c.Visible && c.Height > 0).ToArray();
            foreach (var c in controls)
            {
                if (parent is Form || parent.Name == "sheet" || parent.Name == "row")
                    OpeningTrial.Require(parent.ClientRectangle.Contains(c.Bounds), "overflow " + c.Name + " " + c.Bounds);
                if (c is Label || c is Button || c is CheckBox)
                {
                    int inset = (c is CheckBox ? 19 : c is Button ? 8 : 0) + c.Padding.Horizontal;
                    Size required = TextRenderer.MeasureText(c.Text, c.Font, new Size(c.Width - inset, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                    OpeningTrial.Require(c.Height >= required.Height && c.Width >= required.Width + inset,
                        "clipped text " + c.Text + " " + c.Size + " requires " + required);
                }
                foreach (var other in controls.Where(x => x != c))
                    OpeningTrial.Require(!other.Bounds.IntersectsWith(c.Bounds), "overlap " + c.Name + " " + other.Name);
                CheckLayout32(c);
            }
        }

        internal void LineWindows32(string temp)
        {
            Func<string, Control> find = n => Desks.OfType<LineEditor32>().Single().Controls.Find(n, true).Single();
            Func<int, ComboBox> pick = i => (ComboBox)find("pick" + i);
            Action<string> click = name => {
                var b = (Button)find(name);
                OpeningTrial.Require(b.Enabled, "button disabled " + name);
                b.PerformClick();
                Application.DoEvents();
            };
            foreach (bool defence in new[] { false, true })
            {
                int team = defence ? 1 : 0;
                string file = Path.Combine(temp, "lines-" + team + ".xml");
                var original = Career.New(team, 42191);
                Saves.Write(original, file);
                Activate(original, file);
                Application.DoEvents();
                string digest = OpeningTrial.Digest(game);
                string saved = OpeningControl.Hash(File.ReadAllBytes(file));
                foreach (int pct in new[] { 100, 125, 150 })
                {
                    zoom.SelectedIndex = 1 + (pct - 100) / 25;
                    Application.DoEvents();
                    OpenCombination(defence);
                    var f = Desks.OfType<LineEditor32>().Single();
                    var group = (ComboBox)find("group");
                    OpeningTrial.Require(Math.Abs(f.Font.SizeInPoints - pct / 10f) < .1, "wrong zoom");
                    for (int i = group.Items.Count - 1; i >= 0; i--)
                    {
                        group.SelectedIndex = i;
                        click("reset");
                        string[] before = Enumerable.Range(0, defence ? 2 : 3).Select(k => pick(k).Text).ToArray();
                        var pin = (CheckBox)find("pin0");
                        pin.Checked = true;
                        click("suggest");
                        OpeningTrial.Require(pick(0).Text == before[0], "pinned player moved");
                        pin.Checked = false;
                        pick(0).SelectedIndex = pick(before.Length - 1).SelectedIndex;
                        OpeningTrial.Require(pick(before.Length - 1).Text == before[0], "manual swap");
                        click("reset");
                        OpeningTrial.Require(pick(0).Text == before[0], "restore");
                        click("suggest");
                        CheckLayout32(f);
                    }
                    string name = (defence ? "pair-" : "line-") + pct;
                    PositionChecks.Capture(f, name);
                    if (pct == 100)
                    {
                        click("reset");
                        PositionChecks.Capture(f, name + "-coach");
                        pick(0).SelectedIndex = pick(defence ? 1 : 2).SelectedIndex;
                        PositionChecks.Capture(f, name + "-swap");
                        click("suggest");
                    }
                    f.ClientSize = new Size(480, 466);
                    Application.DoEvents();
                    CheckLayout32(f);
                    var scroll = f.Controls.OfType<Panel>().Single();
                    OpeningTrial.Require(!scroll.HorizontalScroll.Visible && scroll.VerticalScroll.Visible, "narrow scroll");
                    PositionChecks.Capture(f, name + "-narrow");
                    scroll.ScrollControlIntoView(pick(defence ? 1 : 2));
                    OpeningTrial.Require(scroll.AutoScrollPosition.Y < 0, "last player unreachable");
                    PositionChecks.Capture(f, name + "-scrolled");
                    f.Close();
                }
                OpeningTrial.Require(OpeningTrial.Digest(game) == digest && OpeningControl.Hash(File.ReadAllBytes(file)) == saved,
                    "UI wrote state during preview");
                zoom.SelectedIndex = 1;
                OpenCombination(defence);
                var editor = Desks.OfType<LineEditor32>().Single();
                var target = (ComboBox)find("group");
                target.SelectedIndex = target.Items.Count - 1;
                click("reset");
                pick(0).SelectedIndex = pick(defence ? 1 : 2).SelectedIndex;
                ((CheckBox)find("pin0")).Checked = true;
                click("send");
                var plan = Saves.Read(file).CurrentAgreement(defence);
                OpeningTrial.Require(plan != null && plan.Accepted && !find("send").Enabled &&
                    !((CheckBox)find("pin0")).Checked, "accepted UI save");
                CheckLayout32(editor);
                PositionChecks.Capture(editor, defence ? "accepted-pair" : "accepted-line");
                game.FindPro(plan.Ids[0]).ReturnDay = game.Day + 1;
                editor.Reload();
                CheckLayout32(editor);
                PositionChecks.Capture(editor, defence ? "injury-pair" : "injury-line");
                game.FindPro(plan.Ids[0]).ReturnDay = 0;
                click("withdraw");
                OpeningTrial.Require(Saves.Read(file).CurrentAgreement(defence) == null, "withdraw UI save");
                editor.Close();
                if (defence) continue;
                // Move the entire fourth unit into the top slots, leaving the other units weaker.
                OpenCombination(false);
                editor = Desks.OfType<LineEditor32>().Single();
                ((ComboBox)find("group")).SelectedIndex = 0;
                for (int i = 0; i < 3; i++) pick(i).SelectedIndex = 9 + i;
                click("send");
                var refused = Saves.Read(file).CurrentAgreement(false);
                OpeningTrial.Require(refused != null && !refused.Accepted && !find("send").Enabled &&
                    !find("withdraw").Enabled, "refusal UI save");
                CheckLayout32(editor);
                PositionChecks.Capture(editor, "refused");
                editor.Close();
            }
            // Use an isolated transfer so a real unknown grip is visible at the home desk.
            var example = Career.New(1, 42191);
            var incoming = example.Players.First(p => p.Team > 1 && p.Position == "Защитник" &&
                PublicPositions32.Hand(example, p) == "?" && !p.InSystem && p.ReturnDay <= example.Day);
            example.MovePlayer(incoming, 1);
            Activate(example, Path.Combine(temp, "example.xml"));
            OpenCombination(true);
            var pair = Desks.OfType<LineEditor32>().Single();
            var options = example.DepthChart("Защитник").Where(p => p.Team == 1 && !p.InSystem &&
                !p.Retired && p.ReturnDay <= example.Day).ToList();
            var left = options.Where(p => PublicPositions32.Hand(example, p) == "L" &&
                PublicPositions32.Recorded(example, p).Substring(3, 2) == "1?").Take(2).ToArray();
            pick(0).SelectedIndex = options.IndexOf(left[0]);
            pick(1).SelectedIndex = options.IndexOf(left[1]);
            click("suggest");
            CheckLayout32(pair);
            PositionChecks.Capture(pair, "two-left-defenders");
            pick(1).SelectedIndex = options.IndexOf(incoming);
            CheckLayout32(pair);
            PositionChecks.Capture(pair, "unknown-grip");
            pair.Close();
            Console.WriteLine("PASS 21 unit/zoom combinations, 6 narrow windows, preview purity, accepted pair + line, injury, withdrawal, denial");
        }
    }
}
