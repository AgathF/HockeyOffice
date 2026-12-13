using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class Measurements
	{
		internal static readonly Dictionary<string, string[]> Profiles = LeagueData.ReadRows("PlayerMeasurements.csv").ToDictionary((string[] r) => r[0]);

		internal static int Height(Player p)
		{
			if (!(p.Position == "Нападающий"))
			{
				return 186;
			}
			return 183;
		}

		internal static int Weight(Player p)
		{
			if (!(p.Position == "Защитник"))
			{
				return 85;
			}
			return 89;
		}

		internal static double Bound(double value, double low, double high)
		{
			return Math.Max(low, Math.Min(high, value));
		}
	}
}
