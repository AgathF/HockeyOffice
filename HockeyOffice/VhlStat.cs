using System.Xml.Serialization;

namespace HockeyOffice
{
	public sealed class VhlStat
	{
		[XmlAttribute]
		public string Id;

		[XmlAttribute]
		public string Name;

		[XmlAttribute]
		public string Position;

		[XmlAttribute]
		public int Year;

		[XmlAttribute]
		public int Team;

		[XmlAttribute]
		public int Games;

		[XmlAttribute]
		public int Minutes;

		[XmlAttribute]
		public int Goals;

		[XmlAttribute]
		public int Assists;

		[XmlAttribute]
		public int Shots;

		[XmlAttribute]
		public int Against;

		public GoalieLog5 Decisions5;

		[XmlAttribute]
		public int Stage;

		public string SaveRate
		{
			get
			{
				if (Shots != 0)
				{
					return (100.0 - 100.0 * (double)Against / (double)Shots).ToString("F1") + "%";
				}
				return "—";
			}
		}
	}
}
