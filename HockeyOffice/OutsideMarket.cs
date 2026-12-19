using System.Linq;

namespace HockeyOffice
{
	internal static class OutsideMarket
	{
		internal static readonly string[][] Rows = NhlData82.Outside(LeagueData.ReadRows("OutsideCoaches.csv"));

		internal static string[] CardRow(string[] r)
		{
			return new string[1] { r[0] }.Concat(r[4].Split(' ')).Concat(new string[4]
			{
				"",
				r[5],
				"Старт рынка: " + r[1] + ((r[2] == "") ? "" : (" · " + r[2])) + ". Условия переезда, оклад и готовность к переговорам заданы для игровой карьеры.",
				r[6]
			}).ToArray();
		}

		internal static StaffCandidate Candidate(string[] r)
		{
			CoachCard coachCard = CoachCard.Find(r[0]);
			StaffCandidate staffCandidate = new StaffCandidate(r[0], 0, coachCard.Communication, int.Parse(r[3]), (coachCard.Preferred != 0) ? 1 : 0);
			staffCandidate.Origin = r[1];
			staffCandidate.Employer = r[2];
			return staffCandidate;
		}
	}
}
