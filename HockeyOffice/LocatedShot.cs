namespace HockeyOffice
{
	public sealed class LocatedShot
	{
		public int Second;

		public int Side;

		public int Zone;

		public double X;

		public double Y;

		public string Shooter;

		public string Keeper;

		public bool Empty;

		public bool AfterPass;

		public bool Frozen;

		public bool Rebound;

		public bool CrossIce;

		public string ScreenBy42;

		public string Move322;
		[System.ComponentModel.DefaultValue(false)] public bool Safe322;

		public double Chance;

		public bool Goal;
	}
}
