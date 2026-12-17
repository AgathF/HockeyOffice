using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class HockeyMonth : Panel
	{
		private readonly Career c;

		private readonly Label title = new Label
		{
			AutoSize = false,
			Width = 198,
			Height = 31,
			TextAlign = ContentAlignment.MiddleCenter
		};

		private readonly Label details = new Label
		{
			Dock = DockStyle.Bottom,
			Height = 43,
			Padding = new Padding(6),
			AutoEllipsis = true,
			BackColor = Color.AliceBlue
		};

		private readonly FlowLayoutPanel strip = new FlowLayoutPanel
		{
			Height = 40,
			Dock = DockStyle.Top
		};

		private readonly ToolTip hint = new ToolTip
		{
			AutoPopDelay = 20000
		};

		private readonly Button prev = new Button
		{
			Text = "◀",
			Width = 42,
			Height = 30
		};

		private readonly Button next = new Button
		{
			Text = "▶",
			Width = 42,
			Height = 30
		};

		private readonly Dictionary<int, List<string>> dates = new Dictionary<int, List<string>>();

		private readonly Dictionary<int, int> rivals = new Dictionary<int, int>();

		private readonly Dictionary<int, string> games = new Dictionary<int, string>();

		private readonly Dictionary<int, Rectangle> cells = new Dictionary<int, Rectangle>();

		private readonly CultureInfo ru = CultureInfo.GetCultureInfo("ru-RU");

		private static readonly string[] Codes = new string[22]
		{
			"СКА", "СЕВ", "ЛОК", "АКБ", "АВГ", "АВТ", "АДМ", "АМР", "БАР", "ДМН",
			"ДМС", "ЛАД", "ММГ", "НХК", "СЮ", "СИБ", "СОЧ", "СПР", "ТОР", "ТРК",
			"ЦСК", "ШХД"
		};

		private static readonly Color Navy = Color.FromArgb(22, 62, 85);

		private static readonly Color Blue = Color.FromArgb(11, 108, 143);

		private static readonly Color Red = Color.FromArgb(168, 55, 47);

		private static readonly int[] Colors = new int[22]
		{
			1329050, 3485997, 13185601, 29019, 2631467, 11935024, 1324121, 1131897, 423606, 2722239,
			1196177, 1917069, 1914453, 1656707, 1212489, 1132675, 1389642, 13640234, 800371, 2303274,
			12525611, 10167083
		};

		private int season;

		private int chosen;

		private int hover = -1;

		private DateTime first;

		internal Action<int> PickDay;

		internal Action<int> ShowGames;

		internal int Days
		{
			get
			{
				return cells.Count;
			}
		}

		internal HockeyMonth(Career career)
		{
			c = career;
			DoubleBuffered = (base.ResizeRedraw = true);
			BackColor = Color.White;
			Button button = new Button
			{
				Text = "Текущий месяц",
				AutoSize = true
			};
			strip.Controls.AddRange(new Control[4] { prev, title, next, button });
			base.Controls.Add(strip);
			base.Controls.Add(details);
			Button button2 = prev;
			EventHandler value = delegate
			{
				MoveMonth(-1);
			};
			button2.Click += value;
			next.Click += delegate
			{
				MoveMonth(1);
			};
			button.Click += delegate
			{
				chosen = c.Day;
				first = new DateTime(c.Date.Year, c.Date.Month, 1);
				RenderMonth();
			};
		}

		private void Add(int day, string note)
		{
			if (!dates.ContainsKey(day))
			{
				dates[day] = new List<string>();
			}
			dates[day].Add(note);
		}

		internal void RefreshMonth(int year, int team, List<int[]> fixtures, Dictionary<string, PeriodGame> results)
		{
			dates.Clear();
			rivals.Clear();
			games.Clear();
			if (year != season)
			{
				season = year;
				first = ((year == c.SeasonYear) ? new DateTime(c.Date.Year, c.Date.Month, 1) : new DateTime(year, 8, 1));
				chosen = ((year == c.SeasonYear) ? c.Day : (first - Fixture.Start).Days);
			}
			foreach (int[] item in fixtures.Where((int[] v) => team < 0 || v[1] == team || v[2] == team))
			{
				int num = item[0];
				PeriodGame value;
				results.TryGetValue(num + "|" + item[1] + "|" + item[2], out value);
				string text = ((value == null) ? "" : (value.Score[0] + ":" + value.Score[1] + (value.Shootout ? " Б" : ((value.OvertimeSeconds > 0) ? " ОТ" : ""))));
				Add(num, Hockey.Clubs[item[1]] + " — " + Hockey.Clubs[item[2]] + " " + text + ((item[3] > 1) ? (" · " + Career.StageName(item[3])) : ""));
				if (team >= 0)
				{
					rivals[num] = ((item[1] == team) ? item[2] : item[1]);
					games[num] = ((item[1] == team) ? "Д" : "В") + ((value != null) ? (" " + text) : ((item[3] > 1) ? " ПО" : ""));
				}
				else
				{
					games[num] = dates[num].Count + " игр";
				}
			}
			int num2 = Career.August(year);
			Add(num2, "Старт сезона");
			Add(num2 + 7, "Сборы");
			Add(num2 + 24, "Абонементы");
			Add(num2 + 25, "Срок аренды");
			if (team == c.Club && year == c.SeasonYear)
			{
				if (c.DraftYear != year)
				{
					Add(num2, "Выпускники школы");
				}
				ClubAccount clubAccount = c.Accounts[team];
				if (clubAccount.Work >= 0)
				{
					Add(clubAccount.Completion, "Готов объект");
				}
				foreach (StaffContract item2 in c.StaffDeals.Where((StaffContract x) => x.Club == team))
				{
					Add(item2.Until, "Конец контракта • " + item2.Name);
				}
				foreach (Player item3 in c.Players.Where((Player x) => x.Team == team && x.ReturnDay > c.Day))
				{
					Add(c.Earliest63(item3), "Прогноз • " + item3.Name+" "+c.Return63(item3));
				}
				foreach (Report item4 in c.Reports.Where((Report x) => x.ReadyDay > c.Day))
				{
					Add(item4.ReadyDay, "Отчёт скаута");
				}
			}
			RenderMonth();
		}

		internal void MoveMonth(int offset)
		{
			DateTime dateTime = first.AddMonths(offset);
			if (!(dateTime < new DateTime(season, 8, 1)) && !(dateTime >= new DateTime(season + 1, 8, 1)))
			{
				first = dateTime;
				chosen = (dateTime - Fixture.Start).Days;
				RenderMonth();
			}
		}

		private void RenderMonth()
		{
			title.Text = ru.TextInfo.ToTitleCase(first.ToString("MMMM yyyy", ru));
			prev.Enabled = first.Month != 8;
			next.Enabled = first.Month != 7;
			strip.Controls[3].Enabled = c.SeasonYear == season;
			details.Text = Info(chosen);
			hover = -1;
			hint.SetToolTip(this, "");
			Invalidate();
		}

		private string Info(int day)
		{
			return c.DateOf(day) + "   •   " + (dates.ContainsKey(day) ? string.Join("    /    ", dates[day]) : "Нет событий") + "      •   Выберите дату для подробностей";
		}

		private static void Print(Graphics g, string value, Font font, Rectangle r, Color color)
		{
			if (r.Width > 1 && r.Height > 1)
			{
				TextRenderer.DrawText(g, value, font, r, color, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			cells.Clear();
			if (season == 0)
			{
				return;
			}
			Graphics graphics = e.Graphics;
			int num = strip.Bottom + 25;
			int width = base.ClientSize.Width;
			int num2 = details.Top - num;
			if (num2 < 90)
			{
				return;
			}
			int num3 = (int)(first.DayOfWeek + 6) % 7;
			int num4 = DateTime.DaysInMonth(first.Year, first.Month);
			int num5 = (num3 + num4 + 6) / 7;
			using (Font font = new Font("Segoe UI", 8f, FontStyle.Bold))
			{
				using (SolidBrush brush = new SolidBrush(Navy))
				{
					graphics.FillRectangle(brush, 0, num - 25, width, 25);
					for (int i = 0; i < 7; i++)
					{
						Print(graphics, (new string[7] { "ПН", "ВТ", "СР", "ЧТ", "ПТ", "СБ", "ВС" })[i], font, new Rectangle(width * i / 7 + 6, num - 25, width / 7 - 8, 25), Color.White);
					}
					for (int j = 0; j < num4; j++)
					{
						int num6 = (first - Fixture.Start).Days + j;
						int num7 = num3 + j;
						int num8 = num7 % 7;
						int num9 = num7 / 7;
						Rectangle rectangle = new Rectangle(width * num8 / 7, num + num9 * num2 / num5, width * (num8 + 1) / 7 - width * num8 / 7 - 1, (num9 + 1) * num2 / num5 - num9 * num2 / num5 - 1);
						cells[num6] = rectangle;
						bool flag = games.ContainsKey(num6);
						bool flag2 = rivals.ContainsKey(num6);
						graphics.FillRectangle((num6 == c.Day) ? Brushes.PaleTurquoise : ((num6 == chosen) ? Brushes.LightCyan : (flag ? Brushes.AliceBlue : ((num8 >= 5) ? Brushes.WhiteSmoke : Brushes.White))), rectangle);
						graphics.DrawRectangle((num6 == chosen) ? Pens.Teal : Pens.Gainsboro, rectangle);
						Print(graphics, (j + 1).ToString(), font, new Rectangle(rectangle.X + 4, rectangle.Y + 1, 22, 18), Navy);
						if (flag2)
						{
							int num10 = rivals[num6];
							int num11 = rectangle.Right - 48;
							int num12 = rectangle.Top + 2;
							using (SolidBrush brush2 = new SolidBrush(Color.FromArgb((num10<Colors.Length?Colors[num10]:0x226578) | -16777216)))
							{
								graphics.FillPolygon(brush2, new Point[5]
								{
									new Point(num11, num12),
									new Point(num11 + 44, num12),
									new Point(num11 + 41, num12 + 17),
									new Point(num11 + 22, num12 + 23),
									new Point(num11 + 3, num12 + 17)
								});
							}
							Print(graphics, num10<Codes.Length?Codes[num10]:Hockey.Clubs[num10].Substring(0,3).ToUpperInvariant(), font, new Rectangle(num11 + 9, num12, 34, 17), Color.White);
							bool flag3 = games[num6].StartsWith("Д");
							string value = (flag3 ? "Дома" : "Выезд") + games[num6].Substring(1);
							if (rectangle.Height >= 59)
							{
								Print(graphics, Hockey.Clubs[num10], font, new Rectangle(rectangle.X + 5, rectangle.Y + 26, rectangle.Width - 9, 16), Navy);
							}
							Print(graphics, value, font, new Rectangle(rectangle.X + 5, (rectangle.Height >= 59) ? (rectangle.Y + 42) : (rectangle.Y + 23), rectangle.Width - 9, (rectangle.Height >= 59) ? (rectangle.Height - 43) : (rectangle.Height - 24)), flag3 ? Blue : Red);
						}
						else if (flag)
						{
							Print(graphics, games[num6], font, new Rectangle(rectangle.X + 4, rectangle.Y + 18, rectangle.Width - 7, rectangle.Height - 19), Blue);
						}
						if (dates.ContainsKey(num6) && (!flag || (flag2 && dates[num6].Count > 1)))
						{
							if (flag || rectangle.Height < 36)
							{
								graphics.FillEllipse(Brushes.Goldenrod, rectangle.X + 26, rectangle.Y + 5, 8, 8);
							}
							else
							{
								Print(graphics, dates[num6][0] + ((dates[num6].Count > 1) ? (" +" + (dates[num6].Count - 1)) : ""), font, new Rectangle(rectangle.X + 4, rectangle.Y + 18, rectangle.Width - 6, rectangle.Height - 20), Red);
							}
						}
					}
				}
			}
		}

		private int At(Point where)
		{
			foreach (KeyValuePair<int, Rectangle> cell in cells)
			{
				if (cell.Value.Contains(where))
				{
					return cell.Key;
				}
			}
			return -1;
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			int num = At(e.Location);
			if (num != hover)
			{
				hover = num;
				hint.SetToolTip(this, (num < 0) ? "" : Info(num));
			}
		}

		protected override void OnMouseClick(MouseEventArgs e)
		{
			base.OnMouseClick(e);
			int num = At(e.Location);
			if (num >= 0)
			{
				chosen = num;
				details.Text = Info(num);
				if (PickDay != null)
				{
					PickDay(num);
				}
				Invalidate();
			}
		}

		protected override void OnMouseDoubleClick(MouseEventArgs e)
		{
			base.OnMouseDoubleClick(e);
			int num = At(e.Location);
			if (num >= 0 && ShowGames != null)
			{
				ShowGames(num);
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				hint.Dispose();
			}
			base.Dispose(disposing);
		}
	}
}
