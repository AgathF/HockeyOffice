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

        internal Box21 Box=new Box21();
        public string Sheet24 { get => Box.Legacy; set => Box=new Box21(value); }
        [XmlAttribute] public bool Full24;
        public bool ShouldSerializeFull24()=>Full24;
        [XmlAttribute] public bool Forfeit24;
        public bool ShouldSerializeForfeit24()=>Forfeit24;
        [XmlAttribute] public string Reason15;

		public int Winner
		{
			get
			{
                if(Forfeit24 && A==B)return -1;
				if (A <= B)
				{
					return Away;
				}
				return Home;
			}
		}
	}
}
