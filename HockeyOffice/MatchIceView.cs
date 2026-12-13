using System;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class MatchIceView : UserControl
	{
		private readonly IcePanel cards = new IcePanel();

		private readonly RinkBoard board = new RinkBoard
		{
			Mode = 1
		};

		private readonly CheckBox show = new CheckBox
		{
			Height = 25,
			Text = "Тактическая доска",
			AutoSize = true
		};

		private readonly CheckBox smooth = new CheckBox
		{
			Text = "Плавно", AutoSize = true, Checked = true
		};

		private readonly Career career;

		private PeriodGame current;

		private bool arranging;

		internal MatchIceView(Career game)
		{
			MatchIceView matchIceView = this;
			base.AutoScaleMode = AutoScaleMode.None;
			AutoScroll = true;
			career = game;
			show.Checked = !game.HideTacticalBoard;
			base.Controls.AddRange(new Control[] { cards, board, show, smooth });
			smooth.CheckedChanged += delegate { board.Smooth = smooth.Checked; };
			CheckBox checkBox = show;
			EventHandler value = delegate
			{
				game.HideTacticalBoard = !matchIceView.show.Checked;
				matchIceView.Arrange();
			};
			checkBox.CheckedChanged += value;
			base.Resize += delegate
			{
				Arrange();
			};
			base.FontChanged += delegate
			{
				Arrange();
			};
			cards.FontChanged += delegate
			{
				Arrange();
			};
		}

		internal void Arrange()
		{
			if (career == null || arranging)
			{
				return;
			}
			arranging = true;
			try
			{
				bool flag = current != null && current.Spatial;
				show.Enabled = flag;
				show.Checked = !career.HideTacticalBoard;
				bool flag2 = flag && show.Checked;
				bool flag3 = !career.HideIceCards || !flag2;
				board.Visible = flag2;
				smooth.Enabled = flag2;
				cards.Visible = flag3;
				int num = Math.Max(26, show.PreferredSize.Height + 4);
				bool wrap = show.PreferredSize.Width + smooth.PreferredSize.Width + 16 > ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
				if (wrap) num += smooth.PreferredSize.Height + 3;
				int num2 = Math.Max(0, base.ClientSize.Height - num);
				int num3 = Math.Max(20, Math.Min(80, career.CardsPercent));
				int verticalScrollBarWidth = SystemInformation.VerticalScrollBarWidth;
				int num4 = Math.Max(1, base.Width - verticalScrollBarWidth);
				int val = cards.MinimumFor(num4);
				int num5 = (flag3 ? Math.Max(val, flag2 ? (num2 * num3 / 100) : num2) : 0);
				int num6 = (flag2 ? Math.Max(Math.Min(395, num4 * 355 / 680 + 112), num2 - num5) : 0);
				Size size = new Size(0, (num + num6 + num5 > base.ClientSize.Height) ? (num + num6 + num5) : 0);
				if (base.AutoScrollMinSize != size)
				{
					base.AutoScrollMinSize = size;
					if (size.Height == 0)
					{
						base.AutoScrollPosition = Point.Empty;
					}
				}
				Point autoScrollPosition = base.AutoScrollPosition;
				int num7 = num + autoScrollPosition.Y;
				int width = ((size.Height > 0) ? num4 : Math.Max(1, base.Width));
				show.Location = autoScrollPosition;
				smooth.Location = wrap ? new Point(show.Left, show.Bottom + 3) : new Point(show.Right + 16, show.Top);
				cards.SetBounds(autoScrollPosition.X, num7 + (career.BoardFirst ? num6 : 0), width, num5);
				board.SetBounds(autoScrollPosition.X, num7 + ((!career.BoardFirst) ? num5 : 0), width, num6);
			}
			finally
			{
				arranging = false;
			}
		}

		internal void ShowShift(PeriodGame game, IceClock clock = null)
		{
			current = game;
			cards.ShowShift(game);
			Arrange();
			board.ShowFrame(game, game == null ? 0 : Math.Max(0, game.Playback321 - 1),
				clock == null ? 0 : clock.Interval, clock == null ? 0 : clock.Elapsed);
		}
	}
}
