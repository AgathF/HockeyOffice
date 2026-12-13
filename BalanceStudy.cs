using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using HockeyOffice;

internal static class BalanceStudy
{
	private static string[] roles = new string[3] { "Вратарь", "Защитник", "Нападающий" };

	private static double Core(Career c, int team)
	{
		int[] n = new int[3] { 2, 6, 12 };
		return roles.SelectMany((string role, int i) => (from p in c.Players
			where p.Team == team && p.Position == role
			orderby p.Overall descending
			select p).Take(n[i])).Average((Player p) => p.Overall);
	}

	private static void StaffPairs(int n)
	{
		Career career = Career.New(0);
		career.BargainingSeed = 42191;
		int[] array = new int[2];
		int[] array2 = new int[2];
		int[] array3 = new int[2];
		int[] array4 = new int[2];
		int[] array5 = new int[2];
		int[] array6 = new int[2];
		int[] array7 = new int[2];
		int num = 0;
		for (int i = 0; i < n; i++)
		{
			int num2 = i % 22;
			int num3 = (num2 + 1 + i / 22 % 21) % 22;
			int num4 = 0;
			for (int j = 0; j < 2; j++)
			{
				int num5 = ((j == 0) ? 65 : 92);
				ClubStaff clubStaff = career.Staff[num2];
				int powerPlay = clubStaff.PowerPlay;
				int penaltyKill = clubStaff.PenaltyKill;
				int goalkeeping = clubStaff.Goalkeeping;
				clubStaff.PowerPlay = (clubStaff.PenaltyKill = (clubStaff.Goalkeeping = num5));
				PeriodGame periodGame = career.CreateMatch(num2, num3, new int[2]
				{
					career.SystemFor(num2),
					career.SystemFor(num3)
				}, new Player[2], true, 73000 + i);
				clubStaff.PowerPlay = powerPlay;
				clubStaff.PenaltyKill = penaltyKill;
				clubStaff.Goalkeeping = goalkeeping;
				periodGame.Stage = 1;
				periodGame.BenchSkill[0] = num5;
				while (periodGame.NextPeriod())
				{
				}
				if (periodGame.Score[0] > periodGame.Score[1])
				{
					array[j]++;
				}
				array6[j] += periodGame.Score[0];
				array7[j] += periodGame.Score[1];
				if (periodGame.Regrouped[0] != 0)
				{
					array3[j]++;
				}
				if (periodGame.Squad.Count((MatchPlayer s) => s.Side == 0 && s.Played && s.Goalie) > 1)
				{
					array2[j]++;
				}
				if (periodGame.PullAt[0] > 0)
				{
					array4[j]++;
					array5[j] += 3600 - periodGame.PullAt[0];
				}
				if (j == 1 && num4 != periodGame.Score[0] - periodGame.Score[1])
				{
					num++;
				}
				num4 = periodGame.Score[0] - periodGame.Score[1];
			}
		}
		for (int num6 = 0; num6 < 2; num6++)
		{
			Console.WriteLine("staff {0}, games {1}, wins {2}, goals {3}:{4}, changes {5}, regroup {6}, pulls {7}, seconds {8}, margin changed {9}", (num6 == 0) ? 65 : 92, n, array[num6], array6[num6], array7[num6], array2[num6], array3[num6], array4[num6], array5[num6] / Math.Max(1, array4[num6]), num);
		}
	}

