using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static class TrackingSampleCheck
{
	public static void Main(string[] args)
	{
		Career career = Career.New(0);
		using (StreamWriter streamWriter = new StreamWriter(args[0]))
		{
			int num = ((args.Length > 1) ? int.Parse(args[1]) : 48);
			for (int i = 0; i < num; i++)
			{
				int num2 = ((num != 48) ? (i % 22) : 0);
				int away = ((num == 48) ? 1 : ((num2 + 1 + i / 22 % 21) % 22));
				PeriodGame periodGame = career.CreateMatch(num2, away, new int[2]
				{
					i % 4,
					i / 4 % 4
				}, new Player[2], true, 9209 + i * 271);
				while (periodGame.NextPeriod())
				{
				}
				streamWriter.WriteLine(string.Join(",", periodGame.Squad.Select((MatchPlayer p) => p.Side.ToString()).ToArray()));
				streamWriter.WriteLine(Convert.ToBase64String(periodGame.PositionFrames, 0, 34560));
			}
		}
	}
}
