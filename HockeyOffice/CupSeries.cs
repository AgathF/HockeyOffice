using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	public sealed class CupSeries
	{
		public int Stage;

		public int Home;

		public int Away;

		public int FirstDay;

		public bool Retried16;
		public bool ShouldSerializeRetried16() => Retried16;

		public List<int> Winners = new List<int>();

		public int Wins(int club)
		{
			return Winners.Count((int t) => t == club);
		}

		public int Champion()
		{
			if (Wins(Home) != 4)
			{
				if (Wins(Away) != 4)
				{
					return -1;
				}
				return Away;
			}
			return Home;
		}

		public int NextDay()
		{
			return FirstDay + 2 * Winners.Count;
		}

		public int Venue()
		{
			int num = Winners.Count + 1;
			if (num != 1 && num != 2 && num != 5 && num != 7)
			{
				return Away;
			}
			return Home;
		}
	}
}
