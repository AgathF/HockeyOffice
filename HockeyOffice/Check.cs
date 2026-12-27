using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

namespace HockeyOffice
{
	internal static class Check
	{
		private static void CheckBench()
		{
			Career career = Career.New(0);
			int[] array = new int[2]
			{
				career.SystemFor(0),
				career.SystemFor(1)
			};
			PeriodGame periodGame = career.CreateMatch(0, array, new Player[2], true, 813);
			string first = periodGame.Squad.First((MatchPlayer x) => x.Side == 0 && x.Goalie).Id;
			ShiftRotation shiftRotation = new ShiftRotation(periodGame.Squad.Where((MatchPlayer matchPlayer) => matchPlayer.Side == 0 && !matchPlayer.Goalie).ToArray(), 0);
			MatchPlayer[] array2 = shiftRotation.OnIce(3060, -1, 0, null);
			MatchPlayer[] source = shiftRotation.OnIce(3060, 1, 0, null);
			Expect(!(from matchPlayer in array2
				where !matchPlayer.Defender
				select matchPlayer.Id).SequenceEqual(from matchPlayer in source
				where !matchPlayer.Defender
				select matchPlayer.Id), "score changes late forward line");
			string hidden = array2[0].Id;
			MatchPlayer[] array3 = shiftRotation.OnIce(3060, 1, -1, hidden);
			Expect(array3.Length == 4 && array3.Distinct().Count() == 4 && array3.All((MatchPlayer matchPlayer) => matchPlayer.Id != hidden), "four on PK and player in box excluded");
			MatchPlayer[] array4 = shiftRotation.OnIce(3060, 1, 1, null);
			Expect(array4.Length == 5 && array4.Count((MatchPlayer matchPlayer) => matchPlayer.Defender) == 2, "powerplay unit");
			for (int num = 0; num < 3; num++)
			{
				career.PlayPeriod(periodGame);
			}
			int side;
			for (side = 0; side < 2; side++)
			{
				MatchPlayer[] source2 = periodGame.Squad.Where((MatchPlayer matchPlayer) => matchPlayer.Side == side && !matchPlayer.Goalie).ToArray();
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				for (int num5 = 0; num5 < periodGame.FrameCount; num5++)
				{
					int num6 = 0;
					int num7 = 0;
					for (int num8 = 0; num8 < 5; num8++)
					{
						if (periodGame.FrameValue(num5, 12 + (6 * side + num8) * 3) != byte.MaxValue)
						{
							num6++;
						}
						if (periodGame.FrameValue(num5, 12 + (6 * (1 - side) + num8) * 3) != byte.MaxValue)
						{
							num7++;
						}
					}
					int num9 = periodGame.FrameValue(num5, 27 + 18 * side);
					int num10 = ((num9 != 255 && !periodGame.Squad[num9].Goalie) ? 1 : 0);
					num2 += 5 * (num6 + num10);
					if (num6 > num7)
					{
						num3 += 5 * (num6 + num10);
					}
					if (num6 < num7)
					{
						num4 += 5 * num6;
					}
				}
				Expect(source2.Sum((MatchPlayer matchPlayer) => matchPlayer.IceSeconds) == num2, "skater time through regulation and overtime");
				Expect(source2.Sum((MatchPlayer matchPlayer) => matchPlayer.KillSeconds) == num4 && source2.Sum((MatchPlayer matchPlayer) => matchPlayer.PowerSeconds) == num3, "special teams time conserved");
				Expect(periodGame.Squad.Where((MatchPlayer matchPlayer) => matchPlayer.Goalie && matchPlayer.Side == side).Sum((MatchPlayer matchPlayer) => matchPlayer.IceSeconds) + periodGame.ExtraSeconds[side] == periodGame.ClockSeconds, "goalies share all played time");
				Expect(source2.Where((MatchPlayer matchPlayer) => matchPlayer.Played).All((MatchPlayer matchPlayer) => matchPlayer.IceSeconds > 0), "no bench appearance");
			}
			Expect(career.Players.Any((Player player3) => player3.Morale != 50.0), "match changes individual mood");
			int powerPlay = career.Staff[0].PowerPlay;
			SideProfile home = career.Profile(0, array[0], null);
			SideProfile away = career.Profile(1, array[1], null);
			double homeGoals = Career.Forecast(home, away, true).HomeGoals;
			career.Staff[0].PowerPlay += 10;
			PeriodGame periodGame2 = career.CreateMatch(0, array, new Player[2], true, 813);
			Expect(periodGame2.SpecialFactor[0] > periodGame.SpecialFactor[0] && periodGame2.SpecialFactor[1] == periodGame.SpecialFactor[1] && periodGame2.Rates[0] > homeGoals, "PP assistant affects forecast and live matchup");
			career.Staff[1].PenaltyKill += 10;
			Expect(Math.Abs(career.CreateMatch(0, array, new Player[2], true, 813).SpecialFactor[0] - periodGame.SpecialFactor[0]) < 1E-05, "PK offsets PP edge");
			career.Staff[1].PenaltyKill -= 10;
			career.Staff[0].PowerPlay = powerPlay;
			career.Advance();
			MatchPlayer scorer = periodGame.Squad.First((MatchPlayer matchPlayer) => !matchPlayer.Goalie && matchPlayer.Played && matchPlayer.Side == 0);
			Player p = career.Players.Single((Player player3) => player3.Id == scorer.Id);
			double num11 = career.RecentSelection(p, 0);
			scorer.Goals += 5;
			Expect(career.RecentSelection(p, 0) >= num11 && career.RecentSelection(p, 0) > 0.0, "coach considers recent output");
			Player[] keepers = career.Players.Where((Player player3) => player3.Team == 0 && player3.Position == "Вратарь").ToArray();
			Player[] array5 = keepers;
			foreach (Player player in array5)
			{
				player.Attributes = (int[])keepers[0].Attributes.Clone();
				player.Overall = 80;
				player.Morale = 50.0;
				player.Familiarity = (double[])keepers[0].Familiarity.Clone();
			}
			MatchPlayer heavy = periodGame.Squad.Single((MatchPlayer x) => x.Id == first);
			heavy.IceSeconds = 3600;
			foreach (MatchPlayer item in periodGame.Squad.Where((MatchPlayer x) => x.Goalie && x.Side == 0 && x != heavy))
			{
				item.IceSeconds = 0;
			}
			Expect(career.Profile(0, array[0], null).Starter != heavy.Name, "rest a busy starter");
			Player goalie = career.Players.Single((Player x) => x.Id == first);
			SideProfile sideProfile = career.Profile(0, array[0], goalie);
			career.Staff[0].Goalkeeping += 10;
			Expect(career.Profile(0, array[0], goalie).Goalie > sideProfile.Goalie, "goalie coach preparation");
			Player player2 = career.Players.First((Player player3) => player3.Team == 0 && !keepers.Contains(player3));
			player2.Morale = 34.0;
			career.Session(player2);
			double morale = player2.Morale;
			career.Session(player2);
			Expect(morale > 34.0 && player2.Morale == morale, "once daily psychology appointment");
			career.Advance();
			Expect(player2.Morale > morale, "daily recovery");
			List<Player> list = career.DepthChart("Нападающий").ToList();
			foreach (Player item2 in list)
			{
				item2.Attributes = new int[6] { 75, 75, 75, 75, 75, 75 };
				item2.Overall = 75;
				item2.Morale = 50.0;
				item2.Familiarity = new double[4] { 60.0, 60.0, 60.0, 60.0 };
			}
			list[2].Attributes[1] = 94;
			list[3].Attributes[2] = 95;
			Player[] array6 = career.DepthChart("Нападающий").ToArray();
			Expect(array6[0] == list[2] && array6[1] == list[3], "finisher and passer occupy distinct jobs");
			string environmentVariable = Environment.GetEnvironmentVariable("HOCKEY_LEGACY_PERIOD");
			if (!string.IsNullOrEmpty(environmentVariable))
			{
				Career career2 = Saves.Read(Path.Combine(environmentVariable, "old.xml"));
				PeriodGame periodGame3 = career2.Games.Single();
				Expect(periodGame3.BenchVersion == 0 && periodGame3.Period == 1 && career2.Staff.Length == 2 && career2.Players.All((Player player3) => player3.Morale == 50.0), "load original 0.11 file");
				career2.PlayPeriod(periodGame3);
				career2.PlayPeriod(periodGame3);
				Expect(periodGame3.Events.SequenceEqual(File.ReadAllLines(Path.Combine(environmentVariable, "events.txt"))), "old match continues with original events");
				Expect(career2.CreateMatch(0, array, new Player[2], true, 8).BenchVersion == 1, "new match uses coaching after migration");
			}
		}

		private static void SampleBench()
		{
			Career career = Career.New(0);
			int[] styles = new int[2]
			{
				career.SystemFor(0),
				career.SystemFor(1)
			};
			long[] array = new long[4];
			int[] array2 = new int[2];
			int[] array3 = new int[2];
			long num = 0L;
			for (int i = 1; i <= 600; i++)
			{
				PeriodGame periodGame = career.CreateMatch(0, styles, new Player[2], true, 103991 * i);
				while (periodGame.NextPeriod())
				{
				}
				num += periodGame.Score.Sum();
				foreach (MatchPlayer item in periodGame.Squad.Where((MatchPlayer x) => x.Side == 0 && !x.Defender && !x.Goalie))
				{
					array[item.Order / 3] += item.IceSeconds - item.PowerSeconds - item.KillSeconds;
				}
				for (int num2 = 0; num2 < 2; num2++)
				{
					array2[num2] += periodGame.PowerGoals[num2];
					array3[num2] += periodGame.Penalties[1 - num2];
				}
			}
			Console.WriteLine("Bench sample, {0} games: goals {1:F2}, SKA trio EV minutes per player: {2}, PP={3}/{4} and {5}/{6}", 600, (double)num / 600.0, string.Join(", ", array.Select((long t) => ((double)t / 108000.0).ToString("F2"))), array2[0], array3[0], array2[1], array3[1]);
		}

		private static void ClickLink(LinkLabel label, LinkLabel.Link link)
		{
			typeof(LinkLabel).GetMethod("OnLinkClicked", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(label, new object[1]
			{
				new LinkLabelLinkClickedEventArgs(link)
			});
		}

		private static void DoubleLink424(LinkLabel label)
		{
			typeof(Control).GetMethod("OnMouseDoubleClick", BindingFlags.Instance | BindingFlags.NonPublic)
				.Invoke(label,new object[]{new MouseEventArgs(MouseButtons.Left,2,6,6,0)});
		}

		private static void WaitForDay(Office form)
		{
			DateTime dateTime = DateTime.UtcNow.AddSeconds(12.0);
			while (form.busyDesk != null && DateTime.UtcNow < dateTime)
			{
				Application.DoEvents();
				Thread.Sleep(5);
			}
			Expect(form.busyDesk == null, "career day completed");
		}

		private static void CalendarWindow()
		{
			Career career = Career.New(0);
			career.Receive("Клуб", "Предложение обмена", "Тест срока", 0);
			career.Day = 4;
			Expect(career.AdvanceToEvent() != null && career.Day == 4, "stop before an unanswered offer expires");
			career.Respond(career.Inbox.Last(), "Отказаться");
			career.AdvanceToEvent();
			Expect(career.Day == 5, "resolved offer releases event skip");
			Career training = Career.New(0);
			training.PracticePlan[0] = 3;
			training.BargainingSeed = 717171;
			bool flag = false;
			for (int i = 0; i < 130; i++)
			{
				if (flag)
				{
					break;
				}
				if (training.EventBeforeDay() != null)
				{
					training.Advance();
					continue;
				}
				int count = training.Injuries.Count;
				string text = training.AdvanceToEvent();
				Injury injury = training.Injuries.Skip(count).FirstOrDefault((Injury inj) => training.Players.Any((Player p) => p.Id == inj.PlayerId && p.Team == 0));
				if (injury != null)
				{
					flag = true;
					Expect(text != null && text.Contains(injury.Description), "injury interrupts event skip");
				}
			}
			Expect(flag, "observed an injury in event mode");
			string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(root);
			Func<int, string> slot = (int t) => Path.Combine(root, "club-" + t + ".xml");
			Career career2 = Career.New(0);
			career2.BargainingSeed = 717171;
			while (career2.Day < 34)
			{
				career2.Advance();
			}
			Saves.Write(career2, slot(0));
			Expect(career2.AdvanceToEvent() != null && career2.Day == 34, "event stops on eve of debut");
			Career baseline = Saves.Read(slot(0));
			Office form = new Office(slot);
			try
			{
				form.Opacity = 0.0;
				form.ShowInTaskbar = false;
				form.Show();
				Application.DoEvents();
				TabControl tabControl = Children(form).OfType<TabControl>().Single();
				tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Матч-центр");
				Exception error = null;
				System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
				{
					Interval = 220
				};
				timer.Tick += delegate
				{
					timer.Stop();
					Form form2 = form.Desks.Single();
					try
					{
						TabControl tabControl2 = Children(form2).OfType<TabControl>().Single();
						ListView listView = tabControl2.TabPages[0].Controls.OfType<ListView>().Single();
						Expect(listView.Items.Count == 68, "club season schedule");
						Button button = Children(form2).OfType<Button>().Single((Button x) => x.Text == "По месяцам");
						button.PerformClick();
						Application.DoEvents();
						HockeyMonth hockeyMonth = Children(form2).OfType<HockeyMonth>().Single();
						Preview032(form2, "calendar");
						Expect(hockeyMonth.Visible && !listView.Visible && hockeyMonth.Days == 30, "September in calendar");
						hockeyMonth.MoveMonth(1);
						hockeyMonth.Refresh();
						Expect(hockeyMonth.Days == 31, "October in calendar");
						button.PerformClick();
						Expect(listView.Visible && !hockeyMonth.Visible, "restore list");
						ComboBox comboBox = Children(form2).OfType<ComboBox>().Single((ComboBox b) => b.Items.Contains("Выбор тренера"));
						comboBox.SelectedIndex = comboBox.Items.Count - 1;
						string selected = comboBox.Text;
						baseline.NextStartingGoalie = baseline.Players.Single((Player p) => p.Team == 0 && p.Name == selected).Id;
						baseline.Advance();
						bool watched = false;
						System.Windows.Forms.Timer matchTimer = new System.Windows.Forms.Timer
						{
							Interval = 100
						};
						try
						{
							matchTimer.Tick += delegate
							{
								Form busyDesk = form.busyDesk;
								if (busyDesk != null)
								{
									Button[] source2 = Children(busyDesk).OfType<Button>().ToArray();
									if (!watched)
									{
										source2.Single((Button x) => x.Text == "Смотреть период").PerformClick();
										watched = true;
									}
									else
									{
										if (source2.Any((Button x) => x.Text == "Пауза"))
										{
											source2.Single((Button x) => x.Text == "Пауза").PerformClick();
										}
										matchTimer.Stop();
										source2.Single((Button x) => x.Text == "Быстрый результат").PerformClick();
										source2.Single((Button x) => x.Text == "В клуб").PerformClick();
									}
								}
							};
							matchTimer.Start();
							Children(form2).OfType<Button>().Single((Button b) => b.Text == "Следующий день").PerformClick();
							WaitForDay(form);
						}
						finally
						{
							if (matchTimer != null)
							{
								((IDisposable)matchTimer).Dispose();
							}
						}
						Career loaded = Saves.Read(slot(0));
						PeriodGame[] array = loaded.Games.Where((PeriodGame m) => m.Stage != 0).ToArray();
						Expect(loaded.Day == 35 && array.Length == 6 && loaded.Standings().Sum((TableRow r) => r.Played) == 12, "opening day committed by desktop control");
						PeriodGame periodGame = array.Single((PeriodGame m) => m.Home == 0);
						ListViewItem listViewItem = listView.Items.Cast<ListViewItem>().First((ListViewItem r) => r.Tag is PeriodGame);
						Expect(listViewItem.ForeColor == ((periodGame.Score[0] > periodGame.Score[1]) ? Color.DarkGreen : Color.DarkRed), "result colour follows selected team");
						Preview032(tabControl2.SelectedTab, "calendar037");
						Expect(periodGame.Squad.First((MatchPlayer p) => p.Side == 0 && p.Goalie).Name == selected, "chosen starting goalie");
						Expect(periodGame.Squad.Any((MatchPlayer p) => p.Played && loaded.Players.Single((Player x) => x.Id == p.Id).Fatigue > 0.0), "league fatigue");
						Expect(watched && loaded.OfficialSheets.Zip(baseline.OfficialSheets, (byte[] a, byte[] b) => a.SequenceEqual(b)).All((bool b) => b), "period and quick produce identical signed sheets");
						Expect(loaded.Players.Zip(baseline.Players, (Player a, Player b) => a.Fatigue == b.Fatigue && a.Rhythm == b.Rhythm).All((bool b) => b), "same match load once");
						tabControl2.SelectedIndex = 1;
						Expect(Children(tabControl2.SelectedTab).OfType<DataGridView>().Single().Rows.Count == 22, "standings visible");
						string[] array2 = new string[2] { "Запад", "Восток" };
						foreach (string region in array2)
						{
							IEnumerable<RadioButton> source = Children(tabControl2.SelectedTab).OfType<RadioButton>();
							Func<RadioButton, bool> predicate = (RadioButton b) => b.Text == region;
							source.Single(predicate).Checked = true;
							DataGridView dataGridView = Children(tabControl2.SelectedTab).OfType<DataGridView>().Single();
							Expect(dataGridView.Rows.Count > 8 && dataGridView.Rows[7].DividerHeight == 3 && (string)dataGridView.Rows[8].Cells[9].Value == "За чертой", "conference cutoff");
						}
						tabControl2.SelectedIndex = 0;
						ComboBox comboBox2 = tabControl2.TabPages[0].Controls.OfType<ComboBox>().Single();
						comboBox2.SelectedIndex = 0;
						Expect(listView.Items.Count == 748, "whole league calendar");
						listView.Items.Cast<ListViewItem>().First((ListViewItem x) => x.Name == "37").Selected = true;
						DateTimePicker dateTimePicker = Children(form2).OfType<DateTimePicker>().Single();
						Expect(dateTimePicker.Value.Date == Fixture.Start.AddDays(37.0), "future fixture sets skip date");
						System.Windows.Forms.Timer wait = new System.Windows.Forms.Timer
						{
							Interval = 90
						};
						try
						{
							wait.Tick += delegate
							{
								Form busyDesk = form.busyDesk;
								if (busyDesk != null)
								{
									Button button2 = Children(busyDesk).OfType<Button>().FirstOrDefault((Button x) => x.Text == "Вернуться в клуб");
									if (button2 != null)
									{
										wait.Stop();
										button2.PerformClick();
									}
								}
							};
							wait.Start();
							Children(form2).OfType<Button>().Single((Button b) => b.Text == "Симулировать до даты").PerformClick();
							WaitForDay(form);
						}
						finally
						{
							if (wait != null)
							{
								((IDisposable)wait).Dispose();
							}
						}
						baseline.Advance();
						loaded = Saves.Read(slot(0));
						Expect(loaded.PendingFixtures && loaded.Day == 37 && loaded.OfficialSheets.Count == baseline.OfficialSheets.Count && !loaded.Games.Any((PeriodGame g) => g.Day == 37), "stop before selected fixtures");
						baseline.Advance();
						loaded.Advance();
						Expect(loaded.Day == 37 && loaded.OfficialSheets.Count == baseline.OfficialSheets.Count && loaded.OfficialSheets.Zip(baseline.OfficialSheets, (byte[] a, byte[] b) => a.SequenceEqual(b)).All((bool b) => b), "pending fixtures play exactly once after reload");
					}
					catch (Exception ex)
					{
						error = ex;
					}
					finally
					{
						form2.Close();
					}
				};
				timer.Start();
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Календарь и таблица").PerformClick();
				PumpDesk(form);
				timer.Dispose();
				if (error != null)
				{
					throw error;
				}
				System.Windows.Forms.Timer fast = new System.Windows.Forms.Timer
				{
					Interval = 80
				};
				try
				{
					fast.Tick += delegate
					{
						Form busyDesk = form.busyDesk;
						if (busyDesk != null)
						{
							Button[] source = Children(busyDesk).OfType<Button>().ToArray();
							Button button = source.FirstOrDefault((Button x) => x.Text == "Быстрый результат");
							if (button != null)
							{
								fast.Stop();
								button.PerformClick();
								source.Single((Button x) => x.Text == "В клуб").PerformClick();
							}
						}
					};
					fast.Start();
					Children(form).OfType<Button>().Single((Button b) => b.Text == "Играть сегодня").PerformClick();
					WaitForDay(form);
				}
				finally
				{
					if (fast != null)
					{
						((IDisposable)fast).Dispose();
					}
				}
				Expect(Saves.Read(slot(0)).Day == 37, "office finishes the selected date");
				Children(form).OfType<Button>().Single((Button b) => b.Text == "Следующий день").PerformClick();
				WaitForDay(form);
				Career career3 = Saves.Read(slot(0));
				Expect(career3.Day == 38 && career3.Games.Count((PeriodGame g) => g.Stage == 1) == Fixture.Regular.Count((Fixture x) => x.Day <= 38), "next day through main office");
				Player player = career3.Players.First((Player p) => p.Id.StartsWith("sim1") && File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Portraits", p.Id + ".jpg")));
				using (Image image = Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Portraits", player.Id + ".jpg")))
				{
					Expect(image.Width >= 80, "new portrait");
				}
			}
			finally
			{
				if (form != null)
				{
					((IDisposable)form).Dispose();
				}
			}
		}

		private static void Expect(bool ok, string name)
		{
			if (!ok)
			{
				throw new Exception(name);
			}
		}

		private static IEnumerable<Control> Children(Control root)
		{
			foreach (Control c in root.Controls)
			{
				yield return c;
				foreach (Control item in Children(c))
				{
					yield return item;
				}
			}
		}

		private static void CheckClubObservation()
		{
			Career club = Career.New(0);
			club.PracticePlan[0] = 0;
			Career career = Career.New(1);
			Player player = club.Players.Single((Player p) => p.Id == "sev");
			Player player2 = career.Players.Single((Player p) => p.Id == "sev");
			player.Attributes[0] = (player2.Attributes[0] = 79);
			Expect(club.Potential(player).Contains("штаба") && career.Potential(player2) == "Неизвестен", "private staff forecast for original squad");
			Expect(club.Skill(player, 0) == "79–80" && career.Skill(player2, 0) == "65–80", "staff knows original roster");
			Player signing = club.Players.Single((Player p) => p.Id == "free-kruch");
			signing.Attributes[0] = 88;
			signing.Ceiling = 87;
			club.Advance();
			Expect(club.Skill(signing, 0) == "81–96", "market skill");
			foreach (int item in Hockey.Teams.Where((int t) => t != club.Club))
			{
				club.OtherPayroll[item] += 950 - club.Payroll(item);
			}
			club.Offer(signing, 26, 2, 1, 0);
			club.Advance();
			Expect(signing.ClubEntryDay == 2 && club.Skill(signing, 0) == "85–88" && club.Potential(signing).StartsWith("81–88"), "immediate assessment on signing");
			for (int num = 0; num < 10; num++)
			{
				club.Advance();
			}
			Expect(club.Skill(signing, 0) == "85–88", "ten days alone");
			club.SaveFriendlyLineup(new string[1] { signing.Id });
			club.SaveFriendlyLineup(new string[1] { signing.Id });
			Expect(signing.AppearanceDays.Count == 1 && club.Skill(signing, 0) == "87–88" && club.Potential(signing).StartsWith("85–88"), "one appearance counts once");
			club.SaveFriendlyLineup(new string[1] { player.Id });
			Expect(signing.AppearanceDays.Count == 0 && club.Skill(signing, 0) == "85–88", "corrected lineup excludes bench");
			club.Day = 86;
			Expect(club.Skill(signing, 0) == "87–88" && club.Potential(signing).StartsWith("87–88"), "long observation without matches");
			for (int num2 = 0; num2 < 5; num2++)
			{
				club.SaveFriendlyLineup(new string[1] { signing.Id });
				club.Day++;
			}
			Expect(club.Skill(signing, 0) == "88" && club.Potential(signing).StartsWith("87–88") && signing.Ceiling == 87, "skills and forecast mature differently");
			string text = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(club, text);
				Career career2 = Saves.Read(text);
				Player player3 = career2.Players.Single((Player p) => p.Id == signing.Id);
				Expect(player3.AppearanceDays.Count == 5 && player3.ClubEntryDay == 2 && career2.Skill(player3, 0) == "88", "club observation roundtrip");
				XmlDocument xmlDocument = new XmlDocument();
				using (FileStream oldXml41 = File.Create(text)) new XmlSerializer(typeof(Career)).Serialize(oldXml41, club);
                xmlDocument.Load(text);
				foreach (XmlNode item2 in xmlDocument.SelectNodes("//Player/ClubEntryDay | //Player/AppearanceDays"))
				{
					item2.ParentNode.RemoveChild(item2);
				}
				xmlDocument.Save(text);
				career2 = Saves.Read(text);
				player3 = career2.Players.Single((Player p) => p.Id == signing.Id);
				Expect(player3.ClubEntryDay == 2 && player3.AppearanceDays.Count == 0 && career2.Players.First((Player p) => p.Id == "sev").ClubEntryDay == 0, "legacy dates from signing and no invented games");
			}
			finally
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
		}

		[STAThread]
		private static void Main()
		{
			try
			{
				RunChecks();
			}
			catch (Exception value)
			{
				Console.Error.WriteLine(value);
				Environment.ExitCode = 1;
			}
		}

		private static void RunChecks()
		{
			Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            TesterView21.Enabled=true; // Exercise the diagnostic desk without touching profile preferences.
			Check040();
			Check0391();
			Check039();
			Check038();
			Check037();
			Check036();
			Check035();
			Check034();
			Check033();
			Check032();
			Check031();
			Check030();
			Check029();
			Check028();
			Check027();
			Check026();
			CheckCoachBook();
			CheckSpatial();
			CheckCareerValues();
			CheckReviewedSeason();
			if (Environment.GetEnvironmentVariable("HOCKEY_SIM_SAMPLE") == "1")
			{
				SimulationProbes.RunScenarios(2500);
			}
			CalendarWindow();
			Console.WriteLine("Calendar passed.");
			CheckSeasonTools();
			CheckExpansion();
			CheckNewMarket();
			CheckBench();
			CheckPeriods();
			Console.WriteLine("Testing desktop...");
			ReleaseScenarios();
			MatchDeskSmoke();
			if (Environment.GetEnvironmentVariable("HOCKEY_BENCH_SAMPLE") == "1")
			{
				SampleBench();
			}
			CheckManagement();
			CheckClubObservation();
			Career career = Career.New(0);
			(from player3 in career.Players
				where player3.Team == 0
				orderby player3.Wage descending
				select player3).First().Wage = 1;
			Player player = career.Players.First((Player player3) => player3.Id == "free-kruch");
			Expect(career.Potential(player) == "Неизвестен", "initial scouting");
			ScoutProfile fast = ScoutProfile.Market[0];
			ScoutProfile s = ScoutProfile.Market[2];
			Expect(career.Scouts.Count == 1 && career.Scouts[0].Name == ScoutProfile.Market[3].Name, "SKA starter");
			career.Assign(player, fast);
			Expect(career.Reports.Count == 0, "cannot scout without staff");
			int num = career.Cash[0];
			int num2 = career.Payroll(0);
			career.Hire(fast);
			career.Hire(fast);
			Expect(career.Cash[0] == num - fast.Price && career.Payroll(0) == num2, "hire once outside cap");
			string text = career.Skill(player, 1);
			career.Assign(player, fast);
			career.Assign(career.Players[0], fast);
			career.Hire(s);
			career.Assign(player, s);
			career.Assign(career.Players[0], s);
			Expect(career.Reports.Count == 2 && career.Reports[0].ReadyDay == 2 && career.Reports[1].ReadyDay == 3, "one per scout and one per target");
			Expect(career.Skill(player, 1) == text, "pending report is private");
			career.Advance();
			Expect(career.ReportTerms(player).Contains("Предварительный") && career.ReportTerms(player).Contains("0 ₽"), "free agent preliminary estimate");
			career.Advance();
			career.Advance();
			Expect(career.ReportTerms(player).Contains("Итоговый") && career.ReportTerms(player).Contains("17–24"), "free agent final estimate");
			Expect(career.Potential(player).Contains("скаута") && career.Inbox.Any((ClubMessage m) => m.Subject == "Запрос на усиление") && career.News.Count >= 1, "scouting and private coach inbox");
			Expect(career.Working(fast) == null && career.Skill(player, 1) != text, "release and improve estimates");
			career.Assign(player, fast);
			Expect(career.Reports.Count == 2, "repeat offers no improvement");
			career.Assign(player, s);
			Expect(career.Reports.Count == 3 && career.Working(s) != null, "stronger scout second opinion");
			Player p = career.Players.First((Player player3) => player3.Team == 0 && Hockey.Fit(player3, 0) != Hockey.Fit(player3, 1));
			int num3 = Hockey.Fit(p, career.Style);
			career.AskStyle(1);
			Expect(career.Style == 1 && Hockey.Fit(p, 1) != num3, "style affects fit");
			int num4 = career.Payroll(0);
			career.Offer(player, 300, 2, 1, 0);
			Expect(career.Talks.Count == 0, "cap check before round");
			for (int num5 = 0; num5 < 3; num5++)
			{
				career.Offer(player, 1, 1, 0, 0);
			}
			Expect(career.Talks[0].BlockedUntil == 8, "cooldown set");
			career.Offer(player, 45, 2, 2, 0);
			Expect(player.Team == -1, "cooldown respected");
			for (int num6 = 0; num6 < 5; num6++)
			{
				career.Advance();
			}
			career.Offer(player, 45, 2, 2, 0);
			career.Advance();
			career.Advance();
			Expect(player.Team == 0 && career.Payroll(0) == num4 + 45, "free agent signed once");
			career.Offer(player, 45, 2, 2, 0);
			Expect(career.Payroll(0) == num4 + 45, "duplicate");
			Player player2 = career.Players.First((Player player3) => player3.Id == "lis");
			int num7 = career.Cash[0];
			int num8 = career.Payroll(1);
			int wage = (int)Math.Ceiling((double)career.MarketWage(player2) * 1.1);
			career.Offer(player2, wage, 2, 1, 0);
			Expect(player2.Team == 1, "club compensation");
			int num9 = 90 + career.RivalPremium(player2, 0);
			career.Offer(player2, wage, 2, 1, num9);
			Expect(player2.Team == 0 && career.Cash[0] == num7 - num9 && career.Payroll(1) == num8 - 40, "transfer");
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(career, path);
				Saves.Write(career, path);
				Career career2 = Saves.Read(path);
				Expect(career2.Day == 10 && career2.Payroll(0) == career.Payroll(0) && career2.Potential(career2.Players.First((Player player3) => player3.Id == "free-kruch")).Contains("скаута"), "save and load");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			Career away = Career.New(1);
			Expect(away.Scouts.Count == 1 && away.EmployedThrough(fast) == 30, "Severstal starter");
			away.Assign(away.Players[0], fast);
			away.Advance();
			away.Advance();
			string text2 = away.ReportTerms(away.Players[0]);
			Match match = Regex.Match(text2, "Ориентир скаута по окладу: (\\d+)–(\\d+)");
			int num10 = (int)Math.Ceiling((double)away.MarketWage(away.Players[0]) * 1.1);
			Expect(text2.Contains(away.Players[0].Wage + " млн") && text2.Contains("Ориентир скаута по компенсации") && match.Success && int.Parse(match.Groups[1].Value) <= num10 && int.Parse(match.Groups[2].Value) >= num10, "contract player salary and fee");
			Expect(Hockey.Styles.Select((string text4, int i) => away.VisibleFit(away.Players[0], i)).Distinct().Count() > 1, "all styles evaluated");
			away.AskStyle(3);
			Expect(away.Style == 3, "other coach adaptability");
			Career career3 = Career.New(0);
			career3.AskStyle(3);
			Expect(career3.Style == 0, "coach refusal");
			Career career4 = Career.New(0);
			career4.Reports.Add(new Report
			{
				PlayerId = "aim",
				ReadyDay = 0
			});
			career4.Reports.Add(new Report
			{
				PlayerId = "ata",
				ReadyDay = 3
			});
			career4.Reports.Add(new Report
			{
				PlayerId = "sev",
				ReadyDay = 3
			});
			career4.ImportLegacyReports();
			career4.ImportLegacyReports();
			Expect(career4.Reports[0].ReadyDay == 0 && career4.Reports[1].ReadyDay == 3 && career4.Reports[2].ReadyDay == 6, "legacy schedule stable on reload");
			Career career5 = Career.New(1);
			career5.Hire(fast);
			career5.Day = 29;
			career5.Assign(career5.Players[0], fast);
			Expect(career5.Reports.Count == 0, "contract covers observation");
			career5.Advance();
			career5.Hire(fast);
			Expect(career5.EmployedThrough(fast) == 60, "renew expired contract");
			career4.Journal.Add("03.08   Запрос штаба: тест");
			career4.Journal.Add("04.08   Подписан игрок.");
			career4.ImportLegacyJournal();
			career4.ImportLegacyJournal();
			Expect(career4.Inbox.Count == 2 && career4.Inbox.Last().Day == 2 && career4.News.Last().Day == 3, "legacy entries routed once");
			string prefix = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
			Func<int, string> func = (int i) => prefix + "-" + i + ".xml";
			Office form = new Office(func);
			try
			{
				form.Opacity = 0.0;
				form.ShowInTaskbar = false;
				form.Show();
				Application.DoEvents();
				TabControl tabControl = Children(form).OfType<TabControl>().Single();
				ComboBox comboBox = Children(form).OfType<ComboBox>().Single((ComboBox c) => c.Items.Contains("125%"));
				TabPage tabPage = tabControl.TabPages[0];
				Label label = tabPage.Controls.OfType<Label>().Single((Label l) => l.Text == "Мой состав");
				ComboBox comboBox2 = tabPage.Controls.OfType<ComboBox>().Single();
				string[] array = new string[4] { "85%", "100%", "125%", "150%" };
				for (int num11 = 0; num11 < array.Length; num11++)
				{
					string text3 = (string)(comboBox.SelectedItem = array[num11]);
					Application.DoEvents();
					Expect(!label.Bounds.IntersectsWith(comboBox2.Bounds) && comboBox2.SelectedItem.ToString() == "Все амплуа", "zoom keeps filter clear " + text3);
				}
				comboBox.SelectedItem = "100%";
				ScrollableControl scrollableControl = (ScrollableControl)tabControl.Parent.Parent;
				DockStyle dock = scrollableControl.Dock;
				scrollableControl.Dock = DockStyle.None;
				scrollableControl.Size = new Size(1040, 690);
				Application.DoEvents();
				int width = tabControl.Width;
				scrollableControl.Size = new Size(1480, 860);
				Application.DoEvents();
				Expect(tabControl.Width > width + 200, "large window expands content");
				scrollableControl.Size = new Size(830, 600);
				comboBox.SelectedItem = "150%";
				Application.DoEvents();
				Expect(tabControl.Width >= 1300 && ((ScrollableControl)tabControl.Parent.Parent).HorizontalScroll.Visible, "small window and zoom support scrolling");
				scrollableControl.Dock = dock;
				comboBox.SelectedItem = "100%";
				form.ClientSize = new Size(1040, 690);
				Application.DoEvents();
				ListView list = tabControl.TabPages[0].Controls.OfType<ListView>().Single();
				Expect(list.Items.Count == 24 && list.SelectedItems.Count == 1, "desktop roster selection");
				bool cardRead = false;
				form.BeginInvoke((Action)delegate
				{
					Form form2 = form.Desks.Single();
					ListView table = form2.Controls.OfType<ListView>().Single();
					cardRead = new string[5] { "Чтение линии передачи", "Контактность", "Грубость", "Склонность к стычкам", "Риск удаления" }.All((string text4) => table.Items.Cast<ListViewItem>().Any((ListViewItem item) => item.Text == text4 && item.SubItems[1].Text != "Нет оценки")) && table.Columns.Count == 4 && table.Groups.Count >= 4;
					form2.Close();
				});
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Характеристики").PerformClick();
				Application.DoEvents();
				Expect(cardRead, "grouped player skills with current and future ranges");
				tabControl.SelectedIndex = 7;
				Application.DoEvents();
				Expect(tabControl.SelectedTab.Controls.OfType<ListView>().Single().Items.Count == 24, "coach draws partial units");
				tabControl.SelectedIndex = 0;
				Application.DoEvents();
				Expect(!tabControl.SelectedTab.Controls.OfType<Button>().Any((Button b) => b.Text == "Протокол контрольного матча"), "automatic match sheet replaces manual roster action");
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Выбрать скаута").PerformClick();
				Application.DoEvents();
				Expect(tabControl.SelectedTab.Text == "Скауты", "scout navigation");
				Button button = Children(form).OfType<Button>().Single((Button b) => b.Text == "←");
				Button button2 = Children(form).OfType<Button>().Single((Button b) => b.Text == "→");
				button.PerformClick();
				Expect(tabControl.SelectedIndex == 0 && button2.Enabled, "back to roster");
				button2.PerformClick();
				Expect(tabControl.SelectedIndex == 5, "forward to assignment");
				button.PerformClick();
				tabControl.SelectedIndex = 4;
				Expect(!button2.Enabled, "new tab discards forward branch");
				button.PerformClick();
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Выбрать скаута").PerformClick();
				Button button3 = tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Рынок скаутов");
				Button button4 = tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Поручить наблюдение");
				ListBox listBox = tabControl.SelectedTab.Controls.OfType<ListBox>().Single();
				Expect(button4.Enabled && listBox.Items.Count == 1 && !listBox.Items.Contains(fast), "only hired scouts in assignment");
				Exception hiringError = null;
				form.BeginInvoke((Action)delegate
				{
					Form form2 = form.Desks.Single();
					try
					{
						ListView listView6 = Children(form2).OfType<ListView>().Single();
						listView6.Items.Cast<ListViewItem>().Single((ListViewItem x) => x.Tag == fast).Selected = true;
						Children(form2).OfType<Button>().Single().PerformClick();
					}
					catch (Exception ex)
					{
						hiringError = ex;
					}
					finally
					{
						form2.Close();
					}
				});
				button3.PerformClick();
				Application.DoEvents();
				if (hiringError != null)
				{
					throw hiringError;
				}
				listBox.SelectedItem = fast;
				button4.PerformClick();
				ListView listView = tabControl.SelectedTab.Controls.OfType<ListView>().Single();
				Expect(listView.Items.Count == 1 && listView.Items[0].Text == list.SelectedItems[0].Text && !button4.Enabled && Saves.Read(func(0)).Reports.Count == 1, "active assignments only");
				tabControl.SelectedIndex = 0;
				Application.DoEvents();
				Expect(Children(tabControl.TabPages[0]).OfType<Label>().Any((Label l) => l.Text.Contains("Потенциал:")) && Children(tabControl.TabPages[0]).OfType<PictureBox>().Single().Image != null, "desktop player card");
				tabControl.SelectedIndex = 1;
				Application.DoEvents();
				ListView listView2 = tabControl.SelectedTab.Controls.OfType<ListView>().Single();
				int num12 = Saves.Read(func(0)).Players.Count((Player player3) => player3.Team != 0);
				TextBox textBox = tabControl.SelectedTab.Controls.OfType<TextBox>().Single((TextBox t) => !t.ReadOnly);
				TabPage selectedTab = tabControl.SelectedTab;
				ComboBox[] source = selectedTab.Controls.OfType<ComboBox>().ToArray();
				ComboBox comboBox3 = source.Single((ComboBox b) => b.Items.Contains("Все амплуа"));
				ComboBox comboBox4 = source.Single((ComboBox b) => b.Items.Contains("Отбор"));
				ComboBox comboBox5 = source.Single((ComboBox b) => b.Items.Contains("Любой стиль"));
				NumericUpDown[] array2 = (from n in selectedTab.Controls.OfType<NumericUpDown>()
					where n.Maximum == 100m
					orderby n.Left
					select n).ToArray();
				comboBox3.SelectedItem = "Защитник";
				comboBox4.SelectedItem = "Отбор";
				array2[1].Value = 60m;
				array2[2].Value = 80m;
				comboBox5.SelectedIndex = 1;
				array2[0].Value = 65m;
				Career initial = Saves.Read(func(0));
				IOrderedEnumerable<string> second = from player3 in initial.Players
					where player3.Team != 0 && player3.Position == "Защитник" && initial.MeetsStyle(player3, 0, 65) && initial.FilterBand(player3, "Отбор")[0] >= 60 && initial.FilterBand(player3, "Отбор")[1] <= 80
					select player3.Id into i
					orderby i
					select i;
				Expect(listView2.Items.Count > 0 && (from ListViewItem row in listView2.Items
					select ((Player)row.Tag).Id into i
					orderby i
					select i).SequenceEqual(second), "combined visible market bounds");
				comboBox3.SelectedItem = "Вратарь";
				Expect(!comboBox4.Items.Contains("Отбор") && comboBox4.Items.Contains("Реакция"), "keeper-specific filters");
				selectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Сбросить").PerformClick();
				textBox.Text = "иванов";
				Expect(!listView2.Items.Cast<ListViewItem>().Any((ListViewItem item) => item.Text == "Иван Дроздов"), "surname query ignores fuzzy first-name matches");
				textBox.Text = "скаранов";
				Expect(listView2.Items.Cast<ListViewItem>().Any((ListViewItem item) => ((Player)item.Tag).Id == "sko"), "fuzzy market UI");
				textBox.Text = "неттакогоимени";
				Expect(listView2.Items.Count == 0, "empty market UI");
				textBox.Clear();
				Expect(listView2.Items.Count == num12 && listView2.Items.Cast<ListViewItem>().All((ListViewItem item) => ((Player)item.Tag).Team != 0), "market only external");
				listView2.Items.Cast<ListViewItem>().Single((ListViewItem item) => ((Player)item.Tag).Id == "free-kruch").Selected = true;
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "В список интересов").PerformClick();
				Expect(Saves.Read(func(0)).Watchlist.SequenceEqual(new string[1] { "free-kruch" }), "interest persists");
				tabControl.SelectedIndex = 6;
				Application.DoEvents();
				ListView listView3 = tabControl.SelectedTab.Controls.OfType<ListView>().Single();
				TextBox textBox2 = tabControl.SelectedTab.Controls.OfType<TextBox>().Single((TextBox t) => !t.ReadOnly);
				Expect(listView3.Items.Count == 1 && ((Player)listView3.Items[0].Tag).Id == "free-kruch", "manual shortlist independent of reports");
				textBox2.Text = "___";
				Expect(listView3.Items.Count == 0, "name filter");
				textBox2.Clear();
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Выбрать скаута").PerformClick();
				Expect(tabControl.SelectedIndex == 5 && button4.Enabled, "available hired scout chosen first");
				button4.PerformClick();
				listView.Items.Cast<ListViewItem>().Single((ListViewItem x) => ((Player)x.Tag).Id == "free-kruch").Selected = true;
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "К переговорам").PerformClick();
				Expect(tabControl.SelectedIndex == 1 && ((Player)listView2.SelectedItems[0].Tag).Id == "free-kruch", "approach scouted player directly");
				tabControl.SelectedTab.Controls.OfType<NumericUpDown>().Single((NumericUpDown n) => n.Minimum == 1m && n.Maximum == 300m).Value = 40m;
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Сделать предложение").PerformClick();
				Application.DoEvents();
				Button button5 = Children(form).OfType<Button>().Single((Button b) => b.Text == "Следующий день");
				button5.PerformClick();
				Expect(listView2.Items.Count == num12 - 1 && list.Items.Count == 25, "signed player moves across tabs");
				tabControl.SelectedIndex = 2;
				Application.DoEvents();
				ListView listView4 = tabControl.SelectedTab.Controls.OfType<ListView>().Single();
				ListViewItem listViewItem = listView4.Items.Cast<ListViewItem>().Single((ListViewItem item) => ((ClubMessage)item.Tag).Subject == "После подписания");
				listViewItem.Selected = true;
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Visible && b.Text == "Подтверждаю роль").PerformClick();
				Career career6 = Saves.Read(func(0));
				Expect(career6.Inbox.Single((ClubMessage m) => m.Subject == "После подписания").Resolution == "Подтверждаю роль", "private response persisted");
				tabControl.SelectedIndex = 3;
				Application.DoEvents();
				LinkLabel linkLabel = Children(tabControl.SelectedTab).OfType<LinkLabel>().Single();
				ComboBox comboBox6 = tabControl.SelectedTab.Controls.OfType<ComboBox>().Single();
				Expect(linkLabel.Text.Contains("Подписан") && !linkLabel.Text.Contains("подтвердить"), "public feed");
				LinkLabel.Link link = linkLabel.Links.Cast<LinkLabel.Link>().First((LinkLabel.Link l) => l.LinkData is Player && ((Player)l.LinkData).Id == "free-kruch");
				bool profileOpened = false;
				bool clubOpened = false;
				form.BeginInvoke((Action)delegate
				{
					Form profile = form.Desks.Single();
					profileOpened = profile.Text.Contains("Кручинин");
					Button button6 = profile.Controls.OfType<Button>().Single((Button b) => b.Text.StartsWith("Карточка клуба"));
					profile.BeginInvoke((Action)delegate
					{
						Form form2 = form.Desks.Single((Form f) => f != profile);
						clubOpened = form2.Text.Contains("СКА") && form2.Controls.OfType<ListView>().Single().Items.Cast<ListViewItem>().Any((ListViewItem i) => ((Player)i.Tag).Id == "free-kruch");
						form2.Close();
					});
					button6.PerformClick();
					Application.DoEvents();
					profile.Close();
				});
				ClickLink(linkLabel, link);
				Expect(!profileOpened, "single click leaves player link selected");
				DoubleLink424(linkLabel);
				Application.DoEvents();
				Expect(profileOpened && clubOpened, "news to player to current club and back");
				Children(form).OfType<Button>().Single((Button b) => b.Text == "Следующий день").PerformClick();
				Expect(comboBox6.Items.Count == 3 && !linkLabel.Text.Contains("Подписан"), "quiet day");
				comboBox6.SelectedIndex = 1;
				Expect(linkLabel.Text.Contains("Подписан"), "previous day");
				Children(form).OfType<Button>().Single((Button b) => b.Text == "Следующий день").PerformClick();
				tabControl.SelectedIndex = 5;
				Application.DoEvents();
				Expect(listView.Items.Count == 0, "finished observation leaves active table");
				tabControl.SelectedIndex = 6;
				Application.DoEvents();
				tabControl.SelectedTab.Controls.OfType<ComboBox>().Single().SelectedIndex = 1;
				Expect(listView3.Items.Count == 2 && listView3.Items.Cast<ListViewItem>().Any((ListViewItem x) => x.Text == list.Items[0].Text), "unmarked player and signed target in archive");
				listView3.Items.Cast<ListViewItem>().Single((ListViewItem x) => x.Text == list.Items[0].Text).Selected = true;
				Expect(tabControl.SelectedTab.Controls.OfType<TextBox>().Single((TextBox t) => t.ReadOnly).Text.Contains("Оклад"), "archived terms available");
				tabControl.SelectedTab.Controls.OfType<ComboBox>().Single().SelectedIndex = 0;
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Убрать из интересов").PerformClick();
				Expect(listView3.Items.Count == 0 && Saves.Read(func(0)).Watchlist.Count == 0, "remove saved interest");
				tabControl.SelectedIndex = 0;
				Application.DoEvents();
				Children(form).OfType<ComboBox>().Single((ComboBox c) => c.Items.Contains("СКА") && !(c.Parent is TabPage)).SelectedIndex = 1;
				Expect(list.Items.Count == 25 && list.Items.Cast<ListViewItem>().All((ListViewItem item) => ((Player)item.Tag).Team == 1), "desktop switch club");
				form.Close();
			}
			finally
			{
				if (form != null)
				{
					((IDisposable)form).Dispose();
				}
			}
			if (File.Exists(func(0)))
			{
				File.Delete(func(0));
			}
			Saves.Write(career4, func(0));
			XmlDocument xmlDocument = new XmlDocument();
			using (FileStream oldXml41 = File.Create(func(0))) new XmlSerializer(typeof(Career)).Serialize(oldXml41, career4);
                xmlDocument.Load(func(0));
			XmlNode xmlNode = xmlDocument.DocumentElement.SelectSingleNode("Watchlist");
			if (xmlNode != null)
			{
				xmlDocument.DocumentElement.RemoveChild(xmlNode);
			}
			xmlDocument.Save(func(0));
			using (Office office = new Office(func))
			{
				office.Opacity = 0.0;
				office.ShowInTaskbar = false;
				office.Show();
				Application.DoEvents();
				TabControl tabControl2 = Children(office).OfType<TabControl>().Single();
				tabControl2.SelectedIndex = 5;
				Application.DoEvents();
				ListView listView5 = tabControl2.SelectedTab.Controls.OfType<ListView>().Single();
				Expect(listView5.Items.Count == 1 && listView5.Items[0].Text == career4.Players.First((Player player3) => player3.Id == "ata").Name, "only current legacy assignment displayed");
				for (int num13 = 0; num13 < 3; num13++)
				{
					Children(office).OfType<Button>().Single((Button b) => b.Text == "Следующий день").PerformClick();
				}
				Expect(listView5.Items.Count == 1 && listView5.Items[0].Text == career4.Players.First((Player player3) => player3.Id == "sev").Name, "next legacy job becomes active");
				tabControl2.SelectedIndex = 6;
				Application.DoEvents();
				tabControl2.SelectedTab.Controls.OfType<ComboBox>().Single().SelectedIndex = 1;
				Expect(tabControl2.SelectedTab.Controls.OfType<ListView>().Single().Items.Count == 2, "legacy reports retained without an old watchlist");
			}
			File.Delete(func(0));
			Console.WriteLine("Passed: negotiation, scouting, tactics, budget, save/load and desktop smoke checks.");
		}

