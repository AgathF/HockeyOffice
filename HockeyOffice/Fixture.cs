using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class Fixture
	{
		internal int Day;

		internal int Home;

		internal int Away;

		internal static readonly DateTime Start = new DateTime(2026, 8, 1);

		internal static readonly Fixture[] Regular = (from r in LeagueData.ReadRows("Calendar.csv")
			select new Fixture
			{
				Day = (DateTime.ParseExact(r[0], "yyyy-MM-dd", CultureInfo.InvariantCulture) - Start).Days,
				Home = Array.IndexOf(Hockey.Clubs, r[1]),
				Away = Array.IndexOf(Hockey.Clubs, r[2])
			}).ToArray();

		internal static readonly HashSet<int> West = new HashSet<int>
		{
			0, 1, 2, 9, 10, 11, 16, 17, 18, 20,
			21
		};
	}
}
