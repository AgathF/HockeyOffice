using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class AgentData
	{
		internal static readonly Dictionary<string, string[]> Rows = LeagueData.ReadRows("AgentPool.csv").ToDictionary((string[] r) => r[0]);

		internal static Player Create(string[] r)
		{
			string text = ((r[6] == "G") ? "Вратарь" : ((r[6] == "D") ? "Защитник" : "Нападающий"));
			int[] array = r[8].Split(' ').Select(int.Parse).ToArray();
			int num = People.Rating(text, array);
			int num2 = int.Parse(r[2]);
			int num3 = int.Parse(r[13]);
			Player player = new Player();
			player.Id = r[0];
			player.Name = r[1];
			player.Team = -1;
			player.Position = text;
			player.BirthYear = num2;
			player.HeightCm = int.Parse(r[4]);
			player.BaseWeightKg = int.Parse(r[5]);
			player.Wage = int.Parse(r[7]);
			player.Overall = num;
			player.Attributes = array;
			player.Ceiling = num + Math.Max(1, num2 - 1996);
			object source;
			if (num3 >= 0)
			{
				object obj;
				switch (num3)
				{
				default:
					obj = "Рынок КХЛ, начало августа 2026";
					break;
				case 68:
					obj = "Международный рынок, 08.10.2026";
					break;
				case 32:
					obj = "Рынок НХЛ, 02.09.2026";
					break;
				}
				source = (string)obj + ". Зарплата и интерес к КХЛ смоделированы.";
			}
			else
			{
				source = "Рынок свободных агентов. Зарплата оценочная.";
			}
			player.Source = (string)source;
			player.InjuryRisk = Health.Risk(r[0]);
			player.ClubEntryDay = -1;
			player.FaceoffRating = array[3];
			Player player2 = player;
			PlayerModel.Prospect(player2);
			player2.Contact = int.Parse(r[9]);
			player2.Roughness = int.Parse(r[10]);
			player2.FightTendency = int.Parse(r[11]);
			player2.Discipline = Math.Max(38, 88 - player2.Roughness / 2);
			player2.PrepareDevelopment();
			player2.StartingMarketRating = num;
			player2.StartingMarketWage = player2.Wage;
			return player2;
		}
	}
}