		private static void CheckManagement()
		{
			MatchOdds matchOdds = MatchOdds.Calculate(0.0);
			MatchOdds matchOdds2 = MatchOdds.Calculate(10.0);
			MatchOdds matchOdds3 = MatchOdds.Calculate(-10.0);
			Expect(Math.Abs(matchOdds.AwayWin - matchOdds.HomeWin) < 1E-10 && Math.Abs(1.0 - matchOdds2.AwayWin - matchOdds2.HomeWin - matchOdds2.Draw) < 1E-10, "probabilities sum to one");
			Expect(Math.Abs(matchOdds2.HomeWin - matchOdds3.AwayWin) < 1E-10 && matchOdds2.AwayWin > 0.24 && matchOdds2.HomeWin > 0.58, "neutral rink mirror and upsets");
			Career career = Career.New(0);
			career.PracticePlan[0] = 0;
			Player player = career.Players.Single((Player p) => p.Id == "free-kruch");
			career.Offer(player, 30, 2, 2, 0);
			career.Advance();
			career.Advance();
			for (int num = 0; num < 3; num++)
			{
				career.SaveFriendlyLineup(new string[1] { "aim" });
				career.Advance();
			}
			Expect(player.TrustOwner==50 && player.Usage42==null, "friendly sheets do not consume official opportunities");
            player.Usage42=new RoleUse42 { Club=0, Current=new IceWindow42{Games=9} };
            var sheet42=new PeriodGame { Home=0,Away=1,Day=career.Day,Stage=1,Period=3 };
            sheet42.Squad.Add(new MatchPlayer { Side=0,Id="aim",Played=true,IceSeconds=940 });
            career.RecordRoles42(sheet42);
            career.RecordRoles42(sheet42);
            ClubMessage m = career.Inbox.Single((ClubMessage clubMessage2) => clubMessage2.Subject == "Обещанная роль");
			Expect(player.TrustOwner == 48 && player.TrustCoach == 49 && player.RoleReview.Contains("выходов 0"), "promise assessed once in ten eligible games");
			career.Respond(m, "Поддержать выбор тренера");
			career.Respond(m, "Поддержать выбор тренера");
			Expect(player.TrustOwner == 48 && !string.IsNullOrEmpty(m.Resolution), "no repeated role penalty");
			while (career.Day < 10)
			{
				career.Advance();
			}
			ClubMessage clubMessage = career.Inbox.First((ClubMessage clubMessage2) => clubMessage2.Subject == "Предложение обмена");
			string take = clubMessage.OfferedId;
			string give = clubMessage.PlayerId;
			career.Respond(clubMessage, "Принять обмен");
			career.Respond(clubMessage, "Принять обмен");
			Expect(career.Players.Single((Player p) => p.Id == take).Team == 0 && career.Players.Single((Player p) => p.Id == give).Team == 1, "AI initiates atomic swap");
			Player goalie = career.Players.Single((Player p) => p.Id == "sam");
			career.Players.RemoveAll((Player p) => p.Team == 1 && p.Position == "Вратарь" && p != goalie);
			career.Offer(goalie, 60, 2, 1, 120);
			Expect(goalie.Team == 1, "last goalie protected");
			Player player2 = career.Players.Single((Player p) => p.Id == "free-panik");
			int num2 = player2.Attributes[0];
			Expect(career.SkillOutlook(player2, 0, false) == "Неизвестно", "unscouted market outlook hidden");
			while (career.Day < 17)
			{
				career.Advance();
			}
			Expect(career.Players.Any((Player x) => x.Team > 0 && x.Id.StartsWith("free")), "AI signs free agent on the competitive market");
			Career career2 = Career.New(0);
			foreach (int item in Hockey.Teams.Where((int t) => t > 1))
			{
				career2.OtherPayroll[item] += 950 - career2.Payroll(item);
			}
			for (int num3 = 0; num3 < 5; num3++)
			{
				career2.Advance();
			}
			Expect(career2.Players.Any((Player x) => x.Team == 1 && x.Id.StartsWith("free")), "opponent signs free agent without other bids");
			career.Day = 364;
			career.Advance();
			Expect(player2.Attributes[0] < num2, "ageing affects speed");
			Career career3 = Career.New(0);
			Player player3 = career3.Players.Single((Player p) => p.Id == "lis");
			Player player4 = career3.Players.Single((Player p) => p.Id == "aim");
			int num4 = career3.Cash.Sum();
			career3.ProposeSwap(player3, player4, 60);
			Expect(player3.Team == 0 && player4.Team == 1 && num4 == career3.Cash.Sum(), "human swaps with cash");
			string path = Path.Combine(Environment.CurrentDirectory, "KHL_2026-08-01_research.json");
			if (File.Exists(path))
			{
				using (ResearchBook root = new ResearchBook(path))
				{
					ListView listView = Children(root).OfType<ListView>().Single();
					ComboBox comboBox = Children(root).OfType<ComboBox>().Single();
					Expect(listView.Items.Count >= 600, "desktop league reference loaded");
					comboBox.SelectedItem = "Свободные агенты";
					Expect(listView.Items.Count == 8, "historical UFA separate from June");
					comboBox.SelectedItem = "НСА на 1 июня";
					Expect(listView.Items.Count == 327, "dated league register");
				}
			}
		}

		private static void CheckCoachBook()
		{
			Career career = Career.New(0);
			foreach (int team in Hockey.Teams)
			{
				CoachCard coachCard = career.HeadCard(team);
				Expect(coachCard.Name == Hockey.Coaches[team] && career.SystemFor(team) == coachCard.Preferred, "opening coach and system");
				Expect(coachCard.Sources.All((string s) => new Uri(s).Scheme == "https") && coachCard.Decision.Length > 25, "documented opening coach");
			}
			CoachCard coachCard2 = career.HeadCard(0);
			Player player = new Player();
			player.Overall = 80;
			player.BirthYear = 2004;
			Player p = player;
			Player player2 = new Player();
			player2.Overall = 80;
			player2.BirthYear = 2003;
			Player player3 = player2;
			Expect(coachCard2.GroupSkill(p, 2026) == coachCard2.Youth && coachCard2.GroupSkill(player3, 2026) == 75, "age boundary");
			CoachCard coachCard3 = career.HeadCard(Array.IndexOf(Hockey.Coaches, "Игорь Никитин"));
			player3.BirthYear = 1994;
			player3.Overall = 86;
			Expect(coachCard3.GroupSkill(player3, 2026) == (int)Math.Round((double)(coachCard3.Veterans + coachCard3.Stars) / 2.0), "veteran star combined once");
			player3.BirthYear = 0;
			Expect(coachCard3.GroupSkill(player3, 2026) == coachCard3.Stars, "unknown age preserves star status");
			Career career2 = Career.New(0);
			StaffCandidate signing = Career.Candidates.Single((StaffCandidate staffCandidate) => staffCandidate.Name == "Леонид Тамбиев");
			StaffContract staffContract = career2.StaffDeals.Single((StaffContract d) => d.Name == signing.Name);
			career2.TransferStaff(signing, staffContract.Club, career2.AskFee(signing, staffContract), signing.Price);
			Expect(career2.HeadCard(0).Name == signing.Name && career2.HeadCard(staffContract.Club) == null, "head moves with dossier");
			career.PracticePlan[0] = (career2.PracticePlan[0] = 2);
			Player first = career.Players.First((Player x) => x.Team == 0);
			Player player4 = career2.Players.Single((Player player5) => player5.Id == first.Id);
			first.BirthYear = (player4.BirthYear = 2005);
			first.Overall = (player4.Overall = 79);
			career.Advance();
			career2.Advance();
			Expect(first.PracticeProgress > player4.PracticeProgress && player4.PracticeProgress > 0.0, "same rookie benefits from youth coach on normal training day");
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(career2, path);
				Career career3 = Saves.Read(path);
				Expect(career3.HeadCard(0).Name == signing.Name && career3.HeadName(staffContract.Club) == career2.HeadName(staffContract.Club) && career3.HeadName(staffContract.Club) != signing.Name, "staff moves survive reload");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			Console.WriteLine("22 coach dossiers, opening systems, age and star overlap, training and coach transfer/reload verified.");
		}

