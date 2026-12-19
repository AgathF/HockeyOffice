namespace HockeyOffice
{
	public class Report
	{
		public const string LegacyService = "Служба клуба (старые задания)";

		public string PlayerId;

		public ScoutSlice31 Scan31;

		public string Author;

		public int ReadyDay;

		public int Span;

		public int StartedDay = -1;

		public bool Deep36;
		public int Cost36, FutureWidth36;
		public bool ShouldSerializeDeep36() => Deep36;
		public bool ShouldSerializeCost36() => Cost36>0;
		public bool ShouldSerializeFutureWidth36() => FutureWidth36>0;

		public string PreliminaryTerms;

		public string FinalTerms;
	}
}
