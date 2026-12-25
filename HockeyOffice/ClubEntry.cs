namespace HockeyOffice
{
	public sealed class ClubEntry
	{
		public Receipt6 Detail6;
        public Bill65 Trace65;

		public int Signing;
		public bool ExemptSigning41;

		public int Price;

		public int Day;

		public int Opponent = -1;

		public int Crowd;

		public int Capacity;

		public string Description;

		public long Tickets;

		public long Food;

		public long Drinks;

		public long Merch;

		public long Parking;

		public long Partners;

		public long Costs;

		public long Salary;
        public long Rescue73,Due73;
        public bool ShouldSerializeRescue73()=>Rescue73!=0;
        public bool ShouldSerializeDue73()=>Due73!=0;

		public long Travel;

		public long Investment;

		public long Other;

		public long Operations;

		public long Founder;

		public long Region;

		public long League;

		public long Events;

		public long Passes;

		public long Rent;

		public long Settlement;

		public long StaffCost;

		public long Lodging;

		public long Camp;

		public long Interest;

		public long DebtFlow;
        public long FundFlow16;
        public bool ShouldSerializeFundFlow16()=>FundFlow16!=0;

		public long Bonus;

		public long Insurance;

		public long Net
		{
			get
			{
				return -Operations + Founder + Region + League + Events + Passes + DebtFlow + FundFlow16 - Rent - Settlement - StaffCost - Lodging - Camp - Interest - Bonus - Insurance + Tickets + Food + Drinks + Merch + Parking + Partners + Other - Costs - Salary - Travel - Investment;
			}
		}
	}
}