		private static void CheckExpansion()
		{
			Career c = Career.New(3);
			IEnumerable<Player> players = c.Players.Where((Player p) => p.Team != 3);
			string[] array = new string[7] { "Голдобин", "голдоб", "Голдоьин", "Голдбоин", "Галдобен", "Голдобин Николай", "  голДоБин  николай  " };
			foreach (string text in array)
			{
				Expect(MarketSearch.Filter(players, text).First().Id == "goldobin", "market " + text);
			}
			Expect(!MarketSearch.Filter(players, "несуществующий").Any(), "empty result");
			Expect(MarketSearch.Filter(players, "Семин").First().Id == "semin", "accented surname");
			foreach (int home in Hockey.Teams)
			{
				List<Player> players2 = c.Players;
				Func<Player, bool> predicate = (Player p) => p.Team == home;
				List<Player> list = players2.Where(predicate).ToList();
				Expect(list.All((Player p) => p.Jersey > 0 && p.InjuryRisk > 0) && list.Select((Player p) => p.Jersey).Distinct().Count() == list.Count, "club jerseys");
				foreach (int item in Hockey.Teams.Where((int t) => t != home))
				{
					PeriodGame game = c.CreateMatch(home, item, new int[2]
					{
						c.SystemFor(home),
						c.SystemFor(item)
					}, new Player[2], true, 1234);
					int side;
					for (side = 0; side < 2; side++)
					{
						MatchPlayer[] array2 = IcePanel.OnIce(game, side);
						Expect(array2.Length == 6 && array2.Count((MatchPlayer p) => p.Defender) == 2 && array2.Count((MatchPlayer p) => p.Goalie) == 1, "opening shift");
						Expect(array2.All((MatchPlayer p) => c.Players.Single((Player x) => x.Id == p.Id).Team == game.TeamAt(side)), "correct club");
					}
					game.Step(60);
					Expect(game.AwayIceIds.SequenceEqual(from p in IcePanel.OnIce(game, 1)
						select p.Id), "live identities");
				}
			}
			Player keeper = c.DepthChart("Вратарь").First();
			keeper.ReturnDay = 3;
			int[] array3 = new int[2]
			{
				c.SystemFor(3),
				c.SystemFor(2)
			};
			PeriodGame periodGame = c.CreateMatch(3, 2, array3, new Player[2] { keeper, null }, true, 91);
			Expect(periodGame.Squad.All((MatchPlayer p) => p.Id != keeper.Id) && c.Profile(3, array3[0], keeper).Starter != keeper.Name, "injured keeper excluded");
			c.PlaySlice(periodGame, 70);
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(c, path);
				c = Saves.Read(path);
				periodGame = c.Games.Single();
				Expect(periodGame.Home == 3 && periodGame.Visitors == 2 && periodGame.ClockSeconds == 70 && c.Players.Count == (from r in LeagueData.ReadRows("LeaguePlayers.csv")
					select ForeignQuota.Key(new Player
					{
						Id = r[0]
					})).Distinct().Count() + AgentData.Rows.Count((KeyValuePair<string, string[]> r) => r.Value[13] == "0"), "four clubs survive reload");
				c.Advance();
				c.Advance();
				c.Advance();
				Expect(c.DepthChart("Вратарь").Any((Player p) => p.Id == keeper.Id), "return date");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			Career career = Career.New(2);
			int num2 = 0;
			PeriodGame periodGame2;
			do
			{
				career = Career.New(2);
				periodGame2 = career.CreateMatch(2, 3, new int[2] { 3, 2 }, new Player[2], true, num2++);
				while (periodGame2.Period < 3)
				{
					career.PlayPeriod(periodGame2);
				}
			}
			while (career.Injuries.Count == 0 && num2 < 100);
			Injury first = career.Injuries.First();
			Player unavailable = career.Players.Single((Player p) => p.Id == first.PlayerId);
			Expect(periodGame2.Squad.Any((MatchPlayer p) => p.Id == unavailable.Id && p.IceSeconds > 0), "only dressed players get hurt");
			int count = career.Injuries.Count;
			Expect(!career.PlayPeriod(periodGame2) && career.Injuries.Count == count, "no duplicate injury");
			try
			{
				Saves.Write(career, path);
				career = Saves.Read(path);
				career.Advance();
				unavailable = career.Players.Single((Player p) => p.Id == first.PlayerId);
				PeriodGame periodGame3 = career.CreateMatch(2, 3, new int[2] { 3, 2 }, new Player[2], true, 15);
				Expect(periodGame3.Squad.All((MatchPlayer p) => p.Id != unavailable.Id), "medical exclusion after reload");
				while (career.Day < first.ReturnDay)
				{
					career.Advance();
				}
				Expect(unavailable.ReturnDay == career.Day && !career.MissedWithInjury(unavailable, career.Day), "medical clearance");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			int num3 = 0;
			int num4 = 0;
			Career career2 = Career.New(0);
			PeriodGame periodGame4 = career2.CreateMatch(0, 1, new int[2] { 0, 1 }, new Player[2], true, 0);
			while (periodGame4.Period < 3)
			{
				periodGame4.NextPeriod();
			}
			Random random = new Random(1462);
			for (int num5 = 0; num5 < 2000; num5++)
			{
				foreach (MatchPlayer sk in periodGame4.Squad.Where((MatchPlayer p) => p.IceSeconds > 0))
				{
					List<Player> players3 = career2.Players;
					Predicate<Player> match = (Player x) => x.Id == sk.Id;
					Player player = players3.Find(match);
					Injury injury = Health.Draw(random, sk, player.InjuryRisk, 0);
					if (injury != null)
					{
						num3++;
						if (injury.ReturnDay - 1 > 21)
						{
							num4++;
						}
					}
				}
			}
			Expect(num3 > 320 && num3 < 600 && (double)num4 > (double)num3 * 0.15 && (double)num4 < (double)num3 * 0.36, "injury frequency and severity");
			Console.WriteLine("Medical sample with fixed ice time: {0} absences in 2000 matches, {1} over 21 days", num3, num4);
		}

		private static void Check026()
		{
			Career c = Career.New(0);
			c.BargainingSeed = 21;
			StaffCandidate[] source = Career.Candidates.Where((StaffCandidate p) => p.Origin != null).ToArray();
			Expect(source.Count((StaffCandidate p) => p.Origin == "НХЛ") == 32 && source.Count((StaffCandidate p) => p.Origin == "ВХЛ") == 30 && source.All((StaffCandidate p) => CoachCard.Find(p.Name) != null), "external clubs, coaches and dossiers");
			StaffCandidate staffCandidate = source.First((StaffCandidate p) => p.Origin == "НХЛ" && !c.CanApproach(p));
			int num = c.Cash[c.Club];
			c.HireOutside(staffCandidate, 999);
			Expect(num == c.Cash[c.Club] && c.HeadName(c.Club) != staffCandidate.Name, "relocation refusal");
			StaffCandidate staffCandidate2 = source.First((StaffCandidate p) => p.Origin == "ВХЛ");
			int num2 = c.RequestedStaffSalary(staffCandidate2);
			int num3 = c.OutsideFee(staffCandidate2);
			long start232=c.Money(c.Club);
			decimal exit232 = c.Exit23(c.Post23(c.Club,0));
			c.HireOutside(staffCandidate2, num2 - 1);
			Expect(c.Cash[c.Club] == num, "counteroffer is atomic");
			c.HireOutside(staffCandidate2, num2);
			c.HireOutside(staffCandidate2, num2);
			Expect(c.HeadName(c.Club) == staffCandidate2.Name && c.Money(c.Club) == start232 - StaffPay30.Cash(num2+num3+exit232) && c.HeadStyle(c.Club, 2) == CoachCard.Find(staffCandidate2.Name).Styles[2], "outside appointment once");
			int[] styles = new int[2]
			{
				c.SystemFor(0),
				c.SystemFor(1)
			};
			PeriodGame periodGame = c.CreateMatch(0, styles, new Player[2], true, 7741);
			while (periodGame.NextPeriod())
			{
			}
			c.ReviewDressingRoom(periodGame);
			int count = c.Relationships.Count;
			int num4 = c.Relationships.Sum((DressingBond b) => b.Games);
			c.ReviewDressingRoom(periodGame);
			Expect(count > 40 && num4 == c.Relationships.Sum((DressingBond b) => b.Games), "actual shifts and passes update once");
			DressingBond link = c.Relationships.First((DressingBond b) => !b.First.StartsWith("coach:") && !b.Second.StartsWith("coach:") && b.Value != 0);
			PeriodGame periodGame2 = c.CreateMatch(0, styles, new Player[2], true, 7741);
			MatchPlayer matchPlayer = periodGame2.Squad.First((MatchPlayer p) => p.Id == link.First);
			MatchPlayer to = periodGame2.Squad.First((MatchPlayer p) => p.Id == link.Second);
			Expect(Math.Abs(matchPlayer.PassAdjustment(to) - (double)link.Value * 0.0015) < 1E-05, "chemistry affects named receiver");
			Player skater = c.Players.First((Player p) => p.Team == 0 && p.Position != "Вратарь");
			skater.Role = Hockey.Roles[2];
			string text = c.HeadName(0);
			for (int num5 = 0; num5 < 5; num5++)
			{
				PeriodGame periodGame3 = new PeriodGame();
				periodGame3.Home = 0;
				periodGame3.Away = 1;
				periodGame3.Period = 3;
				periodGame3.MatchCoaches = new string[2]
				{
					text,
					c.HeadName(1)
				};
				PeriodGame m = periodGame3;
				c.ReviewDressingRoom(m);
			}
			ClubMessage m2 = c.Inbox.First((ClubMessage x) => x.PlayerId == skater.Id && x.Subject == "Разговор о работе с тренером");
			c.Respond(m2, "Согласовать пробу на три матча");
			DressingBond dressingBond = c.Bond(skater.Id, "coach:" + text);
			skater.ReturnDay = 1;
			c.ReviewDressingRoom(new PeriodGame
			{
				Home = 0,
				Away = 1,
				Period = 3,
				MatchCoaches = new string[2]
				{
					text,
					c.HeadName(1)
				}
			});
			Expect(dressingBond.ReviewGames == 3, "injury pauses promise");
			skater.ReturnDay = 0;
			for (int num6 = 0; num6 < 3; num6++)
			{
				PeriodGame periodGame4 = new PeriodGame();
				periodGame4.Home = 0;
				periodGame4.Away = 1;
				periodGame4.Period = 3;
				periodGame4.MatchCoaches = new string[2]
				{
					text,
					c.HeadName(1)
				};
				PeriodGame periodGame5 = periodGame4;
				periodGame5.Squad.Add(new MatchPlayer
				{
					Side = 0,
					Id = skater.Id,
					IceSeconds = 905,
					Played = true
				});
				c.ReviewDressingRoom(periodGame5);
			}
			Expect(dressingBond.ReviewGames == 0 && dressingBond.GoodGames == 3 && c.Inbox.Any((ClubMessage x) => x.Subject == "Итог разговора" && x.PlayerId == skater.Id), "fulfilled three-match promise");
			Player player = c.Players.First((Player p) => p.Team == 0 && p != skater);
			skater.BirthYear = 2006;
			player.BirthYear = 1990;
			c.LinkMentor(player, skater);
			c.LinkMentor(player, skater);
			Expect(c.Mentoring.Count == 1, "unique mentoring pair");
			c.PracticePlan[0] = 2;
			for (int num7 = 0; num7 < 5; num7++)
			{
				c.Advance();
			}
			Expect(c.Mentoring.Single().Sessions > 0, "mentoring through practice");
			PenaltyVisit penaltyVisit = periodGame.BoxVisits.First((PenaltyVisit b) => b.Released > b.Start + 5);
			Expect(periodGame.BoxAt(penaltyVisit.Side, penaltyVisit.Start + 5) == penaltyVisit && periodGame.BoxAt(penaltyVisit.Side, penaltyVisit.Released) != penaltyVisit, "replay penalty boundaries");
			PenaltyVisit penaltyVisit2 = periodGame.BoxVisits.FirstOrDefault((PenaltyVisit b) => b.Released < b.Start + 120);
			if (penaltyVisit2 != null)
			{
				Expect(periodGame.BoxAt(penaltyVisit2.Side, penaltyVisit2.Released) != penaltyVisit2, "goal releases penalty");
			}
			Form form = new Form();
			form.Size = new Size(850, 760);
			using (Form form2 = form)
			{
				MatchIceView matchIceView = new MatchIceView(c);
				matchIceView.Dock = DockStyle.Fill;
				using (MatchIceView matchIceView2 = matchIceView)
				{
					form2.Controls.Add(matchIceView2);
					form2.Show();
					matchIceView2.ShowShift(periodGame);
					Application.DoEvents();
					IcePanel icePanel = matchIceView2.Controls.OfType<IcePanel>().Single();
					RinkBoard rinkBoard = matchIceView2.Controls.OfType<RinkBoard>().Single();
					Expect(icePanel.Visible && rinkBoard.Visible && rinkBoard.Top >= icePanel.Bottom, "board below visible players");
					string environmentVariable = Environment.GetEnvironmentVariable("HOCKEY_BOARD_026");
					if (!string.IsNullOrEmpty(environmentVariable))
					{
						PeriodGame periodGame6 = c.CreateMatch(0, styles, new Player[2], true, 7741);
						while (periodGame6.Period < 3 && periodGame6.BoxAt(0, periodGame6.ClockSeconds) == null && periodGame6.BoxAt(1, periodGame6.ClockSeconds) == null)
						{
							periodGame6.Step(5, true);
						}
						matchIceView2.ShowShift(periodGame6);
						Application.DoEvents();
						using (Bitmap bitmap = new Bitmap(matchIceView2.Width, matchIceView2.Height))
						{
							matchIceView2.DrawToBitmap(bitmap, matchIceView2.ClientRectangle);
							bitmap.Save(environmentVariable, ImageFormat.Png);
						}
					}
					int height = icePanel.Height;
					c.CardsPercent = 65;
					matchIceView2.Arrange();
					Expect(icePanel.Height > height, "card resizing");
					c.BoardFirst = true;
					matchIceView2.Arrange();
					Expect(rinkBoard.Bottom <= icePanel.Top, "reorder board");
					c.HideTacticalBoard = true;
					matchIceView2.Arrange();
					Expect(!rinkBoard.Visible && icePanel.Visible, "hide board");
				}
			}
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(c, path);
				Career career = Saves.Read(path);
				Expect(career.CardsPercent == 65 && career.BoardFirst && career.Relationships.Count == c.Relationships.Count && career.HeadName(0) == text && !career.CanApproach(staffCandidate), "relationships, preferences and agent answer persist");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			Console.WriteLine("0.26: external market, transfer fees, chemistry, complaints, promise, penalty replay, layout and persistence passed.");
		}

		private static void Check027()
		{
			Career career = Career.New(0);
			Player player = career.Players.First((Player x) => x.Team == 0);
			Injury injury = new Injury();
			injury.PlayerId = player.Id;
			injury.Day = 0;
			injury.ReturnDay = 5;
			Injury injury2 = injury;
			int ceiling = player.Ceiling;
			career.RegisterInjury(player, injury2, new Random(1));
			Expect(ceiling == player.Ceiling && injury2.Reconditioning == 0, "minor injury recovery");
			Injury injury3 = new Injury();
			injury3.PlayerId = player.Id;
			injury3.Day = 0;
			injury3.ReturnDay = 80;
			Injury injury4 = injury3;
			int seed = Enumerable.Range(0, 100).First((int k) => new Random(k).NextDouble() < 0.2);
			career.RegisterInjury(player, injury4, new Random(seed));
			Expect(injury4.PotentialLoss > 0 && ceiling - player.Ceiling == injury4.PotentialLoss && player.RecoveryLoss == 1, "lasting injury");
			career.Day = injury4.ReturnDay - 1;
			career.Advance();
			Expect(player.RehabDays == 21, "post-clearance conditioning");
			double num = player.Efficiency();
			player.RehabDays = 0;
			Expect(num < player.Efficiency(), "conditioning changes match efficiency");
			Player player2 = career.Players.First((Player x) => x.Id == "free-kruch");
			player2.BirthYear = 2008;
			player2.NaturalFitness = 80;
			player2.PeakAge = 25;
			Expect(player2.AgingRate(2027, 0) > 0.0, "young skater progression");
			player2.BirthYear = 1990;
			double num2 = player2.AgingRate(2027, 0);
			player2.NaturalFitness = 56;
			Expect(num2 > player2.AgingRate(2027, 0) && player2.AgingRate(2027, 0) < player2.AgingRate(2027, 2), "fitness and skill-specific decline");
			Career career2 = Career.New(0);
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			double num6 = 0.0;
			double num7 = 0.0;
			for (int num8 = 0; num8 < 36; num8++)
			{
				PeriodGame m = career2.CreateMatch(0, new int[2]
				{
					num8 % 4,
					num8 / 4 % 4
				}, new Player[2], true, 7247 + num8 * 199);
				while (m.NextPeriod())
				{
				}
				for (int num9 = 0; num9 < 720; num9++)
				{
					int time = num9 * 5;
					PenaltyVisit[][] array = new PenaltyVisit[2][]
					{
						m.Serving(0, time),
						m.Serving(1, time)
					};
					if (array[0].Length + array[1].Length == 0)
					{
						continue;
					}
					double[] array2 = new double[2];
					for (int num10 = 0; num10 < 2; num10++)
					{
						int num11 = 12 + num10 * 18;
						int num12 = 0;
						double num13 = 28.0;
						double num14 = 0.0;
						for (int num15 = 0; num15 < 5; num15++)
						{
							int num16 = num11 + num15 * 3;
							int id = m.FrameValue(num9, num16);
							if (id != 255)
							{
								Expect(!array[num10].Any((PenaltyVisit v) => v.Player == m.Squad[id].Id), "penalized player off ice");
								num12++;
								double val = (double)(int)m.FrameValue(num9, num16 + 2) / 4.0;
								num13 = Math.Min(num13, val);
								num14 = Math.Max(num14, val);
							}
						}
						Expect(num12 == 5 - array[num10].Length, "strength in recorded frame");
						array2[num10] = num14 - num13;
					}
					int num17 = array[1].Length - array[0].Length;
					if (Math.Abs(num17) == 2)
					{
						num3++;
					}
					if (array[0].Length == 1 && array[1].Length == 1)
					{
						num4++;
					}
					int num18 = ((num17 <= 0) ? 1 : 0);
					int num19 = m.FrameValue(num9, 2);
					if (Math.Abs(num17) == 1 && array[num18].Length <= 0 && num19 != 255 && m.Squad[num19].Side == num18)
					{
						double num20 = (double)(int)m.FrameValue(num9, 0) / 4.0;
						if (!(((num18 == 0) ? num20 : (60.0 - num20)) < 42.0))
						{
							num6 += array2[num18];
							num7 += array2[1 - num18];
							num5++;
						}
					}
				}
			}
			Expect(num3 > 0 && num4 > 0 && num5 > 100 && num6 / (double)num5 > num7 / (double)num5 + 2.0, "actual shorthanded geometry");
			Console.WriteLine("0.27: {0} offensive-zone 5v4 possession frames. Width PP {1:F2} m; PK {2:F2} m. 5v3 frames {3}, 4v4 frames {4}.", num5, num6 / (double)num5, num7 / (double)num5, num3, num4);
		}

		private static void Check028()
		{
			Career c = Career.New(0);
			Expect(c.Players.All((Player p) => p.Id != "sim100435") && c.Players.Any((Player p) => p.Id == "sim100056"), "one registered Sam Anas");
			Expect(Hockey.Teams.All((int t) => c.Payroll(t) <= 950), "opening payroll fits the cap after salary assessment");
			Player player = c.Players.Single((Player p) => p.Id == "sim100079");
			Expect(player.Wage == 124 && c.CapCharge(player) == 100, "guaranteed commercial income distinct from cap charge");
			MatchPlayer matchPlayer = new MatchPlayer();
			matchPlayer.Id = "1";
			matchPlayer.Name = "А";
			matchPlayer.Played = true;
			matchPlayer.Goals = 1;
			matchPlayer.Assists = 2;
			MatchPlayer matchPlayer2 = matchPlayer;
			MatchPlayer matchPlayer3 = new MatchPlayer();
			matchPlayer3.Id = "2";
			matchPlayer3.Name = "Б";
			matchPlayer3.Played = true;
			matchPlayer3.Defender = true;
			matchPlayer3.Goals = 2;
			matchPlayer3.Assists = 1;
			MatchPlayer matchPlayer4 = matchPlayer3;
			PeriodGame periodGame = new PeriodGame();
			periodGame.Stage = 1;
			periodGame.Period = 3;
			PeriodGame periodGame2 = periodGame;
			periodGame2.Squad.AddRange(new MatchPlayer[2] { matchPlayer2, matchPlayer4 });
			PeriodGame periodGame3 = new PeriodGame();
			periodGame3.Stage = 2;
			periodGame3.Period = 3;
			PeriodGame periodGame4 = periodGame3;
			periodGame4.Squad.Add(new MatchPlayer
			{
				Id = "3",
				Name = "В",
				Played = true,
				Goals = 8
			});
			string[][] source = SeasonHonours.Rows(new PeriodGame[2] { periodGame2, periodGame4 }).ToArray();
			Expect(source.Single((string[] r) => r[0] == "Бомбардир")[1] == "А, Б" && source.Single((string[] r) => r[0] == "Снайпер")[1] == "Б", "regular season, ties and defensive award");
			PeriodGame periodGame5 = c.CreateMatch(0, new int[2] { 0, 2 }, new Player[2], true, 7261);
			periodGame5.Stage = 1;
			while (periodGame5.NextPeriod())
			{
			}
			PeriodGame periodGame6 = c.CreateMatch(0, new int[2] { 0, 2 }, new Player[2], true, 7261);
			periodGame6.Stage = 1;
			while (periodGame6.NextPeriod())
			{
			}
			periodGame5.MatchCoaches = new string[2] { "А", "Б" };
			periodGame6.MatchCoaches = new string[2] { "В", "Г" };
			string[][] array = CoachImpact.Rows(new PeriodGame[2] { periodGame5, periodGame6 }).ToArray();
			Expect(array.Length == 4 && array.All((string[] r) => double.Parse(r[1]) > 55.0 && Math.Abs(double.Parse(r[2])) < 0.001), "identical shifts have zero contextual coaching difference");
		}

		private static void Check029()
		{
			Career career = Career.New(0);
			Player p = career.Players.First((Player x) => x.Team == 0);
			double num = p.EfficiencyAt(7);
			p.Relocate(7);
			Expect(num < 0.98 && num == p.Efficiency() && p.ClockGap == 7.0, "seven eastbound zones, projected once");
			p.Relocate(6);
			Expect(p.ClockGap == 7.0 && Career.OvernightVenue(0, 7, new Fixture
			{
				Home = 6,
				Day = 3
			}, 0) == 6, "Far East road series");
			for (int num2 = 0; num2 < 7; num2++)
			{
				p.Acclimate();
			}
			p.Relocate(0);
			Expect(p.ClockGap == -7.0, "return after acclimatisation");
			p.Acclimate();
			Expect(p.ClockGap == -6.0, "rolling recovery");
			Player player = career.Players.First((Player x) => x.Team == 6);
			player.Relocate(0);
			player.Acclimate();
			player.Relocate(7);
			Expect(player.ClockGap == 1.0, "short westbound trip and immediate return");
			ClubAccount clubAccount = career.Accounts[0];
			int num3 = career.Capacity(0);
			ClubEntry clubEntry = career.Gate(0, 6, 40, 1, false);
			clubAccount.Ticket *= 3;
			Expect(career.Gate(0, 6, 40, 1, false).Crowd < clubEntry.Crowd && clubEntry.Crowd <= num3, "price elasticity and seat limit");
			clubAccount.Ticket /= 3;
			long num4 = career.Money(0);
			career.Invest(3);
			Expect(career.Money(0) == num4, "extension requires land");
			career.Invest(1);
			Expect(clubAccount.Plots == 0 && clubAccount.Work == 1, "land purchase pending");
			career.Day = clubAccount.Completion;
			career.CompleteWorks(0);
			career.Invest(3);
			Expect(career.Capacity(21) == num3, "construction in progress");
			career.Day = clubAccount.Completion;
			career.CompleteWorks(0);
			career.Day = 0;
			Expect(career.Capacity(21) == num3 + 750 && clubAccount.UsedPlots == 1, "shared venue and land use");
			long num5 = career.Money(0);
			career.Invest(3);
			Expect(career.Money(0) == num5, "cannot spend the same plot twice");
			PeriodGame periodGame = new PeriodGame();
			periodGame.Day = 40;
			periodGame.Home = 0;
			periodGame.Away = 6;
			periodGame.Stage = 1;
			periodGame.Period = 3;
			PeriodGame periodGame2 = periodGame;
			ClubEntry clubEntry2 = career.Gate(0, 6, 40, 1, false);
			using (ScoringTable scoringTable = new ScoringTable())
			{
				periodGame2.Squad.Add(new MatchPlayer
				{
					Id = "test",
					Side = 0,
					Played = true,
					Name = "Игрок",
					Goals = 1,
					Assists = 2
				});
				periodGame2.Squad.Add(new MatchPlayer
				{
					Id = "goalie",
					Side = 1,
					Played = true,
					Goalie = true,
					Name = "Вратарь",
					Saves = 27,
					Against = 3,
					IceSeconds = 3600
				});
				scoringTable.ShowSeason(new PeriodGame[1] { periodGame2 });
				DataGridView dataGridView = Children(scoringTable).OfType<DataGridView>().Single();
				Expect(dataGridView.Rows.Count == 1 && (double)dataGridView.Rows[0].Cells[5].Value == 3.0, "skater points");
				Children(scoringTable).OfType<ComboBox>().Single((ComboBox x) => x.Items.Count == 4).SelectedIndex = 3;
				Expect(dataGridView.Rows.Count == 1 && (double)dataGridView.Rows[0].Cells[6].Value == 90.0 && (double)dataGridView.Rows[0].Cells[7].Value == 3.0, "goalie percentage and GAA");
			}
			career.SettleGate(periodGame2);
			career.SettleGate(periodGame2);
			Expect(career.Money(0) == num5 + clubEntry2.Net && clubAccount.Journal.Count((ClubEntry j) => j.Capacity > 0) == 1, "one match receipt including fractional millions");
			career.Day = 40;
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(career, path);
				Career career2 = Saves.Read(path);
				career2.SettleGate(periodGame2);
				Expect(career2.Money(0) == career.Money(0) && career2.Capacity(21) == num3 + 750 && career2.Players.First((Player x) => x.Id == p.Id).ClockGap == -6.0, "finance and flight round trip");
				career.Accounts = null;
				Saves.Write(career, path);
				Career career3 = Saves.Read(path);
				Expect(career3.Accounts[0].Opened == 40 && career3.Cash[0] == career.Cash[0] && career3.Accounts[0].Journal.Count == 0, "start books once for legacy save");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(dir);
			try
			{
				using (Office office = new Office((int t) => Path.Combine(dir, t + ".xml")))
				{
					office.Opacity = 0.0;
					office.ShowInTaskbar = false;
					office.Show();
					Application.DoEvents();
					TabControl tabControl = Children(office).OfType<TabControl>().Single();
					tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage t) => t.Text == "Экономика");
					Application.DoEvents();
					TabPage selectedTab = tabControl.SelectedTab;
					ClubMap clubMap = Children(selectedTab).OfType<ClubMap>().Single();
					clubMap.SelectClub(7);
					Expect(clubMap.Selected == 7 && clubMap.Width > 200 && Children(selectedTab).OfType<Label>().Any((Label l) => l.Text.Contains("Хабаровск")), "interactive arena map");
					string[] array = new string[8] { "Продажи", "Инвестиции", "Финансы", "Переезды", "Стратегия", "Прогноз", "Болельщики и штаб", "Карта арен" };
					foreach (string name in array)
					{
						IEnumerable<Button> source = Children(selectedTab).OfType<Button>();
						Func<Button, bool> predicate = (Button b) => b.Text == name;
						source.Single(predicate).PerformClick();
						Application.DoEvents();
						if (name == "Продажи")
						{
							Expect(Children(selectedTab).OfType<Label>().Any((Label l) => l.Text == "Билет" && l.Height >= 18), "price captions visible");
							Expect(!Children(selectedTab).OfType<Button>().Any((Button l) => l.Text.Contains("расчётную цену")), "no recommended price");
							NumericUpDown numericUpDown = Children(selectedTab).OfType<NumericUpDown>().First();
							numericUpDown.Value = 1800m;
							Children(selectedTab).OfType<Button>().Single((Button b) => b.Text == "Применить цены и условия").PerformClick();
							Expect(Children(selectedTab).OfType<Label>().Any((Label l) => l.Text.Contains("1800 ₽")), "ticket price applied");
						}
						if (name == "Прогноз")
						{
							Expect(Children(selectedTab).OfType<ListView>().Count() == 2, "forecast and salaries");
						}
						if (name == "Стратегия")
						{
							Expect(Children(selectedTab).OfType<Button>().Any((Button x) => x.Text == "Подписать"), "commercial contract choices");
						}
						if (name == "Финансы" || name == "Переезды")
						{
							Expect(Children(selectedTab).OfType<ListView>().Any(), "office ledger accessible");
						}
					}
				}
			}
			finally
			{
				string[] files = Directory.GetFiles(dir, "*.xml");
				foreach (string path2 in files)
				{
					File.Delete(path2);
				}
				if (!Directory.EnumerateFileSystemEntries(dir).Any())
				{
					Directory.Delete(dir);
				}
			}
			Console.WriteLine("0.29: travel and returns, pricing, investment, ledger, saves and office pages passed.");
		}

		internal static void Check030()
		{
			Career career = Career.New(21);
			ClubAccount clubAccount = career.Accounts[21];
			Expect(ClubProfile.All.Length == Hockey.Clubs.Length, "profile for each participant");
			long num = career.Money(21);
			for (int i = 0; i < 4; i++)
			{
				career.Invest(i);
			}
			Expect(career.Money(21) == num && clubAccount.Work == -1 && !career.EventAllowed(21), "tenant cannot build or rent out the property");
			career.SignLease(1);
			career.SignLease(2);
			Expect(clubAccount.Lease == 1 && career.MatchRent(21) < career.MatchRent(21, 0) && career.Share(21) > career.Share(21, 0), "lease term fixed");
			career.ContractPartner(21, 1);
			career.ContractPartner(21, 2);
			Expect(clubAccount.ThroughSeason == 2028 && clubAccount.Agreement == 1, "three year sponsor");
			long[] array = career.Outlook(1.0);
			Expect(array.Length == 9 && career.Money(21) == num && clubAccount.Journal.Count == 0, "forecast is read only");
			career.Invest(4);
			career.Invest(4);
			Expect(clubAccount.Work == 4 && clubAccount.Shops == 0 && clubAccount.Journal.Count == 1, "one construction invoice");
			career.Borrow();
			career.Borrow();
			Expect(clubAccount.Debt == 120000000 && clubAccount.Journal.Count == 2, "no concurrent loans");
			array = career.Outlook(1.0);
			for (int j = 1; j <= 30; j++)
			{
				career.Advance();
			}
			Expect(clubAccount.Journal.Count((ClubEntry x) => x.Camp > 0) == 1 && clubAccount.Shops == 1 && clubAccount.Work == -1, "camp and project completion");
			Expect(clubAccount.Debt == 115000000 && clubAccount.Journal.Sum((ClubEntry x) => x.Interest) == 1200000, "credit first payment");
			Expect(clubAccount.PassCount > 0 && clubAccount.Journal.Count((ClubEntry x) => x.Passes > 0) == 1, "passes paid once");
			Expect(Math.Abs(array[8] - array[2] + clubAccount.Journal.Sum((ClubEntry x) => x.Passes) - career.Money(21)) <= 2, "preseason plan reconciles");
			int count = clubAccount.Journal.Count;
			career.FinanceDay();
			career.IssuePasses(21);
			Expect(clubAccount.Journal.Count == count, "daily jobs idempotent");
			ClubEntry clubEntry = career.Gate(21, 1, 40, 1, false);
			ClubEntry clubEntry2 = career.Gate(21, 1, 40, 1, false, null, 0.0);
			Expect(clubEntry2.Tickets == 0 && clubEntry2.Crowd == clubAccount.PassCount && clubEntry.Crowd <= clubEntry.Capacity, "reserved seats not resold");
			Expect(career.Gate(21, 1, 40, 2, false, null, 0.0).Crowd == 0, "regular pass excluded from playoffs");
			PeriodGame periodGame = new PeriodGame();
			periodGame.Day = 40;
			periodGame.Home = 21;
			periodGame.Away = 1;
			periodGame.Stage = 1;
			periodGame.Period = 3;
			PeriodGame match = periodGame;
			long num2 = career.Money(0);
			long num3 = career.Money(21);
			career.Day = 40;
			career.SettleGate(match);
			career.SettleGate(match);
			Expect(career.Money(21) - num3 == clubEntry.Net && career.Accounts[0].Journal.Last().Events == clubEntry.Rent + clubEntry.Settlement && career.Money(0) > num2, "tenant and operator settle once");
			career.DistributeFund();
			career.DistributeFund();
			Expect(career.Accounts.Sum((ClubAccount a) => a.Journal.Sum((ClubEntry e) => e.League)) == 2364825558u, "league pool conserved to one ruble");
			foreach (int team in Hockey.Teams)
			{
				career.Reconcile(team);
				Expect(career.Money(team) == (long)career.Accounts[team].OpeningMillions * 1000000L + career.Accounts[team].Journal.Sum((ClubEntry e) => e.Net), "club cash reconciled");
			}
			string tempFileName = Path.GetTempFileName();
			try
			{
				Saves.Write(career, tempFileName);
				Career career2 = Saves.Read(tempFileName);
				ClubAccount clubAccount2 = career2.Accounts[21];
				Expect(clubAccount2.Debt == clubAccount.Debt && clubAccount2.PassCount == clubAccount.PassCount && clubAccount2.Lease == 1 && clubAccount2.ThroughSeason == 2028 && career2.Money(21) == career.Money(21), "business state persists");
			}
			finally
			{
				File.Delete(tempFileName);
			}
			Console.WriteLine("0.30: leases, partners, pricing, debt, construction, forecast, payroll, revenue sharing and saves passed.");
		}

		private static void Check031()
		{
			Expect(Career.Sponsors.Length == 22 && Career.Sponsors.Count((string[] p) => int.Parse(p[3]) > 0) == 20, "sponsor references");
			Career c = Career.New(0);
			c.AudienceSeed = 145;
			ClubAccount b = c.Accounts[0];
			Fixture f = c.Schedule(c.SeasonYear).First((Fixture x) => x.Home == 0);
			c.Day = f.Day - 7;
			c.IssuePasses(0);
			c.FinanceDay();
			BoxOffice boxOffice = b.Orders.Single((BoxOffice x) => x.Day == f.Day);
			long revenue = boxOffice.Revenue;
			long[] first = c.Outlook(1.0);
			b.Ticket = 10000;
			Expect(revenue > 0 && first.SequenceEqual(c.Outlook(1.0)), "no advance price oracle");
			c.Day = f.Day - 3;
			c.FinanceDay();
			ClubEntry clubEntry = c.Gate(0, f.Away, f.Day, 1, false);
			Expect(clubEntry.Tickets >= revenue && b.Orders.First((BoxOffice x) => x.Day == f.Day).Revenue >= revenue && clubEntry.Crowd <= c.Capacity(0), "advance seats and receipts locked");
			long num = c.PartnerBase(0, b.Agreement);
			b.Loyalty = 99.0;
			Expect(c.PartnerBase(0, b.Agreement) == num, "sponsor guarantee frozen");
			long num2 = c.Money(0);
			c.Promote();
			c.Promote();
			Expect(num2 - c.Money(0) == 3000000, "one campaign");
			string tempFileName = Path.GetTempFileName();
			try
			{
				Saves.Write(c, tempFileName);
				Career career = Saves.Read(tempFileName);
				Expect(career.Gate(0, f.Away, f.Day, 1, false).Tickets == c.Gate(0, f.Away, f.Day, 1, false).Tickets, "box office replay stable");
			}
			finally
			{
				File.Delete(tempFileName);
			}
			Career career2 = ClubWithCapRoom();
			Player player = career2.Players.First((Player p) => p.Id == "free-kruch");
			int num3 = career2.Payroll(0);
			career2.Offer(player, 40, 2, 1, 0, 10);
			Expect(career2.SigningCharge(0) == 0 && career2.AgentOffers.Single().Signing == 0, "no payment before agreement");
			career2.Advance();
			career2.Advance();
			Expect(player.Team == 0 && career2.SigningCharge(0) == 0 && career2.Payroll(0) == num3 + 40 && career2.Accounts[0].Journal.Sum((ClubEntry e) => e.Signing) == 0, "salary alone under cap");
			Expect(!career2.Badges.BonusSignings.Contains(player.Id), "no bonus achievement");
			Player sk = c.Players.First((Player p) => p.Team == 0);
			Func<int, Injury> func = delegate(int level)
			{
				b.Medics = level;
				Injury injury3 = new Injury
				{
					PlayerId = sk.Id,
					Day = c.Day,
					ReturnDay = c.Day + 32
				};
				c.RegisterInjury(sk, injury3, new Random(0));
				return injury3;
			};
			Injury injury = func(0);
			Injury injury2 = func(2);
			Expect(injury2.ReturnDay < injury.ReturnDay && injury2.Reconditioning < injury.Reconditioning, "rehab and clearance");
			PeriodGame periodGame = new PeriodGame();
			periodGame.UnitMovement = true;
			periodGame.Home = 0;
			periodGame.Away = 20;
			periodGame.Day = c.Day;
			PeriodGame periodGame2 = periodGame;
			PenaltyVisit penaltyVisit = new PenaltyVisit();
			penaltyVisit.Side = 0;
			penaltyVisit.Released = 300;
			penaltyVisit.Minutes = 5;
			PenaltyVisit penaltyVisit2 = penaltyVisit;
			PenaltyVisit penaltyVisit3 = new PenaltyVisit();
			penaltyVisit3.Side = 0;
			penaltyVisit3.Released = 240;
			penaltyVisit3.Minutes = 4;
			PenaltyVisit penaltyVisit4 = penaltyVisit3;
			periodGame2.BoxVisits.AddRange(new PenaltyVisit[2] { penaltyVisit2, penaltyVisit4 });
			periodGame2.ReleasePenalty(35, 0);
			Expect(penaltyVisit4.Released == 155 && penaltyVisit2.Released == 300, "double minor shortened");
			periodGame2.ReleasePenalty(80, 0);
			periodGame2.ReleasePenalty(95, 0);
			Expect(penaltyVisit4.Released == 80 && penaltyVisit2.Released == 300, "major stays active");
			Expect(ArenaAudio.Audible(10) && !ArenaAudio.Audible(25) && !ArenaAudio.Audible(100), "high speed suppression");
			Expect(Broadcast.Fact(c, periodGame2, 0).Contains(Hockey.Clubs[0]) && Broadcast.Fact(c, periodGame2, 1).Contains(Hockey.Clubs[20]), "alternating teams");
			string[] array = "click close sign goal shot whistle".Split(' ');
			foreach (string text in array)
			{
				Expect(new FileInfo("Sound/" + text + ".mp3").Length > 1000, text);
			}
			Expect(Directory.GetFiles("Sound", "*.mp3").Length == 6, "only six sound effects in the build");
			CheckMedals();
			Console.WriteLine("0.31: 45 career and 5 profile conditions, resets, audio, facts, sales, sponsorship, bonus, penalties and rehab passed.");
		}

		private static void CheckMedals()
		{
			Career c = Career.New(0);
			ClubAccount clubAccount = c.Accounts[0];
			Expect(Career.Awards.Length == 76 && Career.Awards.Select((string[] a, int i) => int.Parse(a[0]) == i + 1).All((bool x) => x), "76 entries in order");
			string[][] awards = Career.Awards;
			foreach (string[] array in awards)
			{
				using (Bitmap bitmap = MedalArt.Puck(int.Parse(array[0]), array[3], true))
				{
					Expect(bitmap.Width == 84, array[1]);
				}
			}
			string tempFileName = Path.GetTempFileName();
			try
			{
				MedalProfile profile = new MedalProfile(tempFileName);
				c.NotifyAward = delegate(int id)
				{
					profile.Add(c, id);
				};
				c.PlayedForAwards(new PeriodGame
				{
					Home = 0,
					Away = 1,
					Day = 1,
					Period = 3,
					Score = new int[2] { 7, 0 }
				});
				Expect(!c.Badges.Earned.Contains(1), "exhibition excluded");
				for (int num2 = 1; num2 <= 68; num2++)
				{
					int num3 = ((num2 > 34) ? 1 : 0);
					PeriodGame periodGame = new PeriodGame();
					periodGame.Home = ((num3 != 0) ? 20 : 0);
					periodGame.Away = ((num3 == 0) ? 20 : 0);
					periodGame.Day = num2;
					periodGame.Stage = 1;
					periodGame.Period = 3;
					PeriodGame periodGame2 = periodGame;
					periodGame2.Score[num3] = 7;
					periodGame2.MatchPoints = new int[2];
					periodGame2.MatchPoints[num3] = 2;
					periodGame2.PowerGoals[num3] = 3;
					periodGame2.ShortGoals[num3] = 1;
					periodGame2.Shootout = num2 == 1;
					int overtimeSeconds;
					switch (num2)
					{
					default:
						overtimeSeconds = 0;
						break;
					case 2:
						overtimeSeconds = 60;
						break;
					case 1:
						overtimeSeconds = 300;
						break;
					}
					periodGame2.OvertimeSeconds = overtimeSeconds;
					if (num2 <= 2)
					{
						periodGame2.Score[1] = 6;
						periodGame2.MatchPoints[1] = 1;
					}
					if (num3 == 1)
					{
						periodGame2.Score[0] = 1;
						periodGame2.ShotLog.Add(new LocatedShot
						{
							Goal = true,
							Side = 0,
							Second = 200
						});
					}
					periodGame2.Squad.Add(new MatchPlayer
					{
						Side = num3,
						Goals = 3,
						Assists = 4
					});
					periodGame2.Squad.Add(new MatchPlayer
					{
						Side = num3,
						Goalie = true,
						Saves = 40
					});
					if (num3 == 0)
					{
						clubAccount.Journal.Add(new ClubEntry
						{
							Day = num2,
							Capacity = 100,
							Crowd = 100
						});
					}
					c.Games.Add(periodGame2);
					c.PlayedForAwards(periodGame2);
					c.PlayedForAwards(periodGame2);
				}
				Expect(c.Badges.Won == 68, "no duplicate result");
				c.Day = c.Schedule(c.SeasonYear).Last().Day;
				c.Series.Add(new CupSeries
				{
					Home = 0,
					Away = 3,
					Stage = 2,
					FirstDay = c.Day + 3
				});
				c.CheckSeasonAwards();
				c.Series.Clear();
				for (int num4 = 2; num4 <= 5; num4++)
				{
					CupSeries cupSeries = new CupSeries();
					cupSeries.Stage = num4;
					cupSeries.Home = 0;
					cupSeries.Away = num4;
					cupSeries.FirstDay = c.Day + 2;
					CupSeries cupSeries2 = cupSeries;
					for (int num5 = 0; num5 < 4; num5++)
					{
						cupSeries2.Winners.Add(0);
						c.Day += 2;
						c.Games.Add(new PeriodGame
						{
							Home = 0,
							Away = num4,
							Day = c.Day,
							Stage = num4,
							Period = 3,
							Score = new int[2] { 1, 0 }
						});
					}
					c.Series.Add(cupSeries2);
					c.CheckSeasonAwards();
				}
				c.Series.Clear();
				c.Series.Add(new CupSeries
				{
					Stage = 2,
					Home = 0,
					Away = 1,
					FirstDay = c.Day - 12,
					Winners = new List<int> { 1, 1, 1, 0, 0, 0, 0 }
				});
				c.CheckSeasonAwards();
				c.StaffDeals.RemoveAll((StaffContract s) => s.Club == 0 && s.Role == 0);
				c.StaffDeals.Add(new StaffContract
				{
					Club = 0,
					Role = 0,
					Name = "Андрей Разин"
				});
				c.TrackOffice();
				Player[] array2 = c.Players.Where((Player p) => p.Team == 0 && p.Position == "Нападающий").Take(4).ToArray();
				array2[0].Overall = 76;
				c.TrackDevelopment();
				array2[0].Overall = 90;
				c.TrackDevelopment();
				for (int num6 = 0; num6 < 3; num6++)
				{
					c.Acquisition(array2[num6], 32 + num6);
				}
				Player player = array2[3];
				player.Overall = 99;
				player.Wage = 140;
				player.Signed = true;
				c.Cash[1] = 1000;
				c.OtherPayroll[1] = -500;
				c.SellTo(player, 1);
				c.Cash[0] = 1000;
				clubAccount.Loyalty = 90.0;
				c.TrackOffice();
				c.PlayedForAwards(new PeriodGame
				{
					Day = c.Day,
					Home = 0,
					Away = 1,
					Stage = 1,
					Period = 3,
					Score = new int[2] { 1, 0 }
				});
				clubAccount.Debt = 1000000L;
				c.PayMonth(0);
				clubAccount.Work = 1;
				clubAccount.Completion = c.Day;
				c.CompleteWorks(0);
				c.Day = Career.August(c.SeasonYear + 1) - 1;
				c.CheckSeasonAwards();
				int[] array3 = Enumerable.Range(1, 45).Except(c.Badges.Earned).ToArray();
				Expect(array3.Length == 0, "missing awards " + string.Join(",", array3));
				int[] array4 = new int[2] { 1, 10 };
				foreach (int club in array4)
				{
					Career c2 = Career.New(club);
					profile.Add(c2, 1);
					profile.Add(c2, 26);
				}
				c.ResetAwards();
				Expect(c.Badges.Earned.Count == 0 && new MedalProfile(tempFileName).Has(50), "independent reset");
				Expect(Enumerable.Range(46, 5).All(profile.Has), "all five cross-career awards");
				c.Unlock(1);
				profile.Reset();
				Expect(c.Badges.Earned.Contains(1) && !new MedalProfile(tempFileName).Has(1), "profile cleared separately");
				c.Unlock(1);
				Expect(profile.Has(1), "win can be earned again");
				c.Unlock(4);
				profile.Reset();
				c.Unlock(4);
				Expect(profile.Has(4), "earn a shutout again after profile reset");
			}
			finally
			{
				File.Delete(tempFileName);
			}
		}

		private static void Preview032(Control panel, string file)
		{
			string environmentVariable = Environment.GetEnvironmentVariable("HOCKEY_PREVIEW_032");
			if (string.IsNullOrEmpty(environmentVariable))
			{
				return;
			}
			using (Bitmap bitmap = new Bitmap(panel.Width, panel.Height))
			{
				panel.DrawToBitmap(bitmap, new Rectangle(Point.Empty, panel.Size));
				bitmap.Save(Path.Combine(environmentVariable, file + ".png"), ImageFormat.Png);
			}
		}

		private static void Check032()
		{
			Career career = Career.New(0);
			Fixture next = career.Schedule(career.SeasonYear).First((Fixture f) => f.Home == 0);
			StaffCandidate staffCandidate = Career.Candidates.Last((StaffCandidate x) => x.Role == 5 && x.Native < 0);
			int num = career.Cash[0];
			career.SignStaff(staffCandidate);
			Expect(career.Cash[0] == num - staffCandidate.Price && career.AdvisorNote(next, 1).Contains(staffCandidate.Name), "advisor salary and advice");
			int ticket = career.Accounts[0].Ticket;
			int[] suggested;
			career.AdvisorNote(next, 1, out suggested);
			Expect(suggested.Length == 5 && suggested[0] >= 200 && suggested[0] <= 10000 && career.Accounts[0].Ticket == ticket, "advisor suggests five prices without changing sales");
			career.Day = 365;
			Expect(!career.AdvisorNote(next, 1).Contains(staffCandidate.Name), "expired advisor");
			career = Career.New(0);
			CupSeries cupSeries = new CupSeries();
			cupSeries.Stage = 5;
			cupSeries.Home = 20;
			cupSeries.Away = 0;
			cupSeries.FirstDay = 270;
			cupSeries.Winners = new List<int> { 0, 20, 0, 20, 0, 20 };
			CupSeries cupSeries2 = cupSeries;
			career.Series.Add(cupSeries2);
			PeriodGame periodGame = new PeriodGame();
			periodGame.Day = 282;
			periodGame.Stage = 5;
			periodGame.Period = 3;
			periodGame.Home = 20;
			periodGame.Away = 0;
			periodGame.OvertimeSeconds = 25;
			periodGame.Score = new int[2] { 5, 6 };
			periodGame.PeriodStart = new int[2] { 3, 0 };
			periodGame.UnitMovement = true;
			PeriodGame periodGame2 = periodGame;
			periodGame2.Squad.Add(new MatchPlayer
			{
				Side = 0,
				Shots = 35
			});
			periodGame2.Squad.Add(new MatchPlayer
			{
				Side = 1,
				Goals = 4,
				Assists = 1,
				Shots = 20
			});
			periodGame2.Squad.Add(new MatchPlayer
			{
				Side = 1,
				Goalie = true,
				Saves = 36
			});
			periodGame2.ShortGoals[1] = 1;
			periodGame2.PowerSeconds[1] = 120;
			periodGame2.BoxVisits.Add(new PenaltyVisit
			{
				Side = 1,
				Player = "1",
				Start = 15,
				Released = 135
			});
			periodGame2.BoxVisits.Add(new PenaltyVisit
			{
				Side = 1,
				Player = "2",
				Start = 30,
				Released = 150
			});
			career.PlayedForAwards(periodGame2);
			career.PlayedForAwards(new PeriodGame
			{
				Day = 283,
				Home = 20,
				Away = 0,
				Stage = 1,
				Period = 3,
				Score = new int[2] { 0, 1 },
				Shootout = true,
				Squad = 
				{
					new MatchPlayer
					{
						Side = 1,
						Goalie = true,
						Saves = 36
					}
				}
			});
			Expect(!career.Badges.Earned.Contains(53) && !career.Badges.Earned.Contains(58), "0:0 shootout is not a regulation/OT shutout win");
			career.PlayedForAwards(new PeriodGame
			{
				Day = 284,
				Home = 20,
				Away = 0,
				Stage = 1,
				Period = 3,
				Score = new int[2] { 0, 1 },
				Squad = 
				{
					new MatchPlayer
					{
						Side = 1,
						Goalie = true,
						Saves = 35
					}
				}
			});
			career.Accounts[0].Journal.Add(new ClubEntry
			{
				Day = 285,
				Capacity = 500,
				Crowd = 500
			});
			career.PlayedForAwards(new PeriodGame
			{
				Day = 285,
				Home = 0,
				Away = 20,
				Stage = 1,
				Period = 3,
				Score = new int[2] { 1, 0 }
			});
			cupSeries2.Winners.Add(0);
			career.Day = 282;
			for (int num2 = 0; num2 < 24; num2++)
			{
				career.Games.Add(new PeriodGame
				{
					Home = 0,
					Away = 20,
					Day = 282 - num2 * 2,
					Stage = 5,
					Period = 3,
					Score = new int[2] { 1, 0 }
				});
			}
			career.CheckSeasonAwards();
			career.Day = Career.August(career.SeasonYear + 1) - 1;
			career.Cash[0] = 400;
			career.CheckSeasonAwards();
			int[] array = Enumerable.Range(51, 15).Except(career.Badges.Earned).ToArray();
			Expect(array.Length == 0, "missing memes " + string.Join(",", array));
			career = Career.New(0);
			PeriodGame periodGame3 = career.CreateMatch(0, new int[2]
			{
				career.SystemFor(0),
				career.SystemFor(1)
			}, new Player[2], true, 7741);
			periodGame3.Step(5, true);
			Form form = new Form();
			form.Opacity = 0.0;
			form.ShowInTaskbar = false;
			using (Form form2 = form)
			{
				MatchIceView matchIceView = new MatchIceView(career);
				matchIceView.Dock = DockStyle.Fill;
				using (MatchIceView matchIceView2 = matchIceView)
				{
					form2.Controls.Add(matchIceView2);
					form2.Show();
					matchIceView2.ShowShift(periodGame3);
					IcePanel cards = matchIceView2.Controls.OfType<IcePanel>().Single();
					RinkBoard rinkBoard = matchIceView2.Controls.OfType<RinkBoard>().Single();
					int[] array2 = new int[6] { 320, 440, 535, 680, 850, 1220 };
					foreach (int num4 in array2)
					{
						int[] array3 = new int[4] { 85, 100, 125, 150 };
						foreach (int num6 in array3)
						{
							using (Font font = new Font("Segoe UI", (float)(9 * num6) / 100f))
							{
								int height;
								switch (num4)
								{
								default:
									height = 870;
									break;
								case 680:
									height = 580;
									break;
								case 440:
									height = 440;
									break;
								}
								form2.ClientSize = new Size(num4, height);
								matchIceView2.Font = font;
								int[] array4 = new int[3] { 20, 48, 80 };
								foreach (int num8 in array4)
								{
									bool[] array5 = new bool[2] { false, true };
									foreach (bool flag in array5)
									{
										career.CardsPercent = num8;
										career.BoardFirst = flag;
										matchIceView2.Arrange();
										Application.DoEvents();
										Expect(flag ? (rinkBoard.Bottom <= cards.Top) : (cards.Bottom <= rinkBoard.Top), "no ice view overlap");
										using (Bitmap bitmap = new Bitmap(cards.Width, cards.Height))
										{
											cards.DrawToBitmap(bitmap, cards.ClientRectangle);
										}
										Rectangle[] boxes = cards.Cells;
										Expect(!cards.VerticalScroll.Visible && boxes.All((Rectangle x) => cards.ClientRectangle.Contains(x)), "all portraits fit in one scroll surface");
										Expect(boxes.Length == 12 && boxes.All((Rectangle x) => boxes.Count((Rectangle y) => y.IntersectsWith(x)) == 1), "distinct ice cards");
										if (num8 == 48 && !flag && num6 == 125)
										{
											Preview032(matchIceView2, "match-" + num4);
										}
									}
								}
								matchIceView2.Font = Control.DefaultFont;
							}
						}
					}
				}
			}
			CheckInbox032();
			Console.WriteLine("0.32: 15 memes, advisor, 144 layouts, links, independent windows and persistent read state passed.");
		}

		private static void CheckInbox032()
		{
			string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
			Directory.CreateDirectory(root);
			Func<int, string> func = (int t) => Path.Combine(root, "club-" + t + ".xml");
			try
			{
				Career career = Career.New(0);
				string[] names = (from x in career.Players.Take(2)
					select x.Name).ToArray();
				career.Receive(career.HeadName(0), "Запрос на усиление", string.Join(" и ", names) + " • " + Hockey.Clubs[1], 0);
				Saves.Write(career, func(0));
				using (Office office = new Office(func))
				{
					office.Opacity = 0.0;
					office.ShowInTaskbar = false;
					office.Show();
					Application.DoEvents();
					TabControl tabControl = Children(office).OfType<TabControl>().Single();
					tabControl.SelectedIndex = 2;
					TabPage selectedTab = tabControl.SelectedTab;
					Application.DoEvents();
					ListView listView = selectedTab.Controls.OfType<ListView>().Single();
					listView.Items.Cast<ListViewItem>().First((ListViewItem x) => ((ClubMessage)x.Tag).Subject == "Запрос на усиление").Selected = true;
					Application.DoEvents();
					LinkLabel linkLabel = Children(selectedTab).OfType<LinkLabel>().First((LinkLabel x) => x.Text.Contains(names[0]));
					List<LinkLabel.Link> source = linkLabel.Links.Cast<LinkLabel.Link>().ToList();
					Expect(source.Any((LinkLabel.Link x) => x.LinkData is int) && source.Any((LinkLabel.Link x) => x.LinkData is StaffCandidate), "team and coach links");
					foreach (LinkLabel.Link item in source.Where((LinkLabel.Link x) => x.LinkData is Player).Take(2))
					{
						ClickLink(linkLabel, item);
						DoubleLink424(linkLabel);
					}
					Application.DoEvents();
					Expect(office.Enabled && office.Desks.Count == 2, "parallel profile windows");
					office.Desks[0].Close();
					Expect(office.Desks.Count == 1, "close first profile independently");
					selectedTab.Controls.OfType<Button>().Single((Button x) => x.Text == "Прочитать все").PerformClick();
					Expect(!selectedTab.Text.Contains("(") && Saves.Read(func(0)).Inbox.All((ClubMessage x) => x.Seen && string.IsNullOrEmpty(x.Resolution)), "read does not answer");
					tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Экономика");
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Продажи").PerformClick();
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Бюджет").PerformClick();
					Application.DoEvents();
					ListView listView2 = Children(tabControl.SelectedTab).OfType<ListView>().Single();
					Expect(listView2.Items.Count == 4, "four ticket strategies");
					Preview032(tabControl.SelectedTab, "budget039");
					ComboBox comboBox = Children(tabControl.SelectedTab).OfType<ComboBox>().Single((ComboBox x) => x.Items.Contains("Заполняемость"));
					comboBox.SelectedIndex = 2;
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Сохранить режим").PerformClick();
					Application.DoEvents();
					Expect(Saves.Read(func(0)).Accounts[0].PricePlan == 2, "policy saved");
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Продажи").PerformClick();
					Application.DoEvents();
					ComboBox comboBox2 = Children(office).OfType<ComboBox>().Single((ComboBox b) => b.Items.Contains("125%"));
					int[] array = new int[4] { 0, 2, 3, 1 };
					for (int num = 0; num < array.Length; num++)
					{
						int num2 = (comboBox2.SelectedIndex = array[num]);
						Application.DoEvents();
						Preview032(tabControl.SelectedTab, "sales-" + num2);
					}
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text.Contains("Рынок штаба")).PerformClick();
					Application.DoEvents();
					Form form = office.Desks.Last();
					ListView listView3 = Children(form).OfType<ListView>().Single();
					Expect(listView3.Items.Count == 3 + Hockey.Clubs.Length - 1 && listView3.Items.Cast<ListViewItem>().All((ListViewItem r) => ((StaffCandidate)r.Tag).Role == 5), "advisors and transferable directors");
					NumericUpDown[] array2 = Children(form).OfType<NumericUpDown>().ToArray();
					array2[3].Value = 6m;
					Expect(listView3.Items.Count >= 2 && listView3.Items.Cast<ListViewItem>().All((ListViewItem r) => ((StaffCandidate)r.Tag).Price <= 6), "salary constraint");
					string text = listView3.Items[0].Text;
					Children(form).OfType<TextBox>().Single((TextBox x) => !x.ReadOnly && x.Parent is FlowLayoutPanel).Text = text;
					Expect(listView3.Items.Count == 1, "staff search");
					Preview032(form, "staff");
					listView3.Items[0].Selected = true;
					Children(form).OfType<Button>().Single((Button b) => b.Text.StartsWith("Заключить контракт")).PerformClick();
					Application.DoEvents();
					Button button = Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Подставить цены советника");
					int shirt = Saves.Read(func(0)).Accounts[0].Shirt;
					button.PerformClick();
					Expect(Saves.Read(func(0)).Accounts[0].Shirt == shirt, "suggestions remain a preview");
					Preview032(tabControl.SelectedTab, "advisor");
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Применить цены и условия").PerformClick();
					Expect(Saves.Read(func(0)).Accounts[0].Shirt != shirt, "confirmed advisor prices persist");
					tabControl.SelectedIndex = 0;
					Children(office).OfType<Button>().Single((Button x) => x.Text == "Карьера").PerformClick();
					Application.DoEvents();
					Form form2 = office.Desks.Last();
					Children(form2).OfType<Button>().Single((Button x) => x.Text == "Настройки страницы").PerformClick();
					Application.DoEvents();
					Expect(form2.IsDisposed && office.Enabled && form.Visible, "page settings close career, keep staff market");
					Form root2 = office.Desks.Last();
					string[] array3 = new string[3] { "→", "Скрыть / показать", "Сбросить" };
					foreach (string caption in array3)
					{
						Children(root2).OfType<Button>().Single((Button x) => x.Text == caption).PerformClick();
					}
					office.Close();
					Expect(office.Desks.Count == 0, "main closes with profiles open");
				}
			}
			finally
			{
				Directory.Delete(root, true);
			}
		}

		private static void Check033()
		{
			Career career = ClubWithCapRoom();
			career.BargainingSeed = 717171;
			Player[] array = (from x in career.ProspectClass()
				orderby x.Overall
				select x).ToArray();
			Expect(array.Length == 6 && array.Select((Player p) => p.Id).SequenceEqual(from p in career.ProspectClass()
				orderby p.Overall
				select p.Id), "fixed six prospects");
			int num = career.Payroll(0);
			int count = career.Players.Count;
			career.OtherPayroll[0] += 950 - num;
			career.PickRookie(array[0].Id);
			Expect(career.DraftYear == 0 && career.Players.Count == count && !career.Badges.Earned.Contains(75), "draft blocked at salary cap");
			career.OtherPayroll[0] -= 950 - num;
			career.PickRookie(array[0].Id);
			career.PickRookie(array[2].Id);
			Player pick = career.Players.Last();
			Expect(career.Payroll(0) == num + 3 && career.Players.Count == count + 1 && pick.Id == array[0].Id && pick.Jersey > 0 && pick.Familiarity.Length == 4, "one signed rookie");
			Player player = career.Players.First((Player x) => x.Team == 0 && x != pick);
			player.BirthYear = 1991;
			career.LinkMentor(player, pick);
			career.PracticePlan[0] = 2;
			for (int num2 = 0; num2 < 20; num2++)
			{
				career.Advance();
			}
			Expect(career.Mentoring.Single().Sessions >= 10 && career.Badges.Earned.Contains(73), "ten mentoring sessions");
			string text = career.HeadName(0);
			career.Receive(pick.Name, "Разговор о работе с тренером", text, career.Day);
			ClubMessage clubMessage = career.Inbox.Last();
			clubMessage.CoachAtIssue = text;
			clubMessage.PlayerId = pick.Id;
			career.Respond(clubMessage, "Отстранить главного тренера");
			Expect(career.HeadName(0) != text && !string.IsNullOrEmpty(clubMessage.Resolution), "dismissal from complaint");
			string tempFileName = Path.GetTempFileName();
			try
			{
				string[] second = (from p in career.Players.Concat(career.Farm)
					select p.Id into id
					orderby id
					select id).ToArray();
				Saves.Write(career, tempFileName);
				career = Saves.Read(tempFileName);
				career.PickRookie(array[0].Id);
				Expect(career.DraftPick == pick.Id && (from p in career.Players.Concat(career.Farm)
					select p.Id into id
					orderby id
					select id).SequenceEqual(second), "draft persists after reload");
				career.Advance();
			}
			finally
			{
				File.Delete(tempFileName);
			}
			career.Accounts[0].Journal.Add(new ClubEntry
			{
				Day = 40,
				Investment = 15000000L
			});
			PeriodGame periodGame = new PeriodGame();
			periodGame.Day = 42;
			periodGame.Stage = 1;
			periodGame.Period = 3;
			periodGame.Home = 0;
			periodGame.Away = 1;
			periodGame.Score = new int[2] { 2, 1 };
			periodGame.OvertimeSeconds = 18;
			PeriodGame periodGame2 = periodGame;
			periodGame2.Squad.Add(new MatchPlayer
			{
				Id = "ace",
				Side = 0,
				Goals = 2,
				Shots = 2
			});
			periodGame2.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Side = 1,
				Second = 200
			});
			periodGame2.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Side = 0,
				Shooter = "ace",
				Second = 3580
			});
			periodGame2.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Side = 0,
				Shooter = "ace",
				Second = 3618
			});
			career.PlayedForAwards(periodGame2);
			PeriodGame periodGame3 = new PeriodGame();
			periodGame3.Day = 46;
			periodGame3.Stage = 1;
			periodGame3.Period = 3;
			periodGame3.Home = 0;
			periodGame3.Away = 1;
			periodGame3.Score = new int[2] { 7, 1 };
			PeriodGame periodGame4 = periodGame3;
			for (int num3 = 1; num3 <= 7; num3++)
			{
				periodGame4.ShotLog.Add(new LocatedShot
				{
					Goal = true,
					Side = 0,
					Second = num3 * 400,
					Zone = ((num3 != 7) ? 2 : 0)
				});
			}
			career.PlayedForAwards(periodGame4);
			career.Acquisition(pick, 33, 1);
			career.PlayedForAwards(new PeriodGame
			{
				Day = 51,
				Stage = 2,
				Period = 3,
				Home = 1,
				Away = 0,
				Score = new int[2] { 0, 1 },
				OvertimeSeconds = 1205,
				Squad = 
				{
					new MatchPlayer
					{
						Side = 1,
						Id = pick.Id,
						Goals = 1,
						Shots = 2
					}
				}
			});
			Expect(!Enumerable.Range(66, 10).Except(career.Badges.Earned).Any(), "ten game references");
			Image[] array2 = MedalArt.Sheets();
			try
			{
				Expect(array2.All((Image x) => x != null), "all illustrated sources");
				for (int num4 = 51; num4 <= Career.Awards.Length; num4++)
				{
					using (Bitmap bitmap = MedalArt.Icon(num4, "", true, array2, 200))
					{
						Expect(bitmap.GetPixel(0, 0).A == 0 && bitmap.GetPixel(100, 100).A == byte.MaxValue, "puck clipping");
					}
				}
			}
			finally
			{
				Image[] array3 = array2;
				foreach (Image image in array3)
				{
					if (image != null)
					{
						image.Dispose();
					}
				}
			}
			CheckClosingDay();
			Console.WriteLine("0.33: ten awards, draft cap, reloading, mentor, head coach and artwork passed.");
		}

		private static void CheckClosingDay()
		{
			string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(root);
			Func<int, string> func = (int t) => Path.Combine(root, "club-" + t + ".xml");
			try
			{
				Career career = ClubWithCapRoom();
				career.BargainingSeed = 717171;
				while (career.Day < 34)
				{
					career.Advance();
				}
				Saves.Write(career, func(0));
				using (Office office = new Office(func))
				{
					office.Opacity = 0.0;
					office.ShowInTaskbar = false;
					office.Show();
					Application.DoEvents();
					Button button = Children(office).OfType<Button>().Single((Button b) => b.Text == "Выпускники школы");
					button.PerformClick();
					Application.DoEvents();
					Form form = office.Desks.Single();
					ListView listView = Children(form).OfType<ListView>().Single();
					Expect(listView.Items.Count == 6, "draft grid");
					listView.Items[0].Selected = true;
					Preview032(form, "draft");
					Children(form).OfType<Button>().Single().PerformClick();
					Expect(Saves.Read(func(0)).DraftYear == 2026, "selection saved");
					Children(office).OfType<Button>().Single((Button b) => b.Text == "Следующий день").PerformClick();
					Expect(office.busyDesk != null && !office.busyDesk.Modal && office.Enabled && form.Enabled, "live match independent title bars");
                    var tabs14=Children(office).OfType<TabControl>().First(x=>x.TabPages.Count>5);
                    Expect(tabs14.Enabled && listView.Enabled,"live match content enabled");
                    tabs14.SelectedIndex=1;
                    listView.Items[2].Selected=true;
                    Expect(tabs14.SelectedIndex==1 && listView.Items[2].Selected,"live match tab and list input");
					form.Close();
					office.Close();
					WaitForDay(office);
					Application.DoEvents();
					Expect(office.IsDisposed && office.Desks.Count == 0, "main closes during official game");
					Career career2 = Saves.Read(func(0));
					Expect(career2.Day == 35 && career2.Games.Count((PeriodGame m) => m.Stage == 1) == 6 && career2.Games.All((PeriodGame m) => m.Period == 3), "closing safely commits the whole matchday");
				}
			}
			finally
			{
				Directory.Delete(root, true);
			}
		}

		private static void Check034()
		{
			Career c = Career.New(0);
			string[][] array = LeagueData.ReadRows("ForeignPlayers.csv");
			string[][] array2 = array;
			foreach (string[] r in array2)
			{
				if (r[4] != "")
				{
					Player alias = new Player
					{
						Id = r[0]
					};
					Expect(!c.Players.Any((Player x) => x.Id == r[0]) && c.Players.Any((Player x) => x.Id == ForeignQuota.Key(alias) && c.IsForeign(alias) == c.IsForeign(x)), "legacy alias " + r[1]);
				}
				else
				{
					Player player = c.Players.Single((Player x) => x.Id == r[0]);
					Expect(player.Name == r[1] && c.IsForeign(player) == (r[3] == "1"), "status " + r[1] + " / " + player.Name);
				}
			}
			Expect(c.ClubForeign().Count() == 4 && Career.New(1).ClubForeign().Count() == 3, "opening status");
			Expect(!c.IsForeign(c.Players.Single((Player x) => x.Id == "sapego")), "Belarus exemption");
			Expect(!ForeignQuota.Counts(c.Players.Single((Player x) => x.Id == "sim100065"), 2027), "next-season status");
			foreach (int team in Hockey.Teams)
			{
				MatchSelection matchSelection = c.SelectSquad(team, c.SystemFor(team), null);
				Expect(ForeignQuota.Applies(team) == (team != 8 && team != 9 && team != 21), "club exemption");
				Expect(!ForeignQuota.Applies(team) || (matchSelection.All.Count(c.IsForeign) <= 5 && matchSelection.Keepers.Count(c.IsForeign) <= 1), "opening quota");
				Expect(matchSelection.All.Select(ForeignQuota.Key).Distinct().Count() == matchSelection.All.Count(), "unique squad");
			}
			Player player2 = c.Players.Single((Player p) => p.Id == "sim100042");
			Player player3 = c.Players.Single((Player p) => p.Id == "sim100260");
			player2.Team = 0;
			Expect(!c.CanRegister(0, player3) && c.CanRegister(0, player3, player2) && c.CanRegister(9, player3), "keeper sign and swap");
			Expect(c.Offer(player3, 50, 2, 1, 25) == "В основной команде уже есть вратарь-легионер. Допускается только один.", "keeper offer");
			player3.Team = 0;
			foreach (Player item in c.Players.Where((Player p) => p.Team == 0 && !c.IsForeign(p)))
			{
				item.ReturnDay = c.Day + 1;
			}
			foreach (Player item2 in c.Players.Where((Player p) => p.Team == 4 && c.IsForeign(p)))
			{
				item2.Team = 0;
			}
			c.NextStartingGoalie = player2.Id;
			MatchSelection matchSelection2 = c.ClubSelection();
			Expect(matchSelection2.All.Count() == 5 && matchSelection2.Keepers.Single() == player2, "forced goalie and four skaters");
			PeriodGame periodGame = c.CreateMatch(1, 0, new int[2]
			{
				c.SystemFor(1),
				c.Style
			}, new Player[2] { null, player2 }, true, 7);
			Expect((from p in periodGame.Squad
				where p.Side == 1
				select p.Id into x
				orderby x
				select x).SequenceEqual(from p in matchSelection2.All
				select p.Id into x
				orderby x
				select x), "live roster");
			Player player4 = c.Players.First((Player p) => p.Team == 0 && p.Position == "Вратарь" && !c.IsForeign(p));
			player4.ReturnDay = c.Day;
			c.NextStartingGoalie = player4.Id;
			matchSelection2 = c.ClubSelection();
			Expect(matchSelection2.Keepers.First() == player4 && matchSelection2.Keepers.Count(c.IsForeign) == 1 && matchSelection2.Skaters.Count() == 4, "backup counted");
			foreach (Player item3 in c.Players.Where((Player x) => x.Team == 0 && !c.IsForeign(x)))
			{
				item3.ReturnDay = c.Day;
			}
			matchSelection2 = c.ClubSelection();
			Expect(matchSelection2.All.Count() == 20 && matchSelection2.All.Count(c.IsForeign) <= 5 && matchSelection2.Keepers[0] == player4, "full bench after recovery");
			foreach (Player item4 in c.Players.Where((Player x) => x.Team == 0))
			{
				item4.Team = 8;
			}
			foreach (Player item5 in c.Players.Where((Player x) => x.Team == 8 && x.Position == "Вратарь" && !c.IsForeign(x)))
			{
				item5.ReturnDay = c.Day + 1;
			}
			MatchSelection matchSelection3 = c.SelectSquad(8, c.SystemFor(8), player2);
			Expect(matchSelection3.Keepers.Count(c.IsForeign) == 2 && matchSelection3.All.Count(c.IsForeign) > 5, "no quota outside Russia");
			string dir = Path.Combine(Path.GetTempPath(), "quota-" + Guid.NewGuid());
			Directory.CreateDirectory(dir);
			try
			{
				Func<int, string> func = (int t) => Path.Combine(dir, "club-" + t + ".xml");
				Saves.Write(Career.New(0), func(0));
				using (Office office = new Office(func))
				{
					office.Opacity = 0.0;
					office.ShowInTaskbar = false;
					office.Show();
					Application.DoEvents();
					TabControl tabControl = Children(office).OfType<TabControl>().Single();
					tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Мой состав");
					Application.DoEvents();
					Preview032(tabControl.SelectedTab, "roster036");
					ListView listView = Children(tabControl.SelectedTab).OfType<ListView>().Single();
					Expect(listView.Items.Cast<ListViewItem>().Count((ListViewItem listViewItem) => listViewItem.SubItems[1].Text == "Легионер") == 4, "highlighted roster status");
					Expect(Children(tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Тренерский штаб")).OfType<Button>().Any((Button b) => b.Text == "Легионеры"), "staff link restored");
					listView.Items.Cast<ListViewItem>().First((ListViewItem listViewItem) => ((Player)listViewItem.Tag).Id == "plotnikov").Selected = true;
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Характеристики").PerformClick();
					Application.DoEvents();
					Form form = office.Desks.Single();
					Expect(Children(form).OfType<TextBox>().Any((TextBox b) => b.Text.Contains("капитана")), "captain context");
					Preview032(form, "traits036");
					form.Close();
					tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Тренерский штаб");
					Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Легионеры").PerformClick();
					Application.DoEvents();
					Form f = office.Desks.Single();
					ListView listView2 = Children(f).OfType<ListView>().Single();
					Expect(listView2.Items.Count == 4 && listView2.Items.Cast<ListViewItem>().All((ListViewItem listViewItem) => listViewItem.Tag is Player), "foreign list");
					Preview032(f, "foreign");
					listView2.Items[0].Selected = true;
					Children(f).OfType<Button>().Single().PerformClick();
					Application.DoEvents();
					Form form2 = office.Desks.Single((Form x) => x != f);
					Expect(Children(form2).OfType<TextBox>().Any((TextBox b) => b.Text.Contains("Легионер · ")), "foreign card");
					f.Close();
					Expect(form2.Visible && office.Enabled, "independent foreign profile");
					form2.Close();
				}
			}
			finally
			{
				Directory.Delete(dir, true);
			}
			Console.WriteLine("0.34: " + array.Length + " statuses, " + ForeignQuota.Unique(c.Players.Where(c.IsForeign)).Count() + " unique imports, 22 clubs, quotas, profile and roster passed.");
		}

		private static PeriodGame Fixture035(int day)
		{
			PeriodGame periodGame = new PeriodGame();
			periodGame.Day = day;
			periodGame.Home = 0;
			periodGame.Away = 20;
			periodGame.Period = 3;
			periodGame.Stage = 1;
			periodGame.Score = new int[2] { 2, 1 };
			return periodGame;
		}

		private static void Check035()
		{
			Expect(Career.Awards.All((string[] r) => r.Length == 4 && r[2].Length > 0 && !r[2].Contains("·")), "plain achievement conditions");
			Career career = Career.New(0);
			Expect(!career.Badges.Earned.Any(), "starting budget does not earn an achievement");
			career.Cash[0] = 500;
			career.Day = 29;
			career.CheckSeasonAwards();
			Expect(!career.Badges.Earned.Contains(40), "not the end of the month");
			career.Day = 30;
			career.Accounts[0].Debt = 1L;
			career.CheckSeasonAwards();
			Expect(!career.Badges.Earned.Contains(40), "outstanding debt");
			career.Accounts[0].Debt = 0L;
			career.CheckSeasonAwards();
			Expect(career.Badges.Earned.Contains(40), "month end with 500 million");
			career = Career.New(0);
			PeriodGame periodGame = Fixture035(1);
			periodGame.Shootout = true;
			periodGame.OvertimeSeconds = 300;
			periodGame.Score = new int[2] { 7, 6 };
			career.PlayedForAwards(periodGame);
			Expect(career.Badges.Earned.Contains(8) && !career.Badges.Earned.Contains(6), "shootout winner is not a seventh goal");
			periodGame = Fixture035(2);
			periodGame.Forfeit = true;
			career.PlayedForAwards(periodGame);
			periodGame = Fixture035(3);
			periodGame.Stage = 0;
			career.PlayedForAwards(periodGame);
			periodGame = Fixture035(4);
			periodGame.Period = 2;
			career.PlayedForAwards(periodGame);
			periodGame = Fixture035(5);
			periodGame.Home = 1;
			career.PlayedForAwards(periodGame);
			Expect(career.Badges.Won == 1 && career.Badges.LastGame == 1, "only completed official games of our club");
			periodGame = Fixture035(6);
			periodGame.ShortGoals[0] = 1;
			periodGame.BoxVisits.Add(new PenaltyVisit
			{
				Side = 0,
				Player = "a",
				Start = 10,
				Released = 130
			});
			periodGame.BoxVisits.Add(new PenaltyVisit
			{
				Side = 0,
				Player = "b",
				Start = 130,
				Released = 250
			});
			career.PlayedForAwards(periodGame);
			Expect(!career.Badges.Earned.Contains(59) && !career.Badges.Earned.Contains(62), "adjacent penalties and no power play");
			periodGame.Day = 7;
			periodGame.PowerSeconds[0] = 90;
			periodGame.PowerGoals[0] = 1;
			periodGame.BoxVisits[1].Start = 125;
			career.PlayedForAwards(periodGame);
			Expect(!career.Badges.Earned.Contains(59) && !career.Badges.Earned.Contains(62), "short overlap and scored on power play");
			Career career2 = Career.New(0);
			periodGame.BoxVisits[1].Start = 70;
			periodGame.BoxVisits.Add(new PenaltyVisit
			{
				Side = 1,
				Player = "c",
				Start = 60,
				Released = 140
			});
			career2.PlayedForAwards(periodGame);
			Expect(!career2.Badges.Earned.Contains(59), "three against four");
			periodGame.Day++;
			periodGame.BoxVisits.RemoveAt(2);
			periodGame.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Side = 1,
				Second = 130
			});
			career2.PlayedForAwards(periodGame);
			Expect(!career2.Badges.Earned.Contains(59), "goal on last second of penalty");
			periodGame.Day++;
			periodGame.ShotLog.Clear();
			career2.PlayedForAwards(periodGame);
			Expect(career2.Badges.Earned.Contains(59), "one full minute three against five");
			periodGame = Fixture035(8);
			periodGame.OvertimeSeconds = 65;
			periodGame.Squad.Add(new MatchPlayer
			{
				Id = "f",
				Goals = 2,
				Shots = 2
			});
			periodGame.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Side = 1,
				Second = 200
			});
			periodGame.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Shooter = "f",
				Second = 3540,
				AfterPass = true
			});
			periodGame.ShotLog.Add(new LocatedShot
			{
				Goal = true,
				Shooter = "f",
				Second = 3665
			});
			career.PlayedForAwards(periodGame);
			Expect(!new int[3] { 7, 68, 70 }.Intersect(career.Badges.Earned).Any(), "OT minute, assisted shot, 59:00 boundary");
			periodGame.Day = 9;
			periodGame.ShotLog[1].Side = 1;
			periodGame.ShotLog[0].Side = 0;
			periodGame.ShotLog[1].Second = 3595;
			career.PlayedForAwards(periodGame);
			Expect(!career.Badges.Earned.Contains(70), "opponent equalizer");
			periodGame = Fixture035(10);
			periodGame.Stage = 2;
			periodGame.OvertimeSeconds = 1200;
			career.PlayedForAwards(periodGame);
			Expect(!career.Badges.Earned.Contains(71), "last second of first overtime");
			periodGame = Fixture035(11);
			periodGame.Score = new int[2] { 7, 1 };
			for (int num = 1; num <= 7; num++)
			{
				periodGame.ShotLog.Add(new LocatedShot
				{
					Goal = true,
					Zone = ((num == 7) ? 2 : 0),
					Second = num * 200
				});
			}
			career.PlayedForAwards(periodGame);
			Expect(!career.Badges.Earned.Contains(66) && !career.Badges.Earned.Contains(69), "seventh from slot, no building");
			career = ClubWithCapRoom();
			Player[] source = (from x in career.ProspectClass()
				orderby x.Overall
				select x).ToArray();
			career.PickRookie(source.Last().Id);
			Expect(career.DraftYear == 2026 && !career.Badges.Earned.Contains(75), "ordinary draft pick");
			Player[] array = career.Players.Where((Player x) => x.Team == 0).Take(3).ToArray();
			Player[] array2 = array;
			foreach (Player p in array2)
			{
				career.Acquisition(p, 32);
			}
			Expect(!career.Badges.Earned.Contains(38), "three purchases are not three transaction types");
			career.Accounts[0].Journal.Add(new ClubEntry
			{
				Day = 10,
				Investment = 1000000L
			});
			career.PlayedForAwards(Fixture035(12));
			career.PlayedForAwards(Fixture035(18));
			Expect(!career.Badges.Earned.Contains(69), "eighth day falls outside construction week");
			career.Acquisition(array[0], 33, 5);
			string tempFileName = Path.GetTempFileName();
			try
			{
				Saves.Write(career, tempFileName);
				career = Saves.Read(tempFileName);
				PeriodGame periodGame2 = new PeriodGame();
				periodGame2.Home = 20;
				periodGame2.Away = 0;
				periodGame2.Day = 19;
				periodGame2.Stage = 1;
				periodGame2.Period = 3;
				periodGame2.Score = new int[2] { 0, 1 };
				periodGame2.Squad.Add(new MatchPlayer
				{
					Id = array[1].Id,
					Side = 1,
					Goals = 1
				});
				PeriodGame periodGame3 = periodGame2;
				career.PlayedForAwards(periodGame3);
				Expect(!career.Badges.Earned.Contains(72) && !career.Badges.Earned.Contains(3), "wrong scorer and no comeback");
				periodGame3.Day = 20;
				periodGame3.Squad[0].Id = array[0].Id;
				career.PlayedForAwards(periodGame3);
				Expect(career.Badges.Earned.Contains(72) && career.Badges.DealTypes.Count == 2, "signing survives save/load");
				career.SeasonYear++;
				career.TrackOffice();
				Expect(career.Badges.Won == 0 && career.Badges.DealTypes.Count == 0 && career.Badges.HomeWinDays.Count == 0 && career.Badges.BonusSignings.Count == 0 && career.Badges.Earned.Contains(72), "reset seasonal progress only");
			}
			finally
			{
				File.Delete(tempFileName);
			}
			Console.WriteLine("0.35: conditions, exclusions, goal timing, penalties, signings, draft and save/load passed.");
		}

		private static void Check036()
		{
			Career career = Career.New(0);
			Player[] unique = ForeignQuota.Unique(career.Players.Where((Player x) => x.Team >= 0)).ToArray();
			Expect(career.Players.Count == unique.Length + AgentData.Rows.Count((KeyValuePair<string, string[]> r) => r.Value[13] == "0") && unique.Length == 557 && unique.Count((Player x) => PlayerModel.Stats.Contains(x.Id)) == 550, "unique statistical coverage");
			Expect(PlayerModel.Stats.SelectMany((IGrouping<string, string[]> g) => g).All((string[] r) => r.Length == 24 && int.Parse(r[2]) > 0), "season fields");
			Expect(PlayerModel.Stats.All((IGrouping<string, string[]> g) => g.Select((string[] r) => r[1]).Distinct().Count() == g.Count() && g.Select((string[] r) => r[12]).Distinct().Count() == 1), "unambiguous player seasons");
			Expect(PlayerModel.Notes.All((IGrouping<string, string[]> g) => unique.Any((Player p) => p.Id == g.Key) && g.All((string[] r) => r.Length == 4 && r[3].StartsWith("https://"))), "traceable player notes");
			Player[] array = unique;
			foreach (Player player in array)
			{
				Expect(player.Overall == People.Rating(player.Position, player.Attributes) && player.Ceiling >= player.Overall, "skill consistency " + player.Name);
				Expect(PlayerModel.Stats.Contains(player.Id) || PlayerModel.Notes[player.Id].Any((string[] x) => x[1] == "reserve"), "explicit fallback " + player.Name);
			}
			Expect((from p in unique
				group p by p.Position).All((IGrouping<string, Player> g) => g.Any((Player p) => p.Overall >= 86) && g.Any((Player p) => p.Overall < 75)), "positional spread");
			Expect(unique.Select((Player p) => p.Discipline).Distinct().Count() > 30 && unique.Select((Player p) => p.Contact).Distinct().Count() > 55, "individuality");
			Expect(Market6.Captain("lis",1) && !Market6.Captain("lis",0), "captain history is club specific");
			Expect(career.Players.Single(p => p.Id == "lis").Letter64 == 0, "historic captain is not an appointment");
			Expect(career.Players.Single(p => p.Id == "khl20955").Letter64 == 2, "current captain appointment");
			Expect((from p in career.Players
				where p.Team < 0
				select p.Contact).Distinct().Count() >= 5 && career.Players.Where((Player p) => p.Team < 0).All((Player p) => AgentData.Rows.ContainsKey(p.Id)), "real agent profiles");
			Random random = new Random(7204);
			int[] array2 = new int[2];
			int[] array3 = new int[2];
			int[] array4 = new int[2];
			int[] array5 = new int[2];
			int[] array6 = new int[2];
			int i;
			for (i = 0; i < 2; i++)
			{
				MatchPlayer[] array7 = (from n in Enumerable.Range(1, 5)
					select new MatchPlayer
					{
						Id = "p" + n,
						Name = "p" + n,
						Side = 0,
						FoulRisk = 50,
						Contact = 55,
						Roughness = ((i == 0) ? 18 : 75),
						Temper = 35
					}).ToArray();
				MatchPlayer matchPlayer = new MatchPlayer();
				matchPlayer.Id = "target";
				matchPlayer.Name = "target";
				matchPlayer.Side = 1;
				MatchPlayer matchPlayer2 = matchPlayer;
				PeriodGame periodGame = new PeriodGame();
				periodGame.Home = 0;
				periodGame.Away = 1;
				PeriodGame periodGame2 = periodGame;
				periodGame2.Squad.AddRange(array7);
				periodGame2.Squad.Add(matchPlayer2);
				MatchPlayer[] opponents = new MatchPlayer[1] { matchPlayer2 };
				for (int num2 = 0; num2 < 25000; num2++)
				{
					periodGame2.CheckContact(120, random, array7, 0, opponents);
					if (periodGame2.BoxVisits.Count > 0)
					{
						PenaltyVisit penaltyVisit = periodGame2.BoxVisits.Single();
						array2[i]++;
						array4[i] += penaltyVisit.Minutes + penaltyVisit.Misconduct;
						if (penaltyVisit.Minutes == 5)
						{
							array3[i]++;
						}
						Expect(penaltyVisit.Impact == 0 || penaltyVisit.Opponent == matchPlayer2.Id, "opposing side");
						periodGame2.BoxVisits.Clear();
						periodGame2.Events.Clear();
					}
					PenaltyVisit penaltyVisit2 = new PenaltyVisit();
					penaltyVisit2.Opponent = matchPlayer2.Id;
					penaltyVisit2.Player = "p1";
					penaltyVisit2.Start = 120;
					penaltyVisit2.Impact = 3;
					penaltyVisit2.Reason = "Test";
					PenaltyVisit visit = penaltyVisit2;
					Injury injury = Health.ContactDraw(random, visit, array7[0].Roughness, 50, 0);
					if (injury != null)
					{
						array5[i]++;
						array6[i] += injury.ReturnDay - 1;
						Expect(injury.OpponentId == "p1" && injury.IncidentSecond == 120, "injury trail");
					}
				}
			}
			Expect(array3[1] > array3[0] && array4[1] > array4[0] && array5[1] > array5[0] && array6[1] > array6[0], "rough contact effects");
			Expect(Health.ContactProbability(0, 95, 95) == 0.0 && Health.ContactProbability(3, 50, 50) > Health.ContactProbability(1, 50, 50), "danger tiers");
			Player player2 = new Player();
			player2.Discipline = 90;
			player2.Roughness = 22;
			player2.FightTendency = 20;
			Expect(player2.FoulRisk < new Player
			{
				Discipline = 30,
				Roughness = 22,
				FightTendency = 20
			}.FoulRisk, "discipline impact");
			Console.WriteLine("0.36: 25000 attempts each, low/high roughness. Calls {0}/{1}, majors {2}/{3}, PIM {4}/{5}. Matched major contacts: injuries {6}/{7}, absence days {8}/{9}.", array2[0], array2[1], array3[0], array3[1], array4[0], array4[1], array5[0], array5[1], array6[0], array6[1]);
			Player player3 = career.Players.First((Player x) => x.Id == "aim");
			player3.Attributes[1]++;
			int num3 = player3.Attributes[1];
			career.ApplyPlayerModel();
			Expect(player3.Attributes[1] == num3, "no double upgrade");
		}

		private static void Check037()
		{
			Career career = Career.New(0);
			Player player = new Player();
			player.Position = "Нападающий";
			player.Attributes = new int[6] { 80, 70, 97, 96, 60, 55 };
			player.Teamwork = 85;
			player.Contact = 18;
			Player player2 = player;
			Expect(Hockey.Fit(player2, 0) > Hockey.Fit(player2, 2) + 10, "style responds to skills");
			int num = Hockey.Fit(player2, 2);
			player2.Contact = 90;
			Expect(Hockey.Fit(player2, 2) > num + 5, "forecheck contact");
			for (int i = 0; i < 4; i++)
			{
				career.Style = i;
				career.RequestReinforcement();
				ClubMessage message = career.Inbox.Last();
				Player player3 = career.Players.Single((Player x) => x.Id == message.PlayerId);
				Expect(message.Body.Contains(player3.Name) && message.Body.Contains("Нужен " + player3.Position.ToLowerInvariant()) && (i != 3 || player3.Position == "Защитник") && (i != 1 || player3.Position == "Нападающий"), "request matches candidate");
			}
			StaffCandidate staffCandidate = Career.Candidates.Last((StaffCandidate x) => x.Role == 5 && x.Native < 0);
			career.SignStaff(staffCandidate);
			Player p = career.Players.First((Player x) => x.Team < 0);
			Expect(career.BudgetOpinion(p, 2, 1, 0).Contains("Клубу 0 ₽"), "free agent has no compensation");
			Player player4 = career.Players.Single((Player x) => x.Id == "lis");
			string text = career.BudgetOpinion(player4, 2, 1, 0);
			player4.Ceiling = 99;
			Expect(text.Contains(staffCandidate.Name) && text == career.BudgetOpinion(player4, 2, 1, 0) && career.Talks.Count == 0, "advice does not spend a round or use potential");
			Career career2 = Career.New(12);
			Player player5 = career2.Players.Single((Player x) => x.Id == "sim100034");
			Player offered = career2.Players.Single((Player x) => x.Id == "sim100403");
			int num2 = int.Parse(career2.AskingTerms(player5, 2, 1).Split(new string[1] { "Клуб запрашивает " }, StringSplitOptions.None)[1].Split(' ')[0]);
			string text2 = career2.ProposeSwap(player5, offered, 0);
			Expect(int.Parse(text2.Split(new string[1] { "доплату " }, StringSplitOptions.None)[1].Split(' ')[0]) < num2, "trade credit against direct quote");
			career = Career.New(0);
			career.Day = 9;
			career.Advance();
			ClubMessage trade = career.Inbox.First((ClubMessage x) => x.Subject == "Предложение обмена");
			Player player6 = career.Players.Single((Player x) => x.Id == trade.OfferedId);
			Player player7 = career.Players.Single((Player x) => x.Id == trade.PlayerId);
			int team = player6.Team;
			int num3 = career.Cash.Sum();
			career.CounterTrade(trade, player6, player7, -career.Cash[team] - 1);
			Expect(string.IsNullOrEmpty(trade.Resolution) && player7.Team == 0 && player6.Team == team, "no movement after refusal");
			career.CounterTrade(trade, player6, player7, 1);
			Expect(player7.Team == team && player6.Team == 0 && career.Cash.Sum() == num3 && trade.Resolution.Contains("Контрпредложение"), "revised offer executed");
			int num4 = career.Cash[0];
			career.Respond(trade, "Принять обмен");
			career.CounterTrade(trade, player6, player7, 1);
			Expect(career.Cash[0] == num4, "counter cannot settle twice");
			PeriodGame periodGame = new PeriodGame();
			periodGame.Flexibility = new int[2] { 85, 85 };
			PeriodGame periodGame2 = periodGame;
			MatchPlayer matchPlayer = new MatchPlayer();
			matchPlayer.Goalie = true;
			matchPlayer.Id = "start";
			matchPlayer.Against = 4;
			matchPlayer.Saves = 6;
			MatchPlayer matchPlayer2 = matchPlayer;
			MatchPlayer matchPlayer3 = new MatchPlayer();
			matchPlayer3.Goalie = true;
			MatchPlayer backup = matchPlayer3;
			Expect(periodGame2.ReplaceStarter(matchPlayer2, backup, 1420, 3), "early hook");
			matchPlayer2.Saves = 41;
			Expect(!periodGame2.ReplaceStarter(matchPlayer2, backup, 1420, 3), "high volume protects starter");
			CheckLateGame();
			CheckOffice037();
			Console.WriteLine("0.37: fit, coach requests, quotes, counters, roster, links, advisor and notices passed.");
		}

		private static void CheckLateGame()
		{
			Career career = Career.New(0);
			bool flag = false;
			bool flag2 = false;
			bool flag3 = false;
			int num = 0;
			for (int i = 1; i <= 96; i++)
			{
				PeriodGame periodGame = career.CreateMatch(0, new int[2] { 0, 1 }, new Player[2], true, i);
				while (periodGame.NextPeriod())
				{
				}
				if (periodGame.Regrouped.Any((int t) => t > 0))
				{
					flag2 = true;
				}
				if (periodGame.ExtraSeconds.Sum() == 0)
				{
					continue;
				}
				if (periodGame.EmptyNetGoals.Sum() > 0)
				{
					flag = true;
				}
				num += periodGame.ShotDetails().Count();
				Expect(periodGame.ShotLog.Where((LocatedShot s) => s.Empty).All((LocatedShot s) => s.Keeper == null && s.Goal && s.Second > 3300 && s.Second <= 3600), "no goalie charged on empty goal");
				Expect(!periodGame.EmptyNet.Any((bool x) => x) && periodGame.Squad.Sum((MatchPlayer s) => s.Against) + periodGame.EmptyNetGoals.Sum() == periodGame.Squad.Sum((MatchPlayer s) => s.Goals), "empty goal attribution and overtime reset");
				if (flag3)
				{
					continue;
				}
				PeriodGame live = career.CreateMatch(0, new int[2] { 0, 1 }, new Player[2], true, i);
				while (live.Period < 3 && !live.EmptyNet.Any((bool x) => x))
				{
					live.Step((live.Elapsed < 3300) ? 300 : 5);
				}
				if (!live.EmptyNet.Any((bool x) => x))
				{
					continue;
				}
				int num2 = ((!live.EmptyNet[0]) ? 1 : 0);
				string[] source = ((num2 == 0) ? live.HomeIceIds : live.AwayIceIds);
				Expect(live.Score[num2] < live.Score[1 - num2] && source.Distinct().Count() == 6 && source.All((string id) => live.Squad.Any((MatchPlayer p) => p.Id == id && !p.Goalie && !p.Dismissed)), "actual sixth skater");
				Expect(live.DeploymentCaption(live.FrameCount - 1).Contains("пустые ворота"), "replay shows empty net");
				XmlSerializer xmlSerializer = new XmlSerializer(typeof(PeriodGame));
				using (MemoryStream memoryStream = new MemoryStream())
				{
					xmlSerializer.Serialize(memoryStream, live);
					memoryStream.Position = 0L;
					live = (PeriodGame)xmlSerializer.Deserialize(memoryStream);
				}
				while (live.NextPeriod())
				{
				}
				Expect(live.PositionFrames.SequenceEqual(periodGame.PositionFrames) && live.Events.SequenceEqual(periodGame.Events), "same result after reload on six skaters");
				flag3 = true;
			}
			Expect(flag && flag3 && flag2 && num > 0, "empty goals and regrouping observed");
		}

		private static void CheckOffice037()
		{
			string root = Path.Combine(Path.GetTempPath(), "office37-" + Guid.NewGuid());
			Directory.CreateDirectory(root);
			Func<int, string> func = (int i) => Path.Combine(root, i + ".xml");
			try
			{
				Career career = Career.New(0);
				career.Day = 9;
				career.Advance();
				career.SignStaff(Career.Candidates.Last((StaffCandidate x) => x.Role == 5 && x.Native < 0));
				Player hurt = career.Players.Single((Player p) => p.Id == "plotnikov");
				hurt.ReturnDay = career.Day + 9;
				career.Injuries.Add(new Injury
				{
					PlayerId = hurt.Id,
					ReturnDay = hurt.ReturnDay,
					Day = career.Day,
					Description = "Ушиб плеча"
				});
				Saves.Write(career, func(0));
				using (Office office = new Office(func))
				{
					office.Opacity = 0.0;
					office.ShowInTaskbar = false;
					office.Show();
					Application.DoEvents();
					TabControl tabs = Children(office).OfType<TabControl>().Single();
					Action<int> action = delegate(int i)
					{
						tabs.SelectedIndex = i;
						Application.DoEvents();
					};
					Action<string> action2 = delegate(string title)
					{
						Children(tabs.SelectedTab).OfType<Button>().Single((Button b) => b.Text == title).PerformClick();
						Application.DoEvents();
					};
					action(0);
					ListView listView = Children(tabs.SelectedTab).OfType<ListView>().Single();
					ListViewItem listViewItem = listView.Items.Cast<ListViewItem>().First((ListViewItem x) => ((Player)x.Tag).Id == hurt.Id);
					Expect(listViewItem.SubItems[2].Text.Contains("9 дн.") && listViewItem.SubItems[3].Text == "Ушиб плеча", "injury and recovery");
					Preview032(tabs.SelectedTab, "roster037");
					action2("Динамика сезона");
					Form form = office.Desks.Single();
					DataGridView dataGridView = Children(form).OfType<DataGridView>().Single();
					Expect(dataGridView.Rows.Count > 15 && dataGridView.Columns.Count == 9, "season rows");
					dataGridView.Sort(dataGridView.Columns[6], ListSortDirection.Descending);
					dataGridView.CurrentCell = dataGridView.Rows[1].Cells[0];
					Application.DoEvents();
					Expect(Children(form).OfType<TextBox>().Single().Text.StartsWith(dataGridView.Rows[1].Cells[0].Value.ToString()), "detail follows sorted player");
					Preview032(form, "progress038");
					form.Close();
					action(4);
					action2("Обсудить кандидата");
					Form form2 = office.Desks.Single();
					Expect(Children(form2).OfType<LinkLabel>().Single().Links.Cast<LinkLabel.Link>().Any((LinkLabel.Link l) => l.LinkData is Player), "candidate link");
					Preview032(form2, "consult037");
					form2.Close();
					action(7);
					ListView listView2 = Children(tabs.SelectedTab).OfType<ListView>().Single();
					Expect(listView2.Items[0].SubItems[1].Font.Underline, "clickable line");
					Preview032(tabs.SelectedTab, "lines037");
					action(1);
					Preview032(tabs.SelectedTab, "market037");
					action2("Совет финансиста");
					Form form3 = office.Desks.Single();
					Preview032(form3, "advisor037");
					form3.Close();
					action(2);
					ListView listView3 = Children(tabs.SelectedTab).OfType<ListView>().Single();
					listView3.Items.Cast<ListViewItem>().First((ListViewItem x) => ((ClubMessage)x.Tag).Subject == "Предложение обмена").Selected = true;
					Application.DoEvents();
					action2("Контрпредложение");
					Form form4 = office.Desks.Single();
					Expect(Children(form4).OfType<ComboBox>().Count() == 3, "edit two players and payer");
					Preview032(form4, "counter037");
					form4.Close();
					Career career2 = (Career)typeof(Office).GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(office);
					career2.Unlock(59);
					career2.Unlock(59);
					Application.DoEvents();
					Form form5 = office.OwnedForms.Single((Form f) => f.Visible && f.FormBorderStyle == FormBorderStyle.None);
					Expect(office.Enabled, "toast does not block");
					Preview032(form5, "award037");
					form5.Close();
					Application.DoEvents();
					Expect(!office.OwnedForms.Any((Form f) => f.Visible && f.FormBorderStyle == FormBorderStyle.None), "no duplicate toast");
				}
			}
			finally
			{
				Directory.Delete(root, true);
			}
		}

		private static void Check038()
		{
			PeriodGame periodGame = new PeriodGame();
			periodGame.Seed = 301;
			PeriodGame periodGame2 = periodGame;
			periodGame2.BenchSkill[0] = 85;
			periodGame2.Flexibility[0] = 75;
			periodGame2.Systems[0] = 2;
			int num = periodGame2.PullWindow(0, 1);
			Expect(periodGame2.PullWindow(0, 2) > num && periodGame2.PullWindow(0, 3) == 0, "038 deficit window");
			MatchPlayer matchPlayer = new MatchPlayer();
			matchPlayer.AttackSkill = 80.0;
			matchPlayer.PassSkill = 65;
			matchPlayer.Strength = 95.0;
			matchPlayer.Skating = 75.0;
			matchPlayer.Release = 80.0;
			matchPlayer.PuckControl = 65.0;
			MatchPlayer p = matchPlayer;
			MatchPlayer matchPlayer2 = new MatchPlayer();
			matchPlayer2.AttackSkill = 80.0;
			matchPlayer2.PassSkill = 95;
			matchPlayer2.Strength = 65.0;
			matchPlayer2.Skating = 75.0;
			matchPlayer2.Release = 80.0;
			matchPlayer2.PuckControl = 95.0;
			MatchPlayer p2 = matchPlayer2;
			Expect(periodGame2.TacticalChoice(0, p) > periodGame2.TacticalChoice(0, p2), "038 net front");
			periodGame2.Systems[0] = 0;
			Expect(periodGame2.TacticalChoice(0, p) < periodGame2.TacticalChoice(0, p2), "038 possession");
			periodGame2.Systems[0] = 3;
			Expect(num - periodGame2.PullWindow(0, 1) == 30, "038 tactics");
			int num2 = 0;
			for (int i = 1; i <= 200; i++)
			{
				periodGame2.Seed = i;
				periodGame2.BenchSkill[0] = 60;
				int num3 = periodGame2.PullWindow(0, 2);
				Expect(num3 == periodGame2.PullWindow(0, 2), "038 repeatable decision");
				periodGame2.BenchSkill[0] = 95;
				if (num3 != periodGame2.PullWindow(0, 2))
				{
					num2++;
				}
			}
			Expect(num2 > 160, "038 coach judgement");
			Career c = Career.New(0);
			Player player = c.Players.First((Player a) => a.Team == c.Club);
			int num4 = player.Attributes[0];
			player.Attributes[0] = num4 + 1;
			Expect(c.Progress(player).Change(0) == 1, "038 frozen skills");
			Expect(c.ClubProgress().Count() == c.Players.Count((Player a) => a.Team == c.Club), "038 own roster");
			foreach (int item in Hockey.Teams.Where((int a) => a != c.Club))
			{
				Expect(int.Parse(c.MarketDirectorGrade(item)) > 0 && int.Parse(c.MarketScoutGrade(item, "Вратарь")) > 0, "038 staff coverage");
			}
			Console.WriteLine("0.38: coach decisions changed in " + num2 + "/200 paired scenarios.");
		}

		private static void Check0391()
		{
			Career c = Career.New(0);
			Expect(c.Players.All((Player player8) => player8.HasMeasurements) && c.Players.Count == 557 + AgentData.Rows.Count((KeyValuePair<string, string[]> r) => r.Value[13] == "0"), "measured coverage");
			Expect(c.Players.All((Player player8) => player8.HeightCm >= 155 && player8.HeightCm <= 220 && player8.WeightKg >= 58.0 && player8.WeightKg <= 135.0 && player8.WeightKg == player8.Opening.WeightKg), "baseline and generated physiques");
			foreach (KeyValuePair<string, string[]> pair in Measurements.Profiles)
			{
				KeyValuePair<string, string[]> keyValuePair = pair;
				string[] value = keyValuePair.Value;
				List<Player> players = c.Players;
				Func<Player, bool> predicate = delegate(Player player8)
				{
					string id = player8.Id;
					KeyValuePair<string, string[]> keyValuePair3 = pair;
					return id == keyValuePair3.Key;
				};
				Player player = players.Single(predicate);
				bool ok = value[1] == player.Name && value[4].StartsWith("https://") && player.HeightCm == int.Parse(value[2]) && player.WeightKg == (double)int.Parse(value[3]);
				KeyValuePair<string, string[]> keyValuePair2 = pair;
				Expect(ok, "measured player " + keyValuePair2.Key);
			}
			Expect(c.ProspectClass().All((Player a) => a.HeightCm >= 160 && a.WeightKg > 58.0 && a.MeasurementsText() == c.ProspectClass().Single((Player r) => r.Id == a.Id).MeasurementsText()), "draft stable");
			Func<Player> func = () => new Player
			{
				Position = "Нападающий",
				Id = "pair",
				HeightCm = 183,
				BaseWeightKg = 85,
				NaturalFitness = 75,
				Rhythm = 26.0
			};
			Player player2 = func();
			Player player3 = func();
			player2.MuscleChangeKg = 2.0;
			player3.FatChangeKg = 2.0;
			Expect(player2.WeightKg == player3.WeightKg && player2.Body.Strength > player3.Body.Strength && player2.Body.Skating > player3.Body.Skating && player2.Body.Acceleration > player3.Body.Acceleration && player2.Body.Load < player3.Body.Load, "composition affects play at equal weight");
			player2 = func();
			player3 = func();
			player2.TrainingFocus = 5;
			for (int num = 1; num <= 60; num++)
			{
				player2.ConditionBody(false, false, 2);
				player3.ConditionBody(false, false, 0);
				if (num == 9)
				{
					Expect(player3.WeightKg == 85.0, "no short rest penalty");
				}
			}
			Expect(player3.WeightKg > 85.0 && player3.FatChangeKg > 0.0 && player3.MuscleChangeKg < 0.0 && player2.FatChangeKg == 0.0 && player2.MuscleChangeKg > 0.0, "training and low load diverge");
			Console.WriteLine("0.39.1: 60 days, strength {0:F2} kg muscle, low rhythm + rest {1:F2} kg muscle / +{2:F2} kg fat.", player2.MuscleChangeKg, player3.MuscleChangeKg, player3.FatChangeKg);
			for (int num2 = 0; num2 < 120; num2++)
			{
				player3.ConditionBody(num2 % 3 == 0, false, 2);
			}
			Expect(player3.FatChangeKg == 0.0 && player3.MuscleChangeKg >= 0.0, "return to games reverses idle changes");
			Career career = c;
			int[] styles = new int[2];
			PeriodGame periodGame = career.CreateMatch(0, styles, new Player[2], true, 1234);
			MatchPlayer baseline = periodGame.Squad.First((MatchPlayer s) => s.Side == 0 && !s.Goalie);
			Player p1 = c.Players.Single((Player player8) => player8.Id == baseline.Id);
			int[] first = p1.Attributes.ToArray();
			p1.FatChangeKg = 3.0;
			Career career2 = c;
			int[] styles2 = new int[2];
			MatchPlayer matchPlayer = career2.CreateMatch(0, styles2, new Player[2], true, 1234).Squad.Single((MatchPlayer s) => s.Id == p1.Id);
			Expect(matchPlayer.Skating < baseline.Skating && matchPlayer.AccelerationBonus < baseline.AccelerationBonus && first.SequenceEqual(p1.Attributes) && c.Progress(p1).WeightDelta == 3.0, "match modifier only");
			Player player4 = func();
			player4.Position = "Вратарь";
			player4.HeightCm = 196;
			Expect(player4.Body.Coverage > 0.0 && player4.Body.Reach == 0.0, "keeper coverage");
			c.CaptureSeason();
			Expect(c.Progress(p1).WeightDelta == 0.0 && p1.FatChangeKg == 3.0, "season keeps body, resets comparison");
			string dir = Path.Combine(Path.GetTempPath(), "HockeyBody-" + Guid.NewGuid().ToString("N"));
			Func<int, string> func2 = (int t) => Path.Combine(dir, "club-" + t + ".xml");
			try
			{
				Saves.Write(c, func2(0));
				Career career3 = Saves.Read(func2(0));
				Player player5 = career3.Players.Single((Player player8) => player8.Id == p1.Id);
				Expect(player5.FatChangeKg == 3.0 && player5.WeightKg == p1.WeightKg && career3.Progress(player5).WeightDelta == 0.0, "physique save");
				Player player6 = c.Players.First();
				player6.BaseWeightKg = (player6.HeightCm = 0);
				player6.Opening.WeightKg = 0.0;
				Saves.Write(c, func2(0));
				Player player7 = Saves.Read(func2(0)).Players.First();
				Expect(player7.HasMeasurements && player7.HeightCm > 0 && player7.Opening.WeightKg == player7.WeightKg, "missing legacy data");
				CheckSaveRemoval(func2);
			}
			finally
			{
				if (Directory.Exists(dir))
				{
					Directory.Delete(dir, true);
				}
			}
		}

		private static void CheckSaveRemoval(Func<int, string> file)
		{
			using (Office office = new Office(file))
			{
				office.Opacity = 0.0;
				office.ShowInTaskbar = false;
				office.Show();
				Application.DoEvents();
				TabControl tabControl = Children(office).OfType<TabControl>().Single();
				tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Мой состав");
				Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Физическая форма").PerformClick();
				Application.DoEvents();
				Form desk = office.Desks.Single();
				DataGridView dataGridView = Children(desk).OfType<DataGridView>().Single();
				Expect(dataGridView.Rows.Count > 10 && dataGridView.Columns[5].HeaderText == "Δ мышцы", "body desk");
				dataGridView.Sort(dataGridView.Columns[2], ListSortDirection.Descending);
				Player target = ((ProgressRow)dataGridView.CurrentRow.Tag).P;
				ComboBox comboBox = Children(desk).OfType<ComboBox>().Single((ComboBox b) => b.Items.Contains("Тренировки · выбор штаба"));
				comboBox.SelectedIndex = 1;
				Application.DoEvents();
				Expect(Saves.Read(file(0)).Players.Single((Player p) => p.Id == target.Id).TrainingFocus == 0, "training from physique desk");
				Children(desk).OfType<Button>().Single((Button b) => b.Text == "Карточка игрока").PerformClick();
				Application.DoEvents();
				Form form = office.Desks.Single((Form x) => x != desk);
				Expect(Children(form).OfType<TextBox>().Any((TextBox t) => t.Text.Contains("Модель карьеры")), "profile");
				form.Close();
				desk.Close();
				tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage p) => p.Text == "Рынок");
				ListView listView = Children(tabControl.SelectedTab).OfType<ListView>().Single();
				ComboBox[] source = Children(tabControl.SelectedTab).OfType<ComboBox>().ToArray();
				ComboBox comboBox2 = source.Single((ComboBox x) => x.Items.Contains("Рост, см"));
				comboBox2.SelectedItem = "Рост, см";
				NumericUpDown[] array = (from n in Children(tabControl.SelectedTab).OfType<NumericUpDown>()
					where n.Maximum == 230m
					orderby n.Left
					select n).ToArray();
				array[0].Value = 190m;
				source.Single((ComboBox x) => x.Items.Contains("Все амплуа")).SelectedItem = "Защитник";
				Expect(listView.Items.Count > 0 && listView.Items.Cast<ListViewItem>().All((ListViewItem r) => ((Player)r.Tag).HeightCm >= 190), "market height and role");
				comboBox2.SelectedItem = "Вес, кг";
				array[0].Value = 100m;
				Expect(listView.Items.Count > 0 && listView.Items.Cast<ListViewItem>().All((ListViewItem r) => Math.Round(((Player)r.Tag).WeightKg, 1) >= 100.0), "market weight");
				Children(tabControl.SelectedTab).OfType<Button>().Single((Button b) => b.Text == "Сбросить").PerformClick();
				Expect(array[1].Maximum == 100m && array[0].Value == 1m && comboBox2.SelectedIndex == 0, "reset ranges");
				string path = office.SaveSnapshot("Проверка");
				Children(office).OfType<Button>().Single((Button b) => b.Text == "Карьера").PerformClick();
				Application.DoEvents();
				Form form2 = office.Desks.Single();
				Expect(Children(form2).OfType<Button>().Single((Button b) => b.Text == "Удалить выбранное").Enabled, "delete in menu");
				Preview032(form2, "saves0391");
				form2.Close();
				DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
				Expect(!office.DeleteSlot(path, lastWriteTimeUtc, (string s) => false) && File.Exists(path), "cancel deletion");
				bool flag = false;
				try
				{
					office.DeleteSlot(path, lastWriteTimeUtc.AddSeconds(-1.0), (string s) => true);
				}
				catch (IOException)
				{
					flag = true;
				}
				Expect(flag && File.Exists(path), "stale save");
				string path2 = Path.Combine(Path.GetDirectoryName(path), "notes.xml");
				File.WriteAllText(path2, "not a career");
				flag = false;
				try
				{
					office.DeleteSlot(path2, File.GetLastWriteTimeUtc(path2), (string s) => true);
				}
				catch (IOException)
				{
					flag = true;
				}
				Expect(flag && File.Exists(path2), "unrelated xml protected");
				Expect(office.DeleteSlot(path, lastWriteTimeUtc, (string s) => true) && !File.Exists(path) && File.Exists(file(0)), "delete copy only");
				string path3 = office.SaveSnapshot("Оставить");
				Career career = Saves.Read(file(0));
				office.StartCareer(career.Club, "Удалить меня");
				string path4 = Directory.GetFiles(Path.GetDirectoryName(path3), "auto-*.xml").Single();
				Expect(office.DeleteSlot(path4, File.GetLastWriteTimeUtc(path4), (string s) => s.Contains("Откроется")) && !File.Exists(path4), "active falls back to same club");
				Expect(office.DeleteSlot(file(0), File.GetLastWriteTimeUtc(file(0)), (string s) => s.Contains("новая игра")), "remove active");
				office.SaveSnapshot("Новая копия");
				Expect(!File.Exists(file(0)) && File.Exists(path3), "active path detached; snapshots preserved");
			}
		}

		private static void Check039()
		{
			Career c = Career.New(0);
			Expect(c.SalaryCap == 950 && c.SalaryFloor == 525, "season limits");
			c.AudienceSeed = 123;
			Fixture f = c.Schedule(c.SeasonYear).First((Fixture m) => m.Home == 0);
			ClubAccount clubAccount = c.Accounts[0];
			c.Day = f.Day - 7;
			c.FinanceDay();
			BoxOffice boxOffice = clubAccount.Orders.Single((BoxOffice o) => o.Day == f.Day);
			long revenue = boxOffice.Revenue;
			long num = c.Money(0);
			int num2 = boxOffice.Seats.Sum();
			int ticket = clubAccount.Ticket;
			int[] array = (from j in Enumerable.Range(0, 4)
				select c.MatchPrice(0, f.Away, f.Day, 1, j)).ToArray();
			ClubEntry[] array2 = array.Select((int v) => c.Gate(0, f.Away, f.Day, 1, false, null, 1.0, null, 1.0, v)).ToArray();
			Expect(array[0] == ticket && array2[1].Crowd == array2.Max((ClubEntry e) => e.Crowd) && array2[3].Net >= array2.Max((ClubEntry e) => e.Net), "pricing objectives");
			c.AudienceSeed = 7615;
			Expect(c.MatchPrice(0, f.Away, f.Day, 1, 3) == array[3] && boxOffice.Revenue == revenue && boxOffice.Seats.Sum() == num2 && c.Money(0) == num && clubAccount.Ticket == ticket, "no knowledge of future shocks or changes to sold seats");
			clubAccount.PricePlan = 3;
			c.Day = f.Day - 3;
			c.FinanceDay();
			Expect(boxOffice.Revenue > revenue && boxOffice.Seats.Sum() > num2 && boxOffice.Fraction == 0.42, "new sales wave");
			c.FinanceDay();
			Expect(boxOffice.Fraction == 0.42, "idempotent wave");
			StaffContract d = c.StaffDeals.Single((StaffContract x) => x.Role == 5 && x.Club == 1);
			Player p = c.Players.First((Player x) => x.Team == 0 && x.Position == "Нападающий");
			int num3 = c.Reserve(1);
			int num4 = c.BidFor(p, 1, 5.0);
			d.Name = StaffCandidate.Pool.Single((StaffCandidate x) => x.Role == 5 && x.Skill == 70).Name;
			Expect(c.Reserve(1) < num3 && c.Players.Where((Player x) => x.Team == 0).Any(delegate(Player x)
			{
				d.Name = StaffCandidate.Pool.Single((StaffCandidate a) => a.Role == 5 && a.Skill == 94).Name;
				int num5 = c.BidFor(x, 1, 5.0);
				d.Name = StaffCandidate.Pool.Single((StaffCandidate a) => a.Role == 5 && a.Skill == 70).Name;
				return num5 != c.BidFor(x, 1, 5.0);
			}) && num4 > 0, "director changes reserve and fee");
			c.Scouts.Clear();
			c.StarterScoutGranted = false;
			p = c.Players.First((Player x) => x.Team == 1 && Health.Risk("observe/0/" + c.SeasonYear + "/" + x.Id) != 50);
			p.Known = false;
			double value = c.ScoutDeviation(p, 0);
			c.GrantStarterScout();
			Expect(Math.Abs(c.ScoutDeviation(p, 0)) < Math.Abs(value), "scout uncertainty");
			Career career = Career.New(0);
			career.Day = 91;
			foreach (Player player in career.Players)
			{
				player.Opening = null;
			}
			career.RestoreProgress();
			Player current2 = career.Players.First((Player x) => x.Team == 0);
			Expect(current2.Opening.Day == 0 && current2.Opening.Source.Contains("базе"), "legacy 2026");
			career.Day = Career.August(2027);
			career.OpenNewSeason(false);
			Expect(career.SalaryCap == 1000 && career.SalaryFloor == 600 && current2.Opening.Year == 2027 && career.Progress(current2).Gain == 0, "reset annual baseline");
			current2.Opening = null;
			career.Day += 12;
			career.RestoreProgress();
			Expect(current2.Opening.Day == career.Day, "unknown old season");
			StaffContract staffContract = career.StaffDeals.Single((StaffContract x) => x.Role == 0 && x.Club == 1);
			staffContract.Until = career.Day;
			career.ReviewBench();
			Expect(staffContract.Until > career.Day, "renewal");
			int count = career.StaffDeals.Count;
			string tempFileName = Path.GetTempFileName();
			try
			{
				Saves.Write(career, tempFileName);
				Career career2 = Saves.Read(tempFileName);
				Expect(career2.StaffDeals.Count == count && career2.Players.Single((Player x) => x.Id == current2.Id).Opening.Day == career.Day, "snapshot and staff restored once");
			}
			finally
			{
				File.Delete(tempFileName);
			}
			Console.WriteLine("0.39: dynamic ticket prices, director, scouts, staff contracts, salary limits and old careers passed.");
		}

		private static void Check040()
		{
			string dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(dir);
			Func<int, string> func = (int t) => Path.Combine(dir, "club-" + t + ".xml");
			try
			{
				Career career = Career.New(3, 72721);
				Expect(Affiliate.All.Length == 30 && Affiliate.All.Count((Affiliate x) => x.Limit == 40) == 11 && Affiliate.All.Count((Affiliate x) => x.Limit == 10) == 10 && Affiliate.All.Count((Affiliate x) => x.Parent == 3) == 2 && career.VhlPlayers41().Count(p => p.Id.StartsWith("vhl")) == 875 &&
                    career.VhlPlayers41().Where(p => p.AffiliateId>0).Select(p => p.AffiliateId).Distinct().Count() == 30 &&
                    career.Independent41.Count > 0 && career.Independent41.All(p => p.Team == -1 && career.FindPro(p.Id) == p),
                    "041 real farm clubs");
				Expect((from p in career.VhlPlayers41().Concat(career.Players)
					group p by p.Id).All((IGrouping<string, Player> g) => g.Count() == 1) && career.Farm.All((Player p) => p.Team >= 0 && p.InSystem), "040 distinct reserve");
				Fixture fixture = career.Schedule(career.SeasonYear).First((Fixture m) => m.Home == 3 || m.Away == 3);
				career.Day = fixture.Day - 1;
				int num = career.Payroll(3);
				foreach (Player item in career.Players.Where((Player p) => p.Team == 3 && p.Position == "Вратарь"))
				{
					item.ReturnDay = career.Day + 2;
				}
				career.Advance();
				PeriodGame periodGame = career.Games.Single((PeriodGame m) => m.Home == 3 || m.Away == 3);
				Expect(!periodGame.Forfeit && career.EmergencyCalls == 1 && periodGame.Squad.Any((MatchPlayer p) => p.Goalie && p.Id.StartsWith("vhl") && p.Played) && career.Payroll(3) == num, "040 Ak Bars emergency goalie");
				Player reserve = career.Players.Single((Player p) => p.Relief);
				Expect(career.Offer(reserve, 10, 1, 1, 1).Length > 0 && reserve.Team == 3, "040 emergency lock");
				Saves.Write(career, func(3));
				career = Saves.Read(func(3));
				career.Advance();
				Expect(career.Farm.Any((Player x) => x.Id == reserve.Id && !x.Relief) && career.Payroll(3) == num, "040 relief ends after recovery");
				career = Career.New(3, 1203);
				Player sk = career.Players.Where(p => p.Team == 3 && p.Position == "Нападающий").OrderByDescending(p => p.Overall).First();
				num = career.Payroll(3);
				sk.TwoWay = true;
				career.SendDown(sk, 78);
				Expect(sk.InSystem && sk.WaiverUntil == 0 && career.Payroll(3) == num && !career.Players.Contains(sk), "040 direct transfer");
				var calendar41 = career.VhlSchedule41(2026).ToArray();
                Expect(calendar41.Length == 870 && calendar41[0].Day == 32 && calendar41[0].Home == 105 && calendar41[0].Away == 89 &&
                    calendar41.Last().Day == 229 && Affiliate.All.All(a => calendar41.Count(g => g.Home == a.Id)==29 &&
                    calendar41.Count(g => g.Away == a.Id)==29), "041 VHL fixtures");
                int first41 = calendar41.First(g => g.Home == 78 || g.Away == 78).Day;
                career.Day = first41 - 1;
                career.Advance();
                Expect(career.VhlGames.Count == calendar41.Count(g => g.Day == first41) &&
                    career.VhlTable(2026).Single(t => t.Id == 78).Games == 1 &&
                    career.VhlStats.Any(x => x.Id == sk.Id && x.Minutes > 0) &&
                    career.VhlStats.Sum(x => x.Goals) == career.VhlGames.Sum(g => g.A+g.B), "041 individual VHL stats");
                career.Recall(sk);
				Expect(!career.Players.Contains(sk), "040 no double shift");
				career.Advance();
				career.Recall(sk);
				Expect(!sk.InSystem && career.Players.Contains(sk) && career.Payroll(3) == num, "040 return without second contract");
				sk.TwoWay = false;
				career.SendDown(sk, 91, true);
				Expect(!sk.InSystem, "040 rehab loan requires a recent injury");
				sk.ReturnDay = career.Day;
				career.Injuries.Add(new Injury
				{
					PlayerId = sk.Id,
					Day = career.Day - 10,
					ReturnDay = career.Day
				});
				career.SendDown(sk, 91, true);
				Expect(sk.ShortUntil == career.Day + 21 && sk.WaiverUntil == 0, "040 short assignment");
				career.Day = sk.ShortUntil - 1;
				career.Advance();
				Expect(sk.WaiverUntil == career.Day + 2, "040 automatic waiver");
				career.Recall(sk);
				Expect(sk.InSystem, "040 no recall during waiver");
				Career market = Career.New(0, 890);
				Player early = market.FindPro("free-kruch");
				early.Team = 0;
				early.TwoWay = true;
				market.SendDown(early, 96);
				market.Day = 32;
				market.ReleaseAgents040();
				Expect(market.Farm.Contains(early) && market.Players.All((Player q) => q.Id != early.Id), "040 early signing not duplicated at next market");
				market.Day = 68;
				market.ReleaseAgents040();
				
				
				Expect(AgentData.Rows.Keys.All((string id) => market.Players.Concat(market.Farm).Count((Player q) => q.Id == id) == 1), "040 dated releases and regular free agents");
				Career career2 = Career.New(0, 456);
				Player listed = (from p in career2.Players
					where p.Team == 3 && p.Position == "Нападающий"
					orderby p.Wage
					select p).First();
				listed.TwoWay = false;
				career2.SendDown(listed, 78);
				career2.OtherPayroll[0] += 700 - career2.Payroll(0);
				career2.OtherPayroll[3] += 800 - career2.Payroll(3);
				listed.WaiverRanks = Hockey.Teams.Reverse().ToArray();
				Expect(career2.MayClaim(listed, 0), "040 claim available");
				career2.Claim(listed);
				career2.Claim(listed);
				Expect(listed.Claims.Count == 0, "040 withdraw");
				career2.Claim(listed);
				career2.Advance();
				Saves.Write(career2, func(0));
				career2 = Saves.Read(func(0));
				Expect(career2.Farm.Single((Player x) => x.Id == listed.Id).Claims.Contains(0), "040 open waiver after reload");
				career2.Advance();
				Expect(career2.Players.Count((Player x) => x.Id == listed.Id && x.Team == 0) == 1 && career2.WaiversWon == 1 && !career2.Farm.Any((Player x) => x.Id == listed.Id), "040 waiver priority");
				Player player = career2.Farm.First((Player x) => x.Team == 0 && x.Position == "Вратарь");
				player.Ceiling = 95;
				player.BirthYear = 2006;
				ClubStaff clubStaff = career2.Staff[0];
				clubStaff.Goalkeeping = (clubStaff.Psychology = 50);
				double num2 = career2.StyleLearning(0);
				career2.FarmGrowth(player, 0, true);
				Expect(player.MinutesCredit == 0.0, "040 no time credit on bench");
				career2.FarmGrowth(player, 60, true);
				double minutesCredit = player.MinutesCredit;
				clubStaff.Goalkeeping = (clubStaff.Psychology = 95);
				career2.FarmGrowth(player, 60, true);
				Expect(player.MinutesCredit > minutesCredit * 2.0 && career2.StyleLearning(0) > num2, "040 youth coaching and adaptation");
				Player player2 = (from p in career2.Players
					where p.Team == 1
					orderby p.Overall descending
					select p).First();
				player2.Overall = 89;
				Expect(career2.RivalPremium(player2, 0) > 0 && career2.RivalPremium(player2, 1) == 0, "040 rival star");
				PeriodGame periodGame2 = career2.CreateMatch(0, new int[2]
				{
					career2.SystemFor(0),
					career2.SystemFor(1)
				}, new Player[2], true, 7741);
				MatchPlayer matchPlayer = periodGame2.Squad.First((MatchPlayer p) => p.Side == 0 && !p.Goalie);
				MatchPlayer matchPlayer2 = periodGame2.Squad.First((MatchPlayer p) => p.Side == 1 && !p.Goalie);
				matchPlayer.Temper = (matchPlayer2.Temper = 99);
				matchPlayer.Discipline = 95;
				matchPlayer2.Discipline = 15;
				Expect(periodGame2.Restraint(0, 10, new MatchPlayer[1] { matchPlayer }, new MatchPlayer[1] { matchPlayer2 }) < 1.0 && periodGame2.Restraint(1, 10, new MatchPlayer[1] { matchPlayer2 }, new MatchPlayer[1] { matchPlayer }) > 1.0, "040 deterrence is conditional");
				periodGame2.Score[1] = 1;
				matchPlayer.Support = 89;
				Random rng = new Random(531);
				for (int num3 = 0; num3 < 20; num3++)
				{
					if (periodGame2.Fights != 0)
					{
						break;
					}
					periodGame2.Fight(90, rng, matchPlayer, matchPlayer2);
				}
				Expect(periodGame2.Fights == 1 && periodGame2.FightSpirit[0] == 1 && matchPlayer.FightUntil == 390 && matchPlayer2.FightUntil == 390 && periodGame2.BoxVisits.Count((PenaltyVisit v) => v.Coincidental) == 2 && !periodGame2.Serving(1, 110).Any() && !periodGame2.Serving(0, 110).Any() && !periodGame2.Fight(100, rng, matchPlayer, matchPlayer2), "040 fight punishment and response");
				Player coach = career2.Players.First(x => {
					if(x.Team != 0 || x.AgeIn(career2.SeasonYear) < 24) return false;
					var probe = new Player { Id=x.Id, Teamwork=97, Discipline=97, HockeySense=97 };
					var training = Vocation9.Draw(probe,career2.BargainingSeed,0,x.Letter64);
					return training.Study && training.Pass;
				});
				coach.Teamwork = coach.Discipline = coach.HockeySense = 97;
				coach.Leadership = 1;
				double coaching = Career.CoachingBasis344(coach);
				coach.Leadership = 99;
				Expect(coaching == 97 && Career.CoachingBasis344(coach) == coaching, "coach independent of legacy leadership");
				career2.RetirePro(coach);
				Expect(coach.Retired && !career2.PeopleMarket.Any((StaffCandidate s) => s.FromId == coach.Id) && career2.Graduates.Count == 1, "040 training year");
				career2.SeasonYear++;
				career2.Day = Career.August(career2.SeasonYear);
				career2.InternYear9();
				StaffCandidate candidate = career2.PeopleMarket.Single((StaffCandidate s) => s.FromId == coach.Id);
				career2.Cash[0] = 100;
				career2.SignStaff(candidate);
				Saves.Write(career2, func(0));
				career2 = Saves.Read(func(0));
				Expect(career2.StaffDeals.Any((StaffContract d) => d.Name == candidate.Name) && career2.Graduates.Single().FromId == coach.Id, "040 former player hired after training");
				Career career3 = Career.New(0, 177);
				while (career3.Day < 55)
				{
					career3.Advance();
				}
				Saves.Write(career3, func(0));
				using (Office office = new Office(func))
				{
					office.Opacity = 0.0;
					office.ShowInTaskbar = false;
					office.Show();
					Application.DoEvents();
					Children(office).OfType<Button>().Single((Button x) => x.Text == "ВХЛ и резерв").PerformClick();
					Application.DoEvents();
					Form form = office.Desks.Single();
					ListView listView = Children(form).OfType<ListView>().Single();
					string[] array = new string[9] { "Таблица ВХЛ", "Статистика ВХЛ", "Составы ВХЛ", "Календарь ВХЛ", "Переходы", "Штаб", "Драки", "Отказы", "Резерв" };
					foreach (string title in array)
					{
						IEnumerable<Button> source = Children(form).OfType<Button>();
						Func<Button, bool> predicate = (Button x) => x.Text == title;
						source.Single(predicate).PerformClick();
						Application.DoEvents();
						if (title == "Таблица ВХЛ")
						{
							Expect(listView.Items.Count == 30, "040 standings UI");
							Preview032(form, "vhl040");
						}
						if (title == "Резерв")
						{
							Expect(listView.Items.Count > 0, "040 reserve UI");
							Preview032(form, "farm040");
						}
					}
					Children(form).OfType<Button>().Single((Button x) => x.Text == "Карточка игрока").PerformClick();
					Children(form).OfType<Button>().Single((Button x) => x.Text == "История игрока").PerformClick();
					Application.DoEvents();
					Expect(office.Desks.Count == 3, "040 player and history from reserve");
					form.Close();
					office.Close();
					Application.DoEvents();
				}
			}
			finally
			{
				string[] files = Directory.GetFiles(dir);
				foreach (string path in files)
				{
					File.Delete(path);
				}
				Directory.Delete(dir);
			}
			Console.WriteLine("0.40: Ak Bars goalie, VHL round, 21 days, 48 h, claim/reload, coaching, retirement, rival premium, fights, UI passed.");
		}

		private static void CheckCareerValues()
		{
			Career career = Career.New(0);
			Player player = career.Players.First((Player x) => x.Team == 0 && x.Position == "Нападающий");
			int num = career.MarketWage(player);
			int wage = player.Wage;
			ClubBid clubBid = career.BuyingPrice(player, 1);
			player.Overall += 3;
			Expect(career.MarketWage(player) == num + 6 && career.BuyingPrice(player, 1).Value > clubBid.Value && player.Wage == wage, "growth updates quotes while contract is fixed");
			MatchPlayer matchPlayer = new MatchPlayer();
			matchPlayer.Id = player.Id;
			matchPlayer.Side = 0;
			matchPlayer.Played = true;
			matchPlayer.Goals = 6;
			MatchPlayer item = matchPlayer;
			PeriodGame periodGame = new PeriodGame();
			periodGame.Home = 0;
			periodGame.Away = 1;
			periodGame.Period = 3;
			periodGame.Squad = new List<MatchPlayer> { item };
			PeriodGame periodGame2 = periodGame;
			career.Games.Add(periodGame2);
			int num2 = career.MarketWage(player);
			Expect(num2 == num + 6, "friendly excluded from reputation");
			career.Games.Add(new PeriodGame
			{
				Home = 0,
				Away = 1,
				Stage = 2,
				Period = 3,
				Squad = periodGame2.Squad
			});
			int num3 = career.MarketWage(player);
			Expect(num3 > num2, "career scoring affects quotes");
			career.Series.Add(new CupSeries
			{
				Stage = 5,
				Home = 0,
				Away = 1,
				Winners = new List<int> { 0, 0, 0, 0 }
			});
			int num4 = career.MarketWage(player);
			Expect(num4 > num3 && career.MarketSummary(player).Contains("2027"), "champion premium earned from participation");
			career.OtherPayroll[1] = -500;
			career.Cash[1] = 1000;
			player.Overall = 99;
			player.Attributes = Enumerable.Repeat(99, 6).ToArray();
			int num5 = career.Cash[1];
			int num6 = career.Cash[0];
			ClubBid clubBid2 = career.BuyingPrice(player, 1);
			Expect(clubBid2.Available, "firm offer when buyer has room");
			career.SellTo(player, 1);
			career.SellTo(player, 1);
			Expect(career.Cash[1] == num5 - clubBid2.Value && career.Cash[0] == num6 + clubBid2.Value && player.Team == 1 && player.Wage == wage && career.MarketSummary(player).Contains("2027"), "sale once and title travels with player");
			string[] array = PositionStats.Keeper(23, 22, 1, 1800);
			Expect(array[3] == 95.65217391304348.ToString("F2") && array[4] == 2.0.ToString("F2"), "goalie rate per actual 30 minutes");
			Expect(PositionStats.Keeper(0, 0, 0, 0)[3] == "—" && PositionStats.Keeper(0, 0, 0, 0)[4] == "—", "empty denominators");
			PeriodGame periodGame3 = new PeriodGame();
			periodGame3.Squad.Add(new MatchPlayer
			{
				Id = "a",
				Name = "А"
			});
			periodGame3.Squad.Add(new MatchPlayer
			{
				Id = "b",
				Name = "Б"
			});
			periodGame3.Events.Add("01:00   1:0   СКА · А");
			periodGame3.Events.Add("Решающий буллит · А");
			periodGame3.ShotLog.Add(new LocatedShot
			{
				Second = 30,
				Shooter = "a",
				Keeper = "b",
				Zone = 3,
				Chance = 0.25
			});
			string[] array2 = periodGame3.Moments().ToArray();
			Expect(array2.Length == 3 && array2[0].Contains("Опасный бросок") && array2[1].Contains("1:0") && array2[2].StartsWith("Решающий буллит"), "chronological key moments");
		}

		private static void CheckNewMarket()
		{
			Career c = Career.New(0);
			c.BargainingSeed = 806;
			(from x in c.Players
				where x.Team == 0
				orderby x.Wage descending
				select x).First().Wage = 1;
			Player p = c.Players.Single((Player x) => x.Id == "lis");
			ScoutProfile s = ScoutProfile.Market.First((ScoutProfile x) => c.EmployedThrough(x) > c.Day);
			c.Assign(p, s);
			string text = c.AskingTerms(p, 2, 1);
			int[] array = (from Match m in Regex.Matches(text, "(\\d+) млн")
				select int.Parse(m.Groups[1].Value)).ToArray();
			int num = c.Cash[0];
			string text2 = c.Offer(p, 1, 2, 1, 1);
			Expect(text2.Contains("Встречный запрос") && c.Cash[0] == num && p.Team == 1, "counter without transfer");
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(c, path);
				c = Saves.Read(path);
				p = c.Players.Single((Player x) => x.Id == "lis");
				Expect(c.AskingTerms(p, 2, 1) == text && c.Talks.Single().LastReply.Replace("\r", "") == text2.Replace("\r", ""), "quotes survive reopen");
				c.Offer(p, array[0] - 1, 2, 1, array[1] - 1);
				Expect(p.Team == 0 && c.Cash[0] == num - array[1] + 1 && c.Reports.Any((Report r) => r.PlayerId == p.Id), "negotiate below both opening asks during scouting");
				StaffCandidate staffCandidate = StaffCandidate.Pool.Single((StaffCandidate x) => x.Role == 1 && x.Skill == 90);
				long start232=c.Money(0);
				int num3 = c.Payroll(0);
				decimal exit232=c.Exit23(c.Post23(0,staffCandidate.Role));
				c.SignStaff(staffCandidate);
				c.SignStaff(staffCandidate);
				Expect(c.Staff[0].PowerPlay == 90 && c.Money(0) == start232 - StaffPay30.Cash(staffCandidate.Price+exit232) && c.Payroll(0) == num3, "specialist contract paid once outside cap");
				StaffCandidate staffCandidate2 = StaffCandidate.Pool.First((StaffCandidate x) => x.Role == 0 && x.Profile == 1);
				c.SignStaff(staffCandidate2);
				Player p2 = c.Players.First((Player x) => x.Team < 0);
				Expect(c.HeadProfile(0) == 1 && c.CoachOpinion(p2).Contains(staffCandidate2.Name), "new head consulted about external player");
				Saves.Write(c, path);
				c = Saves.Read(path);
				Expect(c.StaffDeals.Count((StaffContract d) => d.Role != 5) == 5 * Hockey.Clubs.Length, "contracts saved");
				c.Day = 364;
				c.Advance();
				Expect(c.StaffDeals.Count((StaffContract d) => d.Role != 5) == 5 * Hockey.Clubs.Length - 2 && c.Staff[0].PowerPlay == 70 && c.HeadName(0) == "Исполняющий обязанности", "contract expiration restores club staff");
				c = Career.New(0);
				int[] styles = new int[2]
				{
					c.SystemFor(0),
					c.SystemFor(1)
				};
				PeriodGame periodGame = c.CreateMatch(0, styles, new Player[2], true, 7741);
				PeriodGame periodGame2 = c.CreateMatch(0, styles, new Player[2], true, 7741);
				c.PlaySlice(periodGame, 65);
				Expect(periodGame.Elapsed == 65 && periodGame.Period == 0 && periodGame.HomeIce.Length >= 5 && periodGame.AwayIce.Length >= 5, "running clock and both lineups");
				Saves.Write(c, path);
				c = Saves.Read(path);
				periodGame = c.Games.Single();
				while (periodGame.Period < 3)
				{
					c.PlaySlice(periodGame, 35);
				}
				while (periodGame2.NextPeriod())
				{
				}
				Expect(periodGame.Events.SequenceEqual(periodGame2.Events) && periodGame.Score.SequenceEqual(periodGame2.Score) && periodGame.ControlSeconds.SequenceEqual(periodGame2.ControlSeconds) && periodGame.CompletedPasses.SequenceEqual(periodGame2.CompletedPasses) && periodGame.Squad.Select((MatchPlayer x) => x.IceSeconds).SequenceEqual(periodGame2.Squad.Select((MatchPlayer x) => x.IceSeconds)), "speed and mid-shift restore preserve game");
				Expect(periodGame.ControlSeconds.Sum() + periodGame.LooseSeconds == periodGame.ClockSeconds && periodGame.CompletedPasses.All((int x) => x > 0) && periodGame.CompletedPasses.Zip(periodGame.PassAttempts, (int a, int b) => a <= b).All((bool x) => x), "possession and pass ledger");
				Expect(!c.PlaySlice(periodGame, 5) && c.MatchDays.Count == 1, "one completed match");
				string environmentVariable = Environment.GetEnvironmentVariable("HOCKEY_012_FIXTURE");
				if (!string.IsNullOrEmpty(environmentVariable))
				{
					Career career = Saves.Read(Path.Combine(environmentVariable, "old.xml"));
					PeriodGame periodGame3 = career.Games.Single();
					Expect(!periodGame3.LiveModel && periodGame3.Period == 1, "load issued 0.12 game");
					career.PlayPeriod(periodGame3);
					career.PlayPeriod(periodGame3);
					Expect(periodGame3.Events.SequenceEqual(File.ReadAllLines(Path.Combine(environmentVariable, "events.txt"))), "exact 0.12 continuation without invented live data");
				}
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
		}

		private static void CheckPeriods()
		{
			Career career = Career.New(0);
			int[] array = new int[2]
			{
				career.SystemFor(0),
				career.SystemFor(1)
			};
			Player[] goalies = new Player[2];
			PeriodGame periodGame = career.CreateMatch(0, array, goalies, true, 813);
			Expect(career.PlayPeriod(periodGame) && periodGame.Period == 1, "opening period");
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(career, path);
				Career career2 = Saves.Read(path);
				career.PlayPeriod(periodGame);
				career2.PlayPeriod(career2.Games.Single());
				Expect(periodGame.Events.SequenceEqual(career2.Games[0].Events), "resume deterministic second period");
				career.Advance();
				career2.Advance();
				Expect(periodGame.Period == 3 && career.Games.Count == 1 && !career.PlayPeriod(periodGame), "finish once on advance");
				Expect(periodGame.Events.SequenceEqual(career2.Games[0].Events) && periodGame.Squad.Select((MatchPlayer x) => x.IceSeconds).SequenceEqual(career2.Games[0].Squad.Select((MatchPlayer x) => x.IceSeconds)), "auto-finish and restore");
				int side;
				for (side = 0; side < 2; side++)
				{
					MatchPlayer[] source = periodGame.Squad.Where((MatchPlayer p) => p.Side == side).ToArray();
					MatchPlayer[] source2 = periodGame.Squad.Where((MatchPlayer p) => p.Side != side).ToArray();
					Expect(source.Sum((MatchPlayer p) => p.Goals) == periodGame.Score[side] - ((periodGame.Shootout && periodGame.MatchPoints[side] == 2) ? 1 : 0) && source2.Sum((MatchPlayer p) => p.Against) + periodGame.EmptyNetGoals[side] == source.Sum((MatchPlayer p) => p.Goals), "goal attribution");
					Expect(source.Sum((MatchPlayer p) => p.Shots) == source2.Sum((MatchPlayer p) => p.Saves + p.Against) + periodGame.EmptyNetGoals[side], "shots accounted");
					Expect(source.Sum((MatchPlayer p) => p.Minutes) == periodGame.BoxVisits.Where((PenaltyVisit v) => v.Side == side).Sum((PenaltyVisit v) => v.Minutes + v.Misconduct), "penalty minutes");
				}
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			Expect((from r in HockeyHistory.Rows("ivanov")
				where r[2] == "СКА" && r[3] == "КХЛ"
				select r).Sum((string[] r) => int.Parse(r[5])) == 39, "Ivanov archive");
			SideProfile sideProfile = career.Profile(0, array[0], null);
			foreach (Player item in career.Players.Where((Player p) => p.Team == 0))
			{
				item.TrustCoach += 20;
			}
			Expect(career.Profile(0, array[0], null).Attack > sideProfile.Attack, "coach trust changes execution");
			using (SortableTable sortableTable = new SortableTable())
			{
				sortableTable.View = View.Details;
				sortableTable.Columns.Add("Амплуа");
				sortableTable.Columns.Add("Ур.");
				sortableTable.CreateControl();
				string[][] array2 = new string[3][]
				{
					new string[2] { "Нападающий", "100" },
					new string[2] { "Вратарь", "8" },
					new string[2] { "Защитник", "79" }
				};
				foreach (string[] items in array2)
				{
					sortableTable.Items.Add(new ListViewItem(items));
				}
				IntPtr handle = sortableTable.Handle;
				sortableTable.SortColumn(0);
				Expect(sortableTable.Items[0].Text == "Вратарь", "position order");
				sortableTable.SortColumn(0);
				Expect(sortableTable.Items[0].Text == "Нападающий" && sortableTable.Columns[0].Text.EndsWith("▼"), "descending");
				sortableTable.SortColumn(1);
				Expect(sortableTable.Items[0].SubItems[1].Text == "8" && sortableTable.Columns[0].Text == "Амплуа", "numeric column");
			}
			if (Environment.GetEnvironmentVariable("HOCKEY_SAMPLE") == "1")
			{
				SampleMatches();
			}
		}

		private static void SampleMatches()
		{
			Career career = Career.New(0);
			int[] styles = new int[2]
			{
				career.SystemFor(0),
				career.SystemFor(1)
			};
			Player[] goalies = new Player[2];
			int num = 20000;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			Random random = new Random(20260801);
			PeriodGame periodGame = career.CreateMatch(0, styles, goalies, true, 0);
			for (int i = 0; i < num; i++)
			{
				PeriodGame periodGame2 = career.CreateMatch(0, styles, goalies, true, random.Next());
				while (periodGame2.NextPeriod())
				{
				}
				int num7 = periodGame2.Regulation[0];
				int num8 = periodGame2.Regulation[1];
				num4 += num7;
				num5 += num8;
				if (Math.Min(num7, num8) == 1)
				{
					if (Math.Max(num7, num8) == 7)
					{
						num2++;
					}
					if (Math.Max(num7, num8) == 8)
					{
						num3++;
					}
				}
				if (periodGame2.Squad.Count((MatchPlayer p) => p.Played && p.Goalie) > 2)
				{
					num6++;
				}
			}
			Console.WriteLine("N={0} rates={1:F4}:{2:F4} goals={3}:{4} 7-1={5} 8-1={6} switches={7}", num, periodGame.Rates[0], periodGame.Rates[1], num4, num5, num2, num3, num6);
		}

		private static void PumpDesk(Office office)
		{
			DateTime dateTime = DateTime.UtcNow.AddSeconds(12.0);
			while (office.Desks.Count > 0 && DateTime.UtcNow < dateTime)
			{
				Application.DoEvents();
				Thread.Sleep(5);
			}
			Expect(office.Desks.Count == 0, "workspace window closed");
		}

		private static Career ClubWithCapRoom()
		{
			Career career = Career.New(0);
			(from x in career.Players
				where x.Team == 0
				orderby x.Wage descending
				select x).First().Wage = 1;
			return career;
		}

		private static void ReleaseScenarios()
		{
			CheckCareerMenu();
			CheckPreferences();
			Career career = ClubWithCapRoom();
			Player p = career.Players.Single((Player x) => x.Id == "free-kruch");
			int num = career.Payroll(0);
			career.Offer(p, 42, 2, 1, 0);
			career.Offer(p, 43, 2, 1, 0);
			Expect(career.AgentOffers.Count == 1 && p.Team < 0 && career.Payroll(0) == num, "replace uncommitted offer");
			career.SubmitFreeAgentOffer(p, 1, 20, 2, 1);
			Expect(career.AgentOffers.Count == 2 && career.AgentOffers.All((AgentOffer o) => o.Due == 1), "two managers share one day");
			string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
			try
			{
				Saves.Write(career, path);
				career = Saves.Read(path);
				p = career.Players.Single((Player x) => x.Id == "free-kruch");
				career.Advance();
				career.Advance();
				Expect(p.Team == 0 && career.Payroll(0) == num + 43 && career.News.Count((NewsItem n) => n.Text.Contains("Подписан " + p.Name)) == 1, "one winner after reload and repeat advance");
			}
			finally
			{
				if (File.Exists(path))
				{
					File.Delete(path);
				}
			}
			Career career2 = ClubWithCapRoom();
			p = career2.Players.Single((Player x) => x.Id == "free-kruch");
			career2.Offer(p, 45, 3, 2, 0);
			career2.OtherPayroll[0] += 950 - career2.Payroll(0);
			career2.Advance();
			Expect(p.Team > 0 && career2.Payroll(0) == 950, "cap rechecked at award, second eligible bidder wins");
			Career career3 = ClubWithCapRoom();
			p = career3.Players.Single((Player x) => x.Id == "free-kruch");
			career3.Offer(p, 18, 2, 1, 0);
			career3.Advance();
			career3.Advance();
			Expect(p.Team > 0, "player prefers rival terms");
			Career career4 = Career.New(1);
			p = career4.Players.Single((Player x) => x.Id == "free-panik");
			career4.Offer(p, 50, 2, 1, 0);
			career4.Withdraw(p);
			career4.Withdraw(p);
			Expect(!career4.AgentOffers.Any(), "withdraw once or twice");
			Career career5 = ClubWithCapRoom();
			career5.PracticePlan[0] = 0;
			Player player = career5.Players.Single((Player x) => x.Id == "aim");
			double num2 = player.Familiarity[1];
			double num3 = player.Familiarity[0];
			for (int num4 = 0; num4 < 14; num4++)
			{
				career5.Advance();
			}
			Expect(player.Familiarity[0] > num3 && player.Familiarity[1] < num2, "unused style decays");
			double num5 = player.Familiarity[1];
			career5.AskStyle(1);
			Expect(career5.Style == 1 && player.Familiarity[1] == num5, "switch restores retained learning");
			career5.SaveFriendlyLineup(new string[1] { player.Id });
			career5.Advance();
			Expect(Math.Abs(player.Familiarity[1] - num5 - 1.8 * career5.StyleLearning(0)) < 1E-05, "participation accelerates learning");
			for (int num6 = 0; num6 < 130; num6++)
			{
				career5.Advance();
			}
			Expect(Math.Abs(player.Familiarity[1] - (double)Career.StyleLimit(player, 1)) < 0.001, "individual cap");
			SideProfile sideProfile = career.Profile(0, 0, null);
			SideProfile sideProfile2 = career.Profile(1, 1, null);
			MatchOdds matchOdds = Career.Forecast(sideProfile, sideProfile2, false);
			sideProfile2.Goalie += 10.0;
			MatchOdds matchOdds2 = Career.Forecast(sideProfile, sideProfile2, false);
			Expect(matchOdds2.HomeGoals < matchOdds.HomeGoals && Math.Abs(matchOdds2.AwayGoals - matchOdds.AwayGoals) < 0.02, "opponent goalie acts on shooting side only");
			sideProfile2.Goalie -= 10.0;
			sideProfile2.Defence += 8.0;
			Expect(Career.Forecast(sideProfile, sideProfile2, false).HomeGoals < matchOdds.HomeGoals, "opponent defence");
			sideProfile2.Defence -= 8.0;
			sideProfile.Attack += 8.0;
			Expect(Career.Forecast(sideProfile, sideProfile2, false).HomeGoals > matchOdds.HomeGoals, "own attack");
			Career career6 = ClubWithCapRoom();
			MatchOdds matchOdds3 = Career.Forecast(career6.Profile(0, 2, null), career6.Profile(1, 2, null), false);
			MatchOdds matchOdds4 = Career.Forecast(career6.Profile(0, 3, null), career6.Profile(1, 3, null), false);
			Expect(matchOdds3.HomeGoals + matchOdds3.AwayGoals > matchOdds4.HomeGoals + matchOdds4.AwayGoals, "open and closed games have distinct totals");
			int home;
			for (home = 0; home < 2; home++)
			{
				Player[] array = new Player[2]
				{
					career6.Players.Single((Player x) => x.Id == "pleshkov"),
					career6.Players.Single((Player x) => x.Id == ((home == 0) ? "sam" : "skotnikov"))
				};
				MatchOdds matchOdds5 = Career.Forecast(career6.Profile(home, career6.SystemFor(home), array[home]), career6.Profile(1 - home, career6.SystemFor(1 - home), array[1 - home]), true);
				Console.WriteLine("Reference {0}: {1:F3} {2:F3} {3:F3}, goals {4:F2}/{5:F2}", home, matchOdds5.HomeWin, matchOdds5.Draw, matchOdds5.AwayWin, matchOdds5.HomeGoals, matchOdds5.AwayGoals);
			}
		}

		private static void CheckPreferences()
		{
			bool[] array = new bool[2] { false, true };
			foreach (bool flag in array)
			{
				Career career = ClubWithCapRoom();
				Player player = career.Players.Single((Player x) => x.Id == "free-panik");
				foreach (Player item in career.Players.Where((Player x) => x.Team == 1))
				{
					item.Attributes = Enumerable.Repeat(97, 6).ToArray();
					item.Overall = 97;
				}
				int[] array2 = (flag ? new int[2] { 1, 0 } : new int[2] { 0, 1 });
				foreach (int num2 in array2)
				{
					career.SubmitFreeAgentOffer(player, num2, (num2 == 0) ? 42 : 36, 2, 1);
				}
				Expect(career.OfferStatus(player).Contains("предварительно — Северсталь") && player.Team == -1, "cup ambition outweighs bigger salary");
				career.Advance();
				Expect(player.Team == 1 && career.Inbox.Any((ClubMessage m) => m.Body.Contains("преимущество — сила состава")), "one-day choice independent of manager order");
			}
			Career career2 = ClubWithCapRoom();
			foreach (int item2 in Hockey.Teams.Where((int t) => t > 1))
			{
				career2.OtherPayroll[item2] += 950 - career2.Payroll(item2);
			}
			Player youngster = career2.Players.Single((Player x) => x.Id == "free-kruch");
			foreach (Player item3 in career2.Players.Where((Player x) => x.Team >= 0 && x.Position == youngster.Position))
			{
				int num3 = ((item3.Team == 0) ? 95 : 59);
				item3.Attributes = Enumerable.Repeat(num3, 6).ToArray();
				item3.Overall = num3;
			}
			career2.SubmitFreeAgentOffer(youngster, 0, 20, 2, 1);
			career2.SubmitFreeAgentOffer(youngster, 1, 18, 2, 1);
			career2.Advance();
			Expect(youngster.Team == 1 && career2.Inbox.Any((ClubMessage m) => m.Body.Contains("преимущество — ожидаемое игровое время")), "realistic opportunity matters at equal promised role");
			Career career3 = ClubWithCapRoom();
			Player player2 = career3.Players.Single((Player x) => x.Id == "free-kruch");
			career3.SubmitFreeAgentOffer(player2, 0, 35, 2, 1);
			career3.AgentOffers[0].Due = 2;
			career3.Advance();
			Expect(player2.Team == -1, "existing two-day deadline respected");
			career3.Advance();
			Expect(player2.Team == 0, "legacy window settles");
			Career career4 = ClubWithCapRoom();
			career4.Advance();
			career4.Advance();
			AgentOffer ai = career4.AgentOffers.Single((AgentOffer o) => o.Club == 1);
			Player player3 = career4.Players.Single((Player x) => x.Id == ai.PlayerId);
			Expect(player3.Team == -1 && ai.Due == 3, "manager can answer AI opening bid");
			career4.Offer(player3, 90, 2, 1, 0);
			career4.Advance();
			Expect(player3.Team == 0, "human can win AI-initiated auction");
		}

		private static void CheckCareerMenu()
		{
			string dir = Path.Combine(Path.GetTempPath(), "HockeySlots-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(dir);
			Func<int, string> slot = (int t) => Path.Combine(dir, "club-" + t + ".xml");
			Career career = ClubWithCapRoom();
			career.Advance();
			Saves.Write(career, slot(0));
			Office form = new Office(slot);
			try
			{
				form.Opacity = 0.0;
				form.ShowInTaskbar = false;
				form.Show();
				Application.DoEvents();
				Action<string, Action<Form>> action = delegate(string caption, Action<Form> action2)
				{
					Children(form).OfType<Button>().Single((Button x) => x.Text == caption).PerformClick();
					Application.DoEvents();
					Form form2 = form.Desks.Single();
					Expect(form.Enabled && !form2.Modal, "independent careers window");
					try
					{
						action2(form2);
					}
					finally
					{
						if (!form2.IsDisposed)
						{
							form2.Close();
						}
					}
				};
				action("Карьера", delegate(Form dlg)
				{
					TextBox name = Children(dlg).OfType<TextBox>().Single();
					name.Text = "Перед переговорами";
					Children(dlg).OfType<Button>().Single((Button x) => x.Text == "Сохранить игру").PerformClick();
					Expect(Saves.Read(slot(0)).CareerName == name.Text, "save in open slot");
					Children(dlg).OfType<Button>().Single((Button x) => x.Text == "Создать копию").PerformClick();
					ListView listView = Children(dlg).OfType<ListView>().Single();
					Expect(listView.Items.Cast<ListViewItem>().Any((ListViewItem r) => r.Text == name.Text), "named snapshot in career menu");
					name.Text = "Вторая карьера";
					Children(dlg).OfType<ComboBox>().Single().SelectedIndex = 1;
					Children(dlg).OfType<Button>().Single((Button x) => x.Text == "Новая карьера").PerformClick();
				});
				TabControl tabControl = Children(form).OfType<TabControl>().Single();
				Expect(KeyAt(form, tabControl, Keys.D0) && tabControl.SelectedTab.Text == "Тренировки", "keyboard training page");
				Expect(KeyAt(form, tabControl, Keys.NumPad1) && tabControl.SelectedIndex == 0, "keyboard roster page");
				action("Карьера", delegate(Form dlg)
				{
					Children(dlg).OfType<Button>().Single((Button x) => x.Text == "Достижения").PerformClick();
					Form form2 = form.Desks.Single((Form x) => x != dlg);
					try
					{
						ListView grid = Children(form2).OfType<ListView>().Single();
						ComboBox filter = Children(form2).OfType<ComboBox>().Single();
						Action<int, Func<int, bool>> action2 = delegate(int mode, Func<int, bool> keep)
						{
							filter.SelectedIndex = mode;
							int[] array = (from i in Career.Awards.Select((string[] a) => int.Parse(a[0])).Where(keep)
								orderby i
								select i).ToArray();
							int[] array2 = (from ListViewItem row in grid.Items
								select (int)row.Tag into i
								orderby i
								select i).ToArray();
							Expect(array2.SequenceEqual(array), "gallery " + filter.Text + " expected " + array.Length + ", found " + array2.Length);
						};
						action2(0, (int i) => i < 46 || i > 50);
						action2(1, (int i) => true);
						action2(2, (int i) => i == 30 || (i >= 51 && i <= 65));
						Preview032(form2, "memes");
						action2(3, (int i) => i >= 66);
						grid.Items[0].Selected = true;
						Preview032(form2, "games");
					}
					finally
					{
						form2.Close();
					}
					dlg.Close();
				});
				bool escapeMenu = false;
				form.BeginInvoke((Action)delegate
				{
					Form form2 = form.Desks.Single();
					escapeMenu = Children(form2).OfType<Button>().Any((Button b) => b.Text == "Сохранить игру");
					form2.Close();
				});
				bool flag = KeyAt(form, tabControl, Keys.Escape);
				Application.DoEvents();
				Expect(flag && escapeMenu, "escape opens careers");
				string path = Directory.GetFiles(dir, "save-*.xml", SearchOption.AllDirectories).Single();
				byte[] first = File.ReadAllBytes(path);
				Expect(form.Text.Contains("Вторая карьера") && Saves.Read(slot(0)).Day == 1, "first career retained");
				Children(form).OfType<Button>().Single((Button x) => x.Text == "Следующий день").PerformClick();
				action("Карьера", delegate(Form dlg)
				{
					ListView listView = Children(dlg).OfType<ListView>().Single();
					listView.Items.Cast<ListViewItem>().Single((ListViewItem r) => r.Text == "Перед переговорами" && r.SubItems[3].Text == "Ручная копия").Selected = true;
					Children(dlg).OfType<Button>().Single((Button x) => x.Text == "Загрузить выбранное").PerformClick();
				});
				Expect(form.Text.Contains("Перед переговорами"), "loaded snapshot in its own branch");
				Children(form).OfType<Button>().Single((Button x) => x.Text == "Следующий день").PerformClick();
				Expect(first.SequenceEqual(File.ReadAllBytes(path)) && Saves.Read(slot(0)).Day == 1, "snapshot and previous timeline untouched");
				Career[] source = Directory.GetFiles(dir, "auto-*.xml", SearchOption.AllDirectories).Select(Saves.Read).ToArray();
				Expect(source.Any((Career c) => c.Club == 1 && c.Day == 1) && source.Any((Career c) => c.Club == 0 && c.Day == 2), "independent autosaves");
			}
			finally
			{
				if (form != null)
				{
					((IDisposable)form).Dispose();
				}
			}
			using (Office office = new Office(slot))
			{
				Expect(office.Text.Contains("Перед переговорами"), "resume last played on restart");
			}
		}

		private static void MatchDeskSmoke()
		{
			string prefix = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
			Func<int, string> savePath = (int i) => prefix + i + ".xml";
			Office form = new Office(savePath);
			try
			{
				form.Opacity = 0.0;
				form.ShowInTaskbar = false;
				form.Show();
				Application.DoEvents();
				TabControl tabControl = Children(form).OfType<TabControl>().Single();
				tabControl.SelectedTab = tabControl.TabPages.Cast<TabPage>().Single((TabPage t) => t.Text == "Матч-центр");
				Application.DoEvents();
				IEnumerable<Label> source = tabControl.SelectedTab.Controls.OfType<Label>();
				Label label = source.Single((Label l) => l.Text.Contains("Ожидаемые шайбы"));
				string text = label.Text;
				tabControl.SelectedTab.Controls.OfType<CheckBox>().Single().Checked = false;
				Expect(text != label.Text, "preview recalculates from normal control");
				bool checkedArchive = false;
				Exception archiveError = null;
				System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
				{
					Interval = 220
				};
				timer.Tick += delegate
				{
					timer.Stop();
					Form form2 = form.Desks.Single();
					try
					{
						ListView listView = Children(form2).OfType<ListView>().Single();
						TextBox textBox = Children(form2).OfType<TextBox>().Single();
						Expect(listView.Items.Count == LeagueData.ReadRows("MarketValidation.csv").Length && textBox.Text.Contains("Рынок без маржи"), "market comparison renders");
						Children(form2).OfType<ComboBox>().Single().SelectedIndex = 1;
						Expect(listView.Items.Count == 372, "complete pilot season sample");
						checkedArchive = true;
					}
					catch (Exception ex)
					{
						archiveError = ex;
					}
					finally
					{
						form2.Close();
					}
				};
				timer.Start();
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button x) => x.Text == "Архив сезона").PerformClick();
				PumpDesk(form);
				timer.Dispose();
				if (archiveError != null)
				{
					throw archiveError;
				}
				Expect(checkedArchive, "archive opened and closed");
				Exception periodError = null;
				bool played = false;
				form.BeginInvoke((Action)delegate
				{
					Form liveMatchView = form.Desks.Single();
					try
					{
						Button button = Children((Control)(object)liveMatchView).OfType<Button>().Single((Button x) => x.Text == "До перерыва");
						Button button2 = Children((Control)(object)liveMatchView).OfType<Button>().Single((Button x) => x.Text == "Сыграть период 1");
						button2.PerformClick();
						Expect(button2.Text == "Пауза", "live period starts");
						button2.PerformClick();
						Expect(button2.Text == "Продолжить период", "live period pauses");
						for (int num = 0; num < 3; num++)
						{
							button.PerformClick();
						}
						MatchIceView root = Children((Control)(object)liveMatchView).OfType<MatchIceView>().Single();
						CheckBox checkBox = Children(root).OfType<CheckBox>().Single();
						RinkBoard rinkBoard = Children(root).OfType<RinkBoard>().Single();
						Expect(checkBox.Checked && rinkBoard.Visible && rinkBoard.Mode == 1 && rinkBoard.Frame == rinkBoard.Game.FrameCount - 1, "tactical board by default");
						checkBox.Checked = false;
						Expect(!rinkBoard.Visible, "hide live board");
						checkBox.Checked = true;
						Expect(rinkBoard.Visible, "restore live board");
						Children((Control)(object)liveMatchView).OfType<Button>().Single((Button b) => b.Text == "Настройки страницы").PerformClick();
						Form form2 = ((Form)(object)liveMatchView).OwnedForms.Single();
						IcePanel icePanel = Children(root).OfType<IcePanel>().Single();
						string[] array = new string[5] { "Карточки ↑", "Лёд шире →", "Поменять блоки местами", "Скрыть / показать карточки", "Сбросить" };
						foreach (string command in array)
						{
							IEnumerable<Button> source2 = Children(form2).OfType<Button>();
							Func<Button, bool> predicate = (Button b) => b.Text == command;
							source2.Single(predicate).PerformClick();
							if (command == "Поменять блоки местами")
							{
								Expect(icePanel.Top >= rinkBoard.Bottom, "board first");
							}
							if (command == "Скрыть / показать карточки")
							{
								Expect(!icePanel.Visible, "hide cards");
							}
						}
						form2.Close();
						Expect(icePanel.Visible && rinkBoard.Top >= icePanel.Bottom, "reset layout");
						Preview032((Control)(object)liveMatchView, "full-match");
						((Control)(object)liveMatchView).BeginInvoke((Delegate)(Action)delegate
						{
							Form form3 = form.Desks.Single((Form w) => (object)w != liveMatchView);
							try
							{
								TrackBar trackBar = Children(form3).OfType<TrackBar>().Single();
								ComboBox comboBox2 = Children(form3).OfType<ComboBox>().Single();
								trackBar.Value = 7;
								comboBox2.SelectedIndex = 2;
								Expect(Children(form3).OfType<RinkBoard>().Single().Frame == 7 && trackBar.Maximum >= 719, "replay scrub to second 40");
							}
							catch (Exception ex2)
							{
								periodError = ex2;
							}
							finally
							{
								form3.Close();
							}
						});
						Children((Control)(object)liveMatchView).OfType<Button>().Single((Button b) => b.Text == "Площадка · повтор").PerformClick();
						Application.DoEvents();
						MatchReportBox matchReportBox = Children((Control)(object)liveMatchView).OfType<MatchReportBox>().Single();
						played = !button.Enabled && matchReportBox.Text.Contains("после 60 мин");
						ComboBox comboBox = Children((Control)(object)liveMatchView).OfType<ComboBox>().Single((ComboBox b) => b.Items.Contains("Смены гостей"));
						comboBox.SelectedIndex = 2;
						played = played && matchReportBox.Text.Contains("ББ 1") && matchReportBox.Text.Contains("БМ 2") && matchReportBox.Text.Contains("Тройка 4");
					}
					catch (Exception ex)
					{
						periodError = ex;
					}
					finally
					{
						((Form)(object)liveMatchView).Close();
					}
				});
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button x) => x.Text == "Контрольный матч по периодам").PerformClick();
				WaitForDay(form);
				if (periodError != null)
				{
					throw periodError;
				}
				Expect(played, "complete three periods in match centre");
				string path = prefix + "0.xml";
				string text2 = File.ReadAllText(path);
				form.BeginInvoke((Action)delegate
				{
					Form form2 = form.Desks.Single();
					try
					{
						Button button = Children(form2).OfType<Button>().Single((Button x) => x.Text == "До конца матча");
						Button button2 = Children(form2).OfType<Button>().Single((Button x) => x.Text == "Сыграть ещё раз");
						for (int num = 0; num < 3; num++)
						{
							if (num > 0)
							{
								button2.PerformClick();
							}
							button.PerformClick();
							Expect(Children(form2).OfType<Button>().Any((Button b) => b.Text == "Матч завершён"), "complete repeated test fixture");
						}
						Expect(Children(form2).OfType<ComboBox>().Any((ComboBox b) => b.Items.Count == 3 && b.Text.StartsWith("Тест 3")), "three independent sessions");
					}
					catch (Exception ex)
					{
						periodError = ex;
					}
					finally
					{
						form2.Close();
					}
				});
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button x) => x.Text == "Новый тестовый матч").PerformClick();
				Application.DoEvents();
				if (periodError != null)
				{
					throw periodError;
				}
				Expect(text2 == File.ReadAllText(path), "exhibitions leave recorded career untouched");
				tabControl.SelectedIndex = 0;
				bool playerStats = false;
				form.BeginInvoke((Action)delegate
				{
					Form form2 = form.Desks.Single();
					try
					{
						playerStats = Children(form2).OfType<ListView>().Single().Items.Cast<ListViewItem>().Any((ListViewItem row) => row.SubItems[3].Text == "Контрольные");
					}
					catch (Exception ex)
					{
						periodError = ex;
					}
					finally
					{
						form2.Close();
					}
				});
				tabControl.SelectedTab.Controls.OfType<Button>().Single((Button x) => x.Text == "История и статистика").PerformClick();
				Application.DoEvents();
				if (periodError != null)
				{
					throw periodError;
				}
				Expect(playerStats, "new appearance in real roster card");
			}
			finally
			{
				if (form != null)
				{
					((IDisposable)form).Dispose();
				}
			}
		}

		private static bool KeyAt(Office form, Control focus, Keys keys)
		{
			MethodInfo method = typeof(Office).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic);
			Message message = Message.Create(focus.Handle, 256, (IntPtr)(int)keys, IntPtr.Zero);
			return (bool)method.Invoke(form, new object[2] { message, keys });
		}

		private static void CheckSeasonTools()
		{
			string environmentVariable = Environment.GetEnvironmentVariable("HOCKEY_015_FIXTURE");
			if (environmentVariable != null)
			{
				string[] array = new string[2] { "v13.xml", "v14.xml" };
				foreach (string path in array)
				{
					Career career = Saves.Read(Path.Combine(environmentVariable, path));
					PeriodGame periodGame = career.Games.Single();
					Expect(periodGame.ClockSeconds == 65 && periodGame.Squad.All((MatchPlayer x) => x.Jersey > 0), "restore real legacy game and numbers");
					Expect(career.Players.All((Player x) => x.Fatigue == 0.0 && x.Rhythm == 50.0) && career.PracticePlan.All((int num10) => num10 == -1), "neutral legacy defaults");
					while (periodGame.Period < 3)
					{
						career.PlayPeriod(periodGame);
					}
					Expect(periodGame.Score[0] != periodGame.Score[1] && periodGame.MatchPoints.Max() == 2, "resolve real legacy fixture");
				}
			}
			Career c = Career.New(0);
			c.BargainingSeed = 4571;
			Player p = c.Players.Single((Player x) => x.Id == "chebykin");
			PeriodGame g = c.CreateMatch(0, new int[2] { 0, 1 }, new Player[2], true, 156);
			MatchPlayer shot = g.Squad.FirstOrDefault((MatchPlayer x) => x.Id == p.Id);
			if (shot == null)
			{
				shot = g.Squad.First((MatchPlayer x) => x.Side == 0);
				p = c.Players.Single((Player x) => x.Id == shot.Id);
			}
			int jersey = p.Jersey;
			int num = Enumerable.Range(1, 99).First((int n) => !c.Players.Any((Player x) => x.Team == 0 && x.Jersey == n));
			int jersey2 = c.Players.First((Player x) => x.Team == 0 && x != p).Jersey;
			c.ChangeNumber(p, jersey2);
			Expect(p.Jersey == jersey, "reject duplicate jersey");
			c.PlaySlice(g, 5);
			c.ChangeNumber(p, num);
			Expect(p.Jersey == num && shot.Jersey == jersey, "freeze match number");
			Player player = c.Players.First((Player x) => g.Squad.Any((MatchPlayer s) => s.Side == 1 && s.Id == x.Id));
			double fatigue = player.Fatigue;
			Expect(fatigue > 0.0 && player.LocationClub == 0, "away travel");
			c.PlaySlice(g, 5);
			Expect(player.Fatigue == fatigue, "no repeated travel");
			shot.Jersey = 0;
			c.RepairNumbers();
			Expect(shot.Jersey == jersey, "legacy protocol numbers");
			while (g.Period < 3)
			{
				c.PlayPeriod(g);
			}
			Expect(c.Players.Any((Player x) => x.Fatigue > 18.0 && x.Rhythm > 50.0), "match workload and rhythm");
			Career career2 = Career.New(0);
			Career hard = Career.New(0);
			career2.BargainingSeed = (hard.BargainingSeed = 786);
			career2.PracticePlan[0] = 0;
			hard.PracticePlan[0] = 3;
			Player l = career2.Players.First((Player x) => x.Team == 0);
			Player player2 = hard.Players.First((Player x) => x.Id == l.Id);
			career2.Advance();
			hard.Advance();
			Expect(player2.Fatigue > l.Fatigue && player2.Rhythm > l.Rhythm && player2.PracticeProgress > l.PracticeProgress, "training tradeoff");
			player2.Fatigue = 50.0;
			hard.PracticePlan[0] = 0;
			hard.Advance();
			Expect(player2.Fatigue == 32.0, "recovery");
			hard.PracticePlan[0] = 3;
			for (int num2 = 0; num2 < 200; num2++)
			{
				if (hard.Injuries.Any((Injury x) => x.Source == "Тренировка" && hard.Players.Any((Player a) => a.Id == x.PlayerId && a.Team == 0)))
				{
					break;
				}
				hard.Advance();
			}
			Injury injury = hard.Injuries.Last((Injury x) => x.Source == "Тренировка" && hard.Players.Any((Player a) => a.Id == x.PlayerId && a.Team == 0));
			Expect(hard.Players.Single((Player x) => x.Id == injury.PlayerId).ReturnDay > hard.Day, "training medical restriction");
			StaffCandidate hire = Career.Candidates.Single((StaffCandidate x) => x.Native == 1 && x.Role == 2);
			StaffContract deal = c.StaffDeals.Single((StaffContract d) => d.Name == hire.Name);
			int num3 = c.Cash[0];
			int num4 = c.Cash[1];
			int num5 = c.AskFee(hire, deal);
			long start232=c.Money(0);
			decimal exit232=c.Exit23(c.Post23(0,hire.Role));
			c.TransferStaff(hire, 1, 1, hire.Price);
			c.TransferStaff(hire, 1, num5, 1);
			Expect(c.Cash[0] == num3 && c.Cash[1] == num4, "no payment on counter");
			c.TransferStaff(hire, 1, num5, hire.Price);
			c.TransferStaff(hire, 1, num5, hire.Price);
			Expect(c.Money(0) == start232 - StaffPay30.Cash(num5+hire.Price+exit232) && c.Cash[1] == num4 + num5 && c.Staff[0].PenaltyKill == hire.Skill && c.Staff[1].PenaltyKill == 70, "poach once and replace both roles");
			int num6 = 0;
			int num7 = 0;
			int num8 = 0;
			for (int num9 = 0; num9 < 300; num9++)
			{
				if (num6 != 0 && num7 != 0 && num8 != 0)
				{
					break;
				}
				PeriodGame periodGame2 = c.CreateMatch(0, new int[2] { 0, 1 }, new Player[2], true, num9);
				while (periodGame2.NextPeriod())
				{
				}
				Expect(periodGame2.Score[0] != periodGame2.Score[1] && periodGame2.MatchPoints.Max() == 2, "winner");
				if (periodGame2.Shootout)
				{
					num7++;
					Expect(!string.IsNullOrEmpty(periodGame2.DecidingShooter) && periodGame2.OvertimeSeconds == 300 && periodGame2.MatchPoints.Min() == 1 && periodGame2.Score.Sum() == periodGame2.Squad.Sum((MatchPlayer x) => x.Goals) + 1, "shootout ledger");
				}
				else if (periodGame2.OvertimeSeconds > 0)
				{
					num6++;
					Expect(periodGame2.MatchPoints.Min() == 1 && periodGame2.Squad.Sum((MatchPlayer x) => x.Goals) == periodGame2.Score.Sum(), "overtime goal");
				}
				else
				{
					num8++;
					Expect(periodGame2.MatchPoints.Min() == 0, "regulation points");
				}
				Expect(periodGame2.Squad.Where((MatchPlayer x) => x.Goalie).Sum((MatchPlayer x) => x.IceSeconds) + periodGame2.ExtraSeconds.Sum() == 2 * periodGame2.ClockSeconds, "keeper exposure");
			}
			Expect(num6 > 0 && num7 > 0 && num8 > 0, "all decision types");
			Console.WriteLine("0.15: jersey repair, travel, training, medical restriction, poaching and three result types verified.");
		}

		private static void CheckReviewedSeason()
		{
			Career career = Career.New(12);
			Player[] array = career.Players.Where((Player p) => p.Team == 0 || p.Team == 12).ToArray();
			Expect(array.Length == 49 && array.All((Player p) => SeasonReview.For(p.Id) != null), "both full rosters reviewed");
			Player leader = career.Players.Single((Player p) => p.Id == "sim100034");
			Player forward = career.Players.Single((Player p) => p.Id == "sim100403");
			Expect(career.ProposeSwap(leader, forward, 0).Contains("доплат"), "leading scorer requires compensation");
			int[] array2 = LeagueData.ReadRows("SeasonReview.csv").Single((string[] r) => r[0] == forward.Id)[13].Split(',').Select(int.Parse).ToArray();
			forward.Attributes = (int[])array2.Clone();
			SeasonReview.For(forward.Id).Apply(forward);
			int[] array3 = (int[])forward.Attributes.Clone();
			forward.Attributes = array2;
			forward.Attributes[1]++;
			forward.Team = 0;
			career.Season2025Reviewed = false;
			career.ReviewStartingSkills();
			career.ReviewStartingSkills();
			array3[1]++;
			Expect(forward.Attributes.SequenceEqual(array3), "migration preserves player progress and transfers exactly once");
			career = Career.New(12);
			int[] styles = new int[2]
			{
				career.SystemFor(12),
				career.SystemFor(0)
			};
			int[] shots = new int[4];
			int[] array4 = new int[4];
			double[] expectedGoals = new double[4];
			for (int num = 0; num < 128; num++)
			{
				PeriodGame periodGame = career.CreateMatch(12, 0, styles, new Player[2], true, num);
				while (periodGame.NextPeriod())
				{
				}
				Expect(periodGame.ShotLog.Count == periodGame.Squad.Sum((MatchPlayer p) => p.Shots) && periodGame.ShotLog.Count((LocatedShot s) => s.Goal) == periodGame.Squad.Sum((MatchPlayer p) => p.Goals), "every shot and goal reconciles, including overtime");
				foreach (LocatedShot item in periodGame.ShotLog)
				{
					shots[item.Zone]++;
					if (item.Goal)
					{
						array4[item.Zone]++;
					}
					expectedGoals[item.Zone] += item.Chance;
				}
			}
			Expect(shots.All((int n) => n > 0) && expectedGoals[3] / (double)shots[3] > expectedGoals[0] / (double)shots[0], "crease more dangerous than point");
			Console.WriteLine("128 matches: shots " + string.Join("/", shots) + "; goals " + string.Join("/", array4) + "; mean chance " + string.Join("/", from i in Enumerable.Range(0, 4)
				select (expectedGoals[i] / (double)shots[i]).ToString("P1")));
			career = Career.New(12);
			career.Day = 9;
			career.Advance();
			ClubMessage[] array5 = career.Inbox.Where((ClubMessage m) => m.Subject == "Предложение обмена").ToArray();
			Expect(array5.Length > 0 && !array5.Any((ClubMessage m) => m.OfferedId == leader.Id && m.PlayerId == forward.Id), "incoming trade filters");
			string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(root);
			Func<int, string> func = (int t) => Path.Combine(root, t + ".xml");
			career = Career.New(0);
			career.Day = 9;
			career.Advance();
			Saves.Write(career, func(0));
			using (Office office = new Office(func))
			{
				office.Opacity = 0.0;
				office.ShowInTaskbar = false;
				office.Show();
				Application.DoEvents();
				TabControl tabControl = Children(office).OfType<TabControl>().Single();
				tabControl.SelectedIndex = 2;
				ListView listView = tabControl.SelectedTab.Controls.OfType<ListView>().Single();
				ListViewItem listViewItem = listView.Items.Cast<ListViewItem>().First((ListViewItem i) => ((ClubMessage)i.Tag).Subject == "Предложение обмена");
				listViewItem.Selected = true;
				Application.DoEvents();
				ClubMessage msg = (ClubMessage)listViewItem.Tag;
				Button button = tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Принять обмен");
				Button button2 = tabControl.SelectedTab.Controls.OfType<Button>().Single((Button b) => b.Text == "Отказаться");
				ComboBox comboBox = Children(office).OfType<ComboBox>().Single((ComboBox b) => b.Items.Contains("125%"));
				string[] array6 = new string[4] { "85%", "100%", "125%", "150%" };
				for (int num2 = 0; num2 < array6.Length; num2++)
				{
					string text = (string)(comboBox.SelectedItem = array6[num2]);
					Application.DoEvents();
					Size size = TextRenderer.MeasureText(button2.Text, button2.Font);
					Expect(button.Visible && button2.Visible && !button2.Bounds.IntersectsWith(button.Bounds) && button2.Parent.ClientRectangle.Contains(button2.Bounds) && size.Width <= button2.Width && size.Height <= button2.Height, "decline fits at " + text);
				}
				button2.PerformClick();
				Career career2 = Saves.Read(func(0));
				Expect(career2.Inbox.Any((ClubMessage m) => m.OfferedId == msg.OfferedId && m.PlayerId == msg.PlayerId && m.Resolution == "Отказаться") && career2.Players.Single((Player p) => p.Id == msg.PlayerId).Team == 0, "decline persists without moving players");
			}
		}

		private static void VerifyOvertimeSteps(Career c, int[] styles)
		{
			for (int i = 1; i < 100; i++)
			{
				PeriodGame periodGame = c.CreateMatch(12, 0, styles, new Player[2], true, i);
				while (periodGame.NextPeriod())
				{
				}
				if (periodGame.OvertimeSeconds >= 15)
				{
					PeriodGame periodGame2 = c.CreateMatch(12, 0, styles, new Player[2], true, i);
					for (int j = 0; j < 720; j++)
					{
						periodGame2.Step(5, true);
					}
					Expect(periodGame2.PlayingOvertime && periodGame2.FrameCount == 720, "enter overtime without skipping frames");
					periodGame2.Step(5, true);
					XmlSerializer xmlSerializer = new XmlSerializer(typeof(PeriodGame));
					using (MemoryStream memoryStream = new MemoryStream())
					{
						xmlSerializer.Serialize(memoryStream, periodGame2);
						memoryStream.Position = 0L;
						periodGame2 = (PeriodGame)xmlSerializer.Deserialize(memoryStream);
					}
					while (periodGame2.Period < 3)
					{
						int frameCount = periodGame2.FrameCount;
						periodGame2.Step(5, true);
						Expect(periodGame2.FrameCount == frameCount + 1, "one live OT frame");
					}
					Expect(periodGame.PositionFrames.SequenceEqual(periodGame2.PositionFrames) && periodGame.Events.SequenceEqual(periodGame2.Events) && periodGame.Score.SequenceEqual(periodGame2.Score), "quick versus live including saved overtime");
					return;
				}
			}
			throw new Exception("missing overtime fixture");
		}

		private static void CheckSpatial()
		{
			MatchPlayer matchPlayer = new MatchPlayer();
			matchPlayer.X = 14.0;
			matchPlayer.Y = 12.0;
			matchPlayer.PassSkill = 80;
			MatchPlayer matchPlayer2 = matchPlayer;
			MatchPlayer matchPlayer3 = new MatchPlayer();
			matchPlayer3.X = 38.0;
			matchPlayer3.Y = 12.0;
			matchPlayer3.PuckControl = 80.0;
			MatchPlayer matchPlayer4 = matchPlayer3;
			MatchPlayer matchPlayer5 = new MatchPlayer();
			matchPlayer5.X = 24.0;
			matchPlayer5.Y = 12.0;
			matchPlayer5.LaneReading = 80.0;
			matchPlayer5.Skating = 80.0;
			MatchPlayer matchPlayer6 = matchPlayer5;
			double risk = PeriodGame.LaneRisk(matchPlayer2, matchPlayer4.X, matchPlayer4.Y, matchPlayer6);
			matchPlayer6.Y = 24.0;
			double risk2 = PeriodGame.LaneRisk(matchPlayer2, matchPlayer4.X, matchPlayer4.Y, matchPlayer6);
			double num = PeriodGame.DeliveryChance(matchPlayer2, matchPlayer4, 24.0, risk2, 0);
			Expect(num > PeriodGame.DeliveryChance(matchPlayer2, matchPlayer4, 24.0, risk, 0) + 0.2, "blocking this passing lane matters");
			matchPlayer2.PassSkill += 10;
			Expect(PeriodGame.DeliveryChance(matchPlayer2, matchPlayer4, 24.0, risk2, 0) > num, "pass skill matters");
			MatchPlayer matchPlayer7 = new MatchPlayer();
			matchPlayer7.PuckControl = 70.0;
			matchPlayer7.Positioning = 78.0;
			matchPlayer7.Skating = 70.0;
			matchPlayer7.Release = 78.0;
			MatchPlayer matchPlayer8 = matchPlayer7;
			double num2 = PeriodGame.FreezeChance(matchPlayer8, 11.0);
			double num3 = PeriodGame.LateralBonus(6.0, 23.0, matchPlayer8);
			matchPlayer8.PuckControl = 90.0;
			matchPlayer8.Skating = 90.0;
			Expect(PeriodGame.FreezeChance(matchPlayer8, 11.0) > num2 && PeriodGame.LateralBonus(6.0, 23.0, matchPlayer8) < num3, "rebound control and lateral mobility");
			Expect(PeriodGame.LateralBonus(6.0, 10.0, matchPlayer8) == 0.0, "pass on same wing");
			Console.WriteLine("freeze at 11 m, skill 70/90: " + num2.ToString("P1") + " / " + PeriodGame.FreezeChance(matchPlayer8, 11.0).ToString("P1"));
			Career career = Career.New(12);
			int[] styles = new int[2]
			{
				career.SystemFor(12),
				career.SystemFor(0)
			};
			PeriodGame m = career.CreateMatch(12, 0, styles, new Player[2], true, 1234);
			PeriodGame periodGame = career.CreateMatch(12, 0, styles, new Player[2], true, 1234);
			for (int i = 0; i < 17; i++)
			{
				periodGame.Step(5);
			}
			XmlSerializer xmlSerializer = new XmlSerializer(typeof(PeriodGame));
			using (MemoryStream memoryStream = new MemoryStream())
			{
				xmlSerializer.Serialize(memoryStream, periodGame);
				memoryStream.Position = 0L;
				periodGame = (PeriodGame)xmlSerializer.Deserialize(memoryStream);
			}
			while (m.NextPeriod())
			{
			}
			while (periodGame.Step(5))
			{
			}
			Expect(m.FrameCount == m.ClockSeconds / 5 && m.PositionFrames.SequenceEqual(periodGame.PositionFrames) && m.Events.SequenceEqual(periodGame.Events), "deterministic replay after save, regulation and overtime");
			int num4 = 0;
			int num5 = 0;
			int num6 = -1;
			for (int j = 0; j < m.FrameCount; j++)
			{
				for (int k = 0; k < 12; k++)
				{
					int num7 = 12 + k * 3;
					int num8 = m.FrameValue(j, num7);
					if (num8 != 255)
					{
						Expect(num8 < m.Squad.Count && m.FrameValue(j, num7 + 1) <= 240 && m.FrameValue(j, num7 + 2) <= 112, "roster and rink bounds");
					}
				}
				int num9 = m.PassOutcome(j);
				if (num9 == 0)
				{
					continue;
				}
				num4++;
				if (num9 == 1)
				{
					num5++;
				}
				Expect(m.FrameValue(j, 4) != m.FrameValue(j, 5) && m.Squad[m.FrameValue(j, 4)].Side == m.Squad[m.FrameValue(j, 5)].Side, "named receiver");
				if (num9 == 2)
				{
					Expect(m.Squad[m.FrameValue(j, 6)].Side != m.Squad[m.FrameValue(j, 4)].Side, "named opponent cuts pass");
					if (num6 < 0 && j >= 6 && Enumerable.Range(j - 5, 6).Count((int n) => m.PassOutcome(n) > 0) >= 4)
					{
						num6 = j;
					}
				}
			}
			Expect(Enumerable.Range(0, m.FrameCount).Any((int i2) => m.PassWall(i2) != 0) && m.ShotLog.Any((LocatedShot s) => s.Frozen), "banked pass and frozen save in the match");
			Expect(m.Squad.Sum((MatchPlayer p) => p.PassesTried) == num4 && m.Squad.Sum((MatchPlayer p) => p.PassesMade) == num5 && m.Squad.Sum((MatchPlayer p) => p.DrawsTried) == 2 * m.Squad.Sum((MatchPlayer p) => p.DrawsWon) && m.Squad.Sum((MatchPlayer p) => p.Takeaways) == Enumerable.Range(0, m.FrameCount).Count((int i2) => m.PassOutcome(i2) == 2), "individual action totals");
			VerifyOvertimeSteps(career, styles);
			Expect(num4 == m.PassAttempts.Sum() && num5 == m.CompletedPasses.Sum(), "pass ledger reconciles");
			Expect(m.ShotLog.All((LocatedShot p) => p.X >= 1.0 && p.X <= 59.0 && p.Y >= 1.0 && p.Y <= 27.0), "shots have actual coordinates");
			Console.WriteLine("Spatial replay: {0} frames, {1} passes, {2} complete, {3} shots", m.FrameCount, num4, num5, m.ShotLog.Count);
			string environmentVariable = Environment.GetEnvironmentVariable("HOCKEY_BOARD_PREVIEW");
			if (environmentVariable == null)
			{
				return;
			}
			Expect(num6 >= 0, "interception example");
			using (Bitmap bitmap = new Bitmap(850, 1500))
			{
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.Clear(Color.White);
					for (int num10 = 0; num10 < 3; num10++)
					{
						RinkBoard.Draw(graphics, new Rectangle(0, num10 * 500, 850, 500), m, num6, num10);
					}
					bitmap.Save(environmentVariable, ImageFormat.Png);
				}
			}
		}
	}
}
