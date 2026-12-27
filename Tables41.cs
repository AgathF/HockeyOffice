using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        // Save logical widths, not pixels. Neither sorting nor moving a column changes its key.
        private sealed class WidthGroup41
        {
            public string Key;
            public ColumnHeader[] Headers;
            public int[] Defaults;
            public int[] Pixels;
            public int[] Minimum;
            public double Scale;
            public bool Workspace;
            public string Id(int index) { return Key + "|" + index; }
        }

        private readonly Dictionary<ListView, WidthGroup41> tables41 = new Dictionary<ListView, WidthGroup41>();
        private readonly SortedDictionary<string, double> customWidths41 = new SortedDictionary<string, double>();
        private readonly Timer columnsTimer41 = new Timer { Interval = 300 };
        private string widthsFile41;

        private void BindTables41()
        {
            widthsFile41 = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(savePath(0))), "profile.columns");
            ReadWidths41();
            TrackTable41(roster, "squad28-0", true);
            TrackTable41(players, "market", true);
            MeasureMarketColumns425();
            players.FontChanged += (s, e) => MeasureMarketColumns425();
            TrackTable41(letters, "mail", true);
            TrackTable41(lines, "lines", true);
            TrackTable41(assignments, "scouting", true);
            TrackTable41(shortlist, "shortlist", true);
            TrackTable41(practiceList, "practice", true);
            columnsTimer41.Tick += (s, e) => WriteWidths41();
            FormClosing += (s, e) =>
            {
                CaptureTableEdits41();
                if (columnsTimer41.Enabled) WriteWidths41();
            };
            Disposed += (s, e) => { if (columnsTimer41.Enabled) WriteWidths41(); columnsTimer41.Dispose(); };
        }

        // Secondary windows can rebuild a single ListView with different sets of columns.
        private void TrackTable41(ListView list, string key, bool workspace = false)
        {
            if (!tables41.ContainsKey(list))
            {
                list.ColumnWidthChanged += (sender, args) => ReadResize41(list, args.ColumnIndex);
                list.Disposed += (sender, args) => tables41.Remove(list);
            }
            var headers = list.Columns.Cast<ColumnHeader>().ToArray();
            var group = new WidthGroup41 {
                Key = key, Headers = headers, Workspace = workspace, Pixels = new int[headers.Length],
                Minimum = new int[headers.Length],
                Defaults = headers.Select(c => workspace && columnSizes.ContainsKey(c) ? columnSizes[c] : c.Width).ToArray()
            };
            tables41[list] = group;
            if (!workspace) ApplyWidths41(group, Font.Size / 10.0);
        }

        private void ReadWidths41()
        {
            try
            {
                if (!File.Exists(widthsFile41)) return;
                foreach (string row in File.ReadLines(widthsFile41))
                {
                    string[] cells = row.Split('|');
                    int index;
                    double width;
                    if (cells.Length != 3 || !int.TryParse(cells[1], out index) || index < 0 ||
                        !double.TryParse(cells[2], NumberStyles.Float, CultureInfo.InvariantCulture, out width) ||
                        !(width >= 0 && width <= 8192)) continue;
                    customWidths41[cells[0] + "|" + index] = width;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void WriteWidths41()
        {
            columnsTimer41.Stop();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(widthsFile41));
                string tmp = widthsFile41 + ".tmp";
                File.WriteAllLines(tmp, customWidths41.Select(e => e.Key + "|" + e.Value.ToString("R", CultureInfo.InvariantCulture)));
                if (File.Exists(widthsFile41)) File.Replace(tmp, widthsFile41, null);
                else File.Move(tmp, widthsFile41);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // Use the rendered font, independent of how wide the office window is.
        // These are subitem keys, so sorting or moving a header cannot change them.
        private void MeasureMarketColumns425()
        {
            int WidthOf(string text) => TextRenderer.MeasureText(text, players.Font).Width + 12;
            var minimum = tables41[players].Minimum;
            minimum[1] = Math.Max(WidthOf(ClubUi.Team(-1)), Hockey.Clubs.Max(WidthOf));
            minimum[8] = WidthOf("Возраст ▼");
        }

        private int WidthPixels41(WidthGroup41 group, int index, double scale)
        {
            double logical;
            if (!customWidths41.TryGetValue(group.Id(index), out logical))
                logical = group.Defaults[index];
            return Math.Max(group.Minimum[index], (int)Math.Round(logical * scale));
        }

        private void ReadResize41(ListView list, int index)
        {
            WidthGroup41 group;
            if (layingOut || !list.IsHandleCreated || !list.Visible ||
                !tables41.TryGetValue(list, out group) || group.Scale <= 0 ||
                index < 0 || index >= group.Headers.Length || index >= list.Columns.Count ||
                group.Headers[index] != list.Columns[index]) return;
            int width = list.Columns[index].Width;
            if (width < 0 || width == group.Pixels[index]) return;
            int actual = Math.Max(width, group.Minimum[index]);
            group.Pixels[index] = actual;
            if (width != actual) list.Columns[index].Width = actual;
            // Keep the original precision on all columns the user didn't touch.
            customWidths41[group.Id(index)] = Math.Min(8192, actual / group.Scale);
            columnsTimer41.Stop();
            columnsTimer41.Start();
        }

        private void CaptureTableEdits41()
        {
            if (!Visible) return;
            foreach (ListView list in tables41.Keys)
                if (list.Visible && list.IsHandleCreated)
                    for (int i = 0; i < list.Columns.Count; i++)
                        ReadResize41(list, i);
        }

        private void ApplyWidths41(WidthGroup41 group, double scale)
        {
            group.Scale = 0;
            for (int i = 0; i < group.Headers.Length; i++)
            {
                int width = WidthPixels41(group, i, scale);
                if (group.Headers[i].Width != width) group.Headers[i].Width = width;
                group.Pixels[i] = width;
            }
            group.Scale = scale;
        }

        private void ScaleTables41(double scale)
        {
            foreach (var group in tables41.Values)
                if (group.Workspace) ApplyWidths41(group, scale);
        }

        private IEnumerable<WidthGroup41> PageTables41(string key)
        {
            return tables41.Where(t => t.Value.Workspace && t.Key.FindPage26() is TabPage page &&
                TabKey(page) == key).Select(t => t.Value);
        }

        private void ResetTables41(string key)
        {
            foreach (var group in PageTables41(key))
            {
                for (int i = 0; i < group.Headers.Length; i++) customWidths41.Remove(group.Id(i));
                ApplyWidths41(group, group.Scale > 0 ? group.Scale : 1);
            }
            WriteWidths41();
        }

        // All three lists use the same fields, units and selection summary.
        private static void AddPlayerColumns41(ListView list, int ratingIndex)
        {
            list.ShowItemToolTips = true;
            list.Columns.Add("Рост, см", 86);
            list.Columns.Add("Вес, кг", 78);
            list.Columns.Add("Возраст", 80);
            list.Columns.Add("Контракт до", 133);
            list.Columns[ratingIndex].DisplayIndex = 1;
            list.Columns[list.Columns.Count - 2].DisplayIndex = 2;
        }

        private string PlayerHeading41(Player p, string term = null)
        {
            if (term == null) term = game.ContractText41(p);
            string contract = term.Contains(".") ? "Контракт до " + term : "Статус · " + term;
            return p.Name + "  ·  " + game.Rating36(p) + "/100\r\n" +
                p.Position + "  ·  " + p.AgeText344(game.Date) + "\r\n" +
                p.MeasurementsText() + "\r\n" + contract;
        }

        private void AddPlayerInfo41(ListViewItem row, Player p)
        {
            string term = game.ContractText41(p);
            string summary = PlayerHeading41(p, term);
            row.SubItems.Add(p.HeightCm.ToString());
            row.SubItems.Add(p.WeightKg.ToString("0.#"));
            row.SubItems.Add(p.DisplayAge344(game.Date).ToString());
            row.SubItems.Add(term);
            row.ToolTipText = summary + (string.IsNullOrEmpty(row.ToolTipText) ? "" : "\r\n" + row.ToolTipText);
        }
    }
}
