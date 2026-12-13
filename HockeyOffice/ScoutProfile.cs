namespace HockeyOffice
{
	public class ScoutProfile
	{
		public readonly string Name;

		public readonly int Days;

		public readonly int Span;

		public readonly int Price;

		public static readonly ScoutProfile[] Market = new ScoutProfile[4]
		{
			new ScoutProfile("Иван Круглов", 2, 8, 1),
			new ScoutProfile("Анна Денисова", 5, 4, 2),
			new ScoutProfile("Олег Нестеров", 3, 2, 4),
			new ScoutProfile("Сергей Рябинин", 3, 4, 3)
		};

		public ScoutProfile(string name, int days, int span, int price)
		{
			Name = name;
			Days = days;
			Span = span;
			Price = price;
		}

		public override string ToString()
		{
			return Name;
		}
	}
}
