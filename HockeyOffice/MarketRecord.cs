using System;

namespace HockeyOffice
{
	internal sealed class MarketRecord
	{
		internal int Games;

		internal int Points;

		internal int Saves;

		internal int Against;

		internal int KillSeconds;

		internal double Performance(Player p)
		{
			if (p.Position == "Вратарь")
			{
				return Math.Max(-4.0, Math.Min(10.0, ((double)Saves - 0.915 * (double)(Saves + Against)) * 0.36));
			}
			double num = (double)Points - (double)Games * ((p.Position == "Защитник") ? 0.22 : 0.35);
			return Math.Max(-4.0, Math.Min(12.0, 0.32 * num + Math.Min(3.0, (double)KillSeconds / 2400.0)));
		}
	}
}
