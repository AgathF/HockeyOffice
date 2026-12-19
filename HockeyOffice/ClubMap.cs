using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class ClubMap : Control
	{
		private static readonly PointF[][] Countries = (from row in LeagueData.ReadRows("ArenaMap.csv")
			select (from point in row[1].Split(' ')
				select point.Split(',') into p
				select new PointF((float)LeagueData.Number(p[0]), (float)LeagueData.Number(p[1]))).ToArray()).ToArray();

		private readonly RectangleF[] targets;
		private readonly int[] ids;

		private readonly ToolTip hint = new ToolTip();

		private int hover = -1;

		internal Action<int> SelectClub;

		internal int Selected;

		internal ClubMap(int[] clubs=null)
		{
			ids=clubs??Registry7.Opening;
			targets=new RectangleF[ids.Length];
			Dock = DockStyle.Fill;
			DoubleBuffered = true;
			base.ResizeRedraw = true;
			BackColor = Color.FromArgb(224, 239, 247);
			base.AccessibleName = ids.Any(Nhl82.Is)?"Арены НХЛ":"Карта домашних арен КХЛ";
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				hint.Dispose();
			}
			base.Dispose(disposing);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			Func<double, double, PointF> point = (double lon, double lat) => new PointF((float)((lon - 16.0) / 127.0 * (double)base.Width), (float)((69.0 - lat) / 32.0 * (double)base.Height));
			if(ids.Any(Nhl82.Is))
            {
                // Venue coordinates are factual. Avoid reusing the Eurasian outline.
                point=(lon,lat)=>new PointF((float)((lon+129)/64*Width),(float)((57-lat)/35*Height));
                using(var grid=new Pen(Color.FromArgb(201,218,226)))
                {
                    for(int lon=-120;lon<=-70;lon+=10)graphics.DrawLine(grid,point(lon,57),point(lon,22));
                    for(int lat=25;lat<=55;lat+=5)graphics.DrawLine(grid,point(-129,lat),point(-65,lat));
                    TextRenderer.DrawText(graphics,"Северная Америка    /    Арены НХЛ",Font,new Point(9,8),Color.FromArgb(25,92,128));
                }
            }
            else using (Pen pen = new Pen(Color.FromArgb(193, 210, 212)))
			{
				using (SolidBrush brush = new SolidBrush(Color.FromArgb(249, 249, 241)))
				{
					PointF[][] countries = Countries;
					foreach (PointF[] source in countries)
					{
						PointF[] points = source.Select((PointF p) => point(p.X, p.Y)).ToArray();
						graphics.FillPolygon(brush, points);
						graphics.DrawPolygon(pen, points);
					}
				}
			}
			float radius = Math.Max(8f, Math.Min((float)base.Width / 58f, (float)base.Height / 36f));
			PointF[] array = new PointF[targets.Length];
			using (Pen pen2 = new Pen(Color.FromArgb(100, 122, 140)))
			{
				for (int num2 = 0; num2 < targets.Length; num2++)
				{
					string[] array2 = Registry7.Locations[ids[num2]];
					PointF pos;
					PointF pt = (pos = point(LeagueData.Number(array2[3]), LeagueData.Number(array2[2])));
					for (int num3 = 0; num3 < 240; num3++)
					{
						double num4 = (double)num3 * 2.4;
						double num5 = (double)radius * 0.78 * Math.Sqrt(num3);
						pos = new PointF(pt.X + (float)(num5 * Math.Cos(num4)), pt.Y + (float)(num5 * Math.Sin(num4)));
						if (!(pos.X < radius) && !(pos.X > (float)base.Width - radius) && !(pos.Y < radius) && !(pos.Y > (float)base.Height - radius) && array.Take(num2).All((PointF p) => (double)((p.X - pos.X) * (p.X - pos.X) + (p.Y - pos.Y) * (p.Y - pos.Y)) > 5.6 * (double)radius * (double)radius))
						{
							break;
						}
					}
					array[num2] = pos;
					targets[num2] = new RectangleF(pos.X - radius, pos.Y - radius, 2f * radius, 2f * radius);
					graphics.DrawLine(pen2, pt, pos);
					graphics.FillEllipse(Brushes.SlateGray, pt.X - 2f, pt.Y - 2f, 4f, 4f);
				}
			}
			using (Pen pen3 = new Pen(Color.White, 1.3f))
			{
				using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(25, 92, 128)))
				{
					using (SolidBrush solidBrush2 = new SolidBrush(Color.FromArgb(202, 77, 32)))
					{
						using (Font font = new Font("Segoe UI", radius * 0.96f, FontStyle.Bold, GraphicsUnit.Pixel))
						{
							for (int num6 = 0; num6 < targets.Length; num6++)
							{
								RectangleF rectangleF = targets[num6];
								graphics.FillEllipse((num6 == Selected) ? solidBrush2 : solidBrush, rectangleF);
								graphics.DrawEllipse(pen3, rectangleF);
								TextRenderer.DrawText(graphics, (num6 + 1).ToString(), font, Rectangle.Round(rectangleF), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
							}
						}
					}
				}
			}
		}

		private int Hit(Point pt)
		{
			return Array.FindIndex(targets, (RectangleF area) => area.Contains(pt));
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			base.OnMouseMove(e);
			int num = Hit(e.Location);
			if (hover != num)
			{
				hover = num;
				Cursor = ((num < 0) ? Cursors.Default : Cursors.Hand);
				hint.SetToolTip(this, (num < 0) ? "" : (Hockey.Clubs[ids[num]] + " · " + Arena.All[ids[num]].City));
			}
		}

		protected override void OnMouseClick(MouseEventArgs e)
		{
			base.OnMouseClick(e);
			int num = Hit(e.Location);
			if (num >= 0 && SelectClub != null)
			{
				SelectClub(num);
			}
		}
	}
}
