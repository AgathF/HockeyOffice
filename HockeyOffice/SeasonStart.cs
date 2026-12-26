using System.Xml.Serialization;

namespace HockeyOffice
{
	public sealed class SeasonStart
	{
		[XmlAttribute]
		public int Year;

		[XmlAttribute]
		public double WeightKg;

		[XmlAttribute]
		public double MuscleKg;

		[XmlAttribute]
		public double FatKg;

		[XmlAttribute]
		public int BodyDay;

		[XmlAttribute]
		public int Day;

		[XmlAttribute]
		public int Team;

		[XmlAttribute]
		public int Rating;

		public int Low9, High9, Observer9;
		public int[] Baseline9;

		[XmlAttribute]
		public int Wage;

		[XmlAttribute]
		public int MarketWage;

		[XmlAttribute]
		public int Fee;

		[XmlAttribute]
		public string Source;

		[XmlAttribute]
		public int[] Skills;

		internal void RecordBody(Player p, int day)
		{
			BodyDay = day;
			p.PreparePhysique();
			WeightKg = p.WeightKg;
			MuscleKg = p.MuscleChangeKg;
			FatKg = p.FatChangeKg;
		}
	}
}
