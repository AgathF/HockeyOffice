using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
	public partial class Career
    {
        internal const int CurrentFormat84=3;
        [XmlAttribute] public int Format84;
    }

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
			c.ValidateNhl82();
            c.ValidateDraft84();
            c.ValidateInternational85();
            c.Format84=Career.CurrentFormat84;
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
					if (string.Equals(c.PreviousSlot31, path, StringComparison.OrdinalIgnoreCase))
                    {
                        // Compare a re-read before replacing the old slot. The rollback copy
                        // survives further cooperative autosaves and rotation of .bak.
                        var verified=Read(text);
                        if (verified.Day!=c.Day || verified.Games.Count!=c.Games.Count ||
                            verified.Everyone31().Count()!=c.Everyone31().Count() ||
                            verified.Room?.Id!=c.Room?.Id || verified.OfficialSheets.Count!=c.OfficialSheets.Count)
                            throw new InvalidDataException("Не удалось проверить перенос. Исходный слот сохранён.");
                        var backup=path+(c.Preserve343?".pre-g343.bak":c.Migrated342?".pre-g342.bak":".pre-0415.bak");
                        if(File.Exists(backup)) backup+="."+Guid.NewGuid().ToString("N");
                        File.Replace(text,path,backup);
                        c.PreviousSlot31=null;
                    }
                    else File.Replace(text, path, c.Room == null ? Backup41(path, c) : path + ".bak");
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
				Career career;
                try { career=Read41(stream); }
                catch(InvalidOperationException ex) { throw new InvalidDataException("Не удалось прочитать поля сохранения. Проверьте версию и резервную копию.",ex); }
                if(career.Room!=null && !Session.ValidRoom(career.Room))
                    throw new InvalidDataException("Версия совместной партии не поддерживается.");
                career.CheckRegistry7();
                if(!career.Offices7.Contains(career.Club) || career.Day<0 || career.Players.Count==0)
                    throw new InvalidDataException("Нет состава, клуба или даты сохранения.");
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
					career.PrepareMarketOrigins(career.HasNhl82 ? career : Career.New(career.Club,null,reference341:true));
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
				career.RestoreFinance41();
				career.RestoreProgress();
				foreach (Report item3 in career.Reports.Where((Report r) => r.ReadyDay > career.Day && r.StartedDay < 0))
				{
					item3.StartedDay = career.Day;
				}
				if (career.ProfileSchema31==0)
                {
                    career.StartProfiles31();
                    career.PreviousSlot31=Path.GetFullPath(path);
                }
                if(career.Migrated342) career.PreviousSlot31=Path.GetFullPath(path);
                if(career.SkillsVersion341==OpeningSkills341.Previous342 && !career.Compatible343)
                {
                    career.Preserve343=career.Compatible343=true;
                    career.PreviousSlot31=Path.GetFullPath(path);
                }
                career.ValidateProfiles31();
                career.ValidateNhl82();
                if(career.Format84<2 && career.HasNhl82){career.MigrateMinutes84();career.OpenDraftBook84(true);}
                career.ValidateDraft84();
                career.ValidateInternational85();
                career.BeginImportance64();
                return career;
			}
		}
	}
}
