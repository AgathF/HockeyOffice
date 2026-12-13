using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class IcePanel : Panel
	{
		private readonly Dictionary<string, Image> portraits = new Dictionary<string, Image>();

		private readonly ToolTip tip = new ToolTip();

		private readonly List<KeyValuePair<Rectangle, string>> labels = new List<KeyValuePair<Rectangle, string>>();

		private PeriodGame match;

		private int Columns
		{
			get
			{
				return ColumnsFor(base.ClientSize.Width);
			}
		}

		private int Band
		{
			get
			{
				return Font.Height + 7;
			}
		}

		private int RowSize
		{
			get
			{
				return Math.Max(2 * Font.Height + 12, Math.Min(98, (base.ClientSize.Height - 3 * Band - 8) / (12 / Columns)));
			}
		}

		internal Rectangle[] Cells
		{
			get
			{
				return labels.Select((KeyValuePair<Rectangle, string> x) => x.Key).ToArray();
			}
		}

		public IcePanel()
		{
			AutoScroll = false;
			DoubleBuffered = true;
			BackColor = Color.FromArgb(239, 244, 248);
			base.ResizeRedraw = true;
			EventHandler value = delegate
			{
				Fit();
			};
			base.Resize += value;
			base.FontChanged += delegate
			{
				Fit();
			};
		}

		private int ColumnsFor(int width)
		{
			int num = Math.Max(174, Font.Height * 10);
			if (width < 3 * num + 10)
			{
				if (width < 2 * num + 10)
				{
					return 1;
				}
				return 2;
			}
			return 3;
		}

		internal int MinimumFor(int width)
		{
			return 8 + 3 * Band + 12 / ColumnsFor(width) * (2 * Font.Height + 12);
		}

		private void Fit()
		{
			Invalidate();
		}

		public void ShowShift(PeriodGame game)
		{
			match = game;
			Invalidate();
		}

		internal static MatchPlayer[] OnIce(PeriodGame g, int side)
		{
			MatchPlayer[] squad = g.Squad.Where((MatchPlayer p) => p.Side == side).ToArray();
			string[] array = ((side == 0) ? g.HomeIceIds : g.AwayIceIds);
			if (array != null && array.Length > 0)
			{
				return (from id in array
					select squad.FirstOrDefault((MatchPlayer p) => p.Id == id) into p
					where p != null
					select p).ToArray();
			}
			string[] array2 = ((side == 0) ? g.HomeIce : g.AwayIce);
			if (array2 != null && array2.Length > 0)
			{
				return (from n in array2
					select squad.FirstOrDefault((MatchPlayer p) => n == p.Name || n == p.Name + " (вр.)") into p
					where p != null
					select p).ToArray();
			}
			if (!g.LiveModel || g.Elapsed > 0)
			{
				return new MatchPlayer[0];
			}
			ShiftRotation shiftRotation = new ShiftRotation(squad.Where((MatchPlayer p) => !p.Goalie).ToArray(), g.BenchProfile[side]);
			return shiftRotation.OnIce(0, 0, 0, null).Concat(squad.Where((MatchPlayer p) => p.Goalie && p.Played).Take(1)).ToArray();
		}

		private Image Portrait(string id)
		{
			Image value;
			if (!portraits.TryGetValue(id, out value))
			{
				if (id == Path.GetFileName(id))
				{
					string text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Portraits", id + ".jpg");
					if (File.Exists(text))
					{
						try
						{
							using (Image original = Image.FromFile(text))
							{
								value = new Bitmap(original);
							}
						}
						catch (ArgumentException)
						{
						}
						catch (IOException)
						{
						}
						catch (OutOfMemoryException)
						{
						}
					}
				}
				portraits[id] = value;
			}
			return value;
		}

		private void TextAt(Graphics g, string value, Rectangle bounds, Color color, TextFormatFlags alignment)
		{
			TextRenderer.DrawText(g, value, Font, bounds, color, alignment | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
		}

		private void Card(Graphics g, MatchPlayer p, int x, int y, int width)
		{
			Rectangle rectangle = new Rectangle(x, y, width - 3, RowSize - 3);
			bool flag = match.Period < 3 && p.Id == match.Carrier;
			g.FillRectangle(flag ? Brushes.LightGoldenrodYellow : Brushes.White, rectangle);
			Image image = Portrait(p.Id);
			string text = p.Name.Split(' ').Last();
			int width2 = TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
			int num = Math.Min(Math.Max(28, width - 18 - width2), Math.Min(66, Math.Min(width / 3, RowSize - 9)));
			Rectangle bounds = new Rectangle(x + 4, y + (rectangle.Height - num) / 2, num, num);
			if (image != null)
			{
				float num2 = Math.Min((float)bounds.Width / (float)image.Width, (float)bounds.Height / (float)image.Height);
				int num3 = (int)((float)image.Width * num2);
				int num4 = (int)((float)image.Height * num2);
				g.DrawImage(image, bounds.X + (bounds.Width - num3) / 2, bounds.Y + (bounds.Height - num4) / 2, num3, num4);
			}
			else
			{
				TextAt(g, string.Concat((from s in p.Name.Split(' ')
					where s.Length > 0
					select s[0]).Take(2)), bounds, Color.SlateGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
			}
			string text2 = (p.Goalie ? "ВР" : (p.Defender ? "З" : "Н"));
			string text3 = ((p.Jersey > 0) ? ("№" + p.Jersey) : "№ —");
			int num5 = bounds.Right + 6;
			int width3 = Math.Max(1, rectangle.Right - num5 - 3);
			int num6 = y + rectangle.Height / 2;
			TextAt(g, text2 + "  " + text3, new Rectangle(num5, num6 - Font.Height - 1, width3, Font.Height + 1), Color.FromArgb(24, 78, 109), TextFormatFlags.Default);
			TextAt(g, text, new Rectangle(num5, num6, width3, Font.Height + 2), Color.Black, TextFormatFlags.Default);
			labels.Add(new KeyValuePair<Rectangle, string>(rectangle, p.Name + " · " + text2 + " · " + text3));
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			labels.Clear();
			if (match == null)
			{
				return;
			}
			Graphics graphics = e.Graphics;
			int width = base.ClientSize.Width;
			int num = 4 + base.AutoScrollPosition.Y;
			int columns = Columns;
			int num2 = (width - 10) / columns;
			if (num2 < 28)
			{
				return;
			}
			for (int i = 0; i < 2; i++)
			{
				MatchPlayer[] array = OnIce(match, i);
				string value = Hockey.Clubs[match.TeamAt(i)] + " · " + ((match.Period == 3) ? "последняя смена" : ((match.ClockSeconds == 0) ? "стартовая смена" : "на льду"));
				TextAt(graphics, value, new Rectangle(5, num, width - 10, Band), Color.MidnightBlue, TextFormatFlags.Default);
				num += Band;
				MatchPlayer[] array2 = array.Where((MatchPlayer p) => !p.Goalie && !p.Defender).ToArray();
				MatchPlayer[] array3 = array.Where((MatchPlayer p) => p.Defender).ToArray();
				List<MatchPlayer> ordered = array2.Take(3).Concat(Enumerable.Repeat<MatchPlayer>(null, Math.Max(0, 3 - array2.Length))).Concat(array3.Take(2))
					.Concat(Enumerable.Repeat<MatchPlayer>(null, Math.Max(0, 2 - array3.Length)))
					.ToList();
				IEnumerable<MatchPlayer> enumerable = array2.Skip(3).Concat(array3.Skip(2));
				foreach (MatchPlayer item in enumerable)
				{
					int num3 = ordered.IndexOf(null);
					if (num3 >= 0)
					{
						ordered[num3] = item;
					}
				}
				ordered.Add(array.FirstOrDefault((MatchPlayer p) => p.Goalie) ?? array.FirstOrDefault((MatchPlayer p) => !ordered.Contains(p)));
				for (int num4 = 0; num4 < ordered.Count; num4++)
				{
					if (ordered[num4] != null)
					{
						Card(graphics, ordered[num4], 5 + num4 % columns * num2, num + num4 / columns * RowSize, num2);
					}
				}
				if (array.Length == 0)
				{
					TextAt(graphics, "Смена в протоколе не записана", new Rectangle(6, num, width - 12, 30), Color.DimGray, TextFormatFlags.Default);
				}
				num += 6 / columns * RowSize;
			}
			MatchPlayer matchPlayer = match.Squad.FirstOrDefault((MatchPlayer p) => p.Id == match.Carrier);
			string value2 = ((match.Owner < 0) ? "Шайба свободна" : ("Шайба у " + Hockey.Clubs[match.TeamAt(match.Owner)] + ((matchPlayer == null) ? "" : (" · " + matchPlayer.Name))));
			if (match.LiveModel && match.Elapsed > 0 && match.Period < 3)
			{
				TextAt(graphics, value2, new Rectangle(5, num, width - 10, Band), Color.MidnightBlue, TextFormatFlags.Default);
			}
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			Point pos = e.Location;
			string text = labels.FirstOrDefault((KeyValuePair<Rectangle, string> pair) => pair.Key.Contains(pos)).Value ?? "";
			if (tip.GetToolTip(this) != text)
			{
				tip.SetToolTip(this, text);
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				tip.Dispose();
				foreach (Image value in portraits.Values)
				{
					if (value != null)
					{
						value.Dispose();
					}
				}
			}
			base.Dispose(disposing);
		}
	}
}
