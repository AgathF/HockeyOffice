namespace HockeyOffice
{
	public class ClubStaff
	{
		public int PowerPlay;

		public int PenaltyKill;

		public int Goalkeeping;

		public int Psychology;

		public int LastSession = -1;

		public static ClubStaff[] Start()
		{
			return new ClubStaff[2]
			{
				new ClubStaff
				{
					PowerPlay = 85,
					PenaltyKill = 76,
					Goalkeeping = 82,
					Psychology = 78
				},
				new ClubStaff
				{
					PowerPlay = 78,
					PenaltyKill = 86,
					Goalkeeping = 79,
					Psychology = 84
				}
			};
		}

		public static string Approach(int team)
		{
			if (team != 0)
			{
				return "Тренер сочетает скорость с отбором, распределяет смены ровнее и использует сдерживающую тройку.";
			}
			return "Тренер ищет завершителя, распасовщика и партнёра для подстраховки. В концовке чаще доверяет лидерам.";
		}
	}
}
