using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class PositionStats
	{
		internal static readonly ILookup<string, string[]> History = LeagueData.ReadRows("GoalieHistory.csv").ToLookup((string[] r) => r[0]);

		internal static string[] Keeper(int shots, int saves, int against, int seconds)
		{
			return new string[6]
			{
				shots.ToString(),
				saves.ToString(),
				against.ToString(),
				(shots > 0) ? (100.0 * (double)saves / (double)shots).ToString("F2") : "—",
				(seconds > 0) ? (3600.0 * (double)against / (double)seconds).ToString("F2") : "—",
				(seconds > 0) ? MatchPlayer.Clock(seconds) : "—"
			};
		}

		internal static string KeeperLine(IEnumerable<MatchPlayer> players)
		{
			MatchPlayer[] source = players.ToArray();
			int num = source.Sum((MatchPlayer x) => x.Saves);
			int num2 = source.Sum((MatchPlayer x) => x.Against);
			string[] array = Keeper(num + num2, num, num2, source.All((MatchPlayer x) => x.IceSeconds > 0) ? source.Sum((MatchPlayer x) => x.IceSeconds) : 0);
			return num + " сейв. из " + array[0] + " · %ОБ " + array[3] + " · КН " + array[4];
		}

		internal static string Current(Career game, Player p)
		{
			MatchPlayer[] array = (from x in (from m in game.SeasonMatches(game.SeasonYear)
					where m.Stage == 1 && m.Period == 3 && !m.Forfeit
					select m).SelectMany((PeriodGame m) => m.Squad)
				where x.Played && x.Id == p.Id
				select x).ToArray();
			return "Регулярный чемпионат · " + array.Length + " игр · " + ((p.Position == "Вратарь") ? KeeperLine(array) : (array.Sum((MatchPlayer x) => x.Goals) + " Г + " + array.Sum((MatchPlayer x) => x.Assists) + " П = " + array.Sum((MatchPlayer x) => x.Goals + x.Assists) + " О"));
		}
	}
}
