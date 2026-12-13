using System.Collections.Generic;

namespace HockeyOffice
{
	public sealed class SeasonBook
	{
		public int Year;

		public List<CupSeries> Series = new List<CupSeries>();
	}
}
