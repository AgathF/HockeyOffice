using System;

namespace HockeyOffice
{
	public class MatchOdds
	{
		public double HomeGoals;

		public double AwayGoals;

		public double HomeWin;

		public double Draw;

		public double AwayWin;

		public static MatchOdds Calculate(double difference, double baseline = 2.5, double sensitivity = 50.0)
		{
			double num = Math.Max(-30.0, Math.Min(30.0, difference));
			if (baseline < 1.0 || baseline > 4.0 || sensitivity < 30.0 || sensitivity > 100.0)
			{
				throw new ArgumentOutOfRangeException();
			}
			return FromRates(baseline * Math.Exp(num / sensitivity), baseline * Math.Exp((0.0 - num) / sensitivity));
		}

		internal static MatchOdds FromRates(double homeRate, double awayRate)
		{
			MatchOdds matchOdds = new MatchOdds();
			matchOdds.HomeGoals = homeRate;
			matchOdds.AwayGoals = awayRate;
			MatchOdds matchOdds2 = matchOdds;
			double num = Math.Exp(0.0 - matchOdds2.HomeGoals);
			for (int i = 0; i < 40; i++)
			{
				double num2 = Math.Exp(0.0 - matchOdds2.AwayGoals);
				for (int j = 0; j < 40; j++)
				{
					if (i > j)
					{
						matchOdds2.HomeWin += num * num2;
					}
					else if (i == j)
					{
						matchOdds2.Draw += num * num2;
					}
					else
					{
						matchOdds2.AwayWin += num * num2;
					}
					num2 *= matchOdds2.AwayGoals / (double)(j + 1);
				}
				num *= matchOdds2.HomeGoals / (double)(i + 1);
			}
			return matchOdds2;
		}
	}
}
