namespace HockeyOffice
{
	public class PenaltyVisit
	{
		[System.Xml.Serialization.XmlAttribute("pp41")]
        [System.ComponentModel.DefaultValue((byte)0)]
        public byte Seen41;

        [System.Xml.Serialization.XmlAttribute, System.ComponentModel.DefaultValue(0)]
		public int Assessed321;

		public string Player;

		public string Reason;

		public string Opponent;

		public int Impact;

		public bool Confrontation;

		public bool TimeLoss;

		public bool Coincidental;

		public int Side;

		public int Start;

		public int Released;

		public int Minutes = 2;

		public int Misconduct;

		public int NextEnd
		{
			get
			{
				if (Minutes != 4 || Released != Start + 240)
				{
					return Released;
				}
				return Start + 120;
			}
		}
	}
}
