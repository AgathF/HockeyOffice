using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class MatchSelection
	{
		internal Player[] Forwards;

		internal Player[] Defenders;

		internal Player[] Keepers;

		internal IEnumerable<Player> Skaters
		{
			get
			{
				return Forwards.Concat(Defenders);
			}
		}

		internal IEnumerable<Player> All
		{
			get
			{
				return Skaters.Concat(Keepers);
			}
		}
	}
}
