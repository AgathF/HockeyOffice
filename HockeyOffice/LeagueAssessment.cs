using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class LeagueAssessment
	{
		internal static readonly ILookup<string, string[]> Samples = LeagueData.ReadRows("LeagueSkillInputs.csv").ToLookup((string[] r) => r[0]);

		internal static readonly Dictionary<string, string[]> Pay = LeagueData.ReadRows("LeaguePay.csv").ToDictionary((string[] r) => r[0]);

		private static readonly Dictionary<string, double> Speed = new Dictionary<string, double>
		{
			{ "sim100141", 39.1 },
			{ "sim100363", 38.9 },
			{ "sim100245", 38.5 },
			{ "sim100224", 38.2 },
			{ "sim100093", 38.0 },
			{ "sim100067", 38.0 }
		};

		private static double Num(string s)
		{
			if (s.Length != 0)
			{
				return LeagueData.Number(s);
			}
			return 0.0;
		}

		private static int Blend(int prior, double target, double confidence)
		{
			return (int)Math.Round((double)prior + confidence * (Math.Max(53.0, Math.Min(97.0, target)) - (double)prior));
		}

		internal static void Rate(Player p)
		{
			if(p.Detailed341) return;
			string[][] rows = Samples[p.Id].ToArray();
			if (rows.Length > 0)
			{
				bool flag = p.Position == "Вратарь";
				bool flag2 = p.Position == "Защитник";
				Func<int, double> func = (int i) => rows.Sum((string[] r) => Num(r[i]) * ((r[1] == "2025") ? 0.75 : 1.0));
				double val = func(2);
				double num = func(7) / 60.0;
				double num2 = num / (num + 420.0);
				if (flag)
				{
					double target = 78.0 + 500.0 * ((func(6) + 320.25) / (func(5) + 350.0) - 0.915);
					int[] array = new int[3] { 1, 3, 4 };
					foreach (int num4 in array)
					{
						p.Attributes[num4] = Blend(p.Attributes[num4], target, num2 * 0.58);
					}
				}
				else if (num > 0.0)
				{
					double num5 = 60.0 / num;
					double target2 = 68.0 + 1.15 * func(5) * num5 + 55.0 * (func(3) + 4.0) / (func(5) + 45.0) + 4.0 * func(3) * num5;
					p.Attributes[1] = Blend(p.Attributes[1], target2, 0.72 * num2);
					p.Attributes[2] = Blend(p.Attributes[2], 68.0 + 13.0 * func(4) * num5, 0.72 * num2);
					if (rows.Any((string[] r) => r[8] != ""))
					{
						p.Attributes[5] = Blend(p.Attributes[5], 67.0 + 4.0 * func(8) * num5, 0.52 * num2);
					}
					if (rows.Any((string[] r) => r[9] != ""))
					{
						p.Attributes[4] = Blend(p.Attributes[4], 72.0 + (flag2 ? 1.0 : 2.4) * func(9) * num5, 0.32 * num2);
					}
					if (func(10) > 0.0)
					{
						p.FaceoffRating = (int)Math.Round(Math.Min(96.0, Math.Max(52.0, 75.0 + 115.0 * ((func(11) + 40.0) / (func(10) + 80.0) - 0.5))));
					}
				}
				p.Overall = People.Rating(p.Position, p.Attributes);
				int num6 = p.AgeIn(2026);
				double num7 = num / Math.Max(1.0, val);
				double num8 = (flag ? (num7 / 6.0) : (num7 / 2.0));
				double num9 = Math.Max(0.0, Math.Min(21.0, (double)(27 - num6) * 1.5 + num8 - 5.0));
				double target3 = (double)p.Overall + num9;
				p.Ceiling = Math.Min(99, Math.Max(p.Overall, Blend(p.Ceiling, target3, 0.65 * num2)));
			}
			double value;
			if (Speed.TryGetValue(p.Id, out value))
			{
				p.Attributes[0] = Blend(p.Attributes[0], 89.0 + (value - 38.0) * 4.0, 0.65);
			}
			p.Overall = People.Rating(p.Position, p.Attributes);
			p.Ceiling = Math.Max(p.Overall, p.Ceiling);
		}

		internal static string Basis(Player p)
		{
			if(p.Detailed341) return "PlayerSkills v3 · 1 августа 2026 · "+(p.Profile31.Origin341.Evidence.All(c=>c=='E') ?
                "группа по возрасту и амплуа" : "личные данные и групповые оценки");
			string[][] array = PlayerModel.Stats[ForeignQuota.Key(p)].ToArray();
			string text = ((array.Length != 0) ? ("Статистика СЭ · " + string.Join(" + ", array.Select((string[] r) => r[1] + "/" + (int.Parse(r[1]) + 1) % 100 + " (" + r[2] + " игр)"))) : ((SeasonReview.For(p.Id) != null) ? "Подробный отчёт 2025/26" : "Стартовый профиль и доступная история"));
			if (Speed.ContainsKey(p.Id))
			{
				text = text + " · КХЛ " + Speed[p.Id].ToString("F1") + " км/ч";
			}
			return text;
		}

		internal static void OpeningPay(Player p)
		{
			string[] value;
			if (Pay.TryGetValue(p.Id, out value) && p.Team == int.Parse(value[1]))
			{
				int num = (int)Math.Round(Num(value[2]));
				int num2 = (int)Math.Round(Num(value[3]));
				p.Wage = num + num2;
				p.OpeningCommercial = num2;
				p.OpeningExempt = value[4] == "1";
				p.Source = "СЭ, оценка за 2026/27 · база " + value[2] + " млн ₽" + ((num2 == 0) ? " · рекламная часть не раскрыта" : (" + коммерческая часть " + num2 + " млн ₽")) + " · " + value[5];
			}
		}
	}
}
