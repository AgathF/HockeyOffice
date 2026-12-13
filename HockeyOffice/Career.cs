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
					return (new string[5] { "оклад", "ожидаемое игровое время", "сила состава в борьбе за Кубок", "срок контракта", "совместимость со стилем" })[Array.IndexOf(array, num)];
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

		internal static readonly string[][] Sponsors = LeagueData.ReadRows("Partners.csv");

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

		internal static readonly string[] Projects = new string[5] { "Ремонт · +15 к состоянию", "Земля · 1 участок", "Парковка · 350 мест", "Расширение · 750 кресел", "Киоски питания и магазин" };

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

		public int SalaryCap
		{
			get
			{
				if (SeasonYear < 2027 && Settled41!=2026)
				{
					return 950;
				}
				return 1000;
			}
		}

		public int SalaryFloor
		{
			get
			{
				if (SeasonYear < 2027)
				{
					return 525;
				}
				return 600;
			}
		}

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
				return Candidates.Concat(Graduates.Where((StaffCandidate x) => x.ReadyYear <= SeasonYear));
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
				if (player.Overall <= 76 && !Badges.Seeds.Contains(player.Id))
				{
					Badges.Seeds.Add(player.Id);
				}
				if (player.Overall >= 90 && Badges.Seeds.Contains(player.Id))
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
			if (p.Overall >= 88)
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
			if (bonus > 0)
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
			if (s == 1 && players.Any((MatchPlayer p) => p.Goals > 0 && Badges.BonusSignings.Contains(p.Id)))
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
			if (Day == source.Last().Day)
			{
				TableRow[] array = Standings();
				if (array.First((TableRow x) => x.Club == Club).Points >= 100)
				{
					Unlock(18);
				}
				if (array.First((TableRow x) => Fixture.West.Contains(x.Club) == Fixture.West.Contains(Club)).Club == Club)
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
			return Math.Min(1.0, Math.Max(0.0, ((double)(p.Overall - 80) + 0.57 * MarketReputation(p) + Math.Min(3.0, (double)p.Wage / 32.0)) / 14.0));
		}

		private double DrawPower(int team, int day)
		{
			return (from x in Players.Where((Player p) => p.Team == team && p.ReturnDay <= day && !p.Retired).Select(Star)
				orderby x descending
				select x).Take(4).Sum();
		}

		internal double Commercial(Player p, int team)
		{
			Arena arena = Arena.All[team];
			return Star(p) * 34.0 * (double)arena.Seats * ((double)arena.Ticket * 0.023 * (1.4 - 0.7 * arena.Demand) + 14.0) / 1000000.0;
		}

		internal string Promote()
		{
			ClubAccount clubAccount = Accounts[Club];
			if (clubAccount.Campaign > 0 || Money(Club) < 3000000)
			{
				return "Проверьте баланс и срок кампании.";
			}
			clubAccount.Campaign = 3;
			Post(Club, new ClubEntry
			{
				Day = Day,
				Costs = 3000000L,
				Description = "Реклама • три домашних матча"
			});
			return "Запущена реклама ближайших трёх домашних матчей.";
		}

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
			foreach (Fixture f in from fixture in Schedule(SeasonYear)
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
			int num = Capacity(i);
			int num2 = ((stage == 1 && clubAccount.PassYear == SeasonYear) ? clubAccount.PassCount : 0);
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
			double num10 = 0.68 * (double)arena.Ticket + 0.32 * ((clubAccount.ReferencePrice == 0.0) ? ((double)arena.Ticket) : clubAccount.ReferencePrice);
			Random random = new Random(StringSeed(AudienceSeed + "|" + day + "|" + i + "|" + opponent + "|" + boxOffice.Round));
			double num11 = (forecast ? 0.0 : ((random.NextDouble() + random.NextDouble() - 1.0) * 0.2));
			double num12 = ((arena.Demand < 0.65) ? 0.766 : 0.695) * arena.Demand * interest * ((double)arena.Seats + 0.4 * (double)Building(i).ExtraSeats) * slice * Math.Exp(num7 + num8 + num9 * 0.5 + num11 + ((clubAccount.Campaign > 0) ? 0.115 : 0.0));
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
				int num20 = Math.Min(num16 - num17 - boxOffice.Seats[num14], Math.Max(0, (int)Math.Round(num19 - (double)num17 * slice)));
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
			foreach (int team in Hockey.Teams)
			{
				ClubAccount clubAccount = Accounts[team];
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
			return (long)(OtherPayroll[i] + Farm.Where((Player p) => p.Team == i && !p.JuniorRights).Sum((Player p) => p.Wage) + Players.Where((Player p) => p.Team == i).Sum((Player p) => p.Wage)) * 1000000L;
		}

		internal long AnnualStaff(int i)
		{
			return (long)(46 + ProfileFor(i).Media) * 1000000L;
		}

		internal long AnnualSupport(int i)
		{
			ClubProfile clubProfile = ProfileFor(i);
			return (long)(clubProfile.Owner + clubProfile.Public) * 1000000L * (940 + Accounts[i].Trust) / 1000 + Accounts[i].SupportAdjustment;
		}

		internal long MonthlyUpkeep(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			ClubProfile clubProfile = ProfileFor(i);
			return (long)clubAccount.Medics * 1500000L + 3200000 + Capacity(i) * (new int[4] { 490, 205, 115, 45 })[clubProfile.Rights] + (long)clubAccount.Parking * 750L + (long)clubAccount.Plots * 140000L + (long)clubAccount.Shops * 85000L;
		}

		internal long MatchRent(int i, int option = -1)
		{
			if (option < 0)
			{
				option = Accounts[i].Lease;
			}
			return ProfileFor(i).Rent * (new long[3] { 1000L, 903L, 1150L })[option];
		}

		internal int Share(int i, int option = -1)
		{
			if (option < 0)
			{
				option = Accounts[i].Lease;
			}
			return Math.Min(95, Math.Max(0, ProfileFor(i).Share + (new int[3] { 0, 26, -32 })[option]));
		}

		internal bool CanLease(int i)
		{
			if (ProfileFor(i).Rights != 0 && Accounts[i].LeaseSeason != SeasonYear)
			{
				return Day < August(SeasonYear) + 25;
			}
			return false;
		}

		internal string SignLease(int option)
		{
			if (!CanLease(Club) || option < 0 || option > 2)
			{
				return "Соглашение уже действует.";
			}
			Accounts[Club].Lease = option;
			Accounts[Club].LeaseSeason = SeasonYear;
			return "Условия закреплены до конца сезона.";
		}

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

		internal string ContractPartner(int i, int kind)
		{
			ClubAccount clubAccount = Accounts[i];
			if (clubAccount.Agreement >= 0 || kind < 0 || kind > 2)
			{
				return "Контракт уже подписан.";
			}
			clubAccount.Guaranteed = PartnerBase(i, kind);
			clubAccount.Agreement = kind;
			clubAccount.ThroughSeason = SeasonYear + ((kind != 1) ? 1 : 2);
			return "Генеральный партнёр до июля " + (clubAccount.ThroughSeason + 1) + " г.";
		}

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

		internal long CampCost(int i, int kind)
		{
			int num = Players.Count((Player p) => p.Team == i) + 15;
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
			return (int)((double)Capacity(i) * Math.Min(0.48, 0.23 * arena.Demand * (0.78 + 0.004 * clubAccount.Loyalty) * (0.94 + new Random(AudienceSeed ^ SeasonYear ^ i).NextDouble() * 0.12) * (0.55 + (double)discount * 0.034) * Math.Exp(1.0 - (double)clubAccount.Ticket / (double)arena.Ticket)));
		}

		internal long PassSales(int i, int discount)
		{
			return (long)PassDemand(i, discount) * 34L * Accounts[i].Ticket * (100 - discount) / 100;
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
					Description = "Абонементы • " + clubAccount.PassCount + " мест на 34 игры",
					Passes = PassSales(i, clubAccount.Discount)
				});
			}
		}

		internal string Borrow()
		{
			ClubAccount clubAccount = Accounts[Club];
			if (clubAccount.Debt > 0)
			{
				return "Сначала погасите действующий кредит.";
			}
			clubAccount.Debt = 120000000L;
			clubAccount.DebtMonths = 24;
			Post(Club, new ClubEntry
			{
				Day = Day,
				DebtFlow = clubAccount.Debt,
				Description = "Кредит на 24 месяца"
			});
			return "Получено 120 млн ₽. В месяц 5 млн ₽ и 1% остатка.";
		}

		internal bool EventAllowed(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			ClubProfile clubProfile = ProfileFor(i);
			if (clubProfile.Rights > 1 || clubAccount.Work == 0 || clubAccount.Work == 3 || clubAccount.EventMonth == DayMonth())
			{
				return false;
			}
			if (Date.Month != 7 && Date.Month != 8 && (Series.Count != 0 || Date.Month == 3))
			{
				return false;
			}
			if (!Schedule(SeasonYear).Any((Fixture f) => VenueOwner(f.Home) == VenueOwner(i) && Math.Abs(f.Day - Day) <= 2))
			{
			return !MatchesBetween(Day - 2, Day + 3).Any(m => VenueOwner(m.Home) == VenueOwner(i));
			}
			return false;
		}

		private int DayMonth()
		{
			return Date.Year * 12 + Date.Month;
		}

		internal string HoldEvent()
		{
			if (!EventAllowed(Club))
			{
				return "В ближайшие даты арена недоступна.";
			}
			ClubAccount clubAccount = Accounts[Club];
			clubAccount.EventMonth = DayMonth();
			ClubAccount clubAccount2 = Building(Club);
			long events = (long)((double)(Capacity(Club) * ((ProfileFor(Club).Rights == 0) ? 390 : 265)) * clubAccount2.Condition / 100.0);
			ClubEntry clubEntry = new ClubEntry();
			clubEntry.Day = Day;
			clubEntry.Events = events;
			clubEntry.Costs = 800000 + Capacity(Club) * 52;
			clubEntry.Description = "Концерт • доля организатора";
			ClubEntry clubEntry2 = clubEntry;
			Post(Club, clubEntry2);
			clubAccount2.Condition = Math.Max(30.0, clubAccount2.Condition - 0.95);
			return "Концерт проведён. Результат " + clubEntry2.Net.ToString("N0") + " ₽.";
		}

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
			CupSeries final = Series.FirstOrDefault((CupSeries s) => s.Stage == 5 && s.Champion() >= 0);
			PeriodGame[] array = (from m in SeasonMatches(SeasonYear)
				where m.Period == 3 && !m.Forfeit && m.Stage > 0
				select m).ToArray();
			ILookup<string, MatchPlayer> lookup = array.SelectMany((PeriodGame m) => m.Squad.Where((MatchPlayer s) => s.Played)).ToLookup((MatchPlayer p) => p.Id);
			HashSet<string> hashSet = ((final == null) ? new HashSet<string>() : new HashSet<string>(from s in array.Where((PeriodGame m) => m.Stage >= 2).SelectMany((PeriodGame m) => m.Squad.Where((MatchPlayer s) => s.Played && m.TeamAt(s.Side) == final.Champion()))
				select s.Id));
			int from = August(SeasonYear);
			int until = August(SeasonYear + 1);
			ILookup<string, Injury> lookup2 = Injuries.Where((Injury i) => i.ReturnDay > from && i.Day < until).ToLookup((Injury i) => i.PlayerId);
			foreach (Player item in Players.Where((Player p) => !p.Retired))
			{
				IEnumerable<MatchPlayer> source = lookup[item.Id];
				item.LastSeasonGames = source.Count();
				item.LastSeasonMissed = Math.Min(365, lookup2[item.Id].Sum((Injury i) => Math.Max(0, Math.Min(until, i.ReturnDay) - Math.Max(from, i.Day + 1))));
				item.LastSeasonPerformance = new MarketRecord
				{
					Games = item.LastSeasonGames,
					Points = source.Sum((MatchPlayer s) => s.Assists + s.Goals),
					Saves = source.Sum((MatchPlayer s) => s.Saves),
					Against = source.Sum((MatchPlayer s) => s.Against),
					KillSeconds = source.Sum((MatchPlayer s) => s.KillSeconds)
				}.Performance(item);
				if (hashSet.Contains(item.Id))
				{
					item.CareerCups.Add(SeasonYear + 1);
					item.Leadership = Math.Min(99, item.Leadership + 2);
				}
				if (develop && item.LastSeasonGames >= 20 && (item.Role == Hockey.Roles[2] || source.Average((MatchPlayer s) => s.IceSeconds) >= (double)((item.Position == "Вратарь") ? 3000 : 1080)))
				{
					item.Leadership = Math.Min(99, item.Leadership + 1);
				}
			}
			if (develop)
			{
				EvaluateStaff();
			}
			ArchiveForm41();
			PastSeasons.Add(new SeasonBook
			{
				Year = SeasonYear,
				Series = Series
			});
			Series = new List<CupSeries>();
			SeasonYear++;
			ForManagers(() => NextStartingGoalie = null);
			ResetMarketSeason();
			if (develop)
			{
				DevelopPlayers();
				FarmYear();
				AcademyYear41();
				RenewRosters();
				FillGaps();
				CampProspects41();
				ReviewPayroll();
				RebuildDepartments();
				ForManagers(() => { if (Payroll(Club) < SalaryFloor)
				{
					Receive("Правление", "Проверка ведомости", "До пола зарплат не хватает " + (SalaryFloor - Payroll(Club)) + " млн ₽. Рассмотрите усиление состава.", Day);
				} });
			}
			CaptureSeason();
			// Close matches only after awards, form and player development.
			CompactSeasons();
			Log("Началась предсезонка " + SeasonName(SeasonYear) + ". Календарь доступен в матч-центре.");
		}

		internal ClubBid BuyingPrice(Player p, int buyer)
		{
			int num = ((p.Position == "Вратарь") ? 2 : ((p.Position == "Защитник") ? 6 : 12));
			double[] array = (from x in Players
				where x.Team == buyer && x.Position == p.Position
				select TradeValue(x, buyer) into x
				orderby x descending
				select x).ToArray();
			double num2 = TradeValue(p, buyer) - ((array.Length < num) ? 65.0 : array[num - 1]);
			int num3 = BidFor(p, buyer, num2);
			string reason = ((!CanRegister(buyer, p)) ? "В основной команде уже есть вратарь-легионер. Допускается только один." : ((Payroll(buyer) + TradeCharge41(buyer,p) > SalaryCap) ? "Нет места под потолком" : ((Cash[buyer] < num3 + ProtectedFunds(buyer)) ? "Нужен резерв бюджета" : ((array.Length >= num && num2 <= 0.6 + 0.018 * (double)(FinanceSkill(buyer) - 60)) ? "Позиция укомплектована" : ((p.Position == "Вратарь" && Players.Count((Player x) => x.Team == p.Team && x.Position == p.Position) == 1) ? "Последний вратарь клуба" : null)))));
			ClubBid clubBid = new ClubBid();
			clubBid.Buyer = buyer;
			clubBid.Value = num3;
			clubBid.Reason = reason;
			return clubBid;
		}

		internal string SellTo(Player p, int buyer)
		{
			if (p == null || p.InSystem || p.Relief || p.Team != Club || !Hockey.Teams.Contains(buyer) || buyer == Club)
			{
				return "Переход недоступен.";
			}
			ClubBid clubBid = BuyingPrice(p, buyer);
			if (!clubBid.Available)
			{
				return clubBid.Reason;
			}
			Cash[Club] += clubBid.Value;
			Cash[buyer] -= clubBid.Value;
			MovePlayer(p, buyer);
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
			foreach (int i in Hockey.Teams)
			{
				ClubAccount clubAccount = Accounts[i];
				Reconcile(i);
				if (clubAccount.LastDay >= Day)
				{
					continue;
				}
				clubAccount.LastDay = Day;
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
				OpenSales(i);
				if (num == 2 && !Managed(i) && clubAccount.Work < 0)
				{
					int rights = ProfileFor(i).Rights;
					long num2 = Money(i) - (long)Reserve(i) * 1000000L;
					if (rights != 0)
					{
						ClubEntry[] array = clubAccount.Journal.Where((ClubEntry e) => e.Capacity > 0).Reverse().Take(15)
							.ToArray();
						double trade = ((array.Length > 0) ? array.Average((ClubEntry e) => 0.5 * (double)(e.Food + e.Drinks + e.Parking) + 0.1 * (double)e.Tickets) : ((double)Capacity(i) * Arena.All[i].Demand * (150.0 + 0.1 * (double)Arena.All[i].Ticket)));
						clubAccount.Lease = (from k in Enumerable.Range(0, 3)
							orderby (double)MatchRent(i, k) + trade * (double)Share(i, k) / 100.0
							select k).First();
						clubAccount.LeaseSeason = SeasonYear;
					}
					if (rights != 3 && Building(i).Condition < 80.0 && num2 > (long)ProjectPrice(i, 0) * 1000000L)
					{
						StartWork(i, 0);
					}
					else if (num2 > (long)Math.Max(245, ProjectPrice(i, 4)) * 1000000L && clubAccount.Shops < 2)
					{
						StartWork(i, 4);
					}
					else if (rights != 3 && num2 > (long)Math.Max(420, ProjectPrice(i, 3)) * 1000000L && (from e in clubAccount.Journal.Where((ClubEntry e) => e.Capacity > 0).Reverse().Take(15)
						select (double)e.Crowd / (double)e.Capacity).DefaultIfEmpty().Average() > 0.91 && rights < 2)
					{
						StartWork(i, (clubAccount.Plots <= clubAccount.UsedPlots) ? 1 : 3);
					}
					if (Money(i) < 135000000)
					{
						clubAccount.Transport = 1;
					}
					else
					{
						clubAccount.Transport = 0;
					}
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
						clubAccount.Transport = 1;
					}
					if (Money(i) < 0 && clubAccount.Debt == 0 && Money(i) > -90000000 && (double)MonthlyGuaranteed(i) >= (double)MonthlyFixed(i) * 0.78)
					{
						clubAccount.Debt = 120000000L;
						clubAccount.DebtMonths = 24;
						Post(i, new ClubEntry
						{
							Day = Day,
							DebtFlow = clubAccount.Debt,
							Description = "Кредит на 24 месяца"
						});
					}
				}
				if (clubAccount.Agreement < 0 && (!Managed(i) || num >= 24))
				{
					ContractPartner(i, (!Managed(i)) ? SelectSponsor(i) : 0);
				}
				if (num == 24 && Managed(i))
				{
					MailTo(i, "Коммерческий отдел", "Абонементы проданы", clubAccount.PassCount + " мест на всю регулярку. Касса разовых билетов учитывает оставшиеся места.", Day);
				}
				if (Date.AddDays(1.0).Month != Date.Month && clubAccount.LastMonth != Day)
				{
					PayMonth(i);
					PayRoster(i);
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
						MailTo(i, "Финансовый директор", "Кассовый разрыв", "Баланс отрицательный. За овердрафт начисляется 1,8% в месяц. Сверьте расходы и условия кредита.", Day);
					}
				}
				else
				{
					clubAccount.OverdraftDays = 0;
				}
			}
			if (Date.Month == 7 && Date.Day == 1 && Accounts.All((ClubAccount b) => b.PoolYear != SeasonYear))
			{
				DistributeFund();
			}
		}

		internal void AccrueRoster()
		{
			int num = August(SeasonYear + 1) - August(SeasonYear);
			foreach (int team in Hockey.Teams)
			{
				ClubAccount clubAccount = Accounts[team];
				double num2 = (double)AnnualWages(team) / (double)num + clubAccount.PayFraction;
				long num3 = (long)Math.Floor(num2 + 1E-06);
				clubAccount.Accrued += num3;
				clubAccount.PayFraction = num2 - (double)num3;
			}
		}

		private void PayRoster(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			Post(i, new ClubEntry
			{
				Day = Day,
				Salary = clubAccount.Accrued,
				Insurance = clubAccount.Accrued * 14 / 100,
				Description = "Игроки • оклады, страхование и сервис"
			});
			clubAccount.Accrued = 0L;
		}

		internal long AnnualOperations(int i)
		{
			ClubProfile clubProfile = ProfileFor(i);
			return (long)(30 + clubProfile.Media * clubProfile.Media / 38 + Arena.All[i].Seats / 190) * 1000000L;
		}

		internal void PayMonth(int i)
		{
			ClubAccount clubAccount = Accounts[i];
			ClubProfile clubProfile = ProfileFor(i);
			long num = AnnualSupport(i) / 12;
			long num2 = num * clubProfile.Public / (clubProfile.Owner + clubProfile.Public);
			Post(i, new ClubEntry
			{
				Day = Day,
				Founder = num - num2,
				Region = num2,
				Partners = PartnerBase(i, clubAccount.Agreement) / 12,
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
			long num3 = Math.Min(5000000L, clubAccount.Debt);
			long num4 = clubAccount.Debt / 100 + Math.Max(0L, -Money(i)) * 18 / 1000;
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
				if (i == Club && num3 > 0 && clubAccount.Debt == 0)
				{
					Unlock(41);
				}
				if (clubAccount.DebtMonths > 0)
				{
					clubAccount.DebtMonths--;
				}
			}
			clubAccount.LastMonth = Day;
			if (Managed(i) && Date.Month == 8)
			{
				MailTo(i, "Правление", "План на сезон", "Цель в общей таблице — место не ниже " + clubProfile.Target + ". Бюджет поддержки " + ((double)AnnualSupport(i) / 1000000.0).ToString("N1") + " млн ₽. Проверьте партнёров, сборы и абонементы.", Day);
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
			Fixture[] source = (from f in Schedule(SeasonYear)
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
					array[2] += (long)((double)Capacity(i) * 0.2 * 34.0 * (double)Arena.All[i].Ticket * 0.85 * scale);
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
				num2 += (double)AnnualWages(i) / (double)(num4 - August(SeasonYear));
				DateTime dateTime = Fixture.Start.AddDays(d);
				if (dateTime.AddDays(1.0).Month != dateTime.Month)
				{
					array[1] += AnnualSupport(i) / 12 + PartnerBase(i, Math.Max(0, clubAccount.Agreement)) / 12;
					array[4] -= (long)(num2 * 1.14) + AnnualStaff(i) / 12 + AnnualOperations(i) / 12;
					num2 = 0.0;
					array[5] -= MonthlyUpkeep(i);
					if (clubAccount.Work >= 0 && clubAccount.Completion <= d)
					{
						ref long reference = ref array[5];
						long num8 = reference;
						long[] array3 = new long[5] { 0L, 140000L, 262500L, 0L, 85000L };
						array3[3] = 750L * (long)(new int[4] { 490, 205, 115, 45 })[ProfileFor(i).Rights];
						reference = num8 - array3[clubAccount.Work];
					}
					long num9 = Math.Min(5000000L, num);
					array[7] -= num9 + num / 100;
					num -= num9;
				}
			}
			array[8] = array.Sum();
			return array;
		}

		internal void PayBonus(PeriodGame match)
		{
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
			if (Accounts.Any((ClubAccount b) => b.PoolYear == SeasonYear))
			{
				return;
			}
			TableRow[] array = Standings();
			int num = array.Length;
			double[] array2 = new double[num];
			double[] array3 = new double[num];
			int[] array4 = new int[num];
			foreach (int i in Hockey.Teams)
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
			foreach (int team in Hockey.Teams)
			{
				ClubAccount clubAccount2 = Accounts[team];
				ClubProfile clubProfile2 = ProfileFor(team);
				long num11 = ((team == num - 1) ? num10 : ((long)(2364825558.0 * (0.3 * array2[team] / array2.Sum() + 0.7 * array3[team] / array3.Sum()))));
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
			Accounts = new ClubAccount[Hockey.Clubs.Length];
			foreach (int team in Hockey.Teams)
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
			if (team != 21)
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
			return Arena.All[team].Seats + Building(team).ExtraSeats;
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
			clubAccount.Journal.Add(entry);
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
			double num6 = 0.75 + 0.0028 * clubAccount2.Condition + Math.Min(0.06, (double)clubAccount.Parking * 6E-05);
			int num7 = ((testPrice > 0) ? testPrice : ((terms != null) ? clubAccount.Ticket : MatchPrice(team, opponent, day, stage, -1, demand)));
			Tuple<int, long, long> tuple = Admission(team, num7, stage, num5 * num6 * scale, day, opponent, order, slice, testPrice > 0, demand);
			int item = tuple.Item1;
			double num8 = 1.0 + 0.14 * (double)clubAccount.Shops;
			int num9 = (int)((double)item * Math.Min(0.8, 0.32 * num8 * Math.Exp(1.0 - (double)clubAccount.Food / 380.0)));
			int num10 = (int)((double)item * Math.Min(1.0, 0.51 * num8 * Math.Exp(1.0 - (double)clubAccount.Drink / 180.0)));
			int num11 = (int)((double)item * Math.Min(0.1, (0.024 + 0.006 * demand.Home) * num8 * Math.Exp(1.0 - (double)clubAccount.Shirt / 3200.0)));
			int num12 = Math.Min(clubAccount.Parking, (int)((double)item * 0.11 * Math.Exp(1.0 - (double)clubAccount.ParkingFee / 450.0)));
			ClubProfile clubProfile = ProfileFor(team);
			long val = tuple.Item3 + (long)num9 * (long)(clubAccount.Food - 165) + num10 * ((long)clubAccount.Drink - 61L) + num12 * ((long)clubAccount.ParkingFee - 45L);
			ClubEntry clubEntry = new ClubEntry();
			clubEntry.Day = day;
			clubEntry.Opponent = opponent;
			clubEntry.Description = StageName(stage) + " · " + Hockey.Clubs[opponent];
			clubEntry.Price = num7;
			clubEntry.Crowd = item;
			clubEntry.Capacity = num;
			clubEntry.Tickets = tuple.Item2;
			clubEntry.Rent = MatchRent(team);
			clubEntry.Settlement = Math.Max(0L, val) * Share(team) / 100;
			clubEntry.Food = (long)num9 * (long)clubAccount.Food;
			clubEntry.Drinks = (long)num10 * (long)clubAccount.Drink;
			clubEntry.Merch = (long)num11 * (long)clubAccount.Shirt;
			clubEntry.Parking = (long)num12 * (long)clubAccount.ParkingFee;
			clubEntry.Partners = SponsorFee(clubAccount.Sponsor, item, won) + SponsorVariable(team, item, won);
			clubEntry.Costs = 540000 + (long)num * (long)((clubProfile.Rights == 0) ? 130 : 55) + (long)item * 76L + (long)num9 * 165L + (long)num10 * 61L + (long)num11 * 1580L + (long)num12 * 45L + (long)clubAccount.Shops * 45000L;
			return clubEntry;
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
				Post(home, clubEntry);
				AfterGate(home, clubEntry, match.Score[0] > match.Score[1]);
				clubAccount.LastGate = match.Day;
				PayBonus(match);
				if (home == 21)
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
				clubAccount2.Condition = Math.Max(30.0, clubAccount2.Condition - 0.09 - 0.14 * (double)clubEntry.Crowd / (double)clubEntry.Capacity);
			}
		}

		internal int ProjectPrice(int team, int type)
		{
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

		internal string ProjectLimit(int team, int type)
		{
			ClubAccount clubAccount = Accounts[team];
			ClubAccount clubAccount2 = Building(team);
			if (clubAccount.Work >= 0)
			{
				return "Идёт проект до " + DateOf(clubAccount.Completion);
			}
			int rights = ProfileFor(team).Rights;
			if (rights == 3 && type != 4)
			{
				return "Аренда • доступна только мобильная торговля";
			}
			if (rights == 2 && (type == 1 || type == 3))
			{
				return "Капитальные работы у собственника";
			}
			if (type == 0 && clubAccount2.Condition >= 99.99)
			{
				return "Арена в идеальном состоянии";
			}
			if (type == 1 && clubAccount.Plots >= 4)
			{
				return "Доступно до четырёх участков";
			}
			if (type == 2 && clubAccount.Parking >= 350 && clubAccount.UsedPlots >= clubAccount.Plots)
			{
				return "Нужен ещё участок";
			}
			if (type == 3 && clubAccount2.ExtraSeats >= 3000)
			{
				return "Достигнут предел трибун";
			}
			if (type == 3 && clubAccount.Plots == clubAccount.UsedPlots)
			{
				return "Нужен участок";
			}
			if (type == 4 && clubAccount.Shops >= 3)
			{
				return "Все точки открыты";
			}
			if (Money(team) >= (long)ProjectPrice(team, type) * 1000000L)
			{
				return "";
			}
			return "Недостаточно средств";
		}

		internal string Invest(int type)
		{
			return StartWork(Club, type);
		}

		internal string StartWork(int team, int type)
		{
			if (type < 0 || type >= Projects.Length)
			{
				return "Неизвестный проект";
			}
			string text = ProjectLimit(team, type);
			if (text.Length > 0)
			{
				return text;
			}
			ClubAccount clubAccount = Accounts[team];
			long investment = (long)ProjectPrice(team, type) * 1000000L;
			Post(team, new ClubEntry
			{
				Day = Day,
				Description = Projects[type],
				Investment = investment
			});
			clubAccount.Work = type;
			clubAccount.Completion = Day + ProjectDays(team, type);
			return "Проект оплачен. Завершение " + DateOf(clubAccount.Completion);
		}

		internal int ProjectDays(int team, int type)
		{
			return (new int[5] { 24, 35, 75, 180, 21 })[type] + ((ProfileFor(team).Rights == 1) ? 20 : 0);
		}

		internal void CompleteWorks(int team)
		{
			ClubAccount clubAccount = Accounts[team];
			ClubAccount clubAccount2 = Building(team);
			if (clubAccount.Work < 0 || Day < clubAccount.Completion)
			{
				return;
			}
			int work = clubAccount.Work;
			switch (work)
			{
			case 0:
				clubAccount2.Condition = Math.Min(100.0, clubAccount2.Condition + 15.0);
				break;
			case 1:
				clubAccount.Plots++;
				break;
			case 2:
				if (clubAccount.Parking > 0)
				{
					clubAccount.UsedPlots++;
				}
				clubAccount.Parking += 350;
				break;
			case 3:
				clubAccount.UsedPlots++;
				clubAccount2.ExtraSeats += 750;
				break;
			case 4:
				clubAccount.Shops++;
				break;
			}
			clubAccount.Work = -1;
			if (team == Club)
			{
				Unlock(42);
			}
			MailTo(team, "Дирекция арены", "Объект готов", Projects[work], Day);
		}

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

		private static double JobSkill(Player p, string job)
		{
			return JobSkill(p.Attributes, job);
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
			double num = ((team == Club && p.Id == CoachPick && Day < CoachPickUntil) ? 10 : 0);
			DressingBond dressingBond = Bond(p.Id, CoachKey(HeadName(team)));
			if (dressingBond != null && dressingBond.ReviewGames > 0)
			{
				num += 6.0;
			}
			return 0.06 * (double)BondLevel(dressingBond) + 0.5 * CoachScore(p, team, style) + 0.055 * (p.Morale - 50.0) + RecentSelection(p, team) + num + 0.08 * GroupEffect(coach, p, Date.Year) + 70.0 * (p.Efficiency() - 1.0);
		}

		private Player[] RankUnit(int team, string position, int style, int count)
		{
			return ProjectUnit(team, position, style, count, Players.Where((Player p) => p.Team == team && p.Position == position && p.ReturnDay <= Day));
		}

		private Player[] ProjectUnit(int team, string position, int style, int count, IEnumerable<Player> candidates)
		{
			List<Player> list = candidates.ToList();
			CoachCard coach = HeadCard(team);
			Dictionary<Player, double> baseScore = list.ToDictionary((Player p) => p, (Player p) => SelectionBase(p, team, style, coach));
			if (position == "Вратарь")
			{
				List<string> recent = (from x in MatchesOn(Day - 1).Where(m => m.Period == 3 && m.BenchVersion > 0).SelectMany(m => m.Squad)
					where x.Goalie && x.IceSeconds >= 2400
					select x.Id).ToList();
				return list.OrderByDescending((Player p) => baseScore[p] + 0.5 * PreparedKeeper(p, team, style) - (recent.Contains(p.Id) ? 4.5 : 0.0)).ThenBy((Player p) => p.Id, StringComparer.Ordinal).Take(count)
					.ToArray();
			}
			List<Player> list2 = new List<Player>();
			while (list2.Count < count && list.Count != 0)
			{
				string job = Assignment(HeadProfile(team), position, list2.Count);
				Player item = list.OrderByDescending((Player p) => baseScore[p] + 0.5 * ((job == "Резерв") ? ((double)p.Overall) : JobSkill(p, job))).ThenBy((Player p) => p.Id, StringComparer.Ordinal).First();
				list2.Add(item);
				list.Remove(item);
			}
			return list2.ToArray();
		}

		private double PreparedKeeper(Player p, int team, int style, int venue = -1)
		{
			p.PrepareDevelopment();
			int[] weights = new int[6] { 2, 4, 0, 3, 4, 2 };
			return 0.24 * (double)(Hockey.Fit(p, style) - p.Overall) + 0.09 * (double)(p.HockeySense - p.Attributes[4]) + p.EfficiencyAt(venue) * ((double)Hockey.Weighted(p.Attributes, weights) + p.Body.Weighted(weights)) + 0.06 * (p.Familiarity[style] - 65.0) + 0.1 * (double)(Staff[team].Goalkeeping - 75) + 0.045 * (p.Morale - 50.0);
		}

		private static int SpecialSkill(Player p, int team, bool power)
		{
			int[] attributes = p.Attributes;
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
					if (!sk.Goalie && player.Role == Hockey.Roles[2] && sk.IceSeconds < 900)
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
				return Payroll(team) + change >= SalaryFloor;
			}
			return true;
		}

		private bool ExchangeDepth(Player[] surplus)
		{
			Player[] array = (from player5 in surplus
				where player5.Overall < 86 && player5.ReturnDay <= Day && !Inbox.Any((ClubMessage m) => (m.OfferedId == player5.Id || m.PlayerId == player5.Id) && string.IsNullOrEmpty(m.Resolution) && m.Subject == "Предложение обмена")
				group player5 by new { player5.Team, player5.Position } into g
				select g.OrderByDescending((Player x) => TradeValue(x, x.Team)).First()).ToArray();
			if (array.Length < 2)
			{
				return false;
			}
			Dictionary<int, int> dictionary = Hockey.Teams.ToDictionary((int t) => t, (int t) => Payroll(t));
			var charts = (from player5 in Players
				where player5.Team >= 0 && !player5.Retired
				group player5 by new { player5.Team, player5.Position }).ToDictionary(g => g.Key, g => (from player5 in g
				select TradeValue(player5, player5.Team) into x
				orderby x descending
				select x).ToArray());
			Func<Player, Player, double> func = delegate(Player get, Player give)
			{
				int team3 = give.Team;
				double[] array3 = charts[new
				{
					Team = team3,
					Position = get.Position
				}];
				int num9 = ((get.Position == "Вратарь") ? 2 : ((get.Position == "Защитник") ? 6 : 12));
				if (array3.Length >= num9 + ((num9 == 2) ? 1 : 3))
				{
					return -100.0;
				}
				double num10 = TradeValue(get, team3);
				double num11 = num10 - ((array3.Length < num9) ? 65.0 : array3[num9 - 1]);
				return (num11 < 0.4) ? (-100.0) : (0.6 * num11 + 0.4 * (num10 - TradeValue(give, team3)) - 0.001 * (double)FinanceSkill(team3) * (double)(get.Wage - give.Wage));
			};
			Player player = null;
			Player player2 = null;
			double num = 0.0;
			for (int num2 = 0; num2 < array.Length; num2++)
			{
				for (int num3 = num2 + 1; num3 < array.Length; num3++)
				{
					Player player3 = array[num2];
					Player player4 = array[num3];
					if (player3.Team == player4.Team || RivalPremium(player3, player4.Team) > 0 || RivalPremium(player4, player3.Team) > 0 || player3.Position == player4.Position || Math.Abs(player3.Overall - player4.Overall) > 5)
					{
						continue;
					}
					int num4 = TradeCharge41(player3.Team,player4,player3); int opposite41=TradeCharge41(player4.Team,player3,player4);
					if (dictionary[player3.Team] + num4 > SalaryCap || dictionary[player4.Team] + opposite41 > SalaryCap || (num4 < 0 && dictionary[player3.Team] + num4 < SalaryFloor) || (opposite41 < 0 && dictionary[player4.Team] + opposite41 < SalaryFloor) || !CanRegister(player3.Team, player4, player3) || !CanRegister(player4.Team, player3, player4))
					{
						continue;
					}
					double num5 = func(player4, player3);
					if (num5 <= 0.5)
					{
						continue;
					}
					double num6 = func(player3, player4);
					if (!(num6 <= 0.5))
					{
						double num7 = Math.Min(num5, num6) + 0.2 * (num5 + num6);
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
			if (periodGame != null && Day - periodGame.Day <= 1)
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
				Player player = players.Find(match);
				if (player != null)
				{
					player.Relocate(m.Home);
				}
			}
		}

		internal void MatchLoad(PeriodGame m)
		{
			foreach (MatchPlayer sk in m.Squad.Where((MatchPlayer s) => s.IceSeconds > 0))
			{
				List<Player> players = Players;
				Predicate<Player> match = (Player x) => x.Id == sk.Id;
				Player player = players.Find(match);
				if (player != null)
				{
					double num = (double)sk.IceSeconds / 60.0;
					player.Fatigue = Math.Min(100.0, player.Fatigue + num * (sk.Goalie ? 0.48 : 1.28) * player.Body.Load);
					player.Rhythm = Math.Min(100.0, player.Rhythm + Math.Min(8.0, num / (sk.Goalie ? 7.0 : 2.5)));
				}
			}
		}

		private void PracticeDay()
		{
			PruneMentors();
			foreach (Player player in Players)
			{
				player.Acclimate();
			}
			Random random = new Random(BargainingSeed + Day * 7919 + 167);
			foreach (int team in Hockey.Teams)
			{
				PeriodGame periodGame = MatchesOn(Day).FirstOrDefault(g => g.Home == team || g.Visitors == team);
				int num = LoadFor(team);
				CoachCard c = HeadCard(team);
				var staff41 = TeachingStaff41(team);
				int num2 = (AtCamp(team) ? Accounts[team].CampMode : 0);
				foreach (Player p in Players.Where((Player x) => x.Team == team))
				{
					bool flag = periodGame != null && periodGame.Squad.Any((MatchPlayer s) => s.Id == p.Id && s.IceSeconds > 0);
					bool flag2 = periodGame == null && p.AppearanceDays.Contains(Day);
					p.ConditionBody(flag || flag2, !flag && !flag2 && p.ReturnDay > Day, (periodGame == null) ? num : 0);
					if (flag)
					{
						p.Fatigue = Math.Max(0.0, p.Fatigue - 5.0);
						continue;
					}
					if (flag2)
					{
						p.Fatigue = Math.Min(100.0, p.Fatigue + (double)((p.Position == "Вратарь") ? 22 : 17) * p.Body.Load);
						p.Rhythm = Math.Min(100.0, p.Rhythm + 6.0);
						continue;
					}
					int num3 = ((p.ReturnDay <= Day && periodGame == null) ? num : 0);
					double num4 = (double)(new int[4] { 18, 12, 8, 2 })[num3] + (double)num2 * 0.8;
					if (p.RecoveryLoss > 0 || p.AgeIn(SeasonYear) > 30)
					{
						p.PrepareDevelopment();
						num4 *= Math.Max(0.65, 1.0 - 0.006 * (double)Math.Max(0, p.AgeIn(SeasonYear) - 30) * (double)(110 - p.NaturalFitness) / 35.0 - 0.022 * (double)p.RecoveryLoss);
					}
					p.Fatigue = Math.Min(100.0, Math.Max(0.0, p.Fatigue - num4) + (double)(new int[4] { 0, 2, 7, 10 })[num3]);
					double num5 = (new int[4] { 24, 39, 54, 67 })[num3];
					p.Rhythm = Math.Max(0.0, Math.Min(100.0, p.Rhythm + (num5 - p.Rhythm) * ((num3 == 3) ? 0.07 : 0.05)));
					if (p.Fatigue > 65.0)
					{
						p.Morale = Math.Max(0.0, p.Morale - 0.65 * MoraleLossFactor(team));
					}
					if (num3 == 0)
					{
						continue;
					}
					double num6 = PracticeSpeed41(staff41, p);
					p.PracticeProgress += num6 * (new double[4] { 0.0, 0.4, 1.0, 1.65 })[num3] * (1.0 + GroupEffect(c, p, Date.Year) * 0.009) * MentorPractice(p) * (1.0 + (double)num2 * 0.12);
					if (p.PracticeProgress >= 24.0)
					{
						p.PracticeProgress -= 24.0;
						if (p.Overall < p.Ceiling)
						{
							int[] array = (from i in Enumerable.Range(0, p.Attributes.Length)
								where p.Attributes[i] < Math.Min(99, p.Ceiling + 3) && p.CanTrainSkill(Date.Year, i)
								select i).ToArray();
							if (array.Length > 0)
							{
								int num7 = ((array.Contains(p.TrainingFocus) && random.NextDouble() < 0.55) ? p.TrainingFocus : array[random.Next(array.Length)]);
								num7 = CoachedSkill41(staff41, p, num7, Date.Year);
								p.Attributes[num7]++;
								p.Adjust31(num7, 1, true);
								p.Overall = People.Rating(p.Position, p.Attributes);
							}
						}
					}
					double num8 = (new double[4] { 0.0, 0.00013, 0.00046, 0.0011 })[num3] * (0.5 + (double)p.InjuryRisk / 100.0) * (1.0 + p.Fatigue / 100.0);
					if (random.NextDouble() < num8)
					{
						Injury injury = Health.Diagnose(random, p.Id, Day);
						injury.Source = "Тренировка";
						RegisterInjury(p, injury, random);
						string text = p.Name + " · " + injury.Description + ". Пропускает " + (injury.ReturnDay - Day - 1) + " дн. Допуск " + DateOf(p.ReturnDay) + ".";
						Log("Травма на тренировке · " + text);
						MailTo(team, "Врач клуба", "Травма на тренировке", text, Day);
					}
				}
				PlanTrip(team);
			}
			foreach (Player item in Players.Where((Player x) => x.Team < 0 && !x.Retired))
			{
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
				if (player != null)
				{
					player.Attributes[4] = Math.Max(1, Math.Min(99, player.Attributes[4] + row.Estimate() - row.Original));
					player.Overall = People.Rating(player.Position, player.Attributes);
					player.Ceiling = Math.Max(player.Overall, player.Ceiling);
				}
			}
			DefenceReviewed = true;
		}

		internal Player[] ProspectClass()
		{
			Random random = new Random(BargainingSeed + SeasonYear * 731 + Club * 31);
			string[] first = new string[12]
			{
				"Андрей", "Михаил", "Всеволод", "Ярослав", "Павел", "Никита", "Илья", "Даниил", "Антон", "Егор",
				"Матвей", "Марк"
			};
			string[] last = new string[12]
			{
				"Ветров", "Заречный", "Берестов", "Волнин", "Сиверский", "Рудин", "Баженов", "Вьюгин", "Таланов", "Вершинин",
				"Озеров", "Смолин"
			};
			int offset = random.Next(last.Length);
			int given = random.Next(first.Length);
			return Enumerable.Range(0, 6).Select(delegate(int i)
			{
				string text = ((i < 3) ? "Нападающий" : ((i < 5) ? "Защитник" : "Вратарь"));
				int level = random.Next(66, 76);
				int[] array = (from j in Enumerable.Range(0, 6)
					select level + random.Next(-5, 6)).ToArray();
				string id = "rookie-" + SeasonYear + "-" + Club + "-" + i;
				Player player = new Player
				{
					Id = id,
					Name = first[(given + i * 5) % first.Length] + " " + last[(offset + i) % last.Length],
					Team = -1,
					BirthYear = SeasonYear - random.Next(18, 21),
					Position = text,
					Attributes = array,
					Overall = People.Rating(text, array),
					Leadership = 50,
					Teamwork = 50,
					Discipline = 50,
					FightTendency = 50,
					FaceoffRating = array[3],
					Wage = 3,
					Years = 2,
					Role = Hockey.Roles[0],
					InjuryRisk = Health.Risk(id),
					Source = "Выпускник школы · игровая генерация " + SeasonYear + "."
				};
				PlayerModel.Prospect(player);
				player.PreparePhysique();
				player.Ceiling = player.Overall + random.Next(5, 20);
				player.Initialize31(Day);
				return player;
			}).ToArray();
		}

		internal string PickRookie(string id)
		{
			if (DraftYear == SeasonYear)
			{
				return "Выбор в этом сезоне уже сделан.";
			}
			Player[] source = ProspectClass();
			Player player = source.FirstOrDefault((Player x) => x.Id == id);
			if (player == null || Players.Any((Player x) => x.Id == id))
			{
				return "Список изменился. Выберите новичка заново.";
			}
			if (Payroll(Club) + player.Wage > SalaryCap)
			{
				return "Освободите 3 млн ₽ под потолком. Выбор сохранён за клубом.";
			}
			player.TwoWay = true;
			player.Signed = true;
			player.ContractStartSeason = (Date.Month==6||Date.Month==7)?SeasonYear+1:SeasonYear; StartContract41(player);
			player.ClubEntryDay = Day;
			player.LocationClub = Club;
			player.PrepareDevelopment();
			MovePlayer(player, Club);
			player.Initialize31(Day);
			Players.Add(player);
			PrepareStyles();
			player.StartingMarketRating = player.Overall;
			player.StartingMarketWage = player.Wage;
			CaptureOpening(player, "Из школы");
			DraftYear = SeasonYear;
			DraftPick = player.Id;
			TrackDevelopment();
			if (player.Overall == source.Min((Player x) => x.Overall))
			{
				Unlock(75);
			}
			ArenaAudio.Effect("sign");
			string text = player.Name + " выбран клубом «" + Hockey.Clubs[Club] + "». Контракт на два сезона, 3 млн ₽ в год. Роль — ротация.";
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
			Player[] array = Players.Where((Player p) => p.Team == team).ToArray();
			if (array.Length == 0)
			{
				return 0.0;
			}
			return array.Sum((Player p) => (double)CoachRelation(p, team) * (0.5 + (double)p.Leadership / 100.0 + ((p.Role == Hockey.Roles[2]) ? 0.35 : 0.0))) / array.Sum((Player p) => 0.5 + (double)p.Leadership / 100.0 + ((p.Role == Hockey.Roles[2]) ? 0.35 : 0.0));
		}

		internal bool CanMentor(Player mentor, Player student)
		{
			if (mentor != null && student != null && mentor.Team == Club && student.Team == Club && mentor.BirthYear > 0 && student.BirthYear > 0 && Date.Year - student.BirthYear <= 23 && student.BirthYear - mentor.BirthYear >= 8)
			{
				return !Mentoring.Any((MentoringPair x) => x.Mentor == mentor.Id || x.Student == student.Id);
			}
			return false;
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
			if (++pair.Sessions == 10 && pair.Club == Club && p.Id.StartsWith("rookie-", StringComparison.Ordinal) && p.Id.Split('-').ElementAtOrDefault(2) == Club.ToString())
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
						if (flag && dressingBond.Value <= -5 && m.TeamAt(m.Squad[n].Side) == Club && Day - dressingBond.LastComplaint >= 28)
						{
							dressingBond.LastComplaint = Day;
							Receive(m.Squad[n].Name, "Взаимопонимание в звене", "У нас с " + m.Squad[num4].Name + " снова не прошли передачи (" + array2[n, num4] + " за матч). Хотелось бы вместе отработать розыгрыш.", Day);
							Inbox.Last().PlayerId = m.Squad[n].Id;
							Inbox.Last().OfferedId = m.Squad[num4].Id;
						}
					}
				}
			}
		}

		private void EndStaffContract(StaffContract d)
		{
			StaffDeals.Remove(d);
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

		private void EndPlayerCommitments(Player p)
		{
			ForgetCombination(p);
			foreach (DressingBond item in Relationships.Where((DressingBond x) => x.ReviewGames > 0 && (x.First == p.Id || x.Second == p.Id)))
			{
				item.ReviewGames = 0;
			}
			Mentoring.RemoveAll((MentoringPair x) => x.Student == p.Id || x.Mentor == p.Id);
			foreach (ClubMessage item2 in Inbox.Where((ClubMessage x) => x.Subject == "Разговор о работе с тренером" && x.PlayerId == p.Id && string.IsNullOrEmpty(x.Resolution)))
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
					bool flag2 = p.Role == Hockey.Roles[2] || p.Overall >= 86;
					bool flag3 = p.Role == Hockey.Roles[1] || flag2;
					if (!flag3 && !flag)
					{
						continue;
					}
					bool flag4 = flag && (!flag2 || value.IceSeconds >= ((p.Position == "Вратарь") ? 1800 : 780));
					bool flag5 = flag3 && !flag4;
					DressingBond dressingBond = Bond(p.Id, CoachKey(text), true);
					dressingBond.Games++;
					int num = (flag5 ? (-3) : (flag4 ? 1 : 0));
					string text2 = (flag5 ? "Роль сократилась в последнем матче" : "Тренер доверил игровое время");
					if (flag4 && value.Goals + value.Assists > 0)
					{
						num++;
					}
					if (flag && (value.Dismissed || value.Minutes >= 5))
					{
						num -= (value.Dismissed ? 4 : 2);
						text2 = "Тренер недоволен дисциплиной · " + value.Minutes + " штрафных минут";
					}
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
							if (team == Club)
							{
								Receive(p.Name, "Итог разговора", text2 + ". Достаточное время в " + dressingBond.GoodGames + " матчах из 3.", Day);
								Inbox.Last().PlayerId = p.Id;
							}
						}
					}
					NoteBond(dressingBond, num, text2);
					if (team == Club && flag5 && dressingBond.Value <= -8 && dressingBond.ReviewGames == 0 && Day - dressingBond.LastComplaint >= 21 && !Inbox.Any((ClubMessage x) => x.Subject == "Разговор о работе с тренером" && x.PlayerId == p.Id && string.IsNullOrEmpty(x.Resolution)))
					{
						dressingBond.LastComplaint = Day;
						Receive(p.Name, "Разговор о работе с тренером", "Хочу обсудить свою роль. " + text + " дал мне " + MatchPlayer.Clock((value != null) ? value.IceSeconds : 0) + " в последнем матче. Прошу встречи со штабом.", Day);
						ClubMessage clubMessage = Inbox.Last();
						clubMessage.PlayerId = p.Id;
						clubMessage.CoachAtIssue = text;
					}
				}
			}
		}

		internal string ReplyComplaint(ClubMessage m, string choice)
		{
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
				case "Отстранить главного тренера":
				{
					StaffContract staffContract = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == Club && d.Role == 0 && d.Name == m.CoachAtIssue);
					if (staffContract == null || !Inbox.Contains(m) || m.Subject != "Разговор о работе с тренером" || !string.IsNullOrEmpty(m.Resolution))
					{
						return "Нет действующего обращения к главному тренеру.";
					}
					choice = "По обращению " + player.Name + " отстранён " + staffContract.Name + ". Контракт расторгнут. Назначьте нового главного тренера на рынке штаба.";
					Resolve(m, choice);
					EndStaffContract(staffContract);
					Log(choice);
					Unlock(74);
					return choice;
				}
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
			if (!ReleasedOutside.Contains(p.Name))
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
			if (!(text == "Свободен"))
			{
				if (!(text == "ВХЛ"))
				{
					return p.Price / 2;
				}
				return p.Price / 3;
			}
			return 0;
		}

		internal bool CanApproach(StaffCandidate p)
		{
			int num = MovePremium(p);
			if (num == 0)
			{
				return true;
			}
			int num2 = BargainingSeed;
			string name = p.Name;
			foreach (char c in name)
			{
				num2 = num2 * 31 + c;
			}
			num2 = num2 * 31 + Club * 101 + Day / 90;
			int window = 90 * (Day / 90);
			PeriodGame[] array = (from g in Games
				where g.Stage > 0 && g.Period == 3 && g.Day < window && (g.Home == Club || g.Visitors == Club)
				orderby g.Day descending
				select g).Take(12).ToArray();
			int num3 = ((array.Length >= 6) ? ((int)Math.Round(20.0 * (array.Average((PeriodGame g) => (g.Score[(g.Home != Club) ? 1 : 0] <= g.Score[(g.Home == Club) ? 1 : 0]) ? 0.0 : 1.0) - 0.5))) : 0);
			return new Random(num2).Next(100) >= ((num == 80) ? 80 : 35) - num3;
		}

		internal int RequestedStaffSalary(StaffCandidate p)
		{
			return (int)Math.Ceiling((double)p.Price * (1.0 + (double)MovePremium(p) / 100.0));
		}

		internal string ExternalTerms(StaffCandidate p)
		{
			string text = MarketOrigin(p);
			return text + ((text == "Свободен") ? "" : (" · " + p.Employer)) + "   |   Оклад " + p.Price + " млн ₽ + надбавка за переезд " + MovePremium(p) + "% = " + RequestedStaffSalary(p) + " млн ₽/год. Компенсация " + OutsideFee(p) + " млн ₽." + (CanApproach(p) ? "" : (" Сейчас агент отклонил переезд. Новый контакт с " + DateOf(90 * (Day / 90 + 1)) + "."));
		}

		internal string HireOutside(StaffCandidate p, int salary)
		{
			if (p == null || p.Origin == null || !Candidates.Contains(p) || StaffDeals.Any((StaffContract d) => d.Name == p.Name))
			{
				return "Специалист недоступен.";
			}
			if (!CanApproach(p))
			{
				return ExternalTerms(p);
			}
			if (salary < RequestedStaffSalary(p))
			{
				return "Встречный запрос — " + RequestedStaffSalary(p) + " млн ₽ в год.";
			}
			int num = OutsideFee(p);
			if ((long)salary + (long)num > Cash[Club])
			{
				return "Клубу не хватает средств на оклад и компенсацию.";
			}
			StaffContract staffContract = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == Club && d.Role == 0);
			if (staffContract != null)
			{
				EndStaffContract(staffContract);
			}
			Cash[Club] -= salary + num;
			StaffDeals.Add(new StaffContract
			{
				Name = p.Name,
				Role = 0,
				Club = Club,
				Previous = 70,
				Salary = salary,
				Until = Day + 365
			});
			if (!ReleasedOutside.Contains(p.Name))
			{
				ReleasedOutside.Add(p.Name);
			}
			string text = p.Name + " возглавил " + Hockey.Clubs[Club] + ". Оклад " + salary + " млн ₽, компенсация " + num + " млн ₽.";
			Log(text);
			return text;
		}

		internal void FillGaps()
		{
			foreach (int t in Hockey.Teams.Where((int num5) => !Managed(num5) || Assisted(num5)))
			{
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
						orderby (p.Overall+(p.AgeIn(SeasonYear)<=21 ? 3 : 0)) descending
						select p).ToArray();
					foreach (Player player in array)
					{
						Recall(player);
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
			return Players.Find((Player x) => x.Id == id) ?? Farm.Find((Player x) => x.Id == id) ?? Independent41.Find(x => x.Id == id);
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

		internal static Player FromVhl(string[] row)
		{
			int team = int.Parse(row[4]);
			int num = int.Parse(row[3]);
			int num2 = int.Parse(row[7]);
			Affiliate affiliate = Affiliate.All.Single((Affiliate x) => x.Id == team);
			bool g = row[2] == "Вратарь";
			bool d = row[2] == "Защитник";
			double num3 = LeagueData.Number(row[8]);
			double num4 = (g ? 91.0 : (d ? 0.25 : 0.45));
			double num5 = (g ? (((num3 > 0.0) ? ((num3 - num4) * (double)num2 / ((double)num2 + 22.0)) : 0.0) * 1.6) : ((num3 - num4 * (double)num2) / (double)(num2 + 24) * (double)(d ? 16 : 13)));
			double readiness = 64.0 + Math.Min(6.0, (double)num2 / (g ? 5.0 : 9.0)) + (double)Math.Min(2, Math.Max(-2, 2005 - num)) + num5;
			string id = row[0];
			int[] array = (from i in Enumerable.Range(0, 6)
				select (int)Math.Round(Measurements.Bound(readiness + (double)(Health.Risk(id + "role" + i) - 50) / 7.0 + (double)(((d && i == 4) || (g && i == 1)) ? 3 : ((g && i == 2) ? (-6) : 0)), 48.0, 83.0))).ToArray();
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
			player.Ceiling = Math.Min(94, num6 + Math.Max(2, 8 + num - 2004 + (Health.Risk(id + "future") - 40) / 5));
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
			p.FaceoffRating = p.Attributes[3];
			p.Familiarity = Enumerable.Repeat(42.0, 4).ToArray();
			p.StartingMarketWage = 3;
			p.StartingMarketRating = p.Overall;
			PlayerModel.Prospect(p);
			p.PrepareDevelopment();
			p.PreparePhysique();
            if (ProfileSchema31==1) p.Initialize31(Day);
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
			foreach (int item2 in Hockey.Teams.Where((int t) => !Affiliate.All.Any((Affiliate a) => a.Parent == t)))
			{
				AddClass(item2, true);
			}
		}

		internal int ReserveClub(int t)
		{
			Affiliate affiliate = (from x in Affiliate.All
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
			for (int i = 0; i < 3; i++)
			{
				string pos = FarmRoles[i];
				int num = Farm.Count((Player player2) => player2.Team == team && player2.Position == pos);
				int num2 = (initial ? (new int[3] { 2, 2, 3 })[i] : Math.Max(0, (new int[3] { 2, 3, 5 })[i] - num));
				if (!initial && i > 0 && num < (new int[3] { 3, 5, 8 })[i])
				{
					num2 = Math.Max(num2, i);
				}
				for (int num3 = 0; num3 < num2; num3++)
				{
					string id = "academy-" + SeasonYear + "-" + team + "-" + i + "-" + num3;
					int num4 = 0;
					string name;
					do
					{
						name = array[rng.Next(array.Length)] + " " + array2[rng.Next(array2.Length)];
					}
					while (++num4 < 60 && (Farm.Any((Player x) => x.Name == name) || Players.Any((Player x) => x.Name == name)));
					int level = rng.Next(63, 73);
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
					player.Source = "Выпускник школы · игровая генерация " + SeasonYear + ".";
					Player p = player;
					AddReserve(p, ReserveClub(team));
				}
			}
		}

		internal bool FarmSlot(int team, int affiliate)
		{
			Affiliate affiliate2 = Affiliate.All.FirstOrDefault((Affiliate x) => x.Id == affiliate && x.Parent == team);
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
			string text = p.Name + " · список отказов до " + DateOf(p.WaiverUntil) + ". Оклад " + p.Wage + " млн ₽. Заявки в разделе «ВХЛ и резерв».";
			Log(text);
			Receive("Лига", "Список отказов", text, Day);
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
			if (!FarmSlot(p.Team, affiliate))
			{
				return "Нет места у партнёра ВХЛ.";
			}
			if (!p.CanGoDirect && !OpenWaiverDate)
			{
				return "Период списка отказов завершён 23 января.";
			}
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
			EndPlayerCommitments(p);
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
			return p.Name + ((p.WaiverUntil > 0) ? " выставлен на 48 часов." : (" переведён в " + Affiliate.NameOf(affiliate) + "."));
		}

		internal bool MayClaim(Player p, int team)
		{
			if (p != null && Farm.Contains(p) && p.WaiverUntil > 0 && p.Team != team && CanRegister(team, p) && Payroll(team) + TradeCharge41(team,p) <= SalaryCap)
			{
				return CanReducePayroll(p.Team, -CapCharge(p));
			}
			return false;
		}

		internal string Claim(Player p)
		{
			if (!MayClaim(p, Club) || Day >= p.WaiverUntil)
			{
				return "Проверьте срок, лимит легионеров, потолок и пол зарплат.";
			}
			if (p.Claims.Contains(Club))
			{
				p.Claims.Remove(Club);
				return "Заявка отозвана.";
			}
			p.Claims.Add(Club);
			return "Заявка подана. Оклад и срок сохраняются. Решение " + DateOf(p.WaiverUntil) + ".";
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
				if (num < RoleSlots(p.Position) + 1 && p.Wage <= MarketWage(p) + 4 && p.Overall >= ((num < RoleSlots(p.Position)) ? 66 : 76) && Cash[t] > Reserve(t) && MayClaim(p, t))
				{
					p.Claims.Add(t);
				}
			}
			int num2 = source.Where((int num3) => p.Claims.Contains(num3) && MayClaim(p, num3)).DefaultIfEmpty(-1).First();
			p.WaiverUntil = 0;
			p.Claims.Clear();
			p.WaiverRanks = null;
			if (num2 < 0)
			{
				FarmNote(old, p.Name + " прошёл список отказов и направлен в " + Affiliate.NameOf(p.AffiliateId) + ".");
				return;
			}
			WaiversWon++;
			Farm.Remove(p);
			Players.Add(p);
			p.AffiliateId = 0;
			MovePlayer(p, num2);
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

		internal string Recall(Player p, bool relief = false)
		{
			if (p == null || !Farm.Contains(p) || p.WaiverUntil > 0 || p.ReturnDay > Day || p.LastFarmGame == Day)
			{
				return "Игрок недоступен. Проверьте отказы, травму и дату последнего матча.";
			}
			int team = p.Team;
			if (!CanRegister(team, p))
			{
				return "В основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			if (p.JuniorRights && !relief && Payroll(team) + p.Wage > SalaryCap)
			{
				return "Для вызова из резерва нужны " + p.Wage + " млн ₽ под потолком.";
			}
			string text = Affiliate.NameOf(p.AffiliateId);
			Farm.Remove(p);
			Players.Add(p);
			p.ShortUntil = (p.AffiliateId = 0);
			if (p.JuniorRights)
			{
				if (!relief)
				{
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
				where p.Team == team && p.Position == "Вратарь" && p.ReturnDay <= Day && p.WaiverUntil == 0 && p.LastFarmGame != Day && CanRegister(team, p)
				orderby (double)p.Overall * p.Efficiency() descending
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
				if (players.Any(predicate))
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
					FarmNote(p.Team, p.Name + " завершил экстренную подмену.");
				}
			}
			Player[] array2 = Farm.Where((Player x) => x.ShortUntil > 0 && x.ShortUntil <= Day).ToArray();
			foreach (Player p2 in array2)
			{
				StartWaiver(p2);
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
			foreach (int t in Hockey.Teams.Where((int num6) => !Managed(num6)))
			{
				string[] farmRoles = FarmRoles;
				foreach (string pos in farmRoles)
				{
					int num5 = RoleSlots(pos);
					List<Player> players2 = Players;
					Func<Player, bool> predicate2 = (Player player3) => player3.Team == t && player3.Position == pos && player3.ReturnDay <= Day;
					Player[] array4 = (from player3 in players2.Where(predicate2)
						orderby player3.Overall descending
						select player3).ToArray();
					Player player = (from player3 in Farm
						where player3.Team == t && player3.Position == pos && player3.ReturnDay <= Day && player3.WaiverUntil == 0 && Day - player3.AssignedDay >= 7
						orderby (double)player3.Overall + 0.012 * CoachDevelopment(t, player3) descending
						select player3).FirstOrDefault();
					if (player != null && ((array4.Length < num5 && (array4.Length > 0 || pos != "Вратарь")) || (array4.Length == num5 && player.Overall >= array4.Last().Overall + 2)))
					{
						Recall(player);
					}
					if (array4.Length > num5 + 1 && OpenWaiverDate)
					{
						Player player2 = array4.Last();
						if (player2.Overall < 80 && Day - player2.ClubEntryDay > 40 && player2.AppearanceDays.Count((int x) => x >= Day - 28) < 4 && (player2.CanGoDirect || player2.Wage > MarketWage(player2) || player2.Overall < 72))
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
			ClubAccount clubAccount = Accounts[i];
			return (AnnualWages(i) * 114 / 100 + AnnualStaff(i) + AnnualOperations(i)) / 12 + MonthlyUpkeep(i) + Math.Min(clubAccount.Debt, 5000000L) + clubAccount.Debt / 100 + Math.Max(0L, -Money(i)) * 18 / 1000;
		}

		internal long MonthlyGuaranteed(int i)
		{
			return AnnualSupport(i) / 12 + PartnerBase(i, Accounts[i].Agreement) / 12;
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
				plan = ((Managed(i)) ? b.PricePlan : ((ProfileFor(i).Target <= 6) ? 3 : ((b.Loyalty < 48.0) ? 1 : 2)));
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
			return source.OrderByDescending((ClubEntry g) => g.Net).First().Price;
		}

		internal void ReviewSupport(int team)
		{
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
			if (p.Team < 0 || (Managed(p.Team) && !Assisted(p.Team)) || Payroll(p.Team) > SalaryCap)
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
			foreach (int team in Hockey.Teams.Where((int t) => !Managed(t) || Assisted(t)))
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Team == team && !p.Retired;
				Player[] source = players.Where(predicate).ToArray();
				Player player = (from p in (from p in source
						group p by p.Position).SelectMany((IGrouping<string, Player> g) => g.OrderByDescending((Player p) => TradeValue(p, team)).Skip((g.Key == "Вратарь") ? 3 : ((g.Key == "Защитник") ? 8 : 14)))
					where p.ContractEnd41==0 && !p.Signed && p.LastSeasonGames < 20 && p.Overall < 83 && p.ReturnDay <= Day && Day - p.ClubEntryDay >= 180 && CanReducePayroll(team, -CapCharge(p))
					orderby p.Wage - MarketWage(p) descending
					select p).FirstOrDefault();
				if (player != null && !Managed(team))
				{
					EndPlayerCommitments(player);
					player.Team = -1;
					player.Role = null;
					player.ClubEntryDay = -1;
					ContinueGenerated(player);
					player.Years = 0;
					player.ReviewFrom = -1;
					player.AppearanceDays.Clear();
					Log(Hockey.Clubs[team] + " не продлевает соглашение · " + player.Name + " выходит на рынок.");
				}
				int num = SalaryFloor - Payroll(team);
				if (num <= 0)
				{
					continue;
				}
				Player[] array = (from p in source
					where p.ContractStartSeason==SeasonYear && p.Team == team && CapCharge(p) > 0
					orderby MarketWage(p) - CapCharge(p) descending, p.LastSeasonGames descending
					select p).ToArray();
				int num2 = num;
				Player[] array2 = array;
				foreach (Player player2 in array2)
				{
					int num4 = Math.Min(num, Math.Max(1, Math.Min(14, MarketWage(player2) - CapCharge(player2))));
					player2.Wage += num4;
					num -= num4;
					if (num <= 0)
					{
						break;
					}
				}
				if (num > 0 && array.Length > 0)
				{
					for (int num5 = 0; num5 < array.Length; num5++)
					{
						if (num <= 0)
						{
							break;
						}
						int num6 = (num + array.Length - num5 - 1) / (array.Length - num5);
						array[num5].Wage += num6;
						num -= num6;
					}
				}
				if (num2 > num)
				{
					Log(Hockey.Clubs[team] + " · пересмотр окладов на " + (num2 - num) + " млн ₽ для выполнения минимума лиги.");
				}
			}
		}

		internal void ReviewBench()
		{
			int num = Day - August(SeasonYear);
			bool flag = num == 130 || num == 266;
			int[] array = (flag ? (from x in Standings()
				select x.Club).ToArray() : null);
			foreach (int team in Hockey.Teams.Where((int t) => !Managed(t)))
			{
				List<StaffContract> staffDeals = StaffDeals;
				Func<StaffContract, bool> predicate = (StaffContract d) => d.Club == team && d.Role == 0;
				StaffContract deal = staffDeals.FirstOrDefault(predicate);
				bool flag2 = deal != null && deal.Until <= Day;
				if (deal != null && !flag2 && !flag)
				{
					continue;
				}
				ClubAccount clubAccount = Accounts[team];
				bool flag3 = flag && Array.IndexOf(array, team) + 1 - ProfileFor(team).Target >= ((num == 130) ? 8 : 5) && (clubAccount.LastBoardReview < 0 || Day - clubAccount.LastBoardReview >= 240);
				if (deal != null && !flag3)
				{
					if (flag2)
					{
						deal.Until = Day + 365;
					}
					continue;
				}
				int preferred = ((deal == null) ? Hockey.StartingStyle[team] : ClubStyle(team));
				StaffCandidate staffCandidate = (from p in PeopleMarket
					where p.Role == 0 && (p.Origin == null || MarketOrigin(p) == "Свободен") && !StaffDeals.Any((StaffContract d) => d.Name == p.Name) && (deal == null || Cash[team] >= Reserve(team) + p.Price)
					orderby (double)(p.StyleRating(preferred) + ChangeOf(p.Name)) + 0.25 * (double)Grade(p) - 0.18 * (double)p.Price descending
					select p).FirstOrDefault();
				if (staffCandidate == null)
				{
					if (flag2)
					{
						deal.Until = Day + 365;
					}
					continue;
				}
				if (deal != null)
				{
					EndStaffContract(deal);
				}
				if (staffCandidate.Origin != null && !ReleasedOutside.Contains(staffCandidate.Name))
				{
					ReleasedOutside.Add(staffCandidate.Name);
				}
				if (deal != null)
				{
					Post(team, new ClubEntry
					{
						Day = Day,
						StaffCost = (long)staffCandidate.Price * 1000000L,
						Description = "Перестройка штаба · " + staffCandidate.Name
					});
				}
				StaffDeals.Add(new StaffContract
				{
					Name = staffCandidate.Name,
					Role = 0,
					Club = team,
					Previous = 70,
					Until = Day + 365,
					Salary = staffCandidate.Price
				});
				clubAccount.LastBoardReview = Day;
				HeadMoves++;
				Log(Hockey.Clubs[team] + " · " + ((deal == null) ? "назначение главного тренера" : (deal.Name + " покидает пост по итогам выступления")) + " · новый тренер " + staffCandidate.Name);
			}
		}

		public bool IsForeign(Player p)
		{
			return ForeignQuota.Counts(p, SeasonYear);
		}

		internal bool CanRegister(int club, Player p, Player leaving = null)
		{
			if (ForeignQuota.Applies(club) && !(p.Position != "Вратарь") && IsForeign(p))
			{
				return !Players.Any((Player x) => x != leaving && x != p && x.Team == club && !x.Retired && x.Position == "Вратарь" && IsForeign(x));
			}
			return true;
		}

		internal IEnumerable<Player> ClubForeign()
		{
			return from g in Players.Where((Player p) => p.Team == Club && !p.Retired && IsForeign(p)).GroupBy(ForeignQuota.Key)
				select (from p in g
					orderby p.ReturnDay > Day, p.Id != g.Key
					select p).First();
		}

		internal MatchSelection ClubSelection()
		{
			return SelectSquad(Club, Style, (NextStartingGoalie == null) ? null : Players.FirstOrDefault((Player p) => p.Id == NextStartingGoalie));
		}

		private Player[] WithinLimit(Player[] ranked, int places, int limit)
		{
			int used = 0;
			return ranked.Where((Player p) => !IsForeign(p) || ++used <= limit).Take(places).ToArray();
		}

		internal MatchSelection SelectSquad(int team, int style, Player starter)
		{
			Player[] pool = ForeignQuota.Unique(Players.Where((Player p) => p.Team == team && !p.Retired && p.ReturnDay <= Day)).ToArray();
			Func<string, Player[]> func = (string pos) => ProjectUnit(team, pos, style, int.MaxValue, pool.Where((Player p) => p.Position == pos));
			bool flag = ForeignQuota.Applies(team);
			Player[] array = (from p in func("Вратарь")
				orderby p == starter descending
				select p).ToArray();
			Player[] array2 = (flag ? WithinLimit(array, 2, 1) : array.Take(2).ToArray());
			Player[] forwards = func("Нападающий");
			Player[] defence = func("Защитник");
			MatchSelection matchSelection = new MatchSelection();
			matchSelection.Forwards = forwards.Take(12).ToArray();
			matchSelection.Defenders = defence.Take(6).ToArray();
			matchSelection.Keepers = array2;
			MatchSelection matchSelection2 = matchSelection;
			if (!flag || matchSelection2.All.Count(IsForeign) <= 5)
			{
				return PlannedSquad41(team, matchSelection2);
			}
			int num = 5 - array2.Count(IsForeign);
			int num2 = -1;
			int num3 = int.MaxValue;
			for (int num4 = 0; num4 <= num; num4++)
			{
				Player[] array3 = WithinLimit(forwards, 12, num4);
				Player[] array4 = WithinLimit(defence, 6, num - num4);
				int num5 = array3.Length + array4.Length;
				int num6 = array3.Select((Player p, int i) => Array.IndexOf(forwards, p) - i).Sum() + array4.Select((Player p, int i) => Array.IndexOf(defence, p) - i).Sum();
				if (num5 > num2 || (num5 == num2 && num6 < num3))
				{
					num2 = num5;
					num3 = num6;
					matchSelection2.Forwards = array3;
					matchSelection2.Defenders = array4;
				}
			}
			if (array2.Length == 2 && IsForeign(array2[1]) && num2 < 18)
			{
				Player player = array.Skip(1).FirstOrDefault((Player p) => !IsForeign(p));
				if (player != null)
				{
					Player[] array5 = WithinLimit(forwards, 12, matchSelection2.Forwards.Count(IsForeign) + 1);
					Player[] array6 = WithinLimit(defence, 6, matchSelection2.Defenders.Count(IsForeign) + 1);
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
			return PlannedSquad41(team, matchSelection2);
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
			int num = 1 + Players.Count((Player x) => x.Team == team && x.Position == p.Position && CoachScore(x, team, style) >= ability);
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
			double num6 = 0.75 * num3 + 0.25 * num4;
			int num7 = Priority(p);
			OfferEvaluation offerEvaluation = new OfferEvaluation();
			offerEvaluation.Offer = o;
			offerEvaluation.Minutes = num6;
			offerEvaluation.Strength = num5;
			offerEvaluation.Money = ((num7 == 0) ? 1.55 : 1.0) * 100.0 * ((double)o.Wage + (double)o.Signing / (double)o.Years) / (double)Math.Max(1, p.Wage);
			offerEvaluation.Opportunity = ((num7 == 1) ? 3.5 : 1.2) * num6 * ((p.Position == "Вратарь") ? 0.5 : 1.0);
			offerEvaluation.Ambition = ((num7 == 2) ? 5.0 : 1.1) * num5;
			offerEvaluation.Term = (double)(((p.AgeIn(SeasonYear) >= 31) ? 4 : ((p.AgeIn(SeasonYear) <= 23) ? (-2) : 2)) * (o.Years - 1)) - Math.Min(12.0, (double)Accounts[team].OverdraftDays / 4.0) - Math.Max(0.0, num4 - num3) * 0.55;
			offerEvaluation.Fit = 0.15 * (double)EstimatedFit(p, team, style);
			return offerEvaluation;
		}

		private List<OfferEvaluation> Ranked(Player p, IEnumerable<AgentOffer> offers, int due)
		{
			return (from o in offers
				where CanRegister(o.Club, p) && Payroll(o.Club) + o.Wage + o.Signing <= (Managed(o.Club)?SalaryCap:AiLimit41(o.Club)) && (o.Signing == 0 || Cash[o.Club] >= o.Signing)
				select EvaluateOffer(p, o) into v
				orderby v.Total descending, v.Offer.Wage descending, (v.Offer.Club + due + p.Id.Length) % Hockey.Clubs.Length
				select v).ToList();
		}

		public string IceTimeEstimate(Player p, int role)
		{
			OfferEvaluation offerEvaluation = EvaluateOffer(p, new AgentOffer
			{
				Club = Club,
				Role = role,
				Years = 2
			});
			return offerEvaluation.Minutes.ToString("F1") + " мин/игру";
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
			int due = list[0].Due;
			List<OfferEvaluation> list2 = Ranked(p, list, due);
			return "Выбор " + DateOf(due) + " · " + ((list2.Count == 0) ? "проверка условий" : ("предварительно — " + Hockey.Clubs[list2[0].Offer.Club])) + "\r\n" + string.Join(" / ", list.Select((AgentOffer o) => (o.Club != Club) ? ("Есть заявка " + Hockey.Clubs[o.Club]) : ("Ваше: " + o.Wage + " млн, " + o.Years + " г., " + Hockey.Roles[o.Role] + " • бонус " + o.Signing + " млн")).ToArray());
		}

		public string Withdraw(Player p)
		{
			if (AgentOffers.RemoveAll((AgentOffer o) => o.PlayerId == p.Id && o.Club == Club) <= 0)
			{
				return "Действующего предложения нет.";
			}
			return "Ваше предложение отозвано.";
		}

		internal string SubmitFreeAgentOffer(Player p, int buyer, int wage, int years, int role, int signing = 0)
		{
			if (p == null || !Players.Contains(p) || p.Retired || p.Team >= 0 || buyer < 0 || buyer >= Hockey.Clubs.Length || years < 1 || years > 4 || role < 0 || role > 2 || signing < 0 || signing > 30 || wage < 1 || signing > Math.Max(0, Cash[buyer]) || wage + signing / years < Quote(p, buyer, false, years, role, 2).Accept || wage > SalaryCap - Payroll(buyer) - signing)
			{
				return "Предложение не соответствует условиям агента или потолку.";
			}
			if (!CanRegister(buyer, p))
			{
				return "В основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			AgentOffer[] array = AgentOffers.Where((AgentOffer o) => o.PlayerId == p.Id).ToArray();
			AgentOffer agentOffer = array.FirstOrDefault((AgentOffer o) => o.Club == buyer);
			if (agentOffer == null)
			{
				AgentOffer agentOffer2 = new AgentOffer();
				agentOffer2.Club = buyer;
                if (Room != null) agentOffer2.BidId = Wire.NewId();
				agentOffer2.PlayerId = p.Id;
				agentOffer2.Due = ((array.Length == 0) ? (Day + 1) : array[0].Due);
				agentOffer = agentOffer2;
				AgentOffers.Add(agentOffer);
			}
			agentOffer.Signing = signing;
			agentOffer.Wage = wage;
			agentOffer.Years = years;
			agentOffer.Role = role;
			if (Room != null) return "Заявка принята. Выбор агента " + DateOf(agentOffer.Due) + ".";
			return "Агент готов обсуждать контракт. " + OfferStatus(p) + ".";
		}

		private int ComputerWage(Player p, int buyer, int healthy, int payroll, int requested)
		{
			int num = ((p.Position == "Вратарь") ? 2 : ((p.Position == "Защитник") ? 6 : 12));
			int num3 = SalaryCap - payroll;
			int num4 = requested;
			double num5 = (double)(FinanceSkill(buyer) - 60) / 40.0;
			double num6 = (double)EstimatedFit(p, buyer, ClubStyle(buyer)) + ScoutDeviation(p, buyer);
			double num7 = ((healthy >= num) ? 1 : 4);
			double num8 = (AgentOffers.Any((AgentOffer o) => o.PlayerId == p.Id && o.Club != buyer) ? 1.5 : 0.0);
			double num9 = num7 + num8 + Math.Max(-2.0, Math.Min(4.0, (num6 - 79.0) * 0.35)) + (0.09 - 0.13 * num5) * (double)num4;
			if (num3 < 70)
			{
				num9 -= num5 * (double)num4 * 0.04;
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
			foreach (int buyer in Hockey.Teams.Where((int t) => !Managed(t)))
			{
				foreach (var offer in EvaluateFreeAgents(buyer, candidates).ToList())
					SubmitFreeAgentOffer(offer.Player, buyer, offer.Wage, 2, 1);
			}
		}

		private void OpenComputerSearch()
		{
			if (Day % 7 != 2)
			{
				return;
			}
			var free = Players.Where(p => !p.Retired && p.Team < 0).ToArray();
			foreach (int buyer in Hockey.Teams.Where(t => !Managed(t)))
				OpenSearchFor(buyer, free);
		}

		private void OpenSearchFor(int buyer, Player[] free)
		{
			var best = EvaluateFreeAgents(buyer, free).OrderByDescending(o => o.Value)
				.ThenBy(o => o.Player.Id, StringComparer.Ordinal).FirstOrDefault();
			if (best != null)
			{
				var player = best.Player;
				SubmitFreeAgentOffer(player, buyer, best.Wage, 2, 1);
				int due = AgentOffers.First((AgentOffer o) => o.PlayerId == player.Id).Due;
				if (Room != null) return;
                Receive(Hockey.Clubs[buyer], "Конкуренция за игрока", player.Name + " получил предложение. Подайте свои условия до перехода на " + DateOf(due) + ".", Day);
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
				AgentOffers.RemoveAll((AgentOffer o) => o.PlayerId == id);
				if (player == null || player.Team >= 0)
				{
					continue;
				}
				List<OfferEvaluation> list3 = Ranked(player, list2, list2[0].Due);
				if (list3.Count == 0)
				{
					if (Room != null) { NotifyBidders(list2, player, "Условия не подтверждены. Договор не подписан."); continue; }
                    Receive("Агент " + player.Name, "Переговоры завершены", "Ни один клуб не смог подтвердить условия и место под потолком.", Day);
					continue;
				}
				OfferEvaluation offerEvaluation = list3[0];
				AgentOffer offer = offerEvaluation.Offer;
				string text = ((list3.Count > 1) ? ("Наибольшее преимущество — " + offerEvaluation.AdvantageOver(list3[1]) + ". Альтернатива: " + Hockey.Clubs[list3[1].Offer.Club] + ", " + list3[1].Offer.Wage + " млн ₽, " + list3[1].Minutes.ToString("F1") + " мин/игру.") : ((list2.Count > 1) ? "Остальные заявки не прошли итоговую проверку." : "К сроку решения осталась одна подходящая заявка."));
				player.MarketAdjustmentAtSigning = MarketAdjustment(player);
				MovePlayer(player, offer.Club, offer.BidId);
				player.Wage = offer.Wage;
				player.Years = offer.Years;
				player.ContractStartSeason = ((Date.Month >= 6 && Date.Month < 8) ? (SeasonYear + 1) : SeasonYear);
				player.Role = Hockey.Roles[offer.Role];
				player.Signed = true; StartContract41(player);
				PaySigning(player, offer.Signing);
				if (Managed(player.Team))
				{
					AsManager(player.Team, () => Acquisition(player, 33, offer.Signing));
				}
				player.ClubEntryDay = Day;
				player.ReviewFrom = Day;
				player.AppearanceDays.Clear();
				Talks.RemoveAll((Talk t) => t.PlayerId == id);
				string text2 = Hockey.Clubs[player.Team] + ". Подписан " + player.Name + " на " + player.Years + " г. за " + player.Wage + " млн ₽/сезон. " + player.Role + "." + ((offer.Signing == 0) ? "" : (" Подписной бонус " + offer.Signing + " млн ₽."));
				Log(text2);
				if (Room != null) { NotifyBidders(list2, player, "Игрок выбрал «" + Hockey.Clubs[player.Team] + "»."); continue; }
                Receive(player.Name, "Решение по контракту", text2 + "\r\nПриоритет — " + PlayerPriority(player) + ". Ожидает " + offerEvaluation.Minutes.ToString("F1") + " мин/игру. " + text, Day);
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
			string text = ((p.ReturnDay > Day) ? ("Вне заявки до " + DateOf(p.ReturnDay)) : "Допущен к игре");
			Injury injury = Injuries.LastOrDefault((Injury x) => x.PlayerId == p.Id);
			if (p.ReturnDay > Day && injury != null)
			{
				text = injury.Description + " • " + (p.ReturnDay - Day) + " дн. до допуска • " + text;
			}
			return "Склонность к нарушениям " + p.FoulRisk + "/100 • " + text + ((p.RehabDays > 0) ? (" · набор формы ещё " + p.RehabDays + " дн.") : "") + ((p.RecoveryLoss > 0) ? " · последствия тяжёлой травмы" : "") + " · риск травмы " + p.InjuryRisk + "/100 (игровая оценка)";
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
				Player player = players.Find(match2);
				if (player == null)
				{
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
				if (injury == null)
				{
					injury = Health.Draw(random, sk, player.InjuryRisk, match.Day);
				}
				if (injury != null)
				{
					RegisterInjury(player, injury, random);
					string text2 = player.Name + " · " + injury.Description + ". Пропускает " + (injury.ReturnDay - match.Day - 1) + " дн. Допуск " + DateOf(player.ReturnDay) + "." + text;
					match.Events.Add("После матча · " + text2);
					Log(text2);
					MailTo(player.Team, "Врач клуба", "Травма после матча", text2, Day, player.Id, injury.OpponentId);
				}
			}
		}

		private void ReportRecoveries()
		{
			foreach (Player item in Players.Where((Player player) => player.RehabDays > 0))
			{
				item.RehabDays--;
			}
			foreach (Player p in Players.Where((Player player) => player.ReturnDay == Day))
			{
				List<Injury> injuries = Injuries;
				Func<Injury, bool> predicate = (Injury i) => i.PlayerId == p.Id && i.ReturnDay == Day;
				Injury injury = injuries.LastOrDefault(predicate);
				p.RehabDays = ((injury != null) ? injury.Reconditioning : 0);
				string text = p.Name + " допущен к играм." + ((p.RehabDays > 0) ? (" На набор формы отведено " + p.RehabDays + " дн.") : "") + ((injury != null && injury.PotentialLoss > 0) ? " Штаб понизил прогноз развития после травмы." : "");
				Log(text);
				MailTo(p.Team, "Врач клуба", "Возвращение в состав", text, Day);
			}
		}

		public void ToggleInterest(Player player)
		{
			if (player != null && Players.Contains(player) && !Watchlist.Remove(player.Id))
			{
				Watchlist.Add(player.Id);
			}
		}

		private static Career OpeningBase(int club)
		{
			Career career = new Career();
			career.HasCalendar = true;
			career.Club = club;
			career.Style = Hockey.StartingStyle[club];
			career.Players = People.Start();
			career.OtherPayroll = new int[2] { 660, 490 };
			career.Cash = new int[2] { 340, 180 };
			Career career2 = career;
			PilotRoster.Expand(career2);
			LeagueExpansion.Prepare(career2);
			career2.AssessOpeningRoster();
			return career2;
		}

		public static Career New(int club)
		{
			return New(club, null);
		}

		internal static Career New(int club, int? seed)
		{
			Career career = OpeningBase(club);
			if (seed.HasValue)
			{
				career.BargainingSeed = seed.Value;
				career.AudienceSeed = seed.Value ^ 0x317F;
			}
			career.Players.RemoveAll((Player p) => ForeignQuota.Key(p) != p.Id);
			career.ApplyPlayerModel(true);
			career.PrepareStyles();
			career.RepairNumbers();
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
			career.StartProfiles31();
			career.AccrueRoster();
			career.TrackOffice();
			career.CaptureSeason();
			career.Log("Открыта предсезонная подготовка клубов.");
			career.Receive(Hockey.Coaches[club], "План на сборы", "Прошу оценить состав к началу сборов. В штабе можно обсудить игровую систему.", 0);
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
			if (bonus > 0)
			{
				Post(p.Team, new ClubEntry
				{
					Day = Day,
					Bonus = (long)bonus * 1000000L,
					Signing = bonus,
					Description = "Подписной бонус • " + p.Name
				});
			}
		}

		internal int SigningCharge(int club)
		{
			if (Accounts != null)
			{
				int from = August(SeasonYear);
				return Accounts[club].Journal.Where(x => x.Day >= from).Sum(x => x.Signing);
			}
			return 0;
		}

		public int Payroll(int club)
		{
			return ExtraCap41(club) + SigningCharge(club) + OtherPayroll[club] + FarmPayroll(club) + Players.Where((Player p) => p.Team == club).Sum((Player p) => CapCharge(p));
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
			SubmitComputerResponses();
			TrainStyles();
			RecoverMorale();
			PracticeDay();
			Day++;
			ReviewDeals41();
			if (Day >= August(SeasonYear + 1))
			{
				OpenNewSeason(true);
			}
			ReleaseAgents040();
			FarmMorning();
			AccrueRoster();
			FinanceDay();
			ReportRecoveries();
			ExpireStaff();
			TrackOffice();
			if (!beforeFixtures || (!Schedule(SeasonYear).Any((Fixture f) => f.Day == Day) && !Series.Any((CupSeries s) => s.Champion() < 0 && s.NextDay() == Day)))
			{
				await FinishLeagueDate(viewer);
			}
			else
			{
				PendingFixtures = true;
			}
		}

		private async Task FinishLeagueDate(OfficialViewer viewer)
		{
			await PlayLeagueDay(viewer);
			FarmEvening();
			YouthDay41();
			TopBonus41();
			TrackDevelopment();
			CheckSeasonAwards();
			ForManagers(ReviewRoles);
			ForManagers(RunMarketDay);
			ResolveAgents();
			OpenComputerSearch();
            ForManagers(ManagerMorning);
        }

        private void ManagerMorning()
        {
			foreach (Report item in Reports.Where((Report r) => r.StartedDay >= 0 && r.ReadyDay > Day && r.PreliminaryTerms == null && Day >= r.StartedDay + (r.ReadyDay - r.StartedDay + 1) / 2))
			{
				Player player = FindPro(item.PlayerId);
				if (player != null)
				{
					item.PreliminaryTerms = FinancialEstimate(player, item.Span * 2);
					Receive(item.Author, "Предварительные условия", player.Name + " · " + DateOf(Day) + "\r\n" + item.PreliminaryTerms, Day);
				}
			}
			foreach (Report item2 in Reports.Where((Report r) => r.ReadyDay == Day))
			{
				Player player2 = FindPro(item2.PlayerId);
				if (player2 != null)
				{
					Observe31(player2, item2);
					item2.FinalTerms = FinancialEstimate(player2, item2.Span);
					Receive(item2.Author, "Отчёт готов", player2.Name + ". Потенциал: " + Potential(player2) + "\r\n" + item2.FinalTerms, Day);
				}
			}
			if (Day % 9 == 3)
			{
				RequestReinforcement();
			}
		}

		private Report Best(Player p)
		{
			return (from r in Reports
				where r.PlayerId == p.Id && r.ReadyDay <= Day
				orderby r.Span
				select r).FirstOrDefault();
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

		public Report Working(ScoutProfile s)
		{
			return Reports.FirstOrDefault((Report r) => r.Author == s.Name && r.ReadyDay > Day);
		}

		public string Hire(ScoutProfile s)
		{
			if (!ScoutProfile.Market.Contains(s))
			{
				return "Выберите специалиста.";
			}
			if (EmployedThrough(s) > Day)
			{
				return "Договор уже оплачен.";
			}
			if (Cash[Club] < s.Price)
			{
				return "Недостаточно средств в бюджете клуба.";
			}
			ScoutContract scoutContract = Scouts.Find((ScoutContract x) => x.Name == s.Name);
			if (scoutContract == null)
			{
				ScoutContract scoutContract2 = new ScoutContract();
				scoutContract2.Name = s.Name;
				scoutContract = scoutContract2;
				Scouts.Add(scoutContract);
			}
			scoutContract.ThroughDay = Day + 30;
			Cash[Club] -= s.Price;
			return "Договор оплачен до " + DateOf(scoutContract.ThroughDay) + ". Списано " + s.Price + " млн ₽.";
		}

		public string AssignmentIssue(Player p, ScoutProfile s)
		{
			if (p == null || !Players.Contains(p))
			{
				return "Выберите хоккеиста.";
			}
			if (!ScoutProfile.Market.Contains(s))
			{
				return "Выберите скаута.";
			}
			if (EmployedThrough(s) <= Day)
			{
				return "Сначала наймите скаута.";
			}
			Report report = Working(s);
			if (report != null)
			{
				return "Скаут занят до " + DateOf(report.ReadyDay) + ".";
			}
			if (Reports.Any((Report r) => r.PlayerId == p.Id && r.ReadyDay > Day))
			{
				return "По этому игроку уже готовится отчёт.";
			}
			if (EmployedThrough(s) < Day + s.Days)
			{
				return "Оставшегося срока договора недостаточно для этого задания.";
			}
			Report report2 = Best(p);
			if (report2 == null || report2.Span > s.Span || !Reports.Any((Report r) => r.PlayerId == p.Id && r.Span <= s.Span && r.FinalTerms != null))
			{
				return null;
			}
			return "В клубе уже есть отчёт такой же или большей точности.";
		}

		public string Assign(Player p, ScoutProfile s)
		{
			string text = AssignmentIssue(p, s);
			if (text != null)
			{
				return text;
			}
			Reports.Add(new Report
			{
				PlayerId = p.Id,
				Author = s.Name,
				StartedDay = Day,
				ReadyDay = Day + s.Days,
				Span = s.Span
			});
			return s.Name + " изучает игрока " + p.Name + ". Отчёт к " + DateOf(Day + s.Days) + ".";
		}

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
			if (MatchesOn(Day).Any())
			{
				return;
			}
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

		private int ObservationPoints(Player p)
		{
			int num = Math.Max(0, Day - p.ClubEntryDay);
			return num + 4 * p.AppearanceDays.Count + ((!p.Signed) ? 14 : 0);
		}

		private int StaffSkillSpan(Player p)
		{
			int num = ObservationPoints(p);
			if (num >= 84 && p.AppearanceDays.Count >= 5)
			{
				return 1;
			}
			if (num < 14)
			{
				return 4;
			}
			return 2;
		}

		private int StaffPotentialSpan(Player p)
		{
			int num = ObservationPoints(p);
			if (num < 42)
			{
				if (num < 14)
				{
					return 8;
				}
				return 4;
			}
			return 2;
		}

		public string ObservationSummary(Player p)
		{
			return "Наблюдения штаба · дней под наблюдением: " + Math.Max(0, Day - p.ClubEntryDay) + " · выходов на лёд за клуб в карьере: " + p.AppearanceDays.Count + "\r\n" + HockeyHistory.PreviousClub(p) + (p.Signed ? "" : " · знаком штабу к началу сборов");
		}

		private int SkillSpan(Player p)
		{
			Report report = Best(p);
			int num = Math.Min(p.Known ? 8 : 16, (report == null) ? 16 : report.Span);
			if (p.Team != Club)
			{
				return num;
			}
			return Math.Min(num, StaffSkillSpan(p));
		}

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
			int span = SkillSpan(p);
			return Range(Low(value, span), High(value, span));
		}

		public string Skill(Player p, int i)
		{
			return VisibleAttribute(p, p.Attributes[i]);
		}

		public string VisibleFit(Player p)
		{
			return VisibleFit(p, Style);
		}

		public string VisibleFit(Player p, int style)
		{
			int span = SkillSpan(p);
			return Range(Hockey.Fit(p, style, (int v) => Low(v, span)), Hockey.Fit(p, style, (int v) => High(v, span)));
		}

		private int RequestedWage(Player p, int years, int role)
		{
			return Math.Max(1, (int)Math.Ceiling((double)MarketWage(p) * ((p.Team < 0) ? 1.0 : 1.1)) + (2 - years) * ((p.AgeIn(SeasonYear) >= 31) ? 3 : 2) + (1 - role) * 3 + ((p.Team >= 0 && years > 2 && p.AgeIn(SeasonYear) < 24) ? ((years - 2) * 4) : 0));
		}

		private int ClubFee(Player p)
		{
			if (p.Team >= 0)
			{
				return (int)Math.Ceiling((double)MarketWage(p) * 0.65) + ReplacementPremium(p);
			}
			return 0;
		}

		private static string MoneyRange(int amount, int span)
		{
			int num = Low(amount, span);
			return num + "–" + (num + span - 1) + " млн ₽";
		}

		private string FinancialEstimate(Player p, int span)
		{
			string text = ((p.Team < 0) ? "Свободный агент. Действующего клубного оклада нет." : ("За сезон в «" + Hockey.Clubs[p.Team] + "»: " + p.Wage + " млн ₽/сезон (" + (p.Signed ? "игровой контракт" : ((p.Source != null && p.Source.StartsWith("Июльский")) ? "игровая оценка" : "оценка прессы")) + ")."));
			if (p.Team == Club)
			{
				return text + "\r\nИгрок входит в ваш состав.";
			}
			return text + "\r\nОценка гарантированной суммы за сезон " + MoneyRange(RequestedWage(p, 2, 1), Math.Max(6, span)) + " (2 года, основной состав).\r\n" + ((p.Team < 0) ? "Компенсация клубу: 0 ₽." : ("Ориентир скаута по компенсации: " + MoneyRange(ClubFee(p), Math.Max(6, span)) + " единовременно."));
		}

		public string ReportTerms(Player p)
		{
			Report report = (from r in Reports
				where r.PlayerId == p.Id && (r.FinalTerms != null || r.PreliminaryTerms != null)
				orderby (r.FinalTerms == null) ? (r.Span * 2) : r.Span, r.ReadyDay descending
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
			Report report = Best(p);
			if (report != null || p.Known || p.Team == Club)
			{
				int num = ((report == null) ? 16 : report.Span);
				string text = ((report == null) ? "публичная оценка" : ("отчёт скаута " + report.Author));
				if (p.Team == Club && (report == null || StaffPotentialSpan(p) < num))
				{
					num = StaffPotentialSpan(p);
					text = "оценка штаба";
				}
				return Range(Math.Max(p.Overall, Low(p.Ceiling, num)), High(p.Ceiling, num)) + " · " + text;
			}
			Report report2 = Reports.Find((Report r) => r.PlayerId == p.Id && r.ReadyDay > Day);
			if (report2 != null)
			{
				return "Отчёт к " + DateOf(report2.ReadyDay);
			}
			return "Неизвестен";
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

		public string Offer(Player p, int wage, int years, int role, int fee, int bonus = 0)
		{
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
			if (bonus < 0 || bonus > 30 || wage < 1 || years < 1 || years > 4 || role < 0 || role > 2 || fee < 0)
			{
				return "Проверьте условия.";
			}
			if (p.Team < 0)
			{
				fee = 0;
			}
			int num = wage + bonus / years;
			if (Payroll(Club) + wage + bonus > SalaryCap)
			{
				return "Предложение превышает потолок " + SalaryCap + " млн ₽. Раунд не потрачен.";
			}
			if ((long)fee + (long)bonus > Cash[Club])
			{
				return "Для компенсации и бонуса недостаточно денег. Раунд не потрачен.";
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
				talk.BlockedUntil = 0;
				talk.WageSteps = (talk.FeeSteps = (talk.PreviousWage = (talk.PreviousFee = 0)));
			}
			talk.Round++;
			if (talk.Round > 1 && fee > talk.PreviousFee)
			{
				talk.FeeSteps++;
			}
			if (years != talk.PreviousYears || role != talk.PreviousRole)
			{
				talk.WageSteps = 0;
			}
			else if (talk.Round > 1 && num > talk.PreviousWage + talk.PreviousBonus / years)
			{
				talk.WageSteps++;
			}
			talk.PreviousBonus = bonus;
			talk.PreviousFee = fee;
			talk.PreviousWage = wage;
			talk.PreviousYears = years;
			talk.PreviousRole = role;
			Terms terms = Quote(p, Club, false, years, role, talk.WageSteps);
			Terms terms2 = Quote(p, Club, true, years, role, talk.FeeSteps);
			string text;
			if (p.Position == "Вратарь" && p.Team >= 0 && Players.Count((Player x) => x.Team == p.Team && x.Position == p.Position) == 1)
			{
				text = "Клубу нужен вратарь взамен. Предложите обмен.";
			}
			else
			{
				if (fee >= terms2.Accept && num >= terms.Accept)
				{
					if (p.Team < 0)
					{
						Talks.Remove(talk);
						return SubmitFreeAgentOffer(p, Club, wage, years, role, bonus);
					}
					if (p.Team >= 0)
					{
						Cash[p.Team] += fee;
					}
					Cash[Club] -= fee;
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
					Acquisition(p, 32, bonus);
					text = "Подписан " + p.Name + ": " + wage + " млн ₽/сезон, срок " + years + " г., " + p.Role + "." + ((bonus == 0) ? "" : (" Подписной бонус " + bonus + " млн ₽."));
					Log(Hockey.Clubs[Club] + ". " + text);
					Receive(p.Name, "После подписания", "Готов присоединиться к команде. Прошу подтвердить мою роль на сборах: " + p.Role + ".", Day);
					return text;
				}
				text = ((p.Team < 0) ? "" : (((fee >= terms2.Accept) ? ("Клуб согласен на компенсацию " + fee) : ("Встречный запрос клуба: " + terms2.Ask)) + " млн ₽.\r\n")) + ((num >= terms.Accept) ? ("Игрок согласен на пакет в среднем " + num) : ("Встречный запрос агента: " + terms.Ask)) + " млн ₽/сезон при предложенных сроке и роли.";
			}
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
			foreach (Player item in Players.Where((Player p) => p.Team >= 0))
			{
				FixAge41(item);
				LeagueAssessment.Rate(item);
				LeagueAssessment.OpeningPay(item);
			}
			foreach (int team in Hockey.Teams)
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Team == team;
				Player[] source = players.Where(predicate).ToArray();
				int num = source.Sum((Player p) => CapCharge(p));
				if (num > 950)
				{
					Player[] array = (from p in source
						where !LeagueAssessment.Pay.ContainsKey(p.Id) && p.Source != null && (p.Source.Contains("заданы для игры") || p.Source.Contains("игровые"))
						orderby p.Wage descending
						select p).ToArray();
					int val = array.Sum((Player p) => p.Wage - 1);
					double num2 = Math.Min(1.0, (double)(num - 950) / (double)Math.Max(1, val));
					Player[] array2 = array;
					foreach (Player player in array2)
					{
						int num4 = Math.Min(num - 950, (int)Math.Ceiling((double)(player.Wage - 1) * num2));
						player.Wage -= num4;
						num -= num4;
					}
				}
				OtherPayroll[team] = Math.Min(OtherPayroll[team], Math.Max(0, 950 - num));
			}
		}

		internal int CapCharge(Player p)
		{
			if (p.Relief)
			{
				return 0;
			}
			if (p.Signed)
			{
				return p.Wage;
			}
			if (p.AgeIn(SeasonYear+(Settled41==SeasonYear?1:0))<=20 || (p.OpeningExempt && SeasonYear == 2026 && Settled41!=2026))
			{
				return 0;
			}
			return Math.Max(0, p.Wage - p.OpeningCommercial);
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
			int span = ((observer == Club) ? SkillSpan(player) : ((player.Team == observer) ? 2 : Math.Max(2, Math.Min(16, 2 + 2 * ((100 - ScoutConfidence(observer, player)) / 5)))));
			return Hockey.Fit(player, style, (int v) => (Low(v, span) + High(v, span)) / 2);
		}

		private double CoachScore(Player p, int club, int style)
		{
			return 0.55 * (double)p.Overall + 0.35 * (double)EstimatedFit(p, club, style) + 0.1 * ((p.Team == club) ? p.Familiarity[style] : ((double)EstimatedFit(p, club, style)));
		}

		private int ReplacementPremium(Player p)
		{
			int style = ClubStyle(p.Team);
			List<Player> list = Players.Where((Player x) => x != p && x.Team == p.Team && x.Position == p.Position).ToList();
			double num = ((list.Count == 0) ? 8.0 : Math.Max(0.0, CoachScore(p, p.Team, style) - list.Max((Player x) => CoachScore(x, p.Team, style))));
			return (int)Math.Ceiling(num * (double)((p.Team == 0) ? 4 : 3));
		}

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
				return "Игрок восстанавливается до " + DateOf(p.ReturnDay) + ".";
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
			if (num > 3.5 + (double)(HeadDialogue(Club) - 50) * 0.11)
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

		private void ReviewRoles()
		{
			foreach (Player p in Players.Where((Player x) => x.Team == Club && x.Signed && !string.IsNullOrEmpty(x.Role)))
			{
				if (p.ReviewFrom < 0)
				{
					p.ReviewFrom = Math.Max(0, p.ClubEntryDay);
				}
				int[] array = (from d in MatchDays
					where d >= p.ReviewFrom && d < Day && !MissedWithInjury(p, d) && CountsForRole(d)
					orderby d
					select d).Take(3).ToArray();
				if (array.Length >= 3)
				{
					int num = Array.IndexOf(Hockey.Roles, p.Role) + 1;
					int num2 = array.Count((int d) => p.AppearanceDays.Contains(d));
					bool flag = num2 >= num;
					p.TrustOwner = Trust(p.TrustOwner + (flag ? 2 : (-4)));
					p.TrustCoach = Trust(p.TrustCoach + (flag ? 2 : (-3)));
					p.RoleReview = p.Role + " · выходы " + num2 + " из 3, обещано минимум " + num + ".";
					p.ReviewFrom = array.Last() + 1;
					if (!flag && !Inbox.Any((ClubMessage m) => m.PlayerId == p.Id && m.Subject == "Обещанная роль" && string.IsNullOrEmpty(m.Resolution)))
					{
						Receive(p.Name, "Обещанная роль", p.RoleReview + " Хочу обсудить своё место в составе.", Day);
						Inbox.Last().PlayerId = p.Id;
					}
				}
			}
		}

		public string Respond(ClubMessage m, string choice)
		{
			if (m == null || !Inbox.Contains(m) || !string.IsNullOrEmpty(m.Resolution))
			{
				return "";
			}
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
				if (player == null)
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
					player.TrustOwner = Trust(player.TrustOwner - 2);
				}
			}
			Resolve(m, choice);
			return choice;
		}

		private double RecruitmentValue(Player p, int buyer, int count = -1, int requested = -1)
		{
			int num = count >= 0 ? count : Players.Count(x => x.Team == buyer && x.Position == p.Position);
			int num2 = ((p.Position == "Вратарь") ? 2 : ((p.Position == "Защитник") ? 8 : 12));
			int num3 = requested >= 0 ? requested : (p.Team < 0 ? RequestedWage(p, 2, 1) : p.Wage);
			double num4 = 0.065 + 0.0018 * (double)(FinanceSkill(buyer) - 60);
			double num5 = ((p.AgeIn(SeasonYear) <= 24) ? (0.09 * (CoachDevelopment(buyer, p) - 74.0)) : 0.0);
			return num5 + ContractValue(p, buyer) + CoachScore(p, buyer, ClubStyle(buyer)) + MarketReputation(p) + ScoutDeviation(p, buyer) + FutureValue(p, buyer) + 6.0 * Math.Max(0.0, 1.0 - (double)num / (double)num2) - (double)num3 * num4;
		}

		private bool CanSwap(Player incoming, Player outgoing)
		{
			if (Room != null && (incoming == null || outgoing == null || incoming.Team < 0 || Managed(incoming.Team) ||
                !CanReducePayroll(Club, TradeCharge41(Club, incoming, outgoing)) ||
                !CanReducePayroll(incoming.Team, TradeCharge41(incoming.Team, outgoing, incoming)))) return false;
            if (incoming != null && outgoing != null && !incoming.InSystem && !outgoing.InSystem && !incoming.Relief && !outgoing.Relief && !incoming.Retired && !outgoing.Retired && incoming.Team >= 0 && incoming.Team != Club && outgoing.Team == Club && CanRegister(Club, incoming, outgoing) && CanRegister(incoming.Team, outgoing, incoming) && (!(outgoing.Position == "Вратарь") || !(incoming.Position != outgoing.Position) || Players.Count((Player p) => p.Team == Club && p.Position == outgoing.Position) != 1) && Payroll(Club)+TradeCharge41(Club,incoming,outgoing) <= SalaryCap)
			{
				return Payroll(incoming.Team)+TradeCharge41(incoming.Team,outgoing,incoming) <= SalaryCap;
			}
			return false;
		}

		private double ContractValue(Player p, int buyer)
		{
			double num = Math.Max(-20, Math.Min(20, MarketWage(p) - p.Wage));
			int num2 = Math.Min(4, Math.Max(1, p.Years));
			double num3 = (double)(FinanceSkill(buyer) - 60) / 40.0;
			double num4 = ((p.Team < 0) ? 0.0 : ((0.055 + 0.06 * num3) * (double)num2 * num - (0.09 + 0.18 * num3) * (double)(num2 - 1) * (double)Math.Max(0, p.AgeIn(SeasonYear) - 30)));
			return num4 + Math.Min(4.0, 0.18 * Commercial(p, buyer)) - Math.Min(4.0, (double)Math.Max(0, p.ReturnDay - Day) / 15.0);
		}

		private double TradeValue(Player p, int observer)
		{
			return 0.58 * (double)p.Overall + 0.42 * (double)EstimatedFit(p, observer, ClubStyle(observer)) + MarketReputation(p) - 0.025 * (double)p.Wage + ContractValue(p, observer) + ScoutDeviation(p, observer) + FutureValue(p, observer);
		}

		public string ProposeSwap(Player wanted, Player offered, int compensation)
		{
			int seller = ((wanted == null) ? (-1) : wanted.Team);
			if (seller >= 0 && offered != null && (!CanRegister(Club, wanted, offered) || !CanRegister(seller, offered, wanted)))
			{
				return "Обмен невозможен. Один из клубов превысит лимит вратарей-легионеров.";
			}
			if (!CanSwap(wanted, offered))
			{
				return "Проверьте клубы игроков и остаток под потолком у обеих сторон.";
			}
			if (compensation < 0 || compensation > Cash[Club])
			{
				return "Компенсация превышает доступные средства.";
			}
			double val = TradeValue(wanted, seller) - TradeValue(offered, seller);
			if (wanted.Position != offered.Position && Players.Count((Player x) => x.Team == seller && x.Position == wanted.Position) <= 1)
			{
				return "Отказ: при таком обмене у клуба не останется игрока этой позиции.";
			}
			int num = (int)Math.Ceiling(Math.Max(0.0, val) * (double)((seller == 0) ? 4 : 3));
			if (wanted.Position != offered.Position)
			{
				num += ReplacementPremium(wanted);
			}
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
				talk.LastReply = "Клуб предлагает обсудить доплату " + terms.Ask + " млн ₽ или другого игрока взамен.";
				if (talk.Round >= 3)
				{
					talk.BlockedUntil = Day + 5;
					Talk talk3 = talk;
					talk3.LastReply = talk3.LastReply + " К этому варианту клуб вернётся " + DateOf(talk.BlockedUntil) + ".";
				}
				return talk.LastReply;
			}
			Cash[Club] -= compensation;
			Cash[seller] += compensation;
			Exchange(wanted, offered, compensation);
			return "Обмен согласован.";
		}

		private void RunMarketDay()
		{
			foreach (ClubMessage item in Inbox.Where((ClubMessage x) => x.Subject == "Предложение обмена" && string.IsNullOrEmpty(x.Resolution) && Day > x.Day + 5))
			{
				item.Resolution = "Срок предложения истёк";
			}
			if (Room == null || Club == Room.Members[0].Club) ComputerTransfers();
			if (Day % 14 != 10)
			{
				return;
			}
			int num = 0;
			foreach (int buyer in from t in Hockey.Teams
				where !Managed(t)
				orderby (t + Hockey.Clubs.Length - 1 - Day / 14 % Hockey.Clubs.Length) % Hockey.Clubs.Length
				select t)
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Team == Club || p.Team == buyer;
				Player[] candidates = players.Where(predicate).ToArray();
				Dictionary<Player, double> own = candidates.ToDictionary((Player p) => p, (Player p) => TradeValue(p, buyer));
				Dictionary<Player, double> other = candidates.ToDictionary((Player p) => p, (Player p) => TradeValue(p, Club));
				var source = from wanted in candidates
					where wanted.Team == Club
					from give in candidates
					where give.Team == buyer && give.Position == wanted.Position && RivalPremium(give, Club) == 0
					let gain = own[wanted] - own[give]
					let partnerGain = other[give] - other[wanted]
					where gain > 0.0 && partnerGain >= -2.0 && give.ReturnDay <= Day && wanted.ReturnDay <= Day && CanSwap(give, wanted) && !Inbox.Any((ClubMessage x) => x.Subject == "Предложение обмена" && string.IsNullOrEmpty(x.Resolution) && x.PlayerId == wanted.Id) && !Inbox.Any((ClubMessage x) => x.Subject == "Предложение обмена" && x.PlayerId == wanted.Id && x.OfferedId == give.Id && Day - x.Day < 30)
					orderby gain + Math.Min(0.0, partnerGain) descending
					select new { wanted, give };
				var anon = source.FirstOrDefault();
				if (anon != null)
				{
					Receive(Hockey.Clubs[buyer], "Предложение обмена", "Предлагаем " + anon.give.Name + " (" + anon.give.Wage + " млн ₽/год) в обмен на " + anon.wanted.Name + " (" + anon.wanted.Wage + " млн ₽/год). Оклады сохраняются. Ответ ждём до " + DateOf(Day + 5) + ".", Day);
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
			Player player = Players.Find((Player p) => p.Id == m.OfferedId);
			Player player2 = Players.Find((Player p) => p.Id == m.PlayerId);
			if (Day > m.Day + 5 || !CanSwap(player, player2) || m.Sender != Hockey.Clubs[player.Team])
			{
				Resolve(m, "Обмен потерял силу");
				return m.Resolution;
			}
			Exchange(player, player2, 0);
			Resolve(m, "Обмен принят");
			return m.Resolution;
		}

		private void Exchange(Player get, Player give, int compensation)
		{
			SwapTalks.RemoveAll((Talk t) => t.PlayerId.Split('/').Any((string id) => id == get.Id || id == give.Id));
			int team = get.Team;
			MovePlayer(get, Club);
			MovePlayer(give, team);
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
			int num = ((p.Team == Club) ? StaffPotentialSpan(p) : 16);
			if (report != null)
			{
				num = Math.Min(num, report.Span);
			}
			int num2 = Date.Year + ((Date.Month >= 8) ? 1 : 0);
			int num3 = p.Attributes[index];
			int[] array = p.Attributes;
			for (int i = 0; i < (peak ? 10 : 2); i++)
			{
				array = NextSkills(p, num2 + i, array);
				num3 = (peak ? Math.Max(num3, array[index]) : array[index]);
			}
			return Range(Low(num3, num), High(num3, num));
		}

		internal int[] FilterBand(Player p, string skill)
		{
			bool flag = p.Position == "Вратарь";
			int span = SkillSpan(p);
			if (skill == "Отбор" && !flag)
			{
				return new int[2]
				{
					(int)Math.Round(Takeaway(Low(p.Attributes[4], span), Low(p.Attributes[5], span))),
					(int)Math.Round(Takeaway(High(p.Attributes[4], span), High(p.Attributes[5], span)))
				};
			}
			int num = Array.IndexOf(flag ? Hockey.GoalieSkills : Hockey.Skills, skill);
			if (num >= 0)
			{
				return new int[2]
				{
					Low(p.Attributes[num], span),
					High(p.Attributes[num], span)
				};
			}
			return null;
		}

		internal bool MeetsStyle(Player p, int system, int minimum)
		{
			int span = SkillSpan(p);
			return Hockey.Fit(p, system, (int v) => Low(v, span)) >= minimum;
		}

		internal int RivalPremium(Player p, int buyer)
		{
			if (p.Team < 0 || p.Team == buyer || p.Overall < 82)
			{
				return 0;
			}
			int seller = p.Team;
			bool flag = Derby(seller, buyer);
			bool flag2 = Math.Abs(ProfileFor(seller).Target - ProfileFor(buyer).Target) <= 5;
			bool flag3 = Fixture.West.Contains(seller) == Fixture.West.Contains(buyer);
			if (!flag && !flag2 && !flag3)
			{
				return 0;
			}
			int num = Players.Count((Player q) => q.Team == seller && q.Overall > p.Overall);
			if (num >= 3 && p.Overall < 86)
			{
				return 0;
			}
			double num2 = (flag ? 0.66 : 0.0) + (flag2 ? 0.42 : 0.0) + (flag3 ? 0.32 : 0.0) + ((p.Overall >= 86) ? 0.44 : 0.15);
			return (int)Math.Ceiling((double)Math.Max(18, MarketWage(p)) * num2);
		}

		private Terms Quote(Player p, int buyer, bool club, int years, int role, int steps)
		{
			int basis = (club ? ClubFee(p) : RequestedWage(p, years, role));
			Terms terms = PriceBand(basis, p.Id, buyer, club, steps);
            if(!club){
                int floor=(int)Math.Ceiling(Math.Max((p.Team>=0&&!p.Signed&&p.OpeningCommercial>0)?p.Wage:0, (p.Overall>=83?.91:.79)*MarketWage(p)));
                terms.Accept=Math.Max(floor,terms.Accept); terms.Ask=Math.Max(terms.Accept,terms.Ask);
            }
			if (club)
			{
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

		public string AskingTerms(Player p, int years, int role)
		{
			if (p == null || p.Team == Club)
			{
				return "Выберите игрока другого клуба или свободного агента.";
			}
			Talk talk = Talks.FirstOrDefault((Talk x) => x.PlayerId == p.Id && x.Seller == p.Team && x.BlockedUntil == 0);
			Terms terms = Quote(p, Club, false, years, role, (talk != null && talk.PreviousYears == years && talk.PreviousRole == role) ? talk.WageSteps : 0);
			Terms terms2 = Quote(p, Club, true, years, role, (talk != null) ? talk.FeeSteps : 0);
			return "Агент запрашивает " + terms.Ask + " млн ₽/сезон · " + years + " г. · " + Hockey.Roles[role] + ((p.Team < 0) ? ". Свободный агент." : (". Клуб запрашивает " + terms2.Ask + " млн ₽ за переход.")) + ((RivalPremium(p, Club) > 0) ? (" В том числе " + RivalPremium(p, Club) + " млн ₽ за усиление конкурента.") : "") + " Можно предложить свои условия.";
		}

		public string CoachOpinion(Player p)
		{
			if (p == null || p.Team == Club)
			{
				return "Выберите кандидата на усиление.";
			}
			if (!CanRegister(Club, p))
			{
				return "В основной команде уже есть вратарь-легионер. Допускается только один.";
			}
			Player[] array = (from x in DepthChart(p.Position)
				where x.ReturnDay <= Day
				select x).ToArray();
			int num = ((p.Position == "Нападающий") ? 12 : ((p.Position == "Защитник") ? 6 : 2));
			Player[] array2 = ProjectUnit(Club, p.Position, Style, int.MaxValue, array.Concat(new Player[1] { p }));
			int num2 = Array.IndexOf(array2, p) + 1;
			string text = ((num2 <= Math.Max(1, num / 2)) ? "Хочу видеть его в составе" : ((num2 <= num) ? "Поддерживаю переход для ротации" : "Сейчас предпочту своих игроков"));
			return "Дополнительная касса и мерч за год при полном сезоне • около " + Commercial(p, Club).ToString("F1") + " млн ₽. " + HeadName(Club) + ". " + text + ". " + p.Name + " — " + num2 + "-й кандидат на позиции «" + p.Position + "» при " + num + " местах в заявке. Система «" + Hockey.Styles[Style] + "» (" + Hockey.StyleKeys(p.Position, Style) + "), оценка совместимости " + VisibleFit(p, Style) + ". Предполагаемая задача: " + Assignment(HeadProfile(Club), p.Position, num2 - 1) + ((array.Length == 0) ? ". Позиция свободна." : (". Конкурент за место — " + array[Math.Min(array.Length - 1, Math.Max(0, num2 - 1))].Name + "."));
		}

		public int SystemFor(int team)
		{
			return ClubStyle(team);
		}

		private Player[] Unit(int team, string position, int style, int count)
		{
			return RankUnit(team, position, style, count);
		}

		private static double UnitSkill(Player[] unit, int[] weights, int venue)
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
				num += num3 * unit[i].EfficiencyAt(venue) * ((double)Hockey.Weighted(unit[i].Attributes, weights) + unit[i].Body.Weighted(weights));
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

		private SideProfile LineupProfile(int team, int style, int venue, MatchSelection squad)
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
			double num6 = source.Select((Player p) => (double)Hockey.Fit(p, style) - (double)p.Overall).DefaultIfEmpty().Average();
			double num7 = 0.28 * num6 + num5 * 0.08 + (num - 65.0) * 0.12 + 0.095 * (double)(HeadStyle(team, style) - 75) + num3 + 0.055 * (num4 - 50.0);
			SideProfile sideProfile = new SideProfile();
			sideProfile.PowerPlay = Staff[team].PowerPlay;
			sideProfile.PenaltyKill = Staff[team].PenaltyKill;
			sideProfile.Team = team;
			sideProfile.Style = style;
			sideProfile.Learning = num;
			sideProfile.Tempo = (new double[4] { 0.98, 1.06, 1.09, 0.91 })[style];
			sideProfile.Attack = 0.78 * UnitSkill(forwards, weights, venue) + 0.22 * UnitSkill(defenders, weights, venue) + num7 + (double)(new int[4] { 1, 2, 2, -2 })[style];
			sideProfile.Defence = 0.68 * UnitSkill(defenders, weights2, venue) + 0.32 * UnitSkill(forwards, weights2, venue) + num7 + (double)(new int[4] { 1, -1, -2, 3 })[style];
			sideProfile.Goalie = ((player == null) ? 55.0 : PreparedKeeper(player, team, style, venue));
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
			return NextStop(Club) ?? Schedule(SeasonYear + 1).First((Fixture f) => f.Home == Club || f.Away == Club);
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
				return anon.Player.Name + " · " + anon.Case.Description + " до " + DateOf(anon.Case.ReturnDay) + ".";
			}
			ClubMessage clubMessage = Inbox.Skip(count2).FirstOrDefault((ClubMessage m) => m.Subject == "Предложение обмена" || m.Subject == "Конкуренция за игрока");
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
						Watchlist.Remove(p.Id);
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
						Player item = AgentData.Create(value);
						if (ProfileSchema31==1) item.Initialize31(Day);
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
			if (home != away && EligibleOfficial(home))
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
				array[i] = LineupProfile(num, num2, home, matchSelection);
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
				foreach (Player item in array2.Concat(keepers))
				{
					item.PrepareDevelopment();
					bool flag = item.Position == "Вратарь";
					double num5 = item.ActionFit(home);
					BodyEffect body = item.Body;
					periodGame2.Squad.Add(new MatchPlayer
					{
						Id = item.Id,
						Name = item.Name,
						Jersey = item.Jersey,
						Side = i,
						Goalie = flag,
						Played = (item == keepers[0]),
						Defender = (item.Position == "Защитник"),
						Order = ((item.Position == "Защитник") ? num4++ : num3++),
						FaceoffRating = !flag && item.Profile31!=null ? item.Profile31.Points[7] : item.FaceoffRating,
						Duel321 = item.Profile31==null ? 0 : item.Profile31.Points[flag?11:10],
						Read321 = flag && item.Profile31!=null ? item.Profile31.Points[9] : 0,
						Grip321 = flag ? item.Profile31?.Catches : item.Profile31?.Shoots,
						Battle321 = !flag && item.Profile31!=null ? item.Profile31.Points[32] : 0,
						Release = num5 * (double)item.Attributes[1],
						PuckControl = num5 * (double)item.Attributes[3],
						Skating = num5 * ((double)item.Attributes[0] + body.Skating),
						Strength = num5 * ((double)item.Attributes[5] + body.Strength),
						Positioning = num5 * ((double)item.Attributes[4] + body.Coverage),
						ReachBonus = body.Reach,
						AccelerationBonus = body.Acceleration,
						LaneReading = (flag ? 0.0 : (num5 * (SeasonReview.LaneReading(item) + 0.35 * (double)(item.HockeySense - item.Attributes[4])))),
						AttackSkill = num5 * (0.55 * (double)item.Attributes[1] + 0.45 * (double)item.Attributes[2]),
						DefenceSkill = num5 * (0.75 * (double)item.Attributes[4] + 0.25 * ((double)item.Attributes[5] + body.Strength)),
						PowerSkill = SpecialSkill(item, num, true),
						KillSkill = SpecialSkill(item, num, false),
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
			PeriodGame periodGame = MatchesOn(match.Day).FirstOrDefault(g => g.Stage == 0 || g.Home == match.Home || g.Visitors == match.Home || g.Home == match.Visitors || g.Visitors == match.Visitors);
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
			RecordBench(match);
			if (match.BenchVersion > 0)
			{
				MatchMood(match);
				ReviewDressingRoom(match);
				MatchLoad(match);
			}
			if (match.MedicalReview)
			{
				ReviewInjuries(match);
			}
			AfterFight(match);
			Log(((match.Stage == 0) ? "Контрольный матч" : ((match.Stage == 1) ? "КХЛ" : "Кубок Гагарина")) + " · " + Hockey.Clubs[match.Home] + " " + match.Score[0] + ":" + match.Score[1] + " " + Hockey.Clubs[match.Visitors]);
		}

		internal static int StyleLimit(Player p, int style)
		{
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
			double[] array = Hockey.Teams.Select(StyleLearning).ToArray();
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
			return VisibleAttribute(p, (int)Math.Round(p.Familiarity[style]));
		}

		private static int[] NextSkills(Player p, int year, int[] values)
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
			foreach (Player item in Players.Where((Player x) => !x.Retired))
			{
				item.ApplySeason31(NextSkills(item, SeasonYear, item.Attributes));
				item.Overall = People.Rating(item.Position, item.Attributes);
				if (item.LastSeasonGames >= 15 && item.HockeySense < 96)
				{
					item.HockeySense++;
				}
			}
		}

		internal string DevelopmentText(Player p)
		{
			p.PrepareDevelopment();
			if (p.Team != Club && Best(p) == null && !p.Known)
			{
				return "Возрастная траектория пока не изучена.";
			}
			return ((p.BirthYear > 0) ? "Возраст в сезоне " : "Модельный возраст ") + p.AgeIn(SeasonYear) + " · физический пик около " + p.PhysicalPeak + " лет · сохранение формы " + VisibleAttribute(p, p.NaturalFitness) + " · чтение игры " + VisibleAttribute(p, p.HockeySense);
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
					p.RecoveryLoss = Math.Min(10, p.RecoveryLoss + 1);
					if (p.Attributes[0] > 1) p.Adjust31(0,-1);
					p.Attributes[0] = Math.Max(1, p.Attributes[0] - 1);
					p.Overall = People.Rating(p.Position, p.Attributes);
				}
			}
			if (num2 > 0)
			{
				injury.ReturnDay = injury.Day + 1 + Math.Max(1, (int)Math.Round((double)(injury.ReturnDay - injury.Day - 1) * (1.0 - 0.075 * (double)num2)));
				injury.Reconditioning = (int)Math.Round((double)injury.Reconditioning * (1.0 - 0.15 * (double)num2));
			}
			p.ReturnDay = injury.ReturnDay;
			p.RehabDays = 0;
			Injuries.Add(injury);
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
			double num2 = SeasonReview.ScoringPremium(p.Id);
			if (num2 > 0.0)
			{
				num = Math.Max(num, num2);
			}
			if (SeasonYear > 2026)
			{
				num = p.LastSeasonPerformance;
			}
			int num3 = ((value != null) ? value.Games : 0);
			return num * (1.0 - 0.5 * Math.Min(1.0, (double)num3 / 60.0)) + ((value == null) ? 0.0 : value.Performance(p)) + CupYears(p).Sum((int year) => (year < 2026) ? ((year != 2025) ? 1.0 : 1.5) : 2.0);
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
					PlayerModel.Rate(player);
				}
			}
			else
			{
				Dictionary<string, Player> dictionary = OpeningBase(0).Players.ToDictionary((Player p) => p.Id);
				foreach (Player player2 in Players)
				{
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
					player2.Leadership = Math.Max(1, Math.Min(99, player2.Leadership + value.Leadership - (player2.Id.StartsWith("free") ? value.Leadership : 50)));
				}
			}
			PlayerModel036 = true;
		}

		internal string StyleAdvice(Player p)
		{
			int num = (from i in Enumerable.Range(0, Hockey.Styles.Length)
				orderby EstimatedFit(p, Club, i) descending, i == Style descending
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
			return ScoutDeviation(p, Club) + (0.7 - 0.35 * num) * (double)p.Overall + (0.3 + 0.35 * num) * num4 + num3 * (1.0 - num) * (double)num2 - num * (0.075 + 0.05 * num5) * (double)MarketWage(p) - (double)Math.Max(0, p.ReturnDay - Day) * 0.2;
		}

		internal void RequestReinforcement()
		{
			string pos = ((Style == 3) ? "Защитник" : ((Style == 1) ? "Нападающий" : ((Players.Count((Player x) => x.Team == Club && x.Position == "Защитник" && x.ReturnDay <= Day) < 6) ? "Защитник" : "Нападающий")));
			int cap = SalaryCap - Payroll(Club);
			string[] prior = (from m in Inbox
				where m.Subject == "Запрос на усиление" && Day - m.Day <= 30
				select m.PlayerId).ToArray();
			var anon = (from p in Players
				where !p.Retired && p.Team != Club && p.Position == pos && p.ReturnDay <= Day && CanRegister(Club, p) && !prior.Contains(p.Id) && (p.Team < 0 || Players.Count((Player x) => x.Team == p.Team && x.Position == pos) > 1)
				select new
				{
					Player = p,
					Grade = CandidateGrade(p, Style),
					Budget = (RequestedWage(p, 2, 1) <= cap && ClubFee(p) <= Cash[Club])
				} into x
				orderby x.Budget descending, x.Grade descending
				select x).ThenBy(x => x.Player.Id, StringComparer.Ordinal).FirstOrDefault();
			string text = "Система «" + Hockey.Styles[Style] + "». Нужен " + pos.ToLowerInvariant() + ". Приоритет — " + Hockey.StyleKeys(pos, Style) + ".";
			if (anon == null)
			{
				text += " Подходящей кандидатуры пока нет. Продолжим поиск.";
			}
			else
			{
				Player player = anon.Player;
				string text2 = text;
				text = text2 + " Предлагаю рассмотреть " + player.Name + " (" + player.Position + "). Совместимость " + VisibleFit(player) + ".";
				if (!anon.Budget)
				{
					text += " Без освобождения бюджета стоит обсудить обмен.";
				}
				if (Judgement(Club, Style) >= 78)
				{
					text = text + "\r\n" + CoachOpinion(player);
				}
				if (Best(player) == null)
				{
					text += " Стоит направить скаута.";
				}
			}
			Receive(HeadName(Club), "Запрос на усиление", text, Day);
			if (anon != null)
			{
				Inbox.Last().PlayerId = anon.Player.Id;
			}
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
			int num3 = SalaryCap - Payroll(Club) - bonus;
			int num4 = Cash[Club] - bonus;
			if (years >= 3 && p.AgeIn(SeasonYear) >= 31)
			{
				num2 -= 0.045 * (double)(staffCandidate.Skill - 60) / 40.0;
			}
			num2 -= 0.025 * FinancialPressure(Club) * (double)(staffCandidate.Skill - 60) / 40.0;
			int num5 = Math.Max(1, (int)Math.Round((double)ask * (0.77 + num2 - num * 0.5)) - bonus / years);
			int num6 = Math.Max(num5, (int)Math.Round((double)ask * (0.77 + num2 + num * 0.5)) - bonus / years);
			int num7 = ((ask2 != 0) ? Math.Max(1, (int)Math.Round((double)ask2 * (0.74 - num * 0.5))) : 0);
			int num8 = Math.Max(num7, (int)Math.Round((double)ask2 * (0.74 + num * 0.5)));
			string text = staffCandidate.Name + " · " + staffCandidate.Skill + "/100 • " + p.Name + "\r\nОклад за сезон · " + num5 + "–" + num6 + " млн ₽. " + ((ask2 == 0) ? "Клубу 0 ₽, свободный агент." : ("Клубу разово · " + num7 + "–" + num8 + " млн ₽.")) + "\r\nСрок " + years + " г. · " + Hockey.Roles[role] + " · бонус " + bonus + " млн ₽. После бонуса под потолком " + num3 + " млн ₽, в кассе " + num4 + " млн ₽.\r\n" + AskingTerms(p, years, role) + "\r\nСовместимость " + VisibleFit(p) + ". " + ((Best(p) != null) ? "Учтён отчёт скаута." : "Без отчёта скаута диапазон шире.");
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
			Talk talk = Talks.Find((Talk t) => t.PlayerId == wanted.Id && t.Seller == wanted.Team && t.BlockedUntil == 0);
			Terms terms = Quote(wanted, Club, true, 2, 1, (talk != null) ? talk.FeeSteps : 0);
			int num = RivalPremium(wanted, Club);
			Terms terms2 = PriceBand(required, wanted.Id + "/" + offered.Id, Club, true, steps);
			int val = Math.Max(1, (int)Math.Round(0.35 * (double)MarketWage(offered) * ((offered.Position == wanted.Position) ? 1.0 : 0.6)));
			val = Math.Min(val, Math.Max(0, terms.Accept - num - 1));
			terms2.Ask += num;
			terms2.Accept += num;
			terms2.Ask = Math.Min(terms2.Ask, Math.Max(0, terms.Ask - val));
			terms2.Accept = Math.Min(terms2.Ask, Math.Min(terms2.Accept, Math.Max(0, terms.Accept - val)));
			return terms2;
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
			if ((payment > 0 && payment > Cash[Club]) || (payment < 0 && -payment > Cash[seller]))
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
				int num = (int)Math.Floor(Math.Max(0.0, TradeValue(give, seller) - TradeValue(get, seller)) * 2.0);
				if (get.Position != give.Position)
				{
					num = Math.Max(0, num - ReplacementPremium(get));
				}
				if (-payment > num)
				{
					return "Клуб согласен доплатить не больше " + num + " млн ₽. Исходное предложение остаётся в силе.";
				}
				Cash[seller] += payment;
				Cash[Club] -= payment;
				Exchange(get, give, payment);
			}
			else
			{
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
			if (Day % 10 != 7 || Date.Month < 8)
			{
				return;
			}
			int[] source = Hockey.Teams.Where((int t) => !Managed(t)).ToArray();
			ILookup<int, Player> roster = Players.Where((Player p) => p.Team >= 0 && !Managed(p.Team) && !p.Retired).ToLookup((Player p) => p.Team);
			string[] positions = new string[3] { "Вратарь", "Защитник", "Нападающий" };
			Player[] array = source.SelectMany((int num) => positions.SelectMany(delegate(string pos, int i)
			{
				Player[] source2 = (from x in roster[num]
					where x.Position == pos && x.ReturnDay <= Day
					orderby TradeValue(x, num) descending
					select x).ToArray();
				return from p in source2.Skip((new int[3] { 2, 6, 12 })[i])
					where !p.Relief && Day - p.ClubEntryDay >= 28 && !AgentOffers.Any((AgentOffer o) => o.PlayerId == p.Id)
					select p;
			})).ToArray();
			if (Day % 20 == 7 && ExchangeDepth(array))
			{
				return;
			}
			foreach (int team in source.OrderBy((int t) => (t + Hockey.Clubs.Length - Day / 10 % Hockey.Clubs.Length) % Hockey.Clubs.Length))
			{
				Func<Player, bool> predicate = (Player p) => p.Team != team && CanReducePayroll(p.Team, -CapCharge(p)) && CanRegister(team, p) && !Inbox.Any((ClubMessage m) => m.OfferedId == p.Id && string.IsNullOrEmpty(m.Resolution));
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
					Cash[team] -= value;
					Cash[team2] += value;
					EndPlayerCommitments(player);
					MovePlayer(player, team);
					player.ClubEntryDay = Day;
					player.AppearanceDays.Clear();
					player.TrustOwner = (player.TrustCoach = 50);
					player.ReviewFrom = Day;
					player.RoleReview = null;
					Talks.RemoveAll((Talk t) => t.PlayerId == player.Id);
					SwapTalks.RemoveAll((Talk t) => t.PlayerId.Split('/').Contains(player.Id));
					Log("Переход · " + player.Name + " из «" + Hockey.Clubs[team2] + "» в «" + Hockey.Clubs[team] + "» за " + value + " млн ₽. Оклад сохранён.");
					break;
				}
			}
		}

		internal void PrepareDirectors()
		{
			if (DirectorsAssigned)
			{
				return;
			}
			DirectorsAssigned = true;
			foreach (StaffCandidate p in Candidates.Where((StaffCandidate x) => x.Role == 5 && x.Native >= 0 && !Managed(x.Native)))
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
			foreach (int team in Hockey.Teams.Where((int t) => !Managed(t)))
			{
				List<StaffContract> staffDeals = StaffDeals;
				Func<StaffContract, bool> predicate = (StaffContract d) => d.Club == team && d.Role == 5;
				if (staffDeals.Any(predicate))
				{
					continue;
				}
				StaffCandidate staffCandidate = (from p in Candidates
					where p.Role == 5 && p.Native >= 0 && !Managed(p.Native) && Cash[team] >= p.Price + 10 && !StaffDeals.Any((StaffContract d) => d.Name == p.Name)
					orderby p.Native == team descending, p.Skill descending
					select p).FirstOrDefault();
				if (staffCandidate != null)
				{
					Cash[team] -= staffCandidate.Price;
					StaffDeals.Add(new StaffContract
					{
						Name = staffCandidate.Name,
						Role = 5,
						Club = team,
						Previous = 60,
						Until = Day + 365,
						Salary = staffCandidate.Price
					});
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
			if (team != Club)
			{
				return RecruitmentStaff.Rating(team, (position == "Вратарь") ? 3 : ((!(position == "Защитник")) ? 1 : 2));
			}
			ScoutProfile[] array = ScoutProfile.Market.Where((ScoutProfile s) => EmployedThrough(s) > Day).ToArray();
			if (array.Length == 0)
			{
				return 55;
			}
			return Math.Min(97, array.Max((ScoutProfile s) => 100 - 4 * s.Span) + 2 * (array.Length - 1));
		}

		internal int ScoutConfidence(int buyer, Player p)
		{
			if (p.Team == buyer)
			{
				return 100;
			}
			int num = ScoutSkill(buyer, p.Position);
			if (buyer == Club)
			{
				Report report = Best(p);
				if (report != null)
				{
					num = Math.Max(num, 100 - 2 * report.Span);
				}
			}
			if (!p.Known)
			{
				return num;
			}
			return Math.Max(88, num);
		}

		internal double ScoutDeviation(Player p, int buyer)
		{
			double num = (double)(100 - ScoutConfidence(buyer, p)) * 0.14;
			return num * (double)(Health.Risk("observe/" + buyer + "/" + SeasonYear + "/" + p.Id) - 50) / 35.0;
		}

		internal double FinancialPressure(int team)
		{
			return Math.Max(0.0, Math.Min(1.0, (double)(140 - (SalaryCap - Payroll(team))) / 140.0));
		}

		internal int BidFor(Player p, int buyer, double margin)
		{
			double num = (double)(FinanceSkill(buyer) - 60) / 40.0;
			double num2 = Math.Max(0.6, Math.Min(1.55, 1.0 + margin * 0.025));
			double num3 = (double)MarketWage(p) * 0.65 * num2;
			double num4 = (double)Math.Min(3, Math.Max(0, p.Years - 1)) * 0.03 * Math.Max(0.0, Math.Min(1.0, (double)(p.AgeIn(SeasonYear) - 28) / 5.0)) + Math.Min(0.13, (double)Math.Max(0, p.Wage - MarketWage(p)) * 0.008);
			double num5 = 0.14 * (1.0 - num) * (double)(Health.Risk("fee/" + buyer + "/" + p.Id + "/" + SeasonYear) - 50) / 35.0;
			double num6 = 1.09 - 0.13 * num + num5 - num * (num4 + 0.1 * FinancialPressure(buyer));
			return Math.Max(1, (int)Math.Round(num3 * num6));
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
			double num2 = (double)ScoutConfidence(buyer, p) / 100.0;
			double num3 = (double)(p.Ceiling - p.Overall) * num2 + 4.0 * (1.0 - num2) + 1.4 * ScoutDeviation(p, buyer);
			return Math.Max(0.0, Math.Min(4.0, num3 * 0.22));
		}

		internal Fixture NextStop(int team)
		{
			Fixture fixture = Schedule(SeasonYear).FirstOrDefault((Fixture f) => (f.Day > Day || (PendingFixtures && f.Day == Day)) && (f.Home == team || f.Away == team));
			if (fixture != null)
			{
				return fixture;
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
				if (num2 < 35)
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
							orderby x.Overall descending
							select x).FirstOrDefault();
						if (player != null)
						{
							RetirePro(p);
							Recall(player);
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
			for (int sheetIndex = 0; sheetIndex < OfficialSheets.Count; sheetIndex++)
            {
                byte[] officialSheet = OfficialSheets[sheetIndex];
                PeriodGame periodGame = ReadCalendarGameG1(sheetIndex, officialSheet);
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
			TableRow[] array = Hockey.Teams.Select((int t) => new TableRow
			{
				Club = t,
				DrawLot = new Random(BargainingSeed + t * 7919).Next()
			}).ToArray();
			foreach (PeriodGame item in from g in SeasonMatches((year == 0) ? SeasonYear : year)
				where g.Stage == 1 && g.MatchPoints!=null
				select g)
			{
				for (int num = 0; num < 2; num++)
				{
					TableRow tableRow = array[item.TeamAt(num)];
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
					AddRound(2, source.Where((int t) => Fixture.West.Contains(t) == west).Take(8), Day + 3);
				}
			}
			foreach (CupSeries series in Series.Where(s=>s.Champion()<0 && s.NextDay()==Day).ToArray())
            {
                int home=series.Venue();
                int away=home==series.Home?series.Away:series.Home;
                CoverGoal(home);CoverGoal(away);
                if(!EligibleOfficial(home)&&!EligibleOfficial(away)){series.FirstDay++;continue;}
                var m=await OfficialMatch(series.Stage,home,away,viewer);
                series.Winners.Add(m.Score[0]>m.Score[1]?home:away);
                if(series.Stage==5 && series.Champion()>=0){
                    Log("Кубок Гагарина выиграл клуб "+Hockey.Clubs[series.Champion()]+".");
                    foreach(string[] item in SeasonHonours.Rows(SeasonMatches(SeasonYear)))Log(item[0]+" · "+item[1]+" · "+item[2]);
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
			CoverGoal(home);
			CoverGoal(away);
			if (CanPlay(home, away))
			{
				bool mine = home == Club || away == Club;
				Func<string, PeriodGame> lineup = delegate(string goalieId)
				{
					Player[] array = new Player[2];
					if (Room != null)
                    {
                        array[0] = ManagerGoalie(home);
                        array[1] = ManagerGoalie(away);
                    }
                    else if (mine)
					{
						array[(home != Club) ? 1 : 0] = Players.FirstOrDefault((Player p) => p.Id == goalieId && p.Team == Club && p.Position == "Вратарь" && p.ReturnDay <= Day);
					}
					PeriodGame periodGame2 = CreateMatch(home, away, new int[2]
					{
						SystemFor(home),
						SystemFor(away)
					}, array, true, seed);
					periodGame2.Stage = stage;
					return periodGame2;
				};
				PeriodGame periodGame = ((mine && viewer != null) ? (await viewer(lineup)) : lineup(NextStartingGoalie));
				g = periodGame;
				Arrive(g);
				while (g.NextPeriod())
				{
				}
				Games.Add(g);
				FinishPlayedMatch(g);
			}
			else
			{
				bool flag = EligibleOfficial(home);
				bool flag2 = EligibleOfficial(away);
				int num = ((!flag) ? (flag2 ? 1 : (-1)) : 0);
				g.Forfeit = true;
				g.MatchPoints = new int[2];
				if (num >= 0)
				{
					g.Score[num] = 5;
					g.MatchPoints[num] = 2;
				}
				g.Regulation = (int[])g.Score.Clone();
				Games.Add(g);
				Log("Технический результат · " + Hockey.Clubs[home] + " " + g.Score[0] + ":" + g.Score[1] + " " + Hockey.Clubs[away]);
			}
			SettleGate(g);
			PlayedForAwards(g);
			if (home == Club || away == Club)
			{
				NextStartingGoalie = null;
			}
			if (Room != null) FinishManagerGame(g);
            g.ArchivedSheet = Saves.PackOfficial41(g);
            OfficialSheets.Add(g.ArchivedSheet);
            TrackCompleted();
            g.ParkReplay();
            return g;
		}

		private bool EligibleOfficial(int team)
		{
			IEnumerable<Player> source = Players.Where((Player p) => p.Team == team && !p.Retired && p.ReturnDay <= Day);
			if (source.Any((Player p) => p.Position == "Вратарь"))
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
		}

		internal void CaptureSeason()
		{
			foreach (Player item in from p in Players.Concat(Farm)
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
			progressRow.Fee = ClubFee(p);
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
				StaffCandidate staffCandidate = Candidates.FirstOrDefault((StaffCandidate c) => c.Native == d.Club && c.Role == d.Role && !StaffDeals.Any((StaffContract x) => x.Name == c.Name));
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
			return TeachingGrade41(TeachingStaff41(team), p);
		}

		internal void RecordBench(PeriodGame m)
		{
			if (m.Stage != 1)
			{
				return;
			}
			foreach (StaffContract d in StaffDeals.Where((StaffContract staffContract) => staffContract.Role < 5 && (staffContract.Club == m.Home || staffContract.Club == m.Away)))
			{
				List<StaffRecord> staffRecords = StaffRecords;
				Predicate<StaffRecord> match = (StaffRecord x) => x.Name == d.Name;
				StaffRecord staffRecord = staffRecords.Find(match);
				if (staffRecord == null)
				{
					StaffRecord staffRecord2 = new StaffRecord();
					staffRecord2.Name = d.Name;
					staffRecord2.Joined = SeasonYear;
					staffRecord = staffRecord2;
					StaffRecords.Add(staffRecord);
				}
				if (staffRecord.Team != d.Club)
				{
					staffRecord.Team = d.Club;
					staffRecord.Games = 0;
				}
				staffRecord.Games++;
			}
		}

		internal void EvaluateStaff()
		{
			PreviousRanks = (from x in Standings()
				select x.Club).ToArray();
			StaffCandidate[] array = PeopleMarket.Where((StaffCandidate x) => x.Role != 5 && !x.Name.Contains(" · ")).ToArray();
			foreach (StaffCandidate p in array)
			{
				List<StaffRecord> staffRecords = StaffRecords;
				Predicate<StaffRecord> match = (StaffRecord x) => x.Name == p.Name;
				StaffRecord staffRecord = staffRecords.Find(match);
				if (staffRecord == null)
				{
					if (p.FromId == null)
					{
						continue;
					}
					StaffRecord staffRecord2 = new StaffRecord();
					staffRecord2.Name = p.Name;
					staffRecord2.Joined = SeasonYear;
					staffRecord = staffRecord2;
					StaffRecords.Add(staffRecord);
				}
				if (staffRecord.LastYear == SeasonYear)
				{
					continue;
				}
				int num2 = 0;
				if (staffRecord.Games >= 12)
				{
					int team = staffRecord.Team;
					int num3 = Array.IndexOf(PreviousRanks, team) + 1;
					int target = ProfileFor(team).Target;
					int num4 = (Series.Any((CupSeries s) => s.Stage == 5 && s.Champion() == team) ? 2 : (Series.Any((CupSeries s) => s.Stage == 4 && (s.Home == team || s.Away == team)) ? 1 : 0));
					double num5 = Measurements.Bound((double)(target - num3) * 0.52 + (double)num4, -4.0, 4.0);
					double num6 = ((staffRecord.Years < 3) ? 0.95 : ((staffRecord.Years < 7) ? 0.35 : ((staffRecord.Years > 9) ? (-0.65) : 0.0)));
					num2 = (int)Math.Round((num6 + num5 * ((p.Role == 0) ? 1.0 : 0.65)) * Math.Min(1.0, (double)staffRecord.Games / 48.0));
					staffRecord.LastReview = Hockey.Clubs[team] + " · план " + target + ", место " + num3 + " · " + staffRecord.Games + " игр" + ((num4 == 2) ? " · Кубок" : "");
					staffRecord.Idle = 0;
					staffRecord.Years++;
				}
				else if (staffRecord.Games == 0 && p.FromId != null && p.Role > 0 && staffRecord.Years < 3)
				{
					int num7 = Health.Risk(p.FromId + "school" + SeasonYear);
					num2 = ((Grade(p) < 79) ? ((num7 < 25) ? 1 : ((num7 < 75) ? 2 : 3)) : 0);
					staffRecord.Years++;
					staffRecord.Idle = 0;
					staffRecord.LastReview = "Практика в школе · " + StaffCandidate.Roles[p.Role];
				}
				else
				{
					staffRecord.Idle++;
					num2 = ((staffRecord.Idle >= 2) ? (-1) : 0);
					staffRecord.LastReview = ((staffRecord.Games == 0) ? "Без практики в КХЛ" : "Мало матчей для оценки");
				}
				int num8 = Grade(p);
				staffRecord.Delta = Math.Max(-18, Math.Min(15, staffRecord.Delta + num2));
				staffRecord.LastYear = SeasonYear;
				staffRecord.LastChange = Grade(p) - num8;
				StaffContract staffContract = StaffDeals.FirstOrDefault((StaffContract x) => x.Name == p.Name);
				if (staffContract != null)
				{
					SetStaffValue(staffContract.Role, staffContract.Club, Grade(p));
				}
				if (staffContract != null && Managed(staffContract.Club))
				{
					MailTo(staffContract.Club, "Правление", "Итоги работы штаба", p.Name + " · " + Evaluation(p) + ". Рейтинг " + Grade(p) + ".", Day);
				}
				staffRecord.Games = 0;
				if (p.FromId != null && p.Role > 0 && staffRecord.Years >= 3 && staffRecord.Team >= 0 && Grade(p) >= 76 && p.Profile == 1 && (staffContract == null || (!Managed(staffContract.Club) && staffContract.Until <= Day + 1 && Health.Risk(p.FromId + SeasonYear) < 45)))
				{
					if (staffContract != null)
					{
						EndStaffContract(staffContract);
						SetStaffValue(staffContract.Role, staffContract.Club, 70);
					}
					p.Role = 0;
					p.Price = Math.Max(10, p.Price * 2);
					Log(p.Name + " готов возглавить команду после работы в штабе.");
				}
			}
		}

		internal void RetirePro(Player p)
		{
			EndPlayerCommitments(p);
			p.Retired = true;
			p.Team = -1;
			p.Signed = false;
			p.Years = 0;
			p.Relief = false;
			AgentOffers.RemoveAll((AgentOffer o) => o.PlayerId == p.Id);
			Talks.RemoveAll((Talk o) => o.PlayerId == p.Id);
			Watchlist.Remove(p.Id);
			Retirements++;
			Log(p.Name + " завершил игровую карьеру.");
			if (!p.Id.StartsWith("academy-") && !p.Id.StartsWith("intake-") && !p.Id.StartsWith("rookie-") && !(p.Id == "free1") && !(p.Id == "free2") && !(p.Id == "free3"))
			{
				double num = 0.35 * (double)p.Leadership + 0.23 * (double)p.Teamwork + 0.22 * (double)p.Discipline + 0.2 * (double)p.HockeySense;
				int num2 = Health.Risk(p.Id + "mentor");
				if (!((double)num2 > num - 21.0) && !Graduates.Any((StaffCandidate x) => x.Name == p.Name) && !Candidates.Any((StaffCandidate x) => x.Name == p.Name))
				{
					int num3 = ((p.Position == "Вратарь") ? 3 : ((!(p.Position == "Защитник")) ? 1 : 2));
					int num4 = (int)Measurements.Bound(44.0 + 0.28 * num + 0.11 * (double)p.HockeySense + (double)Math.Min(3, p.CareerCups.Count) + (double)((Health.Risk(p.Id + "staff") - 50) / 6), 58.0, 84.0);
					StaffCandidate staffCandidate = new StaffCandidate(p.Name, num3, num4, Math.Max(2, (num4 - 55) / 3), AlumniProfile41(p));
					staffCandidate.ReadyYear = SeasonYear + 1;
					staffCandidate.FromId = p.Id;
					StaffCandidate staffCandidate2 = staffCandidate;
					Graduates.Add(staffCandidate2);
					Log(p.Name + " начал стажировку. Направление «" + StaffCandidate.Roles[num3] + "», выход на рынок летом " + staffCandidate2.ReadyYear + ".");
				}
			}
		}

		internal void ContinueGenerated(Player p, int former = -1)
		{
			if (former >= 0 && p.AgeIn(SeasonYear) <= 25 && (p.Id.StartsWith("academy-") || p.Id.StartsWith("intake-") || p.Id.StartsWith("rookie-")))
			{
				Players.Remove(p);
				p.Team = former;
				p.AffiliateId = ReserveClub(former);
				p.AssignedDay = Day;
				p.JuniorRights = (p.TwoWay = true);
				p.Signed = false;
				p.Wage = 3;
				p.Years = 2;
				Farm.Add(p);
				Log(p.Name + " вернулся в резерв по окончании договора.");
			}
			else if (p.Id.StartsWith("academy-") || p.Id.StartsWith("intake-") || p.Id.StartsWith("rookie-") || p.Id == "free1" || p.Id == "free2" || p.Id == "free3")
			{
				p.Retired = true;
				Log(p.Name + " покинул систему клуба по окончании договора.");
			}
		}

		internal void RebuildDepartments()
		{
			foreach (int t in Hockey.Teams.Where((int num) => !Managed(num)))
			{
				List<Player> players = Players;
				Func<Player, bool> predicate = (Player p) => p.Team == t && p.Position == "Вратарь" && p.Overall >= 80;
				bool goalieNeed = !players.Any(predicate);
				int budget = Cash[t] - Reserve(t);
				StaffCandidate staffCandidate = (from p in PeopleMarket
					where p.Role >= 1 && p.Role <= 4 && !p.Name.Contains(" · ") && p.Price <= budget && !StaffDeals.Any((StaffContract d) => d.Name == p.Name || (d.Club == t && d.Role == p.Role && d.Until > Day + 1))
					where Grade(p) >= StaffValue(p.Role, t) + ((p.FromId != null) ? 1 : 2)
					orderby (double)(Grade(p) - StaffValue(p.Role, t)) - (double)p.Price * 0.22 + (double)((p.FromId != null) ? 2 : 0) + (double)((p.Role == 3 && goalieNeed) ? 4 : 0) descending
					select p).FirstOrDefault();
				if (staffCandidate != null)
				{
					int weakness = staffCandidate.Role;
					StaffContract staffContract = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == t && d.Role == weakness);
					if (staffContract != null)
					{
						EndStaffContract(staffContract);
					}
					Post(t, new ClubEntry
					{
						Day = Day,
						StaffCost = (long)staffCandidate.Price * 1000000L,
						Description = "Усиление штаба · " + staffCandidate.Name
					});
					StaffDeals.Add(new StaffContract
					{
						Name = staffCandidate.Name,
						Club = t,
						Role = weakness,
						Previous = 70,
						Salary = staffCandidate.Price,
						Until = Day + 365
					});
					SetStaffValue(weakness, t, Grade(staffCandidate));
					StaffMoves++;
					Log(Hockey.Clubs[t] + " · " + StaffCandidate.Roles[weakness] + " · " + staffCandidate.Name);
				}
			}
		}

		private StaffCandidate Head(int team)
		{
			StaffContract deal = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == team && d.Role == 0);
			if (deal != null)
			{
				return deal.Name == null ? null : NamedStaff41(deal.Name);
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
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate != null)
			{
				if (CoachCard.Find(staffCandidate.Name) == null)
				{
					return staffCandidate.Skill - 5;
				}
				return CoachCard.Find(staffCandidate.Name).Flex;
			}
			return 65;
		}

		public int HeadCommunication(int team)
		{
			StaffCandidate staffCandidate = Head(team);
			if (staffCandidate != null)
			{
				return Math.Min(99, staffCandidate.Skill + ChangeOf(staffCandidate.Name));
			}
			return 70;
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
			if (candidate == null || !PeopleMarket.Contains(candidate) || StaffDeals.Any((StaffContract d) => d.Name == candidate.Name))
			{
				return "Этот специалист недоступен.";
			}
			if (candidate.Origin != null)
			{
				return HireOutside(candidate, RequestedStaffSalary(candidate));
			}
			if (Cash[Club] < candidate.Price)
			{
				return "Клубу не хватает средств на контракт.";
			}
			StaffContract staffContract = StaffDeals.FirstOrDefault((StaffContract d) => d.Role == candidate.Role && d.Club == Club);
			int previous = 70;
			if (staffContract != null)
			{
				EndStaffContract(staffContract);
			}
			Cash[Club] -= candidate.Price;
			StaffDeals.Add(new StaffContract
			{
				Name = candidate.Name,
				Role = candidate.Role,
				Club = Club,
				Until = Day + 365,
				Previous = previous,
				Salary = candidate.Price
			});
			SetStaffValue(candidate.Role, Club, Grade(candidate));
			string text = candidate.Name + " возглавляет направление «" + StaffCandidate.Roles[candidate.Role] + "» до " + DateOf(Day + 365) + ".";
			Log(text);
			return text;
		}

		private void ExpireStaff()
		{
			ReviewBench();
			StaffContract[] array = StaffDeals.Where((StaffContract x) => x.Until <= Day).ToArray();
			foreach (StaffContract staffContract in array)
			{
				if (staffContract.Club != Club && staffContract.Role >= 1 && staffContract.Role <= 4)
				{
					staffContract.Until = August(SeasonYear + 1);
					continue;
				}
				SetStaffValue(staffContract.Role, staffContract.Club, staffContract.Previous);
				EndStaffContract(staffContract);
				Log(Hockey.Clubs[staffContract.Club] + ": контракт " + staffContract.Name + " завершён. Обязанности принимает штатный специалист.");
			}
			ReviewDirectors();
		}

		internal void PrepareStaffMarket()
		{
			PrepareDirectors();
			int first = (StaffMarketReady ? Math.Max(4, StaffClubs) : 0);
			if (first >= Hockey.Clubs.Length)
			{
				return;
			}
			foreach (StaffCandidate p in Candidates.Where((StaffCandidate x) => x.Native >= first && x.Role != 5))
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
			StaffClubs = Hockey.Clubs.Length;
		}

		internal int AskFee(StaffCandidate p, StaffContract deal)
		{
			return Math.Max(2, (int)Math.Ceiling((double)p.Price * (0.65 + (double)Math.Min(730, Math.Max(0, deal.Until - Day)) / 365.0)));
		}

		internal string TransferStaff(StaffCandidate p, int seller, int fee, int salary)
		{
			StaffContract staffContract = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == seller && d.Name == p.Name && d.Until > Day);
			if (staffContract == null || seller == Club || fee < 0 || salary < 1)
			{
				return "Специалист недоступен для этого перехода.";
			}
			int num = AskFee(p, staffContract);
			if (fee < (int)Math.Ceiling((double)num * 0.84))
			{
				return Hockey.Clubs[seller] + " отклоняет предложение. Встречная цена " + Math.Max((int)Math.Ceiling((double)num * 0.84), num - (int)Math.Ceiling((double)fee * 0.1)) + " млн ₽.";
			}
			if (salary < p.Price)
			{
				return p.Name + " согласует переход за " + p.Price + " млн ₽ в год.";
			}
			if ((long)fee + (long)salary > Cash[Club])
			{
				return "Клубу не хватает средств на компенсацию и контракт.";
			}
			EndStaffContract(staffContract);
			SetStaffValue(p.Role, seller, 70);
			StaffContract staffContract2 = StaffDeals.FirstOrDefault((StaffContract d) => d.Club == Club && d.Role == p.Role);
			if (staffContract2 != null)
			{
				EndStaffContract(staffContract2);
			}
			Cash[Club] -= fee + salary;
			Cash[seller] += fee;
			StaffDeals.Add(new StaffContract
			{
				Name = p.Name,
				Role = p.Role,
				Club = Club,
				Previous = 70,
				Until = Day + 365,
				Salary = salary
			});
			SetStaffValue(p.Role, Club, Grade(p));
			string text = p.Name + " переходит из клуба «" + Hockey.Clubs[seller] + "» в «" + Hockey.Clubs[Club] + "». Компенсация " + fee + " млн ₽, оклад " + salary + " млн ₽ за год.";
			Log(text);
			return text;
		}

		internal VhlLine[] VhlTable(int year)
		{
			Dictionary<int, VhlLine> dictionary = Affiliate.All.ToDictionary((Affiliate x) => x.Id, (Affiliate x) => new VhlLine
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
            foreach (Player item in VhlPlayers41())
			{
				if (item.RehabDays > 0)
				{
					item.RehabDays--;
				}
				item.Fatigue = Math.Max(0.0, item.Fatigue - 9.0);
				item.ConditionBody(false, item.ReturnDay > Day, (item.WaiverUntil <= 0) ? 2 : 0);
				if (item.WaiverUntil == 0 && item.ReturnDay <= Day)
				{
					item.Rhythm += (48.0 - item.Rhythm) * 0.04;
				}
			}
			if (SeasonYear != LegacyVhlYear41)
            {
                if (DateTime.IsLeapYear(SeasonYear+1))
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
			Random rnd = new Random(BargainingSeed + Day * 13007 + a * 173 + b);
			int[] clubs = new int[2] { a, b };
			Player[][] array = new Player[2][];
			double[] array2 = new double[2];
			for (int i = 0; i < 2; i++)
			{
				int id = clubs[i];
				Player[] pool = VhlPlayers41().Where((Player player) => player.AffiliateId == id && player.ReturnDay <= Day && player.WaiverUntil == 0 && player.AssignedDay < Day && player.LastFarmGame != Day).ToArray();
				array[i] = FarmRoles.SelectMany((string pos) => (from player in pool
					where player.Position == pos
					orderby (double)player.Overall * player.Efficiency() + rnd.NextDouble() * (double)((pos == "Вратарь") ? 14 : 7) descending
					select player).Take((pos == "Вратарь") ? 1 : RoleSlots(pos))).ToArray();
				array2[i] = 69.0 + (double)(Health.Risk("vhl-" + id) - 50) * 0.066 + array[i].Sum((Player player) => (double)(player.Overall - 69) * ((player.Position == "Вратарь") ? 0.14 : 0.05));
			}
			double num = Math.Max(-0.32, Math.Min(0.32, 0.048 * (array2[0] - array2[1])));
			int[] array3 = new int[2]
			{
				GoalsVhl(rnd, 2.65 * Math.Exp(num)),
				GoalsVhl(rnd, 2.4 * Math.Exp(0.0 - num))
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
			for (int i2 = 0; i2 < 2; i2++)
			{
				List<VhlStat> list = new List<VhlStat>();
				Player[] array4 = array[i2];
				foreach (Player p in array4)
				{
					VhlStat vhlStat = VhlRecord41(p, clubs[i2], stage);
					bool flag2 = p.Position == "Вратарь";
					int num3 = (flag2 ? 60 : Math.Max(7, Math.Min(24, ((p.Position == "Защитник") ? 17 : 14) + (p.Overall - 68) / 2 + rnd.Next(-3, 4))));
					vhlStat.Games++;
					vhlStat.Minutes += num3;
					if (flag2)
					{
						vhlStat.Against += array3[1 - i2];
						vhlStat.Shots += Math.Max(array3[1 - i2], rnd.Next(22, 39));
					}
					else
					{
						list.Add(vhlStat);
					}
					p.LastFarmGame = Day;
					p.Rhythm = Math.Min(94.0, p.Rhythm + 6.0);
					p.Fatigue = Math.Min(100.0, p.Fatigue + (double)num3 * (flag2 ? 0.38 : 1.04) * p.Body.Load);
					FarmGrowth(p, num3, flag2);
				}
				AwardGoalsVhl41(rnd, array4, list, array3[i2]);
            }
        }

        internal void FarmGrowth(Player p, int minutes, bool goalie)
		{
			if (minutes <= 0 || p.AgeIn(SeasonYear) > 26 || p.Overall >= p.Ceiling)
			{
				return;
			}
			var staff41 = TeachingStaff41(p.Team);
			double num = TeachingGrade41(staff41, p);
			double num2 = Measurements.Bound(1.0 - (double)(p.Overall - 72) * 0.052, 0.32, 1.08);
			p.MinutesCredit += (p.AgeIn(SeasonYear)<23?SchoolBoost41(p.Team):1.0) * (double)minutes * (goalie ? 0.42 : 1.0) * num2 * FarmSpeed41(num);
			if (p.MinutesCredit < 105.0)
			{
				return;
			}
			p.MinutesCredit -= 105.0;
			int num3 = CoachedSkill41(staff41, p, (p.TrainingFocus >= 0 && Day % 3 == 0) ? p.TrainingFocus : (Health.Risk(p.Id + Day) % 6), SeasonYear);
			for (int i = 0; i < 6; i++)
			{
				int num4 = (num3 + i) % 6;
				if (p.Attributes[num4] < Math.Min(99, p.Ceiling + 3) && p.CanTrainSkill(SeasonYear, num4))
				{
					p.Attributes[num4]++;
					p.Adjust31(num4, 1, true);
					p.Overall = People.Rating(p.Position, p.Attributes);
					break;
				}
			}
		}

		private void FarmYear()
		{
			ILookup<string, VhlStat> lookup = VhlStats.Where((VhlStat s) => s.Year == SeasonYear - 1).ToLookup((VhlStat x) => x.Id);
			Player[] array = Farm.ToArray();
			foreach (Player player in array)
			{
				player.LastSeasonGames = lookup[player.Id].Sum((VhlStat s) => s.Games);
				if (FinishReserveYear41(player, Farm)) continue;
				player.ApplySeason31(NextSkills(player, SeasonYear, player.Attributes));
				player.Overall = People.Rating(player.Position, player.Attributes);
				if (player.Team >= 0 && !player.JuniorRights && player.AgeIn(SeasonYear) >= 39)
				{
					Farm.Remove(player);
					Players.Add(player);
					RetirePro(player);
				}
			}
			IndependentYear41(lookup);
			foreach (int team2 in Hockey.Teams)
			{
				AddClass(team2);
			}
		}
	}
}
