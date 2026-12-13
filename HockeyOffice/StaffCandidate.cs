namespace HockeyOffice
{
	public partial class StaffCandidate
	{
		public string Name;

		public string Origin;

		public string Employer;

		public int Role;

		public int Skill;

		public int Price;

		public int Profile;

		public int Native = -1;

		public int ReadyYear;

		public string FromId;

		public static readonly string[] Roles = new string[6] { "Главный тренер", "Большинство", "Меньшинство", "Вратари", "Психолог", "Финансовый советник" };

		public static readonly StaffCandidate[] Pool = new StaffCandidate[12]
		{
			new StaffCandidate("Инна Баринова", 5, 94, 12, 0),
			new StaffCandidate("Игорь Корнеев", 5, 83, 6, 0),
			new StaffCandidate("Лев Громов", 5, 70, 2, 0),
			new StaffCandidate("Дмитрий Рябыкин", 0, 82, 16, 1),
			new StaffCandidate("Роман Ротенберг", 0, 79, 18, 0),
			new StaffCandidate("Максим Смельницкий", 1, 90, 8, 0),
			new StaffCandidate("Алексей Емелин", 2, 84, 6, 1),
			new StaffCandidate("Алексей Семёнов", 3, 83, 5, 0),
			new StaffCandidate("Антон Зеленов", 3, 78, 3, 1),
			new StaffCandidate("Татьяна Огородова", 4, 84, 5, 0),
			new StaffCandidate("Константин Бочавер", 4, 91, 9, 1),
			new StaffCandidate("Станислав Наумов", 4, 80, 4, 0)
		};

		public StaffCandidate()
		{
		}

		public StaffCandidate(string name, int role, int skill, int price, int profile)
		{
			Name = name;
			Role = role;
			Skill = skill;
			Price = price;
			Profile = profile;
		}

		public int StyleRating(int style)
		{
			CoachCard coachCard = ((Role == 0) ? CoachCard.Find(Name) : null);
			if (coachCard == null)
			{
				return Skill + ((Profile != 0) ? new int[4] { -5, 7, -2, 3 } : new int[4] { 7, -2, 0, -10 })[style];
			}
			return coachCard.Styles[style];
		}
	}
}
