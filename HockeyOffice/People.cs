using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	public static class People
	{
		private static Player Make(string id, string name, int club, string pos, int wage, string source, int ceiling, bool known, int[] skills, int[] character)
		{
			Player player = new Player();
			player.Id = id;
			player.Name = name;
			player.Team = club;
			player.Position = pos;
			player.Wage = wage;
			player.Source = source;
			player.Ceiling = ceiling;
			player.Known = known;
			player.Attributes = skills;
			player.Overall = Rating(pos, skills);
			player.Leadership = character[0];
			player.Discipline = character[1];
			player.Teamwork = character[2];
			player.FightTendency = character[3];
			return player;
		}

		public static int Rating(string pos, int[] skills)
		{
			return (int)Math.Round(RawRating(pos, skills));
		}

		internal static double RawRating(string pos, int[] skills)
		{
			int[] weights = ((!(pos == "Защитник")) ? ((!(pos == "Вратарь")) ? new int[6] { 3, 3, 3, 2, 1, 1 } : new int[6] { 2, 4, 1, 3, 4, 2 }) : new int[6] { 2, 1, 3, 2, 5, 2 });
			return (double)skills.Select((int v, int i) => v * weights[i]).Sum() / (double)weights.Sum();
		}

		public static List<Player> Start()
		{
			int[] character = new int[4] { 50, 50, 50, 50 };
			List<Player> list = new List<Player>();
			list.Add(Make("aim", "Данил Аймурзин", 0, "Нападающий", 75, "Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна. Также «Фонтанка».", 92, true, new int[6] { 87, 85, 88, 86, 71, 70 }, character));
			list.Add(Make("ata", "Василий Атанасов", 0, "Нападающий", 50, "Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна.", 91, true, new int[6] { 91, 86, 81, 88, 69, 64 }, character));
			list.Add(Make("sev", "Егор Савиков", 0, "Защитник", 15, "Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна.", 89, false, new int[6] { 79, 68, 78, 75, 82, 76 }, character));
			list.Add(Make("lis", "Адам Лишка", 1, "Нападающий", 40, "Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна. Сумму также публиковал Sports.ru.", 87, true, new int[6] { 82, 80, 78, 79, 83, 85 }, character));
			list.Add(Make("sko", "Александр Скоренов", 1, "Нападающий", 19, "Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна.", 84, false, new int[6] { 83, 80, 73, 78, 70, 70 }, character));
			list.Add(Make("greg", "Томас Грегуар", 1, "Защитник", 45, "Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна.", 88, true, new int[6] { 79, 81, 88, 84, 79, 72 }, character));
			list.Add(Make("sam", "Александр Самойлов", 1, "Вратарь", 20, "Оценка BelarusHockey по прежнему договору. В августе договор изменился.", 88, false, new int[6] { 84, 88, 64, 79, 83, 86 }, character));
			List<Player> list2 = list;
			int[] array = new int[7] { 2002, 2002, 2002, 1999, 1999, 1998, 1997 };
			for (int i = 0; i < list2.Count; i++)
			{
				list2[i].BirthYear = array[i];
			}
			return list2;
		}
	}
}
