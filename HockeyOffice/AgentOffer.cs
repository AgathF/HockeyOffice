namespace HockeyOffice
{
	public class AgentOffer
	{
		public string PlayerId;

        public string BidId;
        public string Intent17,Plan17;

		public int Club;

		public int Wage;
        [System.Xml.Serialization.XmlAttribute,System.ComponentModel.DefaultValue(0)] public int Cut29;
        internal long Rub29=>Pay29.Rub(Wage,Cut29);

		public int Years;

		public int Role;

		public int Due;

		public int Signing;
		public bool Automatic41;
        public bool Cross85;
        public bool ShouldSerializeCross85()=>Cross85;
	}
}
