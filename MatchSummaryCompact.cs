using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        private const string SummaryNotice = "Повторы доступны для пяти последних матчей каждого клуба. Счёт и статистика сохраняются.";
        private readonly ComboBox newsResults = new ComboBox {
            Name = "NewsMatchPicker", AccessibleName = "Матчи выбранного дня",
            DropDownStyle = ComboBoxStyle.DropDownList, Visible = false
        };
        private Button newsResultButton;
        private PeriodGame[] newsMatches = new PeriodGame[0];

        private static string ArchivedScore(PeriodGame m)
        {
            return Hockey.Clubs[m.Home] + "   " + m.Score[0] + ":" + m.Score[1] + "   " + Hockey.Clubs[m.Visitors];
        }

        // The text feed also contains transfers and other unrelated events. Bind
        // by the day and the actual match instead of parsing club names or scores.
        private void ShowNewsResults(int day)
        {
            var matches = game.MatchesOn(day).Where(m => m.Period == 3 || m.Forfeit)
                .OrderByDescending(m => m.Home == game.Club || m.Visitors == game.Club).ToArray();
            if (newsMatches.SequenceEqual(matches)) return;
            newsMatches = matches;
            newsResults.BeginUpdate();
            try
            {
                newsResults.Items.Clear();
                foreach (var m in matches)
                    newsResults.Items.Add(ArchivedScore(m) + (m.SummaryOnly ? "  ·  Итоги" : "  ·  Протокол"));
                if (matches.Length > 0) newsResults.SelectedIndex = 0;
                newsResults.Visible = newsResultButton.Visible = matches.Length > 0;
            }
            finally { newsResults.EndUpdate(); }
        }

        // Each new result may replace a full match object in the calendar.
        // A report or rink opened before that change still holds the old object.
        private PeriodGame CurrentSummary(PeriodGame m)
        {
            if (m.SummaryOnly) return m;
            return game.MatchesOn(m.Day).FirstOrDefault(g => g.SummaryOnly && g.Stage == m.Stage &&
                g.Home == m.Home && g.Away == m.Away && g.Seed == m.Seed);
        }

        // Use only the season summary. No roster, event, shot or frame access.
        private void ShowMatchSummary(PeriodGame m)
        {
            string title = "Итоги матча · " + game.DateOf(m.Day) + " · " + Career.StageName(m.Stage) + " · " + ArchivedScore(m);
            if (FocusDesk14(Desks.FirstOrDefault(x=>x.Name=="SeasonMatchSummary" && x.Tag==m)))return;
            var form = new Form {
                Name = "SeasonMatchSummary", Text = title, Tag=m,
                Font = Font, BackColor = Color.White, MinimumSize = new Size(490, 330)
            };
            var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var table = new TableLayoutPanel {
                Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = Padding.Empty
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            var headline = new Font(Font, FontStyle.Bold);
            var scoreFont = new Font(Font.FontFamily, Font.Size * 1.65f, FontStyle.Bold);
            form.Disposed += delegate { headline.Dispose(); scoreFont.Dispose(); };
            table.SuspendLayout();
            Action<string, string, string> addRow = (home, caption, away) =>
            {
                int row = table.RowCount++;
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                string[] cells = { home, caption, away };
                for (int col = 0; col < cells.Length; col++)
                {
                    var cell = new Label {
                        Dock = DockStyle.Fill, AutoSize = true, TextAlign = ContentAlignment.MiddleCenter,
                        Text = cells[col], UseMnemonic = false, Margin = Padding.Empty,
                        Padding = new Padding(3, row == 0 ? 11 : 5, 3, row == 0 ? 11 : 5),
                        ForeColor = row == 0 ? Color.White : col == 1 ? blue : ink,
                        BackColor = row == 0 ? ink : row % 2 == 0 ? Color.FromArgb(238, 245, 251) : Color.White,
                        Font = row == 0 ? (col == 1 ? scoreFont : headline) : col == 1 ? Font : headline
                    };
                    table.Controls.Add(cell, col, row);
                }
            };
            addRow(Hockey.Clubs[m.Home], m.Score[0] + ":" + m.Score[1], Hockey.Clubs[m.Visitors]);
            var detail = new Label {
                Dock = DockStyle.Fill, AutoSize = true, TextAlign = ContentAlignment.MiddleCenter,
                Text = game.DateOf(m.Day) + "   ·   " + Career.StageName(m.Stage) + "   ·   " + m.Outcome() +
                    (m.Fights > 0 ? "   ·   Драк за матч " + m.Fights : ""),
                BackColor = blue, ForeColor = Color.White, Padding = new Padding(6), Margin = Padding.Empty
            };
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(detail, 0, table.RowCount++);
            table.SetColumnSpan(detail, 3);
            Action<string, int[]> metric = (caption, values) =>
            {
                if (values != null && values.Length >= 2)
                    addRow(values[0].ToString(), caption, values[1].ToString());
            };
            string note = SummaryNotice;
            if (!m.Forfeit)
            {
                if (m.Shootout || m.OvertimeSeconds > 0) metric("После 60 минут", m.Regulation);
                if (m.History != null)
                    addRow(m.TeamShotsG1(0).ToString(), "Броски в створ", m.TeamShotsG1(1).ToString());
                metric("Удаления", m.Penalties);
                if (m.PowerHome41 >= 0 && m.PowerAway41 >= 0)
                    addRow(m.PowerHome41.ToString(), "Попытки большинства", m.PowerAway41.ToString());
                else
                    note += " В старом сохранении нет числа попыток большинства.";
                metric("Голы в большинстве", m.PowerGoals);
                metric("Голы в меньшинстве", m.ShortGoals);
                if (m.PowerSeconds != null && m.PowerSeconds.Length >= 2)
                    addRow(MatchPlayer.Clock(m.PowerSeconds[0]), "Время в большинстве", MatchPlayer.Clock(m.PowerSeconds[1]));
            }
            if (m.Stage == 1) metric("Очки в таблице", m.MatchPoints);
            table.ResumeLayout();
            var explanation = new Label {
                Dock = DockStyle.Bottom, Name = "SummaryNotice", ForeColor = ink, Text = note,
                Height = 3 * Font.Height + 8, BackColor = Color.White, TabStop = false,
                TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(6, 2, 6, 2)
            };
            panel.Controls.Add(table);
            form.Controls.Add(panel);
            form.Controls.Add(explanation);
            form.ClientSize = new Size(Math.Max(690, 36 * Font.Height), 42 + (Font.Height + 10) * table.RowCount + explanation.Height);
            ShowDesk(form);
        }
    }
}
