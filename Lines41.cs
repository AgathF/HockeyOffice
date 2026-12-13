using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One independent discussion for each position. Stored IDs keep plans stable on reload.
    public sealed class LineAgreement
    {
        public int Club, Number, Until, Priority;
        public string Coach, Decision;
        public string[] Ids;
        public bool Accepted;
    }

    public partial class Career
    {
        public LineAgreement ForwardLine, DefencePair;

        internal LineAgreement CurrentAgreement(bool defence)
        {
            var a = defence ? DefencePair : ForwardLine;
            return a != null && a.Club == Club && Day < a.Until && a.Coach == HeadName(Club) ? a : null;
        }

        private void ForgetCombination(Player p)
        {
            if (ForwardLine != null && ForwardLine.Ids != null && ForwardLine.Ids.Contains(p.Id)) ForwardLine = null;
            if (DefencePair != null && DefencePair.Ids != null && DefencePair.Ids.Contains(p.Id)) DefencePair = null;
        }

        internal string WithdrawLine(bool defence)
        {
            var a = CurrentAgreement(defence);
            if (a == null || !a.Accepted) return "Действующей договорённости нет.";
            if (defence) DefencePair = null;
            else ForwardLine = null;
            return "Тренер снова подбирает сочетания самостоятельно.";
        }

        internal static string CombinationName(bool defence, int number)
        {
            return (defence ? "Пара " : "Тройка ") + number;
        }

        // Start from a legal match-day roster. Move a group atomically, filling the vacated
        // places with displaced players. Do not silently drop a player to meet a limit.
        private string FitCombination(MatchSelection selected, bool defence, LineAgreement proposal, out Player[] next)
        {
            next = null;
            int width = defence ? 2 : 3;
            int first = (proposal.Number - 1) * width;
            if (proposal.Number < 1 || proposal.Number > (defence ? 3 : 4)) return "Проверьте номер сочетания.";
            if (proposal.Ids == null || proposal.Ids.Length != width || proposal.Ids.Any(string.IsNullOrEmpty))
                return defence ? "Нужны два защитника." : "Нужны три нападающих.";
            if (proposal.Ids.Distinct().Count() != width) return "Каждую роль должен занимать отдельный игрок.";
            var wanted = proposal.Ids.Select(id => Players.Find(p => p.Id == id && p.Team == Club && !p.Retired && !p.InSystem)).ToArray();
            if (wanted.Any(p => p == null)) return "Кто-то из выбранных игроков выбыл из основного состава.";
            if (wanted.Any(p => p.Position != (defence ? "Защитник" : "Нападающий")))
                return defence ? "В пару входят только защитники." : "В тройку входят только нападающие.";
            var injured = wanted.FirstOrDefault(p => p.ReturnDay > Day);
            if (injured != null) return injured.Name + " восстанавливается до " + DateOf(injured.ReturnDay) + ".";
            var original = defence ? selected.Defenders : selected.Forwards;
            if (first + width > original.Length) return "Для этого номера не хватает доступных хоккеистов.";
            bool quota = ForeignQuota.Applies(Club);
            var remaining = original.Skip(first).Take(width).Except(wanted).OrderBy(p => quota && IsForeign(p)).ToArray();
            next = (Player[])original.Clone();
            int spare = 0;
            for (int i = 0; i < original.Length; i++)
            {
                if (i >= first && i < first + width) next[i] = wanted[i - first];
                else if (wanted.Contains(original[i])) next[i] = remaining[spare++];
            }
            var roster = selected.Keepers.Concat(defence ? selected.Forwards : selected.Defenders).Concat(next).ToArray();
            if (roster.Select(ForeignQuota.Key).Distinct().Count() != roster.Length) return "Хоккеист уже есть в заявке.";
            if (quota && roster.Count(IsForeign) > ForeignQuota.Limit) return "В заявке окажется больше пяти легионеров. Замените одного из них.";
            return null;
        }

        private void ApplyCombination(MatchSelection selected, bool defence, LineAgreement a)
        {
            Player[] next;
            if (a == null || !a.Accepted || FitCombination(selected, defence, a, out next) != null) return;
            if (defence) selected.Defenders = next;
            else selected.Forwards = next;
        }

        private MatchSelection PlannedSquad41(int team, MatchSelection selected)
        {
            if (team != Club || (ForwardLine == null && DefencePair == null)) return selected;
            var attack = CurrentAgreement(false);
            var defence = CurrentAgreement(true);
            // Earlier acceptances are protected if a later roster change consumes an import slot.
            bool defenceFirst = defence != null && attack != null && defence.Priority < attack.Priority;
            ApplyCombination(selected, defenceFirst, defenceFirst ? defence : attack);
            ApplyCombination(selected, !defenceFirst, defenceFirst ? attack : defence);
            return selected;
        }

        private double GroupMark(Player[] unit, int index, int size)
        {
            double performance = 0, chemistry = 0;
            var coach = HeadCard(Club);
            int pairs = 0;
            for (int i = index; i < index + size; i++)
            {
                Player p = unit[i];
                string job = Assignment(HeadProfile(Club), p.Position, i);
                performance += SelectionBase(p, Club, Style, coach) + .5 * JobSkill(p, job);
                for (int j = index; j < i; j++)
                {
                    chemistry += BondLevel(Bond(p.Id, unit[j].Id));
                    pairs++;
                }
            }
            return performance / size + .085 * chemistry / pairs;
        }

        internal string ProposeLine(bool defence, int number, string[] ids)
        {
            var pending = CurrentAgreement(defence);
            if (pending != null) return "Следующий разговор об этом амплуа возможен " + DateOf(pending.Until) + ".";
            var other = CurrentAgreement(!defence);
            var a = new LineAgreement { Club = Club, Coach = HeadName(Club), Number = number,
                Ids = ids == null ? null : ids.ToArray(), Until = Day + 7, Priority = other == null ? 0 : other.Priority + 1 };
            MatchSelection selected = ClubSelection();
            Player[] next;
            string error = FitCombination(selected, defence, a, out next);
            if (error != null) return error;
            var original = defence ? selected.Defenders : selected.Forwards;
            int width = defence ? 2 : 3, start = (number - 1) * width;
            double deficit = GroupMark(original, start, width) - GroupMark(next, start, width);
            // Do not reward moving the entire first line to the fourth just to beat a weak benchmark.
            double lostElsewhere = 0;
            for (int i = 0; i + width <= original.Length; i += width)
            {
                if (i == start) continue;
                lostElsewhere += Math.Max(0, GroupMark(original, i, width) - GroupMark(next, i, width)) *
                    (i < start ? .85 : .30);
            }
            double tolerance = 3.2 + (HeadDialogue(Club) - 50) * .085 + .6 * (number - 1);
            a.Accepted = Math.Max(0, deficit) + lostElsewhere <= tolerance;
            string group = CombinationName(defence, number);
            if (a.Accepted)
            {
                a.Decision = group + " · " + string.Join(", ", next.Skip(start).Take(width).Select(p => p.Name)) +
                    ". Тренер согласен до " + DateOf(a.Until) + ".";
            }
            else
            {
                a.Decision = a.Coach + " отклонил предложение. " +
                    (lostElsewhere > deficit ? "Слишком ослабнут другие сочетания." :
                        "Нынешний состав лучше подходит по ролям, форме и сыгранности.") +
                    " Новый разговор " + DateOf(a.Until) + ".";
            }
            if (defence) DefencePair = a;
            else ForwardLine = a;
            Log(group + " · обсуждение с тренером. " + a.Decision);
            return a.Decision;
        }

        internal string LineStatus(bool defence, MatchSelection selected)
        {
            var a = CurrentAgreement(defence);
            if (a == null) return "";
            if (!a.Accepted) return a.Decision;
            int width = defence ? 2 : 3;
            var list = defence ? selected.Defenders : selected.Forwards;
            if (a.Ids != null && list.Skip((a.Number - 1) * width).Take(width).Select(p => p.Id).SequenceEqual(a.Ids))
                return a.Decision;
            Player[] next;
            string why = FitCombination(selected, defence, a, out next);
            return CombinationName(defence, a.Number) + " временно изменена. " + (why ?? "Проверьте доступность игроков.");
        }
    }

    internal partial class Office
    {
        private void OpenCombination(bool defence)
        {
            string title = defence ? "Предложить пару" : "Предложить тройку";
            if (FocusDesk(title)) return;
            int width = defence ? 2 : 3, limit = defence ? 3 : 4;
            string position = defence ? "Защитник" : "Нападающий";
            var f = new Form { Text = title, Font = Font, ClientSize = new Size(714, 438), MinimumSize = new Size(595, 455),
                StartPosition = FormStartPosition.CenterParent, BackColor = Color.White };
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = width + 5, Padding = new Padding(12), AutoScroll = true };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 137));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 131));
            for (int row = 0; row < width + 5; row++)
                body.RowStyles.Add(row == width + 3 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, row == 0 ? 56 : row == width + 2 ? 52 : 42));
            Func<string, Label> label = text => new Label { Text = text, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = ink };
            Func<string, Button> button = name => {
                var b = new Button { Dock = DockStyle.Fill, Text = name, FlatStyle = FlatStyle.Flat, BackColor = blue, ForeColor = Color.White };
                b.EnabledChanged += (sender, args) => b.BackColor = b.Enabled ? blue : Color.FromArgb(230, 235, 239);
                return b;
            };
            var heading = label("");
            heading.BackColor = ink; heading.ForeColor = Color.White; heading.Padding = new Padding(10, 0, 3, 0);
            body.Controls.Add(heading, 0, 0); body.SetColumnSpan(heading, 3);
            body.Controls.Add(label("Место в заявке"), 0, 1);
            var target = Choice(Enumerable.Range(1, limit).Select(n => Career.CombinationName(defence, n)).ToArray());
            target.Dock = DockStyle.Fill; target.Margin = new Padding(3, 8, 3, 3);
            body.Controls.Add(target, 1, 1);
            var load = button("Как у тренера"); body.Controls.Add(load, 2, 1);
            var picks = new ComboBox[width];
            var roles = new Label[width];
            var profiles = new Button[width];
            var chosen = new string[width];
            Player[] options = new Player[0];
            bool updating = false;
            for (int i = 0; i < width; i++)
            {
                int slot = i;
                roles[i] = label("");
                picks[i] = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, DropDownWidth = 460,
                    Margin = new Padding(3, 8, 3, 3), MaxDropDownItems = 12 };
                profiles[i] = button("Карточка");
                profiles[i].Click += (s, e) => {
                    var p = options.FirstOrDefault(x => x.Id == chosen[slot]);
                    if (p != null) OpenProfile(p, f);
                };
                body.Controls.Add(roles[i], 0, i + 2);
                body.Controls.Add(picks[i], 1, i + 2);
                body.Controls.Add(profiles[i], 2, i + 2);
            }
            var hint = label("Выберите партнёров по ролям. Повторный выбор игрока меняет их местами. У тренера остаётся право перестроить звенья по ходу матча.");
            hint.BackColor = Color.AliceBlue; hint.Padding = new Padding(8, 0, 4, 0);
            body.Controls.Add(hint, 0, width + 2); body.SetColumnSpan(hint, 3);
            var note = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White, ForeColor = ink, ScrollBars = ScrollBars.Vertical };
            body.Controls.Add(note, 0, width + 3); body.SetColumnSpan(note, 3);
            var send = button("Предложить тренеру на 7 дней");
            var release = button("Снять план");
            body.Controls.Add(send, 0, width + 4); body.SetColumnSpan(send, 2);
            body.Controls.Add(release, 2, width + 4);
            f.Controls.Add(body);

            Func<Player[]> current = () => {
                var squad = game.ClubSelection();
                return defence ? squad.Defenders : squad.Forwards;
            };
            var selected = SelectedFrom(lines);
            Player[] starters = current();
            int idx = selected == null || selected.Position != position ? 0 : Array.IndexOf(starters, selected);
            var plan = game.CurrentAgreement(defence);
            target.SelectedIndex = plan != null && plan.Accepted ? plan.Number - 1 : idx >= 0 ? idx / width : 0;
            Action fill = () => {
                var slice = current().Skip(target.SelectedIndex * width).Take(width).ToArray();
                for (int i = 0; i < width; i++) chosen[i] = i < slice.Length ? slice[i].Id : null;
            };
            fill();
            if (idx < 0 && plan == null) chosen[width - 1] = selected.Id;

            Action refresh = () => {
                if (updating) return;
                updating = true;
                try
                {
                    int number = target.SelectedIndex + 1;
                    var squad = game.ClubSelection();
                    Player[] unit = defence ? squad.Defenders : squad.Forwards;
                    options = game.DepthChart(position, squad).Where(p => p.Team == game.Club && !p.Retired && p.ReturnDay <= game.Day).ToArray();
                    var names = options.Select(p => {
                        int n = Array.IndexOf(unit, p);
                        return p.Name + "   ·   " + p.Overall + "   ·   " +
                            (n < 0 ? "Резерв" : Career.CombinationName(defence, n / width + 1)) + (game.IsForeign(p) ? "   ·   легионер" : "");
                    }).ToArray();
                    heading.Text = game.HeadName(game.Club) + "   /   " + Hockey.Styles[game.Style] + "\r\nСейчас   " +
                        string.Join(", ", unit.Skip((number - 1) * width).Take(width).Select(p => p.Name));
                    for (int i = 0; i < width; i++)
                    {
                        roles[i].Text = Career.Assignment(game.HeadProfile(game.Club), position, width * (number - 1) + i);
                        var box = picks[i];
                        box.BeginUpdate();
                        box.Items.Clear(); box.Items.AddRange(names);
                        box.SelectedIndex = Array.FindIndex(options, p => p.Id == chosen[i]);
                        profiles[i].Enabled = box.SelectedIndex >= 0;
                        box.EndUpdate();
                    }
                    var active = game.CurrentAgreement(defence);
                    bool complete = picks.All(box => box.SelectedIndex >= 0);
                    send.Enabled = complete && active == null;
                    release.Enabled = active != null && active.Accepted;
                    note.Text = active != null ? game.LineStatus(defence, squad) :
                        !complete ? "Выберите всех доступных хоккеистов. После изменения состава проверьте свободные места." :
                        "Тренер учитывает форму, сыгранность, задачи игроков и влияние перестановки на другие звенья. Нападение и защиту можно обсуждать отдельно раз в семь дней.";
                }
                finally { updating = false; }
            };
            target.SelectedIndexChanged += (s, e) => refresh();
            load.Click += (s, e) => { fill(); refresh(); };
            for (int i = 0; i < width; i++)
            {
                int slot = i;
                picks[i].SelectedIndexChanged += (s, e) => {
                    int selection = picks[slot].SelectedIndex;
                    if (updating || selection < 0 || selection >= options.Length) return;
                    string id = options[selection].Id;
                    int prior = Array.IndexOf(chosen, id);
                    if (prior >= 0) chosen[prior] = chosen[slot];
                    chosen[slot] = id;
                    refresh();
                };
            }
            send.Click += (s, e) => {
                string result = Change(() => game.ProposeLine(defence, target.SelectedIndex + 1, chosen));
                note.Text = result;
            };
            release.Click += (s, e) => {
                string result = Change(() => game.WithdrawLine(defence));
                fill(); refresh(); note.Text = result;
            };
            refresh();
            ShowDesk(f, refresh);
        }
    }
}
