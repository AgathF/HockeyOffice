using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace HockeyOffice
{
	public partial class Career
	{
		public class MentoringPair
		{
			public string Mentor;

			public string Student;

			public int Club;

			public int Sessions;
		}

		private class OfferEvaluation
		{
			public AgentOffer Offer;

			public double Money;

			public double Opportunity;

			public double Ambition;

			public double Term;

			public double Fit;

			public double Minutes;

			public double Strength;

			public double Total
			{
				get
				{
					return Money + Opportunity + Ambition + Term + Fit;
				}
			}

			public string AdvantageOver(OfferEvaluation other)
			{
				double[] array = new double[5]
				{
					Money - other.Money,
					Opportunity - other.Opportunity,
					Ambition - other.Ambition,
					Term - other.Term,
					Fit - other.Fit
				};
				double num = array.Max();
				if (!(num < 0.001))
				{
					return (new string[5] { "зарплата за сезон", "место в составе и игровое время", "уровень клуба и шансы на Кубок", "срок, гарантия и реалистичность роли", "работа штаба и возможности развития" })[Array.IndexOf(array, num)];
				}
				return "равенство предложений";
			}
		}

		private sealed class Terms
		{
			public int Ask;

			public int Accept;
		}

		internal const long Million = 1000000L;

		internal const long LeagueFund = 2364825558L;

		private const string Grievance = "Разговор о работе с тренером";

		public TrophyBook Badges = new TrophyBook();

		internal static readonly string[][] Awards = LeagueData.ReadRows("Honours.csv");

		[XmlIgnore]
		public Action<int> NotifyAward;

		[XmlIgnore]
		public Action<int> NewAward;

		internal static readonly string[][] Sponsors = LeagueData.ReadRows("Partners.csv").Concat(Registry7.Extra("partner")).ToArray();

		public int AudienceSeed = Guid.NewGuid().GetHashCode();

		public bool HideFacts;

		internal static readonly string[] Camps = new string[3] { "Своя база", "Выездной сбор", "Расширенный сбор" };

		internal static readonly string[] TransportOptions = new string[3] { "Обычный чартер", "Экономичный маршрут", "Прямой рейс и восстановление" };

		internal static readonly string[] PartnerOptions = new string[3] { "Гарантия • 2 сезона", "За аудиторию • 3 сезона", "За победы • 2 сезона" };

		internal static readonly string[] LeasePlans = new string[3] { "Базовые условия", "Меньше аренда, больше доля оператора", "Выкуп части торговых прав" };

		public int SeasonYear = 2026;

		public List<SeasonBook> PastSeasons = new List<SeasonBook>();

		private int cachedCalendarYear;

		private Fixture[] cachedCalendar;

		public ClubAccount[] Accounts;

		internal static readonly string[] SponsorNames = new string[3] { "Фиксированная ставка", "За посещаемость", "За победы" };

		internal static readonly string[] Projects = Plan63.All.Select(p=>p.Name).ToArray();

		public ClubStaff[] Staff = ClubStaff.Start();

		public static readonly string[] FormNames = new string[5] { "Без практики", "Набирает форму", "Нейтральная", "В тонусе", "Пик формы" };

		public static readonly double[] FormFactors = new double[5] { 0.94, 0.97, 1.0, 1.025, 1.05 };

		public static readonly string[] Loads = new string[4] { "Восстановление", "Лёгкая", "Обычная", "Интенсивная" };

		public int[] PracticePlan = new int[4] { -1, -1, -1, -1 };

		public bool DefenceReviewed;

		public int DraftYear;

		public string DraftPick;

		public List<MentoringPair> Mentoring = new List<MentoringPair>();

		public List<DressingBond> Relationships = new List<DressingBond>();

		private readonly Dictionary<string, DressingBond> bondIndex = new Dictionary<string, DressingBond>();

		public List<string> ReleasedOutside = new List<string>();

		public List<Player> Farm = new List<Player>();

		public int FarmVersion;

		public int EmergencyCalls;

		public int WaiversFiled;

		public int WaiversWon;

		public int FarmCalls;

		public int FarmSends;

		public int[] PreviousRanks;

		public bool DelegateDepth;

		internal static readonly string[] FarmRoles = new string[3] { "Вратарь", "Защитник", "Нападающий" };

		internal static readonly string[] PricePlans = new string[4] { "Фиксированная цена", "Заполняемость", "Баланс", "Доход" };

		public List<AgentOffer> AgentOffers = new List<AgentOffer>();

		public List<Injury> Injuries = new List<Injury>();

		public bool StarterScoutGranted;

		public int Club;

		public int Day;

		public int Style;

		public int LastStyleDay = -10;

		public string CareerName;

		public string SaveLabel;

		public List<Player> Players = new List<Player>();

		public int BargainingSeed = Guid.NewGuid().GetHashCode();

		public List<Talk> Talks = new List<Talk>();

		public List<Report> Reports = new List<Report>();

		public List<string> Watchlist = new List<string>();

		public List<ScoutContract> Scouts = new List<ScoutContract>();

		public List<string> Journal = new List<string>();

		public List<NewsItem> News = new List<NewsItem>();

		public List<ClubMessage> Inbox = new List<ClubMessage>();

		public int[] OtherPayroll;

		public int[] Cash;

		public bool PendingFixtures;

		public bool MonthCalendar;

		public bool ExpandedLeague;

		public bool FullLeague;

		public string CoachPick;

		public int CoachPickUntil = -1;

		public int LastLineRequest = -7;

		public List<int> MatchDays = new List<int>();

		public List<Talk> SwapTalks = new List<Talk>();

		public bool NewMarket;

		public bool ReturnRequested;

		public int CardsPercent = 48;

		public int IceWidthPercent = 60;

		public bool BoardFirst;

		public bool HideIceCards;

		public List<ToolPosition> PageTools = new List<ToolPosition>();

		public bool HideTacticalBoard;

		[XmlIgnore]
		public List<PeriodGame> Games = new List<PeriodGame>();

		public int PilotVersion;

		private static readonly ILookup<string, int> StartingCups = LeagueData.ReadRows("CupWinners.csv").ToLookup((string[] r) => r[0], (string[] r) => int.Parse(r[1]));

		internal static readonly Dictionary<string, string[]> PreviousRegular = LeagueData.ReadRows("PreviousRegular.csv").ToDictionary((string[] r) => r[0]);

		private static readonly Dictionary<string, MarketRecord> PreviousKeepers = (from r in PositionStats.History.SelectMany((IGrouping<string, string[]> @group) => @group.Where((string[] r) => r[1] == "2025/2026" && r[3] == "РЧ"))
			group r by r[0]).ToDictionary((IGrouping<string, string[]> g) => g.Key, (IGrouping<string, string[]> g) => new MarketRecord
		{
			Games = g.Sum((string[] r) => int.Parse(r[4])),
			Saves = g.Sum((string[] r) => int.Parse(r[6])),
			Against = g.Sum((string[] r) => int.Parse(r[5]) - int.Parse(r[6]))
		});

		private readonly Dictionary<string, MarketRecord> marketRecords = new Dictionary<string, MarketRecord>();

		private readonly Dictionary<int, HashSet<string>> playoffParticipants = new Dictionary<int, HashSet<string>>();

		private int countedSheets;

		public bool PlayerModel036;

		public bool DirectorsAssigned;

		public bool HasCalendar;

		public string NextStartingGoalie;

		public List<CupSeries> Series = new List<CupSeries>();

		[XmlElement("OfficialSheet", DataType = "base64Binary")]
		public List<byte[]> OfficialSheets = new List<byte[]>();

		private static readonly XmlSerializer SheetSerializer = new XmlSerializer(typeof(PeriodGame));

		public bool Season2025Reviewed;

		public List<StaffRecord> StaffRecords = new List<StaffRecord>();

		public List<StaffCandidate> Graduates = new List<StaffCandidate>();

		public int Retirements;

		public int StaffMoves;

		public int HeadMoves;

		public List<StaffContract> StaffDeals = new List<StaffContract>();

		public bool StaffMarketReady;

		public int StaffClubs;

		private static readonly string[,] Assistants = new string[4, 4]
		{
			{ "Вадим Епанчинцев", "Борис Миронов", "Юрий Ключников", "Наталья Ильина" },
			{ "Евгений Ставровский", "Вадим Хомицкий", "Виталий Чумичев", "Психолог · Северсталь" },
			{ "Юрий Бабенко", "Александр Перов", "Андрей Малков", "Психолог · Локомотив" },
			{ "Денис Ячменёв", "Александр Макрицкий", "Георгий Гелашвили", "Психолог · Ак Барс" }
		};

		private static readonly int[,] OpeningSkills = new int[4, 4]
		{
			{ 85, 76, 82, 78 },
			{ 78, 86, 79, 84 },
			{ 80, 88, 85, 80 },
			{ 86, 81, 83, 78 }
		};

		internal static readonly StaffCandidate[] Candidates = StaffCandidate.Pool.Concat(Hockey.Teams.SelectMany((int team) => Enumerable.Range(0, 5).Select(delegate(int role)
		{
			int num = ((role == 0) ? Hockey.CoachCommunication[team] : ((team < 4) ? OpeningSkills[team, role - 1] : 78));
			StaffCandidate staffCandidate = new StaffCandidate((role == 0) ? Hockey.Coaches[team] : ((team < 4) ? Assistants[team, role - 1] : (StaffCandidate.Roles[role] + " · " + Hockey.Clubs[team])), role, num, (role == 0) ? 16 : (4 + (num - 75) / 3), (team != 0 && team != 3) ? 1 : 0);
			if (role == 0)
			{
				staffCandidate.Profile = ((Hockey.StartingStyle[team] != 0) ? 1 : 0);
			}
			staffCandidate.Native = team;
			return staffCandidate;
		}))).Concat(OutsideMarket.Rows.Select(OutsideMarket.Candidate)).Concat(RecruitmentStaff.Directors())
			.ToArray();

		public List<VhlGame> VhlGames = new List<VhlGame>();

		public List<VhlStat> VhlStats = new List<VhlStat>();

		public int VhlStartDay;

		internal bool OpenWaiverDate
		{
			get
			{
				if (Date.Month < 8)
				{
					if (Date.Month == 1)
					{
						return Date.Day <= 23;
					}
					return false;
				}
				return true;
			}
		}

		public int SalaryCap { get { return KhlRules41.Ceiling(FinanceYear41); } }
		public int SalaryFloor { get { return KhlRules41.Floor(FinanceYear41); } }

		public DateTime Date
		{
			get
			{
				return new DateTime(2026, 8, 1).AddDays(Day);
			}
		}

		[XmlArray("Games")]
		public PeriodGame[] FriendlyGames
		{
			get
			{
				return Games.Where((PeriodGame m) => m.Stage == 0 && !m.SummaryOnly).ToArray();
			}
			set
			{
				if (value != null)
				{
					Games.AddRange(value);
				}
			}
		}

		internal IEnumerable<StaffCandidate> PeopleMarket
		{
			get
			{
				return MarketRoles18().Concat(Graduates.Where(x => ReadyStaff9(x) &&
					(x.Role != 0 || MayLead9(x)) && (x.FromId == null || !AtSchool9(x))));
			}
		}

		internal void Unlock(int id)
		{
			if (Badges.Earned.Contains(id))
			{
				if (NotifyAward != null)
				{
					NotifyAward(id);
				}
				return;
			}
			Badges.Earned.Add(id);
			DatedBadges5.Add(new Badge5{Year=SeasonYear,Team=Club,Number=id,Owner=Badges.Key});
			if (Room != null && id == Mammoth9.Award)
			{
				Receive("Достижение", Awards[id - 1][1], Awards[id - 1][2], Day);
				return;
			}
			Log("Достижение • " + Awards[id - 1][1]);
			if (NewAward != null)
			{
				NewAward(id);
			}
			if (NotifyAward != null)
			{
				NotifyAward(id);
			}
		}

		internal void ResetAwards()
		{
			Badges = new TrophyBook
			{
				Key = Badges.Key,
				Since = Day,
				LastGame = Day,
				Season = SeasonYear,
				Razin = (Club == 0 && HeadName(Club) == "Андрей Разин")
			};
			TrackDevelopment();
		}

		internal void TrackDevelopment()
		{
			Player[] team = Players.Where((Player p) => p.Team == Club).ToArray();
			Badges.BonusSignings.RemoveAll((string id) => !team.Any((Player p) => p.Id == id));
			Badges.Seeds.RemoveAll((string id) => !team.Any((Player p) => p.Id == id));
			Player[] array = team;
			foreach (Player player in array)
			{
				if (Estimate9(Club,player) <= 76 && !Badges.Seeds.Contains(player.Id))
				{
					Badges.Seeds.Add(player.Id);
				}
				if (Estimate9(Club,player) >= 90 && Badges.Seeds.Contains(player.Id))
				{
					Unlock(31);
				}
			}
		}

		internal void TrackOffice()
		{
			if (Badges.Since < 0)
			{
				Badges.Since = Day;
				Badges.Season = SeasonYear;
				TrackDevelopment();
			}
			if (Badges.Season != SeasonYear)
			{
				Badges.Season = SeasonYear;
				Badges.Won = (Badges.Full = 0);
				Badges.Added.Clear();
				Badges.DealTypes.Clear();
				Badges.HomeWinDays.Clear();
				Badges.BonusSignings.Clear();
			}
			bool flag = Club == 0 && HeadName(Club) == "Андрей Разин";
			if (flag && !Badges.Razin)
			{
				Unlock(30);
			}
			Badges.Razin = flag;
		}

		internal void Acquisition(Player p, int mode, int bonus = 0)
		{
			ArenaAudio.Effect("sign");
			TrackOffice();
			Unlock(mode);
			Badges.Transfers++;
			if (Estimate9(Club,p) >= 88)
			{
				Unlock(37);
			}
			if (!Badges.Added.Contains(p.Id))
			{
				Badges.Added.Add(p.Id);
			}
			if (!Badges.DealTypes.Contains(mode))
			{
				Badges.DealTypes.Add(mode);
			}
			if (Badges.DealTypes.Count == 3)
			{
				Unlock(38);
			}
			Badges.BonusSignings.Remove(p.Id);
			if (ContractPolicy42.Bonuses && bonus > 0)
			{
				Badges.BonusSignings.Add(p.Id);
			}
			TrackDevelopment();
		}

		internal void PlayedForAwards(PeriodGame m)
		{
			if (m.Stage <= 0 || m.Period != 3 || m.Forfeit || m.Score[0] == m.Score[1] || (m.Home != Club && m.Visitors != Club) || m.Day <= Badges.LastGame)
			{
				return;
			}
			TrackOffice();
			Badges.LastGame = m.Day;
			int side = ((m.Home != Club) ? 1 : 0);
			int num = m.Score[side];
			int num2 = m.Score[1 - side];
			bool flag = num > num2;
			int num3 = num - ((flag && m.Shootout) ? 1 : 0);
			int against = num2 - ((!flag && m.Shootout) ? 1 : 0);
			LocatedShot[] array = m.ShotLog.Where((LocatedShot x) => x.Goal).ToArray();
			MatchPlayer[] array2 = m.Squad.Where((MatchPlayer s) => s.Side == side).ToArray();
			Badges.Won = (flag ? (Badges.Won + 1) : 0);
			if (flag)
			{
				Unlock(1);
				if (side == 0)
				{
					Unlock(2);
				}
				else if (array.Length > 0 && array[0].Side != side)
				{
					Unlock(3);
				}
				if (num2 == 0)
				{
					Unlock(4);
				}
				if (num - num2 >= 5)
				{
					Unlock(5);
				}
				if (m.OvertimeSeconds > 0 && m.OvertimeSeconds <= 60 && !m.Shootout)
				{
					Unlock(7);
				}
				if (m.Shootout)
				{
					Unlock(8);
				}
				if (m.Penalties[side] == 0)
				{
					Unlock(14);
				}
				if (Badges.Won >= 5)
				{
					Unlock(15);
				}
				if (Badges.Won >= 10)
				{
					Unlock(16);
				}
				if (Derby(m.Home, m.Visitors))
				{
					Unlock(17);
				}
			}
			if (num3 >= 7)
			{
				Unlock(6);
			}
			if (array2.Any((MatchPlayer s) => s.Goals >= 3))
			{
				Unlock(9);
			}
			if (array2.Any((MatchPlayer s) => s.Assists >= 4))
			{
				Unlock(10);
			}
			if (flag && array2.Any((MatchPlayer s) => s.Goalie && s.Saves >= 40))
			{
				Unlock(11);
			}
			if (m.ShortGoals[side] > 0)
			{
				Unlock(12);
			}
			if (m.PowerGoals[side] >= 3)
			{
				Unlock(13);
			}
			if (side == 0)
			{
				ClubEntry clubEntry = Accounts[Club].Journal.LastOrDefault((ClubEntry x) => x.Day == m.Day && x.Capacity > 0);
				Badges.Full = ((clubEntry != null && clubEntry.Crowd == clubEntry.Capacity) ? (Badges.Full + 1) : 0);
				if (Badges.Full > 0)
				{
					Unlock(39);
					if (Derby(m.Home, m.Visitors))
					{
						Unlock(63);
					}
				}
				if (Badges.Full >= 3)
				{
					Unlock(43);
				}
				if (Accounts[Club].Loyalty >= 85.0)
				{
					Unlock(45);
				}
			}
			MemeGame(m, side, num3, against, flag, array2, array);
		}

		private void MemeGame(PeriodGame m, int s, int goals, int against, bool win, MatchPlayer[] players, LocatedShot[] scoring)
		{
			int o = 1 - s;
			bool flag = m.OvertimeSeconds > 0 && !m.Shootout;
			if (goals >= 5 && against >= 5)
			{
				Unlock(52);
			}
			if (players.Any((MatchPlayer x) => x.Goals >= 4))
			{
				Unlock(57);
			}
			if (HeldThreeOnFive(m, s, scoring))
			{
				Unlock(59);
			}
			if (m.Shootout && goals == 0 && against == 0)
			{
				Unlock(61);
			}
			if (players.Any((MatchPlayer p) => !p.Goalie && p.Goals == 2 && p.Shots == 2 && scoring.Count((LocatedShot x) => x.Side == s && x.Shooter == p.Id && !x.AfterPass) == 2))
			{
				Unlock(68);
			}
			if (!win)
			{
				return;
			}
			if (players.Any((MatchPlayer x) => x.Goals >= 3 && x.Assists >= 1))
			{
				Unlock(51);
			}
			if (s == 1 && goals == 1 && against == 0 && !m.Shootout)
			{
				Unlock(53);
			}
			if (m.Stage >= 2 && flag && Series.Any((CupSeries x) => x.Stage == m.Stage && x.Winners.Count == 6 && x.NextDay() == m.Day && ((x.Home == m.Home && x.Away == m.Visitors) || (x.Home == m.Visitors && x.Away == m.Home))))
			{
				Unlock(54);
			}
			if (players.Sum((MatchPlayer x) => x.Shots) <= 20 && m.Squad.Where((MatchPlayer x) => x.Side == o).Sum((MatchPlayer x) => x.Shots) >= 35)
			{
				Unlock(55);
			}
			if (m.PeriodStart[s] == 0 && m.PeriodStart[o] == 3)
			{
				Unlock(56);
			}
			if (!m.Shootout && against == 0 && players.Any((MatchPlayer x) => x.Goalie && x.Saves >= 35))
			{
				Unlock(58);
			}
			if (s == 1 && ((Club == 0 && m.Home == 20) || (Club == 20 && m.Home == 0)))
			{
				Unlock(60);
			}
			if (m.ShortGoals[s] > 0 && m.PowerSeconds[s] > 0 && m.PowerGoals[s] == 0)
			{
				Unlock(62);
			}
			LocatedShot locatedShot = scoring.Where((LocatedShot x) => x.Side == s).Skip(6).FirstOrDefault();
			if (locatedShot != null && locatedShot.Zone == 0)
			{
				Unlock(66);
			}
			if (goals >= 2 && !m.Shootout && players.Any((MatchPlayer x) => !x.Goalie && x.Goals == goals))
			{
				Unlock(67);
			}
			if (s == 0)
			{
				Badges.HomeWinDays.RemoveAll((int d) => d < m.Day - 6);
				Badges.HomeWinDays.Add(m.Day);
				if (Accounts[Club].Journal.Any((ClubEntry e) => e.Investment > 0 && e.Day >= Math.Max(Badges.Since, m.Day - 7) && e.Day < m.Day && Badges.HomeWinDays.Count((int d) => d > e.Day) >= 2))
				{
					Unlock(69);
				}
			}
			if (flag)
			{
				LocatedShot locatedShot2 = scoring.LastOrDefault((LocatedShot x) => x.Second <= 3600);
				if (locatedShot2 != null && locatedShot2.Side == s && locatedShot2.Second > 3540)
				{
					Unlock(70);
				}
				if (m.Stage >= 2 && m.OvertimeSeconds > 1200)
				{
					Unlock(71);
				}
			}
			if (ContractPolicy42.Bonuses && s == 1 && players.Any((MatchPlayer p) => p.Goals > 0 && Badges.BonusSignings.Contains(p.Id)))
			{
				Unlock(72);
			}
		}

		private static bool HeldThreeOnFive(PeriodGame m, int side, LocatedShot[] scoring)
		{
			List<PenaltyVisit> boxVisits = m.BoxVisits;
			if (boxVisits.Count((PenaltyVisit v) => v.Side == side) < 2)
			{
				return false;
			}
			int end = 3600 + m.OvertimeSeconds;
			int num = 0;
			int[] array = (from t in (from t in boxVisits.SelectMany((PenaltyVisit v) => new int[2] { v.Start, v.Released })
					where t < end
					select t).Concat(new int[1] { end }).Distinct()
				orderby t
				select t).ToArray();
			for (int num2 = 1; num2 < array.Length; num2++)
			{
				int start = array[num2 - 1];
				int stop = array[num2];
				if ((from v in m.Serving(side, start)
					select v.Player).Distinct().Count() != 2 || m.Serving(1 - side, start).Length != 0)
				{
					num = 0;
					continue;
				}
				foreach (LocatedShot item in scoring.Where((LocatedShot x) => x.Side != side && x.Second > start && x.Second <= stop))
				{
					if (num + item.Second - start > 60)
					{
						return true;
					}
					num = 0;
					start = item.Second;
				}
				num += stop - start;
				if (num >= 60)
				{
					return true;
				}
			}
			return false;
		}

		internal void CheckSeasonAwards()
		{
			if (Date.AddDays(1.0).Month != Date.Month && Accounts[Club].Debt == 0 && Money(Club) >= 500000000)
			{
				Unlock(40);
			}
			Fixture[] source = Schedule(SeasonYear);
			if(Nhl82.Is(Club) || Suspended16(Club))return;
			if (!Lower7(Club) && Day == source.Last().Day)
			{
				TableRow[] array = Standings();
				if (array.First((TableRow x) => x.Club == Club).Points >= 100)
				{
					Unlock(18);
				}
				if (array.First((TableRow x) => West7(x.Club) == West7(Club)).Club == Club)
				{
					Unlock(19);
				}
				if (array[0].Club == Club)
				{
					Unlock(20);
				}
				if (Series.Any((CupSeries x) => x.Home == Club || x.Away == Club))
				{
					Unlock(21);
				}
				if (PerfectRegular())
				{
					Unlock(28);
				}
			}
			foreach (CupSeries item in Series.Where((CupSeries s) => s.Champion() == Club && s.FirstDay + 2 * (s.Winners.Count - 1) == Day))
			{
				if (item.Winners.Count == 4)
				{
					Unlock(22);
				}
				if (item.Winners.Count == 7)
				{
					Unlock(23);
				}
				if (item.Winners.Take(3).All((int t) => t != Club))
				{
					Unlock(24);
				}
				if (item.Stage == 4)
				{
					Unlock(25);
				}
				if (item.Stage != 5)
				{
					continue;
				}
				Unlock(26);
				if (SeasonMatches(SeasonYear).Count((PeriodGame x) => x.Stage >= 2 && x.Period == 3 && !x.Forfeit && (x.Home == Club || x.Visitors == Club)) >= 24)
				{
					Unlock(64);
				}
				CupSeries[] array2 = Series.Where((CupSeries s) => s.Home == Club || s.Away == Club).ToArray();
				if (array2.Length == 4 && array2.All((CupSeries s) => s.Champion() == Club && s.Winners.Count == 4) && SeasonMatches(SeasonYear).Count((PeriodGame m) => m.Stage >= 2 && m.Period == 3 && !m.Forfeit && (m.Home == Club || m.Visitors == Club)) == 16)
				{
					Unlock(27);
					if (PerfectRegular())
					{
						Unlock(29);
					}
				}
			}
			if (Day == August(SeasonYear + 1) - 1 && Badges.Since <= August(SeasonYear))
			{
				Reconcile(Club);
				if (Series.Any((CupSeries x) => x.Stage == 5 && x.Champion() == Club) && Accounts[Club].Debt == 0 && Money(Club) >= 300000000)
				{
					Unlock(65);
				}
				if (Accounts[Club].Journal.Where((ClubEntry x) => x.Day >= August(SeasonYear)).Sum((ClubEntry x) => x.Net - x.DebtFlow) > 0)
				{
					Unlock(44);
				}
			}
		}

		private bool PerfectRegular()
		{
			PeriodGame[] array = (from m in SeasonMatches(SeasonYear)
				where m.Stage == 1 && (m.Home == Club || m.Visitors == Club)
				select m).ToArray();
			if (array.Length == 68)
			{
				return array.All((PeriodGame m) => !m.Forfeit && m.Period == 3 && m.Score[(m.Home != Club) ? 1 : 0] > m.Score[(m.Home == Club) ? 1 : 0]);
			}
			return false;
		}

		internal static bool Derby(int i, int j)
		{
			int value = Math.Min(i, j) * 100 + Math.Max(i, j);
			return new int[10] { 20, 607, 314, 1017, 1020, 1720, 1219, 313, 415, 512 }.Contains(value);
		}

		internal double Star(Player p)
		{
			return Math.Min(1.0, Math.Max(0.0, ((double)(Estimate9(-1,p) - 80) + 0.57 * MarketReputation(p) + Math.Min(3.0, (double)p.Wage / 32.0)) / 14.0));
		}

		private double DrawPower(int team, int day)
		{
			return Market6.Reach(Interest6(team, day));
		}

		internal double Commercial(Player p, int team) => QuickValue6(p,team);
		internal string Promote() => Campaign232(Local232(),true).Text;

		private void AfterGate(int i, ClubEntry e, bool won)
		{
			ClubAccount clubAccount = Accounts[i];
			Arena arena = Arena.All[i];
			double num = (double)e.Crowd / (double)e.Capacity;
			double num2 = (won ? 1.12 : (-0.61)) + 1.6 * (num - 0.72) + (Building(i).Condition - 80.0) * 0.012 + ((clubAccount.Campaign > 0) ? 0.64 : 0.0) - Math.Max(0.0, (double)e.Price / (double)arena.Ticket - 1.18) * 1.45;
			clubAccount.Loyalty = Math.Min(100.0, Math.Max(0.0, clubAccount.Loyalty + num2 - 0.034 * (clubAccount.Loyalty - 55.0)));
			if (clubAccount.Campaign > 0)
			{
				clubAccount.Campaign--;
			}
			clubAccount.ReferencePrice = 0.82 * ((clubAccount.ReferencePrice > 0.0) ? clubAccount.ReferencePrice : ((double)arena.Ticket)) + 0.18 * Math.Min((double)arena.Ticket * 1.6, e.Price);
			clubAccount.Orders.RemoveAll((BoxOffice x) => x.Day == e.Day);
		}

		private void OpenSales(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			clubAccount.Orders.RemoveAll((BoxOffice o) => o.Day < Day);
			foreach (Fixture f in from fixture in Fixtures7(i,SeasonYear)
				where fixture.Home == i && fixture.Day > Day && fixture.Day <= Day + 7
				select fixture)
			{
				int num = f.Day - Day;
				if (num == 7 || num == 3 || num == 1)
				{
					BoxOffice boxOffice = clubAccount.Orders.FirstOrDefault((BoxOffice x) => x.Day == f.Day);
					if (boxOffice == null)
					{
						BoxOffice boxOffice2 = new BoxOffice();
						boxOffice2.Day = f.Day;
						boxOffice2.Opponent = f.Away;
						boxOffice = boxOffice2;
						clubAccount.Orders.Add(boxOffice);
					}
					int num2;
					switch (num)
					{
					default:
						num2 = 3;
						break;
					case 3:
						num2 = 2;
						break;
					case 7:
						num2 = 1;
						break;
					}
					int num3 = num2;
					if (num3 > boxOffice.Round)
					{
						double num4 = (new double[4] { 0.0, 0.17, 0.42, 0.67 })[num3];
						Gate(i, f.Away, f.Day, 1, false, null, 1.0, boxOffice, num4 - boxOffice.Fraction);
						boxOffice.Round = num3;
						boxOffice.Fraction = num4;
					}
				}
			}
		}

		private Tuple<int, long, long> Admission(int i, int ticket, int stage, double interest, int day, int opponent, BoxOffice order, double slice, bool forecast, GateDemand demand)
		{
			ClubAccount clubAccount = Accounts[i];
			Arena arena = Arena.All[i];
			int num = Available63(i,day);
			int num2 = ((stage == 1 && clubAccount.PassYear == SeasonYear) ? clubAccount.PassCount : 0);
			if (forecast && stage == 1 && clubAccount.PassYear != SeasonYear && day >= August(SeasonYear)+24)
				num2 = demand.Reserved6 ?? PassDemand(i, clubAccount.Discount);
			BoxOffice boxOffice = order ?? clubAccount.Orders.Find((BoxOffice x) => stage == 1 && x.Day == day && x.Opponent == opponent) ?? new BoxOffice();
			if (order == null)
			{
				slice = 1.0 - boxOffice.Fraction;
			}
			int num3 = num2;
			long num4 = boxOffice.Revenue;
			long num5 = boxOffice.Premium;
			double num6 = Math.Min(1.0, Math.Max(0.0, (double)(day - August(SeasonYear) - 175) / 58.0));
			double num7 = (Derby(i, opponent) ? 0.19 : 0.0) + ((stage > 1) ? (0.25 + 0.05 * (double)(stage - 2)) : (num6 * 0.1));
			double num8 = 0.028 * demand.Home + 0.019 * demand.Away;
			double num9 = (clubAccount.Loyalty - 55.0) / 100.0;
			double num10 = 0.68 * (Active65?Terms65.All[i].Ticket:(double)arena.Ticket) + 0.32 * ((clubAccount.ReferencePrice == 0.0) ? ((double)arena.Ticket) : clubAccount.ReferencePrice);
			Random random = new Random(StringSeed(AudienceSeed + "|" + day + "|" + i + "|" + opponent + "|" + boxOffice.Round));
			double num11 = (forecast ? 0.0 : ((random.NextDouble() + random.NextDouble() - 1.0) * 0.2));
			double num12 = ((arena.Demand < 0.65) ? 0.766 : 0.695) * arena.Demand * interest * ((double)arena.Seats * Appeal63(Building(i))) * slice * Math.Exp(num7 + num8 + num9 * 0.5 + num11 + ((clubAccount.Campaign > 0) ? 0.115 : 0.0));
			double num13 = Math.Max(0.48, 1.0 - 0.6 * num7 - 0.45 * num8 - 0.55 * num9 - 0.32 * (interest - 1.0) + 0.08 * Math.Cos((double)day * 0.13));
			for (int num14 = 0; num14 < 3; num14++)
			{
				int num15;
				switch (num14)
				{
				default:
					num15 = num / 10;
					break;
				case 1:
					num15 = num - num / 4 - num / 10;
					break;
				case 0:
					num15 = num / 4;
					break;
				}
				int num16 = num15;
				int num17 = ((num14 == 1) ? num2 : 0);
				double num18 = (double)ticket / num10;
				double num19 = num12 * (double)num16 / (double)num * Math.Exp((new double[3] { 1.85, 1.42, 0.97 })[num14] * num13 * (1.0 - num18));
				int num20 = Math.Min(Math.Max(0,num16 - num17 - boxOffice.Seats[num14]), Math.Max(0, (int)Math.Round(num19 - (double)num17 * slice)));
				long num21 = ticket * (new long[3] { 65L, 100L, 210L })[num14] / 100;
				num3 += num20 + boxOffice.Seats[num14];
				num4 += num20 * num21;
				if (order != null)
				{
					order.Seats[num14] += num20;
				}
				if (num14 == 2)
				{
					num5 += num20 * (num21 - ticket);
				}
			}
			if (order != null)
			{
				order.Revenue = num4;
				order.Premium = num5;
			}
			return Tuple.Create(num3, num4, num5);
		}

		internal static ClubProfile ProfileFor(int team)
		{
			return ClubProfile.All[team];
		}

		internal void InitBusiness()
		{
			foreach (int team in Offices7)
			{
				ClubAccount clubAccount = Accounts[team];
				Shop6(team);
				if (clubAccount.Agreement >= 0 && clubAccount.Guaranteed == 0)
				{
					clubAccount.Guaranteed = (long)(42 + ProfileFor(team).Media) * 1000000L * (new int[3] { 100, 45, 36 })[clubAccount.Agreement] / 100;
				}
				if (!clubAccount.Started)
				{
					clubAccount.Started = true;
					clubAccount.LastDay = Day;
					if (Day >= August(SeasonYear) + 7)
					{
						clubAccount.CampYear = SeasonYear;
					}
					if (Day >= August(SeasonYear) + 24)
					{
						clubAccount.PassYear = SeasonYear;
					}
					if (Day >= August(SeasonYear + 1) - 31)
					{
						clubAccount.PoolYear = SeasonYear;
					}
				}
			}
		}

		internal long AnnualWages(int i)
		{
			if(Nhl82.Is(i))return AnnualCash82(i);
			return OtherPayroll[i]*Million41 + ContractsOf41(i).Sum(p=>Package41.Read(p,p.InSystem).Club);
		}

		internal long AnnualStaff(int i)
		{
            if(Active65)return Terms65.All[i].Staff;
			if(Lower7(i))return (long)(12+ProfileFor(i).Media/3)*Million;
            return (long)(46 + ProfileFor(i).Media) * 1000000L;
		}

		internal long AnnualSupport(int i)
		{
            if(Active65)return Finance65[i].Income;
			ClubProfile clubProfile = ProfileFor(i);
			return (long)(clubProfile.Owner + clubProfile.Public) * 1000000L * (940 + Accounts[i].Trust) / 1000 + Accounts[i].SupportAdjustment - AdvanceDeduction7(i);
		}

		internal long MonthlyUpkeep(int i)
		{
			return Service63(i,Accounts[i],Physical63(i));
		}

		internal long MatchRent(int i, int option = -1)
		{
			if (option < 0)
			{
				option = Accounts[i].Lease;
			}
            if(Active65 && i==21 && Shared63(i) && !Alternative7(i))return 6000000;
			return (long)Rent63(i,Accounts[i]) * RentFactor63[option];
		}

		internal int Share(int i, int option = -1)
		{
			if (option < 0)
			{
				option = Accounts[i].Lease;
			}
			return Math.Min(95, Math.Max(0, Share63(i,Accounts[i]) + ShareOffset63[option]));
		}

		internal bool CanLease(int i)
		{
            if(Active65 && i==21 && Shared63(i) && !Alternative7(i))return false;
			if (Rights63(i) != 0 && SiteData63(i).LockedUntil<=Day && Accounts[i].LeaseSeason != SeasonYear)
			{
				return Day < August(SeasonYear) + 25;
			}
			return false;
		}

		internal string SignLease(int option) => Lease232(Local232(),option,true).Text;

		internal long PartnerBase(int i, int kind)
		{
			if (kind < 0)
			{
				return 0L;
			}
			ClubAccount clubAccount = Accounts[i];
			if (clubAccount.Agreement == kind && clubAccount.Guaranteed > 0)
			{
				return clubAccount.Guaranteed;
			}
			double num = 0.77 * (double)(42 + ProfileFor(i).Media) + 0.23 * (double)((int.Parse(Sponsors[i][3]) > 0) ? int.Parse(Sponsors[i][3]) : 80);
			return (long)(num * 1000000.0 * (0.95 + 0.035 * DrawPower(i, Day) + 0.004 * (clubAccount.Loyalty - 55.0)) * (new double[3] { 1.0, 0.45, 0.36 })[kind]);
		}

		internal long PartnerAdd(int i, int kind, int crowd, bool won)
		{
			switch (kind)
			{
			case 1:
				return (long)crowd * 225L;
			case 2:
				if (won)
				{
					return 1400000 + (long)ProfileFor(i).Media * 31000L;
				}
				break;
			}
			return 0L;
		}

		internal long SponsorVariable(int i, int crowd, bool won)
		{
			return PartnerAdd(i, Accounts[i].Agreement, crowd, won);
		}

		internal string ContractPartner(int i, int kind) => LegacyPartner232(Legacy232(i),kind,true).Text;

		internal static long Fare(int i, double km, int option)
		{
			if (km <= 5.0)
			{
				return 0L;
			}
			if (km < 400.0)
			{
				return 85000 + (long)(km * 180.0);
			}
			return (1150000 + (long)(km * 940.0)) * ProfileFor(i).Air * (new long[3] { 100L, 79L, 124L })[option] / 10000;
		}

		internal long CampCost(int i, int kind, int rosterChange=0)
		{
			int num = Players.Count((Player p) => p.Team == i) + 15 + rosterChange;
			return (long)num * 14L * (new int[3] { 6100, 15600, 26700 })[kind] + (new int[3] { 0, 2, 4 })[kind] * Fare(i, 1450.0, Accounts[i].Transport);
		}

		internal void StartCamp(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			if (clubAccount.CampYear != SeasonYear)
			{
				clubAccount.CampYear = SeasonYear;
				Post(i, new ClubEntry
				{
					Day = Day,
					Camp = CampCost(i, clubAccount.CampMode),
					Description = Camps[clubAccount.CampMode] + " • 14 дней"
				});
			}
		}

		internal bool AtCamp(int i)
		{
			int num = Day - August(SeasonYear);
			if (num >= 7 && num < 21)
			{
				return Accounts[i].CampYear == SeasonYear;
			}
			return false;
		}

		internal int PassDemand(int i, int discount)
		{
			Arena arena = Arena.All[i];
			ClubAccount clubAccount = Accounts[i];
			return PassCount6(i, clubAccount.Ticket, discount);
		}

		internal long PassSales(int i, int discount)
		{
			return PassRevenue232(i,Accounts[i].Ticket,discount,PassDemand(i,discount));
		}

		internal void IssuePasses(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			if (clubAccount.PassYear != SeasonYear)
			{
				clubAccount.PassYear = SeasonYear;
				clubAccount.PassCount = PassDemand(i, clubAccount.Discount);
				Post(i, new ClubEntry
				{
					Day = Day,
					Description = "Абонементы • " + clubAccount.PassCount + " мест на " + HomeCount7(i) + " игры",
					Passes = PassSales(i, clubAccount.Discount)
				});
			}
		}

		internal string Borrow() => Borrow232(Local232(),true).Text;

		internal bool EventAllowed(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			ClubProfile clubProfile = ProfileFor(i);
			if (Rights63(i) > 1 || Building(i).Site63.Closed > 0 || Building(i).Work == 0 || Building(i).Work == 3 ||
				Offices7.Any(t=>VenueOwner(t)==VenueOwner(i) && Accounts[t].EventMonth==DayMonth()))
			{
				return false;
			}
			foreach(int tenant in Playing16.Where(t=>VenueOwner(t)==VenueOwner(i)))
			{
				if(Fixtures7(tenant,SeasonYear).Any(f=>f.Home==tenant && Math.Abs(f.Day-Day)<=2) ||
				   Accounts[tenant].LastGate>=0 && Math.Abs(Accounts[tenant].LastGate-Day)<=2)return false;
				if(Nhl82.Is(tenant))
				{
					if(NhlBracket82(SeasonYear).Any(s=>s.Champion()<0 && s.Venue()==tenant && Math.Abs(s.NextDay()-Day)<=2))return false;
				}
				else if(Lower7(tenant))
				{
					var cup=NextCup73(tenant);
					if(cup!=null && Registry7.VSlot(cup.Home)==tenant && Math.Abs(cup.Day-Day)<=2)return false;
				}
				else if(Date.Month!=7 && Date.Month!=8 && (Series.Count!=0 || Date.Month==3))return false;
			}
			return !MatchesBetween(Day-2,Day+3).Any(m=>VenueOwner(m.Home)==VenueOwner(i));
		}

		private int DayMonth()
		{
			return Date.Year * 12 + Date.Month;
		}

		internal string HoldEvent() => Concert232(Local232(),true).Text;

		internal static int August(int year)
		{
			return (new DateTime(year, 8, 1) - Fixture.Start).Days;
		}

		internal static string SeasonName(int year)
		{
			return year + "/" + ((year + 1) % 100).ToString("00");
		}

		internal Fixture[] Schedule(int year)
		{
			if (cachedCalendarYear == year)
			{
				return cachedCalendar;
			}
			var dynamicSeason=FieldFor7(year);
			if(dynamicSeason?.Custom==true)
			{
				cachedCalendar=dynamicSeason.Top.Select(f=>new Fixture{Day=August(year)+f.Day,Home=f.Home,Away=f.Away}).ToArray();
				cachedCalendarYear=year;
				return cachedCalendar;
			}
			int shift = year - Fixture.Start.Year;
			bool reverse = shift % 2 != 0;
			cachedCalendar = Fixture.Regular.Select((Fixture f) => new Fixture
			{
				Day = (Fixture.Start.AddDays(f.Day).AddYears(shift) - Fixture.Start).Days,
				Home = (reverse ? f.Away : f.Home),
				Away = (reverse ? f.Home : f.Away)
			}).ToArray();
			cachedCalendarYear = year;
			return cachedCalendar;
		}

		internal IEnumerable<PeriodGame> SeasonMatches(int year)
		{
			int from = August(year);
			int until = August(year + 1);
			return MatchesBetween(from, until);
		}

		internal List<CupSeries> Bracket(int year)
		{
			if (year != SeasonYear)
			{
				return PastSeasons.First((SeasonBook b) => b.Year == year).Series;
			}
			return Series;
		}

		internal void OpenNewSeason(bool develop)
		{
            var field7=Approved7();
			CupSeries final = Series.FirstOrDefault((CupSeries s) => s.Stage == 5 && s.Champion() >= 0);
			PeriodGame[] array = (from m in SeasonMatches(SeasonYear)
				where m.Period == 3 && !m.Forfeit && m.Stage > 0
				select m).ToArray();
			Close72(array);
            ILookup<string, MatchPlayer> lookup = array.SelectMany((PeriodGame m) => m.Squad.Where((MatchPlayer s) => s.Played)).ToLookup((MatchPlayer p) => p.Id);
			HashSet<string> hashSet = ((final == null) ? new HashSet<string>() : new HashSet<string>(from s in array.Where((PeriodGame m) => m.Stage >= 2).SelectMany((PeriodGame m) => m.Squad.Where((MatchPlayer s) => s.Played && m.TeamAt(s.Side) == final.Champion()))
				select s.Id));
			int from = August(SeasonYear);
			int until = August(SeasonYear + 1);
			ILookup<string, Injury> lookup2 = Injuries.Where((Injury i) => i.ReturnDay > from && i.Day < until).ToLookup((Injury i) => i.PlayerId);
			foreach (Player item in Players.Concat(Reserve82).Where((Player p) => !p.Retired))
			{
				IEnumerable<MatchPlayer> source = lookup[item.Id];
				item.LastSeasonGames = source.Count();
				var lowerStats=World73 || FieldFor7()?.Custom==true?VhlStats.Where(s=>s.Year==SeasonYear && s.Id==item.Id).ToArray():Array.Empty<VhlStat>();
                item.LastSeasonGames+=lowerStats.Sum(s=>s.Games);
				item.LastSeasonMissed = Math.Min(365, lookup2[item.Id].Sum((Injury i) => Math.Max(0, Math.Min(until, i.ReturnDay) - Math.Max(from, i.Day + 1))));
				item.LastSeasonPerformance = new MarketRecord
				{
					Games = item.LastSeasonGames,
					Points = source.Sum((MatchPlayer s) => s.Assists + s.Goals)+lowerStats.Sum(s=>s.Goals+s.Assists),
                    Saves = source.Sum((MatchPlayer s) => s.Saves)+lowerStats.Sum(s=>s.Position=="Вратарь"?s.Shots-s.Against:0),
                    Against = source.Sum((MatchPlayer s) => s.Against)+lowerStats.Sum(s=>s.Against),
					KillSeconds = source.Sum((MatchPlayer s) => s.KillSeconds)
				}.Performance(item);
				if (hashSet.Contains(item.Id)) item.CareerCups.Add(SeasonYear + 1);
			}
			if (develop)
			{
				EvaluateStaff();
				CloseJobs9();
				EndOffice9();
			}
			else ClearWork18();
			ArchiveForm41();
			PastSeasons.Add(new SeasonBook
			{
				Year = SeasonYear,
				Series = Series
			});
			Series = new List<CupSeries>();

            CloseAugust14();
			SeasonYear++;
			ApplyField7(field7);
            NewYear65();
            NewYear20();
            snapshots62.Clear();
            OpenPlans17();
			if(develop){InternYear9();PlaceMentors9();SyncPosts9();}
			ForManagers(() => NextStartingGoalie = null);
			ResetMarketSeason();
			if (develop)
			{
				snapshots62.Clear();
				DevelopPlayers();
				if(HasNhl82) CampDraft84();
				FarmYear();
				AcademyYear41();
                if(HasNhl82)PrepareDraft84(SeasonYear+1);
				RenewRosters();
				FillGaps();
				CampProspects41();
				ReviewPayroll();
				ForManagers(() => { if (Limits41(Club).Floor < Floor7(Club)*Million41) { Receive("Правление","Проверка ведомости",BudgetText41(Club),Day); } });
			}
			KnowDay9();
			StartOffice9();
			CaptureSeason();
			// Close matches only after awards, form and player development.
			CompactSeasons();
			Log("Началась предсезонка " + SeasonName(SeasonYear) + ". Календарь доступен в матч-центре.");
		}

		internal ClubBid BuyingPrice(Player p, int buyer, bool advertised=true)
		{
			var result=new ClubBid { Buyer=buyer };
            if(p==null || p.Team<0 || p.Team==buyer || p.Relief || p.Retired || p.InSystem || !Window73(p.Team,buyer))
                {result.Reason="Переход недоступен.";return result;}
            if(p.WaiverUntil>0 || Reserved85(p.Id)){result.Reason="Игрок на отказах или согласовано освобождение.";return result;}
            if(Cooling41(p)){result.Reason="Недавний переход. Клуб вернётся к вопросу через 28 дней.";return result;}
            var decision=Assess419(buyer,null,p);
            result.Value=PurchaseBid419(p,buyer,-decision.Required,-decision.Depth);
            if(advertised)result.Value=ListingPrice87(p,buyer,result.Value);
            var plan=Plan419(buyer);
            bool future=p.AgeIn(FinanceYear41)<=23 && decision.Contract<0 && plan.Youth>.35;
            if(!CanRegister(buyer,p))result.Reason=Registration73(buyer,p)??"В основной команде уже есть вратарь-легионер.";
            else if(p.Position=="Вратарь" && Players.Count(x=>x.Team==p.Team && x.Position==p.Position)==1)result.Reason="Последний вратарь клуба";
            else if(result.Value<=0)result.Reason=decision.Required>=0?"Расходы выше ценности игрока.":"Нужен резерв бюджета";
            else if(decision.Depth>=-.8 && !future || !Managed(buyer) && !FitsRoster62(buyer,p))result.Reason="Позиция укомплектована";
            else result.Reason=Issue41(p.Team,null,p) ?? PublicReason419(Issue41(buyer,p,fee:result.Value,automated:true));
            return result;
		}

		internal string SellTo(Player p, int buyer)
		{
			if (p == null || !Players.Contains(p) || p.Retired || p.InSystem || p.Relief || p.Team != Club || !Offices7.Contains(buyer) || buyer == Club)
			{
				return "Переход недоступен.";
			}
			ClubBid clubBid = BuyingPrice(p, buyer);
			if (!clubBid.Available)
			{
				return clubBid.Reason;
			}
			if(Desk73(Club,buyer))
            {
                var bid=Draft73(p,buyer);bid.Fee=clubBid.Value;
                return CloseDeal73(bid);
            }
            var sale=Begin41("переход",p,buyer,clubBid.Value);
			PayFee41(sale);
			MovePlayer(p, buyer);
			Finish41(sale,p);
			Unlock(35);
			if (clubBid.Value >= 50)
			{
				Unlock(36);
			}
			TrackDevelopment();
			EndPlayerCommitments(p);
			p.ClubEntryDay = Day;
			p.AppearanceDays.Clear();
			p.TrustOwner = (p.TrustCoach = 50);
			p.ReviewFrom = Day;
			p.RoleReview = null;
			Talks.RemoveAll((Talk t) => t.PlayerId == p.Id);
			SwapTalks.RemoveAll((Talk t) => t.PlayerId.Split('/').Contains(p.Id));
			foreach (ClubMessage item in Inbox.Where((ClubMessage m) => m.Subject == "Предложение обмена" && string.IsNullOrEmpty(m.Resolution) && (m.PlayerId == p.Id || m.OfferedId == p.Id)))
			{
				item.Resolution = "Игрок сменил клуб";
			}
			if (NextStartingGoalie == p.Id)
			{
				NextStartingGoalie = null;
			}
			string text = p.Name + " переходит из клуба " + Hockey.Clubs[Club] + " в " + Hockey.Clubs[buyer] + " за " + clubBid.Value + " млн ₽.";
			Log(text);
			return text;
		}

		internal void FinanceDay()
		{
			int num = Day - August(SeasonYear);
			foreach (int i in Offices7)
			{
				ClubAccount clubAccount = Accounts[i];
				Reconcile(i);
				if (clubAccount.LastDay >= Day)
				{
					continue;
				}
				clubAccount.LastDay = Day;
                if(Active65)Payments65(i);
                if((World73 || Room!=null) && clubAccount.Unpaid73>0)PayDue73(i,false);
                if(!Active65 && (World73 || Room!=null) && !Managed(i) && clubAccount.OverdraftDays>=30)Support232(Computer232(i),true);
                if (Date.Day == 1) PayDeferred42(i);
                if(Suspended16(i))
                {
                    // Existing salaries, debts and facilities remain payable.
                    CompleteWorks(i);
                    if(Date.AddDays(1).Month!=Date.Month && clubAccount.LastMonth!=Day)
                    {PayMonth(i);PayRoster(i);}
                    continue;
                }
				if (num == 0)
				{
					ReviewSupport(i);
					clubAccount.PassCount = 0;
					clubAccount.Lease = 0;
					clubAccount.RedDays = 0;
					if (clubAccount.ThroughSeason < SeasonYear)
					{
						clubAccount.Agreement = -1;
					}
				}
				CompleteWorks(i);
				CheckCash17(i);
				ReviewWorks63(i);
				CommerceDay6(i);
				OpenSales(i);
				if (num == 2 && !Managed(i))
				{
					if (CanLease(i))
					{
						ClubEntry[] array = clubAccount.Journal.Where((ClubEntry e) => e.Capacity > 0).Reverse().Take(15)
							.ToArray();
						double trade = ((array.Length > 0) ? array.Average((ClubEntry e) => 0.5 * (double)(e.Food + e.Drinks + e.Parking) + 0.1 * (double)e.Tickets) : ((double)Capacity(i) * Arena.All[i].Demand * (150.0 + 0.1 * (double)Arena.All[i].Ticket)));
						int option = (from k in Enumerable.Range(0, LeasePlans.Length)
							orderby (double)MatchRent(i, k) + trade * (double)Share(i, k) / 100.0
							select k).First();
						Lease232(Computer232(i),option,true);
					}
					Travel232(Computer232(i),Money(i)<135000000 || Member16(i) && Requests16(i).Any(r=>r.Active)?1:0,true);
				}
				if (num == 7)
				{
					StartCamp(i);
				}
				if (num == 24)
				{
					IssuePasses(i);
				}
				if (!Managed(i) && Date.Day == 1)
				{
					if (Money(i) < (long)(Reserve(i) * 2) * 1000000L)
					{
						Travel232(Computer232(i),1,true);
					}

				}
				if (num == 24 && Managed(i))
				{
					MailTo(i, "Коммерческий отдел", "Абонементы проданы", clubAccount.PassCount + " мест на всю регулярку. На разовые билеты остались только непроданные места.", Day);
				}
				if (Date.AddDays(1.0).Month != Date.Month && clubAccount.LastMonth != Day)
				{
					PayMonth(i);
					PayRoster(i);
				}
                if(Active65 && clubAccount.Unpaid73>0)
                {
                    PayWages65(i,false);
                    if(!Managed(i) && Draw65(i)>0)Support232(Computer232(i),true);
                }
				if (Money(i) < 0)
				{
					clubAccount.RedDays++;
					clubAccount.OverdraftDays++;
					if (clubAccount.OverdraftDays % 14 == 0)
					{
						foreach (Player item in Players.Where((Player x) => x.Team == i))
						{
							item.Morale = Math.Max(0.0, item.Morale - 2.0);
						}
						MailTo(i, "Финансовый директор", "Затяжной дефицит", "Каждые две недели непрерывного дефицита состав теряет два пункта настроения. Агенты учитывают риск.", Day);
					}
					if (clubAccount.RedDays == 1 && Managed(i))
					{
						MailTo(i, "Финансовый директор", "Не хватает средств", Active65?"Бюджет в минусе. Проценты идут только по кредиту. Сверьте ведомость и график поступлений.":"Баланс отрицательный. За овердрафт начисляется 1,8% в месяц. Сверьте расходы и условия кредита.", Day);
					}
				}
				else
				{
					clubAccount.OverdraftDays = 0;
				}
			}
			if(Active65)ReviewRequests14();
			if (!Active65 && Date.Month == 7 && Date.Day == 1 && Accounts.All((ClubAccount b) => b.PoolYear != SeasonYear))
			{
				DistributeFund();
			}
		}

		internal void AccrueRoster() { AccrueEconomy41(); }

		private void PayRoster(int i)
		{
            if(World73 || Room!=null){PayDue73(i,true);return;}
			ClubAccount clubAccount = Accounts[i];
			Post(i, new ClubEntry
			{
				Day = Day,
				Salary = clubAccount.Accrued,
				Insurance = clubAccount.Accrued * 14 / 100,
				Description = "Игроки • зарплаты, страхование и сервис"
			});
			clubAccount.Accrued = 0L;
		}

		internal long AnnualOperations(int i)
		{
            if(Active65)return Terms65.All[i].Operations;
			ClubProfile clubProfile = ProfileFor(i);
			if(Lower7(i))return (long)(20+clubProfile.Media/2+Arena.All[i].Seats/400)*Million;
            return (long)(30 + clubProfile.Media * clubProfile.Media / 38 + Arena.All[i].Seats / 190) * 1000000L;
		}

		internal void PayMonth(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			if(clubAccount.LastMonth>=Day)return;
			ClubProfile clubProfile = ProfileFor(i);
            if(Active65)
            {
                Payments65(i);
                Post(i,new ClubEntry{Day=Day,Costs=MonthlyUpkeep(i),Description="Содержание объектов"});
            }
            else
            {
			var funding=MonthlyFunding65(i);
            long num=funding.Total;
            long num2=funding.Region;
			Post(i, new ClubEntry
			{
				Day = Day,
				Founder = num - num2,
				Region = num2,
				Partners = funding.Partners,
				Description = "Учредители, регион и спонсор"
			});
			Post(i, new ClubEntry
			{
				Day = Day,
				StaffCost = AnnualStaff(i) / 12,
				Costs = MonthlyUpkeep(i),
				Description = "Аппарат клуба и инфраструктура"
			});
			Post(i, new ClubEntry
			{
				Day = Day,
				Operations = AnnualOperations(i) / 12,
				Description = "Экипировка, медицина, база и маркетинг"
			});
            }
			long num3 = Math.Min(Principal7(i), clubAccount.Debt);
			long num4 = Interest14(clubAccount.Debt,Money(i));
			if (num4 + num3 > 0)
			{
				Post(i, new ClubEntry
				{
					Day = Day,
					Interest = num4,
					DebtFlow = -num3,
					Description = "Обслуживание долга"
				});
				clubAccount.Debt -= num3;
				if (Managed(i) && num3 > 0 && clubAccount.Debt == 0)
				{
					AsManager(i,()=>Unlock(41));
				}
				if (clubAccount.DebtMonths > 0)
				{
					clubAccount.DebtMonths--;
				}
			}
			clubAccount.LastMonth = Day;
			if (Managed(i) && Date.Month == 8)
			{
				MailTo(i, "Правление", "План на сезон", "Цель в общей таблице — место не ниже " + clubProfile.Target + (Active65?". Базовые договоры ":". Бюджет поддержки ") + ClubMoney86.Amount(i,AnnualSupport(i)+AdvanceDeduction7(i)) + ". Проверьте партнёров, сборы и абонементы.", Day);
			}
		}

		internal long StayPrice(int i, int venue, int day)
		{
			if (venue == i || LeagueData.Distance(i, venue) < 5.0)
			{
				return 0L;
			}
			int num = Players.Count((Player p) => p.Team == i && p.ReturnDay <= day + 1) + 16;
			return (4400 + (long)Arena.All[venue].Ticket * 2L) * (new int[3] { 100, 79, 128 })[Accounts[i].Transport] / 100 * num;
		}

		internal void RoadNight(int i, int venue)
		{
			if (venue != i && !(LeagueData.Distance(i, venue) < 5.0))
			{
				Post(i, new ClubEntry
				{
					Day = Day,
					Lodging = StayPrice(i, venue, Day),
					Description = Arena.All[venue].City + " • ночь и питание"
				});
			}
		}

		internal long[] Outlook(double scale)
		{
            if(Active65)return Project65(Club,30,scale).Parts;
			int i = Club;
			ClubAccount clubAccount = Accounts[i];
			long[] array = new long[9]
			{
				Money(i),
				0L,
				0L,
				0L,
				0L,
				0L,
				0L,
				0L,
				0L
			};
			long num = clubAccount.Debt;
			double num2 = clubAccount.Accrued;
			int num3 = (from p in Players
				where p.Team == i
				group p by p.Origin into g
				orderby g.Count() descending
				select g.Key).DefaultIfEmpty(i).First();
			int num4 = August(SeasonYear + 1);
			Fixture[] source = (from f in Fixtures7(i,SeasonYear)
				where f.Home == i || f.Away == i
				select f).ToArray();
			int d;
			for (d = Day + 1; d <= Math.Min(Day + 30, num4 - 1); d++)
			{
				int num5 = d - August(SeasonYear);
				if (num5 == 7 && clubAccount.CampYear != SeasonYear)
				{
					array[6] -= CampCost(i, clubAccount.CampMode);
				}
				if (num5 == 24 && clubAccount.PassYear != SeasonYear)
				{
					array[2] += (long)(PassSales(i,clubAccount.Discount)*scale);
				}
				Fixture fixture = source.FirstOrDefault((Fixture f) => f.Day >= d);
				int num6 = OvernightVenue(i, num3, fixture, d - 1);
				array[6] -= StayPrice(i, num6, d - 1) + Fare(i, LeagueData.Distance(num3, num6), clubAccount.Transport);
				num3 = num6;
				if (fixture != null && fixture.Day == d && fixture.Home == i)
				{
					ClubEntry[] array2 = clubAccount.Journal.Where((ClubEntry e) => e.Capacity > 0).Reverse().Take(6)
						.ToArray();
					double num7 = ((array2.Length == 0) ? ((double)(Arena.All[i].Ticket * Capacity(i)) * 0.7 - (double)MatchRent(i)) : array2.Average((ClubEntry x) => x.Net));
					array[3] += (long)(num7 + Math.Abs(num7) * (scale - 1.0));
				}
				DateTime dateTime = Fixture.Start.AddDays(d);
				int payYear=Nhl82.Is(i)?NhlRules82.Year(dateTime):KhlRules41.Year(dateTime);
				num2 += Nhl82.Is(i)?Portion41(payYear==CapYear82?AnnualWages(i):Count82(i,payYear).Cash*10,
					(dateTime-PayrollStart86(i,payYear)).Days,PayrollDays86(i,payYear)):
					(double)AnnualWages(i)/KhlRules41.Days(payYear);
                array[5] -= Due63(i,d);
                if (dateTime.Day==1) array[4] -= Due42(i,dateTime);
				if (dateTime.AddDays(1.0).Month != dateTime.Month)
				{
					array[1] += MonthlyGuaranteed(i);
					array[4] -= (long)(num2 * 1.14) + AnnualStaff(i) / 12 + AnnualOperations(i) / 12;
					num2 = 0.0;
					array[5] -= FutureUpkeep63(i,d);
					long num9 = Math.Min(Principal7(i), num);
					array[7] -= num9 + num / 100;
					num -= num9;
				}
			}
			array[8] = array.Sum();
			return array;
		}

		internal void PayBonus(PeriodGame match)
		{
			if (!ContractPolicy42.Bonuses) return;
			if (match.Score[0] != match.Score[1])
			{
				int team = ((match.Score[0] > match.Score[1]) ? match.Home : match.Visitors);
				Post(team, new ClubEntry
				{
					Day = match.Day,
					Bonus = ((match.Stage == 1) ? 350000 : ((long)match.Stage * 435000L)),
					Description = "Командная премия за победу"
				});
			}
		}

		internal void DistributeFund()
		{
            if(Active65)return;
			if (Accounts.Any((ClubAccount b) => b.PoolYear == SeasonYear))
			{
				return;
			}
			TableRow[] array = Standings();
			int num = array.Length;
			var members=Khl7();
			double[] array2 = new double[Accounts.Length];
			double[] array3 = new double[Accounts.Length];
			int[] array4 = new int[Accounts.Length];
			foreach (int i in members)
			{
				ClubAccount clubAccount = Accounts[i];
				ClubProfile clubProfile = ProfileFor(i);
				int num2 = i;
				Predicate<TableRow> match = (TableRow r) => r.Club == i;
				int num3 = (array4[num2] = Array.FindIndex(array, match) + 1);
				ClubEntry[] source = clubAccount.Journal.Where((ClubEntry e) => e.Day >= August(SeasonYear)).ToArray();
				ClubEntry[] array5 = source.Where((ClubEntry e) => e.Capacity > 0).ToArray();
				double num4 = ((array5.Length == 0) ? 0.0 : array5.Average((ClubEntry e) => (double)e.Crowd / (double)e.Capacity));
				double num5 = (double)source.Sum((ClubEntry e) => e.Tickets + e.Food + e.Drinks + e.Merch + e.Passes) / 1000000.0;
				int num6 = Series.Count((CupSeries s) => s.Champion() == i);
				double num7 = (array2[i] = (double)(num + 1 - num3) / (double)num + (double)num6 * 0.25);
				double num8 = Math.Min(1.0, num7 * 700.0 / Math.Max(300.0, (double)source.Sum((ClubEntry e) => e.Salary) / 1000000.0));
				double num9 = (double)clubProfile.Media / 100.0;
				array3[i] = 0.2 * num7 + 0.2 * num8 + 0.1 * (double)clubProfile.Owner / (double)(clubProfile.Owner + clubProfile.Public) + 0.05 * Math.Max(0.0, 1.0 - (double)clubAccount.RedDays / 90.0) + 0.1 * num4 + 0.05 * Building(i).Condition / 100.0 + 0.1 * num9 + 0.1 * Math.Min(1.0, num5 / 550.0) + 0.1 * (0.6 * num9 + 0.4 * num4);
			}
			long num10 = 2364825558L;
			foreach (int team in members)
			{
				ClubAccount clubAccount2 = Accounts[team];
				ClubProfile clubProfile2 = ProfileFor(team);
				long num11 = ((team == members.Last()) ? num10 : ((long)(2364825558.0 * (0.3 * array2[team] / array2.Sum() + 0.7 * array3[team] / array3.Sum()))));
				num10 -= num11;
				Post(team, new ClubEntry
				{
					Day = Day,
					League = num11,
					Description = "Распределение доходов КХЛ"
				});
				int trust = clubAccount2.Trust;
				clubAccount2.Trust = Math.Max(0, Math.Min(100, trust + ((array4[team] <= clubProfile2.Target) ? 9 : (-7)) + ((clubAccount2.RedDays > 30) ? (-12) : 2)));
				clubAccount2.PoolYear = SeasonYear;
				clubAccount2.Review = "Место " + array4[team] + " при цели " + clubProfile2.Target + " • выплата КХЛ " + ((double)num11 / 1000000.0).ToString("N2") + " млн ₽ • доверие " + trust + " → " + clubAccount2.Trust + " • дней в минусе " + clubAccount2.RedDays;
				MailTo(team, "Правление", "Оценка сезона " + SeasonName(SeasonYear), clubAccount2.Review, Day);
			}
		}

		internal void PrepareAccounts()
		{
			if (Accounts != null)
			{
				InitBusiness();
				return;
			}
			Accounts = new ClubAccount[Hockey.OpeningClubs.Length];
			foreach (int team in Offices7)
			{
				Arena arena = Arena.All[team];
				Accounts[team] = new ClubAccount
				{
					Ticket = arena.Ticket,
					Condition = arena.Condition,
					Opened = Day,
					OpeningMillions = Cash[team],
					LastCash = Cash[team],
					BaseFunding = ProfileFor(team).Owner + ProfileFor(team).Public
				};
			}
			InitBusiness();
		}

		internal int VenueOwner(int team)
		{
			if (team != 21 || SiteData63(21).Venue!=0 || SiteData63(0).Venue!=0)
			{
				return team;
			}
			return 0;
		}

		internal ClubAccount Building(int team)
		{
			return Accounts[VenueOwner(team)];
		}

		internal int Capacity(int team)
		{
			return Alternative7(team)?Seats7(team):Available63(team,Day);
		}

		internal long Money(int team)
		{
			return (long)Cash[team] * 1000000L + Accounts[team].Remainder;
		}

		internal void Reconcile(int team)
		{
			ClubAccount clubAccount = Accounts[team];
			if (clubAccount.LastCash != Cash[team])
			{
				clubAccount.Journal.Add(new ClubEntry
				{
					Day = Day,
					Description = "Сделки, штаб и скауты",
					Other = (long)(Cash[team] - clubAccount.LastCash) * 1000000L
				});
                if(Active65)Stamp65(team,clubAccount.Journal.Last());
				clubAccount.LastCash = Cash[team];
			}
		}

		private void Post(int team, ClubEntry entry)
		{
			Reconcile(team);
			ClubAccount clubAccount = Accounts[team];
			long num = Money(team) + entry.Net;
			Cash[team] = (int)Math.Floor((decimal)num / 1000000m);
			clubAccount.LastCash = Cash[team];
			clubAccount.Remainder = num - (long)Cash[team] * 1000000L;
            if(Active65)Stamp65(team,entry);
			if(!Active65 || !MergeStock21(team,entry))clubAccount.Journal.Add(entry);
		}

		internal void RecordTrip(int team, int from, int to)
		{
			ClubAccount clubAccount = Accounts[team];
			if (clubAccount.LastTrip != Day || clubAccount.LastFrom != from || clubAccount.LastTo != to)
			{
				double num = LeagueData.Distance(from, to);
				if (!(num <= 5.0))
				{
					long travel = Fare(team, num, clubAccount.Transport);
					clubAccount.LastTrip = Day;
					clubAccount.LastFrom = from;
					clubAccount.LastTo = to;
					Post(team, new ClubEntry
					{
						Day = Day,
						Travel = travel,
						Description = Arena.All[from].City + " → " + Arena.All[to].City + " · " + num.ToString("N0") + " км"
					});
				}
			}
		}

		internal long SponsorFee(int deal, int crowd, bool won)
		{
			switch (deal)
			{
			default:
				if (!won)
				{
					return 250000L;
				}
				return 1950000L;
			case 1:
				return (long)crowd * 140L;
			case 0:
				return 1050000L;
			}
		}

		internal ClubEntry Gate(int team, int opponent, int day, int stage, bool won, ClubAccount terms = null, double scale = 1.0, BoxOffice order = null, double slice = 1.0, int testPrice = 0, GateDemand demand = null)
		{
			ClubAccount clubAccount = terms ?? Accounts[team];
			ClubAccount clubAccount2 = Building(team);
			int num = Capacity(team);
			DateTime dateTime = Fixture.Start.AddDays(day);
			int num2 = ((dateTime.DayOfWeek == DayOfWeek.Saturday || dateTime.DayOfWeek == DayOfWeek.Sunday) ? 1 : 0);
			demand = demand ?? DemandFor(team, opponent, day);
			double num4 = demand.Form;
			double num5 = 1.0 + num4 + (double)num2 * 0.09 + ((stage > 1) ? (0.15 + 0.04 * (double)(stage - 2)) : 0.0);
			if (LeagueData.Distance(team, opponent) < 400.0)
			{
				num5 += 0.075;
			}
			num5 += 0.22 * (Arena.All[opponent].Demand - 0.8);
			num5 *= Market6.Factor(team);
			double num6 = 0.75 + 0.0028 * clubAccount2.Condition + Math.Min(0.06, (double)clubAccount.Parking * 6E-05);
			int num7 = ((testPrice > 0) ? testPrice : ((terms != null) ? clubAccount.Ticket : MatchPrice(team, opponent, day, stage, -1, demand)));
			Tuple<int, long, long> tuple = Admission(team, num7, stage, num5 * num6 * scale, day, opponent, order, slice, testPrice > 0, demand);
			return Arena6(team, opponent, day, stage, num7, tuple, clubAccount, won, testPrice > 0);
		}

		internal void SettleGate(PeriodGame match)
		{
			if (match.Stage < 1 || match.Period != 3 || match.Forfeit)
			{
				return;
			}
			int home = match.Home;
			ClubAccount clubAccount = Accounts[home];
			if (match.Day >= clubAccount.Opened && match.Day > clubAccount.LastGate)
			{
				ClubEntry clubEntry = Gate(home, match.Visitors, match.Day, match.Stage, match.Score[0] > match.Score[1]);
				FinishGate6(home, match.Visitors, match.Stage, clubEntry);
                if(Active65 && home==21 && Shared63(home) && !Alternative7(home))Tenant65(clubEntry);
				Post(home, clubEntry);
				AfterGate(home, clubEntry, match.Score[0] > match.Score[1]);
				clubAccount.LastGate = match.Day;
				PayBonus(match);
				if (!Active65 && home == 21 && Shared63(home) && !Alternative7(home))
				{
					Post(0, new ClubEntry
					{
						Day = Day,
						Description = "Аренда • Шанхайские Драконы",
						Events = clubEntry.Rent + clubEntry.Settlement,
						Costs = 1800000 + (long)clubEntry.Crowd * 115L
					});
				}
				ClubAccount clubAccount2 = Building(home);
				if(!Alternative7(home))clubAccount2.Condition = Math.Max(30.0, clubAccount2.Condition - 0.09 - 0.14 * (double)clubEntry.Crowd / (double)clubEntry.Capacity);
			}
		}

		internal int ProjectPrice(int team, int type)
		{
			if (type>=5) return ExtraPrice63(team,type);
			Arena arena = Arena.All[team];
			switch (type)
			{
			case 0:
				return 9 + Capacity(team) / 900;
			case 1:
				return arena.LandPrice * (Accounts[team].Plots + 2) / 2;
			case 2:
				return 21 + arena.LandPrice / 3;
			case 3:
				return 85 + arena.LandPrice / 2;
			default:
				return 14 + Accounts[team].Shops * 6;
			}
		}

		internal string ProjectLimit(int team, int type) => Limit63(team,type);
		internal string Invest(int type) => Project232(Local232(),type,true).Text;

		internal CoachCard HeadCard(int team)
		{
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate != null)
			{
				return CoachCard.Find(staffCandidate.Name);
			}
			return null;
		}

		internal int HeadDialogue(int team)
		{
			CoachCard coachCard = HeadCard(team);
			if (coachCard != null)
			{
				return coachCard.Dialogue;
			}
			return HeadFlex(team);
		}

		internal static double GroupEffect(CoachCard c, Player p, int year)
		{
			return (c != null) ? (c.GroupSkill(p, year) - 75) : 0;
		}

		internal string MarketScoutGrade(int team, string position)
		{
			return ScoutSkill(team, position).ToString();
		}

		internal string MarketDirectorGrade(int team)
		{
			return FinanceSkill(team).ToString();
		}

		public static string Assignment(int team, string position, int index)
		{
			if (position == "Вратарь")
			{
				switch (index)
				{
				default:
					return "Резерв";
				case 1:
					return "Сменщик";
				case 0:
					return "Старт";
				}
			}
			if (position == "Защитник")
			{
				if (index < 6)
				{
					if (index % 2 != 0)
					{
						return "Страховка";
					}
					return "Первый пас";
				}
				return "Резерв";
			}
			if (index >= 12)
			{
				return "Резерв";
			}
			if (index / 3 == 2)
			{
				return (new string[3] { "Давление", "Отбор", "Страховка" })[index % 3];
			}
			return ((team == 0) ? new string[3] { "Завершение", "Последний пас", "Страховка" } : new string[3] { "Скорость", "Последний пас", "Отбор" })[index % 3];
		}

		private static double Takeaway(int defence, int physical)
		{
			return 0.55 * (double)physical + 0.45 * (double)defence;
		}

		private double JobSkill(Player p, string job, int observer=-1)
		{
			return JobSkill(Perceived9(observer<0?p.Team:observer,p), job);
		}

		private static double JobSkill(int[] attributes, string job)
		{
			switch (job)
			{
			case "Завершение":
				return 0.8 * (double)attributes[1] + 0.2 * (double)attributes[3];
			case "Последний пас":
				return 0.7 * (double)attributes[2] + 0.3 * (double)attributes[3];
			case "Первый пас":
				return 0.7 * (double)attributes[2] + 0.3 * (double)attributes[0];
			case "Скорость":
				return 0.8 * (double)attributes[0] + 0.2 * (double)attributes[3];
			case "Давление":
				return 0.55 * (double)attributes[0] + 0.45 * (double)attributes[5];
			case "Отбор":
				return Takeaway(attributes[4], attributes[5]);
			default:
				return 0.8 * (double)attributes[4] + 0.2 * (double)attributes[0];
			}
		}

		public double RecentSelection(Player p, int team)
		{
			if (p.Position == "Вратарь")
			{
				double num = 0.0;
				double num2 = 1.0;
				foreach (PeriodGame item in RecentClubGames(team))
				{
					MatchPlayer matchPlayer = item.Squad.FirstOrDefault((MatchPlayer x) => x.Id == p.Id && x.Played && x.IceSeconds > 0);
					if (matchPlayer != null)
					{
						int num3 = matchPlayer.Against + matchPlayer.Saves;
						double num4 = (item.TrackLocations ? item.ShotLog.Where((LocatedShot s) => s.Keeper == p.Id).Sum((LocatedShot s) => s.Chance) : (0.091 * (double)num3));
						num += num2 * Math.Max(-3.5, Math.Min(2.5, num4 - (double)matchPlayer.Against)) * Math.Min(1.0, (double)num3 / 15.0);
						num2 *= 0.68;
					}
				}
				return Math.Max(-7.0, Math.Min(4.0, 1.3 * num));
			}
			IEnumerable<PeriodGame> enumerable = RecentClubGames(team);
			double num5 = 0.0;
			int num6 = 0;
			foreach (PeriodGame m in enumerable)
			{
				List<MatchPlayer> squad = m.Squad;
				Func<MatchPlayer, bool> predicate = (MatchPlayer x) => x.Id == p.Id && x.Played && m.TeamAt(x.Side) == team;
				MatchPlayer matchPlayer2 = squad.FirstOrDefault(predicate);
				if (matchPlayer2 != null)
				{
					num6++;
					if (matchPlayer2.EvenSeconds >= 240)
					{
						num5 += Math.Max(-2.0, Math.Min(2.0, 1.7 * (matchPlayer2.EvenFor - matchPlayer2.EvenAgainst) - 0.3 * (double)matchPlayer2.EvenGoalsAgainst));
					}
					num5 += ((HeadProfile(team) == 0) ? (0.8 * (double)matchPlayer2.Goals + 0.65 * (double)matchPlayer2.Assists + 0.08 * (double)matchPlayer2.Shots - 0.07 * (double)matchPlayer2.Minutes) : (0.45 * (double)(matchPlayer2.Goals + matchPlayer2.Assists) + Math.Min(1.3, (double)matchPlayer2.KillSeconds / 120.0) - 0.18 * (double)matchPlayer2.Minutes));
				}
			}
			if (num6 != 0)
			{
				return Math.Max(-4.0, Math.Min(4.0, num5 / (double)num6));
			}
			return 0.0;
		}

		private IEnumerable<PeriodGame> RecentClubGames(int team)
		{
			int found = 0;
			int i = Games.Count - 1;
			while (i >= 0 && found < 3)
			{
				PeriodGame m = Games[i];
				if (m.Period == 3 && m.Day < Day && (m.Home == team || m.Visitors == team))
				{
					found++;
					yield return m;
				}
				i--;
			}
		}

		private double SelectionBase(Player p, int team, int style, CoachCard coach)
		{
			var desk=team!=Club && Managed(team) ? Desk(team) : null;
			bool picked=team==Club ? p.Id==CoachPick && Day<CoachPickUntil :
				desk!=null && p.Id==desk.Promotion23 && Day<desk.PromotionUntil23;
			double num = picked ? 10 : 0;
			DressingBond dressingBond = Bond(p.Id, CoachKey(HeadName(team)));
			if (dressingBond != null && dressingBond.ReviewGames > 0)
			{
				num += 6.0;
			}
			return Selection17(team,p,style) + 0.06 * (double)BondLevel(dressingBond) + 0.5 * CoachScore(p, team, style) + 0.055 * (p.Morale - 50.0) + RecentSelection(p, team) + Rotation418(p) + num + 0.08 * StaffGroup9(coach,p,team) + 70.0 * (p.Efficiency() - 1.0);
		}

		private Player[] RankUnit(int team, string position, int style, int count)
		{
			return ProjectUnit(team, position, style, count, Players.Where((Player p) => p.Team == team && p.Position == position && p.ReturnDay <= Day));
		}

		private Player[] ProjectUnit(int team, string position, int style, int count, IEnumerable<Player> candidates)
		{
			List<Player> list = candidates.ToList();
			CoachCard coach = HeadCard(team);
			Dictionary<Player, double> baseScore = list.ToDictionary((Player p) => p, (Player p) => SelectionBase(p, team, style, coach)+TrialScore88(p,team));
			if (position == "Вратарь")
			{
				List<string> recent = (from x in MatchesOn(Day - 1).Where(m => m.Period == 3 && m.BenchVersion > 0).SelectMany(m => m.Squad)
					where x.Goalie && x.IceSeconds >= 2400
					select x.Id).ToList();
				return list.OrderByDescending((Player p) => baseScore[p] + 0.5 * PreparedKeeper(p, team, style, -1, false) - (recent.Contains(p.Id) ? 4.5 : 0.0)).ThenBy((Player p) => p.Id, StringComparer.Ordinal).Take(count)
					.ToArray();
			}
			List<Player> list2 = new List<Player>();
			while (list2.Count < count && list.Count != 0)
			{
				string job = Assignment(HeadProfile(team), position, list2.Count);
				Player item = list.OrderByDescending((Player p) => baseScore[p] + 0.5 * ((job == "Резерв") ? ((double)Estimate9(team,p)) : JobSkill(p, job, team))).ThenBy((Player p) => p.Id, StringComparer.Ordinal).First();
				list2.Add(item);
				list.Remove(item);
			}
			return list2.ToArray();
		}

		private double PreparedKeeper(Player p, int team, int style, int venue = -1, bool condition = true)
		{
			p.PrepareDevelopment();
			int[] weights = new int[6] { 2, 4, 0, 3, 4, 2 };
			if(condition)return .24*(Hockey.Fit(p,style)-p.Overall)+.09*(p.HockeySense-p.Attributes[4])+p.EfficiencyAt(venue)*(Hockey.Weighted(p.Attributes,weights)+p.Body.Weighted(weights))+.06*(p.Familiarity[style]-65)+.1*(Staff[team].Goalkeeping-75)+.045*(p.Morale-50);
			return 0.24 * (KnownFit9(team,p,style) - Estimate9(team,p)) + (condition?p.EfficiencyAt(venue):1) * ((double)Hockey.Weighted(Perceived9(team,p), weights) + p.Body.Weighted(weights)) + 0.06 * (p.Familiarity[style] - 65.0) + 0.1 * (double)(Staff[team].Goalkeeping - 75) + 0.045 * (p.Morale - 50.0);
		}

		private int SpecialSkill(Player p, int team, bool power,bool simulation=false)
		{
			int[] attributes = simulation?p.Attributes:Perceived9(team,p);
			double num = ((!power) ? ((team == 0) ? (0.55 * (double)attributes[4] + 0.3 * (double)attributes[0] + 0.15 * (double)attributes[5]) : (0.5 * (double)attributes[4] + 0.3 * (double)attributes[5] + 0.2 * (double)attributes[0])) : ((team == 0) ? (0.5 * (double)attributes[2] + 0.3 * (double)attributes[1] + 0.2 * (double)attributes[3]) : (0.5 * (double)attributes[1] + 0.3 * (double)attributes[2] + 0.2 * (double)attributes[0])));
			return (int)Math.Round(10.0 * num);
		}

		public string Session(Player p)
		{
			if (p == null || p.Team != Club)
			{
				return "Выберите игрока своего клуба.";
			}
			if (p.Morale >= 50.0)
			{
				return "Настроение игрока устойчивое. Сегодня помощь не требуется.";
			}
			ClubStaff clubStaff = Staff[Club];
			if (clubStaff.LastSession == Day)
			{
				return "Сегодня психолог уже провёл индивидуальную встречу.";
			}
			clubStaff.LastSession = Day;
			p.Morale = Math.Min(50.0, p.Morale + (double)clubStaff.Psychology / 14.0);
			string text = "Психолог провёл встречу с " + p.Name + ". Настроение " + p.Morale.ToString("F0") + "/100.";
			Log(text);
			return text;
		}

		private void RecoverMorale()
		{
			foreach (Player item in Players.Where((Player x) => x.Team >= 0))
			{
				if (item.Morale < 50.0)
				{
					item.Morale = Math.Min(50.0, item.Morale + (double)Staff[item.Team].Psychology / 100.0);
				}
				else
				{
					item.Morale = Math.Max(50.0, item.Morale - 0.6);
				}
			}
		}

		private void MatchMood(PeriodGame m)
		{
			foreach (MatchPlayer sk in m.Squad.Where((MatchPlayer s) => s.Played))
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player x) => x.Id == sk.Id;
				Player player = players.FirstOrDefault(predicate);
				int num = m.TeamAt(sk.Side);
				if (player != null && player.Team == num)
				{
					int value = m.Score[sk.Side] - m.Score[1 - sk.Side];
					double num2 = Math.Sign(value) * 3 + Math.Min(2, sk.Goals + sk.Assists);
					if (sk.Goalie && sk.Against >= 4)
					{
						num2 -= 2.0;
					}
					if (num2 < 0.0)
					{
						num2 *= MoraleLossFactor(num) * (1.0 - 0.009 * GroupEffect(HeadCard(num), player, Date.Year));
					}
					player.Morale = Math.Max(0.0, Math.Min(100.0, player.Morale + num2));
				}
			}
		}

		internal bool CanReducePayroll(int team, int change)
		{
			if (change < 0)
			{
				return Limits41(team).Floor + change * Million41 >= Minimum41(team);
			}
			return true;
		}

		private bool ExchangeDepth(Player[] surplus)
		{
			Player[] array = (from player5 in surplus
				where (Estimate9(player5.Team,player5) < 86 || WantsTrade42(player5)) && player5.ReturnDay <= Day && !Inbox.Any((ClubMessage m) => (m.OfferedId == player5.Id || m.PlayerId == player5.Id) && string.IsNullOrEmpty(m.Resolution) && m.Subject == "Предложение обмена")
				group player5 by new { player5.Team, player5.Position } into g
				select g.OrderByDescending(WantsTrade42).ThenByDescending((Player x) => TradeValue(x, x.Team)).First()).ToArray();
			if (array.Length < 2)
			{
				return false;
			}
			// Shortlist by position; decide using the two complete post-trade rosters.
			Player player = null;
			Player player2 = null;
			double num = 0.0;
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				for (int num3 = num2 + 1; num3 < array.Length; num3++)
				{
					Player player3 = array[num2];
					Player player4 = array[num3];
					if (player3.Team == player4.Team || RivalPremium(player3, player4.Team) > 0 || RivalPremium(player4, player3.Team) > 0 || Math.Abs(Estimate9(player3.Team,player3) - Estimate9(player3.Team,player4)) > 10)
					{
						continue;
					}
					if (!CanRegister(player3.Team,player4,player3) || !CanRegister(player4.Team,player3,player4) || SwapIssue41(player3,player4,0)!=null)continue;
                    var decision=TradeCase419(player3,player4);
                    if(decision.Fits(0))
                    {
                        double num7=Math.Min(-decision.Seller.Required,-decision.Buyer.Required)+.15*(-decision.Seller.Required-decision.Buyer.Required);
						if (num7 > num)
						{
							num = num7;
							player = player3;
							player2 = player4;
						}
					}
				}
			}
			if (player == null)
			{
				return false;
			}
			int team = player.Team;
			int team2 = player2.Team;
			var autoSwap=Begin41("обмен",player,team2,other:player2,automatic:true);
			Player[] array2 = new Player[2] { player, player2 };
			foreach (Player p in array2)
			{
				EndPlayerCommitments(p);
				MovePlayer(p, (p == player) ? team2 : team);
				p.ClubEntryDay = Day;
				p.AppearanceDays.Clear();
				p.TrustOwner = (p.TrustCoach = 50);
				p.ReviewFrom = Day;
				p.RoleReview = null;
				Talks.RemoveAll((Talk t) => t.PlayerId == p.Id);
				SwapTalks.RemoveAll((Talk t) => t.PlayerId.Split('/').Contains(p.Id));
			}
			Finish41(autoSwap,player);
			Log("Обмен · " + Hockey.Clubs[team] + " получает " + player2.Name + ", " + Hockey.Clubs[team2] + " — " + player.Name + ". Без доплаты.");
			return true;
		}

		internal static double Trip(Player p, int venue)
		{
			int num = ((p.LocationClub < 0) ? p.Team : p.LocationClub);
			if (venue < 0 || num < 0 || venue == num)
			{
				return 0.0;
			}
			double num2 = LeagueData.Distance(num, venue);
			if (!(num2 < 5.0))
			{
				return Math.Min(14.0, 1.5 + num2 / 520.0);
			}
			return 0.0;
		}

		public int LoadFor(int team)
		{
			if (PracticePlan[team] >= 0)
			{
				return PracticePlan[team];
			}
			PeriodGame periodGame = Games.FindLast(g => g.Period == 3 && (g.Home == team || g.Visitors == team));
			if (periodGame != null && Day - periodGame.Day <= 1 || World73 && Lower7(team) &&
                VhlGames.Any(g=>g.Day>=Day-1 && g.Day<=Day && (g.Home==Registry7.VId(team) || g.Away==Registry7.VId(team))))
			{
				return 0;
			}
			double num = (from p in Players
				where p.Team == team
				select p.Fatigue).DefaultIfEmpty().Average();
			if (num >= 35.0)
			{
				return 1;
			}
			if (Day % 7 != 6)
			{
				if (Day % 7 != 4)
				{
					if (Date.Month != 8 || Day % 3 != 0)
					{
						return 2;
					}
					return 3;
				}
				return 1;
			}
			return 0;
		}

		internal void Arrive(PeriodGame m)
		{
			foreach (MatchPlayer sk in m.Squad)
			{
				List<Player> players = Players;
				Predicate<Player> match = (Player x) => x.Id == sk.Id;
				Player player = players.Find(match) ?? (World73 && Lower7(m.Home)?Farm.Find(match):null);
				if (player != null)
				{
					player.Relocate(m.Home);
				}
			}
		}

		internal void MatchLoad(PeriodGame m)
		{
			if (m.Forfeit || m.Day!=Day) return;
			var roster = Players.Where(x=>x.Team==m.Home || x.Team==m.Visitors).ToDictionary(x=>x.Id);
			if(World73 && Lower7(m.Home))
				foreach(var p in Farm.Where(x=>x.AffiliateId==Registry7.VId(m.Home) || x.AffiliateId==Registry7.VId(m.Visitors)))
					roster[p.Id]=p;
			var strength = new double[2];
			for (int side=0;side<2;side++)
				strength[side] = m.Squad.Where(x=>x.Side==side && x.IceSeconds>0 && roster.ContainsKey(x.Id))
					.Select(x=>(double)roster[x.Id].Overall).DefaultIfEmpty(Development33.Anchor(Nhl82.Is(m.Home)?League33.Nhl:Lower7(m.Home)?League33.Vhl:League33.Khl)).Average();
			foreach (var sk in m.Squad.Where(x=>x.IceSeconds>0))
			{
				Player p;
				if (roster.TryGetValue(sk.Id,out p) && p.Progress33?.LastGame != m.Day)
				{
					LoadAndLearn33(p,sk.IceSeconds/60.0,Nhl82.Is(m.Home)?League33.Nhl:Lower7(m.Home)?League33.Vhl:League33.Khl,strength[1-sk.Side],sk.WorkFactor42);
					if (p.Progress33?.LastGame != m.Day) continue;
                    if(Nhl82.Is(m.Home))
                    {
                        p.Progress33.PowerN84+=sk.PowerSeconds;
                        p.Progress33.KillN84+=sk.KillSeconds;
                    }
                    else if(Lower7(m.Home))
                    {
                        p.Progress33.PowerV24+=sk.PowerSeconds;
                        p.Progress33.KillV24+=sk.KillSeconds;
                    }
                    else
                    {
                        p.Progress33.Power418+=sk.PowerSeconds;
                        p.Progress33.Kill418+=sk.KillSeconds;
                    }
				}
			}
			foreach (var p in roster.Values)
				if (p.Progress33?.LastGame!=m.Day)
					Development33.Opportunity(p,SeasonYear,m.Day,0);
		}

		private void PracticeDay()
		{
			PruneMentors();
			foreach (Player player in Players)
			{
				if(player.Progress33?.LastRest!=Day)player.Acclimate();
			}
			Random random = new Random(BargainingSeed + Day * 7919 + 167);
			foreach (int team in Offices7)
			{
				PeriodGame periodGame = MatchesOn(Day).FirstOrDefault(g => g.Home == team || g.Visitors == team);
				int num = LoadFor(team);
				CoachCard c = HeadCard(team);
				var staff41 = TeachingStaff41(team);
				int num2 = (AtCamp(team) ? Accounts[team].CampMode : 0);
				foreach (Player p in Players.Where((Player x) => x.Team == team))
				{
					if (p.Retired || p.Progress33?.LastRest==Day) continue;
					bool played = p.Progress33?.LastGame==Day || (periodGame!=null && periodGame.Squad.Any(s=>s.Id==p.Id && s.IceSeconds>0));
					// Legacy appearances contain no minutes. No invented full match for training.
					if (!played && periodGame==null && p.AppearanceDays.Contains(Day))
					{
						played=true;
						p.Fatigue=Math.Min(100,p.Fatigue+(p.Position=="Вратарь" ? 22 : 17)*p.Body.Load);
						p.Rhythm=Math.Min(100,p.Rhythm+6);
					}
					int load = !played && periodGame==null && p.Progress33?.LastChance!=Day && p.ReturnDay<=Day ? SafeLoad63(p,Work418(p,num)) : 0;
					p.ConditionBody(played,!played && p.ReturnDay>Day,load);
					Recover63(p,load,num2,played);
					if (played) continue;
					if (p.Fatigue>65) p.Morale=Math.Max(0,p.Morale-.65*MoraleLossFactor(team));
					if (load==0) continue;
					p.Log33(SeasonYear).Practices++;
					double work=load==3 ? 1.55 : load==2 ? 1 : .40;
					double teaching=Development33.Teaching42(PracticeSpeed41(staff41,p),GroupEffect(c,p,SeasonYear)*.009,
						MentorPractice(p),num2*.12,Practice63(p));
					Earn33(p,false,work*teaching);
					double num8=Development33.PracticeRisk(p,load);
					if (random.NextDouble() < num8)
					{
						Injury injury = Health.Diagnose(random, p.Id, Day);
						injury.Source = "Тренировка";
						RegisterInjury(p, injury, random);
						string text = p.Name + " · " + injury.Description + ". Ожидаемый допуск " + Return63(p) + ".";
						Log("Травма на тренировке · " + text);
						MailTo(team, "Врач клуба", "Травма на тренировке", text, Day);
					}
				}
				PlanTrip(team);
			}
			foreach (Player item in Players.Where((Player x) => x.Team < 0 && !x.Retired && x.Progress33?.LastRest!=Day))
			{
				Development33.Recover(item,SeasonYear,Day,0,0,0,false);
				if (item.ReturnDay > Day || item.FatChangeKg > 0.0 || item.MuscleChangeKg < 0.0 || item.LowLoadDays > 0)
				{
					item.ConditionBody(false, item.ReturnDay > Day, 2);
				}
			}
		}

		private double MoraleLossFactor(int team)
		{
			return 1.0 - (double)Staff[team].Psychology / 300.0 - ResilienceBonus41(team);
		}

		internal void ReviewStartingDefence()
		{
			if (DefenceReviewed)
			{
				return;
			}
			DefenceReview[] reviewed = DefenceReview.Reviewed;
			foreach (DefenceReview row in reviewed)
			{
				List<Player> players = Players;
				Predicate<Player> match = (Player x) => x.Id == row.Id;
				Player player = players.Find(match);
				if (player != null && !player.Detailed341)
				{
					player.Attributes[4] = Math.Max(1, Math.Min(99, player.Attributes[4] + row.Estimate() - row.Original));
					player.Overall = People.Rating(player.Position, player.Attributes);
					player.Ceiling = Math.Max(player.Overall, player.Ceiling);
				}
			}
			DefenceReviewed = true;
		}

		// The shortlist is a view of existing rights. Opening it consumes no random
		// numbers, changes no contract and creates no parallel player or NHL claim.
		internal Player[] ProspectClass()
		{
			if (Club < 0 || Nhl82.Is(Club) || Suspended16(Club) || !Offices7.Contains(Club) || DraftYear == SeasonYear)
				return Array.Empty<Player>();
			bool Available(Player p) => ClearYouth9(p) && p.Team == Club && p.JuniorRights && !p.Signed && !p.Retired &&
				!p.Relief && p.WaiverUntil == 0 && p.ShortUntil == 0 && !Reserved85(p.Id) &&
				p.ReturnDay <= Day && p.LastFarmGame != Day && !p.AppearanceDays.Contains(Day) &&
				p.MoveDay9 != Day + 1 && p.AgeIn(SeasonYear) >= 18 && p.AgeIn(SeasonYear) <= 21;
			var students = Youth41.Where(p => Available(p) && YouthAllowed9(p) && p.TwoWay &&
				(p.JuniorDeal9 == JuniorDeal9.ThreeWay || p.JuniorDeal9 == JuniorDeal9.TwoWay) &&
				FindPro(p.Id) == null);
			var reserve = Farm.Where(p => Available(p) && FindPro(p.Id) == p && !Youth41.Contains(p));
			// Give older cohorts priority. At equal age use actual game experience
			// and a stable ID tie-break, never the secret rating or the ceiling.
			var pool = students.Concat(reserve).GroupBy(p => p.Id).Select(g => g.First())
				.OrderBy(p => p.BirthYear).ThenByDescending(p => p.LastSeasonGames)
				.ThenBy(p => p.Id, StringComparer.Ordinal).ToArray();
			var first = FarmRoles.SelectMany((pos,i) => pool.Where(p => p.Position == pos).Take(i+1)).ToArray();
			return first.Concat(pool.Except(first)).Take(6).ToArray();
		}

		internal string PickRookie(string id)
		{
			if (DraftYear == SeasonYear) return "Выбор в этом сезоне уже сделан.";
			var source = ProspectClass();
			var player = source.FirstOrDefault(x => x.Id == id);
			if (player == null) return "Права, договор или доступность изменились. Обновите список выпускников.";
			if (!RegistrationWindow42(Club,Date)) return "Окно первого договора закрыто до 1 июня.";
			if (!CanRegister(Club,player)) return Registration73(Club,player) ?? "Игрок не проходит ограничения заявки.";
			if (Accounts[Club].Unpaid73 > 0) return "Сначала погасите задержанные зарплаты.";
			int years9=YouthYears9(player),rate=YouthTenths29(Club,player),w=(rate+9)/10,cut=w*10-rate;
            string terms=FirstOffer29(Club,player);
            string issue = YouthMoney9(Club,TutorPay9(player,w,years9,cut)) ?? Issue41(Club,player,player,w,years9,cut29:cut);
			if (issue != null) return issue;
			bool school = Youth41.Contains(player);
			bool longShot = source.Length == 6 && Estimate9(Club,player) == source.Min(q => Estimate9(Club,q));
			var rookieDeal = Begin41("новичок",player,Club);
			rookieDeal.Previous = 0;
			if (school)
			{
				rookieDeal.Public5.From = History5.School(player.JuniorClub41);
				rookieDeal.Public5.FromLeague = History5.M;
				rookieDeal.Public5.FromClub = player.JuniorClub41;
				Youth41.Remove(player);
				player.VhlClass41 = -SeasonYear;
			}
			else
			{
				LeaveAffiliate24(player);
				Farm.Remove(player);
			}
			PayTutors9(Club,player,w,years9,cut);
			player.JuniorRights = player.Registered9 = player.Called9 = false;
			player.AffiliateId = 0;
			player.AssignedDay = player.ClubEntryDay = Day;
			player.MoveDay9 = Day + 1;
			player.Wage = w;
			player.Years = years9;
			player.Role = Hockey.Roles[0];
			player.Signed = true;
			player.ContractStartSeason = FinanceYear41;
			StartContract41(player,cut29:cut);
			player.LocationClub = Club;
			MovePlayer(player, Club);
			Players.Add(player);
			if (school) RegisterYouth9();
			player.StartingMarketRating = player.Overall;
			player.StartingMarketWage = player.Wage;
			if (player.Opening == null || player.Opening.Year != SeasonYear) CaptureOpening(player, "Из школы");
			Finish41(rookieDeal,player,hire:true);
			DraftYear = SeasonYear;
			DraftPick = player.Id;
			if (longShot) Unlock(75);
			TrackDevelopment();
			ArenaAudio.Effect("sign");
			string text = player.Name + " выбран клубом «" + Hockey.Clubs[Club] + "». Контракт на "+terms+". Роль — ротация.";
			Receive("Служба клуба", "Выпускники школы", text, Day);
			Inbox.Last().PlayerId = player.Id;
			Log(text);
			return text;
		}

		private static string CoachKey(string coach)
		{
			return "coach:" + coach;
		}

		internal DressingBond Bond(string a, string b, bool create = false)
		{
			if (string.CompareOrdinal(a, b) > 0)
			{
				string text = a;
				a = b;
				b = text;
			}
			if (bondIndex.Count != Relationships.Count)
			{
				bondIndex.Clear();
				foreach (DressingBond relationship in Relationships)
				{
					bondIndex[relationship.First + "|" + relationship.Second] = relationship;
				}
			}
			string key = a + "|" + b;
			DressingBond value;
			if (!bondIndex.TryGetValue(key, out value) && create)
			{
				DressingBond dressingBond = new DressingBond();
				dressingBond.First = a;
				dressingBond.Second = b;
				dressingBond.LastDay = Day;
				value = dressingBond;
				Relationships.Add(value);
				bondIndex[key] = value;
			}
			return value;
		}

		internal int BondLevel(DressingBond b)
		{
			if (b == null)
			{
				return 0;
			}
			return Math.Sign(b.Value) * Math.Max(0, Math.Abs(b.Value) - Math.Max(0, Day - b.LastDay - 28) / 10);
		}

		private void NoteBond(DressingBond b, int delta, string reason)
		{
			b.Value = Math.Max(-32, Math.Min(32, BondLevel(b) + delta));
			b.LastDay = Day;
			b.Reason = reason;
		}

		internal double TeamClimate(int team)
		{
			double weight = 0, total = 0;
			foreach (var p in Players.Where(x => x.Team == team && !x.Retired))
			{
				// Only the active appointment at this club can weight an existing bond.
				int letter = p.Letter64;
				double w = letter == 2 ? 1.10 : letter == 1 ? 1.05 : 1;
				weight += w;
				total += w * CoachRelation(p, team);
			}
			return weight == 0 ? 0 : total / weight;
		}

		internal bool CanMentor(Player mentor, Player student)
		{
			if (mentor != null && student != null && !mentor.Retired && !mentor.Relief && !mentor.InSystem &&
				!student.Retired && !student.Relief && mentor.Team == Club && student.Team == Club &&
				mentor.BirthYear > 0 && student.BirthYear > 0 && Date.Year - student.BirthYear <= 23 &&
				student.BirthYear - mentor.BirthYear >= 8)
			{
				return !Mentoring.Any((MentoringPair x) => x.Mentor == mentor.Id || x.Student == student.Id);
			}
			return false;
		}

		internal bool AvailableMentor344(Player mentor, Player pupil) =>
			CanMentor(mentor, pupil) && Players.Contains(mentor)
			&& BondLevel(Bond(mentor.Id, pupil.Id)) >= -6;

		internal IEnumerable<Player> MentorOptions344(Player pupil)
		{
			if (pupil == null || pupil.Team != Club || pupil.BirthYear <= 0) return Enumerable.Empty<Player>();
			return Players.Where(x => x.Team == Club && !x.Retired && !x.Relief && !x.InSystem &&
					x.BirthYear > 0 && pupil.BirthYear - x.BirthYear >= 8)
				.OrderByDescending(x => AvailableMentor344(x, pupil))
				.ThenByDescending(x => x.Position == pupil.Position)
				.ThenByDescending(x => Reading9(Club,x,Keeper42(x)?"g_positioning":"teamwork"))
				.ThenByDescending(x => BondLevel(Bond(x.Id, pupil.Id)))
				.ThenBy(x => x.Id, StringComparer.Ordinal);
		}

		internal string LinkMentor(Player mentor, Player student)
		{
			PruneMentors();
			if (!CanMentor(mentor, student))
			{
				return "Нужны свободный опытный партнёр и игрок до 23 лет, разница в возрасте от 8 лет.";
			}
			if (BondLevel(Bond(mentor.Id, student.Id)) < -6)
			{
				return "Игроки хотят сперва уладить разногласия.";
			}
			Mentoring.Add(new MentoringPair
			{
				Club = Club,
				Mentor = mentor.Id,
				Student = student.Id
			});
			return "Наставник назначен: " + mentor.Name + ".";
		}

		internal void PruneMentors()
		{
			Mentoring.RemoveAll((MentoringPair m) => !Players.Any((Player p) => p.Team == m.Club && p.Id == m.Mentor) || !Players.Any((Player p) => p.Team == m.Club && p.Id == m.Student && p.BirthYear >= Date.Year - 23));
		}

		private double MentorPractice(Player p)
		{
			MentoringPair pair = Mentoring.FirstOrDefault((MentoringPair x) => x.Club == p.Team && x.Student == p.Id);
			if (pair == null)
			{
				return 1.0;
			}
			Player player = Players.Find((Player x) => x.Id == pair.Mentor && x.Team == p.Team && x.ReturnDay <= Day);
			if (player == null || player.AppearanceDays.Contains(Day))
			{
				return 1.0;
			}
			DressingBond b = Bond(p.Id, player.Id, true);
			if (++pair.Sessions == 10 && pair.Club == Club && (DraftPick == p.Id || Transactions41.Any(d=>d.Kind=="новичок" && d.Buyer==Club && d.Player==p.Id) || p.Id.StartsWith("rookie-", StringComparison.Ordinal) && p.Id.Split('-').ElementAtOrDefault(2)==Club.ToString()))
			{
				Unlock(73);
			}
			if (pair.Sessions % 5 == 0)
			{
				NoteBond(b, 2, "Пять совместных тренировок с наставником");
			}
			return 1.04 + (double)Math.Max(0, BondLevel(b)) * 0.001 + 0.0003 * (double)(player.Teamwork - 55);
		}

		internal int CoachRelation(Player p, int team)
		{
			return BondLevel(Bond(p.Id, CoachKey(HeadName(team))));
		}

		private void SnapshotRelationships(PeriodGame m)
		{
			m.MatchCoaches = new string[2]
			{
				HeadName(m.Home),
				HeadName(m.Visitors)
			};
			for (int i = 0; i < m.Squad.Count; i++)
			{
				MatchPlayer matchPlayer = m.Squad[i];
				matchPlayer.SocialSlot = i;
				matchPlayer.PartnerRatings = new int[m.Squad.Count];
				for (int j = 0; j < m.Squad.Count; j++)
				{
					if (matchPlayer.Side == m.Squad[j].Side && i != j)
					{
						matchPlayer.PartnerRatings[j] = BondLevel(Bond(matchPlayer.Id, m.Squad[j].Id));
					}
				}
			}
		}

		private void ReviewPartners(PeriodGame m)
		{
			int count = m.Squad.Count;
			int[,] array = new int[count, count];
			int[,] array2 = new int[count, count];
			int[,] array3 = new int[count, count];
			for (int i = 0; i < m.FrameCount; i++)
			{
				int num = m.PassOutcome(i);
				int num2 = m.FrameValue(i, 4);
				int num3 = m.FrameValue(i, 5);
				if (num > 0 && num2 < count && num3 < count)
				{
					if (num == 1)
					{
						array[Math.Min(num2, num3), Math.Max(num2, num3)]++;
					}
					else
					{
						array2[Math.Min(num2, num3), Math.Max(num2, num3)]++;
					}
				}
				if (i % 12 != 0)
				{
					continue;
				}
				for (int j = 0; j < 2; j++)
				{
					for (int k = 0; k < 5; k++)
					{
						for (int l = k + 1; l < 5; l++)
						{
							num2 = m.FrameValue(i, 12 + 3 * (6 * j + k));
							num3 = m.FrameValue(i, 12 + 3 * (6 * j + l));
							if (num2 < count && num3 < count)
							{
								array3[Math.Min(num2, num3), Math.Max(num2, num3)]++;
							}
						}
					}
				}
			}
			for (int n = 0; n < count; n++)
			{
				for (int num4 = n + 1; num4 < count; num4++)
				{
					if (m.Squad[n].Side != m.Squad[num4].Side)
					{
						continue;
					}
					bool flag = array2[n, num4] >= 3 && array2[n, num4] > array[n, num4];
					int num5 = m.Squad[n].Support + m.Squad[num4].Support;
					int num6 = ((!flag) ? ((array[n, num4] < 4) ? ((array3[n, num4] >= 5) ? 1 : 0) : ((num5 >= 140) ? 3 : 2)) : ((num5 >= 140) ? (-2) : ((num5 > 0 && num5 < 100) ? (-4) : (-3))));
					if (num6 != 0)
					{
						DressingBond dressingBond = Bond(m.Squad[n].Id, m.Squad[num4].Id, true);
						dressingBond.Games++;
						NoteBond(dressingBond, num6, flag ? "Несколько передач между партнёрами сорвались" : ((array[n, num4] >= 4) ? "Удачные передачи в матче" : "Совместные смены"));
						if (flag && dressingBond.Value <= -5 && Managed(m.TeamAt(m.Squad[n].Side)) && Day - dressingBond.LastComplaint >= 28)
						{
							dressingBond.LastComplaint = Day;
							MailTo(m.TeamAt(m.Squad[n].Side),m.Squad[n].Name,"Взаимопонимание в звене","У нас с " + m.Squad[num4].Name + " снова не прошли передачи (" + array2[n, num4] + " за матч). Хотелось бы вместе отработать розыгрыш.",Day,m.Squad[n].Id,m.Squad[num4].Id);
						}
					}
				}
			}
		}

		private void EndStaffContract(StaffContract d)
		{
			ClosePost9(d);
			StaffDeals.Remove(d);
			ReleaseCoach18(d);
			if (d.Role != 0)
			{
				return;
			}
			string b = CoachKey(d.Name);
			foreach (Player item in Players.Where((Player x) => x.Team == d.Club))
			{
				DressingBond dressingBond = Bond(item.Id, b);
				if (dressingBond != null)
				{
					dressingBond.ReviewGames = 0;
				}
			}
			if (d.Club != Club)
			{
				return;
			}
			CoachPick = null;
			CoachPickUntil = -1;
			ForwardLine = DefencePair = null;
			foreach (ClubMessage item2 in Inbox.Where((ClubMessage x) => x.Subject == "Разговор о работе с тренером" && x.CoachAtIssue == d.Name && string.IsNullOrEmpty(x.Resolution)))
			{
				Resolve(item2, "Штаб сменился. Договорённости с прежним тренером закрыты.");
			}
		}

		private void EndPlayerCommitments(Player p,bool toFarm=false)
		{
			ClearAds87(p);
			p.ListedUntil42=0;
			p.Instructions42=null;
			ForgetCombination(p);
			p.Intensity418=-1;
			foreach (DressingBond item in Relationships.Where((DressingBond x) => x.ReviewGames > 0 && (x.First == p.Id || x.Second == p.Id)))
			{
				item.ReviewGames = 0;
			}
			Mentoring.RemoveAll((MentoringPair x) => x.Student == p.Id || x.Mentor == p.Id);
			foreach (ClubMessage item2 in Inbox.Where((ClubMessage x) => (x.Subject == "Разговор о работе с тренером" || !toFarm && x.Subject=="Обещанная роль") && x.PlayerId == p.Id && string.IsNullOrEmpty(x.Resolution)))
			{
				Resolve(item2, "Игрок сменил клуб.");
			}
		}

		internal void ReviewDressingRoom(PeriodGame m)
		{
			if (m.RelationshipsRecorded || m.Period < 3 || m.Forfeit || m.MatchCoaches == null)
			{
				return;
			}
			m.RelationshipsRecorded = true;
			ReviewPartners(m);
			int side;
			for (side = 0; side < 2; side++)
			{
				int team = m.TeamAt(side);
				string text = m.MatchCoaches[side];
				Dictionary<string, MatchPlayer> dictionary = m.Squad.Where((MatchPlayer s) => s.Side == side).ToDictionary((MatchPlayer s) => s.Id);
				foreach (Player p in Players.Where((Player player) => player.Team == team && player.ReturnDay <= Day))
				{
					MatchPlayer value;
					dictionary.TryGetValue(p.Id, out value);
					bool flag = value != null && value.IceSeconds > 0;
					bool flag2 = p.Role == Hockey.Roles[2] || Estimate9(p.Team,p) >= 86;
					bool flag3 = p.Role == Hockey.Roles[1] || flag2;
					if (!flag3 && !flag)
					{
						continue;
					}
					bool flag4 = flag && (!flag2 || value.IceSeconds >= ((p.Position == "Вратарь") ? 1800 : 780));
					bool flag5 = flag3 && !flag4 && Promised42(p)<0 && p.RehabDays<=0;
					DressingBond dressingBond = Bond(p.Id, CoachKey(text), true);
					dressingBond.Games++;
					int num = Promised42(p)>=0 ? 0 : (flag5 ? (-3) : (flag4 ? 1 : 0));
					string text2 = (flag5 ? "Роль сократилась в последнем матче" : "Тренер доверил игровое время");
					if (flag4 && value.Goals + value.Assists > 0)
					{
						if (Promised42(p)>=0) text2="Гол или результативная передача";
						num++;
					}
					if (flag && (value.Dismissed || value.Minutes >= 5))
					{
						num -= (value.Dismissed ? 4 : 2);
						text2 = "Тренер недоволен дисциплиной · " + value.Minutes + " штрафных минут";
					}
					if (Promised42(p)>=0) dressingBond.ReviewGames=0;
					if (dressingBond.ReviewGames > 0)
					{
						if (flag4)
						{
							dressingBond.GoodGames++;
						}
						if (--dressingBond.ReviewGames == 0)
						{
							bool flag6 = dressingBond.GoodGames >= 2;
							num += (flag6 ? 6 : (-7));
							text2 = (flag6 ? "Договорённость о роли выполнена" : "Договорённость о роли сорвана");
							if (Managed(team))
							{
								MailTo(team,p.Name, "Итог разговора", text2 + ". Достаточное время в " + dressingBond.GoodGames + " матчах из 3.", Day,p.Id);
							}
						}
					}
					if (num!=0) NoteBond(dressingBond, num, text2);
					if (Managed(team) && flag5 && dressingBond.Value <= -8 && dressingBond.ReviewGames == 0 && Day - dressingBond.LastComplaint >= 21 && !(team==Club?Inbox:Desk(team).Mail).Any((ClubMessage x) => x.Subject == "Разговор о работе с тренером" && x.PlayerId == p.Id && string.IsNullOrEmpty(x.Resolution)))
					{
						dressingBond.LastComplaint = Day;
						MailTo(team,p.Name, "Разговор о работе с тренером", "Хочу обсудить свою роль. " + text + " дал мне " + MatchPlayer.Clock((value != null) ? value.IceSeconds : 0) + " в последнем матче. Прошу встречи со штабом.", Day,p.Id);
						ClubMessage clubMessage = (team==Club?Inbox:Desk(team).Mail).Last();
						clubMessage.CoachAtIssue = text;
					}
				}
			}
		}

		internal string ReplyComplaint(ClubMessage m, string choice)
		{
			if(choice=="Отстранить главного тренера")return Reply232(Local232(),m,choice,true).Text;
			Player player = Players.Find((Player x) => x.Id == m.PlayerId && x.Team == Club);
			if (player == null || HeadName(Club) != m.CoachAtIssue)
			{
				choice = "Обращение закрыто после изменения состава или штаба.";
			}
			else
			{
				DressingBond dressingBond = Bond(player.Id, CoachKey(m.CoachAtIssue), true);
				switch (choice)
				{
				case "Согласовать пробу на три матча":
					dressingBond.ReviewGames = 3;
					dressingBond.GoodGames = 0;
					player.TrustOwner = Trust(player.TrustOwner + 2);
					NoteBond(dressingBond, 2, "Назначен пересмотр роли через три матча");
					break;
				case "Поддержать решение штаба":
					player.TrustOwner = Trust(player.TrustOwner - 2);
					NoteBond(dressingBond, -1, "Менеджер поддержал решение штаба");
					break;
				default:
					return "";
				}
			}
			Resolve(m, choice);
			return choice;
		}

		internal string RoomReport(Player p)
		{
			if (p == null || p.Team < 0)
			{
				return "";
			}
			string text = HeadName(p.Team);
			DressingBond dressingBond = Bond(p.Id, CoachKey(text));
			List<Player> source = Players.Where((Player x) => x.Team == p.Team).ToList();
			MentoringPair mentor = Mentoring.FirstOrDefault((MentoringPair x) => x.Club == p.Team && x.Student == p.Id);
			var source2 = from x in source
				where x != p
				select new
				{
					Player = x,
					Link = Bond(p.Id, x.Id)
				} into x
				where x.Link != null
				orderby Math.Abs(BondLevel(x.Link)) descending, x.Player.Name
				select x;
			return text + " · отношения с игроком " + (50 + BondLevel(dressingBond)) + "/100 · среднее по команде " + (50.0 + TeamClimate(p.Team)).ToString("F0") + "/100\r\n" + ((dressingBond == null) ? "Совместная история в этой карьере ещё не началась." : (dressingBond.Reason + " · " + DateOf(dressingBond.LastDay) + ((dressingBond.ReviewGames > 0) ? (". Пересмотр через " + dressingBond.ReviewGames + " матча.") : ""))) + ((mentor == null) ? "" : ("\r\nНаставник: " + (from x in source
				where x.Id == mentor.Mentor
				select x.Name).FirstOrDefault() + " · совместных тренировок " + mentor.Sessions)) + "\r\n\r\nПартнёры по команде\r\n" + string.Join("\r\n", source2.Select(x => x.Player.Name + " · " + (50 + BondLevel(x.Link)) + "/100 · " + x.Link.Reason + " · " + DateOf(x.Link.LastDay)));
		}

		internal string MarketOrigin(StaffCandidate p)
		{
			if (!ReleasedOutside.Contains(p.Name) && !FormerHead18(p))
			{
				return p.Origin;
			}
			return "Свободен";
		}

		internal int MovePremium(StaffCandidate p)
		{
			switch (MarketOrigin(p))
			{
			default:
				return 0;
			case "Германия":
			case "Финляндия":
				return 35;
			case "Швейцария":
				return 45;
			case "НХЛ":
				return 80;
			}
		}

		internal int OutsideFee(StaffCandidate p)
		{
			string text = MarketOrigin(p);
			if (text != "Свободен" && text != StaffPool18.Break)
			{
				if (!(text == "ВХЛ"))
				{
					return p.Price / 2;
				}
				return p.Price / 3;
			}
			return 0;
		}

		internal bool CanApproach(StaffCandidate p) => CanApproach(p,Club);

		internal int RequestedStaffSalary(StaffCandidate p)
		{
			return (int)Math.Ceiling((double)p.Price * (1.0 + (double)MovePremium(p) / 100.0));
		}

		internal string ExternalTerms(StaffCandidate p)
		{
			string text = MarketOrigin(p);
            decimal rate=Request23(p,null);
            if(p.Origin==null)return "Свободен · оклад от "+StaffPay30.Text(rate)+" млн ₽ за год. Выплата при подписании.";
			if(text==StaffPool18.Break)
				return "После перерыва · оклад от "+StaffPay30.Text(rate)+" млн ₽ за год, без выкупа. "+(CanApproach(p)?"Готов обсуждать возвращение.":"Пока не готов вернуться. Новый контакт с "+DateOf(90*(Day/90+1))+".");
			return text + ((text == "Свободен") ? "" : (" · " + p.Employer)) + "   |   Оклад " + StaffPay30.Text(rate) + " млн ₽/год." + (MovePremium(p)>0?" Включена надбавка за переезд "+MovePremium(p)+"%.":"")+" Компенсация " + OutsideFee(p) + " млн ₽." + (CanApproach(p) ? "" : (" Сейчас агент отклонил переезд. Новый контакт с " + DateOf(90 * (Day / 90 + 1)) + "."));
		}

		internal string HireOutside(StaffCandidate p, decimal salary)
		{
			if(p==null || p.Origin==null)return "Специалист недоступен.";
			return Hire232(Local232(),p,null,salary,Fee23(p,null),true).Text;
		}

		internal void FillGaps()
		{
			foreach (int t in Playing16.Where((int num5) => !Nhl82.Is(num5) && (!Managed(num5) || Assisted(num5))))
			{
                if(Active65 && Lower7(t)){
                    var pool=FillReserve15(t,DomesticPool15(t),true);
                    if(Shortage15(pool)=="")FillReserve15(t,pool,false);
                    continue;
                }
				string[] farmRoles = FarmRoles;
				foreach (string pos in farmRoles)
				{
					int num2 = RoleSlots(pos);
					List<Player> players = Players;
					Func<Player, bool> predicate = (Player p) => p.Team == t && p.Position == pos && !p.Retired;
					int num3 = num2 - players.Count(predicate);
					if (num3 < 1)
					{
						continue;
					}
					Player[] array = (from p in Farm
						where p.Team == t && p.Position == pos && p.WaiverUntil == 0 && p.ReturnDay <= Day
						orderby (Estimate9(t,p)+(p.AgeIn(SeasonYear)<=21 ? 3 : 0)) descending
						select p).ToArray();
					foreach (Player player in array)
					{
						Recall(player,automatic:true);
						if (!player.InSystem && --num3 == 0)
						{
							break;
						}
					}
				}
			}
		}

		internal Player FindPro(string id)
		{
			return Players.Find((Player x) => x.Id == id) ?? Farm.Find((Player x) => x.Id == id) ?? Independent41.Find(x => x.Id == id) ?? Reserve82.Find(x => x.Id == id);
		}

		internal int FarmPayroll(int team)
		{
			return Farm.Where((Player p) => p.Team == team && !p.JuniorRights).Sum((Player p) => CapCharge(p));
		}

		private static int RoleSlots(string pos)
		{
			if (!(pos == "Вратарь"))
			{
				if (!(pos == "Защитник"))
				{
					return 12;
				}
				return 6;
			}
			return 2;
		}

		internal static Player FromVhl(string[] row,bool opening341=false)
		{
			int team = int.Parse(row[4]);
			int num = int.Parse(row[3]);
			int num2 = int.Parse(row[7]);
			Affiliate affiliate = Affiliate.All.Single((Affiliate x) => x.Id == team);
			bool g = row[2] == "Вратарь";
			bool d = row[2] == "Защитник";
			double num3 = LeagueData.Number(row[8]);
			if(opening341)
            {
                var real=new Player { Id=row[0],Name=row[1],Position=row[2],Team=affiliate.Parent,
                    AffiliateId=team,BirthYear=num };
                if(!OpeningSkills341.TryApply(real,"VHL",real.Id)) throw new InvalidDataException("Профиль ВХЛ "+real.Id);
                return real;
            }
			double num4 = (g ? 91.0 : (d ? 0.25 : 0.45));
			double num5 = (g ? (((num3 > 0.0) ? ((num3 - num4) * (double)num2 / ((double)num2 + 22.0)) : 0.0) * 1.6) : ((num3 - num4 * (double)num2) / (double)(num2 + 24) * (double)(d ? 16 : 13)));
			double readiness = 64.0 + Math.Min(6.0, (double)num2 / (g ? 5.0 : 9.0)) + (double)Math.Min(2, Math.Max(-2, 2005 - num)) + num5;
			string id = row[0];
			int[] array = (from i in Enumerable.Range(0, 6)
				select (int)Math.Round(Measurements.Bound(readiness + (double)(((d && i == 4) || (g && i == 1)) ? 3 : ((g && i == 2) ? (-6) : 0)), 48.0, 83.0))).ToArray();
			int num6 = People.Rating(row[2], array);
			Player player = new Player();
			player.Id = id;
			player.Name = row[1];
			player.Position = row[2];
			player.Team = affiliate.Parent;
			player.AffiliateId = team;
			player.BirthYear = num;
			player.HeightCm = int.Parse(row[5]);
			player.BaseWeightKg = int.Parse(row[6]);
			player.Attributes = array;
			player.Overall = num6;
			player.Ceiling = Math.Min(94, num6 + Math.Max(2, 8 + num - 2004));
			player.Source = affiliate.Name + " · ВХЛ, 2025/26 · " + num2 + " игр" + ((num2 <= 0) ? "" : (g ? (" · ОБ " + num3 + "%") : (" · " + num3 + " очк."))) + ". Права клуба и контракт смоделированы.";
			return player;
		}

		private void AddReserve(Player p, int affiliate)
		{
			p.AffiliateId = affiliate;
			p.AssignedDay = Day;
			p.TwoWay = (p.JuniorRights = true);
			p.Wage = 3;
			p.Years = 2;
			p.ClubEntryDay = Day;
			p.InjuryRisk = Health.Risk(p.Id);
			if(p.Profile31==null) p.FaceoffRating = p.Attributes[3];
			p.Familiarity = Enumerable.Repeat(42.0, 4).ToArray();
			p.StartingMarketWage = 3;
			p.StartingMarketRating = p.Overall;
			if(p.Profile31==null) PlayerModel.Prospect(p);
			p.PrepareDevelopment();
			p.PreparePhysique();
            if (ProfileSchema31==3) p.Initialize31(Day);
            (p.Team < 0 ? Independent41 : Farm).Add(p);
        }

        internal void InitFarm()
		{
			RestoreStaff040();
			if (FarmVersion > 0)
			{
				InitVhl41(false);
				return;
			}
			FarmVersion = 1;
			VhlStartDay = Day;
			if (SeasonYear == 2026)
			{
				PreviousRanks = new int[22]
				{
					12, 4, 2, 3, 9, 1, 20, 5, 0, 18,
					10, 17, 14, 19, 13, 15, 7, 8, 21, 6,
					11, 16
				};
			}
			else if (PreviousRanks == null)
			{
				PreviousRanks = (from x in Standings(SeasonYear - 1)
					select x.Club).ToArray();
			}
			foreach (Player item in Players.Where((Player p) => p.Team >= 0))
			{
				item.TwoWay = item.Id.StartsWith("rookie-") || (item.AgeIn(SeasonYear) <= 23 && item.Wage <= 18);
			}
			InitVhl41(true);
			foreach (int item2 in Playing16.Where((int t) => !Nhl82.Is(t) && !Affiliate.All.Any((Affiliate a) => a.Parent == t)))
			{
				AddClass(item2, true);
			}
		}

		internal int ReserveClub(int t)
		{
			Affiliate affiliate = (from x in Farms7()
				where x.Parent == t
				orderby Farm.Count((Player p) => p.AffiliateId == x.Id)
				select x).FirstOrDefault();
			if (affiliate != null)
			{
				return affiliate.Id;
			}
			return -1;
		}

		private void AddClass(int team, bool initial = false)
		{
			// Preserve the opening reserves for clubs without a farm. A real MHL
			// system supplies all subsequent domestic rights through AcademyYear41.
			if (Nhl82.Is(team) || (!initial && (JuniorData41.Clubs.Values.Any(x => int.Parse(x[2]) == team) ||
				Youth41.Any(p => p.Team == team && !p.Retired)))) return;
			string[] array = new string[24]
			{
				"Андрей", "Матвей", "Даниил", "Роман", "Арсений", "Глеб", "Александр", "Игорь", "Иван", "Тимур",
				"Артём", "Денис", "Олег", "Павел", "Ярослав", "Пётр", "Никита", "Илья", "Алексей", "Максим",
				"Кирилл", "Михаил", "Семён", "Фёдор"
			};
			string[] array2 = new string[52]
			{
				"Ветров", "Заречный", "Берестов", "Волнин", "Рудин", "Озеров", "Малков", "Туманов", "Рощин", "Сапрыкин",
				"Холодов", "Овсянников", "Ястребов", "Киселёв", "Толмачёв", "Савельев", "Ильин", "Дорофеев", "Полозов", "Кириллов",
				"Гаврилов", "Котов", "Панов", "Богатов", "Климов", "Носков", "Жуков", "Высоцкий", "Акимов", "Дёмин",
				"Журавлёв", "Мирный", "Васильев", "Сазонов", "Снегирёв", "Алмазов", "Любимов", "Фролов", "Скворцов", "Медведев",
				"Скобелев", "Седов", "Игнатов", "Серов", "Корнеев", "Бирюков", "Кротов", "Грачёв", "Горелов", "Киреев",
				"Тимофеев", "Михеев"
			};
			Random rng = new Random(BargainingSeed + SeasonYear * 631 + team * 883);
			// StartWorld73 may sign some of the first seven to fill actual
			// opening vacancies. Draw extra rights only after those seven, so
			// the IDs, roles, names and profiles in the opening team stay fixed.
			bool openingVhl = initial && World73 && Lower7(team);
			for (int pass = 0; pass < (openingVhl ? 6 : 3); pass++)
			{
				int i = pass % 3;
				string pos = FarmRoles[i];
				int target = (initial ? new[] {2,2,3} : new[] {2,3,5})[i];
				if (pass >= 3)
					target = i + 1 + Math.Max(0, RoleSlots(pos) - Players.Count(x => x.Team == team && x.Position == pos));
				int num = Farm.Count(p => p.Team == team && p.Position == pos && !p.Retired && p.JuniorRights &&
					!p.Signed && p.AgeIn(SeasonYear) >= 18 && p.AgeIn(SeasonYear) <= 21);
				int num2 = Math.Max(0, target - num);
				int offset = pass >= 3 ? num : 0;
				for (int num3 = offset; num3 < offset + num2; num3++)
				{
					string id = "academy-" + SeasonYear + "-" + team + "-" + i + "-" + num3;
					if (FindPro(id) != null || Youth41.Any(x => x.Id == id) || Draft84?.Find(id) != null) continue;
					int num4 = 0;
					string name;
					do
					{
						name = array[rng.Next(array.Length)] + " " + array2[rng.Next(array2.Length)];
					}
					while (++num4 < 60 && (Farm.Any((Player x) => x.Name == name) || Players.Any((Player x) => x.Name == name)));
					int level = rng.Next(63, 73);
					// Later fallback classes cannot supply ready-made senior depth every summer.
					if(!initial && level<72)level-=4;
					int[] array3 = (from k in Enumerable.Range(0, 6)
						select level + rng.Next(-5, 6)).ToArray();
					Player player = new Player();
					player.Id = id;
					player.Team = team;
					player.Position = pos;
					player.Name = name;
					player.Attributes = array3;
					player.Overall = People.Rating(pos, array3);
					player.BirthYear = SeasonYear - rng.Next(18, 21);
					player.Ceiling = Math.Min(95, level + rng.Next(8, 24));
					if(!initial && level<68)player.Ceiling-=4;
					player.Source = (initial ? "Стартовый резерв" : "Школа без команды МХЛ") + " · игровой выпуск " + SeasonYear + ".";
					player.Birth9(true);
					Player p = player;
					GeneratedSkills342.Create(p,Day,level,new Random(unchecked(BargainingSeed+SeasonYear*937+team*53+i*233+num3)));
                    p.Learn9(BargainingSeed);
                    if(!initial)p.Body9(SeasonYear);
                    AddReserve(p, ReserveClub(team));
					if (!initial) Route5(p,"выпуск школы",team,team,"Школа · "+History5.Club(team),History5.Farm(p.AffiliateId,team),null,History5.V,Managed(team)?"штаб":"ИИ");
				}
			}
		}

		internal bool FarmSlot(int team, int affiliate)
		{
			Affiliate affiliate2 = Farms7().FirstOrDefault((Affiliate x) => x.Id == affiliate && x.Parent == team);
			if (affiliate2 != null)
			{
				return Farm.Count((Player x) => x.AffiliateId == affiliate && !x.JuniorRights) < affiliate2.Limit;
			}
			return false;
		}

		private void FarmNote(int team, string message)
		{
			Log(Hockey.Clubs[team] + " · " + message);
			MailTo(team, "Службы клуба", "КХЛ и резерв", message, Day);
		}

		private void StartWaiver(Player p)
		{
			p.ShortUntil = 0;
			p.WaiverUntil = Day + 2;
			p.Claims.Clear();
			WaiversFiled++;
			p.WaiverRanks = ((Date < new DateTime(SeasonYear, 11, 15) && PreviousRanks != null) ? PreviousRanks.ToArray() : (from x in Standings()
				select x.Club).ToArray());
			string text = p.Name + " · список отказов до " + DateOf(p.WaiverUntil) + ". Зарплата " + VisibleWage41(p) + " млн ₽. Заявки в разделе «ВХЛ и резерв».";
			Log(text);
			ForManagers(()=>{if(!Nhl82.Is(Club) && !Lower7(Club))Receive("Лига","Список отказов",p.Name+" · до "+DateOf(p.WaiverUntil)+" · "+VisibleWage41(p),Day);});
		}

		internal bool RehabLoan(Player p)
		{
			if (p == null || p.CanGoDirect || p.ReturnDay <= 0 || Day < p.ReturnDay || p.RehabFor == p.ReturnDay)
			{
				return false;
			}
			if (p.ReturnDay == Day || p.RehabDays > 0)
			{
				return Injuries.Any((Injury i) => i.PlayerId == p.Id && i.ReturnDay == p.ReturnDay);
			}
			return false;
		}

		internal string SendDown(Player p, int affiliate, bool shortLoan = false)
		{
			if (p == null || !Players.Contains(p) || p.Team < 0 || p.Retired || p.ReturnDay > Day)
			{
				return "Игрок недоступен для перевода.";
			}
			if (Nhl82.Is(p.Team) || Lower7(p.Team) || p.WaiverUntil>0)
                return "Только клуб КХЛ направляет игрока в фарм. Проверьте владельца договора.";
            if(p.ListedUntil42>Day && !shortLoan && !p.CanGoDirect)return "Прежде снимите объявление с рынка.";
            if (!FarmSlot(p.Team, affiliate))
			{
				return "Нет места у партнёра ВХЛ.";
			}
			if (!p.CanGoDirect && !OpenWaiverDate)
			{
				return "Период списка отказов завершён 23 января.";
			}
			if(World73 && Keeper42(p) && Players.Count(q=>q!=p && q.Team==p.Team && !q.Relief && !q.Retired &&
                Keeper42(q) && q.ReturnDay<=Day && q.WaiverUntil==0 && !Reserved85(q.Id))<2)
                return "Для заявки оставьте двух доступных вратарей.";
			if(World73 && Keeper42(p) && !Managed(p.Team) && (!p.CanGoDirect ||
                Managed(Registry7.VSlot(affiliate)) || !HostCovered18(p,Registry7.VSlot(affiliate),Day+1)) &&
                ReleaseKeeper18(p.Team,new[]{p},Array.Empty<Player>()) is string gap18)return gap18;
            if (Players.Count((Player q) => q.Team == p.Team && q.Position == p.Position && q.ReturnDay <= Day) <= 1)
			{
				return "Нельзя отправить последнего здорового игрока позиции.";
			}
			if (p.Relief)
			{
				return "Экстренно вызванный игрок вернётся в резерв после восстановления вратаря.";
			}
			if (MatchesOn(Day).Any(g => g.Period < 3 && g.Squad.Any(s => s.Id == p.Id)))
			{
				return "Сначала завершите матч.";
			}
			if (shortLoan && !RehabLoan(p))
			{
				return "На 21 день без отказов можно направить игрока после снятия с травмы.";
			}
			if (!p.CanGoDirect && shortLoan && Date.AddDays(21.0) > new DateTime(SeasonYear + 1, 1, 23))
			{
				return "До 23 января осталось меньше 21 дня. Выберите список отказов.";
			}
			var reason=Issue41(p.Team,p,p,sendDown:true,rehab:shortLoan);
			if(reason!=null)return reason;
			if(World73 && Registration73(Registry7.VSlot(affiliate),p,loan:true) is string limit24)return limit24;
			var sent=Begin41("фарм",p,p.Team,automatic:!Managed(p.Team));
			EndPlayerCommitments(p,toFarm:true);
			p.AssignedDay = Day;
			p.AffiliateId = affiliate;
			p.ShortUntil = 0;
			if (NextStartingGoalie == p.Id)
			{
				NextStartingGoalie = null;
			}
			Players.Remove(p);
			Farm.Add(p);
			FarmSends++;
			if(World73)MailTo(Registry7.VSlot(affiliate),"Командирование",p.Name,Hockey.Clubs[p.Team]+" сохраняет договор и платит оклад. "+(p.CanGoDirect || shortLoan?"Доступен со следующего дня.":"Сначала проходит список отказов."),Day,p.Id);
			Talks.RemoveAll((Talk x) => x.PlayerId == p.Id);
			SwapTalks.RemoveAll((Talk x) => x.PlayerId.Split('/').Contains(p.Id));
			if (!p.CanGoDirect && !shortLoan)
			{
				StartWaiver(p);
			}
			else
			{
				if (!p.CanGoDirect)
				{
					p.ShortUntil = Day + 21;
					p.RehabFor = p.ReturnDay;
				}
				FarmNote(p.Team, p.Name + " → " + Affiliate.NameOf(affiliate) + ((p.ShortUntil > 0) ? (" до " + DateOf(p.ShortUntil)) : ""));
			}
			Finish41(sent,p);
			return p.Name + ((p.WaiverUntil > 0) ? " выставлен на 48 часов." : (" переведён в " + Affiliate.NameOf(affiliate) + "."));
		}

		internal bool MayClaim(Player p, int team)
		{
			if (p != null && Farm.Contains(p) && p.WaiverUntil > 0 && p.Team != team && !Nhl82.Is(team) && !Lower7(team) && CanRegister(team, p) && Payroll(team) + TradeCharge41(team,p) <= Cap73(team))
			{
				return !Cooling41(p) && Issue41(team,p)==null && Issue41(p.Team,null,p)==null;
			}
			return false;
		}

		internal string Claim(Player p)
		{
			if (p==null || Day >= p.WaiverUntil || !p.Claims.Contains(Club) && !MayClaim(p, Club))
			{
				return "Проверьте срок, лимит легионеров, потолок и пол зарплат.";
			}
			if (p.Claims.Contains(Club))
			{
				p.Claims.Remove(Club);
				return "Заявка отозвана.";
			}
			p.Claims.Add(Club);
			return "Заявка подана. Зарплата и срок сохраняются. Решение " + DateOf(p.WaiverUntil) + ".";
		}

		private void ResolveWaiver(Player p)
		{
			int old = p.Team;
			int[] source = (from num3 in p.WaiverRanks.Reverse()
				where num3 != old
				select num3).ToArray();
			foreach (int t in source.Where((int num3) => !Managed(num3)))
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player x) => x.Team == t && x.Position == p.Position && x.ReturnDay <= Day;
				int num = players.Count(predicate);
				if (FitsRoster62(t,p) && num < RoleSlots(p.Position) + 1 && p.Wage <= MarketWage(p) + 4 && MarketRating36(t,p) >= ((num < RoleSlots(p.Position)) ? 66 : 76) && Cash[t] > Reserve(t) && MayClaim(p, t))
				{
					p.Claims.Add(t);
				}
			}
			int num2 = source.Where((int num3) => p.Claims.Contains(num3) && MayClaim(p, num3)).DefaultIfEmpty(-1).First();
			foreach (int t in p.Claims.Distinct().Where(t=>t!=num2))
                MailTo(t,"Лига","Отказы · заявка не прошла",p.Name+(MayClaim(p,t)?" · выше приоритет другого клуба.":" · изменились условия регистрации."),Day,p.Id);
            p.WaiverUntil = 0;
			p.Claims.Clear();
			p.WaiverRanks = null;
			if (num2 < 0)
			{
				Route5(p,"фарм",old,old,"Список отказов",History5.Farm(p.AffiliateId,old),History5.K,History5.V,"Лига");
				FarmNote(old, p.Name + " прошёл список отказов и направлен в " + Affiliate.NameOf(p.AffiliateId) + ".");
				return;
			}
			LeaveAffiliate24(p);
			var claimDeal=Begin41("отказы",p,num2);
			WaiversWon++;
			Farm.Remove(p);
			Players.Add(p);
			p.AffiliateId = 0;
			MovePlayer(p, num2);
            Acquired36(p,num2);
			Finish41(claimDeal,p);
			p.AppearanceDays.Clear();
			p.ClubEntryDay = Day;
			p.ReviewFrom = Day;
			p.RoleReview = null;
			p.TrustOwner = (p.TrustCoach = 50);
			FarmNote(old, p.Name + " перешёл в " + Hockey.Clubs[num2] + " через отказы без компенсации.");
			if (Managed(num2))
			{
				FarmNote(num2, p.Name + " присоединился к клубу через список отказов.");
			}
		}

		internal string Recall(Player p, bool relief = false, bool automatic = false)
		{
			if (p == null || !Farm.Contains(p) || p.WaiverUntil > 0 || p.ReturnDay > Day || p.LastFarmGame == Day)
			{
				return "Игрок недоступен. Проверьте отказы, травму и дату последнего матча.";
			}
			int team = p.Team;
            if(Case20(team)?.Phase==Phase20.Paused)return "В сезоне паузы вызов недоступен.";
			if (!CanRegister(team, p))
			{
				return "В основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			if(World73 && (!RecallReady18(p,Day) || relief && !Keeper42(p)))return "Вызов сегодня недоступен. Проверьте права, возраст и участие в матче.";
            if(World73 && !RecallSafe15(p))return "Игрок нужен клубу ВХЛ для заявки.";
            if(World73 && !Managed(team) && p.JuniorRights && !relief)
            {
                bool minimum=OnDate18(team,Roster18(team).Where(x=>!x.Relief),Day+1)
                    .Count(x=>x.Position==p.Position)<MinimumSide15(p.Position);
                bool lowerPair=Keeper42(p) && LowerSoon18(team) && LowerKeeper18(team,p);
                if(!Vacancy20(team,p,p.Wage,p.Years) && !RosterRoom18(team,p,p.Wage,p.Years,minimum || lowerPair))
                    return "Новый договор не покрыт к сроку выплаты.";
            }
            if(World73 && p.JuniorRights && !relief && !RegistrationWindow42(team,Date))return "Окно первого договора закрыто. Доступна только разрешённая экстренная подмена.";
            if(World73 && !Lower7(team) && !relief && p.AgeIn(SeasonYear)>21 &&
                Roster18(team).Count(q=>q.ReturnDay<=Day && q.AgeIn(SeasonYear)>21 && !q.Relief)>=25)
                return "В основном списке уже 25 старших игроков.";
			if(!ClearYouth9(p))return "Права переданы или идут переговоры.";
			if(!relief && p.JuniorRights && !Vacancy20(team,p,p.Wage,p.Years) && YouthMoney9(team,TutorPay9(p,p.Wage,p.Years))!=null)return "Не покрыта выплата тренерам.";
			string issue=relief ? null : Issue41(team,p,p,p.JuniorRights ? p.Wage : 0,p.Years,automated:automatic);
			if(issue!=null)return issue;
			LeaveAffiliate24(p);
			bool firstDeal = p.JuniorRights && !relief && !automatic;
			var call=Begin41(relief ? "подмена" : "вызов",p,team,automatic:automatic || relief || !Managed(team));
			string text = Affiliate.NameOf(p.AffiliateId);
            if(World73 && p.AffiliateId>0 && !p.JuniorRights)
                call.Public5.Conditions="Регистрация отзыва из "+text+
                    (Players.Any(x=>x.Team==team && x.Position==p.Position && x.ReturnDay>Day)?" · ЦИБ уведомлён о замене травмированного":"");
			Farm.Remove(p);
			Players.Add(p);
			p.ShortUntil = (p.AffiliateId = 0);
			if (p.JuniorRights)
			{
				if (!relief)
				{
					PayTutors9(team,p,p.Wage,p.Years);
					p.Signed = true;
					p.JuniorRights = false;
					p.ContractStartSeason = (Date.Month==6||Date.Month==7)?SeasonYear+1:SeasonYear; StartContract41(p);
				}
				else
				{
					p.Relief = true;
				}
				p.ClubEntryDay = Day;
				p.Role = Hockey.Roles[0];
				p.ReviewFrom = -1;
			}
			AssignJersey(p, team);
			FarmCalls++;
			Finish41(call,p,hire:firstDeal);
			if (p.Opening == null || p.Opening.Year != SeasonYear)
			{
				CaptureOpening(p, "Вызов из резерва");
			}
			FarmNote(team, (relief ? "Экстренный вызов · " : "Вызов · ") + p.Name + " из " + text + ".");
			return p.Name + " вызван в основную команду.";
		}

		internal void CoverGoal(int team)
		{
			if (Players.Any((Player p) => p.Team == team && !p.Retired && p.Position == "Вратарь" && p.ReturnDay <= Day))
			{
				return;
			}
			Player player = (from p in Farm
				where p.Team == team && p.Position == "Вратарь" && !p.Retired && p.ReturnDay <= Day && p.WaiverUntil == 0 && p.LastFarmGame != Day && CanRegister(team, p) && (!World73 || RecallSafe15(p))
				orderby (double)Estimate9(team,p) * p.Efficiency() descending
				select p).FirstOrDefault();
			if (player != null)
			{
				Recall(player, true);
				if (Players.Contains(player))
				{
					EmergencyCalls++;
				}
			}
		}

		private void FarmMorning()
		{
			Player[] array = Players.Where((Player x) => x.Relief).ToArray();
			foreach (Player p in array)
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player q) => q != p && q.Team == p.Team && q.Position == "Вратарь" && q.ReturnDay <= Day && !q.Retired;
				if (World73 ? !HoldCover18(p) : players.Any(predicate))
				{
					Players.Remove(p);
					Farm.Add(p);
					p.Relief = false;
					p.AffiliateId = ReserveClub(p.Team);
					p.AssignedDay = Day;
					if (NextStartingGoalie == p.Id)
					{
						NextStartingGoalie = null;
					}
					Route5(p,"возврат после подмены",p.Team,p.Team,History5.Club(p.Team),History5.Farm(p.AffiliateId,p.Team),History5.K,History5.V,Managed(p.Team)?"штаб":"ИИ");
					FarmNote(p.Team, p.Name + " завершил экстренную подмену.");
				}
			}
			Player[] array2 = Farm.Where((Player x) => x.ShortUntil > 0 && x.ShortUntil <= Day).ToArray();
			foreach (Player p2 in array2)
			{
				StartWaiver(p2);
				Route5(p2,"список отказов",p2.Team,p2.Team,History5.Farm(p2.AffiliateId,p2.Team),"Список отказов",History5.V,History5.K,"Лига");
			}
			Player[] array3 = Farm.Where((Player x) => x.WaiverUntil > 0 && x.WaiverUntil <= Day).ToArray();
			foreach (Player p3 in array3)
			{
				ResolveWaiver(p3);
			}
			if ((Day - August(SeasonYear)) % 14 != 8)
			{
				return;
			}
			foreach (int t in Playing16.Where((int num6) => !Nhl82.Is(num6) && !Managed(num6)))
			{
				string[] farmRoles = FarmRoles;
				foreach (string pos in farmRoles)
				{
					int num5 = RoleSlots(pos);
					List<Player> players2 = Players;
					Func<Player, bool> predicate2 = (Player player3) => player3.Team == t && player3.Position == pos && player3.ReturnDay <= Day;
					Player[] array4 = (from player3 in players2.Where(predicate2)
						orderby Estimate9(t,player3) descending
						select player3).ToArray();
					Player player = (from player3 in Farm
						where player3.Team == t && player3.Position == pos && player3.ReturnDay <= Day && player3.WaiverUntil == 0 && Day - player3.AssignedDay >= 7
						orderby Candidate33(player3) + .012 * CoachDevelopment(t,player3) descending, player3.Id
						select player3).FirstOrDefault();
					string reason;
					if ((!WindowG41(Date) || array4.Length<num5-1) && player!=null && array4.Length<=num5 && (array4.Length>0 || pos!="Вратарь") &&
						PreferCall33(player,array4,SeasonYear,out reason))
					{
						Recall(player);
					}
					var prospect=DevelopmentLoan418(array4,num5,ReserveClub(t));
					if(prospect!=null && FarmSlot(t,ReserveClub(t)))
					{
						SendDown(prospect,ReserveClub(t));
						continue;
					}
					if (array4.Length > num5 + 1 && OpenWaiverDate)
					{
						Player player2 = array4.Skip(num5).Where(x=>x.CanGoDirect && x.AgeIn(SeasonYear)<=23 &&
							x.RehabDays==0 && x.Progress33?.Rust>=6).OrderByDescending(x=>x.Progress33.Rust).FirstOrDefault() ?? array4.Last();
						if (player2.RehabDays==0 && Estimate9(t,player2) < 80 && Day - player2.ClubEntryDay > 40 && player2.AppearanceDays.Count((int x) => x >= Day - 28) < 4 && (player2.CanGoDirect || player2.Wage > MarketWage(player2) || Estimate9(t,player2) < 72))
						{
							SendDown(player2, ReserveClub(t));
						}
					}
				}
			}
		}

		internal void AfterFight(PeriodGame m)
		{
			if (m.Fights == 0)
			{
				return;
			}
			int i;
			for (i = 0; i < 2; i++)
			{
				int team = m.TeamAt(i);
				int num = m.FightSpirit[i] - m.BoxVisits.Count((PenaltyVisit v) => v.Coincidental && v.Side != i && v.TimeLoss);
				foreach (MatchPlayer sk in m.Squad.Where((MatchPlayer s) => s.Side == i && s.Played))
				{
					List<Player> players = Players;
					Predicate<Player> match = (Player x) => x.Id == sk.Id;
					Player player = players.Find(match);
					if (player != null)
					{
						double value = ((num >= 0) ? ((double)(num * player.Teamwork) / 100.0) : ((double)num * MoraleLossFactor(team)));
						player.Morale = Measurements.Bound(player.Morale + Measurements.Bound(value, -2.0, 2.0), 0.0, 100.0);
					}
				}
			}
		}

		internal string AdvisorNote(Fixture next, int stage)
		{
			int[] suggested;
			return AdvisorNote(next, stage, out suggested);
		}

		internal string AdvisorNote(Fixture next, int stage, out int[] suggested)
		{
			suggested = null;
			StaffContract hired = StaffDeals.FirstOrDefault((StaffContract x) => x.Club == Club && x.Role == 5 && x.Until > Day);
			if (hired == null)
			{
				return "Вакансия. На рынке штаба выберите финансового советника, чтобы получать ценовой ориентир.";
			}
			StaffCandidate staffCandidate = Candidates.First((StaffCandidate x) => x.Name == hired.Name);
			if (next == null)
			{
				return staffCandidate.Name + " • ждём назначения следующего матча.";
			}
			ClubAccount clubAccount = Accounts[Club];
			Arena arena = Arena.All[Club];
			List<ClubEntry> list = clubAccount.Journal.Where((ClubEntry x) => x.Capacity > 0 && x.Price > 0).Reverse().Take(8)
				.ToList();
			double num = (double)(staffCandidate.Skill - 60) / 40.0;
			double num2 = ((list.Count == 0) ? arena.Demand : list.Average((ClubEntry x) => (double)x.Crowd / (double)x.Capacity));
			double num3 = ((list.Count == 0) ? ((double)arena.Ticket) : (0.65 * (double)arena.Ticket + 0.35 * list.Average((ClubEntry x) => x.Price)));
			bool flag = Derby(Club, next.Away);
			DateTime dateTime = Fixture.Start.AddDays(next.Day);
			bool flag2 = dateTime.DayOfWeek == DayOfWeek.Saturday || dateTime.DayOfWeek == DayOfWeek.Sunday;
			double num4 = (flag ? 0.14 : 0.0) + (flag2 ? 0.04 : 0.0) + ((stage > 1) ? (0.15 + 0.035 * (double)(stage - 2)) : 0.0);
			double num5 = (Arena.All[next.Away].Demand - 0.8) * 0.21 + (clubAccount.Loyalty - 55.0) * 0.0025 + 0.014 * DrawPower(next.Away, next.Day);
			double num6 = num3 * (0.98 + 0.45 * (num2 - 0.8) + num4 + num * num5);
			Func<double, int> func = (double v) => Math.Max(200, Math.Min(10000, 50 * (int)Math.Round(v / 50.0)));
			double num7 = 0.17 - 0.12 * num + ((list.Count < 3) ? 0.05 : 0.0);
			double num8 = Math.Max(1.0, num2 * (double)Capacity(Club) * 0.11);
			double num9 = ((clubAccount.Parking <= 0) ? 0.0 : Math.Max(495.0, 450.0 * (1.0 + Math.Log(num8 / (double)clubAccount.Parking))));
			Func<double, int, int> func2 = (double value, int step) => step * (int)Math.Round(value / (double)step);
			suggested = new int[5]
			{
				func(num6),
				func2(380.0 + 165.0 * num, 10),
				func2(180.0 + 61.0 * num, 10),
				func2(3200.0 + 1580.0 * num, 50),
				(clubAccount.Parking == 0) ? clubAccount.ParkingFee : Math.Min(3000, func2(450.0 + (num9 - 450.0) * num, 50))
			};
			return staffCandidate.Name + "  •  " + staffCandidate.Skill + "/100\r\nЯ бы попробовал " + func(num6 * (1.0 - num7)) + "–" + func(num6 * (1.0 + num7)) + " ₽ за стандарт. " + (flag ? "Дерби. " : "") + (flag2 ? "Выходной. " : "") + ((stage > 1) ? "Плей-офф. " : "") + ((list.Count == 0) ? "Ориентир по рынку, истории клуба пока нет." : ("Заполнение за последние " + list.Count + " игр — " + num2.ToString("P0") + ".")) + " Фактический спрос может отличаться.\r\nДля пробы • билет " + suggested[0] + " ₽, порция " + suggested[1] + " ₽, стакан " + suggested[2] + " ₽, джерси " + suggested[3] + " ₽" + ((clubAccount.Parking > 0) ? (", парковка " + suggested[4] + " ₽") : "") + ".";
		}

		internal long MonthlyFixed(int i)
		{
            if(Active65)return Cost65(i);
			ClubAccount clubAccount = Accounts[i];
			return (AnnualWages(i) * 114 / 100 * 365 / PayrollDays86(i,PayrollYear86(i)) + AnnualStaff(i) + AnnualOperations(i)) / 12 + MonthlyUpkeep(i) + Math.Min(clubAccount.Debt, Principal7(i)) + clubAccount.Debt / 100 + Math.Max(0L, -Money(i)) * 18 / 1000;
		}

		internal long MonthlyGuaranteed(int i)
		{
            if(Active65)return Average65(i);
			return AnnualSupport(i) / 12 + PartnerMonth6(i);
		}

		internal int Reserve(int i)
		{
			double num = Math.Max(0.0, Math.Min(1.0, (double)(FinanceSkill(i) - 60) / 40.0));
			double num2 = (double)MonthlyFixed(i) / 1000000.0;
			double num3 = Math.Max(0.0, num2 - (double)MonthlyGuaranteed(i) / 1000000.0);
			return (int)Math.Ceiling(num2 * (0.12 + 0.18 * num) + num3 * (0.6 + 0.7 * num));
		}

		internal int MatchPrice(int i, int opponent, int day, int stage, int plan = -1, GateDemand demand = null)
		{
			ClubAccount b = Accounts[i];
			Arena arena = Arena.All[i];
			if (plan < 0)
			{
				plan = b.PricePlan;
			}
			if (plan <= 0 || plan > 3)
			{
				return b.Ticket;
			}
			double num = Math.Max(0.0, Math.Min(1.0, (double)(FinanceSkill(i) - 55) / 40.0));
			ClubEntry[] array = b.Journal.Where((ClubEntry e) => e.Capacity > 0).Reverse().Take(6)
				.ToArray();
			double num2 = ((array.Length > 0) ? array.Average((ClubEntry e) => (double)e.Crowd / (double)e.Capacity) : arena.Demand);
			double num3 = 0.35 * (num2 - 0.8);
			DayOfWeek dayOfWeek = Fixture.Start.AddDays(day).DayOfWeek;
			double num4 = (Derby(i, opponent) ? 0.1 : 0.0) + ((dayOfWeek == DayOfWeek.Saturday || dayOfWeek == DayOfWeek.Sunday) ? 0.05 : 0.0) + ((stage > 1) ? (0.13 + 0.035 * (double)(stage - 2)) : 0.0) + 0.32 * (Arena.All[opponent].Demand - 0.83);
			BoxOffice boxOffice = b.Orders.Find((BoxOffice o) => o.Day == day && o.Opponent == opponent);
			if (boxOffice != null && boxOffice.Fraction > 0.0)
			{
				int num5 = ((b.PassYear == SeasonYear) ? b.PassCount : 0);
				double val = (double)boxOffice.Seats.Sum() / (boxOffice.Fraction * (double)Math.Max(1, Capacity(i) - num5));
				num3 += 0.32 * (Math.Min(1.2, val) - 0.77);
			}
			Func<double, int> func = (double ratio) => Math.Max(200, Math.Min(10000, 25 * (int)Math.Round((double)b.Ticket * Math.Max(0.75, Math.Min(1.5, ratio)) / 25.0)));
			int num6 = func(0.89 + num4 + num * num3);
			int num7 = func(1.0 + num4 + num * num3);
			if (plan == 2)
			{
				return num7;
			}
			demand = demand ?? DemandFor(i, opponent, day);
			ClubEntry[] source = (from v in new int[9]
				{
					b.Ticket,
					num6,
					num7,
					func(0.8),
					func(0.95),
					func(1.1),
					func(1.25),
					func(1.4),
					func(1.5)
				}.Distinct()
				select Gate(i, opponent, day, stage, false, null, 1.0, null, 1.0, v, demand)).ToArray();
			if (plan == 1)
			{
				return (from g in source
					orderby g.Crowd descending, g.Net descending, g.Price
					select g).First().Price;
			}
			return source.OrderByDescending((ClubEntry g) => g.Net - (g.Detail6?.GoodsCost ?? 0L)).First().Price;
		}

		internal void ReviewSupport(int team)
		{
            if(Active65){PlanYear65(team);return;}
			ClubAccount clubAccount = Accounts[team];
			ClubProfile clubProfile = ProfileFor(team);
			ClubEntry[] source = clubAccount.Journal.Where((ClubEntry e) => e.Day >= August(SeasonYear - 1) && e.Day < Day).ToArray();
			if (source.Count((ClubEntry e) => e.Salary > 0) >= 10)
			{
				long num = (long)(clubProfile.Owner + clubProfile.Public) * 1000000L;
				long num2 = source.Sum((ClubEntry e) => e.Net + e.Investment - e.DebtFlow - e.Other + e.Interest);
				long num3 = Money(team) - clubAccount.Debt;
				long num4 = MonthlyFixed(team) * 2;
				long num5 = -num2 * 65 / 100 + (num4 - num3) * 20 / 100;
				long num6 = num * 25 / 100;
				clubAccount.SupportAdjustment = Math.Max(-num6, Math.Min(num6, clubAccount.SupportAdjustment + num5));
				MailTo(team, "Правление", "Финансирование на новый сезон", "Операционный результат до процентов " + ((double)num2 / 1000000.0).ToString("N1") + " млн ₽. Новая поддержка " + ((double)AnnualSupport(team) / 1000000.0).ToString("N1") + " млн ₽ в год. Учтены запас средств и задолженность. Стройки и разовые сделки не возмещаются.", Day);
			}
		}

		internal int SelectSponsor(int team)
		{
			ClubAccount clubAccount = Accounts[team];
			ClubEntry[] array = clubAccount.Journal.Where((ClubEntry e) => e.Capacity > 0).Reverse().Take(15)
				.ToArray();
			int seats = (int)((array.Length > 0) ? array.Average((ClubEntry x) => x.Crowd) : ((double)Capacity(team) * Arena.All[team].Demand));
			double win = 0.5 + (11.5 - (double)ProfileFor(team).Target) * 0.012;
			double risk = ((Cash[team] < Reserve(team) * 2) ? 0.32 : 0.08);
			double weight = (double)(FinanceSkill(team) - 55) / 45.0;
			return (from k in Enumerable.Range(0, 3)
				orderby (double)PartnerBase(team, k) + 34.0 * (1.0 - risk) * ((k == 1) ? ((double)PartnerAdd(team, k, seats, false)) : (win * (double)PartnerAdd(team, k, seats, true))) + (1.0 - weight) * 1000000.0 * (double)(Health.Risk("sponsor/" + SeasonYear + "/" + team + "/" + k) - 50) * 0.5 descending
				select k).First();
		}

		internal bool RetainStarter(Player p)
		{
			if (p.Team < 0 || (Managed(p.Team) && !Assisted(p.Team)) || Payroll(p.Team) > Cap73(p.Team))
			{
				return false;
			}
			int num = ((p.Position == "Вратарь") ? 3 : ((p.Position == "Защитник") ? 6 : 12));
			if (Players.Count((Player x) => x.Team == p.Team && x.Position == p.Position && !x.Retired) > num)
			{
				return false;
			}
			p.Years = 1;
			p.ContractStartSeason = SeasonYear;
			Log(Hockey.Clubs[p.Team] + " продлевает контракт на год · " + p.Name + " · резерв на позиции.");
			return true;
		}

		internal void ReviewPayroll()
		{
			foreach (int t in Playing16.Where(x => !Nhl82.Is(x) && (!Managed(x) || Assisted(x))))
				if (Limits41(t).Floor < Floor7(t)*Million41) SeekFloor41(t);
		}

		internal void ReviewBench()
		{
			BoardReview62();
		}

		public bool IsForeign(Player p)
		{
			return ForeignQuota.Counts(p, SeasonYear);
		}

		internal bool CanRegister(int club, Player p, Player leaving = null)
		{
			return !Suspended16(club) && Domestic82(club,p) && Quota85(club,p,leaving);
        }

        bool Quota85(int club,Player p,Player leaving=null)
        {
            if(World73 && Lower7(club))return Registration73(club,p,leaving)==null;
            if (p.Position == "Вратарь" && CountsAt64(club,p))
			{
				return !Players.Any((Player x) => x != leaving && x != p && x.Team == club && !x.Retired && x.Position == "Вратарь" && CountsAt64(club,x));
			}
			return true;
		}

		internal IEnumerable<Player> ClubForeign()
		{
			var roster = World73 && Lower7(Club)
                ? LowerRoster7(Registry7.VId(Club)).Where(p=>!p.JuniorRights && p.WaiverUntil==0)
                : Players.Where(p=>p.Team==Club && !p.Retired);
            return from g in roster.Where(p=>CountsAt64(Club,p)).GroupBy(ForeignQuota.Key)
				select (from p in g
					orderby p.ReturnDay > Day, p.Id != g.Key
					select p).First();
		}

		internal MatchSelection ClubSelection()
		{
			return SelectSquad(Club, Style, (NextStartingGoalie == null) ? null : Players.FirstOrDefault((Player p) => p.Id == NextStartingGoalie));
		}

		private Player[] WithinLimit(int team, Player[] ranked, int places, int limit)
		{
			int used = 0;
			return ranked.Where((Player p) => !CountsAt64(team,p) || ++used <= limit).Take(places).ToArray();
		}

		internal MatchSelection SelectSquad(int team, int style, Player starter)
            => SelectPool15(team,style,starter,null);

        private MatchSelection SelectPool15(int team,int style,Player starter,IEnumerable<Player> recalls)
		{
            if(team!=Club && Managed(team))
            {
                MatchSelection selected=null;
                AsManager(team,()=>selected=SelectPool15(team,style,starter,recalls));
                return selected;
            }
			Player[] pool = World73 && Lower7(team)
                ? LowerPool15(team)
                : ForeignQuota.Unique((recalls==null?Players:Players.Concat(recalls)).Where(p => p.Team == team && !p.Retired &&
                    p.ReturnDay <= Day && (Nhl82.Is(team) ? p.WaiverUntil==0 : KhlAge9(team,p) && (!World73 || !p.InSystem && Available15(p))))).ToArray();
			Func<string, Player[]> func = (string pos) => ProjectUnit(team, pos, style, int.MaxValue, pool.Where((Player p) => p.Position == pos));
			bool flag = QuotaApplies64(team);
			Player[] array = (from p in func("Вратарь")
				orderby p == starter descending
				select p).ToArray();
			Player[] array2 = (flag ? WithinLimit(team, array, 2, KeeperLimit64(team)) : array.Take(2).ToArray());
			Player[] forwards = func("Нападающий");
			Player[] defence = func("Защитник");
			MatchSelection matchSelection = new MatchSelection();
			matchSelection.Forwards = forwards.Take(12).ToArray();
			matchSelection.Defenders = defence.Take(6).ToArray();
			matchSelection.Keepers = array2;
			MatchSelection matchSelection2 = matchSelection;
			if (!flag || matchSelection2.All.Count(p=>CountsAt64(team,p)) <= 5)
			{
				return Dress9(team,PlannedSquad41(team,matchSelection2,style),forwards,defence);
			}
			int num = 5 - array2.Count(p=>CountsAt64(team,p));
			int num2 = -1;
			int num3 = int.MaxValue;
            int bestGap=int.MaxValue;
			for (int num4 = 0; num4 <= num; num4++)
			{
				Player[] array3 = WithinLimit(team, forwards, 12, num4);
				Player[] array4 = WithinLimit(team, defence, 6, num - num4);
				int num5 = array3.Length + array4.Length;
				int num6 = array3.Select((Player p, int i) => Array.IndexOf(forwards, p) - i).Sum() + array4.Select((Player p, int i) => Array.IndexOf(defence, p) - i).Sum();
                int gap=World73 && !Nhl82.Is(team)?Math.Max(0,MinimumSide15("Защитник")-array4.Length)+
                    Math.Max(0,MinimumSide15("Нападающий")-array3.Length):0;
				if (gap<bestGap || gap==bestGap && (num5 > num2 || (num5 == num2 && num6 < num3)))
				{
                    bestGap=gap;
					num2 = num5;
					num3 = num6;
					matchSelection2.Forwards = array3;
					matchSelection2.Defenders = array4;
				}
			}
			if (array2.Length == 2 && CountsAt64(team,array2[1]) && num2 < 18)
			{
				Player player = array.Skip(1).FirstOrDefault((Player p) => !CountsAt64(team,p));
				if (player != null)
				{
					Player[] array5 = WithinLimit(team, forwards, 12, matchSelection2.Forwards.Count(p=>CountsAt64(team,p)) + 1);
					Player[] array6 = WithinLimit(team, defence, 6, matchSelection2.Defenders.Count(p=>CountsAt64(team,p)) + 1);
					if (array5.Length > matchSelection2.Forwards.Length || array6.Length > matchSelection2.Defenders.Length)
					{
						if (array5.Length > matchSelection2.Forwards.Length)
						{
							matchSelection2.Forwards = array5;
						}
						else
						{
							matchSelection2.Defenders = array6;
						}
						matchSelection2.Keepers[1] = player;
					}
				}
			}
			return Dress9(team,PlannedSquad41(team,matchSelection2,style),forwards,defence);
		}

		private static int Priority(Player p)
		{
			string[] value;
			if (!AgentData.Rows.TryGetValue(p.Id, out value))
			{
				return 3;
			}
			return int.Parse(value[12]);
		}

		public static string PlayerPriority(Player p)
		{
			return (new string[4] { "доход по контракту", "регулярное игровое время", "борьба за Кубок", "баланс условий" })[Priority(p)];
		}

		private OfferEvaluation EvaluateOffer(Player p, AgentOffer o)
		{
			int team = o.Club;
			int style = ClubStyle(team);
			double ability = CoachScore(p, team, style);
			int num = 1 + Players.Count((Player x) => x!=p && x.Team == team && !x.Retired && !x.Relief && x.Position == p.Position && CoachScore(x, team, style) >= ability);
			double num3;
			double num4;
			if (p.Position == "Вратарь")
			{
				int num2;
				switch (num)
				{
				default:
					num2 = 4;
					break;
				case 2:
					num2 = 19;
					break;
				case 1:
					num2 = 41;
					break;
				}
				num3 = num2;
				num4 = (new int[3] { 10, 28, 43 })[o.Role];
			}
			else if (p.Position == "Защитник")
			{
				num3 = ((num <= 2) ? 23 : ((num <= 4) ? 19 : ((num <= 6) ? 15 : 6)));
				num4 = (new int[3] { 10, 18, 23 })[o.Role];
			}
			else
			{
				num3 = ((num <= 3) ? 20 : ((num <= 6) ? 17 : ((num <= 9) ? 14 : ((num <= 12) ? 10 : 4))));
				num4 = (new int[3] { 9, 16, 21 })[o.Role];
			}
			SideProfile sideProfile = Profile(team, style, null);
			double num5 = 0.4 * sideProfile.Attack + 0.35 * sideProfile.Defence + 0.25 * sideProfile.Goalie;
			int credible=CredibleRole42(p,team);
			double num6 = 0.75 * num3 + 0.25 * (o.Role<=credible ? num4 : Math.Min(num3,num4));
			int num7 = Priority(p);
			OfferEvaluation offerEvaluation = new OfferEvaluation();
			offerEvaluation.Offer = o;
			offerEvaluation.Minutes = num6;
			offerEvaluation.Strength = num5;
			int age=p.AgeIn(FinanceYear41);
			double season=(o.Rub29/1e6)/Math.Max(1,MarketWage(p));
			// Count year one in the annual salary only. Later guaranteed seasons
			// are insurance, valued less by young players expecting a raise.
			double guarantee=Math.Log(1+season*(o.Years-1));
			double stability=age>=31 ? 8 : age<=23 ? 2 : 5;
			double flexibility=age<=23 ? 3 : age<31 ? 1 : 0;
			offerEvaluation.Money=(num7==0?155:100)*season;
			offerEvaluation.Opportunity=(num7==1?3.5:1.2)*num6*(Keeper42(p)?.5:1);
			double contender=Measurements.Bound((12-ProfileFor(team).Target)/11.0,-1,1);
			offerEvaluation.Ambition=(num7==2?5:1.1)*num5+(age>=31 || num7==2?6:2)*contender
				-(Lower7(team) && Estimate9(team,p)>=81 ? 16 : 0);
			offerEvaluation.Term=stability*guarantee-flexibility*(o.Years-1)
				-Math.Min(12,Accounts[team].OverdraftDays/4.0)-Math.Max(0,num4-num3)*.55-5*Math.Max(0,o.Role-credible);
			offerEvaluation.Fit=.15*Observe41(p,team).Fit+.08*(HeadCommunication(team)-70)
				+(age<=24 ? .24*(CoachDevelopment(team,p)-72)*Math.Min(1,num6/(Keeper42(p)?30:15)) : 0);
			return offerEvaluation;
		}

		internal string AgentIssue42(Player p,AgentOffer o)
		{
			if(p==null || p.Team>=0 || p.Retired || p.InSystem || p.JuniorRights || p.Relief)
				return "Статус игрока изменился. Нового договора нет.";
			if(o.Cross85)return CanClose85(p,o.Club,0,o.Wage,o.Years,o.Role,false,Date);
            if(!CanRegister(o.Club,p))return Registration73(o.Club,p)??"Нет места для вратаря-легионера.";
			if(o.Automatic41 && o.Role>CredibleRole42(p,o.Club))return "Штаб не подтверждает обещанную роль.";
			bool cover20=o.Signing==0 && Vacancy20(o.Club,p,o.Wage,o.Years,o.Cut29);
            if(!cover20 && !Managed(o.Club) && !FitsRoster62(o.Club,p))return "Клуб уже закрыл позицию.";
			if(o.Rub29<AgentFloor29(p,o.Club,MinimumOffer41(p,o.Club,o.Years,o.Role),o.Role))return "Запрос агента изменился. Пересмотрите оклад и роль.";
			string issue=Issue41(o.Club,p,null,o.Wage,o.Years,o.Signing,automated:o.Automatic41,cut29:o.Cut29);
			if(issue!=null)return issue;
			if(!cover20 && !Managed(o.Club) && (Limits41(o.Club,p,null,o.Wage,o.Signing,true,cut29:o.Cut29).Cap>AiLimit41(o.Club)*Million41 && !DepthBid29(o,p) ||
				!Sustainable62(SnapshotFor62(o.Club),p,o.Wage,o.Years)))return "Клуб оставляет резерв на будущие договоры.";
			return null;
		}

		private List<OfferEvaluation> Ranked(Player p, IEnumerable<AgentOffer> offers, int due,
			Dictionary<int,string> issues=null)
		{
			var valid=new List<OfferEvaluation>();
			foreach(var o in offers)
			{
				void review()
				{
					string reason=AgentIssue42(p,o);
					if(reason==null)valid.Add(EvaluateOffer(p,o));
					else if(issues!=null)issues[o.Club]=reason;
				}
				if(Managed(o.Club))AsManager(o.Club,review); else review();
			}
			if(valid.Any(x=>x.Offer.Cross85))foreach(var ev in valid)CompareSalary85(p,ev);
            return valid.OrderByDescending(x=>x.Total).ThenByDescending(x=>Rubles85(x.Offer.Club,x.Offer.Wage)*10L-x.Offer.Cut29)
				.ThenBy(x=>StringSeed(p.Id+"/"+due+"/"+x.Offer.Club)).ThenBy(x=>x.Offer.Club).ToList();
		}

		public string IceTimeEstimate(Player p, int role)
		{
			OfferEvaluation offerEvaluation = EvaluateOffer(p, new AgentOffer
			{
				Club = Club,
				Role = role,
				Years = 2
			});
			return offerEvaluation.Minutes.ToString("F1") + (Keeper42(p)?" стартов за сезон":" мин/игру");
		}

		public string OfferStatus(Player p)
		{
			List<AgentOffer> list = (from o in AgentOffers
				where o.PlayerId == p.Id
				orderby o.Club
				select o).ToList();
			if (list.Count == 0)
			{
				return "";
			}
			if(Room!=null)
			{
				var mine=list.FirstOrDefault(b=>b.Club==Club);
				return mine==null?"":"Ваша заявка · выбор агента "+DateOf(mine.Due)+".";
			}
			int due = list[0].Due;
			List<OfferEvaluation> list2 = Ranked(p, list, due);
			return "Выбор " + DateOf(due) + " · " + ((list2.Count == 0) ? "проверка условий" : ("предварительно — " + Hockey.Clubs[list2[0].Offer.Club])) + "\r\n" + string.Join(" / ", list.Select((AgentOffer o) => (o.Club != Club) ? ("Есть заявка " + Hockey.Clubs[o.Club]) : ("Ваша заявка · " + (Nhl82.Is(o.Club)?NhlRules82.Usd(o.Wage*100000L):Pay29.Text(o.Wage,o.Cut29)+" млн ₽") + ", " + o.Years + " г., " + Hockey.Roles[o.Role])).ToArray());
		}

		public string Withdraw(Player p)
		{
			if (AgentOffers.RemoveAll((AgentOffer o) => o.PlayerId == p.Id && o.Club == Club) <= 0)
			{
				return "Действующего предложения нет.";
			}
			return "Ваше предложение отозвано.";
		}

		internal string SubmitFreeAgentOffer(Player p, int buyer, int wage, int years, int role, int signing = 0,bool automatic=false,int cut29=0)
		{
			signing=ContractPolicy42.Signing(signing);
			if (p == null || !Players.Contains(p) || p.Retired || p.Team >= 0 || Suspended16(buyer) || buyer < 0 || !Domestic82(buyer,p) || !Offices7.Contains(buyer) || years < 1 || years > 4 || role < 0 || role > 2 || signing < 0 || signing > 30 || wage < 1 || wage>250 || !Pay29.Valid(buyer,wage,cut29) || Pay29.Rub(wage+signing/years,cut29)<AgentFloor29(p,buyer,Quote(p,buyer,false,years,role,2).Accept,role))
			{
				return "Агент не согласовал договор. Сверьте оклад, срок и роль с запросом.";
			}
			if (automatic && role>CredibleRole42(p,buyer)) return "Штаб не может гарантировать эту роль.";
			if (!CanRegister(buyer, p))
			{
				return "В основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			int deadline=BidDeadline231(p,buyer);
			if(!RegistrationWindow42(buyer,Fixture.Start.AddDays(deadline)))return "Решение агента придётся на закрытый период регистрации.";
			string reason=Issue41(buyer,p,null,wage,years,signing,automated:automatic,cut29:cut29);
			if(reason!=null)return reason;
			AgentOffer[] array = AgentOffers.Where((AgentOffer o) => o.PlayerId == p.Id).ToArray();
			AgentOffer agentOffer = array.FirstOrDefault((AgentOffer o) => o.Club == buyer);
			if (agentOffer == null)
			{
				AgentOffer agentOffer2 = new AgentOffer();
				agentOffer2.Club = buyer;
                if (Room != null) agentOffer2.BidId = Wire.NewId();
				agentOffer2.PlayerId = p.Id;
				agentOffer2.Due = ((array.Length == 0) ? (Day + 2) : array[0].Due);
				agentOffer = agentOffer2;
				AgentOffers.Add(agentOffer);
			}
			agentOffer.Intent17=Purpose17(buyer,p,wage,0,role,years,signing);
            agentOffer.Plan17=Titles17[(int)Office62(buyer).Course];
            agentOffer.Automatic41=automatic;
			agentOffer.Signing = signing;
			agentOffer.Wage = wage;
            agentOffer.Cut29=cut29;
			agentOffer.Years = years;
			agentOffer.Role = role;
            Changed62(buyer);
			if (Room != null) return "Заявка принята. Выбор агента " + DateOf(agentOffer.Due) + ".";
			return "Агент готов обсуждать контракт. " + OfferStatus(p) + ".";
		}

		private int ComputerWage(Player p, int buyer, int healthy, int payroll, int requested)
		{
			int num = ((p.Position == "Вратарь") ? 2 : ((p.Position == "Защитник") ? 6 : 12));
			int num3 = AiLimit41(buyer) - payroll;
			int num4 = requested;
			double num5 = (double)(FinanceSkill(buyer) - 60) / 40.0;
			double num6 = Observe41(p,buyer).Fit + ScoutDeviation(p,buyer);
			double num7 = ((healthy >= num) ? 1 : 4);
			double num8 = (AgentOffers.Any((AgentOffer o) => o.PlayerId == p.Id && o.Club != buyer) ? 1.5 : 0.0);
			double num9 = num7 + num8 + Math.Max(-2.0, Math.Min(4.0, (num6 - 79.0) * 0.35)) + (0.09 - 0.13 * num5) * (double)num4;
			if (num3 < 70)
			{
				num9 -= num5 * (double)num4 * 0.04;
			}
			// The quoted minimum stays intact. A second bidder need not spend
            // the same premium as a contender with an actual vacancy.
            if(!Managed(buyer) && !Nhl82.Is(buyer))
            {
                var state=Office62(buyer);var g=state.Manager;
                double risk=(g.Risk-g.Thrift)*.0011;
                double fit=Measurements.Bound((num6-76)*.007,-.035,.035);
                double purpose=state.Course==Direction62.Recovery?-.10:
                    state.Course==Direction62.Cup && healthy<num?.045:
                    state.Course==Direction62.Youth && p.AgeIn(SeasonYear)>27?-.045:0;
                num9+=Math.Min(45,num4)*(risk+fit+purpose);
                if(state.Board17?.Crisis==true)num9=0;
            }
            int val = Math.Max(0, (int)Math.Round(num9));
			return num4 + Math.Min(val, Math.Max(0, (num3 - num4) / 3));
		}

		private void SubmitComputerResponses()
		{
			if (AgentOffers.Count == 0) return;
			var due = new HashSet<string>(AgentOffers.Where(o => o.Due <= Day + 1).Select(o => o.PlayerId));
			if (due.Count == 0) return;
			// New responses can only join a pending negotiation. Preserve Players order.
			var candidates = Players.Where(p => !p.Retired && p.Team < 0 && due.Contains(p.Id)).ToArray();
			foreach (int buyer in Playing16.Where((int t) => !Managed(t)))
			{
				foreach (var offer in EvaluateFreeAgents(buyer, candidates.Where(p=>Domestic82(buyer,p)).ToArray()).OrderByDescending(x=>x.Value).ThenBy(x=>x.Player.Id,StringComparer.Ordinal).ToList())
					if(Compete62(buyer,offer.Player,offer.Wage))
						SubmitFreeAgentOffer(offer.Player, buyer, offer.Wage, 2, offer.Role,automatic:true);
			}
		}

		private void ResolveAgents()
		{
			List<string> list = (from o in AgentOffers
				where o.Due <= Day
				select o.PlayerId).Distinct().OrderBy((string result) => result, StringComparer.Ordinal).ToList();
			foreach (string id in list)
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player x) => x.Id == id;
				Player player = players.FirstOrDefault(predicate);
				List<AgentOffer> list2 = AgentOffers.Where((AgentOffer o) => o.PlayerId == id).ToList();
			var issues=new Dictionary<int,string>();
			var list3=Ranked(player,list2,list2[0].Due,issues);
			foreach(var offer17 in list2.Where(x=>list3.Count==0 || x!=list3[0].Offer))Declined17(offer17.Club,id);
            AgentOffers.RemoveAll(o=>o.PlayerId==id);
            foreach(var bid in list2)Changed62(bid.Club);
			foreach(var bid in list2.Where(x=>Managed(x.Club) && issues.ContainsKey(x.Club)))
			{
				var box=bid.Club==Club?Talks:Desk(bid.Club).Talks;
				box.RemoveAll(x=>x.PlayerId==id);
				MailTo(bid.Club,player?.Name??"Агент","Переговоры завершены",issues[bid.Club],Day,id);
			}
			if(list3.Count==0)continue;
				OfferEvaluation offerEvaluation = list3[0];
				AgentOffer offer = offerEvaluation.Offer;

				var award=Begin41("свободный агент",player,offer.Club,signing:offer.Signing,automatic:offer.Automatic41,captureIntent:false);
				award.Intent17=offer.Intent17;award.Plan17=offer.Plan17;award.Role17=offer.Role;
                player.MarketAdjustmentAtSigning = MarketAdjustment(player);
				MovePlayer(player, offer.Club, offer.BidId);
				player.Wage = offer.Wage;
				player.Years = offer.Years;
				player.ContractStartSeason = Nhl82.Is(player.Team)?CapYear82:((Date.Month >= 6 && Date.Month < 8) ? (SeasonYear + 1) : SeasonYear);
				player.Role = Hockey.Roles[offer.Role];
				player.Signed = true; StartContract41(player,cut29:offer.Cut29);
                if(offer.Cross85)Register85(player,-1,offer.Club);
				PaySigning(player, offer.Signing);
				Finish41(award,player,hire:!offer.Automatic41);
				if (Managed(player.Team))
				{
					AsManager(player.Team, () => Acquisition(player, 33, offer.Signing));
				}
				player.ClubEntryDay = Day;
				player.ReviewFrom = Day;
				player.AppearanceDays.Clear();
				Talks.RemoveAll((Talk t) => t.PlayerId == id);
				string text2 = Hockey.Clubs[player.Team] + ". Подписан " + player.Name + " на " + player.Years + " г. за " + VisibleWage41(player) + (Nhl82.Is(player.Team)?" млн USD/сезон. ":" млн ₽/сезон. ") + (player.Team==Club ? player.Role+"." : "");
				Log(text2);
			foreach(var choice in list3.Where(x=>Managed(x.Offer.Club)))
			{
				bool won=choice==offerEvaluation;
				string detail=won ? "Договор подписан. "+player.Role+". "+
					(Keeper42(player)?"Ожидаемые старты за сезон · ":"Ожидаемое время в матче, мин · ")+choice.Minutes.ToString("F1")+"."
					: "Игрок выбрал «"+Hockey.Clubs[player.Team]+"». Решающий фактор — "+offerEvaluation.AdvantageOver(choice)+".";
				NotifyBidders(new[]{choice.Offer},player,detail+" Приоритет — "+PlayerPriority(player)+".");
			}
				if (player.Team == Club)
				{
					Receive(player.Name, "После подписания", "Готов присоединиться к команде. Подтвердите мою роль: " + player.Role + ".", Day);
				}
			}
		}

		internal bool MissedWithInjury(Player p, int day)
		{
			return Injuries.Any((Injury i) => i.PlayerId == p.Id && day > i.Day && day < i.ReturnDay);
		}

		public string HealthText(Player p)
		{
			string text = ((p.ReturnDay > Day) ? ("Ожидаемый допуск " + Return63(p)) : "Допущен к игре");
			Injury injury = Injuries.LastOrDefault((Injury x) => x.PlayerId == p.Id);
			if (p.ReturnDay > Day && injury != null)
			{
				text = injury.Description + " • " + text;
			}
			return text+(p.RehabDays>0?" · набор формы ещё "+p.RehabDays+" дн.":"")+" · травм за сезон "+Injuries.Count(i=>i.PlayerId==p.Id && i.Day>=August(SeasonYear));
		}

		private void ReviewInjuries(PeriodGame match)
		{
			Random random = new Random(match.Seed ^ 0x5E748AF);
			Random random2 = new Random(match.Seed ^ 0x6471ABD);
			ILookup<string, PenaltyVisit> involved = match.BoxVisits.Where((PenaltyVisit v) => v.Impact > 0 && v.Opponent != null).ToLookup((PenaltyVisit v) => v.Opponent);
			foreach (MatchPlayer sk in match.Squad.Where((MatchPlayer s) => s.IceSeconds > 0 || involved.Contains(s.Id)))
			{
				List<Player> players = Players;
				Predicate<Player> match2 = (Player x) => x.Id == sk.Id;
				Player player = players.Find(match2) ?? (World73 && Lower7(match.Home)?Farm.Find(match2):null);
				if (player == null)
				{
					continue;
				}
				var exit=match.Exits88?.FirstOrDefault(x=>x.Id==sk.Id);
                if(exit!=null)
                {
                    var rng=new Random(unchecked(match.Seed+exit.Second*101+sk.Side));
                    var hurt=Health.Diagnose(rng,sk.Id,match.Day);
                    hurt.IncidentSecond=exit.Second;hurt.Source=exit.PlayedThrough?"Повреждение вратаря":"Замена вратаря в матче";
                    RegisterInjury(player,hurt,rng);
                    MailTo(player.Team,"Врач клуба","Травма вратаря",player.Name+" · "+hurt.Description+
                        ". Ожидаемый допуск "+Return63(player)+".",Day,player.Id);
                    continue;
                }
                Injury injury = null;
				string text = "";
				foreach (PenaltyVisit visit in involved[sk.Id])
				{
					List<MatchPlayer> squad = match.Squad;
					Func<MatchPlayer, bool> predicate = (MatchPlayer x) => x.Id == visit.Player && x.Side != sk.Side;
					MatchPlayer matchPlayer = squad.FirstOrDefault(predicate);
					if (matchPlayer != null)
					{
						injury = Health.ContactDraw(random2, visit, matchPlayer.Roughness, player.InjuryRisk, match.Day);
						if (injury != null)
						{
							visit.TimeLoss = true;
							text = " Эпизод " + MatchPlayer.Clock(visit.Start) + " · " + matchPlayer.Name + " · " + visit.Reason.Split('•')[0].Trim() + ".";
							break;
						}
					}
				}
				if (injury == null && !(sk.Goalie && match.Unfit88!=null))
				{
					injury = Health.Draw(random, sk, Development33.MatchRisk(player,match.Day,Active63(player.Team,Plan63.Monitor)), match.Day);
				}
				if (injury != null)
				{
					RegisterInjury(player, injury, random);
					string text2 = player.Name + " · " + injury.Description + ". Ожидаемый допуск " + Return63(player) + "." + text;
					match.Events.Add("После матча · " + text2);
					Log(text2);
					MailTo(player.Team, "Врач клуба", "Травма после матча", text2, Day, player.Id, injury.OpponentId);
				}
			}
		}

		private void ReportRecoveries()
		{
			foreach (Player item in Players.Concat(Reserve82).Where((Player player) => player.RehabDays > 0))
			{
				item.RehabDays--;
			}
			foreach (Player p in Players.Concat(Reserve82).Where((Player player) => player.ReturnDay == Day))
			{
				List<Injury> injuries = Injuries;
				Func<Injury, bool> predicate = (Injury i) => i.PlayerId == p.Id && i.ReturnDay == Day;
				Injury injury = injuries.LastOrDefault(predicate);
				p.RehabDays = ((injury != null) ? injury.Reconditioning : 0);
				Changed62(p.Team);
				string text = p.Name + " допущен к играм." + ((p.RehabDays > 0) ? (" На набор формы отведено " + p.RehabDays + " дн.") : "") + " После перерыва полезно повторить наблюдение.";
				Log(text);
				MailTo(p.Team, "Врач клуба", "Возвращение в состав", text, Day);
			}
		}

		public void ToggleInterest(Player player)
		{
			if (player!=null && Watchlist.Contains(player.Id))Forget26(player.Id);
            else if (player!=null && ScoutTarget36(player.Id)==player)
			{
				Watchlist.Add(player.Id);
			}
		}

		private static Career OpeningBase(int club,bool import341=false)
		{
			Career career = new Career();
            if(import341)
            {
                OpeningSkills341.Require();
                career.SkillsVersion341=OpeningSkills341.Schema;
                career.SkillsHash341=OpeningSkills341.InstalledDigest;
                career.OpeningHash11=Snapshots11.UseMoves?Snapshots11.Delta:Snapshots11.Rc8;
                career.DataStamp11=Snapshots11.Client;
            }
			career.HasCalendar = true;
			career.Club = club;
			career.Style = Hockey.StartingStyle[club];
			career.Players = People.Start();
			career.OtherPayroll = new int[2] { 660, 490 };
			career.Cash = new int[2] { 340, 180 };
			Career career2 = career;
			PilotRoster.Expand(career2);
			LeagueExpansion.Prepare(career2);
			if(import341) career2.Players.RemoveAll(p=>ForeignQuota.Key(p)!=p.Id);
			career2.AssessOpeningRoster();
			return career2;
		}

		public static Career New(int club)
		{
			return New(club, null);
		}

		internal static Career New(int club, int? seed, bool solo73=false, bool forming23=false, bool reference341=false)
		{
			Career career = OpeningBase(solo73 && club>=Registry7.First?0:club,!reference341);
			if (seed.HasValue)
			{
				career.BargainingSeed = seed.Value;
				career.AudienceSeed = seed.Value ^ 0x317F;
			}
			career.Players.RemoveAll((Player p) => ForeignQuota.Key(p) != p.Id);
			career.ApplyPlayerModel(true);
			career.PrepareStyles();
			career.RepairNumbers();
			career.Forming23=forming23;
			career.PrepareStaffMarket();
			foreach (Player player in career.Players)
			{
				player.PrepareDevelopment();
				player.PreparePhysique();
			}
			career.PrepareMarketOrigins(career);
			career.RestoreClubEntryDays();
			career.GrantStarterScout();
			career.PrepareAccounts();
			career.ReleaseAgents040();
			career.InitFarm();
			career.Migrate41(true);
			// Only the creation of a playable world changes the opening cohort.
			// Loading a save or building its historical reference must not add players.
			if (!reference341) career.EnrolOpeningMammoth9();
            if(solo73)career.StartWorld73(club);
			career.HistoryStart5=0;
			career.Migrate9();
			career.SyncPosts9();
			career.StartProfiles31();
            if(career.HasNhl82)career.OpenDraftBook84(false);
            career.KnowDay9();
            career.StartOffice9();
            career.BeginImportance64();
			career.AccrueRoster();
			career.CheckFinanceDay41();
			career.TrackOffice();
			career.Welcome82();
			career.CaptureSeason();
            if(!reference341 && !forming23)career.TrendsDay428();
			foreach (int t in career.Offices7) career.RefreshShop6(t);
			if(!forming23)career.OpenPlans17();
			career.Log("Открыта предсезонная подготовка клубов.");
			career.Receive(career.HeadName(club), "План на сборы", "Прошу оценить состав к началу сборов. В штабе можно обсудить игровую систему.", 0);
			return career;
		}

		public void GrantStarterScout()
		{
			if (!StarterScoutGranted)
			{
				ScoutProfile starter = ScoutProfile.Market[(Club == 0) ? 3 : 0];
				ScoutContract scoutContract = Scouts.Find((ScoutContract s) => s.Name == starter.Name);
				if (scoutContract == null)
				{
					Scouts.Add(new ScoutContract
					{
						Name = starter.Name,
						ThroughDay = Day + 30
					});
				}
				else
				{
					scoutContract.ThroughDay = Math.Max(scoutContract.ThroughDay, Day + 30);
				}
				StarterScoutGranted = true;
			}
		}

		internal void PaySigning(Player p, int bonus)
		{
			if (ContractPolicy42.Bonuses && bonus > 0)
			{
				Post(p.Team, new ClubEntry
				{
					Day = Day,
					Bonus = (long)bonus * 1000000L,
					Signing = bonus,
					ExemptSigning41 = p.AgeIn(FinanceYear41)<=20,
					Description = "Подписной бонус • " + p.Name
				});
			}
		}

		internal int SigningCharge(int club)
		{
			if (Accounts != null)
			{
				int from = (KhlRules41.Start(FinanceYear41)-Fixture.Start).Days;
				return Accounts[club].Journal.Where(x => x.Day >= from && !x.ExemptSigning41).Sum(x => x.Signing);
			}
			return 0;
		}

		public int Payroll(int club)
		{
			return (int)Math.Ceiling(Limits41(club).Cap/1000000m);
		}

		public void Log(string message)
		{
			News.Add(new NewsItem
			{
				Day = Day,
				Text = message
			});
		}

		public void Receive(string sender, string subject, string body, int day)
		{
			Inbox.Add(new ClubMessage
			{
				Day = day,
				Sender = sender,
				Subject = subject,
				Body = body
			});
		}

		public void Resolve(ClubMessage m, string answer)
		{
			if (m != null && Inbox.Contains(m) && string.IsNullOrEmpty(m.Resolution))
			{
				m.Resolution = answer;
			}
		}

		public void ImportLegacyJournal()
		{
			DateTime dateTime = new DateTime(2026, 8, 1);
			DateTime dateTime2 = dateTime;
			foreach (string item in Journal)
			{
				string[] array = item.Split(new string[1] { "   " }, 2, StringSplitOptions.None);
				int day = Day;
				string text = item;
				DateTime result;
				if (array.Length == 2 && DateTime.TryParseExact(array[0] + "." + dateTime2.Year, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
				{
					if (result < dateTime2)
					{
						result = result.AddYears(1);
					}
					dateTime2 = result;
					day = (result - dateTime).Days;
					text = array[1];
				}
				if (text.StartsWith("Запрос штаба:"))
				{
					Receive(Hockey.Coaches[Club], "Запрос на усиление", text, day);
					continue;
				}
				if (text.StartsWith("Готов отчёт"))
				{
					Receive("Скаутская служба", "Отчёт готов", text, day);
					continue;
				}
				if (text.StartsWith("Тренер отказался"))
				{
					Receive(Hockey.Coaches[Club], "Ответ по игровой системе", text, day);
					continue;
				}
				if (text.Contains("Клуб просит") || text.Contains("Представитель просит"))
				{
					Receive("Переговоры", "Ответ по предложению", text, day);
					continue;
				}
				News.Add(new NewsItem
				{
					Day = day,
					Text = text
				});
			}
			Journal.Clear();
		}

		public void Advance()
		{
			AdvanceAsync(null).GetAwaiter().GetResult();
		}

		internal void AdvanceToward(int target)
		{
			if (Day < target)
			{
				AdvanceAsync(null, Day + 1 == target).GetAwaiter().GetResult();
			}
		}

		internal async Task AdvanceAsync(OfficialViewer viewer, bool beforeFixtures = false)
		{
            if(PauseDraft84() is string draftIssue) throw new InvalidOperationException(draftIssue);
            if(Playing16.Any(t=>Offices62.Find(o=>o.Team==t)?.Board17?.Year!=SeasonYear))OpenPlans17();
            if(HasNhl82 && !PendingFixtures)PrepareAdvance15();
			if (PendingFixtures)
			{
				PendingFixtures = false;
				await FinishLeagueDate(viewer);
				return;
			}
			PeriodGame open = MatchesOn(Day).FirstOrDefault(g => g.Period < 3);
			if (open != null)
			{
				while (open.Period < 3)
				{
					PlayPeriod(open);
				}
			}
			SettleLeague24();
            PrepareLower18();
			Pacts24.RemoveAll(x=>x.Until<=Day || Day+1>=August(SeasonYear+1));
			Pass21(SubmitComputerResponses,false);
			TrainStyles();
			RecoverMorale();
			PracticeDay();
            if(HasNhl82) PracticeReserve84();
            Sweep14();
            DecideFundDay16();
            TrendsDay428(closing:true);
			Day++;
			if(HasNhl82) DraftDay84();
            CaptainDay64();
			Remind5();
			ReviewDeals41();
			if (Day >= August(SeasonYear + 1))
			{
				OpenNewSeason(true);
			}
			if(Date.Day==1)RollMonth21();
			KnowDay9();
			JobDay9();
			YouthDayMarket9();
			SearchDay9();
			ReleaseAgents040();
            SettleBatch18(true);
			FarmMorning();
            if(World73)ResolveWaivers87();
			if(HasNhl82)FinanceDay82();
            DomesticDepth88();
            StaffDomestic15();
			AccrueRoster();
			FinanceDay();
            ControlDay20();
			ReportRecoveries();
			ExpireStaff();
            ForManagers(ScoutMorning36);
            ScoutAiDay36();
            OfficeDay9();
            TrendsDay428();
			ForManagers(TrackOffice);
			if (!beforeFixtures || !DueFixtures86())
			{
				await FinishLeagueDate(viewer);
			}
			else
			{
				PendingFixtures = true;
                ForManagers(CheckFavorites26);
			}
		}

		private async Task FinishLeagueDate(OfficialViewer viewer)
		{
			BeforeGamesV2();
			await PlayLeagueDay(viewer);
            await LowerEvening73(viewer);
            Sweep14();
            if(HasNhl82){ await PlayNhl82(viewer); AdvanceNhlCup82(); Sweep14(); NhlMarketDay82(); }
			YouthDay41();
			TopBonus41();
			ForManagers(TrackDevelopment);
			ForManagers(CheckSeasonAwards);
			Evening17();
			ForManagers(RunMarketDay);
			ResolveAgents();
            if(HasNhl82){ResolveInternational85();Pass21(InternationalAi85,true);}
			MarketDay62();
            Sweep14();
            Recover15();
			CheckFinanceDay41();
            SettleFundDay16();
            Commission7();
            ForManagers(WarnSide15);
            ForManagers(CoachMail62);
            ForManagers(CheckFavorites26);
        }

		internal Report Best(Player p)
		{
			return LeadingV2(p,false);
		}

		public string DateOf(int day)
		{
			return new DateTime(2026, 8, 1).AddDays(day).ToString("dd.MM.yyyy");
		}

		public int EmployedThrough(ScoutProfile s)
		{
			ScoutContract scoutContract = Scouts.Find((ScoutContract x) => x.Name == s.Name);
			if (scoutContract != null)
			{
				return scoutContract.ThroughDay;
			}
			return -1;
		}

		public Report Working(ScoutProfile s) =>
			Reports.Where(r=>r.Author==s.Name && r.ReadyDay>Day).OrderBy(r=>r.ReadyDay).FirstOrDefault();

		public string Hire(ScoutProfile s) => ContractScout36(s,false);

		public string AssignmentIssue(Player p,ScoutProfile s) => AssignmentIssue(p,s,false);

		public string Assign(Player p,ScoutProfile s) => Assign(p,s,false);

		private static int Low(int value, int span)
		{
			return 1 + (value - 1) / span * span;
		}

		private static int High(int value, int span)
		{
			return Math.Min(100, Low(value, span) + span - 1);
		}

		public void RestoreClubEntryDays()
		{
			foreach (Player p in Players.Where((Player x) => x.Team == Club && x.ClubEntryDay < 0))
			{
				List<ClubMessage> inbox = Inbox;
				Func<ClubMessage, bool> predicate = (ClubMessage m) => m.Sender == p.Name && m.Subject == "После подписания";
				ClubMessage clubMessage = inbox.LastOrDefault(predicate);
				NewsItem newsItem = ((clubMessage == null && p.Signed) ? News.LastOrDefault((NewsItem n) => n.Text.Contains("Подписан " + p.Name + ":")) : null);
				p.ClubEntryDay = (p.Signed ? ((clubMessage != null) ? clubMessage.Day : ((newsItem != null) ? newsItem.Day : Day)) : 0);
			}
		}

		public void SaveFriendlyLineup(IEnumerable<string> participants)
		{
			if (Played24(Club))return;
			HashSet<string> hashSet = new HashSet<string>(participants);
			List<Player> list = Players.Where((Player p) => p.Team == Club).ToList();
			if (!hashSet.IsSubsetOf(from p in list
				where p.ReturnDay <= Day
				select p.Id))
			{
				throw new ArgumentException("В протоколе есть игрок другого клуба.");
			}
			if (hashSet.Count == 0)
			{
				MatchDays.Remove(Day);
			}
			else if (!MatchDays.Contains(Day))
			{
				MatchDays.Add(Day);
			}
			foreach (Player item in list)
			{
				if (!hashSet.Contains(item.Id))
				{
					item.AppearanceDays.Remove(Day);
				}
				else if (!item.AppearanceDays.Contains(Day))
				{
					item.AppearanceDays.Add(Day);
				}
			}
		}

		public string ObservationSummary(Player p)
		{
			return IntelNote9(Club,p)+"\r\n"+HockeyHistory.PreviousClub(p);
		}

		internal int SkillSpan(Player p)
		{
			Band9(Club,p,out int lo,out int hi);
			return Math.Max(4,hi-lo+1);
		}

		// 97..99 is one terminal bucket even in the most detailed report.
		static int SkillLow36(int v,int width) => ScoutSlice31.Bottom36(v,width);
		static int SkillHigh36(int v,int width) => width==1?v:
			ScoutSlice31.Top36(SkillLow36(v,width),width);

		private static string Range(int low, int high)
		{
			if (low != high)
			{
				return low + "–" + high;
			}
			return low.ToString();
		}

		public string VisibleAttribute(Player p, int value)
		{
			return Rating36(p);
		}

		public string Skill(Player p, int i)
		{
			VisibleMark27(p,Skills31.Main(Keeper42(p),i),out int lo,out int hi);
			return Range(lo,hi);
		}

		public string VisibleFit(Player p)
		{
			return VisibleFit(p, Style);
		}

		public string VisibleFit(Player p, int style)
		{
			VisibleFitBand36(p, style, out int low, out int high);
			return Range(low, high);
		}

		private void VisibleFitBand36(Player p, int style, out int low, out int high)
		{
			if(OwnNow27(p)){low=high=Hockey.Fit(p,style);return;}
			int radius=Math.Max(3,SkillSpan(p)/2), fit=EstimatedFit(p,Club,style);
			low=Math.Max(1,fit-radius);
			high=Math.Min(99,fit+radius);
		}

		private int RequestedWage(Player p, int years, int role)
		{
			return Demand41(p,Club,years,role,false);
		}

		private int ClubFee(Player p)
		{
			if(p.Team<0 || p.JuniorRights || p.Relief || p.Retired)return 0;
            return Math.Max(1,(int)Math.Ceiling(Assess419(p.Team,p,null).Required));
		}

		private static string MoneyRange(int amount, int span)
		{
			int num = Low(amount, span);
			return num + "–" + (num + span - 1) + " млн ₽";
		}

		private string FinancialEstimate(Player p, int span)
		{
			if (p.JuniorRights || Youth41.Contains(p))
				return "Молодёжные права. Условия перехода уточняются отдельно от оценки навыков.";
			if (!Domestic82(Club,p))
				return "Другой рынок или ограничения прав. Проверьте доступность переговоров в карточке.";
			if (p.InSystem || Independent41.Contains(p) || Reserve82.Contains(p))
				return "Игрок системы клуба. Условия зависят от прав и доступности перевода.";
			return ScoutMoney41(p,span);
		}

		public string ReportTerms(Player p)
		{
			Report report = (from r in Reports
				where r.PlayerId == p.Id && (r.Scan31==null || r.Scan31.Club==Club) && (r.FinalTerms != null || r.PreliminaryTerms != null)
				orderby (r.FinalTerms == null) ? (r.Span * 2) : r.Span+AgePenaltyV2(r), r.ReadyDay descending
				select r).FirstOrDefault();
			if (report == null)
			{
				return "Для оценки финансовых условий поручите скауту наблюдение.";
			}
			bool flag = report.FinalTerms != null;
			return (flag ? "Итоговый отчёт" : "Предварительный отчёт") + " · " + report.Author + " · " + DateOf(flag ? report.ReadyDay : (report.StartedDay + (report.ReadyDay - report.StartedDay + 1) / 2)) + "\r\n" + (report.FinalTerms ?? report.PreliminaryTerms);
		}

		public string Potential(Player p)
		{
			return ForecastV2(p);
		}

		public void ImportLegacyReports()
		{
			int num = Day;
			foreach (Report item in from r in Reports
				where string.IsNullOrEmpty(r.Author)
				orderby r.ReadyDay
				select r)
			{
				item.Author = "Служба клуба (старые задания)";
				item.Span = 8;
				if (item.ReadyDay > Day)
				{
					item.ReadyDay = ((num == Day) ? item.ReadyDay : Math.Max(item.ReadyDay, num + 3));
					num = item.ReadyDay;
				}
			}
		}

		public string AskStyle(int style)
		{
			if (style == Style)
			{
				return "Штаб уже использует этот стиль.";
			}
			if (Day - LastStyleDay < 3)
			{
				return "Следующее обсуждение — через " + (3 - Day + LastStyleDay) + " дн.";
			}
			LastStyleDay = Day;
			int num = HeadStyle(Club, style);
			bool flag = num + HeadFlex(Club) / 5 >= 81;
			string text = (flag ? ("Тренер принял предложение. Новый стиль: " + Hockey.Styles[style] + ".") : "Тренер отказался: эта система слишком далека от его специализации.");
			if (flag)
			{
				Style = style;
			}
			if (flag)
			{
				Log(Hockey.Clubs[Club] + " переходит на стиль «" + Hockey.Styles[style] + "».");
			}
			Receive(HeadName(Club), "Ответ по игровой системе", text, Day);
			return text;
		}

		public string Offer(Player p, int wage, int years, int role, int fee, int bonus = 0,int cut29=0)
        {
            if(!Pay29.Valid(Club,wage,cut29) || cut29!=0 && p?.Team>=0)return "Проверьте сумму оклада.";
            if(p!=null && !Domestic82(Club,p))return CanNegotiate85(p,Club)??"Откройте «Международный рынок» для переговоров.";
            if(p!=null && Nhl82.Is(p.Team))return "В НХЛ используйте обмен с сохранением договора.";
            if(p!=null && Desk73(p.Team,Club) && p.Team!=Club)
			{
				var proposal=new Proposal73{Buyer=Club,Seller=p.Team,Take=p,Wage=wage,Years=years,Role=role,Fee=fee};
				return Room==null ? CloseDeal73(proposal) : Submit24(ValueBid42(proposal),null).Text;
			}
			if (p == null || !Players.Contains(p))
			{
				return "Выберите хоккеиста.";
			}
			if (p.Retired)
			{
				return "Игрок завершил карьеру.";
			}
			if (p.InSystem || p.Relief)
			{
				return "Во время командировки, отказов или экстренной подмены переход недоступен.";
			}
			if (p.Team == Club)
			{
				return "Игрок уже в вашем клубе.";
			}
			if (!CanRegister(Club, p))
			{
				return "В основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			bonus=ContractPolicy42.Signing(bonus);
			if (wage < 1 || wage>Pay29.MaxWage || fee>10000 || years < 1 || years > 4 || role < 0 || role > 2 || fee < 0)
			{
				return "Проверьте условия.";
			}
			if (p.Team < 0)
			{
				fee = 0;
			}
			int num = wage + bonus / years;
			if(p.Team>=0 && !Managed(p.Team))
			{
				var reason=Protection42(p.Team,new[]{p},Array.Empty<Player>());
				if(reason!=null)return reason;
			}
			if(p.Team>=0 && Cooling41(p))return "Клубы не обсуждают повторный переход в первые 28 дней.";
			string issue41=BidIssue41(p,Club,wage,years,bonus,fee,cut29);
			if (issue41!=null)
			{
				return issue41+" Раунд не потрачен.";
			}
			if ((long)fee + (long)bonus > Cash[Club])
			{
				return PaymentShortage(Club,"компенсацию клубу",(fee+bonus)*Million41)+" Раунд не потрачен.";
			}
			Talk talk = Talks.Find((Talk t) => t.PlayerId == p.Id);
			if (talk == null)
			{
				Talk talk2 = new Talk();
				talk2.PlayerId = p.Id;
				talk = talk2;
				Talks.Add(talk);
			}
			if (talk.Seller != -2 && talk.Seller != p.Team)
			{
				Talks.Remove(talk);
				Talk talk3 = new Talk();
				talk3.PlayerId = p.Id;
				talk = talk3;
				Talks.Add(talk);
			}
			talk.Seller = p.Team;
			if (talk.BlockedUntil > Day)
			{
				return talk.LastReply;
			}
			if (talk.BlockedUntil > 0)
			{
				talk.Round = 0;
                talk.PreviousCut29=0;
				talk.BlockedUntil = 0;
				talk.WageSteps = (talk.FeeSteps = (talk.PreviousWage = (talk.PreviousFee = 0)));
			}
			talk.Round++;
			if (p.Team < 0) p.ContactUntil19 = Day + 5;
			if (talk.Round > 1 && fee > talk.PreviousFee)
			{
				talk.FeeSteps++;
			}
			if (years != talk.PreviousYears || role != talk.PreviousRole)
			{
				talk.WageSteps = 0;
			}
			else if (talk.Round > 1 && Pay29.Rub(num,cut29)>Pay29.Rub(talk.PreviousWage + ContractPolicy42.Signing(talk.PreviousBonus) / years,talk.PreviousCut29))
			{
				talk.WageSteps++;
			}
			talk.PreviousBonus = bonus;
			talk.PreviousFee = fee;
			talk.PreviousWage = wage;
            talk.PreviousCut29=cut29;
			talk.PreviousYears = years;
			talk.PreviousRole = role;
			Terms terms = Quote(p, Club, false, years, role, talk.WageSteps);
			Terms terms2 = Quote(p, Club, true, years, role, talk.FeeSteps);
            bool agreed29=Pay29.Rub(num,cut29)>=AgentFloor29(p,Club,terms.Accept,role);
			string text;
			if (p.Position == "Вратарь" && p.Team >= 0 && Players.Count((Player x) => x.Team == p.Team && x.Position == p.Position) == 1)
			{
				text = "Клубу нужен вратарь взамен. Предложите обмен.";
			}
			else
			{
				if (fee >= terms2.Accept && agreed29)
				{
					if (p.Team < 0)
					{
						Talks.Remove(talk);
						return SubmitFreeAgentOffer(p, Club, wage, years, role, bonus,cut29:cut29);
					}
					if(Room!=null)
					{
						var result=QueueDomestic42(new TransferRequest{Player=p.Id,Buyer=Club,Seller=p.Team,Salary=wage,
							Fee=fee,Term=years,Role=role,Until=Day},talk.WageSteps);
						if(result.Ok)Talks.Remove(talk);
						return result.Text;
					}
					var deal=Begin41("переход",p,Club,fee,bonus);
					PayFee41(deal);
					p.MarketAdjustmentAtSigning = MarketAdjustment(p);
					MovePlayer(p, Club);
					p.Wage = wage;
					p.Years = years;
					p.ContractStartSeason = ((Date.Month >= 6 && Date.Month < 8) ? (SeasonYear + 1) : SeasonYear);
					p.Role = Hockey.Roles[role];
					p.Signed = true; StartContract41(p);
					p.ClubEntryDay = Day;
					p.AppearanceDays.Clear();
					p.ReviewFrom = Day;
					Talks.Remove(talk);
					PaySigning(p, bonus);
					Finish41(deal,p,hire:true);
					Acquisition(p, 32, bonus);
					text = "Подписан " + p.Name + ": " + wage + " млн ₽/сезон, срок " + years + " г., " + p.Role + ".";
					Log(Hockey.Clubs[Club] + ". " + text);
					Receive(p.Name, "После подписания", "Готов присоединиться к команде. Прошу подтвердить мою роль на сборах: " + p.Role + ".", Day);
					return text;
				}
				text = ((p.Team < 0) ? "" : (((fee >= terms2.Accept) ? ("Клуб согласен на компенсацию " + fee) : ("Встречный запрос клуба: " + terms2.Ask)) + " млн ₽.\r\n")) + ((agreed29) ? ("Игрок согласен на зарплату " + Pay29.Text(num,cut29)) : ("Встречный запрос агента · " + AskText29(p,terms.Ask,terms.Accept,role))) + " млн ₽/сезон при предложенных сроке и роли.";
			}
			if(Nhl82.Is(Club))text=NhlMoney82.Caption(Club,text);
			if(!agreed29 && terms.Ask>Pay29.MaxWage)text+="\r\n"+WageLimit(Club,terms.Ask);
			if (talk.Round >= 3)
			{
				talk.BlockedUntil = Day + 5;
				text = text + " Сторона завершила переговоры до " + Date.AddDays(5.0).ToString("dd.MM") + ".";
			}
			else
			{
				object obj = text;
				text = string.Concat(obj, " Можно ответить сейчас. Осталось предложений: ", 3 - talk.Round, ".");
			}
			talk.LastReply = text;
			Receive("Переговоры · " + p.Name, "Ответ по предложению", text, Day);
			return text;
		}

		internal void AssessOpeningRoster()
		{
			foreach (Player item in Players.Where(p => p.Team >= 0))
			{
				if(HasSkills341)
                {
                    // Three two-league players move to the Omsk farm later in Migrate41.
                    if(!OpeningSkills341.TryApply(item,"KHL",item.Id) &&
                       !OpeningSkills341.TryApply(item,"VHL",item.Id))
                        throw new InvalidDataException("Профиль КХЛ "+item.Id);
                    continue;
                }
				FixAge41(item);
				LeagueAssessment.Rate(item);
			}
		}

		internal int CapCharge(Player p)
		{
			return (int)Math.Ceiling(Charge41(p,FinanceYear41,p.InSystem,p.Team>=0 && Registered41(p.Team))/1000000m);
		}

		internal void RepairNumbers()
		{
			foreach (Player item in Players.Where((Player x) => x.Team >= 0 && x.Jersey == 0))
			{
				item.Jersey = LeagueExpansion.OriginalNumber(item.Id, item.Team);
				AssignJersey(item, item.Team);
			}
			foreach (PeriodGame game in Games)
			{
				if (game.SummaryOnly) continue;
				foreach (MatchPlayer sk in game.Squad.Where((MatchPlayer s) => s.Jersey == 0))
				{
					int team = game.TeamAt(sk.Side);
					sk.Jersey = LeagueExpansion.OriginalNumber(sk.Id, team);
					if (sk.Jersey == 0)
					{
						Player player = Players.Find((Player x) => x.Id == sk.Id && x.Team == team);
						if (player != null)
						{
							sk.Jersey = player.Jersey;
						}
					}
				}
			}
		}

		internal string ChangeNumber(Player p, int number)
		{
			if (p == null || p.Team != Club || number < 1 || number > 99)
			{
				return "Выберите игрока своего клуба и номер от 1 до 99.";
			}
			if (Players.Any((Player x) => x != p && x.Team == Club && x.Jersey == number))
			{
				return "Этот номер занят другим игроком клуба.";
			}
			p.Jersey = number;
			return "Номер изменён.";
		}

		internal void AssignJersey(Player p, int club)
		{
			HashSet<int> used = new HashSet<int>(from q in Players
				where q != p && q.Team == club
				select q.Jersey);
			if (p.Jersey < 1 || used.Contains(p.Jersey))
			{
				p.Jersey = Enumerable.Range(1, 99).FirstOrDefault((int n) => !used.Contains(n));
			}
		}

		internal void MovePlayer(Player p, int club, string dealId = null)
		{
            if (p.Team>=0 && p.Team!=club && !p.JuniorRights && !Nhl82.Is(p.Team))
			{
				Leave41(p);
				var terms=p.TermsG41;
				if(terms!=null){terms.SponsorAd=terms.QualifiedAd=0;terms.InjuryCertificate=terms.SecondTeamCertified=false;}
			}
			if(Room!=null && p.Team!=club && Managed(p.Team)) EndDeparting23(p,p.Team);
            if (p.Team!=club)
            {
                // A trade without new terms can't turn a farm target into a senior promise.
                if(p.FarmRole427)p.Role=null;
                p.Spell64=null; p.Usage42=null; p.RoleReview=null; p.TrustOwner=p.TrustCoach=50;
            }
			if (Room != null && p.Team != club) RecordTransfer(p, club, dealId);
			if (p.Team < 0 && club >= 0)
			{
				p.TwoWay = p.Id.StartsWith("rookie-") || (p.AgeIn(SeasonYear) <= 23 && p.Wage <= 18);
			}
			if (p.LocationClub < 0)
			{
				p.LocationClub = p.Team;
			}
			AssignJersey(p, club);
			p.Team = club;
		}

		public int EstimatedFit(Player player, int observer, int style)
		{
			return KnownFit9(observer,player,style);
		}

		private double CoachScore(Player p, int club, int style)
		{
			return 0.55 * (double)Estimate9(club,p) + 0.35 * (double)EstimatedFit(p, club, style) + 0.1 * ((p.Team == club) ? p.Familiarity[style] : ((double)EstimatedFit(p, club, style)));
		}

		private int ReplacementPremium(Player p) { return ReplacementG41(p,null); }

		private int ClubStyle(int team)
		{
			if (team == Club)
			{
				return Style;
			}
			if (Managed(team)) return Desk(team).Style;
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate == null)
			{
				if (!StaffMarketReady)
				{
					return Hockey.StartingStyle[team];
				}
				return 3;
			}
			CoachCard coachCard = CoachCard.Find(staffCandidate.Name);
			if (coachCard != null)
			{
				return coachCard.Preferred;
			}
			if (staffCandidate.Profile != 0)
			{
				return 1;
			}
			return 0;
		}

		public IEnumerable<Player> DepthChart(string position)
		{
			return DepthChart(position, ClubSelection());
		}

		internal IEnumerable<Player> DepthChart(string position, MatchSelection selected)
		{
			return selected.All.Where((Player p) => p.Position == position).Union(Unit(Club, position, Style, int.MaxValue));
		}

		public string DiscussLine(Player p)
		{
			if (p == null || p.Team != Club)
			{
				return "Выберите игрока своего клуба.";
			}
			if (p.ReturnDay > Day)
			{
				return "Ожидаемый допуск " + Return63(p) + ".";
			}
			Player player = DepthChart(p.Position).First();
			if (player == p)
			{
				return "Тренер уже ставит этого игрока первым на его позиции.";
			}
			if (Day - LastLineRequest < 7)
			{
				return "Следующий разговор о звеньях возможен " + DateOf(LastLineRequest + 7) + ".";
			}
			LastLineRequest = Day;
			double num = CoachScore(player, Club, Style) - CoachScore(p, Club, Style);
			if (num > 3.5 + (HeadDialogue(Club) - 50 + Dialogue62()) * 0.11)
			{
				return "Тренер отказал: конкурент сильнее подходит под текущую систему.";
			}
			CoachPick = p.Id;
			CoachPickUntil = Day + 7;
			return "Тренер согласился поднять " + p.Name + " в порядке выбора до " + DateOf(CoachPickUntil) + ".";
		}

		private static int Trust(int value)
		{
			return Math.Min(100, Math.Max(0, value));
		}

		public string Respond(ClubMessage m, string choice)
		{
			if (m == null || !Inbox.Contains(m) || !string.IsNullOrEmpty(m.Resolution))
			{
				return "";
			}
			if (IsRequest62(m)) return Reply232(Local232(),m,choice,true).Text;
			if (m.Subject == "Взаимопонимание в звене" && choice == "Совместная тренировка" && Players.Any((Player p) => p.Id == m.PlayerId && p.Team == Club) && Players.Any((Player p) => p.Id == m.OfferedId && p.Team == Club))
			{
				NoteBond(Bond(m.PlayerId, m.OfferedId, true), 3, "Партнёры вместе отработали розыгрыш");
				Resolve(m, choice);
				return choice;
			}
			if (m.Subject == "Разговор о работе с тренером")
			{
				return ReplyComplaint(m, choice);
			}
			if (m.Subject == "Предложение обмена")
			{
				if (choice == "Принять обмен")
				{
					return CompleteSwap(m);
				}
				if (choice != "Отказаться")
				{
					return "";
				}
			}
			if (m.Subject == "Обещанная роль")
			{
				Player player = Players.Find((Player x) => x.Id == m.PlayerId && x.Team == Club);
				if (player == null && Farm.Any(p=>p.Id==m.PlayerId && p.Team==Club))
				{
					if (!Replies232(m).Contains(choice)) return "";
					choice += ". Игрок в фарме. Для выполнения обещания нужны матчи основной команды.";
				}
				else if (player == null)
				{
					choice = "Игрок покинул клуб";
				}
				else if (choice == "Обсудить с тренером")
				{
					string text = DiscussLine(player);
					player.TrustOwner = Trust(player.TrustOwner + 1);
					choice = choice + ". " + text;
				}
				else
				{
					if (!(choice == "Поддержать выбор тренера"))
					{
						return "";
					}
					// Closing the letter does not penalise the same period twice.
				}
			}
			Resolve(m, choice);
			return choice;
		}

		private double RecruitmentValue(Player p, int buyer, int count = -1, int requested = -1)
		{
			int depth=count>=0?count:Players.Count(x=>x.Team==buyer && x.Position==p.Position);
            int slots=RoleSlots(p.Position);
            double development=p.AgeIn(SeasonYear)<=24?.06*(TrainingEstimate62(buyer,p)-74):0;
            return Rank419(p,buyer,requested)+development+6*Math.Max(0,1.0-depth/(double)slots);
		}

		private bool CanSwap(Player incoming, Player outgoing)
		{
			if(!Players.Contains(incoming) || !Players.Contains(outgoing) || !WindowG41(Date))return false;
			if (Room!=null && incoming!=null && incoming.Team>=0 && Managed(incoming.Team))return false;
			if (incoming != null && outgoing != null && !incoming.InSystem && !outgoing.InSystem && !incoming.Relief && !outgoing.Relief && !incoming.Retired && !outgoing.Retired && incoming.Team >= 0 && incoming.Team != Club && outgoing.Team == Club && CanRegister(Club, incoming, outgoing) && CanRegister(incoming.Team, outgoing, incoming) && (!(outgoing.Position == "Вратарь") || !(incoming.Position != outgoing.Position) || Players.Count((Player p) => p.Team == Club && p.Position == outgoing.Position) != 1) && Payroll(Club)+TradeCharge41(Club,incoming,outgoing) <= SalaryCap)
			{
				return SwapIssue41(incoming,outgoing,0,false)==null &&
					Protection42(incoming.Team,new[]{incoming},new[]{outgoing})==null;
			}
			return false;
		}

		private double TradeValue(Player p, int observer) { return Rank419(p,observer); }

		public string ProposeSwap(Player wanted, Player offered, int compensation)
		{
			int seller = ((wanted == null) ? (-1) : wanted.Team);
            if(Desk73(seller,Club) && offered!=null && offered.Team==Club)
            {
				var d=Draft73(wanted,Club,offered);d.Fee=compensation;
				return Room==null ? CloseDeal73(d) : Submit24(ValueBid42(d),null).Text;
            }
			if (seller >= 0 && offered != null && (!CanRegister(Club, wanted, offered) || !CanRegister(seller, offered, wanted)))
			{
				return "Обмен невозможен. Один из клубов превысит лимит вратарей-легионеров.";
			}
			if(!WindowG41(Date))return "После 25 января обмены закрыты до 1 июня.";
			if (!CanSwap(wanted, offered))
			{
				if(wanted!=null && offered!=null && wanted.Team>=0 && offered.Team==Club && wanted.Team!=Club)
				{
					var reason=Protection42(wanted.Team,new[]{wanted},new[]{offered});
					if(reason!=null)return reason;
				}
				return SwapIssue41(wanted,offered,0,false) ?? "Проверьте клубы игроков, вратарей и доступность хоккеистов.";
			}
			if (compensation < 0 || compensation > Cash[Club])
			{
				return "Компенсация превышает доступные средства.";
			}
			string issue=SwapIssue41(wanted,offered,compensation);
			if(issue!=null)return issue;
			if (wanted.Position != offered.Position && Players.Count((Player x) => x.Team == seller && x.Position == wanted.Position) <= 1)
			{
				return "Отказ: при таком обмене у клуба не останется игрока этой позиции.";
			}
			var evaluation=TradeCase419(wanted,offered);
            int num=Math.Max(0,(int)Math.Ceiling(evaluation.Seller.Required));
			string key = wanted.Id + "/" + offered.Id;
			Talk talk = SwapTalks.FirstOrDefault((Talk x) => x.PlayerId == key);
			if (talk != null && talk.Seller == seller && talk.BlockedUntil > Day)
			{
				return "Обсуждение этой пары приостановлено до " + DateOf(talk.BlockedUntil) + ".";
			}
			if (talk != null && talk.BlockedUntil > 0)
			{
				SwapTalks.Remove(talk);
				talk = null;
			}
			if (talk != null && talk.Seller != seller)
			{
				SwapTalks.Remove(talk);
				talk = null;
			}
			if (talk == null)
			{
				Talk talk2 = new Talk();
				talk2.PlayerId = key;
				talk2.Seller = seller;
				talk = talk2;
				SwapTalks.Add(talk);
			}
			if (talk.Round > 0 && compensation > talk.PreviousFee)
			{
				talk.FeeSteps++;
			}
			talk.PreviousFee = compensation;
			talk.Round++;
			Terms terms = SwapQuote(wanted, offered, num, talk.FeeSteps);
			if (compensation < terms.Accept)
			{
				talk.LastReply = evaluation.Seller.Reason+" Клуб предлагает обсудить доплату " + terms.Ask + " млн ₽ или другого игрока взамен.";
				if (talk.Round >= 3)
				{
					talk.BlockedUntil = Day + 5;
					Talk talk3 = talk;
					talk3.LastReply = talk3.LastReply + " К этому варианту клуб вернётся " + DateOf(talk.BlockedUntil) + ".";
				}
				return talk.LastReply;
			}
			if(Room!=null)return QueueExchange42(Quote42(seller,new[]{wanted},new[]{offered},compensation)).Text;
			Exchange(wanted, offered, compensation);
			return "Обмен согласован.";
		}

		private void RunMarketDay()
		{
			ListingsDay87();
			foreach (ClubMessage item in Inbox.Where((ClubMessage x) => x.Subject == "Предложение обмена" && string.IsNullOrEmpty(x.Resolution) && Day > x.Day + 5))
			{
				item.Resolution = "Срок предложения истёк";
			}
			if (Day % 28 == 6 && WindowG41(Date) && (Room==null || Club==Room.Members[0].Club)) ReviewRelease42();
			if (Day % 14 != 10 || !WindowG41(Date))
			{
				return;
			}
			int num = OfferPackage42() ? 1 : 0;
			foreach (int buyer in from t in Playing16
				where !Managed(t) && !Nhl82.Is(t) && !Nhl82.Is(Club) && !Desk73(t,Club)
				orderby (t + Accounts.Length - 1 - Day / 14 % Accounts.Length) % Accounts.Length
				select t)
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Team == Club || p.Team == buyer;
				Player[] candidates = players.Where(predicate).ToArray();
				Dictionary<Player, double> own = candidates.ToDictionary((Player p) => p, (Player p) => TradeValue(p, buyer));
				Dictionary<Player, double> other = candidates.ToDictionary((Player p) => p, (Player p) => TradeValue(p, Club));
				var source = from wanted in candidates
					where wanted.Team == Club && Ad87(wanted)==null
					from give in candidates
					where give.Team == buyer && give.Position == wanted.Position && RivalPremium(give, Club) == 0
					let gain = own[wanted] - own[give]
					let partnerGain = other[give] - other[wanted]
					where gain > 0.0 && partnerGain >= -2.0 && give.ReturnDay <= Day && wanted.ReturnDay <= Day && CanSwap(give, wanted) && SwapIssue41(give,wanted,0)==null && TradeCase419(give,wanted).Fits(0) && !Inbox.Any((ClubMessage x) => x.Subject == "Предложение обмена" && string.IsNullOrEmpty(x.Resolution) && x.PlayerId == wanted.Id) && !Inbox.Any((ClubMessage x) => x.Subject == "Предложение обмена" && x.PlayerId == wanted.Id && x.OfferedId == give.Id && Day - x.Day < 30)
					orderby Listed42(wanted) descending, WantsTrade42(wanted) descending, gain + Math.Min(0.0, partnerGain) descending
					select new { wanted, give };
				var anon = source.FirstOrDefault();
				if (anon != null)
				{
					Receive(Hockey.Clubs[buyer], "Предложение обмена", "Предлагаем " + anon.give.Name + " (" + VisibleWage41(anon.give) + " млн ₽/год) в обмен на " + anon.wanted.Name + " (" + VisibleWage41(anon.wanted) + " млн ₽/год). Договоры сохраняются. Ответ ждём до " + DateOf(Day + 5) + ".", Day);
					Inbox.Last().PlayerId = anon.wanted.Id;
					Inbox.Last().OfferedId = anon.give.Id;
					if (++num == 3)
					{
						break;
					}
				}
			}
		}

		private string CompleteSwap(ClubMessage m)
		{
            if (m.Package42 != null) return AcceptPackage42(m);
			Player player = Players.Find((Player p) => p.Id == m.OfferedId);
			Player player2 = Players.Find((Player p) => p.Id == m.PlayerId);
			if (Day > m.Day + 5 || !CanSwap(player, player2) || m.Sender != Hockey.Clubs[player.Team] || SwapIssue41(player,player2,0)!=null || TradeCase419(player,player2).Minimum>0)
			{
				Resolve(m, "Обмен потерял силу");
				return m.Resolution;
			}
			if(Room!=null)return QueueExchange42(Quote42(player.Team,new[]{player},new[]{player2},0),m).Text;
			Exchange(player, player2, 0);
			Resolve(m, "Обмен принят");
			return m.Resolution;
		}

		private void Exchange(Player get, Player give, int compensation)
		{
			SwapTalks.RemoveAll((Talk t) => t.PlayerId.Split('/').Any((string id) => id == get.Id || id == give.Id));
			int team = get.Team;
			var swap=Begin41("обмен",get,Club,compensation,other:give);
			PayFee41(swap);
			MovePlayer(get, Club);
			MovePlayer(give, team);
			Finish41(swap,get);
			Acquisition(get, 34);
			Player[] array = new Player[2] { get, give };
			foreach (Player player in array)
			{
				EndPlayerCommitments(player);
				player.ClubEntryDay = Day;
				player.AppearanceDays.Clear();
				player.TrustCoach = (player.TrustOwner = 50);
				player.ReviewFrom = Day;
				player.RoleReview = null;
			}
			Talks.RemoveAll((Talk t) => t.PlayerId == get.Id || t.PlayerId == give.Id);
			Log("Обмен: " + get.Name + " переходит в " + Hockey.Clubs[Club] + ", " + give.Name + " — в " + Hockey.Clubs[team] + "." + ((compensation == 0) ? " Без доплаты." : (" Доплачивает " + Hockey.Clubs[(compensation > 0) ? Club : team] + " · " + Math.Abs(compensation) + " млн ₽.")));
		}

		public string SkillOutlook(Player p, int index, bool peak)
		{
			Report report = Best(p);
			if (p.Team != Club && !p.Known && report == null)
			{
				return "Неизвестно";
			}
			string key=Skills31.Main(p.Position=="Вратарь",index);
			return Scenario8(p,key,View31(p).Skills[key],peak);
		}

		internal int[] FilterBand(Player p, string skill)
		{
			bool goalie=Keeper42(p);
			int i=Array.IndexOf(goalie?Hockey.GoalieSkills:Hockey.Skills,skill);
			if(skill=="Отбор" && !goalie)
			{
				VisibleMark27(p,Skills31.Main(false,4),out int a,out int b);
				VisibleMark27(p,Skills31.Main(false,5),out int c,out int d);
				return new[]{(int)Math.Round(Takeaway(a,c)),(int)Math.Round(Takeaway(b,d))};
			}
			if(i<0 || i>=6)return null;
			VisibleMark27(p,Skills31.Main(goalie,i),out int lo,out int hi);
			return new[]{lo,hi};
		}

		internal bool MeetsStyle(Player p, int system, int minimum)
		{
			VisibleFitBand36(p,system,out int low,out int high);
			return low>=minimum;
		}

		internal int RivalPremium(Player p, int buyer)
		{
			if (p.Team < 0 || p.Team == buyer || Estimate9(p.Team,p) < 82)
			{
				return 0;
			}
			int seller = p.Team;
			bool flag = Derby(seller, buyer);
			bool flag2 = Math.Abs(ProfileFor(seller).Target - ProfileFor(buyer).Target) <= 5;
			bool flag3 = West7(seller) == West7(buyer);
			if (!flag && !flag2 && !flag3)
			{
				return 0;
			}
			int num = Players.Count((Player q) => q.Team == seller && Estimate9(seller,q) > Estimate9(seller,p));
			if (num >= 3 && Estimate9(seller,p) < 86)
			{
				return 0;
			}
			double num2 = (flag ? 0.66 : 0.0) + (flag2 ? 0.42 : 0.0) + (flag3 ? 0.32 : 0.0) + ((Estimate9(seller,p) >= 86) ? 0.44 : 0.15);
			return (int)Math.Ceiling((double)Math.Max(18, MarketWage(p)) * num2);
		}

		private Terms Quote(Player p, int buyer, bool club, int years, int role, int steps)
		{
			int basis = club ? ClubFee(p) : Demand41(p,buyer,years,role,false);
			Terms terms = PriceBand(basis, p.Id, buyer, club, steps);
            if(!club){
                int floor=MinimumOffer41(p,buyer,years,role);
                terms.Accept=Math.Max(floor,terms.Accept); terms.Ask=Math.Max(terms.Accept,terms.Ask);
            }
			if (club)
			{
				terms.Accept=Math.Max(terms.Accept,basis);
                terms.Ask=Math.Max(terms.Ask,terms.Accept);
				int num = RivalPremium(p, buyer);
				terms.Ask += num;
				terms.Accept += num;
			}
			return terms;
		}

		private Terms PriceBand(int basis, string identity, int buyer, bool club, int steps)
		{
			if (basis == 0)
			{
				return new Terms();
			}
			int num = BargainingSeed;
			foreach (char c in identity)
			{
				num = num * 31 + c;
			}
			num = num * 31 + buyer * 7 + (club ? 1 : 0);
			Random random = new Random(num);
			double num2 = 0.74 + random.NextDouble() * 0.18;
			int num3 = Math.Max(1, (int)Math.Ceiling((double)basis * num2));
			int num4 = basis + Math.Max(2, (int)Math.Ceiling((double)basis * (0.12 + 0.2 * random.NextDouble())));
			double num5 = (double)Math.Min(2, steps) / 2.0;
			int ask = Math.Max(num3 + 1, num4 - (int)Math.Round((double)(num4 - num3) * 0.66 * num5));
			int accept = Math.Max(num3, (int)Math.Ceiling((double)num3 + (double)(basis - num3) * (0.65 - 0.52 * num5)));
			Terms terms = new Terms();
			terms.Ask = ask;
			terms.Accept = accept;
			return terms;
		}

		public string AskingTerms(Player p, int years, int role, bool compact=false)
		{
			if (p == null || p.Team == Club)
			{
				return "Выберите игрока другого клуба или свободного агента.";
			}
			Talk talk = Talks.FirstOrDefault((Talk x) => x.PlayerId == p.Id && x.Seller == p.Team && x.BlockedUntil == 0);
			Terms terms = Quote(p, Club, false, years, role, (talk != null && talk.PreviousYears == years && talk.PreviousRole == role) ? talk.WageSteps : 0);
            if(terms.Ask>Pay29.MaxWage && Domestic82(Club,p) && !Nhl82.Is(p.Team))
            {
                string price=p.Team<0?"":Managed(p.Team)?" Компенсацию согласует менеджер клуба.":
                    " Клуб запрашивает "+Quote(p,Club,true,years,role,talk?.FeeSteps??0).Ask+" млн ₽ за переход.";
                return WageLimit(Club,terms.Ask)+" Попробуйте изменить срок или роль."+price;
            }
			if (Nhl82.Is(Club) && p.Team<0 && Domestic82(Club,p))
                return "Запрос агента "+NhlRules82.Usd(terms.Ask*100000L)+" за сезон · "+years+" г. · "+Hockey.Roles[role];
            if (Nhl82.Is(p.Team))return Nhl82.Is(Club)?"Обмен с сохранением действующего договора.":"Откройте «Международный рынок» для согласования освобождения.";
            if (compact && Managed(p.Team)) return "Запрос агента "+terms.Ask+" млн ₽ за сезон. Условия сделки выбирает владелец клуба.";
			Terms terms2 = Quote(p, Club, true, years, role, (talk != null) ? talk.FeeSteps : 0);
			if (compact && p.Team>=0)return "Запрос "+terms.Ask+" млн ₽/сезон · клубу "+terms2.Ask+" млн ₽. "+
				(Protection42(p.Team,new[]{p},Array.Empty<Player>())??Assess419(p.Team,p,null).Reason);
			string request29=AskText29(p,terms.Ask,terms.Accept,role);
            if (compact) return "Запрос "+request29+" млн ₽/сезон"+(p.Team<0 ? " · свободный агент" : " · клубу "+terms2.Ask+" млн ₽");
			return "Агент запрашивает " + request29 + " млн ₽/сезон · " + years + " г. · " + Hockey.Roles[role] + ((p.Team < 0) ? ". Свободный агент." : (". Клуб запрашивает " + terms2.Ask + " млн ₽ за переход.")) + ((RivalPremium(p, Club) > 0) ? (" В том числе " + RivalPremium(p, Club) + " млн ₽ за усиление конкурента.") : "") + " Можно предложить свои условия.";
		}

		public string CoachOpinion(Player p)
		{
			if (p == null || p.Team == Club)
				return "Выберите кандидата на усиление.";

			// A market route is not a keeper quota. Use the same public status as the editor.
			bool international = !Domestic82(Club, p);
			if (international)
			{
				var row = OnInternationalMarket85(p, Club) ? InternationalRow85(p, Club) : null;
				string issue = MarketRow85.Issue36(row);
				if (issue != null) return issue;
				if (row.CanRights) return "Сначала приобретите права НХЛ. Владелец — " + row.Rights + ".";
			}
			if (!Quota85(Club, p))
				return Registration73(Club, p) ?? ForeignQuota.KeeperWarning;

			// ProjectUnit is for the actual lineup. A manager may only compare the
			// candidate's published bands with the club's own healthy players.
			RatingBand36(p, out int low, out int high);
			VisibleFitBand36(p, Style, out int fitLow, out int fitHigh);
			var peers = Players.Where(x => x.Team == Club && x.Position == p.Position &&
				!x.Retired && !x.Relief && x.ReturnDay <= Day)
				.Select(x => new { Player = x, Score = CoachScore(x, Club, Style) })
				.OrderByDescending(x => x.Score).ThenBy(x => x.Player.Id, StringComparer.Ordinal).ToArray();
			// Same weights as CoachScore for an unfamiliar player. A tie favors the incumbent.
			int Place(int rating, int fit) => 1 + peers.Count(x => x.Score >= .55 * rating + .35 * fit + .1 * fit);
			int best = Place(high, fitHigh), worst = Place(low, fitLow);
			int slots = RoleSlots(p.Position);
			string verdict = worst <= Math.Max(1, slots / 2) ? "Хочу видеть его в составе" :
				worst <= slots ? "Поддерживаю переход для ротации" :
				best <= slots ? "Место в составе под вопросом" : "Сейчас предпочту своих игроков";
			string role = best == worst ? " Возможная задача — " + Assignment(HeadProfile(Club), p.Position, best - 1) + "." : "";
			if (peers.Length == 0) role += " Позиция свободна.";
			else if (best == worst) role += " Конкурент за место — " + peers[Math.Min(peers.Length, best) - 1].Player.Name + ".";
			return HeadName(Club) + ". " + verdict + ". " + p.Name + " · " + p.Position +
				". Ориентировочное место в группе " + Range(best, worst) + ". В заявке мест " + slots + "." + role +
				" Система «" + Hockey.Styles[Style] + "», совместимость " + Range(fitLow, fitHigh) + "." +
				" Оценка штаба не означает согласия на переход." +
				(international ? " Условия и допуск проверьте на международном рынке." : "");
		}

		public int SystemFor(int team)
		{
			return ClubStyle(team);
		}

		private Player[] Unit(int team, string position, int style, int count)
		{
			return RankUnit(team, position, style, count);
		}

		private double UnitSkill(Player[] unit, int[] weights, int venue,bool simulation)
		{
			if (unit.Length == 0)
			{
				return 55.0;
			}
			double num = 0.0;
			double num2 = 0.0;
			for (int i = 0; i < unit.Length; i++)
			{
				double num3 = 1.0 - 0.35 * (double)i / (double)Math.Max(1, unit.Length - 1);
				num += num3 * unit[i].EfficiencyAt(venue) * ((double)Hockey.Weighted(simulation?unit[i].Attributes:Perceived9(Club,unit[i]), weights) + unit[i].Body.Weighted(weights));
				num2 += num3;
			}
			return num / num2;
		}

		public SideProfile Profile(int team, int style, Player goalie, int venue = -1, Player[] available = null)
		{
			if (available == null)
			{
				return LineupProfile(team, style, venue, SelectSquad(team, style, goalie));
			}
			Func<string, int, Player[]> func = (string position, int count) => ProjectUnit(team, position, style, count, available.Where((Player p) => p.Position == position));
			if (goalie == null || goalie.Team != team || goalie.ReturnDay > Day || goalie.Position != "Вратарь")
			{
				goalie = func("Вратарь", 1).FirstOrDefault();
			}
			return LineupProfile(team, style, venue, new MatchSelection
			{
				Forwards = func("Нападающий", 12),
				Defenders = func("Защитник", 6),
				Keepers = new Player[1] { goalie }
			});
		}

		private SideProfile LineupProfile(int team, int style, int venue, MatchSelection squad,bool simulation=false)
		{
			Player[] forwards = squad.Forwards;
			Player[] defenders = squad.Defenders;
			Player player = squad.Keepers.FirstOrDefault();
			Player[] source = forwards.Concat(defenders).ToArray();
			double num = source.Select((Player p) => p.Familiarity[style]).DefaultIfEmpty(50.0).Average();
			int[] weights = new int[6] { 2, 4, 3, 2, 0, 0 };
			int[] weights2 = new int[6] { 1, 0, 1, 0, 5, 2 };
			double num2 = ((IEnumerable<Player>)source).Select((Func<Player, double>)((Player p) => p.TrustCoach)).DefaultIfEmpty(50.0).Average();
			double num3 = (double)(HeadCommunication(team) - 70) * 0.045 + (num2 - 50.0) * 0.045;
			double num4 = source.Select((Player p) => p.Morale).DefaultIfEmpty(50.0).Average();
			double num5 = 0.6 * ((IEnumerable<Player>)source).Select((Func<Player, double>)((Player p) => CoachRelation(p, team))).DefaultIfEmpty().Average() + 0.4 * TeamClimate(team);
			double num6 = source.Select((Player p) => simulation ? (double)Hockey.Fit(p, style) - p.Overall : KnownFit9(Club,p,style)-Estimate9(Club,p)).DefaultIfEmpty().Average();
			double num7 = 0.28 * num6 + num5 * 0.08 + (num - 65.0) * 0.12 + 0.095 * (double)(HeadStyle(team, style) - 75) + num3 + 0.055 * (num4 - 50.0);
			SideProfile sideProfile = new SideProfile();
			sideProfile.PowerPlay = Staff[team].PowerPlay;
			sideProfile.PenaltyKill = Staff[team].PenaltyKill;
			sideProfile.Team = team;
			sideProfile.Style = style;
			sideProfile.Learning = num;
			sideProfile.Tempo = (new double[4] { 0.98, 1.06, 1.09, 0.91 })[style];
			sideProfile.Attack = 0.78 * UnitSkill(forwards, weights, venue,simulation) + 0.22 * UnitSkill(defenders, weights, venue,simulation) + num7 + (double)(new int[4] { 1, 2, 2, -2 })[style];
			sideProfile.Defence = 0.68 * UnitSkill(defenders, weights2, venue,simulation) + 0.32 * UnitSkill(forwards, weights2, venue,simulation) + num7 + (double)(new int[4] { 1, -1, -2, 3 })[style];
			sideProfile.Goalie = ((player == null) ? 55.0 : simulation?PreparedKeeper(player,team,style,venue):KnownFit9(Club,player,style));
			sideProfile.Starter = ((player == null) ? "Резерв (оценка 55)" : player.Name);
			return sideProfile;
		}

		internal static double ExpectedSpecialFactor(double factor)
		{
			return 1.0 + 0.15 * (factor - 1.0);
		}

		private static double GoalRate(SideProfile attackers, SideProfile opponents, double rink)
		{
			double num = attackers.Attack - 0.65 * opponents.Defence - 0.35 * opponents.Goalie;
			double num2 = Math.Sqrt(attackers.Tempo * opponents.Tempo);
			return Math.Max(0.35, Math.Min(8.0, 2.5 * num2 * Math.Exp(num / 40.0 + rink) * ExpectedSpecialFactor(Math.Exp((double)(attackers.PowerPlay - opponents.PenaltyKill) / 100.0))));
		}

		public static MatchOdds Forecast(SideProfile home, SideProfile away, bool homeIce)
		{
			if (home.Team >= 0 && away.Team >= 0)
			{
				return CloseGames.Forecast(Calibration.Goals(home, away, homeIce ? 1 : 0), Calibration.Goals(away, home, homeIce ? (-1) : 0), Calibration.TiedPace);
			}
			return MatchOdds.FromRates(GoalRate(home, away, homeIce ? 0.055 : 0.0), GoalRate(away, home, homeIce ? (-0.055) : 0.0));
		}

		internal Fixture NextClubGame()
		{
            if(Suspended16(Club))return null;
			if(Lower7(Club))
            {
                var current=Fixtures7(Club,SeasonYear).FirstOrDefault(f=>f.Day>Day || f.Day==Day && PendingFixtures);
                if(current!=null)return current;
                var next=NextCup73(Club);
                return next==null?null:new Fixture{Home=Registry7.VSlot(next.Home),Away=Registry7.VSlot(next.Away),Day=next.Day};
            }
			if(Nhl82.Is(Club))return NextStop(Club) ?? Fixtures82(Club,SeasonYear+1).FirstOrDefault();
			return NextStop(Club) ?? Schedule(SeasonYear + 1).FirstOrDefault((Fixture f) => f.Home == Club || f.Away == Club);
		}

		internal IEnumerable<ClubMessage> Decisions()
		{
			return Inbox.Where((ClubMessage m) => string.IsNullOrEmpty(m.Resolution) && (m.Subject == "Разговор о работе с тренером" || m.Subject == "Предложение обмена" || m.Subject == "После подписания" || m.Subject == "Обещанная роль" || m.Subject == "Запрос на усиление" || (m.Subject == "Конкуренция за игрока" && m.Day == Day)));
		}

		internal string EventBeforeDay()
		{
			if (PendingFixtures)
			{
				return "На сегодня назначены матчи. Нажмите «Играть сегодня».";
			}
			Fixture fixture = NextClubGame();
			if (fixture != null && fixture.Day == Day + 1)
			{
				if(Nhl82.Is(Club))return "Завтра матч НХЛ · "+Hockey.Clubs[fixture.Home]+" — "+Hockey.Clubs[fixture.Away]+". Проверьте заявку.";
            if(Lower7(Club))return "Завтра матч ВХЛ · "+Hockey.Clubs[fixture.Home]+" — "+Hockey.Clubs[fixture.Away]+(World73?". Нажмите «Следующий день», чтобы открыть матч.":". Итог появится во входящих.");
				return "Завтра " + Hockey.Clubs[fixture.Home] + " — " + Hockey.Clubs[fixture.Away] + ". «Следующий день» открывает матч.";
			}
			ClubMessage clubMessage = Decisions().FirstOrDefault((ClubMessage m) => (m.Subject == "Предложение обмена" && Day >= m.Day + 4) || m.Subject == "Конкуренция за игрока");
			if (clubMessage != null)
			{
				return clubMessage.Subject + " · " + clubMessage.Sender + ". Проверьте входящие.";
			}
			return null;
		}

		internal string AdvanceToEvent()
		{
			string text = EventBeforeDay();
			if (text != null)
			{
				return text;
			}
			int count = Injuries.Count;
			int count2 = Inbox.Count;
			Advance();
			var anon = (from i in Injuries.Skip(count)
				select new
				{
					Case = i,
					Player = Players.Find((Player p) => p.Id == i.PlayerId)
				}).FirstOrDefault(x => x.Player != null && x.Player.Team == Club);
			if (anon != null)
			{
				return anon.Player.Name + " · " + anon.Case.Description + " · прогноз " + Return63(anon.Player) + ".";
			}
			ClubMessage clubMessage = Inbox.Skip(count2).FirstOrDefault((ClubMessage m) => m.Sender == "Финансовая комиссия" || m.Subject == "Предложение обмена" || m.Subject == "Конкуренция за игрока");
			if (clubMessage != null)
			{
				return clubMessage.Subject + " · " + clubMessage.Sender + ". Проверьте входящие.";
			}
			return EventBeforeDay();
		}

		internal void ReleaseAgents040(bool migrate = false)
		{
			if (migrate && !NewMarket)
			{
				Player[] array = Players.Where((Player x) => x.Id == "free1" || x.Id == "free2" || x.Id == "free3").ToArray();
				foreach (Player p in array)
				{
					if (p.Team < 0)
					{
						Players.Remove(p);
						Forget26(p.Id);
						Reports.RemoveAll((Report r) => r.PlayerId == p.Id);
						AgentOffers.RemoveAll((AgentOffer o) => o.PlayerId == p.Id);
						Talks.RemoveAll((Talk o) => o.PlayerId == p.Id);
					}
				}
			}
			if (SeasonYear != 2026)
			{
				NewMarket = true;
			}
			else
			{
				if (NewMarket && Day != 32 && Day != 68)
				{
					return;
				}
				int num2 = 0;
				foreach (string[] value in AgentData.Rows.Values)
				{
					int num3 = int.Parse(value[13]);
					if (num3 >= 0 && num3 <= Day && FindPro(value[0]) == null)
					{
						Player item = AgentForMarket82(value);
						if (ProfileSchema31==3 && item.Profile31==null) InitializeAgent342(item);
						Players.Add(item);
						num2++;
					}
				}
				if (num2 > 0)
				{
					PrepareStyles();
					foreach (Player item2 in Players.Where((Player player) => player.Opening == null && AgentData.Rows.ContainsKey(player.Id)))
					{
						CaptureOpening(item2, "Выход на рынок");
					}
					if (NewMarket)
					{
						Receive("Службы клуба", "Новые свободные агенты", "Доступны " + num2 + " игроков. Условия перехода можно уточнить на рынке.", Day);
					}
				}
				NewMarket = true;
			}
		}

		public PeriodGame CreateMatch(int home, int[] styles, Player[] goalies, bool homeIce, int seed)
		{
			return CreateMatch(home, Hockey.DefaultOpponent(home), styles, goalies, homeIce, seed);
		}

		public bool CanPlay(int home, int away)
		{
			if (home != away && !Suspended16(home) && !Suspended16(away) && EligibleOfficial(home))
			{
				return EligibleOfficial(away);
			}
			return false;
		}

		public PeriodGame CreateMatch(int home, int away, int[] styles, Player[] goalies, bool homeIce, int seed)
		{
			if (!CanPlay(home, away))
			{
				throw new InvalidOperationException("Для матча нужны разные команды, здоровый вратарь и два полевых у каждой.");
			}
			SideProfile[] array = new SideProfile[2];
			PeriodGame periodGame = new PeriodGame();
			periodGame.Day = Day;
			periodGame.Home = home;
			periodGame.Away = away;
			periodGame.MedicalReview = true;
			periodGame.Seed = seed;
			periodGame.BenchVersion = 1;
			periodGame.LiveModel = true;
			PeriodGame periodGame2 = periodGame;
			periodGame2.RouteModel = true;
			periodGame2.TravelLoad = new double[2];
			for (int i = 0; i < 2; i++)
			{
				int num = periodGame2.TeamAt(i);
				int num2 = styles[i];
				MatchSelection matchSelection = SelectSquad(num, num2, goalies[i]);
                if(matchSelection.Keepers.Length==0 && EmergencyStart88(num))
                    matchSelection.Keepers=new[]{starting88.Single(p=>p.Team==num)};
				array[i] = LineupProfile(num, num2, home, matchSelection,true);
				periodGame2.Systems[i] = num2;
				periodGame2.BenchProfile[i] = HeadProfile(num);
				periodGame2.BenchSkill[i] = Judgement(num, num2);
				periodGame2.Flexibility[i] = HeadFlex(num);
				Player[] keepers = matchSelection.Keepers;
				Player[] array2 = matchSelection.Skaters.ToArray();
				periodGame2.TravelLoad[i] = array2.Select((Player p) => Math.Abs(p.GapAt(home))).DefaultIfEmpty(0.0).Average();
				if (keepers.Length == 0 || array2.Length < 2)
				{
					throw new InvalidOperationException("Для матча клубу нужны вратарь и как минимум два полевых игрока.");
				}
				periodGame2.SpecialFactor[i] = Math.Exp((double)(Staff[num].PowerPlay - Staff[periodGame2.TeamAt(1 - i)].PenaltyKill) / 100.0);
				int num3 = 0;
				int num4 = 0;
				// Rates already reflect the team condition. Only individual deviations affect execution.
				double meanFit418 = Math.Max(.25,array2.Average(x=>x.ActionFit(home)));
				foreach (Player item in array2.Concat(keepers))
				{
					item.PrepareDevelopment();
					bool flag = item.Position == "Вратарь";
					double num5 = (!CompareOnly418) ? (flag ? 1 : item.ActionFit(home)/meanFit418) : item.ActionFit(home);
					BodyEffect body = item.Body;
					periodGame2.Squad.Add(new MatchPlayer
					{
						Fit418 = num5,
						Id = item.Id,
						Name = item.Name,
						Jersey = item.Jersey,
						Side = i,
						Goalie = flag,
						Played = (item == keepers[0]),
						Defender = (item.Position == "Защитник"),
						Order = ((item.Position == "Защитник") ? num4++ : num3++),
						FaceoffRating = !flag && item.Profile31!=null ? item.Profile31.Mark("faceoff") : item.FaceoffRating,
						Pick9 = .45*Estimate9(num,item)+.55*Reading9(num,item,flag?"g_shootout":"shootout"),
						Duel321 = item.Profile31==null ? 0 : item.Profile31.Mark(flag?"g_shootout":"shootout"),
						Read321 = flag && item.Profile31!=null ? item.Profile31.Mark("g_breakaway") : 0,
						Grip321 = flag ? item.Profile31?.Catches : item.Profile31?.Shoots,
						Battle321 = !flag && item.Profile31!=null ? item.Profile31.Mark("puck_battle") : 0,
						Release = num5 * (double)item.Attributes[1],
						PuckControl = num5 * (double)item.Attributes[3],
						Skating = num5 * ((double)item.Attributes[0] + body.Skating),
						Strength = num5 * ((double)item.Attributes[5] + body.Strength),
						Positioning = num5 * ((double)item.Attributes[4] + body.Coverage),
						ReachBonus = body.Reach,
						AccelerationBonus = body.Acceleration,
						LaneReading = (flag ? 0.0 : (num5 * (SeasonReview.LaneReading(item) + (item.Profile31==null ? .35*(item.HockeySense-item.Attributes[4]) : 0)))),
						AttackSkill = num5 * (0.55 * (double)item.Attributes[1] + 0.45 * (double)item.Attributes[2]),
						DefenceSkill = num5 * (0.75 * (double)item.Attributes[4] + 0.25 * ((double)item.Attributes[5] + body.Strength)),
						PowerSkill = SpecialSkill(item, num, true,true),
						KillSkill = SpecialSkill(item, num, false,true),
						ShotSkill = Math.Max(1, (int)Math.Round(num5 * (double)item.Attributes[1])) * ((item.Position == "Защитник") ? 2 : 5),
						PassSkill = 1 + (int)Math.Round(num5 * (double)item.Attributes[2]),
						Support = item.Teamwork,
						Contact = item.Contact,
						Roughness = item.Roughness,
						Discipline = item.Discipline,
						FoulRisk = item.FoulRisk,
						Temper = item.FightTendency,
						Wear = item.Fatigue,
						KeeperRating = (flag ? PreparedKeeper(item, num, num2, home) : 0.0)
					});
				}
			}
			OrientAgreements32(periodGame2);
			periodGame2.ReadPressure = true;
			periodGame2.PressureMovement = true;
			periodGame2.UnitMovement = true;
			periodGame2.DetailedActions = true;
			periodGame2.Spatial = true;
			periodGame2.TrackLocations = true;
			periodGame2.UseShotMatchups = true;
			periodGame2.TiedPace = Calibration.TiedPace * 0.65;
			periodGame2.Rates = new double[2]
			{
				Calibration.Goals(array[0], array[1], homeIce ? 1 : 0),
				Calibration.Goals(array[1], array[0], homeIce ? (-1) : 0)
			};
			SnapshotRelationships(periodGame2);
			periodGame2.BalanceShotOpportunities();
			if(!CompareOnly418) StartUnits418(periodGame2);
			ConfigurePuck82(periodGame2);
			return periodGame2;
		}

		public bool PlayPeriod(PeriodGame match)
		{
			return PlaySlice(match, 1200);
		}

		public bool PlaySlice(PeriodGame match, int seconds, bool watchOvertime = false)
		{
			if (match.Stage != 0 || PendingFixtures)
			{
				return false;
			}
			PeriodGame periodGame = MatchesOn(match.Day).FirstOrDefault(g => g.Home == match.Home || g.Visitors == match.Home || g.Home == match.Visitors || g.Visitors == match.Visitors);
			if (periodGame != null && periodGame != match)
			{
				return false;
			}
			if (periodGame == null)
			{
				if (match.Day != Day || (MatchDays.Contains(Day) && !MatchesOn(Day).Any()))
				{
					return false;
				}
				if (seconds < 5)
				{
					return false;
				}
				Arrive(match);
				Games.Add(match);
			}
			if (!match.Step(seconds, watchOvertime))
			{
				return false;
			}
			if (match.Period == 3)
			{
				FinishPlayedMatch(match);
				TrackCompleted();
			}
			return true;
		}

		private void FinishPlayedMatch(PeriodGame match)
		{
            RegisterPlayoffSub88(match);
			if ((match.Home == Club || match.Visitors == Club) && !MatchDays.Contains(match.Day))
			{
				MatchDays.Add(match.Day);
			}
			foreach (MatchPlayer skater in match.Squad.Where((MatchPlayer p) => p.Played))
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Id == skater.Id;
				Player player = players.FirstOrDefault(predicate);
				int num = match.TeamAt(skater.Side);
				if (player != null && player.Team == num && !player.AppearanceDays.Contains(match.Day))
				{
					player.AppearanceDays.Add(match.Day);
				}
			}
			match.Episodes32=null;
			match.Live418=null;
			RecordBench(match);
			if (match.BenchVersion > 0)
			{
				MatchMood(match);
				ReviewDressingRoom(match);
				MatchLoad(match);
			}
			foreach(var p in match.Squad)p.LoadTactics42(null);
			if (match.MedicalReview)
			{
				ReviewInjuries(match);
			}
			RecordRoles42(match);
			AfterFight(match);
			Log(((match.Stage == 0) ? "Контрольный матч" : (Nhl82.Is(match.Home)?Nhl82.Stage(match.Stage):Lower7(match.Home)?(match.Stage==1?"ВХЛ":"Кубок Петрова"):(match.Stage == 1) ? "КХЛ" : "Кубок Гагарина")) + " · " + Hockey.Clubs[match.Home] + " " + match.Score[0] + ":" + match.Score[1] + " " + Hockey.Clubs[match.Visitors]);
		}

		internal static int StyleLimit(Player p, int style)
		{
            if(p.Detailed341) return Math.Max(40,Math.Min(99,Hockey.Fit(p,style)));
			int num = style + 1;
			string id = p.Id;
			foreach (char c in id)
			{
				num = (num * 31 + c) % 997;
			}
			return Math.Max(40, Math.Min(99, Hockey.Fit(p, style) + num % 13 - 6));
		}

		internal void PrepareStyles()
		{
			foreach (Player item in Players.Where((Player x) => x.Familiarity == null || x.Familiarity.Length != 4))
			{
				item.Familiarity = new double[4];
				for (int num = 0; num < 4; num++)
				{
					item.Familiarity[num] = (double)StyleLimit(item, num) * ((item.Team < 0) ? 0.58 : ((num == ClubStyle(item.Team)) ? 0.85 : 0.62));
				}
			}
		}

		internal double StyleLearning(int t)
		{
			return Measurements.Bound(1.0 + 0.012 * (double)(HeadCommunication(t) - 75) + 0.009 * (double)(Staff[t].Psychology - 75) + 0.005 * (double)(HeadDialogue(t) - 75) + LearningBonus41(t), 0.55, 1.52);
		}

		private void TrainStyles()
		{
			double[] array = new double[Accounts.Length];
			foreach(int t in Offices7)array[t]=StyleLearning(t);
			foreach (Player item in Players.Where((Player x) => x.Team >= 0))
			{
				int num = ClubStyle(item.Team);
				for (int num2 = 0; num2 < 4; num2++)
				{
					double num3 = StyleLimit(item, num2);
					double num4 = ((num2 == num) ? ((item.AppearanceDays.Contains(Day) ? 1.8 : 0.65) * array[item.Team]) : (-0.28));
					item.Familiarity[num2] = Math.Min(num3, Math.Max(0.35 * num3, item.Familiarity[num2] + num4));
				}
			}
		}

		public string FamiliarityText(Player p, int style)
		{
			if (p.Team != Club)
			{
				return "нет наблюдений";
			}
			return p.Familiarity[style]>=80?"уверенно":p.Familiarity[style]>=60?"осваивает":"мало практики";
		}

		// Only for filling missing years in a legacy reserve import.
		private static int[] LegacyNextSkills41(Player p, int year, int[] values)
		{
			int num = Math.Max(0, p.Ceiling - People.Rating(p.Position, values));
			int[] array = new int[values.Length];
			for (int i = 0; i < values.Length; i++)
			{
				double num2 = p.AgingRate(year, i);
				if (num2 > 0.0)
				{
					double num3 = ((p.Team < 0) ? 0.65 : (0.78 + 0.22 * Math.Min(1.0, (double)p.LastSeasonGames / ((p.Position == "Вратарь") ? 30.0 : 45.0))));
					double num4 = 1.0 - 0.7 * (double)p.LastSeasonMissed / 365.0;
					num2 = Math.Min(num, num2) * num3 * num4 * (1.0 - Math.Min(0.35, (double)p.RecoveryLoss * 0.035));
				}
				int num5 = (int)Math.Floor(num2);
				double num6 = (double)(((long)Health.Risk(p.Id + i) * 37L + (long)year * 61L) % 101) / 101.0;
				array[i] = Math.Max(1, Math.Min(99, values[i] + num5 + ((num6 < num2 - (double)num5) ? 1 : 0)));
			}
			return array;
		}

		private void DevelopPlayers()
		{
			foreach (Player item in Players.Concat(Reserve82).Where((Player x) => !x.Retired))
			{
				if(item.Progress33?.LastAge==SeasonYear) continue;
                var log=item.Progress33;
				bool experienced=log==null ? item.LastSeasonGames>=15 :
					log.SecondsK+log.SecondsN84+log.SecondsV+log.SecondsM>=15*60*Development33.NormalMinutes(item.Position);
				AgeSeason33(item);
				if (experienced && item.HockeySense < 96)
				{
					if(item.Profile31!=null)
                    {
                        // The mental skill earned by playing must also survive the next refresh.
                        var profile=item.Profile31;
                        int skill=profile.Find(profile.Goalie?"g_shot_read":"hockey_sense").Index;
                        if(item.Uses343) item.Gain343(skill);
                        else profile.Points[skill]++;
                        Skills341.Refresh(item);
                    }
                    else item.HockeySense++;
				}
			}
		}

		internal string DevelopmentText(Player p)
		{
			string age = p.AgeText344(Date);
			if (p.Team != Club) return age + " · " + IntelNote9(Club,p);
			string observation = p.ReturnDay > Day ? "тренировки приостановлены" :
				p.RehabDays > 0 ? "набирает форму после травмы" :
				p.Progress33?.Year == SeasonYear && (p.Progress33.Appearances+p.Progress33.Practices+p.Progress33.Misses)>0 ? "выходов на лёд за сезон · " + p.Progress33.Appearances :
				"ещё нет наблюдений за сезон";
			return age + " · " + IntelNote9(Club,p) + " · " + observation;
		}

		internal void RegisterInjury(Player p, Injury injury, Random rng)
		{
			p.PrepareDevelopment();
			int num = injury.ReturnDay - injury.Day - 1;
			int num2 = ((p.Team >= 0 && Accounts != null) ? Accounts[p.Team].Medics : 0);
			if (num >= 22)
			{
				double val = 1.0 + (double)(75 - p.NaturalFitness) / 140.0 + 0.012 * (double)Math.Max(0, p.AgeIn(SeasonYear) - 30) + 0.045 * (double)p.RecoveryLoss;
				injury.ReturnDay = injury.Day + 1 + (int)Math.Round((double)num * Math.Max(0.8, val));
				injury.Reconditioning = ((num >= 43) ? 21 : 10);
				if (num >= 43 && rng.NextDouble() < Math.Min(0.68, 0.24 - 0.035 * (double)num2 + 0.012 * (double)Math.Max(0, p.AgeIn(SeasonYear) - 28) + 0.045 * (double)p.RecoveryLoss))
				{
					int num3 = rng.Next(1, 4);
					int ceiling = p.Ceiling;
					p.Ceiling = Math.Max(1, p.Ceiling - num3);
					injury.PotentialLoss = ceiling - p.Ceiling;
                    if(p.Uses343) p.Profile31.Origin341.Lost343+=injury.PotentialLoss;
					p.RecoveryLoss = Math.Min(10, p.RecoveryLoss + 1);
					if (p.Attributes[0] > 1)
					{
						p.Adjust31(0,-1);
						Development33.Mark(p.Log33(SeasonYear),Day,5,0);
					}
					p.Attributes[0] = Math.Max(1, p.Attributes[0] - 1);
					Skills341.Refresh(p);
				}
			}
			if (num2 > 0)
			{
				injury.ReturnDay = injury.Day + 1 + Math.Max(1, (int)Math.Round((double)(injury.ReturnDay - injury.Day - 1) * (1.0 - 0.075 * (double)num2)));
				injury.Reconditioning = (int)Math.Round((double)injury.Reconditioning * (1.0 - 0.15 * (double)num2));
			}
			Rehab63(p,injury);
			p.ReturnDay = injury.ReturnDay;
			p.RehabDays = 0;
			Injuries.Add(injury);
			Changed62(p.Team,p.ReturnDay-Day>=7);
		}

		internal void PrepareMarketOrigins(Career starting)
		{
			Dictionary<string, Player> dictionary = starting.Players.ToDictionary((Player p) => p.Id);
			foreach (Player item in Players.Where((Player p) => p.StartingMarketRating == 0))
			{
				Player value;
				if (!dictionary.TryGetValue(item.Id, out value))
				{
					value = item;
				}
				item.StartingMarketRating = value.Overall;
				item.StartingMarketWage = value.Wage;
				if (item.Signed)
				{
					item.MarketAdjustmentAtSigning = MarketAdjustment(item);
				}
			}
		}

		private void ResetMarketSeason()
		{
			countedSheets = InOrder() ? FirstIndexOnOrAfter(August(SeasonYear)) : 0;
			marketRecords.Clear(); regular41.Clear(); playoffs41.Clear(); tableCount41=-1;
			playoffParticipants.Clear();
		}

		private void ReadNewMarketResults()
		{
			while (countedSheets < Games.Count)
			{
				PeriodGame periodGame = Games[countedSheets++];
				if (periodGame.Day < August(SeasonYear) || periodGame.Stage == 0 || periodGame.Period < 3 || periodGame.Forfeit)
				{
					continue;
				}
				foreach (MatchPlayer item in periodGame.Squad.Where((MatchPlayer s) => s.Played))
				{
					MarketRecord value;
					if (!marketRecords.TryGetValue(item.Id, out value))
					{
						value = (marketRecords[item.Id] = new MarketRecord());
					}
					TrackStats41(periodGame,item);
					value.Games++;
					value.Points += item.Goals + item.Assists;
					value.Saves += item.Saves;
					value.Against += item.Against;
					value.KillSeconds += item.KillSeconds;
					if (periodGame.Stage >= 2)
					{
						int key = periodGame.TeamAt(item.Side);
						HashSet<string> value2;
						if (!playoffParticipants.TryGetValue(key, out value2))
						{
							value2 = (playoffParticipants[key] = new HashSet<string>());
						}
						value2.Add(item.Id);
					}
				}
			}
		}

		private int[] CupYears(Player p)
		{
			IEnumerable<int> enumerable = StartingCups[p.Id].Concat(p.CareerCups);
			CupSeries cupSeries = Series.FirstOrDefault((CupSeries s) => s.Stage == 5);
			HashSet<string> value;
			if (cupSeries != null && playoffParticipants.TryGetValue(cupSeries.Champion(), out value) && value.Contains(p.Id))
			{
				enumerable = enumerable.Concat(new int[1] { SeasonYear + 1 });
			}
			return enumerable.Distinct().ToArray();
		}

		private double MarketReputation(Player p)
		{
			ReadNewMarketResults();
			MarketRecord value;
			marketRecords.TryGetValue(p.Id, out value);
			double num = 0.0;
			MarketRecord value2;
			string[] value3;
			if (p.Position == "Вратарь" && PreviousKeepers.TryGetValue(p.Id, out value2))
			{
				num = value2.Performance(p);
			}
			else if (p.Position != "Вратарь" && PreviousRegular.TryGetValue(p.Id, out value3))
			{
				MarketRecord marketRecord = new MarketRecord();
				marketRecord.Games = int.Parse(value3[7]);
				marketRecord.Points = int.Parse(value3[4]);
				num = marketRecord.Performance(p);
			}
			else if (SeasonReview.For(p.Id) != null)
			{
				num = SeasonReview.For(p.Id).PreviousPerformance(p);
			}
			// The preseason scoring record is already in the calibrated v3 opening grade.
            if(p.Detailed341) num=0;
			double num2 = p.Detailed341 ? 0 : SeasonReview.ScoringPremium(p.Id);
			if (num2 > 0.0)
			{
				num = Math.Max(num, num2);
			}
			if (SeasonYear > 2026)
			{
				num = p.LastSeasonPerformance;
			}
			int num3 = ((value != null) ? value.Games : 0);
			return num * (1.0 - 0.5 * Math.Min(1.0, (double)num3 / 60.0)) + ((value == null) ? 0.0 : value.Performance(p)) + 24 * MarketFactors41(p).Trophies;
		}

		internal void ApplyPlayerModel(bool fresh = false)
		{
			if (PlayerModel036)
			{
				return;
			}
			if (fresh)
			{
				foreach (Player player in Players)
				{
					if(!player.Detailed341) PlayerModel.Rate(player);
				}
			}
			else
			{
				Dictionary<string, Player> dictionary = OpeningBase(0).Players.ToDictionary((Player p) => p.Id);
				foreach (Player player2 in Players)
				{
					if(player2.Detailed341) continue;
					Player value;
					if (!dictionary.TryGetValue(player2.Id, out value))
					{
						if (player2.Id.StartsWith("rookie-"))
						{
							PlayerModel.Prospect(player2);
						}
						continue;
					}
					int[] array = (int[])value.Attributes.Clone();
					int overall = value.Overall;
					PlayerModel.Rate(value);
					for (int num = 0; num < 6; num++)
					{
						player2.Attributes[num] = Math.Max(1, Math.Min(99, player2.Attributes[num] + value.Attributes[num] - array[num]));
					}
					if (player2.HockeySense > 0)
					{
						player2.HockeySense = Math.Max(1, Math.Min(99, player2.HockeySense + value.Attributes[4] - array[4]));
					}
					player2.Overall = People.Rating(player2.Position, player2.Attributes);
					player2.Ceiling = Math.Max(player2.Overall, player2.Ceiling);
					if (player2.StartingMarketRating > 0)
					{
						player2.StartingMarketRating = Math.Max(1, Math.Min(99, player2.StartingMarketRating + value.Overall - overall));
					}
					if (player2.FaceoffRating == 0)
					{
						player2.FaceoffRating = value.FaceoffRating;
					}
					player2.Contact = value.Contact;
					player2.Roughness = value.Roughness;
					player2.FightTendency = value.FightTendency;
					player2.Discipline = value.Discipline;
					player2.Teamwork = value.Teamwork;
				}
			}
			PlayerModel036 = true;
		}

		internal string StyleAdvice(Player p)
		{
			int num = (from i in Enumerable.Range(0, Hockey.Styles.Length)
				orderby (OwnNow27(p)?Hockey.Fit(p,i):EstimatedFit(p, Club, i)) descending, i == Style descending
				select i).First();
			string text = ((p.Position == "Вратарь") ? "" : (new string[4] { " и поддержка партнёров", ", дисциплина и поддержка партнёров", ", контактность и дисциплина", ", дисциплина и поддержка партнёров" })[num]);
			return "По оценке штаба лучше всего подходит «" + Hockey.Styles[num] + "» · " + VisibleFit(p, num) + ". Важны " + Hockey.StyleKeys(p.Position, num) + text + ".";
		}

		internal int Judgement(int team, int style)
		{
			CoachCard coachCard = HeadCard(team);
			int num = ((coachCard == null) ? HeadCommunication(team) : (coachCard.Overall + ChangeOf(coachCard.Name)));
			return Math.Max(40, Math.Min(99, (num + HeadStyle(team, style)) / 2));
		}

		private double CandidateGrade(Player p, int style)
		{
			double num = (double)Judgement(Club, style) / 100.0;
			int num2 = SkillSpan(p);
			double num3 = (double)(Health.Risk(HeadName(Club) + style + p.Id) - 50) / 35.0;
			double num4 = EstimatedFit(p, Club, style);
			double num5 = (double)(FinanceSkill(Club) - 60) / 40.0;
			return ScoutDeviation(p, Club) + (0.7 - 0.35 * num) * (double)Estimate9(Club,p) + (0.3 + 0.35 * num) * num4 + num3 * (1.0 - num) * (double)num2 - num * (0.075 + 0.05 * num5) * (double)MarketWage(p) - (double)Math.Max(0, p.ReturnDay - Day) * 0.2;
		}

		internal void RequestReinforcement()
		{
			CoachMail62();
		}

		internal StaffCandidate ActiveFinancier()
		{
			StaffContract d = StaffDeals.FirstOrDefault((StaffContract x) => x.Club == Club && x.Role == 5 && x.Until > Day);
			if (d != null)
			{
				return Candidates.FirstOrDefault((StaffCandidate x) => x.Name == d.Name);
			}
			return null;
		}

		internal string BudgetOpinion(Player p, int years, int role, int bonus)
		{
			StaffCandidate staffCandidate = ActiveFinancier();
			if (staffCandidate == null)
			{
				return "Нужен финансовый советник. Его можно нанять на рынке штаба.";
			}
			if (p == null || p.Team == Club || p.Retired)
			{
				return "Выберите доступного игрока другого клуба или свободного агента.";
			}
			Talk talk = Talks.FirstOrDefault((Talk x) => x.PlayerId == p.Id && x.Seller == p.Team && x.BlockedUntil == 0);
			int ask = Quote(p, Club, false, years, role, (talk != null && talk.PreviousYears == years && talk.PreviousRole == role) ? talk.WageSteps : 0).Ask;
			int ask2 = Quote(p, Club, true, years, role, (talk != null) ? talk.FeeSteps : 0).Ask;
			double num = 0.035 + (double)(100 - staffCandidate.Skill) * 0.002 + (double)SkillSpan(p) * 0.003 + (double)(100 - ScoutConfidence(Club, p)) * 0.0008;
			double num2 = Math.Max(-0.06, Math.Min(0.04, (double)(EstimatedFit(p, Club, Style) - 80) * 0.004));
			bonus=ContractPolicy42.Signing(bonus);
			int num3 = Cap73(Club) - (int)Math.Ceiling(Limits41(Club,registered:true).Cap/1e6);
			int num4 = Cash[Club] - bonus;
			if (years >= 3 && p.AgeIn(SeasonYear) >= 31)
			{
				num2 -= 0.045 * (double)(staffCandidate.Skill - 60) / 40.0;
			}
			num2 -= 0.025 * FinancialPressure(Club) * (double)(staffCandidate.Skill - 60) / 40.0;
			int num5 = Math.Max(1, (int)Math.Round((double)ask * (0.77 + num2 - num * 0.5)) - bonus / years);
			int num6 = Math.Max(num5, (int)Math.Round((double)ask * (0.77 + num2 + num * 0.5)) - bonus / years);
            int retained=MinimumOffer41(p,Club,years,role);
            num5=Math.Max(num5,retained/5*5);num6=Math.Max(num6,((retained+4)/5)*5);
			int num7 = ((ask2 != 0) ? Math.Max(1, (int)Math.Round((double)ask2 * (0.74 - num * 0.5))) : 0);
			int num8 = Math.Max(num7, (int)Math.Round((double)ask2 * (0.74 + num * 0.5)));
			string text = staffCandidate.Name + " · " + staffCandidate.Skill + "/100 • " + p.Name + "\r\nЗарплата за сезон · " + num5 + "–" + num6 + " млн ₽. " + ((ask2 == 0) ? "Клубу 0 ₽, свободный агент." : ("Клубу разово · " + num7 + "–" + num8 + " млн ₽.")) + "\r\nСрок " + years + " г. · " + Hockey.Roles[role] + ". Под потолком до сделки " + num3 + " млн ₽, в бюджете " + num4 + " млн ₽.\r\n" + AskingTerms(p, years, role) + "\r\nСовместимость " + VisibleFit(p) + ". " + ((Best(p) != null) ? "Учтён отчёт скаута." : "Без отчёта скаута диапазон шире.");
			if (!CanRegister(Club, p))
			{
				return text + "\r\nВ основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			if (p.Position == "Вратарь" && p.Team >= 0 && Players.Count((Player x) => x.Team == p.Team && x.Position == p.Position) == 1)
			{
				return text + "\r\nПонадобится вратарь взамен.";
			}
			if (num3 < num5 || num4 < num7)
			{
				return text + "\r\nСначала освободите место под потолком или обсудите обмен. Не отправляйте предложение.";
			}
			int num9 = Reserve(Club);
			if (num4 - num7 < num9)
			{
				return text + "\r\nСделка затронет резерв " + num9 + " млн ₽. Рассмотрите обмен или меньшую доплату.";
			}
			return text + "\r\nНачните с нижней границы. С учётом бюджета я бы остановился на " + Math.Min(num3, num6) + " игроку и " + Math.Min(num4 - num9, num8) + " клубу (млн ₽).";
		}

		private Terms SwapQuote(Player wanted, Player offered, int required, int steps)
		{
			int minimum=required+RivalPremium(wanted,Club);
			var terms=PriceBand(minimum,wanted.Id+"/"+offered.Id,Club,true,steps);
			terms.Accept=Math.Max(terms.Accept,minimum);
			terms.Ask=Math.Max(terms.Accept,terms.Ask);
			return terms;
		}

		internal string CounterTrade(ClubMessage m, Player get, Player give, int payment)
		{
			if (m == null || !Inbox.Contains(m) || m.Subject != "Предложение обмена" || !string.IsNullOrEmpty(m.Resolution))
			{
				return "Предложение уже закрыто.";
			}
			int seller = Array.IndexOf(Hockey.Clubs, m.Sender);
			if (seller < 0 || Day > m.Day + 5 || !Players.Any((Player p) => p.Id == m.PlayerId && p.Team == Club) || !Players.Any((Player p) => p.Id == m.OfferedId && p.Team == seller))
			{
				Resolve(m, "Обмен потерял силу");
				return m.Resolution;
			}
			if (get == null || give == null || !Players.Contains(get) || !Players.Contains(give) || get.Team != seller || !CanSwap(get, give) || (get.Position != give.Position && Players.Count((Player x) => x.Team == seller && x.Position == get.Position) <= 1))
			{
				return "Проверьте составы, лимит легионеров и потолок зарплат обоих клубов.";
			}
			if ((payment > 0 && payment > Cash[Club]) || (payment < 0 && -(long)payment > Cash[seller]))
			{
				return "Недостаточно денег у плательщика.";
			}
			if (get.Id == m.OfferedId && give.Id == m.PlayerId && payment == 0)
			{
				return CompleteSwap(m);
			}
			if (payment < 0)
			{
				if (RivalPremium(get, Club) > 0)
				{
					return "Клуб не готов доплачивать за усиление конкурента.";
				}
				int num = Math.Max(0,-TradeCase419(get,give).Minimum);
				if(SwapIssue41(get,give,payment)!=null)return "Условия не укладываются в бюджет.";
				if (-payment > num)
				{
					return "Клуб согласен доплатить не больше " + num + " млн ₽. Исходное предложение остаётся в силе.";
				}
				if(Room!=null)return QueueExchange42(Quote42(seller,new[]{get},new[]{give},payment),m).Text;
				Exchange(get, give, payment);
			}
			else
			{
				if(Room!=null)return QueueExchange42(Quote42(seller,new[]{get},new[]{give},payment),m).Text;
				string result = ProposeSwap(get, give, payment);
				if (get.Team != Club)
				{
					return result;
				}
			}
			Resolve(m, "Контрпредложение принято · " + get.Name + " за " + give.Name);
			return m.Resolution;
		}

		internal void ComputerTransfers()
		{
			if (Day % 10 != 7 || !WindowG41(Date))
			{
				return;
			}
			int[] source = Playing16.Where((int t) => !Nhl82.Is(t) && !Managed(t)).ToArray();
			ILookup<int, Player> roster = Players.Where((Player p) => p.Team >= 0 && !Managed(p.Team) && !p.Retired).ToLookup((Player p) => p.Team);
			string[] positions = new string[3] { "Вратарь", "Защитник", "Нападающий" };
			Player[] array = source.SelectMany((int num) => positions.SelectMany(delegate(string pos, int i)
			{
				Player[] source2 = (from x in roster[num]
					where x.Position == pos && x.ReturnDay <= Day
					orderby TradeValue(x, num) descending
					select x).ToArray();
				return from p in source2.Where((candidate,index)=>index>=RoleSlots(pos) || WantsTrade42(candidate))
					where !p.Relief && Day - p.ClubEntryDay >= 28 && !AgentOffers.Any((AgentOffer o) => o.PlayerId == p.Id)
					select p;
			})).ToArray();
			if (Day % 20 == 7 && ExchangeDepth(array))
			{
				return;
			}
			foreach (int team in source.OrderBy((int t) => (t + Accounts.Length - Day / 10 % Accounts.Length) % Accounts.Length))
			{
				Func<Player, bool> predicate = (Player p) => p.Team != team && !Cooling41(p) && CanRegister(team, p) && !Inbox.Any((ClubMessage m) => m.OfferedId == p.Id && string.IsNullOrEmpty(m.Resolution));
				var anon = (from p in array.Where(predicate)
					select new
					{
						P = p,
						Bid = BuyingPrice(p, team),
						Depth = roster[team].Count((Player x) => x.Position == p.Position)
					} into x
					where x.Bid.Available && Payroll(team)+TradeCharge41(team,x.P)<=AiLimit41(team) && x.Depth < ((x.P.Position == "Вратарь") ? 3 : ((x.P.Position == "Защитник") ? 9 : 15)) && x.Bid.Value >= Quote(x.P, team, true, 2, 1, 1).Accept && Cash[team] - x.Bid.Value >= ProtectedFunds(team)
					orderby RecruitmentValue(x.P, team) - (0.055 + 0.0015 * (double)(FinanceSkill(team) - 60)) * (double)x.Bid.Value - 1.6 * (double)x.Depth + (double)((!(x.P.Position == "Вратарь")) ? ((x.P.Position == "Защитник") ? 6 : 16) : 0) descending
					select x).FirstOrDefault();
				if (anon != null)
				{
					Player player = anon.P;
					int team2 = player.Team;
					int value = anon.Bid.Value;
					var move=Begin41("переход",player,team,value,automatic:true);
					PayFee41(move);
					EndPlayerCommitments(player);
					MovePlayer(player, team);
					Finish41(move,player);
					player.ClubEntryDay = Day;
					player.AppearanceDays.Clear();
					player.TrustOwner = (player.TrustCoach = 50);
					player.ReviewFrom = Day;
					player.RoleReview = null;
					Talks.RemoveAll((Talk t) => t.PlayerId == player.Id);
					SwapTalks.RemoveAll((Talk t) => t.PlayerId.Split('/').Contains(player.Id));
					Log("Переход · " + player.Name + " из «" + Hockey.Clubs[team2] + "» в «" + Hockey.Clubs[team] + "» за " + value + " млн ₽. Договор сохранён.");
					break;
				}
			}
		}

		internal void PrepareDirectors()
		{
			if (DirectorsAssigned || Forming23)
			{
				return;
			}
			DirectorsAssigned = true;
			foreach (StaffCandidate p in Candidates.Where((StaffCandidate x) => x.Role == 5 && x.Native >= 0 && !Managed(x.Native) && !Pensioned19(x.Name)))
			{
				List<StaffContract> staffDeals = StaffDeals;
				Func<StaffContract, bool> predicate = (StaffContract d) => d.Name == p.Name || (d.Club == p.Native && d.Role == 5);
				if (!staffDeals.Any(predicate))
				{
					StaffDeals.Add(new StaffContract
					{
						Name = p.Name,
						Role = 5,
						Club = p.Native,
						Previous = 60,
						Until = Day + 730,
						Salary = p.Price
					});
				}
			}
		}

		internal void ReviewDirectors()
		{
			if (Day % 30 != 0)
			{
				return;
			}
			foreach (int team in Playing16.Where((int t) => !Managed(t)))
			{
				List<StaffContract> staffDeals = StaffDeals;
				Func<StaffContract, bool> predicate = (StaffContract d) => d.Club == team && d.Role == 5;
				if (staffDeals.Any(predicate))
				{
					continue;
				}
				StaffCandidate staffCandidate = (from p in Candidates
					where p.Role == 5 && p.Native >= 0 && !Managed(p.Native) && !Pensioned19(p.Name) && Cash[team] >= p.Price + 10 && !StaffDeals.Any((StaffContract d) => d.Name == p.Name)
					orderby p.Native == team descending, p.Skill descending
					select p).FirstOrDefault();
				if (staffCandidate != null)
				{
					Hire232(Computer232(team),staffCandidate,null,Request23(staffCandidate,null,team),Fee23(staffCandidate,null,team),true);
				}
			}
		}

		internal int FinanceSkill(int team)
		{
			StaffContract d = StaffDeals.FirstOrDefault((StaffContract x) => x.Club == team && x.Role == 5 && x.Until > Day);
			if (d == null)
			{
				return 60;
			}
			StaffCandidate staffCandidate = Candidates.FirstOrDefault((StaffCandidate p) => p.Role == 5 && p.Name == d.Name);
			if (staffCandidate != null)
			{
				return staffCandidate.Skill;
			}
			return 60;
		}

		internal int ScoutSkill(int team, string position)
		{
			var staff = team == Club ? Scouts : AiDeskFor36(team)?.Scouts;
			if (staff == null)
				return RecruitmentStaff.Rating(team, position == "Вратарь" ? 3 : position == "Защитник" ? 2 : 1);
			int best = 55, active = 0;
			foreach (var contract in staff)
			{
				if (contract.ThroughDay <= Day || !ScoutDirectory36.TryGetValue(contract.Name, out var s)) continue;
				active++;
				best = Math.Max(best, s.Accuracy + (s.Position == position ? 4 : 0));
			}
			return Math.Min(97, best + Math.Max(0, active - 1));
		}

		internal int ScoutConfidence(int buyer, Player p)
		{
			Band9(buyer,p,out int lo,out int hi);
			return Math.Max(15,Math.Min(95,100-3*(hi-lo)));
		}

		internal double ScoutDeviation(Player p, int buyer)
		{
			return 0; // the error is already in the club observation
		}

		internal double FinancialPressure(int team)
		{
			return Math.Max(0.0, Math.Min(1.0, (double)(140 - (Cap73(team) - Payroll(team))) / 140.0));
		}

		internal int BidFor(Player p, int buyer, double margin)
		{
			var choice=Assess419(buyer,null,p);
            return PurchaseBid419(p,buyer,-choice.Required,margin);
		}

		internal int ProtectedFunds(int buyer)
		{
			return Reserve(buyer) + (int)Math.Round(FinancialPressure(buyer) * 8.0);
		}

		internal double FutureValue(Player p, int buyer)
		{
			int num = p.AgeIn(SeasonYear);
			if (num > 24 || num < 16)
			{
				return 0.0;
			}
			return Math.Min(4,Observe41(p,buyer).ExpectedGain*.25);
		}

		internal Fixture NextStop(int team)
		{
			Fixture fixture = Fixtures7(team,SeasonYear).FirstOrDefault((Fixture f) => (f.Day > Day || (PendingFixtures && f.Day == Day)) && (f.Home == team || f.Away == team));
			if (fixture != null)
			{
				return fixture;
			}
			if(Nhl82.Is(team))return NhlNextCup82(team);
			if(World73 && Lower7(team))
            {
                var match=NextCup73(team);
                return match==null?null:new Fixture{Day=match.Day,Home=Registry7.VSlot(match.Home),Away=Registry7.VSlot(match.Away)};
            }
			CupSeries cupSeries = Series.FirstOrDefault((CupSeries x) => x.Champion() < 0 && (x.Home == team || x.Away == team));
			if (cupSeries == null)
			{
				return null;
			}
			Fixture fixture2 = new Fixture();
			fixture2.Day = cupSeries.NextDay();
			fixture2.Home = cupSeries.Venue();
			fixture2.Away = ((cupSeries.Venue() == cupSeries.Home) ? cupSeries.Away : cupSeries.Home);
			return fixture2;
		}

		internal static int OvernightVenue(int team, int from, Fixture next, int day)
		{
			if (next == null || next.Home == team)
			{
				return team;
			}
			int num = next.Day - day;
			if (num <= 2)
			{
				return next.Home;
			}
			if (from != team && num <= 4 && LeagueData.Distance(from, next.Home) < 0.8 * (LeagueData.Distance(from, team) + LeagueData.Distance(team, next.Home)))
			{
				return next.Home;
			}
			return team;
		}

		private void PlanTrip(int team)
		{
			Player[] array = Players.Where((Player p) => p.Team == team && p.ReturnDay <= Day + 1).ToArray();
			if (array.Length == 0)
			{
				return;
			}
			int key = (from x in array
				group x by x.Origin into g
				orderby g.Count() descending
				select g).First().Key;
			int num = OvernightVenue(team, key, NextStop(team), Day);
			RoadNight(team, num);
			Player[] array2 = array;
			foreach (Player player in array2)
			{
				double roadFatigue = player.RoadFatigue;
				double num3 = LeagueData.Distance(player.Origin, num);
				player.Relocate(num);
				if (!(num3 < 400.0))
				{
					double val = (player.RoadFatigue - roadFatigue) * (new double[3] { 0.0, 0.25, -0.22 })[Accounts[team].Transport];
					val = Math.Min(val, 100.0 - player.Fatigue);
					player.RoadFatigue = Math.Max(0.0, player.RoadFatigue + val);
					player.Fatigue = Math.Max(0.0, player.Fatigue + val);
				}
			}
			if (key != num && LeagueData.Distance(key, num) > 5.0)
			{
				RecordTrip(team, key, num);
			}
		}

		private void RenewRosters()
		{
			Player[] array = Players.Where((Player player2) => !player2.Retired).ToArray();
			foreach (Player p in array)
			{
				int num2 = p.AgeIn(SeasonYear);
				if (num2 < 35 || p.Team < 0)
				{
					continue;
				}
				double val = 0.06 * (double)(num2 - 35) - 0.007 * (double)(p.NaturalFitness - 72) - 0.012 * (double)(p.Overall - 76) + 0.025 * (double)p.RecoveryLoss;
				Random random = new Random(BargainingSeed + SeasonYear * 457 + StringSeed(p.Id));
				if (num2 < 46 && random.NextDouble() >= Math.Max(0.0, Math.Min(0.92, val)))
				{
					continue;
				}
				if (p.Team >= 0)
				{
					int team = p.Team;
					if (Players.Count((Player x) => x.Team == team && !x.Retired && x.Position == p.Position) <= RoleSlots(p.Position))
					{
						Player player = (from x in Farm
							where x.Team == team && x.Position == p.Position && x.WaiverUntil == 0 && x.ReturnDay <= Day
							orderby Estimate9(team,x) descending
							select x).FirstOrDefault();
						if (player != null)
						{
							RetirePro(p);
							Recall(player,automatic:true);
							continue;
						}
					}
				}
				RetirePro(p);
			}
			PrepareStyles();
		}

		private static int StringSeed(string text)
		{
			int num = 17;
			foreach (char c in text)
			{
				num = num * 31 + c;
			}
			return num;
		}

		internal static PeriodGame ReadOfficial(byte[] bytes)
		{
			if (Saves.IsSheet41(bytes)) return Saves.ReadOfficial41(bytes);
			using (MemoryStream stream = new MemoryStream(bytes))
			{
				using (GZipStream stream2 = new GZipStream(stream, CompressionMode.Decompress))
				{
					return (PeriodGame)SheetSerializer.Deserialize(stream2);
				}
			}
		}

		internal void RestoreCalendar()
		{
            PeriodGame[] decoded=null;
            // HM45/46 store independent, immutable HS41 sheets. Decode only
            // their match bodies here. Attach in the original order below.
            if(ClosedCalendarG1==null && ImportedCurrent!=null &&
                OfficialSheets.Count>=24 && OfficialSheets.All(Saves.IsSheet41))
            {
                decoded=new PeriodGame[OfficialSheets.Count];
                try
                {
                    System.Threading.Tasks.Parallel.For(0,decoded.Length,
                        new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism=4 },
                        i=>decoded[i]=Saves.ReadOfficial41(OfficialSheets[i]));
                }
                catch(AggregateException error)
                {
                    throw new InvalidDataException("Не удалось восстановить протоколы календаря.",error.GetBaseException());
                }
            }
			for (int sheetIndex = 0; sheetIndex < OfficialSheets.Count; sheetIndex++)
            {
                byte[] officialSheet = OfficialSheets[sheetIndex];
                PeriodGame periodGame = decoded==null?ReadCalendarGameG1(sheetIndex, officialSheet):decoded[sheetIndex];
                if (!Saves.IsSheet41(officialSheet))
                    OfficialSheets[sheetIndex] = officialSheet = Saves.PackOfficial41(periodGame);
				periodGame.ArchivedSheet = officialSheet;
				if (periodGame.Day < August(SeasonYear))
				{
					periodGame.ParkReplay();
				}
				Games.Add(periodGame);
			}
			if (!HasCalendar && Day >= Fixture.Regular[0].Day)
			{
				Career career = New(Club);
				career.BargainingSeed = BargainingSeed;
				while (career.Day < Day)
				{
					career.Advance();
				}
				Games.AddRange(career.Games.Where((PeriodGame m) => m.Stage != 0));
				OfficialSheets = career.OfficialSheets;
				ClosedYears = career.ClosedYears;
                CurrentImpact = career.CurrentImpact;
                ImportedCurrent = career.SeasonMatches(career.SeasonYear).ToList();
                career.PrepareResults();
                CurrentBlocks.AddRange(career.CurrentBlocks);
				Series = career.Series;
				SeasonYear = career.SeasonYear;
				PastSeasons = career.PastSeasons;
				Log("В старой карьере восстановлены сыгранные туры с начала сезона. Нагрузка за прошлые даты повторно не начислялась.");
			}
			HasCalendar = true;
			Games = Games.OrderBy((PeriodGame m) => m.Day).ToList();
			RestoreSeasons();
			while (Day >= August(SeasonYear + 1))
			{
				OpenNewSeason(false);
			}
		}

		internal TableRow[] Standings(int year = 0)
		{
			TableRow[] array = Khl7(year).Select((int t) => new TableRow
			{
				Club = t, West=West7(t,year),
				DrawLot = new Random(BargainingSeed + t * 7919).Next()
			}).ToArray();
			var byId=array.ToDictionary(x=>x.Club);
			foreach (PeriodGame item in from g in SeasonMatches((year == 0) ? SeasonYear : year)
				where g.Stage == 1 && g.MatchPoints!=null && !Nhl82.Is(g.Home)
				select g)
			{
				for (int num = 0; num < 2; num++)
				{
					TableRow tableRow = byId[item.TeamAt(num)];
					tableRow.Played++;
					tableRow.Points += item.MatchPoints[num];
					tableRow.For += item.Score[num];
					tableRow.Against += item.Score[1 - num];
					if (item.Score[num] > item.Score[1 - num])
					{
						if (item.Shootout)
						{
							tableRow.Shootouts++;
						}
						else if (item.OvertimeSeconds > 0)
						{
							tableRow.Overtime++;
						}
						else
						{
							tableRow.Wins++;
						}
					}
				}
			}
			return (from r in array
				orderby r.Points descending, r.Wins descending, r.Overtime descending, r.Shootouts descending, r.For - r.Against descending, r.For descending, r.DrawLot
				select r).ToArray();
		}

		private void AddRound(int stage, IEnumerable<int> ordered, int first)
		{
			int[] array = ordered.ToArray();
			for (int i = 0; i < array.Length / 2; i++)
			{
				Series.Add(new CupSeries
				{
					Stage = stage,
					Home = array[i],
					Away = array[array.Length - 1 - i],
					FirstDay = first
				});
			}
		}

		internal static string StageName(int stage)
		{
			return (new string[6] { "Контрольные", "Регулярный чемпионат", "1/8 финала", "Четвертьфинал", "Полуфинал", "Финал" })[stage];
		}

		private async Task PlayLeagueDay(OfficialViewer viewer)
		{
			Fixture[] schedule = Schedule(SeasonYear);
			if (Day < schedule[0].Day)
			{
				return;
			}
			foreach (Fixture f in schedule.Where((Fixture x) => x.Day == Day))
			{
				if (MatchesOn(Day).Any(g=>g.Home==f.Home || g.Visitors==f.Home ||
                    g.Home==f.Away || g.Visitors==f.Away)) continue;
				await OfficialMatch(1, f.Home, f.Away, viewer);
			}
			if (Day < schedule.Last().Day)
			{
				return;
			}
			if (Series.Count == 0)
			{
				int[] source = (from r in Standings()
					select r.Club).ToArray();
				bool[] array = new bool[2] { true, false };
				foreach (bool west in array)
				{
					int count=Calendar7.PerSide16(source.Length);
                    AddRound(count==8?2:3, source.Where((int t) => West7(t) == west).Take(count), Day + 3);
				}
			}
			foreach (CupSeries series in Series.Where(s=>s.Champion()<0 && s.NextDay()==Day).ToArray())
            {
                int home=series.Venue();
                int away=home==series.Home?series.Away:series.Home;
                if(Reserved7(home)){series.FirstDay++;continue;}
                if(!World73){
                    CoverGoal(home);CoverGoal(away);
                    if(!EligibleOfficial(home)&&!EligibleOfficial(away)){series.FirstDay++;continue;}
                }
                var m=await OfficialMatch(series.Stage,home,away,viewer);
                series.Winners.Add(m.Score[0]>m.Score[1]?home:away);
                if(series.Stage==5 && series.Champion()>=0){
                    SettleExtras41(true,series.Champion());
                    Close5();
                }
            }
            int stage = Series.Max((CupSeries s) => s.Stage);
			CupSeries[] round = Series.Where((CupSeries s) => s.Stage == stage).ToArray();
			if (stage < 5 && round.All((CupSeries s) => s.Champion() >= 0))
			{
				HashSet<int> hashSet = new HashSet<int>(round.Select((CupSeries s) => s.Champion()));
				AddRound(stage + 1, (from r in Standings()
					select r.Club).Where(hashSet.Contains), Day + 3);
			}
		}

		private async Task<PeriodGame> OfficialMatch(int stage, int home, int away, OfficialViewer viewer)
		{
			int seed = BargainingSeed + Day * 7919 + home * 193 + away * 499 + stage * 65537;
			PeriodGame g = new PeriodGame
			{
				Day = Day,
				Home = home,
				Away = away,
				Stage = stage,
				Seed = seed,
				Period = 3
			};
            string homeIssue=null,awayIssue=null;
            bool domestic=World73 && !Nhl82.Is(home);
            if(domestic){homeIssue=CheckSide15(home);awayIssue=CheckSide15(away);}
			else if(!Nhl82.Is(home)){ CoverGoal(home); CoverGoal(away); }
			else { BeforeGame88(home,stage,seed); BeforeGame88(away,stage,seed); }
            if(!domestic){homeIssue=MatchIssue15(home,stage);awayIssue=MatchIssue15(away,stage);}
            bool homeReady=homeIssue==null && (domestic || CanStart88(home,stage));
            bool awayReady=awayIssue==null && (domestic || CanStart88(away,stage));
            bool mine = home == Club || away == Club;
            PeriodGame Lineup(string goalieId)
            {
                var starters=new Player[2];
                if(Room!=null)
                {
                    starters[0]=ManagerGoalie(home);
                    starters[1]=ManagerGoalie(away);
                }
                else if(mine)
                    starters[home==Club?0:1]=Players.FirstOrDefault(p=>p.Id==goalieId && p.Team==Club &&
                        p.Position=="Вратарь" && p.ReturnDay<=Day);
                return OfficialLine88(home,away,new[]{SystemFor(home),SystemFor(away)},starters,seed,stage);
            }
            PeriodGame initial=null;
            if(homeReady && awayReady && Nhl82.Is(home) && stage>0)
            {
                initial=Lineup(NextStartingGoalie);
                homeIssue=MatchIssue15(home,stage,initial);
                awayIssue=MatchIssue15(away,stage,initial);
                homeReady=homeIssue==null;
                awayReady=awayIssue==null;
            }
            if(homeReady && awayReady)
            {
                PeriodGame CheckedLine(string id)
                {
                    if(initial!=null && id==NextStartingGoalie)return initial;
                    var line=Lineup(id);
                    var issue=domestic?KhlProtocol9(home,line)??KhlProtocol9(away,line):
                        MatchIssue15(home,stage,line)??MatchIssue15(away,stage,line);
                    if(issue!=null)throw new InvalidOperationException(issue);
                    return line;
                }
                g=mine && viewer!=null?await viewer(CheckedLine):CheckedLine(NextStartingGoalie);
				Arrive(g);
				while (g.NextPeriod())
				{
				}
				Games.Add(g);
				FinishPlayedMatch(g);
			}
			else
			{
				RecordShortage88(g);
                int num=homeReady?0:awayReady?1:-1;
                // Resolve the replay before the result, standings and archived sheet are written.
                if(num<0 && Nhl82.Is(home) && stage>1 && NhlBracket82(SeasonYear).Any(s=>
                    s.Stage==stage && s.Retried16 && s.NextDay()==Day && s.Venue()==home && (s.Home==away || s.Away==away)))
                {
                    int higher=NhlStandings82().First(x=>x.Club==home || x.Club==away).Club;
                    num=higher==home?0:1;
                    string note="НХЛ · повторный двойной недопуск. Техническая победа по месту в регулярном чемпионате · "+Hockey.Clubs[higher]+".";
                    g.Events.Add(note); Log(note);
                }
                if(domestic){
                    num=Technical15(home,away,stage>1,homeIssue,awayIssue,out var reason);
                    g.Events.Add("Технический результат · "+reason);
                    Log("КХЛ · "+reason);
                }
				g.Forfeit = true;
				g.MatchPoints = new int[2];
				if (num >= 0)
				{
					g.Score[num] = 5;
					g.MatchPoints[num] = 2;
				}
				g.Regulation = (int[])g.Score.Clone();
                if(!domestic && !homeReady)Denied15(g,home,homeIssue);
                if(!domestic && !awayReady)Denied15(g,away,awayIssue);
				Games.Add(g);
				Log("Технический результат · " + Hockey.Clubs[home] + " " + g.Score[0] + ":" + g.Score[1] + " " + Hockey.Clubs[away]);
			}
            Complete88(g);
			SettleGate(g);
			if(!Nhl82.Is(home))ForManagers(()=>PlayedForAwards(g));
			RecordGame5(g);
			if (home == Club || away == Club)
			{
				NextStartingGoalie = null;
			}
			if (Room != null) FinishManagerGame(g);
            if(g.Stage!=0){ g.ArchivedSheet = Saves.PackOfficial41(g);
                OfficialSheets.Add(g.ArchivedSheet); }
            TrackCompleted();
            g.ParkReplay();
            return g;
		}

		private bool EligibleOfficial(int team)
		{
			IEnumerable<Player> source = World73 && Lower7(team)?Eligible73(team).Where(p=>p.ReturnDay<=Day):
                Players.Where((Player p) => p.Team == team && !p.Retired && p.ReturnDay <= Day);
			if (EmergencyStart88(team) || source.Any((Player p) => p.Position == "Вратарь"))
			{
				return source.Where((Player p) => p.Position != "Вратарь").Select(ForeignQuota.Key).Distinct()
					.Take(2)
					.Count() == 2;
			}
			return false;
		}

		internal void CaptureOpening(Player p, string source)
		{
			p.Opening = new SeasonStart
			{
				Year = SeasonYear,
				Day = Day,
				Team = p.Team,
				Source = source,
				Rating = p.Overall,
				Wage = p.Wage,
				MarketWage = MarketWage(p),
				Fee = ClubFee(p),
				Skills = (int[])p.Attributes.Clone()
			};
			p.Opening.RecordBody(p, Day);
			ObserveStart9(p);
		}

		internal void CaptureSeason()
		{
			foreach (Player item in from p in Players.Concat(Farm).Concat(Reserve82)
				where !p.Retired
				select p)
			{
				CaptureOpening(item, "Старт сезона");
			}
		}

		internal void RestoreProgress()
		{
			Dictionary<string, Player> dictionary = null;
			foreach (Player item in Players.Where((Player p) => !p.Retired))
			{
				SeasonStart opening = item.Opening;
				if (opening != null && opening.WeightKg <= 0.0)
				{
					opening.RecordBody(item, Day);
				}
				if (opening != null && opening.Year == SeasonYear && opening.Skills != null && opening.Skills.Length == 6 && opening.Day <= Day)
				{
					continue;
				}
				if (SeasonYear == 2026 && Day > 0)
				{
					if (dictionary == null)
					{
						dictionary = New(Club).Players.ToDictionary((Player x) => x.Id);
					}
					Player value;
					if (dictionary.TryGetValue(item.Id, out value))
					{
						item.Opening = value.Opening;
						item.Opening.Source = "По стартовой базе";
						continue;
					}
				}
				CaptureOpening(item, (Day == August(SeasonYear)) ? "Старт сезона" : "С обновления");
			}
		}

		internal ProgressRow Progress(Player p)
		{
			if (p == null || p.Team != Club || p.Retired)
			{
				return null;
			}
			if (p.Opening == null || p.Opening.Year != SeasonYear)
			{
				CaptureOpening(p, "С первого наблюдения");
			}
			ProgressRow progressRow = new ProgressRow();
			progressRow.P = p;
			progressRow.Start = p.Opening;
            var series=TrendView428(p).Seasons[0].Points;
            var first=progressRow.First428=series.First();
            var last=progressRow.Last428=series.Last();
            progressRow.StartBand9=first.At(0);
            progressRow.CurrentBand9=last.At(0);
            progressRow.EstimateChange9=last.Low[0]-first.Low[0];
            progressRow.Last9=p.Attributes;
            progressRow.Initial9=Enumerable.Range(1,6).Select(i=>(int)first.Low[i]).ToArray();
            progressRow.Fee = last.Unit==1?last.Price:0;
			progressRow.Market = MarketWage(p);
			return progressRow;
		}

		internal ProgressRow[] ClubProgress()
		{
			return Players.Where((Player p) => !p.Retired && p.Team == Club).Select(Progress).ToArray();
		}

		internal void ReviewStartingSkills()
		{
			ReviewStartingDefence();
			if (Season2025Reviewed)
			{
				return;
			}
			foreach (Player player in Players)
			{
				SeasonReview seasonReview = SeasonReview.For(player.Id);
				if (seasonReview != null)
				{
					seasonReview.Apply(player);
				}
			}
			Season2025Reviewed = true;
		}

		internal int ChangeOf(string name)
		{
			StaffRecord staffRecord = StaffRecords.Find((StaffRecord x) => x.Name == name);
			if (staffRecord != null)
			{
				return staffRecord.Delta;
			}
			return 0;
		}

		internal int Grade(StaffCandidate p)
		{
			CoachCard coachCard = ((p.Role == 0) ? CoachCard.Find(p.Name) : null);
			return Math.Max(45, Math.Min(99, ((coachCard == null) ? p.Skill : coachCard.Overall) + ChangeOf(p.Name)));
		}

		internal string Evaluation(StaffCandidate p)
		{
			StaffRecord staffRecord = StaffRecords.Find((StaffRecord r) => r.Name == p.Name);
			return ((p.FromId == null) ? "" : ("Бывший игрок · " + ((p.ReadyYear > SeasonYear) ? "завершит стажировку в " : "завершил стажировку в ") + p.ReadyYear + ". ")) + ((staffRecord == null || staffRecord.LastYear == 0) ? "" : (staffRecord.LastYear + " · " + staffRecord.LastReview + " · изменение " + ProgressRow.Signed(staffRecord.LastChange) + " · стаж " + staffRecord.Years + " сез."));
		}

		internal void RestoreStaff040()
		{
			StaffContract[] array = StaffDeals.ToArray();
			foreach (StaffContract d in array)
			{
				IEnumerable<StaffCandidate> peopleMarket = PeopleMarket;
				Func<StaffCandidate, bool> predicate = (StaffCandidate s) => s.Name == d.Name;
				if (peopleMarket.Any(predicate))
				{
					continue;
				}
				StaffCandidate staffCandidate = Candidates.FirstOrDefault((StaffCandidate c) => c.Native == d.Club && c.Role == d.Role && !Pensioned19(c.Name) && !StaffDeals.Any((StaffContract x) => x.Name == c.Name));
				if (staffCandidate != null)
				{
					d.Name = staffCandidate.Name;
					SetStaffValue(d.Role, d.Club, Grade(staffCandidate));
				}
				else
				{
					EndStaffContract(d);
					SetStaffValue(d.Role, d.Club, 70);
				}
			}
		}

		internal double CoachDevelopment(int team, Player p)
		{
			return TeachingGrade41(TeachingStaff41(team), p, team);
		}

		internal void EvaluateStaff()
		{
			PreviousRanks = Standings().Select(x => x.Club).ToArray();
			var observations = StaffRecords.SelectMany(r => r.Work18).ToArray();
			foreach (var p in PeopleMarket.Where(x => x.Role >= 0 && x.Role < 5 && !x.Name.Contains(" · ")).ToArray())
			{
				var job = StaffDeals.FirstOrDefault(x => x.Name == p.Name);
				var r = StaffRecords.Find(x => x.Name == p.Name);
				if (r == null && (job != null || p.FromId != null ||
					p.Origin != null && MarketOrigin(p) != "Свободен" && MarketOrigin(p) != StaffPool18.Break))
					continue;
				if (r == null) StaffRecords.Add(r = new StaffRecord { Name = p.Name, Joined = SeasonYear });
				// Former players without pro work are evaluated by the school / career path.
				if (r.LastYear == SeasonYear || p.FromId != null && r.Games == 0 && r.Work18.Count == 0 && job == null)
					continue;
				int before = Grade(p);
				int change = AnnualChange18(r, p, job, observations);
				ApplySpecialties9(p, r, ref change);
				if (change > 0 && p.CoachCap9 > 0) change = Math.Min(change, Math.Max(0, p.CoachCap9 - before));
				change = Math.Max(45 - before, Math.Min(99 - before, change));
				// Preserve already earned growth in a slot imported from G9 or a school.
				r.Delta = Math.Max(-18, Math.Min(Math.Max(15, r.Delta), r.Delta + change));
				r.LastYear = SeasonYear;
				r.LastChange = Grade(p) - before;
				r.Trend18.Add(SeasonYear + " · " + Grade(p) + " (" + ProgressRow.Signed(r.LastChange) + ")");
				if (r.Trend18.Count > 4) r.Trend18.RemoveAt(0);
				if (job == null) continue;
				SetStaffValue(job.Role, job.Club, Grade(p));
				if (Managed(job.Club))
					MailTo(job.Club, "Правление", "Итоги работы штаба", p.Name + " · " + Evaluation(p) +
						". Рейтинг " + Grade(p) + ".\r\n" + ForecastNote18(r,job.Club), Day);
			}
			ClearWork18();
		}

		internal static double CoachingBasis344(Player p) =>
			(23 * p.Teamwork + 22 * p.Discipline + 20 * p.HockeySense) / 65.0;

		internal void RetirePro(Player p)
		{
			if (p == null || p.Retired) return;
			int letter = p.Letter64;
			p.FreeFrom19 = p.ReviewFree19 = p.Search9 = p.SearchStop9 = p.BreakUntil9 = 0;
			var retirement=p.Team>=0 && !p.JuniorRights ? Begin41("завершение карьеры",p,-1,automatic:true) : null;
			if(retirement!=null)Leave41(p);
			else if(!Transactions41.Any(x=>x.Day==Day && x.Player==p.Id && x.Kind=="завершение карьеры"))
				Route5(p,"завершение карьеры",p.Team,-1,p.InSystem?History5.Farm(p.AffiliateId,p.Team):"Свободный агент","Завершил карьеру",p.InSystem?History5.V:null,null,"Игрок");
			EndPlayerCommitments(p);
			p.Retired = true;
			p.Team = -1;
			p.Signed = false;
			p.Years = 0;
			p.Relief = false;
			AgentOffers.RemoveAll((AgentOffer o) => o.PlayerId == p.Id);
			Talks.RemoveAll((Talk o) => o.PlayerId == p.Id);
			Forget26(p.Id);
			if(retirement!=null)Finish41(retirement,p);
			Retirements++;
			Log(p.Name + " завершил игровую карьеру.");
			StartIntern9(p,letter);
		}

		internal void ContinueGenerated(Player p, int former = -1)
		{
			// Expiry alone neither restores old rights nor ends a playing career.
			if (p == null || p.Retired || p.Signed || p.Team >= 0 || p.InSystem || p.JuniorRights ||
				p.Holder9 > 0 || p.Search9 > 0 || !Players.Contains(p) || !Alumnus9(p)) return;
			SetSearch9(p);
		}

		internal void RebuildDepartments()
		{
			foreach (int t in Playing16.Where((int num) => !Managed(num)))
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Team == t && p.Position == "Вратарь" && Estimate9(t,p) >= 80;
				bool goalieNeed = !players.Any(predicate);
				int budget = Cash[t] - Reserve(t);
				StaffCandidate staffCandidate = (from p in PeopleMarket
					where p.Role >= 1 && p.Role <= 4 && !p.Name.Contains(" · ") && p.Price <= budget && !StaffDeals.Any((StaffContract d) => d.Name == p.Name || (d.Club == t && d.Role == p.Role && d.Until > Day + 1))
					where Grade(p) >= StaffValue(p.Role, t) + ((p.FromId != null) ? 1 : 2)
					orderby (double)(Grade(p) - StaffValue(p.Role, t)) - (double)p.Price * 0.22 + (double)((p.FromId != null) ? 2 : 0) + (double)((p.Role == 3 && goalieNeed) ? 4 : 0) descending
					select p).FirstOrDefault();
				if (staffCandidate != null)
				{
					Hire232(Computer232(t),staffCandidate,null,Request23(staffCandidate,null,t),Fee23(staffCandidate,null,t),true);
				}
			}
		}

		private StaffCandidate Head(int team)
		{
			StaffContract deal = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == team && d.Role == 0);
			if (deal != null)
			{
				return deal.Name == null ? null : StaffAtPostV2(deal);
			}
			return null;
		}

		public string HeadName(int team)
		{
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate != null)
			{
				return staffCandidate.Name;
			}
			return "Исполняющий обязанности";
		}

		public int HeadProfile(int team)
		{
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate != null)
			{
				return staffCandidate.Profile;
			}
			if (team != 0 && team != 3)
			{
				return 1;
			}
			return 0;
		}

		public int HeadFlex(int team)
		{
			var p=Head(team);
			return p==null?65:BenchSkill9(p,5);
		}

		public int HeadCommunication(int team)
		{
			var p=Head(team);
			return p==null?70:BenchSkill9(p,2);
		}

		public int HeadStyle(int team, int style)
		{
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate != null)
			{
				return Math.Min(99, staffCandidate.StyleRating(style) + ChangeOf(staffCandidate.Name));
			}
			return 70;
		}

		private int StaffValue(int role, int team)
		{
			ClubStaff clubStaff = Staff[team];
			switch (role)
			{
			default:
				return clubStaff.Psychology;
			case 3:
				return clubStaff.Goalkeeping;
			case 2:
				return clubStaff.PenaltyKill;
			case 1:
				return clubStaff.PowerPlay;
			}
		}

		private void SetStaffValue(int role, int team, int value)
		{
			ClubStaff clubStaff = Staff[team];
			switch (role)
			{
			case 1:
				clubStaff.PowerPlay = value;
				break;
			case 2:
				clubStaff.PenaltyKill = value;
				break;
			case 3:
				clubStaff.Goalkeeping = value;
				break;
			case 4:
				clubStaff.Psychology = value;
				break;
			}
		}

		internal string SignStaff(StaffCandidate candidate)
		{
			if(candidate==null)return "Специалист недоступен.";
			return Hire232(Local232(),candidate,null,Request23(candidate,null),Fee23(candidate,null),true).Text;
		}

		private void ExpireStaff()
		{
			ReviewBench();
			StaffContract[] array = StaffDeals.Where((StaffContract x) => x.Until <= Day).ToArray();
			foreach (StaffContract staffContract in array)
			{
				SetStaffValue(staffContract.Role, staffContract.Club, staffContract.Previous);
				if(Managed(staffContract.Club)) AsManager(staffContract.Club,()=> {
					EndStaffContract(staffContract);
					if(Room!=null) Receive("Кадровая служба","Контракт завершён",staffContract.Name+" · "+StaffCandidate.Roles[staffContract.Role],Day);
				});
				else EndStaffContract(staffContract);
				if(Pension19For(NamedStaff41(staffContract.Name)) && Managed(staffContract.Club))
					AsManager(staffContract.Club,()=>Receive("Кадровая служба","Завершение карьеры",staffContract.Name+" уходит на пенсию. Повторный найм недоступен.",Day));
				Log(Hockey.Clubs[staffContract.Club] + ": контракт " + staffContract.Name + " завершён. Обязанности принимает штатный специалист.");
			}
			ReviewDirectors();
		}

		internal void PrepareStaffMarket()
		{
			PrepareDirectors();
			int first = (StaffMarketReady ? Math.Max(4, StaffClubs) : 0);
			if (first >= Hockey.OpeningClubs.Length)
			{
				return;
			}
			foreach (StaffCandidate p in Candidates.Where((StaffCandidate x) => x.Native >= first && x.Role != 5 && !Pensioned19(x.Name)))
			{
				List<StaffContract> staffDeals = StaffDeals;
				Func<StaffContract, bool> predicate = (StaffContract d) => d.Role == p.Role && d.Club == p.Native;
				if (!staffDeals.Any(predicate))
				{
					StaffDeals.Add(new StaffContract
					{
						Name = p.Name,
						Role = p.Role,
						Club = p.Native,
						Previous = 70,
						Until = Day + 730
					});
				}
			}
			StaffMarketReady = true;
			StaffClubs = Hockey.OpeningClubs.Length;
		}

		internal int AskFee(StaffCandidate p, StaffContract deal)
		{
			return Math.Max(2, (int)Math.Ceiling((double)p.Price * (0.65 + (double)Math.Min(730, Math.Max(0, deal.Until - Day)) / 365.0)));
		}

		internal string TransferStaff(StaffCandidate p, int seller, int fee, decimal salary)
		{
			var source=StaffDeals.FirstOrDefault(d=>d.Club==seller && d.Name==p?.Name);
			if(source==null)return "Специалист недоступен для этого перехода.";
			return Hire232(Local232(),p,source,salary,fee,true).Text;
		}

		internal VhlLine[] VhlTable(int year)
		{
			Dictionary<int, VhlLine> dictionary = Farms7(year).ToDictionary((Affiliate x) => x.Id, (Affiliate x) => new VhlLine
			{
				Id = x.Id
			});
			foreach (VhlGame item in VhlGames.Where((VhlGame g) => g.Year == year && g.Stage == 0))
			{
				VhlLine vhlLine = dictionary[item.Home];
				VhlLine vhlLine2 = dictionary[item.Away];
				vhlLine.Games++;
				vhlLine2.Games++;
				vhlLine.For += item.A;
				vhlLine.Against += item.B;
				vhlLine2.For += item.B;
				vhlLine2.Against += item.A;
                if(item.Forfeit24 && item.A==item.B)continue;
				VhlLine vhlLine3 = dictionary[item.Winner];
				vhlLine3.Wins++;
				vhlLine3.Points += 2;
				if (item.Extra)
				{
					dictionary[(item.Winner == item.Home) ? item.Away : item.Home].Points++;
				}
			}
			return (from r in dictionary.Values
				orderby r.Points descending, r.Wins descending, r.For - r.Against descending, r.For descending
				select r).ToArray();
		}

		internal static int RoundDay(int index)
		{
			return 33 + index * 195 / 57;
		}

		private void FarmEvening()
        {
            if (LastVhlDay41 >= Day) return;
            LastVhlDay41 = Day;
            int day = Day - August(SeasonYear);
            ReserveTraining33(VhlPlayers41());
			if (SeasonYear != LegacyVhlYear41)
            {
                if (FieldFor7()?.Custom!=true && DateTime.IsLeapYear(SeasonYear+1))
                {
                    if (day == 212) return;
                    if (day > 212) day--;
                }
                if (day >= 32 && day <= 229) RegularVhl41(day);
                else if (day >= 233 && day <= 302) VhlCup41(day);
                return;
            }
            if (day < 33 || day > 302)
			{
				return;
			}
			if (day <= 228)
			{
				int num = Enumerable.Range(0, 58).FirstOrDefault((int i) => RoundDay(i) == day);
				if (RoundDay(num) == day)
				{
					for (int num2 = 0; num2 < 15; num2++)
					{
						int num3 = ((num2 == 0) ? 29 : ((num + num2) % 29));
						int num4 = (num + 29 - num2) % 29;
						bool flag = ((num % 29 + num2) % 2 == 0) ^ (num >= 29);
						FarmGame(Affiliate.All[flag ? num4 : num3].Id, Affiliate.All[flag ? num3 : num4].Id, 0);
					}
				}
			}
			else
			{
				if (day < 232 || (day - 232) % 2 != 0 || VhlStartDay > August(SeasonYear) + 33)
				{
					return;
				}
				int stage = 1 + (day - 232) / 16;
				int num5 = (day - 232) % 16 / 2;
				if (stage > 4 || num5 == 7)
				{
					return;
				}
				VhlGame[] prev = VhlGames.Where((VhlGame m) => m.Year == SeasonYear && m.Stage == stage - 1).ToArray();
				int[] array = (from r in VhlTable(SeasonYear).Take(16)
					select r.Id into t
					where stage == 1 || prev.Count((VhlGame m) => m.Winner == t) == 4
					select t).ToArray();
				for (int num6 = 0; num6 < array.Length / 2; num6++)
				{
					int a = array[num6];
					int b = array[array.Length - 1 - num6];
					VhlGame[] source = VhlGames.Where((VhlGame m) => m.Year == SeasonYear && m.Stage == stage && (m.Home == a || m.Away == a)).ToArray();
					if (source.Count((VhlGame m) => m.Winner == a) < 4 && source.Count((VhlGame m) => m.Winner == b) < 4)
					{
						bool flag2 = num5 == 2 || num5 == 3 || num5 == 5;
						FarmGame(flag2 ? b : a, flag2 ? a : b, stage);
					}
				}
			}
		}

		private static int GoalsVhl(Random random, double lambda)
		{
			int num = 0;
			double num2 = Math.Exp(0.0 - lambda);
			double num3 = random.NextDouble();
			while (num3 > num2 && num < 12)
			{
				num3 -= num2;
				num++;
				num2 *= lambda / (double)num;
			}
			return num;
		}

		private void FarmGame(int a, int b, int stage)
		{
			if(World73 && (Managed(Registry7.VSlot(a)) || Managed(Registry7.VSlot(b))))
            {
                pending73.Add(new VhlGame{Home=a,Away=b,Day=Day,Stage=stage,Year=SeasonYear});
                return;
            }
            if(World73){
                var card=new VhlGame{Home=a,Away=b,Day=Day,Stage=stage,Year=SeasonYear};
                if(!LowerStart15(card)){VhlGames.Add(card);FinishLower7(card);return;}
            }
            Random rnd = new Random(BargainingSeed + Day * 13007 + a * 173 + b);
			int[] clubs = new int[2] { a, b };
			Player[][] array = new Player[2][];
			double[] array2 = new double[2];
			for (int i = 0; i < 2; i++)
			{
				int id = clubs[i];
				Player[] pool = World73?LowerPool15(Registry7.VSlot(id)):LowerRoster7(id).Where((Player player) => player.ReturnDay <= Day && player.WaiverUntil == 0 && player.AssignedDay < Day && player.LastFarmGame != Day).ToArray();
				array[i] = FarmRoles.SelectMany((string pos) => (from player in pool
					where player.Position == pos
					orderby (double)Estimate9(Registry7.VSlot(id),player) * player.Efficiency() + rnd.NextDouble() * (double)((pos == "Вратарь") ? 14 : 7) descending
					select player).Take((pos == "Вратарь") ? 1 : RoleSlots(pos))).ToArray();
				foreach (var unused in pool.Except(array[i]))
					Development33.Opportunity(unused,SeasonYear,Day,0);
				array2[i] = LowerStrength42(id,array[i]);
			}
			double num = Math.Max(-0.32, Math.Min(0.32, 0.048 * (array2[0] - array2[1])));
			int[] array3 = new int[2]
			{
				GoalsVhl(rnd, LowerHome42 * Math.Exp(num)),
				GoalsVhl(rnd, LowerAway42 * Math.Exp(-num))
			};
			bool flag = array3[0] == array3[1];
			if (flag)
			{
				array3[rnd.Next(2)]++;
			}
			VhlGames.Add(new VhlGame
			{
				Day = Day,
				Year = SeasonYear,
				Home = a,
				Away = b,
				A = array3[0],
				B = array3[1],
				Extra = flag,
				Stage = stage
			});
			var lines24=new List<PublicSkater>();
            for (int i2 = 0; i2 < 2; i2++)
			{
				List<VhlStat> list = new List<VhlStat>();
				Player[] array4 = array[i2];
				foreach (Player p in array4)
				{
					VhlStat vhlStat = VhlRecord41(p, clubs[i2], stage);
					bool flag2 = p.Position == "Вратарь";
					int num3 = (flag2 ? 60 : Math.Max(7, Math.Min(24, ((p.Position == "Защитник") ? 17 : 14) + (p.Overall - 68) / 2 + rnd.Next(-3, 4))));
					if(World73)lines24.Add(new PublicSkater{Id=p.Id,Name=p.Name,Side=i2,Jersey=p.Jersey,Goalie=flag2,Ice=num3*60,
                        Goals=-vhlStat.Goals,Assists=-vhlStat.Assists,Shots=-vhlStat.Shots,Against=-vhlStat.Against});
                    vhlStat.Games++;
					vhlStat.Minutes += num3;
					if (flag2)
					{
						GoalieLog5.Record(ref vhlStat.Decisions5,array3[i2]>array3[1-i2],array3[1-i2]);
						vhlStat.Against += array3[1 - i2];
						vhlStat.Shots += Math.Max(array3[1 - i2], rnd.Next(22, 39));
					}
					else
					{
						list.Add(vhlStat);
					}
					p.LastFarmGame = Day;
					LoadAndLearn33(p,num3,League33.Vhl,array2[1-i2]);
				}
				AwardGoalsVhl41(rnd, array4, list, array3[i2]);
                if(World73)foreach(var row in lines24.Where(x=>x.Side==i2))
                {
                    var total=VhlRecord41(array4.First(p=>p.Id==row.Id),clubs[i2],stage);
                    row.Goals+=total.Goals;row.Assists+=total.Assists;row.Shots+=total.Shots;row.Against+=total.Against;
                    if(row.Goalie){row.Saves=row.Shots-row.Against;row.Shots=0;}
                }
            }
            if(World73)
            {
                VhlGames.Last().Box=Box21.Create(LowerNames21,lines24);
                FastBench18(VhlGames.Last(),lines24);
            }
            if(World73 || FieldFor7()?.Custom==true)FinishLower7(VhlGames.Last());
        }

		private void FarmYear()
		{
			ILookup<string, VhlStat> lookup = VhlStats.Where((VhlStat s) => s.Year == SeasonYear - 1).ToLookup((VhlStat x) => x.Id);
			Player[] array = Farm.ToArray();
			foreach (Player player in array)
			{
				player.LastSeasonGames = lookup[player.Id].Sum((VhlStat s) => s.Games);
				if (FinishReserveYear41(player, Farm)) continue;
				AgeSeason33(player);
				if (player.Team >= 0 && !player.JuniorRights && player.AgeIn(SeasonYear) >= 39)
				{
					Farm.Remove(player);
					Players.Add(player);
					RetirePro(player);
				}
			}
			IndependentYear41(lookup);
			foreach (int team2 in Playing16.Where(i=>!Nhl82.Is(i)))
			{
				AddClass(team2);
			}
		}
	}
}
