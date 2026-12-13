using System;

namespace HockeyOffice
{
	internal sealed class DefenceReview
	{
		internal string Id;

		internal int Games;

		internal int Seconds;

		internal int Blocks;

		internal int Takeaways;

		internal int Intercepts;

		internal int Original;

		internal static readonly DefenceReview[] Reviewed = new DefenceReview[2]
		{
			new DefenceReview
			{
				Id = "sim100005",
				Games = 60,
				Seconds = 1081,
				Blocks = 42,
				Takeaways = 25,
				Intercepts = 26,
				Original = 70
			},
			new DefenceReview
			{
				Id = "sim100010",
				Games = 58,
				Seconds = 806,
				Blocks = 12,
				Takeaways = 12,
				Intercepts = 18,
				Original = 73
			}
		};

		internal int Estimate()
		{
			double num = 3600.0 / (double)(Games * Seconds);
			return (int)Math.Round(Math.Min(90.0, 65.0 + 4.0 * num * (0.5 * (double)Blocks + (double)Takeaways + 0.75 * (double)Intercepts)));
		}

		internal string Note()
		{
			return string.Format("Основание оценки обороны · регулярный чемпионат 2025/26. Матчи {0}, среднее время {1}, блоки {2}, отборы {3}, перехваты {4}. Источник — матч-центр ХК «Авангард».", Games, MatchPlayer.Clock(Seconds), Blocks, Takeaways, Intercepts);
		}
	}
}
