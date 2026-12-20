using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class LineEditor32 : Form
    {
        private static readonly Color Ink = Color.FromArgb(22, 49, 69);
        private static readonly Color Blue = Color.FromArgb(13, 98, 137);
        private static readonly Color Muted = Color.FromArgb(66, 88, 106);
        private static readonly Color Green = Color.FromArgb(12, 105, 78);
        private static readonly Color Amber = Color.FromArgb(151, 72, 12);
        private static readonly Color Ice = Color.FromArgb(233, 244, 249);

        internal readonly Career Career;
        internal readonly int Club;
        private readonly bool defence;
        private readonly string position;
        private readonly int width;
        private readonly Font normal, bold;
        private readonly Panel scroll = new Panel { AutoScroll = true, TabIndex = 3 };
        private readonly Panel sheet = new Panel { Name = "sheet" };
        private readonly Label heading, coach, notice, analysis, hint;
        private readonly Button auto, reset, send, withdraw;
        private readonly ComboBox target;
        private readonly Label[] lanes, details, explanations;
        internal Action<Control,Point,string> PlayerMenu42;
        internal Action<Player> Tactical42;
        private readonly Button[] assignment;
        private readonly ComboBox[] picks;
        private readonly CheckBox[] locks;
        private readonly Button[] profile;
        private readonly Panel[] cards;
        private readonly string[][] drafts;
        private readonly bool[][] pins;
        private Player[] options = new Player[0];
        private bool updating, reflowing, ready;
        private string feedback, previousResult;
        private LineAgreement seen;

        private int Index { get { return target.SelectedIndex; } }
        private string[] Chosen { get { return drafts[Index]; } }
        private int Px(int units) { return (int)Math.Ceiling(units * normal.Height / 19.0); }

        private Label Caption(Control parent, Color color, bool strong = false)
        {
            var label = new Label { ForeColor = color, AutoSize = false, Font = strong ? bold : normal,
                TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
            parent.Controls.Add(label);
            return label;
        }

        private static ComboBox Choice(Control parent, string name)
        {
            var box = new ComboBox { Name = name, DropDownStyle = ComboBoxStyle.DropDownList,
                IntegralHeight = false, MaxDropDownItems = 12 };
            parent.Controls.Add(box);
            return box;
        }

        private Button ActionButton(Control parent, string name, string text, bool main = false)
        {
            var button = new Button { Name = name, Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            button.FlatAppearance.BorderSize = 1;
            Action style = () => {
                button.BackColor = !button.Enabled ? Color.FromArgb(232, 236, 239) : main ? Blue : Color.White;
                button.ForeColor = main ? Color.White : Blue;
                button.FlatAppearance.BorderColor = button.Enabled && main ? Blue : Color.FromArgb(188, 206, 217);
            };
            style();
            button.EnabledChanged += (s, e) => style();
            parent.Controls.Add(button);
            return button;
        }

        internal LineEditor32(Career game, bool defence, string title, Font font, Player selected,
            Func<Func<string>, string> change, Action<Player, Form> open)
        {
            Career = game;
            Club = game.Club;
            this.defence = defence;
            position = defence ? "Защитник" : "Нападающий";
            width = defence ? 2 : 3;
            int count = defence ? 3 : 4;
            drafts = new string[count][];
            pins = Enumerable.Range(0, count).Select(i => new bool[width]).ToArray();
            Text = title;
            AutoScaleMode = AutoScaleMode.None;
            normal = (Font)font.Clone();
            bold = new Font(normal, FontStyle.Bold);
            Font = normal;
            BackColor = Color.White;
            MinimumSize = new Size(460, 430);
            ClientSize = new Size(Px(1048), Px(defence ? 655 : 785));
            heading = Caption(this, Color.White, true);
            heading.BackColor = Ink;
            heading.Padding = new Padding(Px(14), 0, Px(8), 0);
            target = Choice(this, "group");
            target.AccessibleName = "Место в заявке";
            target.Items.AddRange(Enumerable.Range(1, count).Select(n => Career.CombinationName(defence, n)).ToArray());
            auto = ActionButton(this, "suggest", "Подобрать расстановку", true);
            reset = ActionButton(this, "reset", "Как у тренера");
            Controls.Add(scroll);
            scroll.Controls.Add(sheet);
            coach = Caption(sheet, Ink, true);
            notice = Caption(sheet, Blue, true);
            lanes = new Label[width];
            picks = new ComboBox[width];
            locks = new CheckBox[width];
            profile = new Button[width];
            assignment = new Button[width];
            details = new Label[width];
            explanations = new Label[width];
            cards = new Panel[width];
            for (int i = 0; i < width; i++)
            {
                int slot = i;
                Panel row = cards[i] = new Panel { Name = "row", BackColor = Ice };
                sheet.Controls.Add(row);
                lanes[i] = Caption(row, Blue, true);
                picks[i] = Choice(row, "pick" + i);
                picks[i].AccessibleName = LineFit32.Places[(defence ? 3 : 0) + i];
                picks[i].DropDownWidth = Px(510);
                picks[i].DropDownHeight = Px(290);
                locks[i] = new CheckBox { Name = "pin" + i, Text = "Закрепить", ForeColor = Ink,
                    AccessibleName = "Закрепить " + picks[i].AccessibleName };
                row.Controls.Add(locks[i]);
                profile[i] = ActionButton(row, "card" + i, "Карточка");
                assignment[i] = ActionButton(row,"assignRole"+i,"Роль");
                assignment[i].Click+=(s,e)=>{
                    var p=options.FirstOrDefault(x=>x.Id==Chosen[slot]);
                    if(p!=null) Tactical42?.Invoke(p);
                };
                details[i] = Caption(row, Ink);
                explanations[i] = Caption(row, Muted);
                picks[i].MouseUp+=(s,e)=>{ if(e.Button==MouseButtons.Right) PlayerMenu42?.Invoke(picks[slot],e.Location,Chosen[slot]); };
                profile[i].Click += (s, e) => {
                    var p = options.FirstOrDefault(x => x.Id == Chosen[slot] && x.Team == Club);
                    if (p != null) open(p, this);
                };
                locks[i].CheckedChanged += (s, e) => {
                    if (!updating) pins[Index][slot] = locks[slot].Checked;
                };
                picks[i].SelectedIndexChanged += (s, e) => {
                    int choice = picks[slot].SelectedIndex;
                    if (updating || choice < 0 || choice >= options.Length) return;
                    string id = options[choice].Id;
                    int prior = Array.IndexOf(Chosen, id);
                    if (prior >= 0) Chosen[prior] = Chosen[slot];
                    Chosen[slot] = id;
                    feedback = null;
                    Reload();
                };
            }
            analysis = Caption(sheet, Ink, true);
            hint = Caption(sheet, Muted);
            send = ActionButton(this, "send", "Предложить тренеру на 7 дней", true);
            withdraw = ActionButton(this, "withdraw", "Снять план");

            var starters = Unit(game.ClubSelection());
            int at = selected == null || selected.Position != position ? 0 : Array.IndexOf(starters, selected);
            seen = game.CurrentAgreement(defence);
            target.SelectedIndex = seen != null && seen.Number >= 1 && seen.Number <= count
                ? seen.Number - 1 : Math.Max(0, at / width);
            if (at < 0 && seen == null && selected.Team == Club && selected.ReturnDay <= game.Day)
            {
                drafts[Index] = Slice(starters);
                Chosen[width - 1] = selected.Id;
            }
            target.SelectedIndexChanged += (s, e) => { feedback = null; Reload(true); };
            reset.Click += (s, e) => {
                drafts[Index] = null;
                Array.Clear(pins[Index], 0, width);
                feedback = null;
                Reload(true);
            };
            auto.Click += (s, e) => {
                var squad = Career.ClubSelection();
                var best = LineAdvice32.Review(game, squad, defence, Index + 1, Chosen, pins[Index]);
                if (best != null)
                {
                    bool kept = Chosen.SequenceEqual(best.Ids);
                    feedback = "Проверили " + best.Trials + (best.Trials == 1 ? " вариант. " : best.Trials == 2 ? " варианта. " : " вариантов. ") +
                        (kept ? "Оставили текущий порядок." : "Переставили игроков в предложении.");
                    drafts[Index] = best.Ids;
                }
                Reload(true);
            };
            send.Click += (s, e) => {
                var ids = Chosen.ToArray();
                int number = Index + 1;
                feedback = previousResult = null;
                change(()=>DeskCommands231.Notice(Decision231.Local(game,Order.Local(game,"line").Pair(defence,number,ids))));
                foreach (var group in pins) Array.Clear(group, 0, width);
                Reload(true);
            };
            withdraw.Click += (s, e) => {
                seen = null;
                previousResult = change(()=>DeskCommands231.Notice(Decision231.Local(game,Order.Local(game,"unline").With(defence?1:0))));
                Array.Clear(drafts, 0, count);
                feedback = null;
                Reload(true);
            };
            ready = true;
            Reload();
        }

        private Player[] Unit(MatchSelection squad) { return defence ? squad.Defenders : squad.Forwards; }

        private string[] Slice(Player[] unit)
        {
            return Enumerable.Range(Index * width, width).Select(i => unit.ElementAtOrDefault(i)?.Id).ToArray();
        }

        internal void Reload(bool top = false)
        {
            if (updating || IsDisposed) return;
            updating = true;
            try
            {
                var squad = Career.ClubSelection();
                var unit = Unit(squad);
                var actual = Slice(unit);
                if (drafts[Index] == null) drafts[Index] = actual.ToArray();
                options = Career.DepthChart(position, squad).Where(p => p.Team == Club && !p.InSystem &&
                    !p.Retired && p.ReturnDay <= Career.Day).ToArray();
                var names = options.Select(p => {
                    int n = Array.IndexOf(unit, p);
                    return p.Name + "   ·   " + (n < 0 ? "Резерв" : Career.CombinationName(defence, n / width + 1))
                        + (ForeignQuota.CountsFor(Club,p,Career.SeasonYear) ? "   ·   легионер" : "");
                }).ToArray();
                heading.Text = Hockey.Clubs[Club] + "    /    " + Career.HeadName(Club) + "    /    " + Hockey.Styles[Career.Style];
                coach.Text = "В заявке тренера     " + string.Join("      ", actual.Select((id, i) =>
                    picks[i].AccessibleName + "  " + (unit.ElementAtOrDefault(Index * width + i)?.Name ?? "свободно")));
                var baseline = LineAdvice32.Review(Career, squad, defence, Index + 1, actual);
                var draft = LineAdvice32.Review(Career, squad, defence, Index + 1, Chosen);
                string error = draft == null ? Career.CheckDraft32(squad, defence, Index + 1, Chosen) : null;
                for (int i = 0; i < width; i++)
                {
                    locks[i].Checked = pins[Index][i];
                    var box = picks[i];
                    box.BeginUpdate();
                    box.Items.Clear();
                    box.Items.AddRange(names);
                    box.SelectedIndex = Array.FindIndex(options, p => p.Id == Chosen[i]);
                    box.EndUpdate();
                    assignment[i].Enabled = profile[i].Enabled = locks[i].Enabled = box.SelectedIndex >= 0;
                    lanes[i].Text = box.AccessibleName;
                    var person=box.SelectedIndex<0 ? null : options[box.SelectedIndex];
                    var order=person==null?null:draft?.Plan.Get(person);
                    assignment[i].Text=order==null?"Роль…":order.Title+(person.Order42(0)!=null?" •":" ›");
                    if (box.SelectedIndex < 0)
                    {
                        details[i].Text = "Выберите доступного игрока.";
                        explanations[i].Text = "";
                        continue;
                    }
                    var fit = draft?.Fits[i] ?? new LineFit32(Career, options[box.SelectedIndex], defence, Index + 1, i);
                    int prior = Array.IndexOf(actual, Chosen[i]);
                    var old = prior < 0 ? null : baseline?.Fits[prior];
                    details[i].Text = fit.Hand + "   ·   усталость " + fit.Fatigue.ToString("F0") + "/100   ·   " + fit.Positions;
                    explanations[i].Text = fit.Place + " — " + fit.Suitability + ".   " + (order==null?fit.Compare(old):order.Task);
                    explanations[i].ForeColor = fit.Level <= 0 ? Amber : fit.Estimate ? Muted : Green;
                }
                var active = Career.CurrentAgreement(defence);
                if (active == null && seen != null)
                {
                    previousResult = Career.Day >= seen.Until ? "Срок обсуждения истёк." :
                        Career.HeadName(Club) != seen.Coach ? "Сменился тренер. Прежний план закрыт." :
                        "Игрок покинул основной состав. Прежний план закрыт.";
                }
                seen = active;
                auto.Enabled = draft != null;
                send.Enabled = draft != null && active == null;
                withdraw.Enabled = active != null && active.Accepted;
                string status = active == null ? previousResult : Career.LineStatus(defence, squad);
                bool warn = active != null && (!active.Accepted || status != active.Decision);
                if (status != null && error != null && status.Contains(error)) error = null;
                notice.ForeColor = warn || error != null ? Amber : active != null ? Green : Blue;
                notice.Text = string.Join("\r\n", new[] { status, error, feedback }.Where(t => !string.IsNullOrEmpty(t)));
                analysis.Text = draft == null ? "" : draft.Plan.Summary+"\r\n"+draft.Delta(baseline) + "   " + draft.Chemistry;
                hint.Text = "Роли рассчитаны для этой расстановки. Нажмите на роль, чтобы открыть действующую заявку и закрепить задание (•). " +
                    "Флажок «Закрепить» сохраняет только место при подборе расстановки.";
            }
            finally { updating = false; }
            Arrange(top);
        }

        private static int HeightOf(Label label, int width)
        {
            if (label.Text.Length == 0) return 0;
            return TextRenderer.MeasureText(label.Text, label.Font, new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + 3;
        }

        private void Arrange(bool top)
        {
            if (!ready || reflowing || IsDisposed) return;
            reflowing = true;
            int offset = top ? 0 : -scroll.AutoScrollPosition.Y;
            scroll.SuspendLayout();
            try
            {
                scroll.AutoScrollPosition = Point.Empty;
                int margin = Px(12), gap = Px(7), bar = Px(38), w = ClientSize.Width - margin * 2;
                int y = HeightOf(heading, w - Px(12)) + Px(14);
                heading.SetBounds(0, 0, ClientSize.Width, y);
                y += gap;
                bool stack = w < Px(564);
                int load = Px(143);
                int group = stack ? w - gap - load : Px(165);
                target.SetBounds(margin, y + (bar - target.PreferredHeight) / 2, group, target.PreferredHeight);
                reset.SetBounds(margin + w - load, y, load, bar);
                if (stack) y += bar + gap;
                auto.SetBounds(stack ? margin : margin + group + gap, y, stack ? w : w - group - load - 2 * gap, bar);
                y += bar + gap;
                int bottom = ClientSize.Height - gap - bar;
                int release = Px(126);
                if (w < Px(430)) bottom -= Px(23);
                send.SetBounds(margin, bottom, w - release - gap, ClientSize.Height - gap - bottom);
                withdraw.SetBounds(margin + w - release, bottom, release, send.Height);
                scroll.SetBounds(0, y, ClientSize.Width, Math.Max(1, bottom - gap - y));
                int content = w - SystemInformation.VerticalScrollBarWidth, inner = content - 2 * margin;
                int t = gap;
                foreach (var label in new[] { coach, notice })
                {
                    label.SetBounds(margin, t, content, HeightOf(label, content));
                    if (label.Height > 0) t += label.Height + gap;
                }
                for (int i = 0; i < width; i++)
                {
                    int r = gap, pin = Px(112), open = Px(95), lane = Px(46), jobWidth = Px(196);
                    bool narrow = inner < Px(810);
                    if (narrow)
                    {
                        lanes[i].SetBounds(margin, r, inner, HeightOf(lanes[i], inner));
                        r += lanes[i].Height + gap;
                        picks[i].SetBounds(margin, r, inner, picks[i].PreferredHeight);
                        r += picks[i].Height + gap;
                    }
                    else
                    {
                        lanes[i].SetBounds(margin, r, lane, bar);
                        picks[i].SetBounds(margin + lane, r + (bar - picks[i].PreferredHeight) / 2,
                            inner - lane - jobWidth - pin - open - 3 * gap, picks[i].PreferredHeight);
                    }
                    assignment[i].SetBounds(narrow ? margin : margin+inner-open-pin-jobWidth-2*gap,r,narrow?inner-open-pin-2*gap:jobWidth,bar);
                    locks[i].SetBounds(margin + inner - open - pin - gap, r, pin, bar);
                    profile[i].SetBounds(margin + inner - open, r, open, bar);
                    r += bar + gap / 2;
                    foreach (var label in new[] { details[i], explanations[i] })
                    {
                        label.SetBounds(margin, r, inner, HeightOf(label, inner));
                        r += label.Height + 2;
                    }
                    cards[i].SetBounds(margin, t, content, r + gap);
                    t += cards[i].Height + gap;
                }
                foreach (var label in new[] { analysis, hint })
                {
                    label.SetBounds(margin, t, content, HeightOf(label, content));
                    t += label.Height + gap;
                }
                sheet.SetBounds(0, 0, content + margin * 2, t);
                scroll.AutoScrollMinSize = new Size(0, t);
            }
            finally
            {
                scroll.ResumeLayout(true);
                scroll.AutoScrollPosition = new Point(0, offset);
                reflowing = false;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Arrange(false);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { normal?.Dispose(); bold?.Dispose(); }
        }
    }
}
