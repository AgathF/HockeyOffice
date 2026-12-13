using System;
using System.Linq;
using HockeyOffice;

internal static class TravelSampleCheck
{
	public static void Main(string[] args)
	{
		int num = ((args.Length == 0) ? 100 : int.Parse(args[0]));
		int[][] array = new int[4][]
		{
			new int[2] { 0, 6 },
			new int[2] { 0, 7 },
			new int[2] { 6, 0 },
			new int[2] { 7, 0 }
		};
		int[] array2 = new int[5] { -1, 0, 1, 3, 7 };
		foreach (int num2 in array2)
		{
			double num3 = 0.0;
			double num4 = 0.0;
			double num5 = 0.0;
			double num6 = 0.0;
			int[][] array3 = array;
			foreach (int[] array4 in array3)
			{
				int num7 = array4[1];
				int away = array4[0];
				Career career = Career.New(away);
				career.BargainingSeed = 42191;
				Player[] array5 = career.Players.Where((Player p) => p.Team == away).ToArray();
				Player[] array6 = array5;
				foreach (Player player in array6)
				{
					if (num2 < 0)
					{
						player.LocationClub = num7;
					}
					else
					{
						player.Relocate(num7);
					}
					for (int num9 = 0; num9 < num2; num9++)
					{
						player.Acclimate();
						player.Fatigue = Math.Max(0.0, player.Fatigue - 12.0);
					}
				}
				num6 += array5.Average((Player p) => p.Efficiency());
				int[] array7 = new int[2]
				{
					career.SystemFor(num7),
					career.SystemFor(away)
				};
				MatchOdds matchOdds = Career.Forecast(career.Profile(num7, array7[0], null, num7), career.Profile(away, array7[1], null, num7), true);
				num5 += matchOdds.AwayGoals;
				for (int num10 = 0; num10 < num; num10++)
				{
					PeriodGame periodGame = career.CreateMatch(num7, away, array7, new Player[2], true, 7501 + num10 * 2741 + away * 353 + num7);
					periodGame.Stage = 1;
					while (periodGame.NextPeriod())
					{
					}
					num3 += (double)periodGame.Regulation[1];
					num4 += (double)periodGame.Regulation[0];
				}
			}
			Console.WriteLine("Rest {0} n={1} efficiency={2:F4} forecast={3:F3} scored={4:F3} allowed={5:F3}", num2, num * array.Length, num6 / (double)array.Length, num5 / (double)array.Length, num3 / (double)(num * array.Length), num4 / (double)(num * array.Length));
		}
	}
}