	public static void Main(string[] args)
	{
		Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
		if (args.Length > 0 && args[0] == "staff")
		{
			StaffPairs(924);
			return;
		}
		Career c = Career.New(0);
		c.BargainingSeed = ((args.Length == 0) ? 42191 : int.Parse(args[0]));
		c.AudienceSeed = c.BargainingSeed ^ 0x317F;
		int[] rich = Hockey.Teams.OrderByDescending((int t) => c.AnnualSupport(t)).Take(5).ToArray();
		int[] array = Hockey.Teams.Where((int t) => t != c.Club).ToArray();
		string[] array2 = array.Select((int t) => c.HeadName(t)).ToArray();
		Dictionary<string, int> dictionary = c.Players.ToDictionary((Player p) => p.Id, (Player p) => p.Team);
		Console.WriteLine("Year;Stars;RosterStars;Top5Stars;CoreGap;Buys;Swaps;FA;CoachChanges;Vacancies;GoaliesShort;DefendersShort;ForwardsShort;OverCapDays;MinCash;MedianCash;MaxCash;DeficitTeams;Games;Forfeits;Goals60;GoalsFinal;Attendance;Payroll;InDebtAtEnd;TicketsM;UnstaffedDays;BelowFloor;Free;Shots;Ties;MeanForecast;MeanCore;BottomClub;DebtM;StarsCash5;MinRosterG;MinRosterD;MinRosterF;BelowDays;WorstCash;OpeningStars;GoalsNoShootout;WinsTop5;CashTop5Mean;NetOperationsM;OutstandingDebt;DaysShort;GShortDays;DShortDays;FShortDays;FailureCause;AIEndNegative;AIMinCash");
		for (int num = 2026; num <= 2030; num++)
		{
			int start = Career.August(num);
			int num2 = Career.August(num + 1);
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			int num6 = 0;
			int num7 = 0;
			int num8 = 0;
			int num9 = 0;
			int num10 = 1000000;
			int num11 = 0;
			int[] array3 = new int[3];
			string text = "none";
			int num12 = c.Players.Count((Player p) => !p.Retired && p.Overall >= 86);
			HashSet<int> hashSet = new HashSet<int>();
			while (c.Day < num2 - 1)
			{
				c.Advance();
				foreach (PeriodGame item in from x in c.Games.AsEnumerable().Reverse().TakeWhile((PeriodGame x) => x.Day == c.Day)
					where x.Forfeit && x.Stage == 1
					select x)
				{
					text = string.Join("/", new int[2] { item.Home, item.Visitors }.Select((int t) => t + "-" + c.Players.Count((Player p) => p.Team == t && p.Position == "Вратарь" && p.ReturnDay <= c.Day) + "G-" + c.Players.Count((Player p) => p.Team == t && p.Position != "Вратарь" && p.ReturnDay <= c.Day) + "S"));
				}
				foreach (IGrouping<int, Player> item2 in from x in c.Players
					where x.Team >= 0 && !x.Retired
					group x by x.Team)
				{
					if (item2.Count((Player p) => p.Position == "Вратарь") >= 2 && item2.Count((Player p) => p.Position == "Защитник") >= 6 && item2.Count((Player p) => p.Position == "Нападающий") >= 12)
					{
						continue;
					}
					num11++;
					int k;
					for (k = 0; k < 3; k++)
					{
						if (item2.Count((Player p) => p.Position == roles[k]) < (new int[3] { 2, 6, 12 })[k])
						{
							array3[k]++;
						}
					}
				}
				List<Tuple<int, int>> moves = new List<Tuple<int, int>>();
				foreach (Player player in c.Players)
				{
					int value;
					if (dictionary.TryGetValue(player.Id, out value) && player.Team >= 0 && value != player.Team)
					{
						if (value < 0)
						{
							num5++;
						}
						else
						{
							moves.Add(Tuple.Create(value, player.Team));
						}
					}
					dictionary[player.Id] = player.Team;
				}
				int num13 = moves.Count((Tuple<int, int> m) => moves.Any((Tuple<int, int> x) => m.Item1 == x.Item2 && m.Item2 == x.Item1)) / 2;
				num6 += num13;
				num4 += moves.Count - 2 * num13;
				for (int num14 = 0; num14 < array.Length; num14++)
				{
					int num15 = array[num14];
					if (c.Cash[num15] < 0)
					{
						hashSet.Add(num15);
					}
					int num16 = c.Payroll(num15);
					if (num16 > c.SalaryCap)
					{
						num7++;
					}
					if (num16 < c.SalaryFloor)
					{
						num9++;
					}
					num10 = Math.Min(num10, c.Cash[num15]);
					string text2 = c.HeadName(num15);
					if (text2 == "Исполняющий обязанности")
					{
						num8++;
					}
					else if (text2 != array2[num14])
					{
						num3++;
					}
					array2[num14] = text2;
				}
			}
			Player[] roster = c.Players.Where((Player p) => !p.Retired && p.Team >= 0).ToArray();
			Player[] stars = roster.Where((Player p) => p.Overall >= 86).ToArray();
			PeriodGame[] games = (from g in c.SeasonMatches(num)
				where g.Stage == 1
				select g).ToArray();
			PeriodGame[] array4 = games.Where((PeriodGame g) => !g.Forfeit).ToArray();
			ClubEntry[] source = (from e in c.Accounts.SelectMany((ClubAccount b) => b.Journal)
				where e.Day >= start && e.Capacity > 0 && games.Any((PeriodGame g) => g.Day == e.Day && g.Visitors == e.Opponent)
				select e).ToArray();
			foreach (int team in Hockey.Teams)
			{
				c.Reconcile(team);
				ClubAccount clubAccount = c.Accounts[team];
				if (c.Money(team) != (long)clubAccount.OpeningMillions * 1000000L + clubAccount.Journal.Sum((ClubEntry j) => j.Net))
				{
					throw new Exception("Ledger " + team);
				}
			}
			int[] array5 = roles.Select((string role) => Hockey.Teams.Min((int t) => roster.Count((Player p) => p.Team == t && p.Position == role))).ToArray();
			int[] array6 = roles.Select((string role, int i) => Hockey.Teams.Count((int t) => roster.Count((Player p) => p.Team == t && p.Position == role) < (new int[3] { 2, 6, 12 })[i])).ToArray();
			Console.WriteLine(string.Join(";", num, c.Players.Count((Player p) => !p.Retired && p.Overall >= 86), stars.Length, stars.Count((Player p) => rich.Contains(p.Team)), (rich.Average((int t) => Core(c, t)) - Hockey.Teams.Except(rich).Average((int t) => Core(c, t))).ToString("F2"), num4, num6, num5, num3, array.Count((int t) => c.HeadName(t) == "Исполняющий обязанности"), array6[0], array6[1], array6[2], num7, c.Cash.Min(), c.Cash.OrderBy((int x) => x).ElementAt(11), c.Cash.Max(), hashSet.Count, games.Length, games.Length - array4.Length, array4.Average((PeriodGame g) => g.Regulation.Sum()).ToString("F3"), array4.Average((PeriodGame g) => g.Score.Sum()).ToString("F3"), source.Average((ClubEntry e) => e.Crowd).ToString("F0"), array.Average((int t) => c.Payroll(t)).ToString("F1"), c.Cash.Count((int m) => m < 0), source.Sum((ClubEntry g) => g.Tickets) / 1000000, num8, array.Count((int t) => c.Payroll(t) < c.SalaryFloor), c.Players.Count((Player p) => p.Team < 0 && !p.Retired), array4.Average((PeriodGame g) => g.Squad.Sum((MatchPlayer s) => s.Shots)).ToString("F1"), array4.Count((PeriodGame g) => g.Regulation[0] == g.Regulation[1]), array4.Average((PeriodGame g) => g.Rates.Sum()).ToString("F2"), Hockey.Teams.Average((int t) => Core(c, t)).ToString("F2"), Hockey.Teams.OrderBy((int t) => c.Cash[t]).First(), c.Accounts.Sum((ClubAccount b) => b.Debt) / 1000000, Hockey.Teams.OrderByDescending((int t) => c.Money(t)).Take(5).Sum((int t) => stars.Count((Player p) => p.Team == t)), array5[0], array5[1], array5[2], num9, num10, num12, array4.Average((PeriodGame g) => g.Score.Sum() - (g.Shootout ? 1 : 0)).ToString("F3"), array4.Count((PeriodGame g) => rich.Contains((g.Score[0] > g.Score[1]) ? g.Home : g.Visitors)), Hockey.Teams.OrderByDescending((int t) => c.Money(t)).Take(5).Average((int t) => Core(c, t))
				.ToString("F2"), (from e in c.Accounts.SelectMany((ClubAccount b) => b.Journal)
				where e.Day >= start
				select e).Sum((ClubEntry e) => e.Net + e.Investment - e.DebtFlow - e.Other + e.Interest) / 1000000, c.Accounts.Count((ClubAccount b) => b.Debt > 0), num11, array3[0], array3[1], array3[2], text, array.Count((int t) => c.Cash[t] < 0), array.Min((int t) => c.Cash[t])));
			if (num < 2030)
			{
				c.Advance();
			}
		}
	}
}
