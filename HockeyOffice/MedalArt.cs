using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
	internal static class MedalArt
	{
		internal static Bitmap Special9(bool earned, int size)
		{
			string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AwardArt", earned ? "76.png" : "76-hidden.png");
			if (!File.Exists(path)) return Puck(Mammoth9.Award, Career.AwardText9(Mammoth9.Award, earned)[3], earned);
			using (var source = Image.FromFile(path))
			{
				var icon = new Bitmap(size, size);
				using (var g = Graphics.FromImage(icon))
				{
					g.InterpolationMode = InterpolationMode.HighQualityBicubic;
					g.PixelOffsetMode = PixelOffsetMode.HighQuality;
					g.DrawImage(source, new Rectangle(0, 0, size, size));
				}
				return icon;
			}
		}

		internal static Bitmap Icon(int id, string mark, bool earned, Image[] sheets, int size = 84)
		{
			if (id == Mammoth9.Award) return Special9(earned, size);
			if (id != 30 && id < 51)
			{
				return Puck(id, mark, earned);
			}
			int num = ((id != 30) ? ((id <= 65) ? (id - 50) : ((id != 75) ? (id - 66) : 0)) : 0);
			int num2 = ((id <= 65) ? 4 : ((id == 75) ? 1 : 3));
			int num3 = ((id > 65) ? ((id != 75) ? 1 : 2) : 0);
			int num4 = Array.IndexOf(new int[4] { 74, 59, 62, 64 }, id);
			if (num4 >= 0)
			{
				num3 = 3;
				num = num4;
				num2 = 2;
			}
			if (id == 30)
			{
				num3 = 4;
			}
			Image image = ((num3 < sheets.Length) ? sheets[num3] : null);
			if (image == null)
			{
				return Puck(id, mark, earned);
			}
			int num5 = num % num2;
			int num6 = num / num2;
			Rectangle srcRect = Rectangle.FromLTRB(image.Width * num5 / num2 + 3, image.Height * num6 / num2 + 3, image.Width * (num5 + 1) / num2 - 3, image.Height * (num6 + 1) / num2 - 3);
			if (id == 30)
			{
				srcRect = new Rectangle(496, 0, 630, 630);
			}
			Bitmap bitmap = new Bitmap(size, size);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				using (GraphicsPath graphicsPath = new GraphicsPath())
				{
					using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, size, size), earned ? Color.LightGoldenrodYellow : Color.LightSteelBlue, earned ? Color.DarkGoldenrod : Color.SlateGray, 60f))
					{
						graphics.SmoothingMode = SmoothingMode.AntiAlias;
						graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
						int num7 = Math.Max(4, size / 18);
						Rectangle rectangle = new Rectangle(num7, num7, size - 2 * num7, size - 2 * num7);
						graphics.FillEllipse(Brushes.Black, 1, 3, size - 2, size - 3);
						graphics.FillEllipse(brush, 2, 1, size - 4, size - 5);
						graphicsPath.AddEllipse(rectangle);
						graphics.SetClip(graphicsPath);
						graphics.DrawImage(image, rectangle, srcRect, GraphicsUnit.Pixel);
						if (!earned)
						{
							using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(52, 8, 21, 33)))
							{
								graphics.FillRectangle(brush2, rectangle);
							}
						}
						graphics.ResetClip();
						graphics.DrawEllipse(Pens.Black, rectangle);
						return bitmap;
					}
				}
			}
		}

		internal static Image[] Sheets()
		{
			return new string[5] { "Hockey", "Games", "Draft", "Bench", "Razin" }.Select(delegate(string name)
			{
				string text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AwardArt", name + ".jpg");
				return (!File.Exists(text)) ? null : Image.FromFile(text);
			}).ToArray();
		}

		internal static Bitmap Puck(int id, string mark, bool earned)
		{
			Bitmap bitmap = new Bitmap(84, 84);
			Color color = (earned ? Color.FromArgb(146, 219, 248) : Color.FromArgb(176, 189, 196));
			Color color2 = (earned ? Color.FromArgb(13, 40, 65) : Color.FromArgb(78, 93, 105));
			Color color3 = ((!earned) ? Color.FromArgb(198, 208, 215) : ((id >= 39 || id == 36) ? Color.FromArgb(255, 199, 89) : ((id >= 30) ? Color.FromArgb(114, 231, 215) : ((id >= 18) ? Color.FromArgb(255, 220, 133) : Color.WhiteSmoke))));
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, 84, 78), Color.White, color, 65f))
				{
					using (SolidBrush brush2 = new SolidBrush(color2))
					{
						using (Pen pen = new Pen(color3, 3f))
						{
							using (SolidBrush brush3 = new SolidBrush(color3))
							{
								using (Pen pen2 = new Pen(color, 1.5f))
								{
									graphics.SmoothingMode = SmoothingMode.AntiAlias;
									graphics.FillEllipse(brush2, 3, 7, 78, 76);
									graphics.DrawEllipse(pen2, 4, 8, 76, 72);
									graphics.FillEllipse(brush, 2, 1, 80, 76);
									graphics.FillEllipse(brush2, 6, 5, 72, 68);
									graphics.DrawArc(pen2, 9, 8, 66, 62, 198, 144);
									graphics.DrawArc(pen2, 9, 8, 66, 62, 18, 144);
									graphics.FillEllipse(brush3, 9, 37, 4, 4);
									graphics.FillEllipse(brush3, 71, 37, 4, 4);
									LineCap startCap = (pen.EndCap = LineCap.Round);
									pen.StartCap = startCap;
									if (id == 2 || id == 3 || id == 48)
									{
										graphics.DrawLines(pen, new Point[3]
										{
											new Point(26, 27),
											new Point(42, 15),
											new Point(58, 27)
										});
										graphics.DrawRectangle(pen, 32, 27, 20, 12);
										graphics.FillRectangle(brush3, 39, 31, 6, 9);
										if (id == 3)
										{
											graphics.DrawLine(pen, 51, 17, 58, 14);
										}
									}
									else if (id == 7 || id == 23 || id == 24)
									{
										graphics.DrawEllipse(pen, 30, 17, 24, 24);
										graphics.DrawLine(pen, 42, 29, 42, 21);
										graphics.DrawLine(pen, 42, 29, 49, 32);
										graphics.DrawLine(pen, 39, 13, 45, 13);
									}
									else if (id == 8 || id == 9 || id == 12 || id == 13)
									{
										graphics.DrawEllipse(pen, 30, 16, 24, 24);
										graphics.DrawEllipse(pen, 36, 22, 12, 12);
										graphics.FillEllipse(brush3, 39, 25, 6, 6);
									}
									else if (id == 17 || id == 22 || id == 29)
									{
										graphics.FillPolygon(brush3, new Point[6]
										{
											new Point(44, 13),
											new Point(29, 30),
											new Point(40, 30),
											new Point(38, 43),
											new Point(55, 23),
											new Point(44, 23)
										});
									}
									else if (id == 39 || id == 43)
									{
										graphics.DrawRectangle(pen, 25, 19, 34, 19);
										graphics.DrawLine(pen, 49, 20, 49, 37);
										graphics.DrawLines(pen, new Point[3]
										{
											new Point(30, 28),
											new Point(35, 32),
											new Point(43, 25)
										});
									}
									else if (id == 42 || id == 18 || id == 44)
									{
										for (int i = 0; i < 4; i++)
										{
											graphics.FillRectangle(brush3, 27 + i * 8, 33 - i * 6, 6, 6 + i * 6);
										}
									}
									else if (id == 45 || id == 47 || id == 38)
									{
										for (int j = 0; j < 3; j++)
										{
											int num = ((j == 1) ? 16 : 21);
											graphics.FillEllipse(brush3, 26 + j * 12, num, 9, 9);
											graphics.FillRectangle(brush3, 26 + j * 12, num + 11, 9, 9);
										}
									}
									else if (id == 30 || id == 15 || id == 16 || id == 6)
									{
										graphics.FillPolygon(brush3, new Point[8]
										{
											new Point(31, 35),
											new Point(32, 23),
											new Point(38, 28),
											new Point(42, 12),
											new Point(48, 26),
											new Point(53, 21),
											new Point(52, 36),
											new Point(43, 41)
										});
										if (earned)
										{
											graphics.FillPolygon(Brushes.Coral, new Point[4]
											{
												new Point(37, 36),
												new Point(43, 26),
												new Point(47, 36),
												new Point(42, 41)
											});
										}
									}
									else if (id == 31 || id == 37 || id >= 46)
									{
										PointF[] array = new PointF[10];
										for (int k = 0; k < 10; k++)
										{
											double num2 = (double)k * Math.PI / 5.0;
											double num3 = ((k % 2 == 0) ? 15 : 7);
											array[k] = new PointF(42f + (float)(num3 * Math.Sin(num2)), 28f - (float)(num3 * Math.Cos(num2)));
										}
										graphics.FillPolygon(brush3, array);
									}
									else if (id >= 39 || id == 36)
									{
										for (int l = 0; l < 3; l++)
										{
											graphics.FillEllipse(brush2, 28, 30 - l * 6, 28, 10);
											graphics.DrawEllipse(pen, 28, 30 - l * 6, 28, 10);
										}
									}
									else if (id >= 18 && id <= 29)
									{
										graphics.DrawEllipse(pen, 26, 18, 32, 12);
										graphics.FillPie(brush3, 31, 3, 22, 32, 0, 180);
										graphics.DrawLine(pen, 42, 30, 42, 38);
										graphics.DrawLine(pen, 34, 39, 50, 39);
									}
									else
									{
										switch (id)
										{
										case 4:
										case 11:
										case 14:
											graphics.DrawPolygon(pen, new Point[5]
											{
												new Point(30, 18),
												new Point(54, 18),
												new Point(52, 33),
												new Point(42, 41),
												new Point(32, 33)
											});
											graphics.DrawLines(pen, new Point[3]
											{
												new Point(36, 27),
												new Point(41, 32),
												new Point(48, 23)
											});
											break;
										case 32:
										case 33:
										case 34:
										case 35:
										case 36:
										case 37:
										case 38:
											graphics.DrawLines(pen, new Point[3]
											{
												new Point(27, 22),
												new Point(55, 22),
												new Point(48, 16)
											});
											graphics.DrawLines(pen, new Point[3]
											{
												new Point(55, 34),
												new Point(27, 34),
												new Point(34, 40)
											});
											break;
										default:
											graphics.DrawLines(pen, new Point[3]
											{
												new Point(30, 16),
												new Point(49, 38),
												new Point(57, 38)
											});
											graphics.DrawLines(pen, new Point[3]
											{
												new Point(54, 16),
												new Point(35, 38),
												new Point(27, 38)
											});
											graphics.FillEllipse(brush3, 38, 36, 8, 5);
											break;
										}
									}
									using (Font font = new Font("Segoe UI", (mark.Length > 2) ? 16 : 19, FontStyle.Bold, GraphicsUnit.Pixel))
									{
										StringFormat stringFormat = new StringFormat();
										stringFormat.Alignment = StringAlignment.Center;
										stringFormat.LineAlignment = StringAlignment.Center;
										using (StringFormat format = stringFormat)
										{
											graphics.DrawString(mark, font, brush3, new RectangleF(8f, 41f, 68f, 24f), format);
											return bitmap;
										}
									}
								}
							}
						}
					}
				}
			}
		}
	}
}
