using System.Xml.Serialization;

namespace HockeyOffice
{
	public partial class MatchPlayer
	{
		public double EvenFor;

		public double EvenAgainst;

		public int EvenGoalsAgainst;

		public int EvenSeconds;

		public int SocialSlot;

		public int[] PartnerRatings;

		public int FightUntil;

		public int PassesTried;

		public int PassesMade;

		public int BankTried;

		public int BankMade;

		public int Takeaways;

		public int Recoveries;

		public int DrawsTried;

		public int DrawsWon;

		public int FaceoffRating;

		public bool Dismissed;

		public int FoulRisk;

		public int Temper;

		public int BodyChecks;

		public double Wear;

		public string Id;

		public string Name;

		public int Jersey;

		public int Side;

		public int ShotSkill;

		public int PassSkill;

		public int Discipline;

		public int Goals;

		public int Assists;

		public int Shots;

		public int Minutes;

		public int Against;

		public int Saves;

		[System.Xml.Serialization.XmlAttribute,System.ComponentModel.DefaultValue(0d),System.Web.Script.Serialization.ScriptIgnore]
		public double Pick9;

		public bool Goalie;

		public bool Played;

		public bool Defender;

		public bool WinningShootout;

		public int Contact = 45;

		public int Roughness = 30;

		public int Support = 55;

		public int Order;

		public int PowerSkill;

		public int KillSkill;

		public int IceSeconds;

		public int PowerSeconds;

		public int KillSeconds;

		public double AttackSkill;

		public double DefenceSkill;

		public double Release;

		public double PuckControl;

		public double Skating;

		public double Strength;

		public double Positioning;

		public double LaneReading;

		public double KeeperRating;

		[XmlAttribute]
		public double ReachBonus;

		[XmlAttribute]
		public double AccelerationBonus;

		public double X;

		public double Y;

		public double Vx;

		public double Vy;

		internal double StartX;

		internal double StartY;

		public int LastSpatialStep = -1;

		internal double PassAdjustment(MatchPlayer to)
		{
			if (PartnerRatings != null && to.SocialSlot < PartnerRatings.Length)
			{
				return (double)PartnerRatings[to.SocialSlot] * 0.0015;
			}
			return 0.0;
		}

		public static string Clock(int seconds)
		{
			return string.Format("{0}:{1:00}", seconds / 60, seconds % 60);
		}
	}
}
