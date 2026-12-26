using HockeyOffice;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal static class TestTables
{
    [STAThread]
    public static void Main()
    {
        string path = Path.Combine(Path.GetTempPath(), "ho-tables-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        try
        {
            File.WriteAllLines(Path.Combine(path, "profile.columns"), new[] {"roster|0|NaN", "market|-4|200", "# bad row"});
            for (int pass = 0; pass < 2; pass++)
            using (var office = new Office(i => Path.Combine(path, i + ".xml")))
            {
                office.Show();
                Application.DoEvents();
                office.TableCheck41(pass);
                office.Close();
            }
            Console.WriteLine("OK. Age, measurements, contract, sorting, redraw, completed match, zoom, profile reload and per-tab reset.");
        }
        finally
        {
            Directory.Delete(path, true);
        }
    }
}

namespace HockeyOffice
{
    internal partial class Office
    {
        private static void TablesExpect41(bool ok, string detail)
        {
            if (!ok) throw new Exception(detail);
        }

        private void TableContent41(ListView list)
        {
            TablesExpect41(list.Items.Count > 10, "missing player data");
            int first = list.Columns.Cast<ColumnHeader>().Single(c=>c.Text=="Рост, см").Index;
            TablesExpect41(list.Columns[first + 2].DisplayIndex == 2, "age out of view");
            foreach (ListViewItem row in list.Items)
            {
                var p = (Player)row.Tag;
                string[] expected = {p.HeightCm.ToString(), p.WeightKg.ToString("0.#"),
                    p.DisplayAge344(game.Date).ToString(), game.ContractText41(p)};
                for (int i = 0; i < expected.Length; i++)
                    TablesExpect41(row.SubItems[first + i].Text == expected[i], "incorrect data for " + row.Text);
                TablesExpect41(row.ToolTipText.Contains(expected[3]), "missing contract in tooltip");
                TablesExpect41(row.ToolTipText.Contains(p.MeasurementsText()), "missing height or weight");
            }
            var player = (Player)list.Items[0].Tag;
            TablesExpect41(CardText(player).Contains(game.ContractText41(player)), "missing contract in player card");
            var table = (SortableTable)list;
            table.SortColumn(first + 2);
            var ages = list.Items.Cast<ListViewItem>().Select(x => ((Player)x.Tag).DisplayAge344(game.Date)).ToArray();
            TablesExpect41(ages.SequenceEqual(ages.OrderBy(x => x)), "age sort");
            table.ClearSort();
        }

        private void WidthsMatch41(int rosterName, int age, int marketName)
        {
            TablesExpect41(roster.Columns[0].Width == rosterName, "roster " + roster.Columns[0].Width + " vs " + rosterName);
            TablesExpect41(roster.Columns[12].Width == age, "age " + roster.Columns[12].Width + " vs " + age);
            TablesExpect41(players.Columns[0].Width == marketName, "market " + players.Columns[0].Width + " vs " + marketName);
        }

        private void WindowTableCheck41(int pass)
        {
            using (var form = new Form())
            using (var list = new SortableTable())
            {
                list.Dock = DockStyle.Fill;
                form.Controls.Add(list);
                SetupTable(list);
                form.Show();
                Application.DoEvents();
                list.Columns.Add("Хоккеист", 160);
                TrackTable41(list, "test.players");
                if (pass == 0) list.Columns[0].Width = 205;
                else TablesExpect41(list.Columns[0].Width == 205, "secondary window reload");
                list.Columns.Clear();
                list.Columns.Add("Клуб", 125);
                TrackTable41(list, "test.clubs");
                TablesExpect41(list.Columns[0].Width == 125, "table mode contamination");
                list.Columns.Clear();
                list.Columns.Add("Хоккеист", 160);
                TrackTable41(list, "test.players");
                TablesExpect41(list.Columns[0].Width == 205, "table mode restore");
                form.Close();
            }
        }

        internal void TableCheck41(int pass)
        {
            WindowTableCheck41(pass);
            int originalWidth = roster.Columns[0].Width;
            if (pass == 0)
            {
                Console.WriteLine("Checking roster and market...");
                pages.SelectedIndex = 0;
                Application.DoEvents();
                TableContent41(roster);
                roster.Columns[0].Width = 231;
                roster.Columns[12].Width = 91;
                pages.SelectedIndex = 1;
                Application.DoEvents();
                TableContent41(players);
                players.Columns[0].Width = 214;
                RefreshAll(null);
                ScaleWorkspace();
                WidthsMatch41(231, 91, 214);
                Size original = ClientSize;
                ClientSize = new Size(1470, 900);
                Application.DoEvents();
                TablesExpect41(Math.Abs((double)roster.Columns[0].Width / roster.Columns[12].Width - 231.0/91) < 0.02,
                    "relative proportions on changing window size");
                foreach (int i in new int[]{3, 0, 2, 1, 0, 3, 1})
                {
                    zoom.SelectedIndex = i;
                    Application.DoEvents();
                }
                ClientSize = original;
                Application.DoEvents();
                WidthsMatch41(231, 91, 214);
                Console.WriteLine("Simulating a match...");
                int limit = game.Day + 90;
                while (game.Day < limit && !game.Games.Any(g => g.Period >= 3))
                    game.Advance();
                TablesExpect41(game.Games.Any(g => g.Period >= 3), "no finished match");
                RefreshAll(null);
                ScaleWorkspace();
                WidthsMatch41(231, 91, 214);
                Console.WriteLine("Verified after game on day " + game.Day);
            }
            else
            {
                WidthsMatch41(231, 91, 214);
                ResetTables41(TabKey(pages.TabPages[0]));
                TablesExpect41(roster.Columns[0].Width != originalWidth, "reset missed roster");
                TablesExpect41(players.Columns[0].Width == 214, "reset changed market");
            }
        }
    }
}
