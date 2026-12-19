using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class PlayerModel
	{
		internal static readonly ILookup<string, string[]> Stats = LeagueData.ReadRows("PlayerRates.csv").ToLookup((string[] r) => r[0]);

		internal static readonly ILookup<string, string[]> Notes = LeagueData.ReadRows("PlayerContext.csv").ToLookup((string[] r) => r[0]);

		private static readonly Dictionary<string, int[]> Reserves = new Dictionary<string, int[]>
		{
			{
				"korolev",
				new int[6] { 72, 76, 63, 70, 75, 74 }
			},
			{
				"gusev",
				new int[6] { 75, 70, 76, 72, 80, 78 }
			},
			{
				"khl40252",
				new int[6] { 74, 75, 63, 70, 72, 74 }
			},
			{
				"khl43020",
				new int[6] { 75, 70, 74, 72, 74, 72 }
			},
			{
				"sim100321",
				new int[6] { 75, 77, 66, 70, 73, 75 }
			},
			{
				"sim100364",
				new int[6] { 77, 80, 65, 74, 78, 79 }
			},
			{
				"sim100386",
				new int[6] { 80, 74, 72, 77, 64, 62 }
			}
		};

		private static double Num(string s)
		{
			if (s.Length != 0)
			{
				return LeagueData.Number(s);
			}
			return 0.0;
		}

		private static double Limit(double n, double lo, double hi)
		{
			return Math.Max(lo, Math.Min(hi, n));
		}

		private static int Trait(double n)
		{
			return (int)Math.Round(Limit(n, 5.0, 96.0));
		}

		private static int Skill(double n)
		{
			return (int)Math.Round(Limit(n, 50.0, 98.0));
		}

		internal static void Prospect(Player p)
		{
			bool flag = p.Position == "Вратарь";
			p.Contact = (flag ? 9 : Trait(42.0 + 1.6 * (double)(p.Attributes[5] - 70) + 0.25 * (double)(Health.Risk(p.Id + "contact") - 50)));
			p.Discipline = Trait(65.0 + 0.56 * (double)(Health.Risk(p.Id + "discipline") - 50));
			p.Roughness = (flag ? 8 : Trait(12.0 + 0.42 * (double)p.Contact + 0.38 * (double)(54 - p.Discipline)));
			p.FightTendency = (flag ? 5 : Trait(0.45 * (double)p.Roughness + 0.3 * (double)(Health.Risk(p.Id + "fight") - 36)));
			p.Leadership = Trait(44.0 + 0.56 * (double)(Health.Risk(p.Id + "lead") - 50));
			p.Teamwork = Trait(55.0 + 0.5 * (double)(Health.Risk(p.Id + "team") - 50));
		}

		internal static void Rate(Player p)
		{
			if(p.Detailed341) return;
			if (p.Id.StartsWith("rookie-"))
			{
				Prospect(p);
			}
			else
			{
				if (p.Id.StartsWith("free"))
				{
					return;
				}
				string key = ForeignQuota.Key(p);
				string[][] rows = Stats[key].ToArray();
				string[][] source = Notes[key].ToArray();
				bool flag = p.Position == "Вратарь";
				bool flag2 = p.Position == "Защитник";
				int[] attributes = p.Attributes;
				if (rows.Length == 0)
				{
					int[] value;
					if (Reserves.TryGetValue(key, out value))
					{
						p.Attributes = (int[])value.Clone();
					}
					p.Contact = (flag ? 9 : (flag2 ? 50 : 34));
					p.Roughness = (flag ? 8 : 28);
					p.FightTendency = (flag ? 5 : 15);
					p.Leadership = 45;
					p.Teamwork = 55;
					p.Discipline = 64;
					Finish(p);
					return;
				}
				Func<int, double> sum = (int i) => rows.Sum((string[] r) => Num(r[i]) * ((r[1] == "2025") ? 0.75 : 1.0));
				double num = sum(2);
				double mins = sum(7) / 60.0;
				double num2 = sum(5);
				double num3 = sum(8);
				sum(9);
				double num4 = mins / (mins + 330.0);
				double num5 = mins / num;
				double num6 = Limit((num5 - (double)(flag2 ? 17 : 14)) * num / (num + 12.0), -8.0, 8.0);
				Func<int, double, double> func = (int col, double prior) => (60.0 * sum(col) + prior * 360.0) / (mins + 360.0);
				if (flag)
				{
					double num7 = (sum(6) + 413.1) / (num2 + 450.0);
					double num8 = Limit((num / (double)rows.Length - 21.0) / 12.0, -1.3, 1.7);
					double num9 = 77.5 + 610.0 * (num7 - 0.918) + 2.4 * num8;
					double num10 = (sum(23) + 2.0) / (num + 25.0);
					double[] array = new double[6]
					{
						num9 - 1.0,
						num9 + 2.0,
						attributes[2],
						num9 - 1.0,
						num9 + 16.0 * (num10 - 0.07),
						num9 + 1.0
					};
					for (int num11 = 0; num11 < 6; num11++)
					{
						attributes[num11] = Skill(0.25 * (double)attributes[num11] + 0.75 * array[num11]);
					}
				}
				else
				{
					double num12 = func(3, flag2 ? 0.21 : 0.73);
					double num13 = func(4, flag2 ? 0.68 : 1.04);
					double num14 = func(5, flag2 ? 5.0 : 7.3);
					double num15 = func(9, flag2 ? 4.05 : 1.75);
					double num16 = func(8, flag2 ? 3.5 : 3.1);
					double num17 = func(19, flag2 ? 0.16 : 0.53);
					double num18 = Limit(func(21, 0.0), -1.25, 1.25);
					double num19 = (sum(3) + (double)(flag2 ? 3 : 7)) / (num2 + 65.0);
					double num20 = num12 - (flag2 ? 0.21 : 0.73);
					double num21 = num13 - (flag2 ? 0.68 : 1.04);
					double num22 = Limit(6.6 * num20 + 5.3 * num21 + 2.6 * (num17 - (flag2 ? 0.16 : 0.53)), -9.0, 15.0);
					double num23 = num6 * 1.12;
					double num24 = Limit(0.82 * num23 + 0.43 * num22 + 1.5 * num18, -8.0, 10.0);
					double[] array2 = new double[6]
					{
						77.0 + 0.71 * num24 + 0.45 * num22,
						(double)(flag2 ? 72 : 76) + 11.5 * num20 + 1.45 * (num14 - (flag2 ? 5.0 : 7.3)) + 40.0 * (num19 - (flag2 ? 0.046 : 0.108)) + 0.62 * num24,
						76.0 + 12.8 * num21 + 0.84 * num24,
						77.0 + num22 + 0.78 * num24,
						(double)(flag2 ? 78 : 73) + 1.08 * num23 + 2.0 * (num15 - (flag2 ? 4.05 : 1.75)) + 2.25 * num18 + 0.14 * num22,
						70.0 + 2.8 * num16 + 0.32 * num23
					};
					double[] array3 = new double[6] { 0.41, 0.84, 0.83, 0.68, 0.69, 0.76 };
					for (int num25 = 0; num25 < 6; num25++)
					{
						double num26 = array3[num25] * Math.Min(1.0, num4 * 1.35);
						attributes[num25] = Skill((double)attributes[num25] + num26 * (Limit(array2[num25], 54.0, 98.0) - (double)attributes[num25]));
					}
					if (sum(10) > 0.0)
					{
						p.FaceoffRating = Skill(75.0 + 115.0 * ((sum(11) + 40.0) / (sum(10) + 80.0) - 0.5));
					}
				}
				double num27 = People.RawRating(p.Position, attributes) - 77.0;
				double num28 = Limit(num27 * (flag ? 0.79 : (flag2 ? 0.72 : 0.51)), -3.5, Math.Max(2.0, 5.5 - 0.67 * Math.Max(0.0, num27 - 8.0))) * Math.Min(1.0, flag ? (num2 / 600.0) : (mins / 600.0));
				for (int num29 = 0; num29 < 6; num29++)
				{
					attributes[num29] = Skill((double)attributes[num29] + num28 * ((flag && num29 == 2) ? 0.4 : 1.0));
				}
				double num30 = (flag ? (num * 50.0) : mins);
				double num31 = (60.0 * sum(15) + 520.0 * (flag ? 0.08 : 0.72)) / (num30 + 520.0);
				double num32 = (60.0 * sum(16) + 18.4) / (num30 + 800.0);
				double num33 = (sum(17) + sum(18)) * 60.0 / (num30 + 900.0);
				int val = source.Count((string[] x) => x[1] == "fight");
				int num34 = source.Count((string[] x) => x[1] == "contact");
				int num35 = source.Count((string[] x) => x[1] == "conduct");
				double num36 = (num3 * 60.0 + 280.0 * (flag2 ? 3.5 : 3.1)) / (mins + 280.0);
				p.Contact = (flag ? 9 : Trait(15.0 + 7.7 * num36));
				p.Discipline = Trait(66.0 - 31.0 * (num31 - (flag ? 0.08 : 0.72)) - 80.0 * num32 - 80.0 * num33 - (double)(3 * num35));
				p.Roughness = (flag ? 8 : Trait(17.0 + 10.0 * num31 + 118.0 * num32 + 82.0 * num33 + (double)(10 * num34)));
				p.FightTendency = (flag ? 5 : Trait(6.0 + 0.18 * (double)p.Contact + 105.0 * num32 + (double)(15 * Math.Min(2, val))));
				p.Leadership = Trait(48.0 + Math.Min(11.0, num / 7.0) + (flag ? 0.0 : num6) + (double)(source.Any((string[] x) => x[1] == "captain") ? 31 : (source.Any((string[] x) => x[1] == "alternate") ? 19 : 0)));
				p.Teamwork = Trait(54.0 + Math.Min(12.0, num / 8.0) + (flag ? 0.0 : (4.0 * (func(4, flag2 ? 0.68 : 1.04) - 0.8) + 2.0 * (func(9, flag2 ? 4 : 2) - (double)(flag2 ? 4 : 2)))) + 0.18 * (double)(p.Discipline - 60));
				Finish(p);
			}
		}

		private static void Finish(Player p)
		{
			p.Overall = People.Rating(p.Position, p.Attributes);
			p.Ceiling = Math.Max(p.Overall, p.Ceiling);
		}

		internal static string Report(Player p)
		{
			if(p.Detailed341) return LeagueAssessment.Basis(p);
			if(p.Profile31?.Model=="generated-2") return "Игровая реконструкция профиля. Личные измерения отсутствуют.";
			if (p.Id.StartsWith("free"))
			{
				return p.Source + " Игровой профиль · контактность " + p.Contact + ", склонность к стычкам " + p.FightTendency + ".";
			}
			if (p.Id.StartsWith("vhl"))
			{
				return "Профиль ВХЛ. Оценки приведены к шкале КХЛ с поправкой на игровое время и результативность.";
			}
			if (p.Id.StartsWith("rookie-"))
			{
				return "Игровой профиль новичка драфта.";
			}
			string key = ForeignQuota.Key(p);
			string[][] rows = Stats[key].ToArray();
			int num = rows.Sum((string[] r) => (int)Num(r[2]));
			List<string> list = new List<string>();
			if (num > 0)
			{
				list.Add("СЭ · " + string.Join(" + ", rows.Select((string[] r) => r[1] + "/" + (int.Parse(r[1]) + 1) % 100 + " (" + r[2] + " игр)")) + " · " + ((p.Position == "Вратарь") ? ("отражено " + rows.Sum((string[] r) => Num(r[6])) + " из " + rows.Sum((string[] r) => Num(r[5]))) : ("голы " + rows.Sum((string[] r) => Num(r[3])) + " · передачи " + rows.Sum((string[] r) => Num(r[4])) + " · силовые " + rows.Sum((string[] r) => Num(r[8])) + " · блоки " + rows.Sum((string[] r) => Num(r[9])))) + " · штраф " + rows.Sum((string[] r) => Num(r[14])) + " мин (" + (rows.Sum((string[] r) => Num(r[14])) / (double)num).ToString("F2") + " за матч)");
				if (p.Position != "Вратарь")
				{
					list.Add("Малые штрафы " + rows.Sum((string[] r) => Num(r[15])) + " · большие " + rows.Sum((string[] r) => Num(r[16])) + " · оценка по времени на льду");
				}
				if (num < 15)
				{
					list.Add("Малая выборка. Оценка предварительная.");
				}
				if (p.Position == "Вратарь")
				{
					list.Add("Качество бросков не учтено. Оценки техники по общей статистике приблизительны.");
				}
				else if (num >= 15)
				{
					double minutes = rows.Sum((string[] r) => Num(r[7])) / 60.0;
					Func<int, double> func = (int i) => 60.0 * rows.Sum((string[] r) => Num(r[i])) / minutes;
					List<string> list2 = new List<string>();
					if (func(3) >= 0.95 && func(5) >= 7.0)
					{
						list2.Add("завершение атак");
					}
					if (func(4) >= 1.35)
					{
						list2.Add("создание моментов");
					}
					if (func(8) >= 5.5)
					{
						list2.Add("активная силовая игра");
					}
					if (func(9) >= 4.5)
					{
						list2.Add("блокировка бросков");
					}
					if (func(10) >= 25.0 && func(11) > 0.526 * func(10))
					{
						list2.Add("вбрасывания");
					}
					if (list2.Count > 0)
					{
						list.Add("По статистике выделяются " + string.Join(", ", list2) + ".");
					}
					list.Add("За 60 мин · броски " + func(5).ToString("F1") + " · силовые " + func(8).ToString("F1") + " · штраф " + func(14).ToString("F2") + " мин");
				}
			}
			else
			{
				list.Add("Мало данных КХЛ. Предварительная оценка.");
			}
			list.AddRange(Notes[key].Select((string[] r) => r[2]));
			list.Add("Поведение — игровая модель. Силовые приёмы и нарушения оцениваются отдельно.");
			return string.Join("\r\n", list);
		}
	}
}
