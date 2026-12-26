using System.Collections.Generic;

namespace HockeyOffice
{
	public sealed class ClubAccount
	{
		public Commerce6 Retail6;
        [System.Xml.Serialization.XmlElement("Plan21")]
        public List<Plan21> Spending21 = new List<Plan21>();
        internal readonly List<Trip21> Routes21 = new List<Trip21>();
        internal IEnumerable<Trip21> Trips21()
        {
            foreach(var r in Routes21)yield return r;
            foreach(var e in Journal)
                if(e.Description!=Career.Trips21 && e.Travel+e.Lodging>0)
                    yield return new Trip21 { Day=e.Day,Route=e.Description,Travel=e.Travel,Lodging=e.Lodging };
        }

		public Facilities63 Site63 = new Facilities63();

		internal ClubAccount Preview63()
		{
			var copy = (ClubAccount)MemberwiseClone();
			copy.Site63 = Site63.Copy();
			return copy;
		}

		public double Loyalty = 55.0;

		public double ReferencePrice;

		public int Campaign;

		public int Medics;

		public int MedicalUntil;

		public int OverdraftDays;

		public long Guaranteed;

		public List<BoxOffice> Orders = new List<BoxOffice>();

		public int Work = -1;

		public int Completion;

		public int Transport;

		public int CampMode = 1;

		public int CampYear;

		public int PassYear;

		public int PassCount;

		public int Discount = 15;

		public int Agreement = -1;

		public int ThroughSeason;

		public int Lease;

		public int LeaseSeason;

		public int EventMonth = -1;

		public int LastDay = -1;

		public int PoolYear;

		public int Trust = 60;

		public int DebtMonths;

		public int RedDays;

		public long Debt;

		public long Accrued;
        public long Unpaid73,Accrued73,Paid73;
        public int RescueYear73;

		public double PayFraction;

		public bool Started;

		public string Review;

		public int Ticket;

		public int Food = 380;

		public int Drink = 180;

		public int Shirt = 3200;

		public int ParkingFee = 450;

		public int Parking;

		public int Plots;

		public int UsedPlots;

		public int ExtraSeats;

		public int Shops;

		public int Sponsor;

		public int BaseFunding;

		public int LastMonth = -1;

		public int LastGate = -1;

		public double Condition;

		public int LastTrip = -1;

		public int LastFrom = -1;

		public int LastTo = -1;

		public int LastCash;

		public int Opened;

		public int OpeningMillions;

		public long Remainder;

		public List<ClubEntry> Journal = new List<ClubEntry>();

		// Read newest receipts in ledger order without materialising all prior seasons.
		internal IEnumerable<ClubEntry> RecentGates19(int count, int through = int.MaxValue)
		{
			for (int i = Journal.Count - 1; i >= 0 && count > 0; i--)
			{
				var entry = Journal[i];
				if (entry.Capacity <= 0 || entry.Day > through) continue;
				count--;
				yield return entry;
			}
		}

		public int PricePlan;

		public long SupportAdjustment;

		public int LastBoardReview = -1;
	}
}
