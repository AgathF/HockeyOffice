using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HockeyOffice;

internal static class DecadeStudy
{
	private static void CheckEmergency(string path)
	{
		Career c = Saves.Read(path);
		int emergencyCalls = c.EmergencyCalls;
		Fixture[] schedule = c.Schedule(c.SeasonYear);
		Fixture first = schedule.First((Fixture f) => f.Day > c.Day);
		while (c.Day < first.Day - 1)
		{
			c.Advance();
		}
		int returnDay = c.Day + 17;
		foreach (Player item in c.Players.Where((Player p) => p.Team >= 0 && !p.Retired && p.Position == "Вратарь"))
		{
			item.ReturnDay = returnDay;
		}
		int num = Hockey.Teams.Max((int t) => schedule.First((Fixture f) => f.Day >= first.Day && (f.Home == t || f.Away == t)).Day);
		while (c.Day < num)
		{
			c.Advance();
		}
		PeriodGame[] games = (from m in c.SeasonMatches(c.SeasonYear)
			where m.Day >= first.Day && m.Stage == 1
			select m).ToArray();
		int num2 = Hockey.Teams.Count((int t) => games.Any((PeriodGame m) => (m.Home == t || m.Away == t) && !m.Forfeit && m.Squad.Any((MatchPlayer p) => p.Goalie && p.Played && m.TeamAt(p.Side) == t)));
		Console.WriteLine("Crisis {0}: {1} clubs fielded a goalkeeper. {2} emergency calls, {3} forfeits, {4} games.", c.SeasonYear, num2, c.EmergencyCalls - emergencyCalls, games.Count((PeriodGame m) => m.Forfeit), games.Length);
		if (num2 != Hockey.Clubs.Length || games.Any((PeriodGame m) => m.Forfeit))
		{
			throw new Exception("incomplete crisis cover");
		}
	}

