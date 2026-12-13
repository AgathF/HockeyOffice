using System;

namespace HockeyOffice
{
	internal static class CloseGames
	{
		internal static MatchOdds Forecast(double home, double away, double tiedPace)
		{
			double[] array = new double[65];
			double[] array2 = new double[65];
			double num = Math.Exp((0.0 - home) * 5.0 / 6.0);
			for (int i = 0; i < 30; i++)
			{
				double num2 = Math.Exp((0.0 - away) * 5.0 / 6.0);
				for (int j = 0; j < 30; j++)
				{
					array[32 + i - j] += num * num2;
					num2 *= away * 5.0 / 6.0 / (double)(j + 1);
				}
				num *= home * 5.0 / 6.0 / (double)(i + 1);
			}
			MatchOdds matchOdds = new MatchOdds();
			matchOdds.HomeGoals = home * 5.0 / 6.0;
			matchOdds.AwayGoals = away * 5.0 / 6.0;
			MatchOdds matchOdds2 = matchOdds;
			for (int k = 0; k < 20; k++)
			{
				Array.Clear(array2, 0, 65);
				double num3 = (1.0 - (1.0 - tiedPace) * array[32]) / 120.0;
				matchOdds2.HomeGoals += home * num3;
				matchOdds2.AwayGoals += away * num3;
				for (int l = 1; l < 64; l++)
				{
					double num4 = ((l == 32) ? tiedPace : 1.0) / 120.0;
					array2[l] += array[l] * (1.0 - (home + away) * num4);
					array2[l + 1] += array[l] * home * num4;
					array2[l - 1] += array[l] * away * num4;
				}
				double[] array3 = array;
				array = array2;
				array2 = array3;
			}
			matchOdds2.Draw = array[32];
			for (int m = 0; m < 32; m++)
			{
				matchOdds2.AwayWin += array[m];
				matchOdds2.HomeWin += array[33 + m];
			}
			return matchOdds2;
		}
	}
}
