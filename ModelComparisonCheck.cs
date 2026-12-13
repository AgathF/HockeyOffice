using System;
using System.Linq;
using HockeyOffice;

public static class ModelComparisonCheck
{
	public static void Main(string[] args)
	{
		int num = ((args.Length == 0) ? 64 : int.Parse(args[0]));
		Career career = Career.New(0);
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		double num8 = 0.0;
		double num9 = 0.0;
		double num10 = 0.0;
		double num11 = 0.0;
		double num12 = 0.0;
		double num13 = 0.0;
		for (int i = 0; i < 22; i++)
		{
			int num14 = (i + ((args.Length > 1) ? int.Parse(args[1]) : 11)) % 22;
			int[] array = new int[2]
			{
				career.SystemFor(i),
				career.SystemFor(num14)
			};
			MatchOdds matchOdds = Career.Forecast(career.Profile(i, array[0], null, i), career.Profile(num14, array[1], null, i), true);
			int num15 = 0;
			int num16 = 0;
			int num17 = 0;
			int num18 = 0;
			for (int j = 0; j < num; j++)
			{
				PeriodGame periodGame = career.CreateMatch(i, num14, array, new Player[2], true, 42101 * j + 13 * i + ((args.Length > 2) ? int.Parse(args[2]) : 0));
				periodGame.Stage = 1;
				while (periodGame.NextPeriod())
				{
				}
				int num19 = periodGame.Regulation[0];
				int num20 = periodGame.Regulation[1];
				num15 += num19;
				num16 += num20;
				if (num19 > num20)
				{
					num18++;
				}
				if (num19 == num20)
				{
					num17++;
				}
				num7 += periodGame.ShotLog.Count((LocatedShot s) => s.Second <= 3600);
				num13 += (double)((num19 + num20) * (num19 + num20));
				num2++;
			}
			if (args.Length > 3)
			{
				Console.WriteLine("{0}-{1}: {2:F1} {3:F1} vs {4:F1} {5:F1}", i, num14, (double)num15 / (double)num, (double)num16 / (double)num, matchOdds.HomeGoals, matchOdds.AwayGoals);
			}
			num3 += num15;
			num4 += num16;
			num6 += num17;
			num5 += num18;
			num8 += matchOdds.HomeGoals * (double)num;
			num9 += matchOdds.AwayGoals * (double)num;
			num10 += matchOdds.HomeWin * (double)num;
			num11 += matchOdds.Draw * (double)num;
			num12 += Math.Abs((double)num15 - (double)num * matchOdds.HomeGoals) + Math.Abs((double)num16 - (double)num * matchOdds.AwayGoals);
		}
		Console.WriteLine("n={0} home={1:F3} away={2:F3} total={3:F3} shots={4:F3} W={5:F2} D={6:F2} L={7:F2} MAEteam={8:F3} SEtotal={9:F3}", num2, (double)num3 / (double)num2, (double)num4 / (double)num2, (double)(num3 + num4) / (double)num2, (double)num7 / (double)num2, 100.0 * (double)num5 / (double)num2, 100.0 * (double)num6 / (double)num2, 100.0 * (double)(num2 - num6 - num5) / (double)num2, num12 / (double)(2 * num2), Math.Sqrt((num13 / (double)num2 - Math.Pow((double)(num3 + num4) / (double)num2, 2.0)) / (double)(num2 - 1)));
		Console.WriteLine("forecast home={0:F3} away={1:F3} total={2:F3} W={3:F2} D={4:F2} L={5:F2}", num8 / (double)num2, num9 / (double)num2, (num8 + num9) / (double)num2, 100.0 * num10 / (double)num2, 100.0 * num11 / (double)num2, 100.0 * ((double)num2 - num11 - num10) / (double)num2);
	}
}
