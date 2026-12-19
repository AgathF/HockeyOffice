using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HockeyOffice
{
	internal static class LeagueExpansion
	{
		private static readonly string[][] Players = ReadRows();

		private static string[][] ReadRows()
		{
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LeaguePlayers.csv"))
			{
				using (StreamReader streamReader = ((stream == null) ? File.OpenText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LeaguePlayers.csv")) : new StreamReader(stream)))
				{
					return (from row in streamReader.ReadToEnd().Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(1)
						select row.Split(';')).ToArray();
				}
			}
		}

		internal static int OriginalNumber(string id, int club)
		{
			string[] array = Players.FirstOrDefault((string[] r) => r[0] == id && r[1] == club.ToString());
			if (array != null)
			{
				return int.Parse(array[4]);
			}
			return 0;
		}

		private static Player NewPlayer(string[] row,bool imported)
		{
			int team = int.Parse(row[1]);
			int num = int.Parse(row[5]);
			string text = row[0];
			if(imported) return new Player { Id=text,Name=row[2],Team=team,Position=row[3],
                Wage=num,ClubEntryDay=0,Source="Июльский список клуба." };
			Random random = new Random(int.Parse(text.Substring(3)));
			int level = 72 + (int)Math.Round((double)Math.Min(90, num) * 0.15);
			int[] array = (from i in Enumerable.Range(0, 6)
				select level + random.Next(-5, 6)).ToArray();
			int num2 = People.Rating(row[3], array);
			Player player = new Player();
			player.Id = text;
			player.Name = row[2];
			player.Team = team;
			player.Position = row[3];
			player.Attributes = array;
			player.Overall = num2;
			player.Ceiling = Math.Min(99, num2 + random.Next(3, 9));
			player.Wage = num;
			player.Leadership = 50;
			player.Discipline = 50;
			player.Teamwork = 50;
			player.FightTendency = 50;
			player.ClubEntryDay = 0;
			player.Source = "Июльский список клуба. Навыки, потенциал и зарплата заданы для игры.";
			return player;
		}

		public static void Prepare(Career c)
		{
			if (c.FullLeague)
			{
				c.ReviewStartingSkills();
				return;
			}
			bool expandedLeague = c.ExpandedLeague;
			Array.Resize(ref c.OtherPayroll, Hockey.OpeningClubs.Length);
			Array.Resize(ref c.Cash, Hockey.OpeningClubs.Length);
			if (!expandedLeague)
			{
				c.Cash[2] = 250;
				c.Cash[3] = 300;
			}
			for (int i = 4; i < Hockey.OpeningClubs.Length; i++)
			{
				c.Cash[i] = 260;
			}
			Array.Resize(ref c.Staff, Hockey.OpeningClubs.Length);
			if (!expandedLeague)
			{
				c.Staff[2] = new ClubStaff
				{
					PowerPlay = 80,
					PenaltyKill = 88,
					Goalkeeping = 85,
					Psychology = 80
				};
				c.Staff[3] = new ClubStaff
				{
					PowerPlay = 86,
					PenaltyKill = 81,
					Goalkeeping = 83,
					Psychology = 78
				};
			}
			for (int j = 4; j < Hockey.OpeningClubs.Length; j++)
			{
				c.Staff[j] = new ClubStaff
				{
					PowerPlay = 78,
					PenaltyKill = 78,
					Goalkeeping = 78,
					Psychology = 78
				};
			}
			c.PracticePlan = c.PracticePlan.Concat(Enumerable.Repeat(-1, Hockey.OpeningClubs.Length - c.PracticePlan.Length)).ToArray();
			string[][] players = Players;
			foreach (string[] r in players)
			{
				int num = int.Parse(r[1]);
				List<Player> players2 = c.Players;
				Predicate<Player> match = (Player x) => x.Id == r[0];
				Player player = players2.Find(match);
				if (player == null && num >= 2)
				{
					player = NewPlayer(r,c.HasSkills341);
					c.Players.Add(player);
				}
				if (player != null && player.Team == num && (!expandedLeague || num >= 4))
				{
					player.Jersey = int.Parse(r[4]);
				}
			}
			foreach (Player player3 in c.Players)
			{
				player3.InjuryRisk = Health.Risk(player3.Id);
				if (player3.Team >= 0 && (!expandedLeague || player3.Team >= 4))
				{
					c.AssignJersey(player3, player3.Team);
				}
				if(!c.HasSkills341) LeagueData.Rate(player3);
			}
			int team;
			for (team = 4; team < Hockey.OpeningClubs.Length; team++)
			{
				Player[] array = c.Players.Where((Player p) => p.Team == team).ToArray();
				int num2 = array.Sum((Player p) => p.Wage);
				if (num2 > 950)
				{
					Player[] array2 = array;
					foreach (Player player2 in array2)
					{
						player2.Wage = Math.Max(1, (int)Math.Floor((double)player2.Wage * 945.0 / (double)num2));
					}
				}
				c.OtherPayroll[team] = Math.Max(0, 525 - array.Sum((Player p) => p.Wage));
			}
			c.ExpandedLeague = true;
			c.FullLeague = true;
            if(c.HasSkills341) c.DefenceReviewed=c.Season2025Reviewed=true;
            else c.ReviewStartingSkills();
		}
	}
}
