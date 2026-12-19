using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class ForeignQuota
	{
		internal const int Limit = 5;

		internal const string KeeperWarning = "В основной команде уже есть вратарь-легионер. Допускается только один.";

		private static readonly Dictionary<string, string[]> data = LeagueData.ReadRows("ForeignPlayers.csv").ToDictionary((string[] r) => r[0]);

		internal static bool Applies(int team)
		{
			if (team >= 0 && !Nhl82.Is(team) && team != 8 && team != 9)
			{
				return team != 21;
			}
			return false;
		}

		private static string[] Record(Player p)
		{
			string[] value;
			if (p != null && p.Id != null && AgentData.Rows.TryGetValue(p.Id, out value))
			{
				return new string[6]
				{
					p.Id,
					p.Name,
					value[3],
					(value[3] == "Россия" || value[3] == "Беларусь") ? "0" : "1",
					"",
					""
				};
			}
			if (p == null || p.Id == null || !data.TryGetValue(p.Id, out value))
			{
				return null;
			}
			return value;
		}

		internal static bool Counts(Player p, int season)
		{
			string[] array = Record(p);
			if (array==null && !string.IsNullOrEmpty(p?.NhlCountry82))
                return p.NhlCountry82!="RUS" && p.NhlCountry82!="BLR" && p.NhlCountry82!="Россия" && p.NhlCountry82!="Беларусь";
            if (array != null && array[3] == "1")
			{
				if (!(array[5] == ""))
				{
					return season < int.Parse(array[5]);
				}
				return true;
			}
			return false;
		}

		internal static string Country(Player p)
		{
			if(!string.IsNullOrEmpty(p?.NhlCountry82))return p.NhlCountry82;
			string[] array = Record(p);
			if (array != null)
			{
				return array[2];
			}
			return "";
		}

		internal static string Key(Player p)
		{
			string[] array = Record(p);
			if (array == null || !(array[4] != ""))
			{
				return p.Id;
			}
			return array[4];
		}

		internal static IEnumerable<Player> Unique(IEnumerable<Player> source)
		{
			return from g in source.GroupBy(Key)
				select g.FirstOrDefault((Player p) => p.Id == g.Key) ?? g.First();
		}
	}
}
