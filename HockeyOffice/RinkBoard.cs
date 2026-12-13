using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed partial class RinkBoard : Control
	{
		internal static readonly string[] Views = new string[3] { "Трансляция", "Тактическая доска", "История передач" };

		internal PeriodGame Game;

		internal int Frame;

		internal int Mode;

		private static readonly Color Ink = Color.FromArgb(24, 46, 61);

		private static readonly Color HomeColor = Color.FromArgb(17, 103, 134);

		private static readonly Color AwayColor = Color.FromArgb(179, 64, 55);

		internal RinkBoard()
		{
			DoubleBuffered = true;
			base.ResizeRedraw = true;
			BackColor = Color.White;
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			if (Game != null && Game.FrameCount > 0)
			{
				Draw(e.Graphics, base.ClientRectangle, Game, Frame, Mode);
			}
			else if (Game != null)
			{
				TextRenderer.DrawText(e.Graphics, "Доска начнёт показывать движение после вбрасывания", Font, base.ClientRectangle, Color.SlateGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
			}
		}

		private static void Label(Graphics g, string value, float size, float x, float y, Color color, FontStyle style)
		{
			using (Font font = new Font("Segoe UI", size, style, GraphicsUnit.Pixel))
			{
				using (SolidBrush brush = new SolidBrush(color))
				{
					StringFormat stringFormat = new StringFormat();
					stringFormat.Trimming = StringTrimming.EllipsisCharacter;
					stringFormat.FormatFlags = StringFormatFlags.NoWrap;
					using (StringFormat format = stringFormat)
					{
						g.DrawString(value, font, brush, new RectangleF(x, y, Math.Max(1f, 673f - x), size * 1.45f), format);
					}
				}
			}
		}

		internal static void Draw(Graphics g, Rectangle bounds, PeriodGame m, int frame, int mode)
		{
			if (bounds.Width <= 1 || bounds.Height <= 1)
			{
				return;
			}
			GraphicsState gstate = g.Save();
			g.TranslateTransform(bounds.Left, bounds.Top);
			float num = Math.Min((float)bounds.Width / 680f, (float)bounds.Height / 476f);
			bool flag = num < 0.82f && bounds.Height >= (int)(354f * num) + 105;
			g.TranslateTransform(((float)bounds.Width - 680f * num) / 2f, flag ? 0f : (((float)bounds.Height - 476f * num) / 2f));
			g.ScaleTransform(num, num);
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(248, 250, 251)))
			{
				g.FillRectangle(brush, 0, 0, 680, 476);
			}
			int second = 5 * Math.Min(frame + 1, m.FrameCount);
			bool series = frame >= m.FrameCount;
			var duel = m.Rules==null ? null : series ? m.Rules.Attempts.Where(a=>a.Series).ElementAtOrDefault(frame-m.FrameCount)
				: m.Rules.Attempts.LastOrDefault(a=>!a.Series && a.Time==second);
			var call = m.At321(frame);
			bool reverse = m.Rules!=null && ((second-1)/1200)%2==1;
			bool final = frame==m.Playback321-1 && m.Period==3;
			string notice = call==null?null:call.Text;
			LocatedShot shot = m.ShotLog.LastOrDefault((LocatedShot locatedShot) => locatedShot.Second == second);
			Label(g, Views[mode], 21f, 16f, 6f, Ink, FontStyle.Bold);
			int num2 = 0;
			int num3 = 0;
			foreach (LocatedShot item in m.ShotLog)
			{
				if (item.Second > second)
				{
					break;
				}
				if (item.Goal)
				{
					if (item.Side == 0)
					{
						num2++;
					}
					else
					{
						num3++;
					}
				}
			}
			if (final && series) {num2=m.Score[0]; num3=m.Score[1];}
			Label(g, num2 + " : " + num3, 21f, 310f, 6f, Ink, FontStyle.Bold);
			Label(g, MatchPlayer.Clock(call!=null && call.Kind=="stop"?call.Time/1000:second), 21f, 597f, 6f, Ink, FontStyle.Bold);
			Label(g, Hockey.Clubs[m.Home] + (reverse?"  ←":"  →"), 15f, 17f, 36f, HomeColor, FontStyle.Bold);
			Label(g, (reverse?"→  ":"←  ") + Hockey.Clubs[m.Visitors], 15f, 350f, 36f, AwayColor, FontStyle.Bold);
			Func<double, double, PointF> func = (double x, double y) => new PointF(36f + (float)(reverse?60-x:x) * 10.1f, 70f + (float)y * 10.1f);
			using (Pen pen = new Pen(Color.FromArgb(162, 186, 198), 1.5f))
			{
				using (Pen pen2 = new Pen(Color.FromArgb(156, 194, 215), 3f))
				{
					using (Pen pen3 = new Pen(Color.FromArgb(221, 162, 165), 2f))
					{
						using (GraphicsPath graphicsPath = new GraphicsPath())
						{
							graphicsPath.AddArc(36, 70, 64, 64, 180f, 90f);
							graphicsPath.AddArc(578, 70, 64, 64, 270f, 90f);
							graphicsPath.AddArc(578, 289, 64, 64, 0f, 90f);
							graphicsPath.AddArc(36, 289, 64, 64, 90f, 90f);
							graphicsPath.CloseFigure();
							g.FillPath(Brushes.White, graphicsPath);
							g.DrawPath(pen, graphicsPath);
						}
						double[] array = new double[2]
						{
							m.BlueLine,
							60.0 - m.BlueLine
						};
						foreach (double arg in array)
						{
							g.DrawLine(pen2, func(arg, 0.0), func(arg, 28.0));
						}
						g.DrawLine(pen3, func(30.0, 0.0), func(30.0, 28.0));
						g.DrawEllipse(pen, 300, 171, 80, 80);
						int[] array2 = new int[2] { 9, 51 };
						foreach (int num5 in array2)
						{
							int[] array3 = new int[2] { 7, 21 };
							foreach (int num7 in array3)
							{
								PointF pointF = func(num5, num7);
								g.DrawEllipse(pen, pointF.X - 30f, pointF.Y - 30f, 60f, 60f);
							}
						}
						array2 = new int[2] { 3, 57 };
						foreach (int num8 in array2)
						{
							PointF pointF2 = func(num8, 14.0);
							g.DrawRectangle(pen3, pointF2.X - 3f, pointF2.Y - 10f, 6f, 20f);
						}
					}
				}
			}
			if (duel!=null)
			{
				DrawDuel321(g,m,duel,func,final);
				g.Restore(gstate);
				return;
			}
			if (m.Rules!=null)
			{
				for(int d=0; d<9; d++)
				{
					var pt=func(Rules321.X(d),Rules321.Y(d));
					g.FillEllipse(Brushes.IndianRed,pt.X-3,pt.Y-3,6,6);
					if (call!=null && call.Dot==d)
					{
						using(var ring=new Pen(Color.DarkOrange,3f)) g.DrawEllipse(ring,pt.X-12,pt.Y-12,24,24);
					}
				}
			}
			if (mode == 2)
			{
				int num9 = Math.Max(0, frame - 5);
				for (int num10 = num9; num10 <= frame; num10++)
				{
					DrawPass(g, m, num10, func, (num10 == frame) ? 255 : 125, true);
				}
				if (!flag)
				{
					Label(g, "Последние 30 секунд · у стрелки — время передачи", 13f, 18f, 395f, Ink, FontStyle.Regular);
				}
			}
			if (mode == 1 && shot != null)
			{
				PointF pt = func(shot.X, shot.Y);
				PointF pt2 = func((shot.Side == 0) ? 57 : 3, 14.0);
				using (Pen pen4 = new Pen(shot.Goal ? Color.ForestGreen : Color.SteelBlue, 3f))
				{
					pen4.EndCap = LineCap.ArrowAnchor;
					g.DrawLine(pen4, pt, pt2);
				}
			}
			if (mode == 1)
			{
				DrawPass(g, m, frame, func, 255, false);
			}
			Dictionary<int, PointF> dictionary = new Dictionary<int, PointF>();
			for (int num11 = 0; num11 < 12; num11++)
			{
				int num12 = 12 + num11 * 3;
				int num13 = m.FrameValue(frame, num12);
				if (num13 == 255)
				{
					continue;
				}
				MatchPlayer matchPlayer = m.Squad[num13];
				PointF c = func((double)(int)m.FrameValue(frame, num12 + 1) / 4.0, (double)(int)m.FrameValue(frame, num12 + 2) / 4.0);
				if (mode != 2)
				{
					PointF pointF3 = c;
					for (int num14 = 0; num14 < 180; num14++)
					{
						if (c.X >= 33f && c.X <= 645f && c.Y >= 73f && c.Y <= 340f && dictionary.Values.All((PointF v) => (v.X - c.X) * (v.X - c.X) + (v.Y - c.Y) * (v.Y - c.Y) >= 625f))
						{
							break;
						}
						double num15 = (double)num14 * 2.399963;
						double num16 = 5.0 * Math.Sqrt(num14 + 1);
						c = new PointF(pointF3.X + (float)(num16 * Math.Cos(num15)), pointF3.Y + (float)(num16 * Math.Sin(num15)));
					}
					dictionary[num13] = c;
					if (c != pointF3)
					{
						g.DrawLine(Pens.SlateGray, pointF3, c);
					}
				}
				float num17 = ((mode == 2) ? 5 : 12);
				Color color = ((matchPlayer.Side == 0) ? HomeColor : AwayColor);
				using (SolidBrush brush2 = new SolidBrush((mode == 2) ? Color.FromArgb(115, color) : color))
				{
					g.FillEllipse(brush2, c.X - num17, c.Y - num17, num17 * 2f, num17 * 2f);
				}
				if (mode == 2)
				{
					continue;
				}
				using (Font font = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Pixel))
				{
					StringFormat stringFormat = new StringFormat();
					stringFormat.Alignment = StringAlignment.Center;
					stringFormat.LineAlignment = StringAlignment.Center;
					using (StringFormat format = stringFormat)
					{
						g.DrawString(matchPlayer.Jersey.ToString(), font, Brushes.White, new RectangleF(c.X - num17, c.Y - num17, 2f * num17, 2f * num17), format);
					}
				}
			}
			if (mode == 1)
			{
				int key = m.FrameValue(frame, 6);
				if (dictionary.ContainsKey(key))
				{
					PointF pointF4 = dictionary[key];
					using (Pen pen5 = new Pen(Color.DarkOrange, 3f))
					{
						g.DrawEllipse(pen5, pointF4.X - 15f, pointF4.Y - 15f, 30f, 30f);
					}
				}
				if (!flag)
				{
					Label(g, "Стрелка — цель паса · оранжевое кольцо — автор перехвата", 13f, 18f, 395f, Ink, FontStyle.Regular);
				}
			}
			PointF pointF5 = func((double)(int)m.FrameValue(frame, 0) / 4.0, (double)(int)m.FrameValue(frame, 1) / 4.0);
			if (dictionary.ContainsKey(m.FrameValue(frame, 2)))
			{
				pointF5 = dictionary[m.FrameValue(frame, 2)];
				pointF5.X += 9f;
				pointF5.Y += 9f;
			}
			g.FillEllipse(Brushes.White, pointF5.X - 5f, pointF5.Y - 5f, 10f, 10f);
			g.FillEllipse(Brushes.Black, pointF5.X - 3f, pointF5.Y - 3f, 6f, 6f);
			if (flag)
			{
				g.Restore(gstate);
				int num18 = bounds.Top + (int)Math.Ceiling(355f * num);
				List<string> list = new List<string>();
				list.Add(notice ?? ((shot == null) ? m.PassCaption(frame) : (m.Squad.First((MatchPlayer p) => p.Id == shot.Shooter).Name + " · " + (shot.Goal ? "ГОЛ" : "Бросок") + " · " + shot.Chance.ToString("P0"))));
				list.Add(call!=null && call.Home>0?"Составы   "+call.Home+" × "+call.Away:m.DeploymentCaption(frame));
				List<string> list2 = list;
				int s;
				for (s = 0; s < 2; s++)
				{
					IEnumerable<string> enumerable = from v in m.BoxVisits
						where v.Side == s && v.Start <= second && second < v.Released
						select "№" + m.Squad.First((MatchPlayer p) => p.Id == v.Player).Jersey + " " + MatchPlayer.Clock(v.Released - second);
					list2.Add(Hockey.Clubs[m.TeamAt(s)] + " · штрафы  " + (enumerable.Any() ? string.Join("    ", enumerable) : "—"));
				}
				using (Font font2 = new Font("Segoe UI", 13f, GraphicsUnit.Pixel))
				{
					for (int num19 = 0; num19 < list2.Count; num19++)
					{
						TextRenderer.DrawText(g, list2[num19], font2, new Rectangle(bounds.Left + 5, num18 + num19 * 24, bounds.Width - 10, 23), (num19 < 2) ? Ink : ((num19 == 2) ? HomeColor : AwayColor), TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
					}
					return;
				}
			}
			Label(g, notice ?? ((shot == null) ? m.PassCaption(frame) : (m.Squad.First((MatchPlayer p) => p.Id == shot.Shooter).Name + " · " + (shot.Goal ? "ГОЛ" : (shot.Frozen ? "Вратарь зафиксировал шайбу" : "Сейв")) + " · шанс гола " + shot.Chance.ToString("P0"))), 15f, 17f, 354f, Ink, FontStyle.Regular);
			if (m.UnitMovement)
			{
				Label(g, call!=null && call.Home>0?"Составы   "+call.Home+" × "+call.Away+"    ·    "+Rules321.Dot(call.Dot):m.DeploymentCaption(frame), 13f, 18f, 376f, Ink, FontStyle.Regular);
			}
			if (mode == 0)
			{
				Label(g, "Номер — игрок на льду · чёрная точка — шайба", 13f, 18f, 395f, Ink, FontStyle.Regular);
			}
			int side;
			for (side = 0; side < 2; side++)
			{
				int num20 = ((side == 0) ? 16 : 345);
				g.FillRectangle(Brushes.AliceBlue, num20, 422, 318, 46);
				g.DrawRectangle(Pens.LightSlateGray, num20, 422, 318, 46);
				PenaltyVisit[] array4 = (m.UnitMovement ? m.BoxVisits.Where((PenaltyVisit v) => v.Side == side && v.Start <= second && second < v.Released).ToArray() : new PenaltyVisit[1] { m.BoxAt(side, second) }.Where((PenaltyVisit v) => v != null).ToArray());
				Label(g, "Штрафной бокс · " + Hockey.Clubs[m.TeamAt(side)], 12f, num20 + 6, 424f, Ink, FontStyle.Regular);
				if (array4.Length == 0)
				{
					Label(g, "Свободно", 14f, num20 + 6, 441f, Ink, FontStyle.Regular);
				}
				for (int num21 = 0; num21 < Math.Min(2, array4.Length); num21++)
				{
					PenaltyVisit visit = array4[num21];
					MatchPlayer matchPlayer2 = m.Squad.First((MatchPlayer p) => p.Id == visit.Player);
					float num22 = num20 + ((array4.Length == 1) ? 292 : (num21 * 156 + 143));
					float num23 = 447f;
					using (SolidBrush brush3 = new SolidBrush((side == 0) ? HomeColor : AwayColor))
					{
						g.FillEllipse(brush3, num22 - 13f, num23 - 13f, 26f, 26f);
					}
					using (Font font3 = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
					{
						StringFormat stringFormat2 = new StringFormat();
						stringFormat2.Alignment = StringAlignment.Center;
						stringFormat2.LineAlignment = StringAlignment.Center;
						using (StringFormat format2 = stringFormat2)
						{
							g.DrawString(matchPlayer2.Jersey.ToString(), font3, Brushes.White, new RectangleF(num22 - 13f, num23 - 13f, 26f, 26f), format2);
						}
					}
					string s2 = matchPlayer2.Name.Split(' ').Last();
					float num24 = num20 + 6 + num21 * 156;
					using (Font font4 = new Font("Segoe UI", (array4.Length > 1) ? 12 : 14, FontStyle.Bold, GraphicsUnit.Pixel))
					{
						StringFormat stringFormat3 = new StringFormat();
						stringFormat3.FormatFlags = StringFormatFlags.NoWrap;
						stringFormat3.Trimming = StringTrimming.EllipsisCharacter;
						using (StringFormat format3 = stringFormat3)
						{
							Brush brush4 = ((side == 0) ? Brushes.DarkSlateBlue : Brushes.Firebrick);
							g.DrawString(s2, font4, brush4, new RectangleF(num24, 441f, num22 - num24 - 61f, 23f), format3);
							g.DrawString(MatchPlayer.Clock(visit.Released - second), font4, brush4, num22 - 58f, 441f);
						}
					}
				}
			}
			g.Restore(gstate);
		}

		private static void DrawPass(Graphics g, PeriodGame m, int frame, Func<double, double, PointF> xy, int opacity, bool stamp)
		{
			int num = m.PassOutcome(frame);
			if (num == 0)
			{
				return;
			}
			PointF pt = xy((double)(int)m.FrameValue(frame, 7) / 4.0, (double)(int)m.FrameValue(frame, 8) / 4.0);
			PointF pt2 = xy((double)(int)m.FrameValue(frame, 9) / 4.0, (double)(int)m.FrameValue(frame, 10) / 4.0);
			Color color = Color.FromArgb(opacity, (num == 1) ? Color.SeaGreen : Color.DarkOrange);
			using (Pen pen = new Pen(color, 3f))
			{
				if (num != 1)
				{
					pen.DashStyle = DashStyle.Dash;
				}
				int num2 = m.PassWall(frame);
				if (num2 > 0)
				{
					double x = (double)(int)m.FrameValue(frame, 7) / 4.0;
					double y = (double)(int)m.FrameValue(frame, 8) / 4.0;
					double num3 = ((num2 != 1) ? 28 : 0);
					PointF pointF = xy(PeriodGame.BankPoint(x, y, (double)(int)m.FrameValue(frame, 9) / 4.0, (double)(int)m.FrameValue(frame, 10) / 4.0, (int)num3), num3);
					g.DrawLine(pen, pt, pointF);
					pt = pointF;
				}
				pen.EndCap = LineCap.ArrowAnchor;
				g.DrawLine(pen, pt, pt2);
			}
			if (stamp)
			{
				Label(g, MatchPlayer.Clock((frame + 1) * 5), 11f, pt2.X + 2f, pt2.Y - 14f, Ink, FontStyle.Bold);
			}
		}
	}
}
