using System.Xml.Serialization;

namespace HockeyOffice
{
	public sealed class VhlGame
	{
		[XmlAttribute]
		public int Day;

		[XmlAttribute]
		public int Year;

		[XmlAttribute]
		public int Home;

		[XmlAttribute]
		public int Away;

		[XmlAttribute]
		public int A;

		[XmlAttribute]
		public int B;

		[XmlAttribute]
		public int Stage;

		[XmlAttribute]
		public bool Extra;

		public int Winner
		{
			get
			{
				if (A <= B)
				{
					return Away;
				}
				return Home;
			}
		}
	}
}
