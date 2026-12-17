using System;
using System.Linq;

namespace HockeyOffice
{
	internal static class Calibration
	{
		private static readonly double[][] Data = Registry7.Calibration((from row in LeagueData.ReadRows("TeamCalibration.csv")
			select row.Skip(1).Select(LeagueData.Number).ToArray()).ToArray());

		internal static double TiedPace
		{
			get
			{
				return Data[0][10];
			}
		}

		internal static double Goals(SideProfile attack, SideProfile opponent, int home)
		{
			double[] array = Data[attack.Team];
			double[] array2 = Data[opponent.Team];
			double num = attack.Attack - array[4] - 0.65 * (opponent.Defence - array2[5]) - 0.35 * (opponent.Goalie - array2[6]);
			double num2 = Math.Sqrt(attack.Tempo / array[7] * (opponent.Tempo / array2[7]));
			double num3 = Career.ExpectedSpecialFactor(Math.Exp((double)(attack.PowerPlay - opponent.PenaltyKill) / 100.0));
			double num4 = Career.ExpectedSpecialFactor(Math.Exp((array[8] - array2[9]) / 100.0));
			return Math.Max(0.35, Math.Min(8.0, Math.Exp(array[0] + (double)home * array[1] + array[2] + array2[3] + num / 40.0) * num2 * num3 / num4));
		}
	}
}
