using System;
using System.Linq;
using HockeyOffice;

public class SimulationProbes
{
	private static void Run(Career c, int home, int away, bool reserve, int samples)
	{
		int[] array = new int[2]
		{
			c.SystemFor(home),
			c.SystemFor(away)
		};
		Player[] array2 = new Player[2];
		if (reserve)
		{
			string first = c.Profile(away, array[1], null, home).Starter;
			array2[1] = (from p in c.Players
				where p.Team == away && p.Position == "Вратарь" && p.Name != first
				orderby p.Overall descending
				select p).First();
		}
		SideProfile home2 = c.Profile(home, array[0], null, home);
		SideProfile sideProfile = c.Profile(away, array[1], array2[1], home);
		MatchOdds matchOdds = Career.Forecast(home2, sideProfile, true);
		int[] array3 = new int[3];
		int num = 0;
		int num2 = 0;
		for (int num3 = 1; num3 <= samples; num3++)
		{
			PeriodGame periodGame = c.CreateMatch(home, away, array, array2, true, num3 * 81931);
			while (periodGame.NextPeriod())
			{
			}
			int num4 = periodGame.Regulation[0];
			int num5 = periodGame.Regulation[1];
			num += num4;
			num2 += num5;
			array3[(num4 <= num5) ? ((num4 == num5) ? 1 : 2) : 0]++;
		}
		Console.WriteLine("{0} - {1}, {2}: {3:F1}/{4:F1}/{5:F1} -> {6:F1}/{7:F1}/{8:F1}, xG {9:F2}-{10:F2}, actual {11:F2}-{12:F2}", Hockey.Clubs[home], Hockey.Clubs[away], sideProfile.Starter, 100.0 * matchOdds.HomeWin, 100.0 * matchOdds.Draw, 100.0 * matchOdds.AwayWin, 100.0 * (double)array3[0] / (double)samples, 100.0 * (double)array3[1] / (double)samples, 100.0 * (double)array3[2] / (double)samples, matchOdds.HomeGoals, matchOdds.AwayGoals, (double)num / (double)samples, (double)num2 / (double)samples);
	}

	public static void RunScenarios(int n)
	{
		Career c = Career.New(0);
		Run(c, 2, 16, false, n);
		Run(c, 16, 2, false, n);
		Run(c, 0, 2, false, n);
		Run(c, 0, 2, true, n);
		Run(c, 1, 18, false, n);
		Run(c, 18, 1, false, n);
	}
}
