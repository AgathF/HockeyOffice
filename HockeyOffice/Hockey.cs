using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	public static class Hockey
	{
		public static readonly string[] OpeningClubs = LeagueData.Teams.Select((string[] r) => r[0]).ToArray();

		public static readonly string[] Clubs = Registry7.Locations.Select(r=>r[0]).ToArray();

		public static readonly string[] Coaches = Registry7.Locations.Select((string[] r) => r[1]).ToArray();

		public static readonly int[] CoachAdaptability = Coaches.Select((string name) => CoachCard.Find(name)?.Flex ?? 75).ToArray();

		public static readonly int[] CoachCommunication = Coaches.Select((string name) => CoachCard.Find(name)?.Communication ?? 75).ToArray();

		public static readonly int[] StartingStyle = Coaches.Select((string name) => CoachCard.Find(name)?.Preferred ?? 1).ToArray();

		public static readonly string[] Styles = new string[4] { "Контроль шайбы", "Быстрый переход", "Высокий форчек", "Средняя зона" };

		public static readonly string[] Roles = new string[3] { "Ротация", "Основной состав", "Ведущая роль" };

		public static readonly string[] Skills = new string[6] { "Катание", "Бросок", "Пас", "Контроль шайбы", "Оборона", "Силовая борьба" };

		public static readonly string[] GoalieSkills = new string[6] { "Перемещение", "Реакция", "Пас клюшкой", "Контроль отскока", "Выбор позиции", "Игра вблизи" };

		public static readonly string[] StyleDetails = new string[4] { "Розыгрыш под контролем, короткий пас и поддержка игрока с шайбой.", "Быстрый выход после отбора. Длинный или диагональный пас на свободного партнёра.", "Давление на выход соперника из зоны. Нужны скорость и борьба у борта.", "Перекрыть центр и линии передач, дождаться ошибки и вернуть шайбу." };

		private static readonly int[][] Weights = new int[12][]
		{
			new int[6] { 2, 1, 6, 7, 1, 1 },
			new int[6] { 7, 4, 5, 1, 1, 0 },
			new int[6] { 5, 2, 1, 1, 2, 7 },
			new int[6] { 2, 1, 2, 1, 9, 3 },
			new int[6] { 1, 1, 6, 5, 4, 1 },
			new int[6] { 5, 1, 7, 1, 4, 0 },
			new int[6] { 4, 1, 1, 1, 5, 6 },
			new int[6] { 1, 0, 2, 1, 10, 4 },
			new int[6] { 2, 2, 5, 5, 3, 1 },
			new int[6] { 4, 2, 7, 1, 3, 1 },
			new int[6] { 5, 6, 1, 1, 3, 2 },
			new int[6] { 1, 2, 0, 5, 6, 4 }
		};

		public static IEnumerable<int> Teams
		{
			get
			{
				return Enumerable.Range(0, OpeningClubs.Length);
			}
		}

		public static int DefaultOpponent(int team)
		{
            if(Nhl82.Is(team))return Nhl82.First+(team-Nhl82.First+1)%32;
			if (team != 0)
			{
				return 0;
			}
			return 1;
		}

		internal static int[] Priorities(string position, int style)
		{
			return Weights[style + ((position == "Вратарь") ? 8 : ((position == "Защитник") ? 4 : 0))];
		}

		public static string StyleKeys(string position, int style)
		{
			int[] weights = Priorities(position, style);
			return string.Join(" + ", from i in (from i in Enumerable.Range(0, 6)
					orderby weights[i] descending
					select i).Take(2)
				select ((position == "Вратарь") ? GoalieSkills : Skills)[i].ToLowerInvariant());
		}

		public static int Weighted(int[] skills, int[] weights)
		{
			return (int)Math.Round((double)skills.Select((int v, int i) => v * weights[i]).Sum() / (double)weights.Sum());
		}

		public static int Fit(Player p, int style)
		{
			return Fit(p, style, (int v) => v);
		}

		internal static int Fit(Player p, int style, Func<int, int> estimate)
		{
			int num = Weighted(p.Attributes.Select(estimate).ToArray(), Priorities(p.Position, style));
			if (p.Position == "Вратарь")
			{
				return num;
			}
			int num2 = estimate(p.Discipline);
			int num3 = estimate(p.Teamwork);
			int num4 = estimate(p.Contact);
			double num5;
			switch (style)
			{
			default:
				num5 = 0.09 * (double)(num2 - 60) + 0.05 * (double)(num3 - 60);
				break;
			case 2:
				num5 = 0.115 * (double)(num4 - 42) + 0.04 * (double)(num2 - 60);
				break;
			case 1:
				num5 = 0.04 * (double)(num3 - 60) + 0.03 * (double)(num2 - 60);
				break;
			case 0:
				num5 = 0.09 * (double)(num3 - 60);
				break;
			}
			double num6 = num5;
			return Math.Max(1, Math.Min(99, (int)Math.Round((double)num + num6)));
		}

		public static int CoachSkill(int club, int style)
		{
			return CoachCard.Find(Coaches[club]).Styles[style];
		}
	}
}
