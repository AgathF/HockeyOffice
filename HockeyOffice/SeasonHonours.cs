using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class SeasonHonours
	{
		internal static readonly string[][] History = new string[6][]
		{
			new string[3] { "Бомбардир", "Сэм Энэс", "89 очков (32 + 57)" },
			new string[3] { "Снайпер", "Роман Канцеров", "36 голов" },
			new string[3] { "Лидер по передачам", "Владимир Ткачёв", "58 передач" },
			new string[3] { "Результативный защитник", "Дамир Шарипзянов", "67 очков" },
			new string[3] { "Золотая клюшка", "Дамир Шарипзянов", "MVP регулярного чемпионата" },
			new string[3] { "Лучший вратарь", "Никита Серебряков", "Итоги сезона КХЛ" }
		};

		internal static IEnumerable<string[]> Rows(IEnumerable<PeriodGame> matches)
		{
			IEnumerable<PeriodGame> games = matches.Where((PeriodGame m) => m.Stage == 1 && m.Period == 3 && !m.Forfeit);
			var records = (from p in games.SelectMany((PeriodGame m) => m.Squad.Where((MatchPlayer p) => p.Played))
				group p by p.Id into g
				select new
				{
					P = g.First(),
					Games = g.Count(),
					Goals = g.Sum((MatchPlayer p) => p.Goals),
					Assists = g.Sum((MatchPlayer p) => p.Assists),
					Saves = g.Sum((MatchPlayer p) => p.Saves),
					Against = g.Sum((MatchPlayer p) => p.Against),
					Time = g.Sum((MatchPlayer p) => p.IceSeconds)
				}).ToArray();
			if (records.Length == 0)
			{
				yield break;
			}
			var skaters = records.Where(r => !r.P.Goalie);
			try
			{
				string[] array = new string[4] { "Бомбардир", "Снайпер", "Лидер по передачам", "Результативный защитник" };
				foreach (string prize in array)
				{
					
					var rank = (from r in skaters.Where(r => prize != "Результативный защитник" || r.P.Defender)
						select new
						{
							Name = r.P.Name,
							Value = ((prize == "Снайпер") ? r.Goals : ((prize == "Лидер по передачам") ? r.Assists : (r.Goals + r.Assists)))
						} into r
						orderby r.Value descending, r.Name
						select r).ToArray();
					if (rank.Length != 0 && rank[0].Value != 0)
					{
						yield return new string[3]
						{
							prize,
							string.Join(", ", from r in rank.TakeWhile(r => r.Value == rank[0].Value)
								select r.Name),
							rank[0].Value.ToString()
						};
					}
				}
			}
			finally
			{
			}
			var goalies = records.Where(r => r.P.Goalie).ToArray();
			double rate = (double)goalies.Sum(r => r.Saves) / (double)Math.Max(1, goalies.Sum(r => r.Saves + r.Against));
			var best = (from r in goalies
				where r.Time >= 54000 && r.Saves + r.Against > 0
				orderby (double)r.Saves - rate * (double)(r.Saves + r.Against) descending, r.P.Id
				select r).FirstOrDefault();
			if (best != null)
			{
				yield return new string[3]
				{
					"Лучший вратарь",
					best.P.Name,
					PositionStats.Keeper(best.Saves + best.Against, best.Saves, best.Against, best.Time)[3] + " %ОБ · " + ((double)best.Saves - rate * (double)(best.Saves + best.Against)).ToString("+0.0;-0.0;0") + " сейвов к среднему"
				};
			}
		}
	}
}
