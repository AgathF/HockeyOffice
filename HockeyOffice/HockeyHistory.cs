using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
	internal static class HockeyHistory
	{
		private static readonly Lazy<string[][]> History = new Lazy<string[][]>(Read);

		private static string[][] Read()
		{
			string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PlayerHistory.csv");
			if (!File.Exists(path))
			{
				return new string[0][];
			}
			return (from l in File.ReadAllLines(path).Skip(1)
				select l.Split(';') into c
				where c.Length == 11
				select c).ToArray();
		}

		public static IEnumerable<string[]> Rows(string id)
		{
			return History.Value.Where((string[] r) => r[0] == id);
		}

		public static string PreviousClub(Player p)
		{
			if (p.Retired)
			{
				return "Завершил игровую карьеру";
			}
			if (p.Team < 0)
			{
				return "Свободный агент";
			}
			string[][] array = (from r in Rows(p.Id)
				where r[2] == Hockey.Clubs[p.Team] && r[3] == "КХЛ"
				select r).ToArray();
			if (array.Length == 0)
			{
				return "Матчи КХЛ за этот клуб до 01.08.2026: нет подтверждённых записей";
			}
			return string.Format("КХЛ за {0} до 01.08.2026: {1} матч. ({2} в регулярке, {3} в плей-офф) по архиву", Hockey.Clubs[p.Team], array.Sum((string[] r) => int.Parse(r[5])), array.Where((string[] r) => r[4] == "РЧ").Sum((string[] r) => int.Parse(r[5])), array.Where((string[] r) => r[4] == "ПО").Sum((string[] r) => int.Parse(r[5])));
		}
	}
}
