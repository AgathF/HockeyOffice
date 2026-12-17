using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class RecruitmentStaff
	{
		private static readonly Dictionary<string, int[]> staff = LeagueData.ReadRows("ClubOffices.csv").ToDictionary((string[] r) => r[0], (string[] r) => r.Skip(1).Select(int.Parse).ToArray());

		internal static int Rating(int team, int role)
		{
			return team>=Registry7.First ? 72 : staff[Hockey.Clubs[team]][role];
		}

		internal static IEnumerable<StaffCandidate> Directors()
		{
			return Hockey.Teams.Select(delegate(int team)
			{
				int num = Rating(team, 0);
				return new StaffCandidate("Финансист · " + Hockey.Clubs[team], 5, num, Math.Max(2, (num - 60) / 3), 0)
				{
					Native = team
				};
			});
		}
	}
}
