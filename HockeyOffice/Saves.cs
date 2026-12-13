using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
	public static partial class Saves
	{
		public static string FileFor(int club)
		{
			return Path.Combine(Path.GetDirectoryName(LegacyFileFor(club)), "v0.10", "club-" + club + ".xml");
		}

		public static string PreviousFileFor(int club)
		{
			string text = Path.Combine(Path.GetDirectoryName(LegacyFileFor(club)), "v0.9", "club-" + club + ".xml");
			if (!File.Exists(text))
			{
				return LegacyFileFor(club);
			}
			return text;
		}

		public static string LegacyFileFor(int club)
		{
			return Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME") ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HockeyOfficePrototype", "club-" + club + ".xml");
		}

		public static void Write(Career c, string path)
		{
			path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
			string text = Path.Combine(Path.GetDirectoryName(path), Guid.NewGuid().ToString("N") + ".tmp");
			try
			{
				using (FileStream stream = File.Create(text))
				{
					Write41(c, stream);
                    if (c.Room != null) stream.Flush(true);
				}
				if (File.Exists(path))
				{
					File.Replace(text, path, c.Room == null ? Backup41(path, c) : path + ".bak");
					if (string.Equals(c.BackupBeforeCompact, path, StringComparison.OrdinalIgnoreCase)) c.BackupBeforeCompact = null;
				}
				else
				{
					File.Move(text, path);
				}
			}
			finally
			{
				if (File.Exists(text))
				{
					File.Delete(text);
				}
			}
		}

		public static Career Read(string path)
		{
			using (FileStream stream = File.OpenRead(path))
			{
				Career career = Read41(stream);
				PilotRoster.Expand(career);
				LeagueExpansion.Prepare(career);
				career.ApplyPlayerModel();
				career.PrepareStyles();
				career.RepairNumbers();
				career.PrepareStaffMarket();
				bool original = career.ImportedCurrent == null;
				career.RestoreCalendar();
				if (original && career.Games.Count > 0) career.BackupBeforeCompact = Path.GetFullPath(path);
				career.PrepareAccounts();
				if (career.Players.Any((Player p) => p.StartingMarketRating == 0))
				{
					career.PrepareMarketOrigins(Career.New(career.Club));
				}
				career.ImportLegacyJournal();
				career.RestoreClubEntryDays();
				Dictionary<string, Player> seed = People.Start().ToDictionary((Player p) => p.Id);
				foreach (Player item in career.Players.Where((Player x) => x.BirthYear == 0 && seed.ContainsKey(x.Id)))
				{
					item.BirthYear = seed[item.Id].BirthYear;
				}
				foreach (int item2 in career.Players.Where((Player p) => p.Team == career.Club).SelectMany((Player p) => p.AppearanceDays).Distinct())
				{
					if (!career.MatchDays.Contains(item2))
					{
						career.MatchDays.Add(item2);
					}
				}
				foreach (Player player in career.Players)
				{
					player.PrepareDevelopment();
					player.PreparePhysique();
				}
				career.ImportLegacyReports();
				career.GrantStarterScout();
				career.ReleaseAgents040(true);
				career.InitFarm();
				career.Migrate41();
				career.RestoreProgress();
				foreach (Report item3 in career.Reports.Where((Report r) => r.ReadyDay > career.Day && r.StartedDay < 0))
				{
					item3.StartedDay = career.Day;
				}
				return career;
			}
		}
	}
}
