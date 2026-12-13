using System;
using System.Collections.Generic;

namespace HockeyOffice
{
	public sealed class TrophyBook
	{
		public string Key = Guid.NewGuid().ToString("N");

		public List<int> Earned = new List<int>();

		public List<string> Seeds = new List<string>();

		public List<string> Added = new List<string>();

		public int Since = -1;

		public int Won;

		public int Full;

		public int Season;

		public int LastGame = -1;

		public int Transfers;

		public bool Razin;

		public List<int> HomeWinDays = new List<int>();

		public List<int> DealTypes = new List<int>();

		public List<string> BonusSignings = new List<string>();
	}
}
