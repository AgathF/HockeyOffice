using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Squad indices rather than repeated player IDs in archived match sheets.
    public sealed class ShiftStats41
    {
        [XmlAttribute] public int A;
        [XmlAttribute] public int B;
        [XmlAttribute, DefaultValue(-1)] public int C = -1;
        [XmlAttribute] public int Seconds;
        [XmlAttribute, DefaultValue(0)] public int Shots;
        [XmlAttribute, DefaultValue(0)] public int Faced;
        [XmlAttribute, DefaultValue(0)] public int Scored;
        [XmlAttribute, DefaultValue(0)] public int Against;
    }

    public partial class MatchPlayer
    {
        [XmlAttribute, DefaultValue(0)] public int PPG41;
        [XmlAttribute, DefaultValue(0)] public int SHG41;
    }

    public partial class PeriodGame
    {
        // Negative means that an old game has no detailed data. A 0/0 power play
        // is distinct from a missing denominator.
        [XmlAttribute, DefaultValue(-1)] public int PowerHome41 = -1;
        [XmlAttribute, DefaultValue(-1)] public int PowerAway41 = -1;
        [XmlElement("u41")] public List<ShiftStats41> Units41 = new List<ShiftStats41>();
        private readonly ShiftStats41[] active41 = new ShiftStats41[4];

        // 2023/24 through 2025/26, weighted per game (playoff-data.csv).
        // Opportunity rate changes separately from conversion. Keep overtime,
        // goalie pulls and special teams out of the even-strength adjustment.
        internal static double RefereeFactor41(int stage)
        {
            return stage >= 2 ? (1319.0 / 243) / (14543.0 / 2312) : 1;
        }
        internal const double PlayoffFinish41 = 0.954;
        // The 0.40 spatial model delivered about 9% goals per advantage in a
        // 250-game test. Adjust generation AND quality of shots, never the final score.
        internal double PpVolume41 { get { return Stage > 0 && UnitMovement ? 1.71 : 1; } }
        internal double PpFinish41 { get { return Stage > 0 && UnitMovement ? 1.53 : 1; } }

        // Calibration.Goals already includes style, player fit and familiarity.
        // Old spatial simulation also raised chance volume as every partnership
        // matured. Center the *common* pace of both teams, keeping their ratio.
        // No RNG, no dependence on the current score or the eventual outcome.
        private bool paceReady41;
        private double shotPace41 = 1.0, conversion41 = 1.0;

        private void PreparePace41()
        {
            if (paceReady41 || Stage < 1 || !UnitMovement || !DetailedActions) return;
            paceReady41 = true;
            double combined = Rates[0] + Rates[1];
            if (combined <= 0) return;
            double cohesion = Squad.Where(p => !p.Goalie && p.PartnerRatings != null)
                .Select(p => p.PartnerRatings.OrderByDescending(x => x).Take(4).DefaultIfEmpty().Average())
                .DefaultIfEmpty().Average();
            cohesion = Math.Max(0, Math.Min(32, cohesion));
            shotPace41 = (Stage>=2?.985:1.0) / (1.0 + 0.00295 * cohesion);
            conversion41 = (Stage==1?1.044:1) * Math.Max(0.74, Math.Min(1.07, Math.Pow(5.0 / combined, 0.67)))
                / (1.0 + 0.0031 * cohesion);
        }

        internal int Chances41(int side) { return side == 0 ? PowerHome41 : PowerAway41; }

        internal bool FiveOnFive41(MatchPlayer[][] ice)
        {
            return !EmptyNet[0] && !EmptyNet[1] && ice != null &&
                ice[0] != null && ice[1] != null && ice[0].Length == 5 && ice[1].Length == 5;
        }

        // Called after penalties and substitutions, before each 5 second interval.
        // Never derive chances by dividing penalty minutes or goals by two.
        internal void TrackShift41(MatchPlayer[][] ice, int t, int down, PenaltyVisit[][] serving)
        {
            UnitTime418(down);
            if (t == 0 && UnitMovement)
                PowerHome41 = PowerAway41 = 0;
            Array.Clear(active41, 0, active41.Length);
            if (PowerHome41 < 0) return;
            if (down >= 0 && serving != null)
            {
                var held = serving[down];
                int excess = held.Length - serving[1 - down].Length;
                // Two penalties against one create just one man advantage. Credit
                // the segment that can end first, as in ReleasePenalty.
                int first = (held.Length == 2 && held[1].NextEnd < held[0].NextEnd) ? 1 : 0;
                for (int i = 0; i < excess; ++i)
                {
                    var p = held[i ^ first];
                    byte part = (byte)(p.Minutes == 4 && (p.Released < p.Start + 240 ||
                        t >= p.Start + 120) ? 2 : 1);
                    if (p.Seen41 == part) continue;
                    p.Seen41 = part;
                    if (down == 1) PowerHome41++;
                    else PowerAway41++;
                }
                return;
            }
            if (!FiveOnFive41(ice)) return;
            for (int side = 0; side < 2; side++)
            {
                int a = -1, b = -1, c = -1, d = -1, e = -1, defenders = 0;
                foreach (var player in ice[side])
                {
                    int slot = player.SocialSlot;
                    if (slot < 0 || slot >= Squad.Count || Squad[slot] != player)
                        slot = Squad.IndexOf(player);
                    if (player.Defender)
                    {
                        defenders++;
                        if (d < 0) d = slot;
                        else e = slot;
                    }
                    else if (a < 0) a = slot;
                    else if (b < 0) b = slot;
                    else c = slot;
                }
                if (defenders != 2 || a < 0 || b < 0 || c < 0 || d < 0 || e < 0) continue;
                if (b > c) Swap41(ref b, ref c);
                if (a > b) Swap41(ref a, ref b);
                if (b > c) Swap41(ref b, ref c);
                if (d > e) Swap41(ref d, ref e);
                active41[side] = Shift41(a, b, c);
                active41[2 + side] = Shift41(d, e, -1);
            }
        }

        private static void Swap41(ref int a, ref int b) { int t = b; b = a; a = t; }

        private ShiftStats41 Shift41(int a, int b, int c)
        {
            for (int i = 0; i < Units41.Count; i++)
            {
                var u = Units41[i];
                if (u.A != a || u.B != b || u.C != c) continue;
                u.Seconds += 5;
                return u;
            }
            var created = new ShiftStats41 { A = a, B = b, C = c, Seconds = 5 };
            Units41.Add(created);
            return created;
        }

        internal void UnitShot41(int side, bool goal)
        {
            UnitShot418(side,goal);
            for (int i = 0; i < 4; i++)
            {
                var u = active41[i];
                if (u == null) continue;
                if ((i & 1) == side)
                {
                    u.Shots++;
                    if (goal) u.Scored++;
                }
                else
                {
                    u.Faced++;
                    if (goal) u.Against++;
                }
            }
        }
    }

    internal sealed class LineTotals41
    {
        internal string[] Ids, Names;
        internal int Games, Seconds, Scored, Against, Shots, Faced;
        internal int RecentSeconds, PreviousSeconds, RecentScored, PreviousScored;
        internal double PerHour { get { return Seconds == 0 ? 0 : Scored * 3600.0 / Seconds; } }
    }

    internal sealed class TeamTotals41
    {
        internal int Team, Games, Goals, Against, Shots, Overtime, Regulation, RegAgainst;
        internal int Chances, GoalsPP, ChancesAgainst, ConcededPP, GoalsSH, AgainstSH, PowerTime, KillTime;
        internal static string Percent(int value, int total)
        {
            return total == 0 ? "—" : (100.0 * value / total).ToString("F1") + "%";
        }
        internal string PP { get { return Percent(GoalsPP, Chances); } }
        internal string PK { get { return Percent(ChancesAgainst - ConcededPP, ChancesAgainst); } }
    }

    public partial class Career
    {
        internal IEnumerable<PeriodGame> StatsMatches41(int team, int year, bool playoff)
        {
            return SeasonMatches(year).Where(g => !g.Forfeit && g.Period == 3 &&
                (playoff ? g.Stage >= 2 : g.Stage == 1) &&
                (team < 0 || g.Home == team || g.Visitors == team)).OrderByDescending(g => g.Day);
        }

        internal PeriodGame[] Detailed41(int team, int year, bool playoff, int last)
        {
            var games = StatsMatches41(team, year, playoff);
            if (last > 0) games = games.Take(last);
            return games.Where(g => g.PowerHome41 >= 0 && g.PowerAway41 >= 0).ToArray();
        }

        internal TeamTotals41 TeamStats41(int team, int year, bool playoff, int last = 0)
        {
            var a = new TeamTotals41 { Team = team };
            foreach (var g in Detailed41(team, year, playoff, last))
            {
                int side = g.Home == team ? 0 : 1, rival = 1 - side;
                a.Games++;
                if (g.OvertimeSeconds > 0) a.Overtime++;
                // Deciding shootout attempts count for the match result only.
                a.Goals += g.Score[side] - (g.Shootout && g.Score[side] > g.Score[rival] ? 1 : 0);
                a.Against += g.Score[rival] - (g.Shootout && g.Score[rival] > g.Score[side] ? 1 : 0);
                a.Regulation += (g.Regulation ?? g.Score)[side];
                a.RegAgainst += (g.Regulation ?? g.Score)[rival];
                a.Shots += g.TeamShotsG1(side);
                a.Chances += g.Chances41(side);
                a.ChancesAgainst += g.Chances41(rival);
                a.GoalsPP += g.PowerGoals[side];
                a.ConcededPP += g.PowerGoals[rival];
                a.GoalsSH += g.ShortGoals[side];
                a.AgainstSH += g.ShortGoals[rival];
                a.PowerTime += g.PowerSeconds[side];
                a.KillTime += g.PowerSeconds[rival];
            }
            return a;
        }

        // Join the same three (or two) stable IDs across line changes, club moves
        // and changes of jersey number. Only the match's team is credited.
        internal LineTotals41[] LineStats41(int team, int year, bool playoff, bool pairs = false, int last = 0)
        {
            var groups = new Dictionary<string, LineTotals41>(StringComparer.Ordinal);
            var games = Detailed41(team, year, playoff, last);
            for (int i = 0; i < games.Length; i++)
            {
                var g = games[i];
                var roster = g.Squad;
                foreach (var u in g.Units41)
                {
                    if ((u.C < 0) != pairs || u.A < 0 || u.B < 0 || u.A >= roster.Count ||
                        u.B >= roster.Count || u.C >= roster.Count || g.TeamAt(roster[u.A].Side) != team)
                        continue;
                    var slots = pairs ? new[] { u.A, u.B } : new[] { u.A, u.B, u.C };
                    var skaters = slots.Select(n => roster[n]).OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
                    var ids = skaters.Select(p => p.Id).ToArray();
                    string key = string.Join("\u001F", ids);
                    LineTotals41 line;
                    if (!groups.TryGetValue(key, out line))
                    {
                        line = new LineTotals41 { Ids = ids, Names = skaters.Select(p => p.Name).ToArray() };
                        groups.Add(key, line);
                    }
                    line.Games++;
                    line.Seconds += u.Seconds;
                    line.Scored += u.Scored;
                    line.Against += u.Against;
                    line.Shots += u.Shots;
                    line.Faced += u.Faced;
                    if (i < 5) { line.RecentSeconds += u.Seconds; line.RecentScored += u.Scored; }
                    else if (i < 10) { line.PreviousSeconds += u.Seconds; line.PreviousScored += u.Scored; }
                }
            }
            return groups.Values.OrderByDescending(x => x.Scored).ThenByDescending(x => x.Seconds).ToArray();
        }
    }

    internal partial class Office
    {
        private static string UnitName41(string name)
        {
            var words = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return words.Length <= 1 ? name : words[0][0] + ". " + string.Join(" ", words.Skip(1));
        }

        private void OpenStats41()
        {
            const string caption = "КХЛ · Сочетания и спецбригады";
            if (FocusDesk(caption)) return;
            var f = new Form { Text = caption, Font = Font, MinimumSize = new Size(630, 405),
                ClientSize = new Size(1130, 615), Padding = new Padding(9), BackColor = Color.White };
            var bar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(0, 0, 0, 6) };
            var mode = Choice(new[] { "Клубы · спецбригады", "Тройки нападения", "Пары защитников", "Полевые игроки", "Вратари" });
            var season = Choice(new[] { Career.SeasonName(game.SeasonYear) });
            var stage = Choice(new[] { "Регулярный чемпионат", "Плей-офф" });
            var team = Choice(game.OfficeNames7());
            var span = Choice(new[] { "Весь этап", "Последние 10 игр", "Последние 5 игр" });
            team.SelectedIndex = Array.IndexOf(game.Offices7.ToArray(),game.Club);
            foreach (var box in new[] { mode, season, stage, team, span })
            {
                box.Width = box.Items.Cast<string>().Max(s => TextRenderer.MeasureText(s, Font).Width) + 35;
                bar.Controls.Add(box);
            }
            var history=new Button{Text="История и статистика",AutoSize=true};
            history.Click+=(s,e)=>HistoryWindow5(0,year:game.SeasonYear-Math.Max(0,season.SelectedIndex));
            bar.Controls.Add(history);
            var help = new Label { ForeColor = ink, Dock = DockStyle.Top, Padding = new Padding(4, 4, 4, 8) };
            var links = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true };
            var grid = new SortableTable { Name="PlayersByUnit36", Dock = DockStyle.Fill, ShowItemToolTips = true, ForeColor = ink };
            SetupTable(grid);
            f.Controls.Add(grid);
            f.Controls.Add(links);
            f.Controls.Add(help);
            f.Controls.Add(bar);
            Action fit = delegate
            {
                help.Height = TextRenderer.MeasureText(help.Text, Font,
                    new Size(Math.Max(180, help.Width - 16), int.MaxValue), TextFormatFlags.WordBreak).Height + 20;
            };
            f.ClientSizeChanged += delegate { fit(); };
            int layout = -1;
            bool updating = false;
            Action showLinks = delegate
            {
                while (links.Controls.Count > 0) links.Controls[0].Dispose();
                if (grid.SelectedItems.Count != 1) return;
                var ids = grid.SelectedItems[0].Tag as string[];
                if (ids == null) return;
                foreach (string id in ids)
                {
                    var p = game.FindPro(id);
                    if (p == null) continue;
                    var link = new LinkLabel { AutoSize = true, Text = p.Name, LinkColor = blue,
                        Margin = new Padding(8, 8, 14, 4) };
                    link.LinkClicked += (s,e)=>{if(e.Button==MouseButtons.Left)OpenProfile(p,f);};
                    link.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right)ShowActions42(link,e.Location,p.Id);};
                    links.Controls.Add(link);
                    if(ids.Length==1)
                    {
                        var seasons=new Button{Text="Статистика по сезонам",AutoSize=true};
                        seasons.Click+=(s,e)=>OpenPlayerHistory(p);
                        links.Controls.Add(seasons);
                    }
                }
            };
            grid.SelectedIndexChanged += delegate { if (!updating) showLinks(); };
            grid.ItemActivate += delegate
            {
                if (grid.SelectedItems.Count != 1) return;
                object tag = grid.SelectedItems[0].Tag;
                if (tag is int)
                {
                    team.SelectedItem = Hockey.Clubs[(int)tag];
                    mode.SelectedIndex = 1;
                }
                var ids = tag as string[];
                if (ids != null && ids.Length == 1) OpenProfile(game.FindPro(ids[0]), f);
            };
            Action refresh = delegate
            {
                if (updating || grid.IsDisposed) return;
                updating = true;
                grid.BeginUpdate();
                try
                {
                    while (season.Items.Count < game.SeasonYear - 2025)
                    {
                        bool now = season.SelectedIndex == 0;
                        season.Items.Insert(0, Career.SeasonName(2026 + season.Items.Count));
                        if (now) season.SelectedIndex = 0;
                    }
                    int year = game.SeasonYear - Math.Max(0, season.SelectedIndex);
                    int view = mode.SelectedIndex, clubId = game.Offices7.ElementAt(team.SelectedIndex);
                    bool cup = stage.SelectedIndex == 1;
                    int count = new[] { 0, 10, 5 }[span.SelectedIndex];
                    team.Enabled = view != 0;
                    grid.Items.Clear();
                    if (view != layout)
                    {
                        grid.ClearSort();
                        grid.Columns.Clear();
                        layout = view;
                        string[][] titles =
                        {
                            new[] { "Клуб", "И", "ГБ", "Попытки Б", "% Б", "Проп. М", "Попытки М", "% М", "ГМ", "Проп. Б", "Время Б", "Время М", "Шайбы +", "Шайбы −", "Броски", "ОТ" },
                            new[] { "Тройка", "И", "Время", "Забили", "Проп.", "Разница", "Голы / 60", "Броски", "По воротам", "Тренд" },
                            new[] { "Пара", "И", "Время", "Забили", "Проп.", "Разница", "Голы / 60", "Броски", "По воротам", "Тренд" },
                            new[] { "Хоккеист", "Амплуа", "И", "Г", "П", "О", "Броски", "Реализация", "ГБ", "ГМ", "Время Б", "Время М", "Время / И", "Штр." },
                            new[] { "Вратарь", "И", "Время", "Броски", "Спасения", "Проп.", "% отражённых", "Проп. / 60", "Время М" }
                        };
                        foreach (var title in titles[view])
                        {
                            int w = TextRenderer.MeasureText(title + "  ▲", Font).Width + 18;
                            if (grid.Columns.Count == 0) w = Math.Max(w, view == 1 ? 375 : view == 2 ? 270 : 190);
                            grid.Columns.Add(title, Math.Max(w, 56));
                        }
                        TrackTable41(grid, new[] { "stats.clubs", "stats.trios", "stats.pairs", "stats.skaters", "stats.goalies" }[view]);
                    }

                    int target = view == 0 ? -1 : clubId;
                    var selected = game.StatsMatches41(target, year, cup).ToArray();
                    var details = game.Detailed41(target, year, cup, view == 0 ? 0 : count);
                    var fmt = new Func<int, int, string>(TeamTotals41.Percent);
                    string note;
                    if (view == 0)
                    {
                        int n = details.Length;
                        double avg = n == 0 ? 0 : details.Sum(m => (m.Regulation ?? m.Score).Sum()) / (double)n;
                        note = "ГБ и ГМ — голы в большинстве и меньшинстве. % Б — реализация, % М — нейтрализация. "
                            + "Двойной щелчок по клубу открывает тройки.";
                        if (count == 0 && n > 0)
                            note += "   Лига за 60 минут — " + avg.ToString("F2") + " шайбы за игру. Овертаймов — "
                                + details.Count(m => m.OvertimeSeconds > 0) + " из " + n + ".";
                        var rows = game.Khl7(year).Select(t => game.TeamStats41(t, year, cup, count))
                            .Where(a => a.Games != 0).OrderByDescending(a => a.GoalsPP / (double)Math.Max(1, a.Chances));
                        foreach (var a in rows)
                        {
                            var row = grid.Items.Add(new ListViewItem(new[] {
                                Hockey.Clubs[a.Team], a.Games.ToString(), a.GoalsPP.ToString(), a.Chances.ToString(), a.PP,
                                a.ConcededPP.ToString(), a.ChancesAgainst.ToString(), a.PK, a.GoalsSH.ToString(), a.AgainstSH.ToString(),
                                MatchPlayer.Clock(a.PowerTime), MatchPlayer.Clock(a.KillTime), a.Goals.ToString(),
                                a.Against.ToString(), a.Shots.ToString(), a.Overtime.ToString() }));
                            row.Tag = a.Team;
                            row.ToolTipText = "Голы без послематчевых бросков. Проп. М и Проп. Б — пропущено в меньшинстве и большинстве.";
                            if (a.Team == game.Club) row.BackColor = Color.FromArgb(224, 240, 249);
                        }
                    }
                    else if (view == 1 || view == 2)
                    {
                        note = "5 на 5 с вратарями. Голы и броски всей команды, пока это сочетание на льду. "
                            + "Тренд показывает голы за предыдущие пять матчей клуба и последние пять. "
                            + "Выберите строку для перехода к профилям.";
                        foreach (var u in game.LineStats41(clubId, year, cup, view == 2, count))
                        {
                            string trend = (u.PreviousSeconds == 0 ? "—" : u.PreviousScored.ToString()) + " → "
                                + (u.RecentSeconds == 0 ? "—" : u.RecentScored.ToString());
                            var row = grid.Items.Add(new ListViewItem(new[] {
                                string.Join("  ·  ", u.Names.Select(UnitName41)), u.Games.ToString(), MatchPlayer.Clock(u.Seconds),
                                u.Scored.ToString(), u.Against.ToString(), (u.Scored - u.Against).ToString(),
                                u.PerHour.ToString("F2"), u.Shots.ToString(), u.Faced.ToString(), trend }));
                            row.Tag = u.Ids;
                            row.ToolTipText = string.Join("  ·  ", u.Names) + Environment.NewLine + "Время за два отрезка   "
                                + MatchPlayer.Clock(u.PreviousSeconds) + " → " + MatchPlayer.Clock(u.RecentSeconds);
                        }
                    }
                    else
                    {
                        note = (view == 3 ? "ГБ и ГМ — личные голы в большинстве и меньшинстве. Время Б и М указано суммарно."
                            : "Проп. / 60 — пропущенные шайбы за 60 минут на льду. Время М — игра в меньшинстве.")
                            + " Послематчевые броски исключены. Двойной щелчок открывает профиль.";
                        var grouped = details.SelectMany(g => g.Squad.Where(p => g.TeamAt(p.Side) == clubId &&
                            p.Played && p.Goalie == (view == 4))).GroupBy(p => p.Id)
                            .OrderByDescending(x => x.Sum(p => view == 4 ? p.IceSeconds : p.Goals + p.Assists));
                        foreach (var group in grouped)
                        {
                            var skater = group.First();
                            int games = group.Count(), goals = group.Sum(p => p.Goals), passes = group.Sum(p => p.Assists);
                            int shots = group.Sum(p => p.Shots), saves = group.Sum(p => p.Saves), allowed = group.Sum(p => p.Against);
                            int time = group.Sum(p => p.IceSeconds), pk = group.Sum(p => p.KillSeconds);
                            var cells = view == 3 ? new[] {
                                skater.Name, skater.Defender ? "Защитник" : "Нападающий", games.ToString(), goals.ToString(),
                                passes.ToString(), (goals + passes).ToString(), shots.ToString(), fmt(goals, shots),
                                group.Sum(p => p.PPG41).ToString(), group.Sum(p => p.SHG41).ToString(),
                                MatchPlayer.Clock(group.Sum(p => p.PowerSeconds)), MatchPlayer.Clock(pk),
                                MatchPlayer.Clock(time / games), group.Sum(p => p.Minutes).ToString()
                            } : new[] {
                                skater.Name, games.ToString(), MatchPlayer.Clock(time), (saves + allowed).ToString(), saves.ToString(),
                                allowed.ToString(), fmt(saves, saves + allowed), time == 0 ? "—" : (allowed * 3600.0 / time).ToString("F2"),
                                MatchPlayer.Clock(pk)
                            };
                            grid.Items.Add(new ListViewItem(cells) { Tag = new[] { group.Key }, ForeColor = blue });
                        }
                    }
                    int missing = selected.Count(g => g.PowerHome41 < 0);
                    if (grid.Items.Count == 0)
                        note = "Подходящих матчей пока нет. Измените сезон, этап или клуб.";
                    if (missing > 0)
                        note += "   Матчи до 0.41 без подробных данных за этап — " + missing + ". В расчёт они не входят.";
                    help.Text = note;
                    fit();
                    showLinks();
                }
                finally
                {
                    grid.EndUpdate();
                    updating = false;
                }
            };
            foreach (var box in new[] { mode, season, stage, team, span })
                box.SelectedIndexChanged += delegate { refresh(); };
            refresh();
            ShowDesk(f, refresh);
        }
    }
}
