using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class Broadcast
	{
		private readonly Timer ticker = new Timer
		{
			Interval = 20000
		};

		private readonly Timer slide = new Timer
		{
			Interval = 16
		};

		private readonly Panel card = new Panel
		{
			BackColor = Color.FromArgb(8, 63, 90),
			Visible = false,
			Height = 88
		};

		private readonly Label caption = new Label
		{
			Dock = DockStyle.Fill,
			ForeColor = Color.White,
			TextAlign = ContentAlignment.MiddleLeft,
			Padding = new Padding(12)
		};

		private readonly Label fact = new Label
		{
			BackColor = Color.FromArgb(225, 243, 250),
			ForeColor = Color.FromArgb(18, 67, 90),
			Dock = DockStyle.Bottom,
			Height = 44,
			TextAlign = ContentAlignment.MiddleLeft,
			Padding = new Padding(9, 0, 9, 0)
		};

		private readonly Timer clock;

		private readonly ComboBox speed;

		private readonly Control controls;

		private readonly Button resume = new Button
		{
			Dock = DockStyle.Right,
			Width = 125,
			BackColor = Color.White
		};

		private readonly Action draw;

		private int sequence;

		private int shots;

		private int penalties;

		private int total;

		private int[] goals;

		private bool resumeClock;

		internal Broadcast(Form f, Career c, Func<PeriodGame> current, Timer timer, ComboBox pace, Control bar, Action render)
		{
			Broadcast broadcast = this;
			clock = timer;
			speed = pace;
			controls = bar;
			draw = render;
			Button button = new Button
			{
				Text = "Звук и голы",
				AutoSize = true
			};
			EventHandler value = delegate
			{
				broadcast.clock.Stop();
				broadcast.draw();
				ArenaAudio.Configure(f);
			};
			button.Click += value;
			controls.Controls.Add(button);
			speed.SelectedIndexChanged += delegate
			{
				if (speed.SelectedIndex >= 2)
				{
					ArenaAudio.StopRink();
				}
			};
			fact.AutoEllipsis = true;
			fact.Visible = !c.HideFacts;
			CheckBox facts = new CheckBox
			{
				Text = "Факты",
				AutoSize = true,
				Checked = !c.HideFacts,
				Margin = new Padding(7, 7, 5, 0)
			};
			facts.CheckedChanged += delegate
			{
				c.HideFacts = !facts.Checked;
				broadcast.fact.Visible = facts.Checked;
			};
			controls.Controls.Add(facts);
			f.Controls.Add(fact);
			fact.SendToBack();
			card.Controls.Add(caption);
			card.Controls.Add(resume);
			f.Controls.Add(card);
			Action position = delegate
			{
				broadcast.card.Width = Math.Min(f.ClientSize.Width - 24, 690);
				broadcast.card.Left = (f.ClientSize.Width - broadcast.card.Width) / 2;
			};
			f.Resize += delegate
			{
				position();
			};
			Action change = delegate
			{
				if (!c.HideFacts)
				{
					broadcast.fact.Text = Fact(c, current(), broadcast.sequence++);
				}
			};
			facts.CheckedChanged += delegate
			{
				change();
			};
			ticker.Tick += delegate
			{
				change();
			};
			slide.Tick += delegate
			{
				card.Top = Math.Min(12, card.Top + 9);
				if (card.Top >= 12)
				{
					slide.Stop();
				}
			};
			resume.Click += delegate
			{
				slide.Stop();
				card.Hide();
				controls.Enabled = true;
				if (resumeClock)
				{
					clock.Start();
				}
				draw();
			};
			f.Shown += delegate
			{
				position();
				change();
				broadcast.ticker.Start();
			};
			f.FormClosed += delegate
			{
				ticker.Dispose();
				slide.Dispose();
				ArenaAudio.StopRink();
			};
		}

		internal static string Fact(Career c, PeriodGame m, int sequence)
		{
			int side = sequence % 2;
			int team = m.TeamAt(side);
			string[] ids = ((side == 0) ? m.HomeIceIds : m.AwayIceIds);
			MatchPlayer[] source = m.Squad.Where((MatchPlayer p) => p.Side == side && ids.Contains(p.Id)).ToArray();
			int num = Fixture.Start.AddDays(m.Day).Year;
			if (Fixture.Start.AddDays(m.Day).Month < 8)
			{
				num--;
			}
			PeriodGame[] source2 = (from g in c.SeasonMatches(num)
				where g.Day < m.Day && g.Period == 3 && g.Stage > 0 && !g.Forfeit
				orderby g.Day descending
				select g).ToArray();
			PeriodGame[] array = source2.Where((PeriodGame g) => g.Home == team || g.Visitors == team).ToArray();
			List<string> list = new List<string>();
			if (array.Length > 0)
			{
				Func<PeriodGame, bool> won = (PeriodGame g) => g.Score[(g.Home != team) ? 1 : 0] > g.Score[(g.Home == team) ? 1 : 0];
				bool win = won(array[0]);
				list.Add((win ? "Побед подряд • " : "Поражений подряд • ") + array.TakeWhile((PeriodGame g) => won(g) == win).Count());
				PeriodGame[] array2 = array.Where((PeriodGame g) => g.Home == m.TeamAt(1 - side) || g.Visitors == m.TeamAt(1 - side)).ToArray();
				if (array2.Length > 0)
				{
					list.Add("Очные встречи в сезоне • побед " + array2.Count(won) + " из " + array2.Length);
				}
			}
			MatchPlayer matchPlayer = source.OrderByDescending((MatchPlayer x) => x.Goals + x.Assists).FirstOrDefault();
			if (matchPlayer != null && matchPlayer.Goals + matchPlayer.Assists >= 2)
			{
				list.Insert(0, matchPlayer.Name + " уже набрал " + (matchPlayer.Goals + matchPlayer.Assists) + " очк. в этом матче");
			}
			var source3 = (from x in source2.SelectMany((PeriodGame g) => g.Squad)
				where x.Played && !x.Goalie
				group x by x.Id into g
				select new
				{
					Id = g.Key,
					Stats = new int[3]
					{
						g.Sum((MatchPlayer x) => x.Goals),
						g.Sum((MatchPlayer x) => x.Assists),
						g.Sum((MatchPlayer x) => x.Goals + x.Assists)
					}
				}).ToArray();
			int j;
			for (j = 0; j < 3; j++)
			{
				var star = (from x in source3
					where ids.Contains(x.Id)
					orderby x.Stats[j] descending
					select x).FirstOrDefault();
				if (star == null || star.Stats[j] == 0)
				{
					continue;
				}
				int num2 = 1 + source3.Count(x => x.Stats[j] > star.Stats[j]);
				if (num2 <= 10)
				{
					list.Add(source.First((MatchPlayer p) => p.Id == star.Id).Name + " • " + ((num2 == 1) ? "лидер лиги" : ("место " + num2)) + " по " + (new string[3] { "голам", "передачам", "очкам" })[j] + " до игры • " + star.Stats[j]);
				}
			}
			MatchPlayer goalie = source.FirstOrDefault((MatchPlayer x) => x.Goalie);
			if (goalie != null)
			{
				MatchPlayer[] array3 = (from p in source2.SelectMany((PeriodGame g) => g.Squad)
					where p.Played && p.Id == goalie.Id
					select p).ToArray();
				if (array3.Sum((MatchPlayer x) => x.IceSeconds) > 0)
				{
					list.Add(goalie.Name + " • до игры • " + PositionStats.KeeperLine(array3));
				}
				if (goalie.Saves > 0)
				{
					list.Add(goalie.Name + " уже отразил " + goalie.Saves + " бросков");
				}
			}
			foreach (MatchPlayer sk in source.Where((MatchPlayer x) => !x.Goalie))
			{
				List<Player> players = c.Players;
				Predicate<Player> match = (Player x) => x.Id == sk.Id;
				Player player = players.Find(match);
				if (player != null && m.Day == c.Day)
				{
					list.Add(player.Name + " • №" + player.Jersey + " • " + ((player.Team == c.Club) ? ("рейтинг " + player.Overall + " • ") : "") + "контракт " + c.VisibleWage41(player) + " млн ₽ за сезон");
				}
			}
			if (list.Count == 0)
			{
				list.Add("Стартовая заявка • " + m.Squad.Count((MatchPlayer x) => x.Side == side && !x.Goalie) + " полевых, вратарей " + m.Squad.Count((MatchPlayer x) => x.Side == side && x.Goalie));
			}
			return ((side == 0) ? "ХОЗЯЕВА   /   " : "ГОСТИ   /   ") + Hockey.Clubs[team] + "     " + list[sequence / 2 % list.Count];
		}

		internal void Before(PeriodGame m)
		{
			shots = m.Squad.Sum((MatchPlayer x) => x.Shots);
			penalties = m.Penalties.Sum();
			total = m.Score.Sum();
			goals = m.Squad.Select((MatchPlayer x) => x.Goals).ToArray();
		}

		internal void After(PeriodGame m)
		{
			int num = (new int[4] { 5, 10, 25, 100 })[speed.SelectedIndex];
			if (m.Score.Sum() == total)
			{
				if (m.Penalties.Sum() > penalties)
				{
					ArenaAudio.Effect("whistle", num);
				}
				else if (m.Squad.Sum((MatchPlayer x) => x.Shots) > shots)
				{
					ArenaAudio.Effect("shot", num);
				}
				return;
			}
			ArenaAudio.Effect("goal", num);
			if (ArenaAudio.Popups)
			{
				MatchPlayer matchPlayer = m.Squad.Where((MatchPlayer x, int i) => x.Goals > goals[i] || x.WinningShootout).FirstOrDefault();
				resumeClock = clock.Enabled && m.Period < 3;
				clock.Stop();
				controls.Enabled = false;
				caption.Text = (m.Shootout ? "РЕШАЮЩИЙ БУЛЛИТ" : "ГОЛ") + "    " + Hockey.Clubs[m.Home] + "   " + m.Score[0] + " : " + m.Score[1] + "   " + Hockey.Clubs[m.Visitors] + "\r\n" + MatchPlayer.Clock(m.ClockSeconds) + ((matchPlayer == null) ? "" : ("    №" + matchPlayer.Jersey + "  " + matchPlayer.Name));
				card.Top = -card.Height;
				card.Show();
				card.BringToFront();
				resume.Text = (resumeClock ? "Продолжить" : "Закрыть");
				if(card.FindForm()?.ContainsFocus==true)resume.Focus();
				slide.Start();
			}
		}
	}
}
