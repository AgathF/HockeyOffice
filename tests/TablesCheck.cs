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

        internal void CheckMarket425(string root,Action<bool,string> check)
        {
            pages.SelectedTab=market28;
            Application.DoEvents();
            var table=(SortableTable)players;
            var age=table.Columns[8];
            var club=table.Columns[1];
            void VisibleColumns(string label)
            {
                Application.DoEvents();
                var row=table.TopItem;
                var a=row.SubItems[age.Index].Bounds;
                var c=row.SubItems[club.Index].Bounds;
                check(a.Width>=TextRenderer.MeasureText("Возраст",table.Font).Width &&
                    c.Width>=Hockey.Clubs.Max(name=>TextRenderer.MeasureText(name,table.Font).Width) &&
                    a.Left>=0 && a.Right==c.Left && c.Right<=table.ClientSize.Width &&
                    table.ClientRectangle.IntersectsWith(a) && table.ClientRectangle.IntersectsWith(c),
                    label+" age="+a+" club="+c+" width="+table.ClientSize.Width);
            }
            ClientSize=new Size(2480,1230);
            zoom.SelectedIndex=1;
            VisibleColumns("restore collapsed columns");
            check(table.Columns[6].Width==0 &&
                table.Columns[0].Width==(int)Math.Round(112*tables41[table].Scale) &&
                table.Columns[10].Width==(int)Math.Round(99*tables41[table].Scale),"preserve other custom widths");
            check(table.Items.Cast<ListViewItem>().All(row=>{
                var p=(Player)row.Tag;
                var name=ClubUi.Team(p.Team);
                return row.SubItems[8].Text==p.DisplayAge344(game.Date).ToString() &&
                    row.SubItems[1].Text.StartsWith(name) && row.ToolTipText.Contains(name);
            }),"current age and club or free agent on all rows and in tooltips");
            pool73.SelectedIndex=1;
            table.SortColumn(3);table.SortColumn(3);
            var target=table.Items.Cast<ListViewItem>().Single(x=>((Player)x.Tag).Id=="sim100394");
            table.SelectedItems.Clear();target.Selected=true;
            table.TopItem=table.Items[Math.Max(0,target.Index-2)];
            table.Focus();Application.DoEvents();
            check(target.SubItems[8].Text=="25" && target.SubItems[1].Text.StartsWith("Сибирь"),
                "Stepan Nikulin, 25, Sibir");
            using(var image=new Bitmap(table.Width,table.Height))
            {
                table.DrawToBitmap(image,new Rectangle(Point.Empty,table.Size));
                image.Save(Path.Combine(root,"market-rows.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            table.SortColumn(age.Index);
            var ages=table.Items.Cast<ListViewItem>().Select(row=>int.Parse(row.SubItems[8].Text)).ToArray();
            check(ages.SequenceEqual(ages.OrderBy(n=>n)),"sort numeric age");
            table.SortColumn(club.Index);
            var clubs=table.Items.Cast<ListViewItem>().Select(row=>row.SubItems[1].Text).ToArray();
            check(Selected==target.Tag && clubs.SequenceEqual(clubs.OrderBy(x=>x,StringComparer.Create(
                System.Globalization.CultureInfo.GetCultureInfo("ru-RU"),true))),"sort clubs and keep selection");
            age.Width=0;club.Width=1;
            VisibleColumns("resize to zero");
            ResetMarket();
            ClientSize=new Size(1040,690);
            foreach(int i in new[]{0,1,2,3})
            {
                zoom.SelectedIndex=i;
                VisibleColumns("small window zoom "+zoom.Text);
            }
            ResetTables41(TabKey(market28));
            VisibleColumns("default widths");
            zoom.SelectedIndex=1;
            int larger=club.Width+33;
            club.Width=larger;
            pages.SelectedTab=squad28;
            pages.SelectedTab=market28;
            ScaleWorkspace();
            check(club.Width==larger,"wider club column survives tab change");
        }

        private void TableContent41(ListView list)
        {
            TablesExpect41(list.Items.Count > 10, "missing player data");
            if(list==roster)
            {
                foreach(ListViewItem row in list.Items)
                {
                    var p=(Player)row.Tag;
                    TablesExpect41(row.SubItems[1].Text==p.DisplayAge344(game.Date).ToString() &&
                        row.ToolTipText.Contains(p.MeasurementsText()) &&
                        CardText(p).Contains(game.ContractText41(p)),"roster data for "+p.Name);
                }
                var byAge=(SortableTable)list;
                byAge.SortColumn(1);
                var sorted=list.Items.Cast<ListViewItem>().Select(row=>((Player)row.Tag).DisplayAge344(game.Date)).ToArray();
                TablesExpect41(sorted.SequenceEqual(sorted.OrderBy(x=>x)),"roster age sort");
                byAge.ClearSort();
                return;
            }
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
            TablesExpect41(roster.Columns[1].Width == age, "age " + roster.Columns[1].Width + " vs " + age);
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
            pages.SelectedTab=squad28;
            Application.DoEvents();
            WindowTableCheck41(pass);
            int originalWidth = roster.Columns[0].Width;
            if (pass == 0)
            {
                Console.WriteLine("Checking roster and market...");
                Application.DoEvents();
                TableContent41(roster);
                roster.Columns[0].Width = 231;
                roster.Columns[1].Width = 91;
                team28.Modes[1].PerformClick();
                roster.Columns[0].Width=172;
                team28.Modes[0].PerformClick();
                TablesExpect41(roster.Columns[0].Width==231,"switching views changed match widths");
                pages.SelectedTab=market28;
                Application.DoEvents();
                TableContent41(players);
                players.Columns[0].Width = 214;
                pages.SelectedTab=squad28;
                Application.DoEvents();
                RefreshAll(null);
                ScaleWorkspace();
                WidthsMatch41(231, 91, 214);
                Size original = ClientSize;
                ClientSize = new Size(1470, 900);
                Application.DoEvents();
                TablesExpect41(Math.Abs((double)roster.Columns[0].Width / roster.Columns[1].Width - 231.0/91) < 0.02,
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
                team28.Modes[1].PerformClick();
                TablesExpect41(roster.Columns[0].Width==172,"development width reload");
                team28.Modes[0].PerformClick();
                ResetTables41(TabKey(squad28));
                TablesExpect41(roster.Columns[0].Width != originalWidth, "reset missed roster");
                TablesExpect41(players.Columns[0].Width == 214, "reset changed market");
            }
        }
    }
}
