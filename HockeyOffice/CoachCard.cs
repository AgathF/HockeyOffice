using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class CoachCard
	{
		internal const int Baseline = 75;

		internal const string SeasonSource = "https://www.sport-express.net/hockey/L/khl/2025-2026/trainers/";

		internal readonly string Name;

		internal readonly string Record;

		internal readonly string CareerNote;

		internal readonly string Decision;

		internal readonly string[] Sources;

		internal readonly int[] Styles;

		internal readonly int Flex;

		internal readonly int Communication;

		internal readonly int Dialogue;

		internal readonly int Youth;

		internal readonly int Veterans;

		internal readonly int Stars;

		private static readonly Dictionary<string, CoachCard> Cards = (from r in LeagueData.ReadRows("CoachEvidence.csv").Concat(OutsideMarket.Rows.Select(OutsideMarket.CardRow))
			select new CoachCard(r)).ToDictionary((CoachCard c) => c.Name, StringComparer.Ordinal);

		internal int Preferred
		{
			get
			{
				return Array.IndexOf(Styles, Styles.Max());
			}
		}

		internal int Overall
		{
			get
			{
				return (int)Math.Round(0.45 * (double)Styles.Max() + 0.25 * Styles.Average() + 0.15 * (double)Communication + 0.15 * (double)(Youth + Veterans + Stars) / 3.0);
			}
		}

		internal string Groups
		{
			get
			{
				return "Молодые " + Youth + "   ·   Ветераны " + Veterans + "   ·   Звёзды " + Stars + "   ·   Диалог с менеджером " + Dialogue;
			}
		}

		private CoachCard(string[] r)
		{
			Name = r[0];
			Styles = r.Skip(1).Take(4).Select(int.Parse)
				.ToArray();
			Flex = int.Parse(r[5]);
			Communication = int.Parse(r[6]);
			Dialogue = int.Parse(r[7]);
			Youth = int.Parse(r[8]);
			Veterans = int.Parse(r[9]);
			Stars = int.Parse(r[10]);
			Record = r[11];
			CareerNote = r[12];
			Decision = r[13];
			Sources = r[14].Split('|');
		}

		internal static CoachCard Find(string name)
		{
			CoachCard value;
			if (name == null || !Cards.TryGetValue(name, out value))
			{
				return null;
			}
			return value;
		}

		internal int GroupSkill(Player p, int year)
		{
			int num = year - p.BirthYear;
			int num2 = ((num >= 16 && num <= 22) ? Youth : ((p.BirthYear > 0 && num >= 32) ? Veterans : 75));
			if (p.Overall < 86)
			{
				return num2;
			}
			if (p.BirthYear > 0 && ((num >= 16 && num <= 22) || num >= 32))
			{
				return (int)Math.Round((double)(num2 + Stars) / 2.0);
			}
			return Stars;
		}

		internal string Dossier()
		{
			List<string> list = new List<string>();
			list.Add("Оценка на 1 августа 2026 года");
			list.Add("");
			list.Add("Сильнейшая система в игре — " + Hockey.Styles[Preferred] + ".");
			list.Add(string.Join("   ·   ", Hockey.Styles.Select((string s, int i) => s + " " + Styles[i])));
			list.Add("Общая оценка " + Overall + "   ·   Тактическая гибкость " + Flex + "   ·   Общение с командой " + Communication);
			list.Add(Groups);
			list.Add("");
			List<string> list2 = list;
			if (Record.Length > 0)
			{
				string[] array = Record.Split('/');
				list2.Add("Сезон КХЛ 2025/26, включая плей-офф: " + array[0] + " побед в " + array[1] + " матчах тренера.");
			}
			list2.AddRange(new string[10] { CareerNote, "", Decision, "", "Как читать оценки", "75 — базовое значение. Выше 85 — выраженная игровая специализация. Процент побед зависит и от состава, поэтому не переводится напрямую в мастерство.", "В игре молодые — до 22 лет включительно, ветераны — с 32 лет, звёзды — от 86 общего рейтинга. Профиль влияет на отбор в состав, темп тренировочного прогресса и реакцию на поражения. Совпадающие специализации не складываются.", "Гибкость влияет на смену системы, диалог с менеджером — на обсуждение звеньев. При нехватке сведений об отношениях используется базовая оценка.", "", "Материалы" });
			if(!TesterView21.Enabled)return string.Join(Environment.NewLine,list2.Take(list2.Count-2));
			list2.AddRange(Sources);
			if (Record.Length > 0)
			{
				list2.Add("https://www.sport-express.net/hockey/L/khl/2025-2026/trainers/");
			}
			return string.Join(Environment.NewLine, list2);
		}
	}
}
