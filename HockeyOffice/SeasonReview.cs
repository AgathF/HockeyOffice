using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class SeasonReview
	{
		private static readonly Dictionary<string, SeasonReview> Rows = LeagueData.ReadRows("SeasonReview.csv").ToDictionary((string[] r) => r[0], (string[] r) => new SeasonReview(r));

		private readonly string league;

		private readonly string source;

		private readonly int games;

		private readonly int ice;

		private readonly int goals;

		private readonly int assists;

		private readonly int shots;

		private readonly int hits;

		private readonly int blocks;

		private readonly int takeaways;

		private readonly int intercepts;

		private readonly int saves;

		private readonly int[] prior;

		private static readonly Dictionary<string, int> LeaderPoints = LeagueData.ReadRows("ScoringLeaders.csv").ToDictionary((string[] r) => r[0], (string[] r) => int.Parse(r[1]));

		private SeasonReview(string[] r)
		{
			league = r[2];
			games = int.Parse(r[3]);
			ice = int.Parse(r[4]);
			goals = Stat(r[5]);
			assists = Stat(r[6]);
			shots = Stat(r[7]);
			hits = Stat(r[8]);
			blocks = Stat(r[9]);
			takeaways = Stat(r[10]);
			intercepts = Stat(r[11]);
			saves = Stat(r[12]);
			prior = r[13].Split(',').Select(int.Parse).ToArray();
			source = r[14];
		}

		private static int Stat(string value)
		{
			if (value.Length != 0)
			{
				return int.Parse(value);
			}
			return -1;
		}

		internal static double LaneReading(Player p)
		{
			if(p.Profile31!=null) return p.Profile31.Mark(p.Profile31.Goalie?"g_pass_read":"hockey_sense");
			SeasonReview seasonReview = For(p.Id);
			if (seasonReview == null || seasonReview.intercepts < 0)
			{
				return p.Attributes[4];
			}
			double num = (double)seasonReview.ice / 60.0;
			double v = 65.0 + (double)(7 * seasonReview.intercepts * 60) / num - (double)((seasonReview.league == "МХЛ") ? 9 : 0);
			return (num * (double)Bound(v) + (double)(300 * p.Attributes[4])) / (num + 300.0);
		}

		internal static SeasonReview For(string id)
		{
			SeasonReview value;
			if (!Rows.TryGetValue(id, out value))
			{
				return null;
			}
			return value;
		}

		internal static double ScoringPremium(string id)
		{
			int value;
			if (!LeaderPoints.TryGetValue(id, out value))
			{
				return 0.0;
			}
			return Math.Min(12.0, (double)(value - 32) * 0.28);
		}

		internal double PreviousPerformance(Player p)
		{
			if (league != "КХЛ")
			{
				return 0.0;
			}
			MarketRecord marketRecord = new MarketRecord();
			marketRecord.Games = games;
			marketRecord.Points = goals + assists;
			marketRecord.Saves = saves;
			marketRecord.Against = shots - saves;
			return marketRecord.Performance(p);
		}

		internal void Apply(Player player)
		{
			if(player.Detailed341) return;
			int[] array = (int[])prior.Clone();
			if (saves >= 0)
			{
				double num = ((double)saves + 320.25) / (double)(shots + 350);
				int num2 = Bound(78.0 + (num - 0.915) * 530.0);
				int[] array2 = new int[3] { 1, 3, 4 };
				foreach (int num3 in array2)
				{
					array[num3] = num2;
				}
			}
			else
			{
				double num4 = 3600.0 / (double)ice;
				double confidence = Math.Min(1.0, (double)ice / 18000.0);
				double level = ((league == "МХЛ") ? 9 : ((league == "SHL") ? 2 : 0));
				Func<double, int> func = (double v) => Bound(74.0 + confidence * (v - 74.0 - level));
				double num5 = ((double)goals + 4.0) / (double)(shots + 45);
				array[1] = func(65.0 + 1.05 * (double)shots * num4 + 55.0 * num5 + (double)(4 * goals) * num4);
				array[2] = func(68.0 + (double)(12 * assists) * num4);
				if (hits >= 0)
				{
					array[5] = func(68.0 + 3.5 * (double)hits * num4);
				}
				if (blocks >= 0 && takeaways >= 0 && intercepts >= 0)
				{
					array[4] = func(Math.Min(90.0, 65.0 + 4.0 * num4 * (0.5 * (double)blocks + (double)takeaways + 0.75 * (double)intercepts)));
				}
			}
			for (int num6 = 0; num6 < prior.Length; num6++)
			{
				int before=player.Attributes[num6];
				player.Attributes[num6] = Math.Max(1, Math.Min(100, before + array[num6] - prior[num6]));
				player.Adjust31(num6, player.Attributes[num6]-before);
			}
			player.Overall = People.Rating(player.Position, player.Attributes);
			player.Ceiling = Math.Max(player.Ceiling, player.Overall);
		}

		private static int Bound(double v)
		{
			return (int)Math.Round(Math.Max(55.0, Math.Min(96.0, v)));
		}

		internal string Note()
		{
			string text = ((saves >= 0) ? ("Сейвы " + saves + " из " + shots + " (" + (100.0 * (double)saves / (double)shots).ToString("F1") + "%). Общая оценка игры в воротах применена к реакции, позиции и отскокам.") : ("Голы " + goals + ", передачи " + assists + ", броски " + shots + ", среднее время " + MatchPlayer.Clock((int)Math.Round((double)ice / (double)games)) + ", силовые " + hits + ", блоки " + blocks + ((intercepts < 0) ? ". Отборы и перехваты отсутствуют, оборона по шаблону." : (", отборы " + takeaways + ", перехваты " + intercepts + "."))));
			return "Регулярный сезон 2025/26 · " + league + " · " + games + " игр. " + text + " Источник: " + source;
		}
	}
}
