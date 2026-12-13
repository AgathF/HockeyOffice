using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static class CareerSimulationCheck
{
	private static void Require(bool value, string name)
	{
		if (!value)
		{
			throw new Exception(name);
		}
	}

	public static void Main(string[] args)
	{
		Career c = Career.New(0);
		c.BargainingSeed = 42191;
		string path = Path.Combine(Path.GetTempPath(), string.Concat(Guid.NewGuid(), ".xml"));
		try
		{
			int year;
			for (year = 2026; year <= 2027; year++)
			{
				int num = Career.August(year + 1);
				while (c.Day < num - 1)
				{
					c.Advance();
				}
				TableRow[] source = c.Standings();
				Require(source.All((TableRow r) => r.Played == 68), "68 regular games per club in " + year);
				Require(c.Series.Single((CupSeries s) => s.Stage == 5).Champion() >= 0, "champion " + year);
				Player[] array = c.Players.Where((Player p) => !p.Retired && p.AgeIn(year) >= 34).ToArray();
				Player[] array2 = c.Players.Where((Player p) => !p.Retired && p.AgeIn(year) <= 22).ToArray();
				int num2 = array2.Sum((Player p) => p.Overall);
				int num3 = array.Sum((Player p) => p.Attributes[0]);
				int num4 = array.Sum((Player p) => p.Attributes[2]);
				int num5 = array.Sum((Player p) => p.HockeySense);
				Require(!c.Players.Any((Player p) => p.Id.StartsWith("academy-")), "no synthetic recruits");
				foreach (int team in Hockey.Teams)
				{
					c.Reconcile(team);
					ClubAccount clubAccount = c.Accounts[team];
					Require(c.Money(team) == (long)clubAccount.OpeningMillions * 1000000L + clubAccount.Journal.Sum((ClubEntry j) => j.Net), "cash reconciliation");
					Require(clubAccount.Journal.Count((ClubEntry j) => j.Day >= Career.August(year) && j.Capacity > 0) == c.SeasonMatches(year).Count((PeriodGame m) => m.Home == team && m.Stage > 0 && !m.Forfeit), "one settlement per home game");
				}
				Console.WriteLine("Cash min {0}, max {1}, mean {2:F1}, clubs in debt {3}", c.Cash.Min(), c.Cash.Max(), c.Cash.Average(), c.Cash.Count((int m) => m < 0));
				int num6 = c.Series.Last().Champion();
				c.Advance();
				Require(c.Day == num && c.SeasonYear == year + 1 && c.Standings().All((TableRow r) => r.Played == 0) && c.Series.Count == 0, "separate seasons");
				Require(c.Standings(year).All((TableRow r) => r.Played == 68) && c.Bracket(year).Last().Champion() == num6, "archived bracket and table");
				Require(c.NextClubGame().Day > num && c.Players.Any((Player p) => p.CareerCups.Contains(year + 1)), "opening day and cup winners");
				Console.WriteLine("{0}: {1} regular, {2} playoff, champion {3}; {4} players aged 34+, mean annual change skate {5:F2}, pass {6:F2}, sense {7:F2}; rookies {8}, retired {9}", year, c.SeasonMatches(year).Count((PeriodGame m) => m.Stage == 1), c.SeasonMatches(year).Count((PeriodGame m) => m.Stage >= 2), Hockey.Clubs[num6], array.Length, (double)(array.Sum((Player p) => p.Attributes[0]) - num3) / (double)array.Length, (double)(array.Sum((Player p) => p.Attributes[2]) - num4) / (double)array.Length, (double)(array.Sum((Player p) => p.HockeySense) - num5) / (double)array.Length, c.Players.Count((Player p) => p.Id.StartsWith("academy-" + (year + 1) + "-")), c.Players.Count((Player p) => p.Retired));
				Console.WriteLine("Age 22 and under {0}: mean August overall change {1:F2}", array2.Length, (double)(array2.Sum((Player p) => p.Overall) - num2) / (double)array2.Length);
				if (year == 2026)
				{
					Saves.Write(c, path);
					c = null;
					GC.Collect();
					c = Saves.Read(path);
					PeriodGame periodGame = c.SeasonMatches(year).First((PeriodGame g) => g.FrameCount > 0);
					Require(periodGame.PositionFrames.Length == periodGame.FrameCount * 48 && periodGame.PassCaption(1).Length > 0, "old replay from archived sheet");
					Require(c.Standings(year).All((TableRow t) => t.Played == 68) && c.PastSeasons.Count == 1 && c.NextClubGame().Day > num, "reload");
				}
			}
			while (c.Day < c.Schedule(2028)[0].Day)
			{
				c.Advance();
			}
			Require(c.Games.Any((PeriodGame g) => g.Day == c.Day && g.Stage == 1), "third season opener");
			Console.WriteLine("Third season opener " + c.Date.ToString("yyyy-MM-dd") + ".");
		}
		finally
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
	}
}
