using System;

namespace HockeyOffice
{
	internal static class Health
	{
		public static int Risk(string id)
		{
			uint num = 2166136261u;
			foreach (char c in id)
			{
				num = (num ^ c) * 16777619;
			}
			return (int)(15 + num % 71);
		}

		public static double Probability(MatchPlayer p, int risk)
		{
			double num = (double)p.IceSeconds / (p.Goalie ? 3600.0 : 1000.0);
			return 1.0 - Math.Pow(0.9938, num * (0.5 + (double)risk / 100.0));
		}

		public static Injury Draw(Random random, MatchPlayer p, int risk, int day)
		{
			if (random.NextDouble() >= Probability(p, risk))
			{
				return null;
			}
			return Diagnose(random, p.Id, day);
		}

		internal static double ContactProbability(int level, int roughness, int vulnerability)
		{
			if (level < 1)
			{
				return 0.0;
			}
			double num;
			switch (level)
			{
			default:
				num = 0.03;
				break;
			case 2:
				num = 0.007;
				break;
			case 1:
				num = 0.0015;
				break;
			}
			double num2 = num;
			return num2 * (0.5 + (double)roughness / 78.0) * (0.65 + 0.007 * (double)vulnerability);
		}

		internal static Injury ContactDraw(Random random, PenaltyVisit visit, int roughness, int vulnerability, int day)
		{
			if (visit.Opponent == null || random.NextDouble() >= ContactProbability(visit.Impact, roughness, vulnerability))
			{
				return null;
			}
			Injury injury = Diagnose(random, visit.Opponent, day, 1.0 + 0.11 * (double)visit.Impact + 0.004 * (double)roughness);
			injury.Source = "Контакт · " + visit.Reason.Split('•')[0].Trim();
			injury.OpponentId = visit.Player;
			injury.IncidentSecond = visit.Start;
			return injury;
		}

		public static Injury Diagnose(Random random, string id, int day, double intensity = 1.0)
		{
			double num = Math.Pow(random.NextDouble(), 1.0 / intensity);
			int num2 = ((num < 0.45) ? random.Next(1, 5) : ((num < 0.75) ? random.Next(5, 22) : ((num < 0.95) ? random.Next(22, 43) : random.Next(43, 91))));
			string text = ((num2 <= 4) ? "Ушиб" : ((num2 <= 21) ? "Повреждение мышц" : ((num2 <= 42) ? "Повреждение связок" : "Тяжёлая травма")));
			string[] array = ((num2 <= 4) ? new string[3] { "бедра", "предплечья", "плеча" } : ((num2 <= 21) ? new string[3] { "паха", "бедра", "спины" } : ((num2 <= 42) ? new string[3] { "колена", "голеностопа", "плеча" } : new string[3] { "колена", "плеча", "голеностопа" })));
			text = text + " " + array[Risk(id + day) % 3];
			Injury injury = new Injury();
			injury.PlayerId = id;
			injury.Day = day;
			injury.ReturnDay = day + 1 + num2;
			injury.Description = text;
			return injury;
		}
	}
}
