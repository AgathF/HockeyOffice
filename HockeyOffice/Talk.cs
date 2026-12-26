namespace HockeyOffice
{
	public class Talk
	{
		public string PlayerId;

		public string LastReply;

		public int Round;

		public int BlockedUntil;

		public int PreviousFee;

		public int PreviousWage;
        [System.Xml.Serialization.XmlAttribute,System.ComponentModel.DefaultValue(0)] public int PreviousCut29;

		public int PreviousYears;

		public int PreviousRole;

		public int PreviousBonus;

		public int FeeSteps;

		public int WageSteps;

		public int Seller = -2;
	}
}
