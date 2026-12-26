using System.ComponentModel;

namespace HockeyOffice
{
	public sealed class ClubEntry
	{
		public Receipt6 Detail6;
        public Bill65 Trace65;

		[DefaultValue(0)] public int Signing;
		[DefaultValue(false)] public bool ExemptSigning41;

		[DefaultValue(0)] public int Price;

		[DefaultValue(0)] public int Day;

		[DefaultValue(-1)] public int Opponent = -1;

		[DefaultValue(0)] public int Crowd;

		[DefaultValue(0)] public int Capacity;

		public string Description;

		[DefaultValue(0L)] public long Tickets;

		[DefaultValue(0L)] public long Food;

		[DefaultValue(0L)] public long Drinks;

		[DefaultValue(0L)] public long Merch;

		[DefaultValue(0L)] public long Parking;

		[DefaultValue(0L)] public long Partners;

		[DefaultValue(0L)] public long Costs;

		[DefaultValue(0L)] public long Salary;
        public long Rescue73,Due73;
        public bool ShouldSerializeRescue73()=>Rescue73!=0;
        public bool ShouldSerializeDue73()=>Due73!=0;

		[DefaultValue(0L)] public long Travel;

		[DefaultValue(0L)] public long Investment;

		[DefaultValue(0L)] public long Other;

		[DefaultValue(0L)] public long Operations;

		[DefaultValue(0L)] public long Founder;

		[DefaultValue(0L)] public long Region;

		[DefaultValue(0L)] public long League;

		[DefaultValue(0L)] public long Events;

		[DefaultValue(0L)] public long Passes;

		[DefaultValue(0L)] public long Rent;

		[DefaultValue(0L)] public long Settlement;

		[DefaultValue(0L)] public long StaffCost;

		[DefaultValue(0L)] public long Lodging;

		[DefaultValue(0L)] public long Camp;

		[DefaultValue(0L)] public long Interest;

		[DefaultValue(0L)] public long DebtFlow;
        public long FundFlow16;
        public bool ShouldSerializeFundFlow16()=>FundFlow16!=0;

		[DefaultValue(0L)] public long Bonus;

		[DefaultValue(0L)] public long Insurance;

		public long Net
		{
			get
			{
				return -Operations + Founder + Region + League + Events + Passes + DebtFlow + FundFlow16 - Rent - Settlement - StaffCost - Lodging - Camp - Interest - Bonus - Insurance + Tickets + Food + Drinks + Merch + Parking + Partners + Other - Costs - Salary - Travel - Investment;
			}
		}
	}
}
