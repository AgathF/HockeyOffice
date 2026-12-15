using System;
using System.Linq;

namespace HockeyOffice
{
	public static class PilotRoster
	{
		private const string F = "Нападающий";

		private const string D = "Защитник";

		private const string G = "Вратарь";

		private static readonly int[][] Templates = new int[7][]
		{
			new int[6] { 4, 1, 0, 3, -5, -3 },
			new int[6] { 0, 5, 0, 2, -4, -2 },
			new int[6] { 1, -1, 5, 4, -2, -3 },
			new int[6] { 0, -1, -1, 0, 4, 4 },
			new int[6] { -1, -4, 0, -2, 6, 4 },
			new int[6] { 2, 1, 5, 2, 0, -3 },
			new int[6] { 1, 4, -9, 0, 3, 2 }
		};

		private static Player Row(string id, string name, string position, int level, int profile, int weight)
		{
			int[] array = Templates[profile].Select((int v) => level + v).ToArray();
			int num = People.Rating(position, array);
			Player player = new Player();
			player.Id = id;
			player.Name = name;
			player.Position = position;
			player.Attributes = array;
			player.Overall = num;
			player.Ceiling = Math.Min(99, num + 5);
			player.Wage = weight;
			player.Leadership = 50;
			player.Discipline = 50;
			player.Teamwork = 50;
			player.FightTendency = 50;
			player.Source = "Июльский список клуба. Зарплата, навыки и потенциал — игровые оценки.";
			return player;
		}

		private static Player[] Additions(int team)
		{
			if (team == 0)
			{
				return new Player[21]
				{
					Row("ivanov", "Сергей Иванов", "Вратарь", 81, 6, 33),
					Row("pleshkov", "Артемий Плешков", "Вратарь", 79, 6, 25),
					Row("maklyukov", "Алексей Маклюков", "Защитник", 78, 4, 40),
					Row("semin", "Владислав Сёмин", "Защитник", 77, 4, 37),
					Row("zaitsev", "Никита И. Зайцев", "Защитник", 81, 4, 75),
					Row("murphy", "Тревор Мерфи", "Защитник", 83, 5, 75),
					Row("pedan", "Андрей Педан", "Защитник", 78, 4, 55),
					Row("sapego", "Сергей Сапего", "Защитник", 78, 5, 50),
					Row("galenyuk", "Данила Галенюк", "Защитник", 75, 4, 18),
					Row("weiss", "Линус Вайссбак", "Нападающий", 79, 2, 30),
					Row("glotov", "Василий Глотов", "Нападающий", 80, 0, 25),
					Row("chebykin", "Николай Чебыкин", "Нападающий", 77, 3, 40),
					Row("goldobin", "Николай Голдобин", "Нападающий", 84, 2, 40),
					Row("grimaldi", "Рокко Гримальди", "Нападающий", 83, 1, 92),
					Row("dish", "Никита Дишковский", "Нападающий", 76, 0, 15),
					Row("zykov", "Валентин Зыков", "Нападающий", 80, 3, 45),
					Row("korotky", "Матвей Короткий", "Нападающий", 74, 0, 12),
					Row("nedop", "Никита Недопёкин", "Нападающий", 73, 0, 10),
					Row("plotnikov", "Сергей Плотников", "Нападающий", 80, 3, 60),
					Row("romanov", "Владислав Ю. Романов", "Нападающий", 75, 2, 15),
					Row("wilson", "Скотт Уилсон", "Нападающий", 79, 1, 60)
				};
			}
			return new Player[21]
			{
				Row("korolev", "Тимофей Королёв", "Вратарь", 72, 6, 8),
				Row("skotnikov", "Всеволод Скотников", "Вратарь", 78, 6, 18),
				Row("gusev", "Максим Гусев", "Защитник", 73, 4, 12),
				Row("burenov", "Николай Буренов", "Защитник", 76, 4, 16),
				Row("grudinin", "Владимир Грудинин", "Защитник", 80, 5, 20),
				Row("davydov", "Тимофей Давыдов", "Защитник", 77, 4, 16),
				Row("zhukov", "Артем Жуков", "Защитник", 74, 4, 12),
				Row("kaldis", "Иоаннис Калдис", "Защитник", 81, 5, 35),
				Row("artamonov", "Никита Артамонов", "Нападающий", 80, 0, 15),
				Row("graf", "Егор Граф", "Нападающий", 76, 2, 16),
				Row("tankov", "Кирилл Танков", "Нападающий", 76, 2, 16),
				Row("yan", "Денис Ян", "Нападающий", 80, 1, 25),
				Row("abrosimov", "Руслан Абросимов", "Нападающий", 78, 3, 23),
				Row("veryaev", "Данил Веряев", "Нападающий", 76, 3, 20),
				Row("dumbadze", "Давид Думбадзе", "Нападающий", 77, 3, 20),
				Row("ivantsov", "Илья Иванцов", "Нападающий", 77, 2, 20),
				Row("kazulaev", "Даниил Казулаев", "Нападающий", 70, 0, 8),
				Row("kvochko", "Илья Квочко", "Нападающий", 75, 0, 15),
				Row("okunev", "Иван Окунев", "Нападающий", 71, 0, 8),
				Row("podshivalov", "Иван Подшивалов", "Нападающий", 78, 3, 22),
				Row("pyanov", "Эмиль Пьянов", "Нападающий", 72, 1, 10)
			};
		}

		public static void Expand(Career career)
		{
			if (career.PilotVersion >= 1)
			{
				return;
			}
			for (int i = 0; i < 2; i++)
			{
				Player[] array = Additions(i);
				int num = career.OtherPayroll[i];
				int num2 = array.Sum((Player p) => p.Wage);
				int num3 = 0;
				int num4 = 0;
				Player[] array2 = array;
				foreach (Player player in array2)
				{
					num4 += player.Wage;
					int num6 = (int)Math.Round((double)num * (double)num4 / (double)num2);
					player.Wage = num6 - num3;
					num3 = num6;
					player.Team = i;
					player.ClubEntryDay = 0;
					career.Players.Add(player);
				}
				career.OtherPayroll[i] -= num3;
			}
			career.PilotVersion = 1;
		}
	}
}
