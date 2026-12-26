namespace HockeyOffice
{
	public class StaffContract
	{
		public string Name;

		public int Club;

		public int Role;

		public int Until;

		public int Previous;

		public decimal Salary;

        // Only needed while a prepaid extension overlaps an earlier rate.
        public decimal FirstSalary30;
        public bool ShouldSerializeFirstSalary30()=>FirstSalary30>0;
	}
}
