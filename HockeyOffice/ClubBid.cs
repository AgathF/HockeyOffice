namespace HockeyOffice
{
	internal sealed class ClubBid
	{
		internal int Buyer;

		internal int Value;

		internal string Reason;

		internal bool Available
		{
			get
			{
				return Reason == null;
			}
		}
	}
}
