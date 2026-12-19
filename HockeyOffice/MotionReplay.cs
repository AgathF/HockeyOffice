using System;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Local playback only. The slider indexes the original M3 frames, including
    // the extra shootout slides, and never indexes a display sample.
    internal sealed class MotionReplay : Form
    {
        private readonly Timer timer = new Timer();
        private readonly IceClock pace;
        private readonly int[] intervals;
        private readonly PeriodGame game;
        private readonly RinkBoard board = new RinkBoard { Dock = DockStyle.Fill };
        private readonly ComboBox view = new ComboBox { Width = 185, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button play = new Button { AutoSize = true, Text = "Воспроизвести" };
        private readonly ComboBox speed = new ComboBox { Width = 73, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox smooth = new CheckBox { Text = "Плавно", AutoSize = true, Checked = true, Margin = new Padding(6,6,6,3) };
        private readonly TrackBar timeline = new TrackBar { Dock = DockStyle.Bottom, LargeChange = 12, TickStyle = TickStyle.None };
        private bool advancing;

        internal MotionReplay(PeriodGame match, string[] speeds, int[] milliseconds)
        {
            game = match;
            intervals = milliseconds;
            pace = new IceClock(timer);
            Text = "Площадка · " + Hockey.Clubs[game.Home] + " — " + Hockey.Clubs[game.Visitors];
            ClientSize = new Size(835,565);
            MinimumSize = new Size(640,450);
            StartPosition = FormStartPosition.CenterParent;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(5) };
            view.Items.AddRange(RinkBoard.Views);
            view.SelectedIndex = board.Mode = 1;
            speed.Items.AddRange(speeds);
            speed.SelectedIndex = 0;
            timeline.Maximum = game.Playback321 - 1;
            timeline.Value = game.Period == 3 ? 0 : timeline.Maximum;
            bar.Controls.AddRange(new Control[]{view,play,speed,smooth});
            if (game.Playback321 > game.FrameCount)
            {
                var shootout = new Button { Text = "Буллиты", AutoSize = true };
                shootout.Click += delegate { Pause(); timeline.Value = game.FrameCount; };
                bar.Controls.Add(shootout);
            }
            Controls.AddRange(new Control[]{board,timeline,bar});
            UpdateBoard();
            view.SelectedIndexChanged += delegate
            {
                board.Mode = view.SelectedIndex;
                smooth.Enabled = board.Mode != 2;
                board.StopMotion();
            };
            smooth.CheckedChanged += delegate { board.Smooth = smooth.Checked; };
            speed.SelectedIndexChanged += delegate { UpdateBoard(); };
            timeline.ValueChanged += delegate
            {
                if (advancing) UpdateBoard();
                else { pace.Seek(); board.StopMotion(); Pause(); } // Manual seek.
            };
            timer.Tick += delegate { pace.Pulse(Advance); };
            play.Click += delegate
            {
                if (timer.Enabled) { Pause(); return; }
                bool resume=board.PausedMotion;
                if (!resume && timeline.Value == timeline.Maximum) timeline.Value = 0;
                timer.Start();
                UpdateBoard();
                if (!resume && IceMotion.Continuous(game,timeline.Value + 1)) Advance();
            };
            VisibleChanged += delegate { if (!Visible && timer.Enabled) Pause(); };
        }

        private void UpdateBoard()
        {
            // Keep the readable dwell on M3 shootout cards at all four speeds.
            pace.Sync(timeline.Value >= game.FrameCount ? 2200 : intervals[speed.SelectedIndex]);
            board.ShowFrame(game,timeline.Value,timer.Enabled ? pace.Interval : 0,pace.Elapsed);
            play.Text = timer.Enabled ? "Пауза" : "Воспроизвести";
        }

        private void Pause()
        {
            timer.Stop();
            UpdateBoard();
        }

        private void Advance()
        {
            if (timeline.Value >= timeline.Maximum) { Pause(); return; }
            advancing = true;
            try { timeline.Value++; }
            finally { advancing = false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }
}