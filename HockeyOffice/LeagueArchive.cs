using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
	internal sealed class LeagueArchive
	{
		internal readonly string[][] Scores = LeagueData.ReadRows("LeagueScores_2026-12-06.csv");

		private readonly string[][] books = LeagueData.ReadRows("MarketLines.csv");

		private readonly string[][] checks = LeagueData.ReadRows("MarketValidation.csv");

		private readonly string[][] sheets = LeagueData.ReadRows("MatchSheets.csv");

		private readonly string[][] legacy = LeagueData.ReadRows("Matches_2026-27.csv");

		private readonly Career baseline = Career.New(0,null,reference341:true);

		private readonly Dictionary<string, string[]> archiveEvidence = LeagueData.ReadRows("ArchivePlayers.csv").ToDictionary((string[] r) => Key(r[0]));

		private static string Alias(string s)
		{
			switch (s)
			{
			case "Металлург Мг":
				return "Металлург";
			case "Динамо М":
				return "Динамо Москва";
			case "Динамо Мн":
				return "Динамо Минск";
			case "ХК Сочи":
				return "Сочи";
			default:
				return s;
			}
		}

		internal LeagueArchive()
		{
			string[][] scores = Scores;
			foreach (string[] array in scores)
			{
				array[2] = Alias(array[2]);
				array[3] = Alias(array[3]);
			}
		}

		internal string[][] Prices(string[] r)
		{
			return books.Where((string[] b) => b[0] == r[1] && b[1] == r[2] && b[2] == r[3]).ToArray();
		}

		private static string Key(string name)
		{
			string[] array = name.ToLowerInvariant().Replace('ё', 'е').Split(' ');
			return array[0] + " " + array.Last();
		}

		private Player Historical(string[] entry, int team)
		{
			string position = ((entry[5] == "В") ? "Вратарь" : ((entry[5] == "З") ? "Защитник" : "Нападающий"));
			Player p = new Player
			{
				Id = "archive-" + entry[4],
				Name = entry[4],
				Team = team,
				Position = position,
				Overall = 78,
				Ceiling = 88,
				Attributes = Enumerable.Repeat(78, 6).ToArray(),
				TrustCoach = 50
			};
			string[] value;
			if (archiveEvidence.TryGetValue(Key(p.Name), out value))
			{
				LeagueData.ApplySeason(p, value);
			}
			p.Familiarity = (from k in Enumerable.Range(0, 4)
				select (double)Career.StyleLimit(p, k) * ((k == baseline.SystemFor(team)) ? 0.85 : 0.62)).ToArray();
			return p;
		}

		private static string Three(double h, double d, double a)
		{
			return string.Format("{0:P1} / {1:P1} / {2:P1}", h, d, a);
		}

		internal string Detail(string[] r)
		{
			string[][] array = Prices(r);
			if (array.Length == 0 && !sheets.Any((string[] array11) => array11[0] == r[1] && array11[1] == r[2] && array11[2] == r[3]))
			{
				return "Итог за 60 минут " + r[7] + ":" + r[8] + ". В проверенной выборке по этой встрече нет предматчевой линии.";
			}
			StringBuilder stringBuilder = new StringBuilder("П1 / Х / П2 за 60 минут\r\n");
			string[][] array2 = array;
			foreach (string[] array3 in array2)
			{
				double[] array4 = (from s in array3.Skip(4).Take(3)
					select 1.0 / LeagueData.Number(s)).ToArray();
				double num2 = array4.Sum();
				stringBuilder.AppendLine(array3[3] + "   " + string.Join(" / ", array3.Skip(4).Take(3)) + "   →   " + Three(array4[0] / num2, array4[1] / num2, array4[2] / num2) + ((array3.Length > 9 && array3[9].Length > 0) ? (" · " + array3[9].Replace('T', ' ') + " UTC") : ""));
			}
			string day = DateTime.ParseExact(r[1], "dd.MM.yyyy", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd");
			string[] array5 = checks.SingleOrDefault((string[] array11) => array11[0] == day && array11[1] == r[2] && array11[2] == r[3]);
			if (array5 != null)
			{
				stringBuilder.AppendLine("Рынок без маржи (среднее)   " + Three(LeagueData.Number(array5[6]), LeagueData.Number(array5[7]), LeagueData.Number(array5[8])));
				stringBuilder.AppendLine("Командная модель по данным до дня игры   " + Three(LeagueData.Number(array5[3]), LeagueData.Number(array5[4]), LeagueData.Number(array5[5])));
			}
			else
			{
				stringBuilder.AppendLine("Предматчевая линия не подтверждена.");
			}
			SideProfile[] array6 = new SideProfile[2];
			StringBuilder stringBuilder2 = new StringBuilder();
			string fixture = r[1];
			string home = r[2];
			string away = r[3];
			int venue = Array.IndexOf(Hockey.Clubs, home);
			string[][] source = sheets.Where((string[] array11) => array11[0] == fixture && array11[1] == home && array11[2] == away).ToArray();
			for (int i = 0; i < 2; i++)
			{
				string club = r[2 + i];
				int team = Array.IndexOf(Hockey.Clubs, club);
				string[][] names = source.Where((string[] array11) => array11[3] == club).ToArray();
				Player[] source2 = baseline.Players.Where((Player p) => p.Team == team).ToArray();
				Player player = null;
				Player[] available = null;
				if (names.Length > 0)
				{
					available = source2.Where((Player p) => names.Any((string[] array11) => Key(array11[4]) == Key(p.Name))).ToArray();
					string[] g = (from array11 in names
						where array11[5] == "В"
						orderby int.Parse(array11[6]) descending
						select array11).FirstOrDefault();
					stringBuilder.AppendLine(club + " · опознано " + available.Length + " из " + names.Length + " участников. Вратарь с наибольшим числом бросков: " + ((g == null) ? "нет данных" : g[4]) + ".");
					string[] array7 = (from array11 in names
						where available.All((Player p) => Key(p.Name) != Key(array11[4]))
						select array11[4]).ToArray();
					Player[] initial = available;
					available = names.Select((string[] array11) => initial.FirstOrDefault((Player p) => Key(p.Name) == Key(array11[4])) ?? Historical(array11, team)).ToArray();
					if (g != null)
					{
						player = available.First((Player p) => Key(p.Name) == Key(g[4]));
					}
					else
					{
						player = (from p in source2
							where p.Position == "Вратарь"
							orderby p.Overall descending
							select p).FirstOrDefault();
						stringBuilder.AppendLine("Вратарь протокола не определён, для расчёта выбран вратарь стартовой базы.");
					}
					if (array7.Length > 0)
					{
						stringBuilder.AppendLine("Для игроков вне стартовой базы использована архивная или позиционная оценка: " + string.Join(", ", array7));
					}
					stringBuilder2.AppendLine(club + " · рейтинг модели и фактический протокол");
					string[][] array8 = names;
					foreach (string[] x in array8)
					{
						Player[] source3 = available;
						Func<Player, bool> predicate = (Player vp) => Key(vp.Name) == Key(x[4]);
						Player player2 = source3.First(predicate);
						string text = (initial.Contains(player2) ? "" : (archiveEvidence.ContainsKey(Key(player2.Name)) ? " (архив)" : " (ориентир амплуа)"));
						stringBuilder2.AppendLine(player2.Name + " · " + player2.Overall + text + " · " + ((x[5] == "В") ? ("отражено " + x[11] + " из " + x[6]) : (x[7] + " Г + " + x[8] + " П · броски " + x[9] + " · лёд " + x[10])));
					}
				}
				else
				{
					string[] old = legacy.FirstOrDefault((string[] array11) => array11[0] == fixture && array11[1] == home && array11[2] == away && array11.Length > 17);
					if (old != null)
					{
						player = source2.FirstOrDefault((Player p) => p.Id == old[16 + i]);
					}
					stringBuilder.AppendLine(club + " · " + ((player == null) ? "заявку выбрал игровой тренер." : ("известен вратарь " + player.Name + ", полевых выбрал игровой тренер.")));
				}
				array6[i] = baseline.Profile(team, baseline.SystemFor(team), player, venue, available);
			}
			MatchOdds matchOdds = Career.Forecast(array6[0], array6[1], true);
			stringBuilder.AppendLine("Ретроспектива 0.16 по доступным игрокам   " + Three(matchOdds.HomeWin, matchOdds.Draw, matchOdds.AwayWin) + " · ожидаемые шайбы " + matchOdds.HomeGoals.ToString("F2") + ":" + matchOdds.AwayGoals.ToString("F2"));
			stringBuilder.AppendLine("В ретроспективе используются сезонные рейтинги. Фактический результат за 60 минут " + r[7] + ":" + r[8] + ".");
			stringBuilder.Append(stringBuilder2);
			stringBuilder.AppendLine("Источник результата: " + ((array.Length > 0) ? array[0][8] : "https://www.hockeyreview.ru/khl/42973-khl-calendar.html"));
			string[][] array9 = array;
			foreach (string[] array10 in array9)
			{
				stringBuilder.AppendLine(array10[3] + ": " + array10[7]);
			}
			return stringBuilder.ToString();
		}
	}
}
