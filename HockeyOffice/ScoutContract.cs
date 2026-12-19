namespace HockeyOffice
{
	public class ScoutContract
	{
		public string Name;

		public int ThroughDay;

		public int Salary36;

		public bool ShouldSerializeSalary36() => Salary36>0;
	}
}
