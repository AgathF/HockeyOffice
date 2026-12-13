using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace HockeyOffice
{
	internal static class MarketSearch
	{
		private const int Miss = 1000;

		private const int EditCost = 16;

		private static string[] Words(string value)
		{
			return (from Match m in Regex.Matches((value ?? "").ToLowerInvariant().Replace('ё', 'е'), "[\\p{L}\\p{Nd}]+")
				select m.Value).ToArray();
		}

		private static int Distance(string a, string b)
		{
			int[,] array = new int[a.Length + 1, b.Length + 1];
			for (int i = 0; i <= a.Length; i++)
			{
				array[i, 0] = i;
			}
			for (int j = 0; j <= b.Length; j++)
			{
				array[0, j] = j;
			}
			for (int k = 1; k <= a.Length; k++)
			{
				for (int l = 1; l <= b.Length; l++)
				{
					array[k, l] = Math.Min(array[k - 1, l] + 1, Math.Min(array[k, l - 1] + 1, array[k - 1, l - 1] + ((a[k - 1] != b[l - 1]) ? 1 : 0)));
					if (k > 1 && l > 1 && a[k - 1] == b[l - 2] && a[k - 2] == b[l - 1])
					{
						array[k, l] = Math.Min(array[k, l], array[k - 2, l - 2] + 1);
					}
				}
			}
			return array[a.Length, b.Length];
		}

		private static int WordCost(string query, string word)
		{
			if (query == word)
			{
				return 0;
			}
			if (word.StartsWith(query, StringComparison.Ordinal))
			{
				return 1;
			}
			if (query.Length >= 3 && word.Contains(query))
			{
				return 2;
			}
			if (query.Length < 3 || Math.Abs(query.Length - word.Length) > 2)
			{
				return 1000;
			}
			int num = Distance(query, word);
			if (num > ((query.Length < 5) ? 1 : 2))
			{
				return 1000;
			}
			return num * 16;
		}

		private static int MatchWords(string[] q, string[] name, int index, int used)
		{
			if (index == q.Length)
			{
				return 0;
			}
			int num = 1000;
			for (int i = 0; i < name.Length; i++)
			{
				if ((used & (1 << i)) == 0)
				{
					int num2 = WordCost(q[index], name[i]);
					if (num2 < num)
					{
						num = Math.Min(num, num2 + MatchWords(q, name, index + 1, used | (1 << i)));
					}
				}
			}
			return num;
		}

		public static IEnumerable<Player> Filter(IEnumerable<Player> players, string query)
		{
			string[] words = Words(query);
			if (words.Length == 0)
			{
				return players;
			}
			Player[] source = players.ToArray();
			bool surnameQuery = words.Length == 1 && source.Any((Player p) => Words(p.Name).LastOrDefault() == words[0]);
			return from x in source.Select(delegate(Player p)
				{
					string[] array = Words(p.Name);
					int rank = (surnameQuery ? WordCost(words[0], array.Last()) : MatchWords(words, array, 0, 0));
					if (words.SequenceEqual(array))
					{
						rank = -1;
					}
					return new
					{
						Player = p,
						Rank = rank
					};
				})
				where x.Rank < 48
				orderby x.Rank
				select x.Player;
		}
	}
}