	private static void Main(string[] args)
	{
		if (args.Length == 2 && args[0] == "crisis")
		{
			CheckEmergency(args[1]);
			return;
		}
		Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
		int num = ((args.Length > 0) ? int.Parse(args[0]) : 10);
		if (args.Length > 1)
		{
			StreamWriter streamWriter = new StreamWriter(args[1] + ".csv", false, new UTF8Encoding(true));
			streamWriter.AutoFlush = true;
			Console.SetOut(streamWriter);
			StreamWriter streamWriter2 = new StreamWriter(args[1] + ".log");
			streamWriter2.AutoFlush = true;
			Console.SetError(streamWriter2);
		}
		Career c = Career.New(0, 42191);
		c.DelegateDepth = true;
		Console.WriteLine("Year;KHL;Forfeit;GoalsGame;VHL;VHLplayoffs;Emergency;Called;Sent;Waivers;Claims;Retired;Training;FormerHired;StaffUpgrades;Stars;Gmin;Dmin;Fmin;OverCapDays;Fights;FightInjuries;KHLchampion;VHLchampion;Reserve;BelowFloorDays;MaxPayroll;Young86;HeadMoves;FormerHeads;OfficialGames;FormerHeadJobs;Rich5Stars;KHLGoals;Openings");
		for (int i = 0; i < num; i++)
		{
			int t = c.SeasonYear;
			int num2 = Career.August(t);
			int emergencyCalls = c.EmergencyCalls;
			int farmCalls = c.FarmCalls;
			int farmSends = c.FarmSends;
			int waiversFiled = c.WaiversFiled;
			int waiversWon = c.WaiversWon;
			int retirements = c.Retirements;
			int count = c.Graduates.Count;
			int staffMoves = c.StaffMoves;
			int headMoves = c.HeadMoves;
			int[] array = new int[3] { 100, 100, 100 };
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			while (c.Day < Career.August(t + 1) - 1)
			{
				c.Advance();
				if ((c.Day - num2) % 90 == 0)
				{
					Console.Error.WriteLine(t + " +" + (c.Day - num2) + " days " + DateTime.UtcNow.ToString("HH:mm:ss"));
				}
				foreach (int team in Hockey.Teams)
				{
					int num6 = c.Payroll(team);
					if (num6 > c.SalaryCap)
					{
						num3++;
					}
					if (num6 < c.SalaryFloor && num4++ == 0)
					{
						Console.Error.WriteLine("Below floor " + team + " " + num6 + " " + c.Day);
					}
					num5 = Math.Max(num5, num6);
					Player[] source = c.Players.Where((Player p) => p.Team == team && !p.Retired).ToArray();
					int i2;
					for (i2 = 0; i2 < 3; i2++)
					{
						array[i2] = Math.Min(array[i2], source.Count((Player p) => p.Position == Career.FarmRoles[i2]));
					}
				}
			}
			if ((from d in c.StaffDeals
				group d by d.Name).Any((IGrouping<string, StaffContract> x) => x.Count() > 1) || (from d in c.StaffDeals
				group d by new { d.Club, d.Role }).Any(x => x.Count() > 1))
			{
				throw new Exception("duplicate staff");
			}
			int num7 = Hockey.Teams.Count((int num8) => !c.StaffDeals.Any((StaffContract d) => d.Role == 0 && d.Club == num8));
			int[] rich = Hockey.Teams.OrderByDescending(c.AnnualSupport).Take(5).ToArray();
			PeriodGame[] array2 = (from g in c.SeasonMatches(t)
				where g.Stage == 1
				select g).ToArray();
			PeriodGame[] array3 = (from g in c.SeasonMatches(t)
				where g.Stage > 0
				select g).ToArray();
			VhlGame[] source2 = c.VhlGames.Where((VhlGame g) => g.Year == t).ToArray();
			CupSeries cupSeries = c.Series.FirstOrDefault((CupSeries b) => b.Stage == 5);
			if (array2.Length != 748 || source2.Count((VhlGame g) => g.Stage == 0) != 870 || c.VhlTable(t).Any((VhlLine v) => v.Games != 58) || cupSeries == null || cupSeries.Champion() < 0 || (from p in c.Players.Concat(c.Farm)
				group p by p.Id).Any((IGrouping<string, Player> x) => x.Count() > 1))
			{
				throw new Exception("incomplete or duplicate roster " + t);
			}
			string text = Affiliate.NameOf(source2.Last((VhlGame m) => m.Stage == 4).Winner);
			c.Advance();
			Console.WriteLine(string.Join(";", t, array2.Length, array3.Count((PeriodGame g) => g.Forfeit), array2.Average((PeriodGame g) => g.Score.Sum() - (g.Shootout ? 1 : 0)).ToString("F3"), source2.Count((VhlGame g) => g.Stage == 0), source2.Count((VhlGame g) => g.Stage != 0), c.EmergencyCalls - emergencyCalls, c.FarmCalls - farmCalls, c.FarmSends - farmSends, c.WaiversFiled - waiversFiled, c.WaiversWon - waiversWon, c.Retirements - retirements, c.Graduates.Count - count, c.StaffDeals.Count((StaffContract d) => c.Graduates.Any((StaffCandidate u) => u.Name == d.Name)), c.StaffMoves - staffMoves, c.Players.Count((Player p) => p.Team >= 0 && !p.Retired && p.Overall >= 86), array[0], array[1], array[2], num3, array3.Sum((PeriodGame g) => g.Fights), array3.Sum((PeriodGame g) => g.BoxVisits.Count((PenaltyVisit v) => v.Coincidental && v.TimeLoss)), Hockey.Clubs[cupSeries.Champion()], text, c.Farm.Count, num4, num5, c.Players.Count((Player p) => p.Team >= 0 && p.AgeIn(c.SeasonYear) <= 25 && p.Overall >= 86), c.HeadMoves - headMoves, c.Graduates.Count((StaffCandidate a) => a.Role == 0), array3.Length, c.StaffDeals.Count((StaffContract d) => d.Role == 0 && c.Graduates.Any((StaffCandidate u) => u.Name == d.Name)), c.Players.Count((Player p) => rich.Contains(p.Team) && p.Overall >= 86), array2.Sum((PeriodGame g) => g.Score.Sum() - (g.Shootout ? 1 : 0)), num7));
			Console.Out.Flush();
			if (i == 4 && args.Length > 2)
			{
				int count2 = c.Players.Count;
				int count3 = c.Farm.Count;
				Saves.Write(c, args[2]);
				c = Saves.Read(args[2]);
				if (c.Players.Count != count2 || c.Farm.Count != count3 || c.SeasonYear != t + 1)
				{
					throw new Exception("reload changed roster");
				}
				Console.Error.WriteLine("Year 5 reload OK: " + count2 + " + " + count3 + " players");
			}
		}
	}
}
