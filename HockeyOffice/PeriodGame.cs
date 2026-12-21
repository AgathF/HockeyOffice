using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace HockeyOffice
{
	public partial class PeriodGame
	{
		internal const int FrameSize = 48;

		internal const int EmptySlot = 255;

		private static readonly Dictionary<string, double> Benchmarks = LeagueData.ReadRows("HockeyBenchmarks.csv").ToDictionary((string[] r) => r[0], (string[] r) => LeagueData.Number(r[3]));

		public int[] BenchSkill = new int[2];

		public int[] Flexibility = new int[2];

		public int[] ExtraSeconds = new int[2];

		public int[] PullAt = new int[2];

		public int[] Regrouped = new int[2];

		public bool[] EmptyNet = new bool[2];

		public int[] EmptyNetGoals = new int[2];

		public string[] ExtraId = new string[2];

		public bool RelationshipsRecorded;

		public string[] MatchCoaches;

		public int[] TensionUntil = new int[2];

		public int[] FightSpirit = new int[2];

		public int Fights;

		public bool DetailedActions;

		public bool DrawPending;

		public int ReboundSide = -1;

		public int ReboundUntil;

		private int bankWall;

		private static readonly double[,] StyleVolume = new double[4, 4]
		{
			{ 1.109, 1.144, 0.928, 1.25 },
			{ 0.903, 0.933, 0.812, 1.028 },
			{ 1.179, 1.194, 0.965, 1.341 },
			{ 1.002, 1.045, 0.807, 1.092 }
		};

		public double[] TravelLoad;

		public bool RouteModel;

		public int[] Regulation;

		public int[] MatchPoints;

		public int OvertimeSeconds;

		public bool Shootout;

		public string DecidingShooter;

		// XmlSerializer writes fields before properties. Keep every member following
		// the first deferred list in property order to retain the 0.41 wire layout.
		private List<PenaltyVisit> boxVisits = new List<PenaltyVisit>();
		public List<PenaltyVisit> BoxVisits
		{
			get { if (detailsParkedG1) RestoreDetailsG1(); return boxVisits; }
			set { if (detailsParkedG1) RestoreDetailsG1(); boxVisits = value; }
		}

		private static readonly string[] Fouls = new string[32]
		{
			"Подножка • соперник сбит с ног", "Задержка клюшкой • зацеп при погоне", "Задержка • соперника придержали рукой", "Блокировка • помеха игроку без шайбы", "Удар клюшкой • удар по рукам соперника", "Грубость • лишняя стычка после борьбы", "Высокая клюшка • контакт выше плеч", "Толчок клюшкой • давление двумя руками", "Задержка игры • шайба выброшена за стекло", "Атака на борт • опасный толчок у борта",
			"Атака коленом • выставленное колено", "Удар локтем • опасный контакт", "Неправильная атака • силовой приём с разбега", "Задержка клюшки соперника • захват рукой", "Нарушение численного состава • ошибка при смене", "Атака сзади • соперник не видел контакт", "Атака в голову • опасный силовой приём", "Неспортивное поведение • спор с судьёй", "Помеха вратарю • контакт в площади ворот", "Удар концом клюшки • опасное движение",
			"Колющее движение • опасная игра крюком", "Грубость • стычка после свистка", "Подсечка • удар ногой сзади", "Игра сломанной клюшкой • инвентарь не отброшен", "Игра рукой • шайба зажата в ладони", "Бросок клюшки • помеха сопернику", "Удар головой • опасный контакт", "Атака игрока без шайбы • запоздалый силовой приём", "Нарушение процедуры вбрасывания • повторная ошибка", "Умышленный сдвиг ворот • остановка атаки",
			"Захват маски • опасная стычка", "Удар ногой • опасный контакт"
		};

		public int Away { get; set; } = -1;

		public int Stage { get; set; }

		public bool Forfeit { get; set; }

		public double TiedPace { get; set; } = 1.0;

		public double[] ShotConversion { get; set; } = new double[2] { 1.0, 1.0 };

		public bool MedicalReview { get; set; }

		public int Day { get; set; }

		public int Seed { get; set; }

		public int Home { get; set; }

		public int Period { get; set; }

		public int PenaltyEnd { get; set; }

		public int BenchVersion { get; set; }

		public double[] SpecialFactor { get; set; } = new double[2] { 1.0, 1.0 };

		public int[] PowerSeconds { get; set; } = new int[2];

		public string InBox { get; set; }

		public double[] Rates { get; set; } = new double[2];

		public int[] Score { get; set; } = new int[2];

		public int[] PowerGoals { get; set; } = new int[2];

		public int[] ShortGoals { get; set; } = new int[2];

		public int[] Penalties { get; set; } = new int[2];

		private List<MatchPlayer> squad = new List<MatchPlayer>();
		public List<MatchPlayer> Squad
		{
			get { if (SummaryOnly) return SummaryRoster(); if (detailsParkedG1) RestoreDetailsG1(); return squad; }
			set { if (detailsParkedG1) RestoreDetailsG1(); squad = value; }
		}

		private List<string> events = new List<string>();
		public List<string> Events
		{
			get { if (detailsParkedG1) RestoreDetailsG1(); return events; }
			set { if (detailsParkedG1) RestoreDetailsG1(); events = value; }
		}

		public bool LiveModel { get; set; }

		public int Elapsed { get; set; }

		public int Owner { get; set; } = -1;

		public int[] BenchProfile { get; set; } = new int[2];

		public int[] Systems { get; set; } = new int[2];

		public int[] PeriodStart { get; set; } = new int[2];

		public int[] ControlSeconds { get; set; } = new int[2];

		public int[] PassAttempts { get; set; } = new int[2];

		public int[] CompletedPasses { get; set; } = new int[2];

		public int LooseSeconds { get; set; }

		public string Carrier { get; set; }

		public string LastPass { get; set; }

		public string SecondPass { get; set; }

		public string[] HomeIceIds { get; set; } = new string[0];

		public string[] AwayIceIds { get; set; } = new string[0];

		public string[] HomeIce { get; set; } = new string[0];

		public string[] AwayIce { get; set; } = new string[0];

		public bool TrackLocations { get; set; }

		public bool UseShotMatchups { get; set; }

		public double[] FinishingReference { get; set; } = new double[2] { 78.0, 78.0 };

		private List<LocatedShot> shotLog = new List<LocatedShot>();
		public List<LocatedShot> ShotLog
		{
			get { if (detailsParkedG1) RestoreDetailsG1(); return shotLog; }
			set { if (detailsParkedG1) RestoreDetailsG1(); shotLog = value; }
		}

		private static readonly string[] Zones = new string[4] { "синяя линия", "фланг", "слот", "пятак" };

		private static readonly double[] Danger = new double[4] { 0.48, 0.72, 1.3, 1.72 };

		public bool Spatial { get; set; }

		public bool PressureMovement { get; set; }

		public string PressuredRecovery { get; set; }

		public double PuckX { get; set; } = 30.0;

		public double PuckY { get; set; } = 14.0;

		private MatchPlayer passFrom;

		private MatchPlayer passTo;

		private MatchPlayer passCut;

		private double fromX;

		private double fromY;

		private double aimX;

		private double aimY;

		private double passChance;

		private byte passResult;

		private readonly List<byte> frames = new List<byte>();

		internal byte[] ArchivedSheet;

		private int parkedFrameCount;

		public bool UnitMovement { get; set; }

		public bool ReadPressure { get; set; }

		private static readonly double[,] Power131 = new double[5, 2]
		{
			{ 48.0, 4.0 },
			{ 50.0, 14.0 },
			{ 48.0, 24.0 },
			{ 55.0, 14.0 },
			{ 40.5, 14.0 }
		};

		private static readonly double[,] PowerOverload = new double[5, 2]
		{
			{ 53.0, 4.0 },
			{ 55.0, 12.0 },
			{ 48.0, 7.0 },
			{ 41.0, 6.0 },
			{ 42.0, 20.0 }
		};

		private static readonly double[,] KillBox = new double[4, 2]
		{
			{ 15.0, 9.0 },
			{ 15.0, 19.0 },
			{ 7.0, 10.0 },
			{ 7.0, 18.0 }
		};

		private static readonly double[,] KillDiamond = new double[4, 2]
		{
			{ 18.0, 14.0 },
			{ 11.0, 7.0 },
			{ 11.0, 21.0 },
			{ 6.0, 14.0 }
		};

		internal bool PlayingOvertime
		{
			get
			{
				if (Period == 2 && Regulation != null && Elapsed == 3600)
				{
					return MatchPoints == null;
				}
				return false;
			}
		}

		public int Visitors
		{
			get
			{
				if (Away >= 0)
				{
					return Away;
				}
				return Hockey.DefaultOpponent(Home);
			}
		}

		public int ClockSeconds
		{
			get
			{
				return (LiveModel ? Elapsed : (Period * 1200)) + OvertimeSeconds;
			}
		}

		internal bool FramesParked
		{
			get
			{
				return parkedFrameCount > 0;
			}
		}

		[XmlElement(DataType = "base64Binary")]
		public byte[] PositionFrames
		{
			get
			{
				RestoreFrames();
				return frames.ToArray();
			}
			set
			{
				parkedFrameCount = 0;
				frames.Clear();
				if (value != null)
				{
					if (value.Length % 48 != 0)
					{
						throw new FormatException("Повреждён повтор матча.");
					}
					frames.AddRange(value);
				}
			}
		}

		internal int FrameCount
		{
			get
			{
				if (parkedFrameCount <= 0)
				{
					return frames.Count / 48;
				}
				return parkedFrameCount;
			}
		}

		internal double BlueLine
		{
			get
			{
				if (!ReadPressure)
				{
					return 18.0;
				}
				return 22.5;
			}
		}

		internal bool ReplaceStarter(MatchPlayer starter, MatchPlayer backup, int t, int deficit)
		{
			if (starter.Against < 3 || deficit < 2 || t >= 3060 || backup.Played)
			{
				return false;
			}
			LocatedShot[] array = ShotLog.Where((LocatedShot s) => s.Keeper == starter.Id).ToArray();
			double num = ((array.Length > 0) ? array.Sum((LocatedShot s) => s.Chance) : (0.091 * (double)(starter.Against + starter.Saves)));
			int burst = array.Count((LocatedShot s) => s.Goal && s.Second >= t - 360);
			int side = starter.Side;
			double num2 = (double)starter.Against - num;
			double num3 = KeeperUrgency(side, num2, starter.Against, burst, backup.KeeperRating - starter.KeeperRating, deficit, t);
			if (starter.Against == 3 && (t > 1550 || num2 < 1.85))
			{
				return false;
			}
			return num3 > 1.29 + 0.003 * (double)(Health.Risk(starter.Id) - 50);
		}

		private void Regroup(int side, int time)
		{
			if (Regrouped[side] > 0 || Score[side] >= Score[1 - side] || BenchSkill[side] == 0)
			{
				return;
			}
			var array = (from p in Squad
				where p.Side == side && !p.Defender && !p.Goalie && !p.Dismissed && p.EvenSeconds >= 120
				group p by p.Order / 3 into g
				where g.Count() == 3
				select new
				{
					Number = g.Key,
					Players = g.ToArray(),
					Result = g.Average((MatchPlayer p) => p.EvenFor - p.EvenAgainst - 0.18 * (double)p.EvenGoalsAgainst)
				} into x
				orderby x.Result
				select x).ToArray();
			if (array.Length < 2)
			{
				return;
			}
			var weak = array.FirstOrDefault(x => x.Number < 2);
			if (weak == null)
			{
				return;
			}
			var anon = array.LastOrDefault(x => x.Number > weak.Number);
			if (anon == null)
			{
				return;
			}
			double num = ((time == 1200) ? 0.97 : 0.66) - 0.003 * (double)(Flexibility[side] - 75) - 0.004 * (double)(Mastery(side) - 75) + ((Systems[side] == 2) ? (-0.08) : ((Systems[side] == 3) ? 0.08 : 0.0)) + 0.004 * ErrorAtBench(side, time / 1200 + 1);
			if (!(weak.Result > -0.29) && !(anon.Result - weak.Result < num) && (time != 1200 || Score[1 - side] - Score[side] >= 2))
			{
				Func<MatchPlayer, double> keySelector = (MatchPlayer p) => 0.28 * (double)p.Shots + 0.52 * (double)p.Assists + 0.55 * (double)p.Goals + 0.026 * TacticalChoice(side, p) - 0.08 * (double)p.Minutes;
				MatchPlayer matchPlayer = weak.Players.Where((MatchPlayer p) => p.Order % 3 != 1).OrderBy(keySelector).First();
				MatchPlayer matchPlayer2 = anon.Players.Where((MatchPlayer p) => p.Order % 3 != 1).OrderByDescending(keySelector).First();
				int order = matchPlayer.Order;
				matchPlayer.Order = matchPlayer2.Order;
				matchPlayer2.Order = order;
				Regrouped[side] = time;
				Event(time, Club(side) + " · перестановка в тройках " + (weak.Number + 1) + " и " + (anon.Number + 1) + " · " + matchPlayer.Name + " ↔ " + matchPlayer2.Name + " · уступаем по качеству моментов");
			}
		}

		private void ExtraAttacker(int side, int time, int strength, MatchPlayer[][] active, MatchPlayer[] pool, MatchPlayer goalie)
		{
			int num = Score[1 - side] - Score[side];
			bool pulled = EmptyNet[side];
			int num2 = PullWindow(side, num);
			bool flag = num >= 1 && num <= 2 && strength >= 0 && active[side].Length == 5 && time >= 3600 - num2;
			double num3 = Forward(side, PuckX);
			bool flag2 = (Owner == side && num3 >= (double)((Systems[side] == 2) ? 18 : ((Systems[side] == 3) ? 26 : 22))) || (Owner < 0 && num3 >= 39.0 && Mastery(side) < 82);
			if (flag && (pulled || flag2 || (time >= 3570 && Owner != 1 - side && num3 > 0.0)))
			{
				MatchPlayer matchPlayer = (from p in pool
					where !p.Dismissed && p.FightUntil <= time && !active[side].Contains(p) && !BoxVisits.Any(v=>v.Player==p.Id && v.Released>time)
					orderby pulled && time % 45 != 0 && p.Id == ExtraId[side] descending, TacticalChoice(side, p) descending
					select p).FirstOrDefault();
				if (matchPlayer != null)
				{
					active[side] = active[side].Concat(new MatchPlayer[1] { matchPlayer }).ToArray();
					ExtraId[side] = matchPlayer.Id;
					EmptyNet[side] = true;
					ExtraSeconds[side] += 5;
					if (!pulled)
					{
						if (PullAt[side] == 0)
						{
							PullAt[side] = time;
						}
						Event(time, Club(side) + " · " + goalie.Name + " на скамейке, шестой полевой · " + matchPlayer.Name + " · " + Hockey.Styles[Systems[side]] + " · " + Score[0] + ":" + Score[1]);
					}
					return;
				}
			}
			if (pulled)
			{
				RestoreKeeper(side, time, goalie);
			}
		}

		private void RestoreKeeper(int side, int time, MatchPlayer keeper)
		{
			EmptyNet[side] = false;
			ExtraId[side] = null;
			Event(time, Club(side) + " · " + keeper.Name + " возвращается в ворота");
		}

		private void UpdateUnits(MatchPlayer[][] active, MatchPlayer[] current)
		{
			for (int i = 0; i < 2; i++)
			{
				MatchPlayer[] source = (EmptyNet[i] ? active[i] : active[i].Concat(new MatchPlayer[1] { current[i] }).ToArray());
				string[] array = source.Select((MatchPlayer p) => p.Id).ToArray();
				string[] array2 = source.Select((MatchPlayer p) => p.Name + (p.Goalie ? " (вр.)" : "")).ToArray();
				if (i == 0)
				{
					HomeIceIds = array;
					HomeIce = array2;
				}
				else
				{
					AwayIceIds = array;
					AwayIce = array2;
				}
			}
		}

		private void TrackEven(MatchPlayer[][] active, LocatedShot shot)
		{
			MatchPlayer[] array = active[shot.Side];
			foreach (MatchPlayer matchPlayer in array)
			{
				matchPlayer.EvenFor += shot.Chance;
			}
			MatchPlayer[] array2 = active[1 - shot.Side];
			foreach (MatchPlayer matchPlayer2 in array2)
			{
				matchPlayer2.EvenAgainst += shot.Chance;
				if (shot.Goal)
				{
					matchPlayer2.EvenGoalsAgainst++;
				}
			}
		}

		private int Mastery(int side)
		{
			if (BenchSkill[side] <= 0)
			{
				return 75;
			}
			return Math.Min(100, BenchSkill[side]);
		}

		private double ErrorAtBench(int side, int decision)
		{
			uint num = (uint)(Seed + -1640531527 * (1 + 2 * decision + side));
			num = (num ^ (num >> 16)) * 2146121005;
			num = (num ^ (num >> 15)) * 2221713035u;
			num ^= num >> 16;
			return ((double)num / 2147483648.0 - 1.0) * (double)(100 - Mastery(side));
		}

		internal int PullWindow(int side, int deficit)
		{
			if (deficit != 1 && deficit != 2)
			{
				return 0;
			}
			int num;
			switch (Systems[side])
			{
			default:
				num = 0;
				break;
			case 3:
				num = -14;
				break;
			case 1:
				num = 6;
				break;
			case 2:
				num = 16;
				break;
			}
			int num2 = num;
			int num3 = (int)Benchmarks[(deficit == 1) ? "pull_1" : "pull_2"];
			int num4 = num3 + 20 + num2 + ((BenchProfile[side] == 0) ? 10 : (-5)) + (Flexibility[side] - 75) / 2 + ((Stage >= 2) ? 15 : 0);
			int num5 = (int)Math.Round((double)(Mastery(side) - 75) * ((deficit == 2) ? 0.55 : 0.2) + ErrorAtBench(side, 0) * 0.85);
			return Math.Max(60, Math.Min(300, num4 + num5));
		}

		internal double TacticalChoice(int side, MatchPlayer p)
		{
			double num;
			switch (Systems[side])
			{
			case 0:
				num = 0.43 * (double)p.PassSkill + 0.34 * p.PuckControl + 0.23 * p.Release;
				break;
			case 1:
				num = 0.48 * p.Skating + 0.37 * p.Release + 0.15 * (double)p.PassSkill;
				break;
			case 2:
				num = 0.43 * p.Strength + 0.3 * p.Release + 0.27 * p.Skating;
				break;
			default:
				num = 0.38 * p.Positioning + 0.32 * (double)p.PassSkill + 0.3 * p.Release;
				break;
			}
			double num2 = Math.Max(0.15, Math.Min(0.8, (double)(Mastery(side) - 45) * 0.015));
			double num3 = (double)Math.Max(0, p.IceSeconds - 1080) / 180.0;
			return (1.0 - num2) * p.AttackSkill + num2 * (num - num3) + (Units418==null?.12:.012) * p.PowerSkill;
		}

		internal double KeeperUrgency(int side, double poor, int against, int burst, double gap, int deficit, int t)
		{
			double num = (double)(Mastery(side) - 75) / 25.0;
			double num2 = ((Systems[side] == 2) ? 0.09 : ((Systems[side] == 3) ? (-0.08) : 0.0));
			return (0.54 + 0.13 * num) * poor + (0.29 - 0.1 * num) * (double)(against - 3) + 0.19 * (double)(deficit - 2) + ((burst >= 3) ? 0.46 : 0.0) + (0.014 + 0.005 * num) * gap + num2 + 0.004 * (double)(Flexibility[side] - 75) - 0.00019 * (double)t + 0.006 * ErrorAtBench(side, 1);
		}

		internal double Restraint(int side, int time, MatchPlayer[] eligible, MatchPlayer[] opponents)
		{
			if (opponents.Length == 0 || eligible.Length == 0)
			{
				return 1.0;
			}
			double num = (double)Math.Max(0, opponents.Max((MatchPlayer q) => q.Temper) - 65) / 35.0;
			if (time < TensionUntil[side])
			{
				num += 0.8;
			}
			if (num == 0.0)
			{
				return 1.0;
			}
			double num2 = eligible.Average((MatchPlayer x) => (double)x.Discipline - 0.35 * (double)x.Roughness);
			return Measurements.Bound(1.0 + num * (47.0 - num2) * 0.002, 0.9, 1.12);
		}

		internal bool Fight(int time, Random rng, MatchPlayer initiator, MatchPlayer other)
		{
			if (initiator.Goalie || other.Goalie || !UnitMovement || time >= 3600 || Fights >= 3 || initiator.Side == other.Side || initiator.FightUntil > time || other.FightUntil > time || initiator.Dismissed || other.Dismissed || Squad.Any((MatchPlayer x) => x.FightUntil > time))
			{
				return false;
			}
			if (Enumerable.Range(0, 2).Any((int t) => Squad.Count((MatchPlayer x) => x.Side == t && !x.Goalie && !x.Dismissed) < 8))
			{
				return false;
			}
			int side = initiator.Side;
			double val = 0.07 + 0.005 * (double)Math.Min(initiator.Temper, other.Temper) + 0.002 * (double)initiator.Temper;
			if (rng.NextDouble() > Math.Min(0.83, val))
			{
				return false;
			}
			Fights++;
			bool flag = initiator.Discipline < 55 && rng.NextDouble() < 0.35;
			bool flag2 = BoxVisits.Any((PenaltyVisit v) => v.Side != side && v.Start >= time - 180 && v.Impact >= 2);
			MatchPlayer[] array = new MatchPlayer[2] { initiator, other };
			foreach (MatchPlayer matchPlayer in array)
			{
				matchPlayer.FightUntil = time + 300;
				bool flag3 = matchPlayer == initiator && flag;
				bool flag4 = (flag3 && time >= 3300) || (matchPlayer.Minutes >= 5 && rng.NextDouble() < 0.15);
				if (flag4)
				{
					matchPlayer.Dismissed = true;
				}
				matchPlayer.Minutes += 5 + (flag3 ? 2 : 0) + (flag4 ? 20 : 0);
				Penalties[matchPlayer.Side]++;
				BoxVisits.Add(new PenaltyVisit
				{
					Player = matchPlayer.Id,
					Side = matchPlayer.Side,
					Start = time,
					Released = time + 300,
					Minutes = 5,
					Opponent = ((matchPlayer == initiator) ? other.Id : initiator.Id),
					Confrontation = true,
					Impact = 2,
					Coincidental = true,
					Misconduct = (flag4 ? 20 : 0),
					Reason = "Драка · обоюдные большие штрафы"
				});
				if (flag3)
				{
					BoxVisits.Add(new PenaltyVisit
					{
						Player = matchPlayer.Id,
						Side = matchPlayer.Side,
						Start = time,
						Released = time + 120,
						Minutes = 2,
						Reason = "Зачинщик драки"
					});
					matchPlayer.FightUntil += 120;
				}
				TensionUntil[matchPlayer.Side] = time + 480;
			}
			Possession(-1);
			int num2 = (flag ? (-2) : ((flag2 && initiator.Support >= 50) ? 2 : ((Score[side] < Score[1 - side] && initiator.Support >= 65) ? 1 : 0)));
			FightSpirit[side] += num2;
			Event(time, "Драка · " + initiator.Name + " и " + other.Name + " · обоим по 5 мин" + (flag ? " · зачинщику ещё 2 мин" : " · составы равные") + ((initiator.Dismissed || other.Dismissed) ? " · удаление до конца игры" : "") + ((num2 == 0) ? "" : ((num2 > 0) ? " · партнёры поддержали своего" : " · скамейка недовольна лишним штрафом")));
			return true;
		}

		private double VolumeFactor(int side)
		{
			double n = ((RouteModel || TravelLoad == null) ? 0.0 : (TravelLoad[side] - TravelLoad[1 - side]));
			return shotPace41 * (UnitMovement ? 1.055 : 1.0) * StyleVolume[Systems[side], Systems[1 - side]] * Math.Exp(0.004 * Limit(n, -20.0, 20.0));
		}

		internal static double BankPoint(double x, double y, double targetX, double targetY, int wall)
		{
			double num = Math.Abs(y - (double)wall);
			double num2 = Math.Abs(targetY - (double)wall);
			return x + (targetX - x) * num / Math.Max(0.001, num + num2);
		}

		private static double SegmentRisk(double x, double y, double endX, double endY, double elapsed, double speed, MatchPlayer d)
		{
			double num = endX - x;
			double num2 = endY - y;
			double num3 = Length(num, num2);
			double num4 = Limit(((d.X - x) * num + (d.Y - y) * num2) / Math.Max(0.01, num3 * num3), 0.04, 0.99);
			double num5 = elapsed + num4 * num3 / speed;
			double num6 = Length(d.X + 0.35 * d.Vx * num5 - x - num4 * num, d.Y + 0.35 * d.Vy * num5 - y - num4 * num2);
			return Limit((1.0 + 0.018 * (d.LaneReading - 75.0)) / (1.0 + Math.Exp(Limit((num6 - 0.9 - d.ReachBonus - num5 * (1.1 + 0.024 * d.Skating)) / 1.3, -20.0, 20.0))), 0.0, 1.35);
		}

		private static void ConsiderBank(MatchPlayer p, MatchPlayer target, double x, double y, MatchPlayer[] opponents, int strength, ref double chance, ref double risk, ref MatchPlayer cut, out int wallCode)
		{
			wallCode = 0;
			int num = ((!(p.Y + y < 28.0)) ? 28 : 0);
			double num2 = BankPoint(p.X, p.Y, x, y, num);
			double num3 = Length(p.X - num2, p.Y - (double)num);
			double num4 = Length(x - num2, y - (double)num);
			if (risk < 0.27 || num3 + num4 > 38.0 || Math.Min(num3, num4) < 1.5)
			{
				return;
			}
			double num5 = 13.0 + 0.07 * (double)p.PassSkill;
			double num6 = -1.0;
			MatchPlayer matchPlayer = null;
			foreach (MatchPlayer matchPlayer2 in opponents)
			{
				double num7 = Math.Max(SegmentRisk(p.X, p.Y, num2, num, 0.0, num5, matchPlayer2), SegmentRisk(num2, num, x, y, num3 / num5, 0.78 * num5, matchPlayer2));
				if (num7 > num6)
				{
					num6 = num7;
					matchPlayer = matchPlayer2;
				}
			}
			double num8 = DeliveryChance(p, target, num3 + num4, num6, strength) - 0.055 + 0.001 * (double)(p.PassSkill - 78);
			if (!(num8 <= chance + 0.015))
			{
				chance = num8;
				risk = num6;
				cut = matchPlayer;
				wallCode = ((num == 0) ? 1 : 2);
			}
		}

		private void FaceoffAt(double x, double y)
		{
			Drop(x, y);
			DrawPending = true;
			ReboundSide = -1;
		}

		private void ResolveDraw(Random rng, MatchPlayer[][] units)
		{
			if (Running321) { LegalDraw321(rng, units); return; }
			MatchPlayer[] array = units.Select((MatchPlayer[] group) => (from p in @group
				orderby p.Defender ? 1 : 0, Length(p.X - PuckX, p.Y - PuckY)
				select p).First()).ToArray();
			Func<MatchPlayer, double> func = (MatchPlayer p) => (0.45 * p.PuckControl + 0.3 * p.Strength + 0.25 * (double)p.PassSkill) * ((p.FaceoffRating > 0) ? 0.45 : 1.0) + 0.55 * (double)p.FaceoffRating;
			double num = 1.0 / (1.0 + Math.Exp((func(array[1]) - func(array[0])) / 23.0));
			MatchPlayer matchPlayer = array[(!(rng.NextDouble() < num)) ? 1u : 0u];
			array[0].DrawsTried++;
			array[1].DrawsTried++;
			matchPlayer.DrawsWon++;
			matchPlayer.X = PuckX;
			matchPlayer.Y = PuckY;
			matchPlayer.Vx = (matchPlayer.Vy = 0.0);
			Hold(matchPlayer);
			DrawPending = false;
		}

		internal string[] ActionSummary()
		{
			if (!DetailedActions)
			{
				return new string[1] { "Индивидуальные действия в этом матче не записывались." };
			}
			List<string> list = new List<string>();
			int side;
			for (side = 0; side < 2; side++)
			{
				list.Add(Hockey.Clubs[TeamAt(side)]);
				foreach (MatchPlayer p in from matchPlayer in Squad
					where matchPlayer.Side == side && matchPlayer.Played
					orderby matchPlayer.IceSeconds descending
					select matchPlayer)
				{
					if (p.Goalie)
					{
						list.Add(p.Name + " · сейвы " + p.Saves + " · фиксации " + ShotLog.Count((LocatedShot s) => s.Frozen && s.Keeper == p.Id) + " · первые пасы " + p.PassesMade + "/" + p.PassesTried + (p.Takeaways>0 ? " · сорвано передач " + p.Takeaways : ""));
						continue;
					}
					list.Add(p.Name + " · пасы " + p.PassesMade + "/" + p.PassesTried + ((p.BankTried > 0) ? (" · через борт " + p.BankMade + "/" + p.BankTried) : "") + " · перехваты " + p.Takeaways + " · подборы " + p.Recoveries + (p.ShotBlocks322>0 ? " · блоки " + p.ShotBlocks322 : "") + " · силовые " + p.BodyChecks + " · штраф " + p.Minutes + " мин" + ((p.DrawsTried > 0) ? (" · вбрасывания " + p.DrawsWon + "/" + p.DrawsTried) : ""));
				}
				list.Add("");
			}
			return list.ToArray();
		}

		internal static double FreezeChance(MatchPlayer goalie, double distance)
		{
			return Limit(0.39 + 0.009 * (goalie.PuckControl - 78.0) + 0.003 * (goalie.Positioning - 78.0) + 0.007 * (distance - 11.0), 0.12, 0.78);
		}

		internal static double LateralBonus(double startY, double finishY, MatchPlayer goalie)
		{
			if ((startY - 14.0) * (finishY - 14.0) >= 0.0)
			{
				return 0.0;
			}
			return Limit((Math.Abs(startY - finishY) - 3.0) / 16.0, 0.0, 1.0) * Limit(0.35 - 0.008 * (goalie.Skating - 78.0), 0.12, 0.5);
		}

		private void ResolveSave(Random rng, int side, MatchPlayer goalie, int time)
		{
			LocatedShot locatedShot = ShotLog[ShotLog.Count - 1];
			var ice=IceFor322(1-side);
			double distance = ice.Distance(ice.At(0,0), new Spot322(locatedShot.X,locatedShot.Y));
			double freeze = FreezeChance(goalie, distance);
			if (Experiment32) freeze = Episodes32.Freeze(goalie, freeze);
			if (goalie.IceRole42?.Key=="safe") freeze=EpisodeSkills32.Odds(freeze,.36);
			if (rng.NextDouble() < freeze)
			{
				locatedShot.Frozen = true;
				if (Running321) Stop321(time, "фиксация вратарём", End321(1-side), 1-side, goalie.Id);
				else FaceoffAt(Forward(side, 50.0), (locatedShot.Y < 14.0) ? 7 : 21);
				return;
			}
			double deflect = Limit(0.48 + 0.012 * (goalie.PuckControl - 78.0), 0.18, 0.85);
			if (Experiment32) deflect = Episodes32.Deflect(goalie, deflect);
			bool flag = rng.NextDouble() < deflect;
			Drop(Forward(side, flag ? (47.0 + 6.0 * rng.NextDouble()) : (52.0 + 4.0 * rng.NextDouble())), flag ? ((double)((rng.Next(2) == 0) ? 3 : 25)) : (11.0 + 6.0 * rng.NextDouble()));
			ReboundSide = Active322 && flag ? -1 : side;
			ReboundUntil = time + 10;
			if (Active322) locatedShot.Safe322=flag;
		}

		public string Outcome()
		{
			if (Forfeit)
			{
				return "Технический результат";
			}
			if (Regulation == null)
			{
				return "Архивный матч";
			}
			if (!Shootout)
			{
				if (OvertimeSeconds <= 0)
				{
					return "Победа в основное время";
				}
				return "Победа в овертайме";
			}
			return "Победа по буллитам";
		}

		private void DecideResult(MatchPlayer[][] skaters, MatchPlayer[] keepers, int seconds)
		{
			bool flag = Regulation == null;
			if (flag)
			{
				Regulation = (int[])Score.Clone();
			}
			if (Score[0] == Score[1])
			{
				bool flag2 = Stage >= 2;
				if (flag)
				{
					Events.Add(flag2 ? "Овертайм плей-офф · по 20 минут до первой шайбы" : "Овертайм · до первой шайбы, максимум 5 минут");
					Possession(-1);
				}
				int num = 3600 + OvertimeSeconds;
				for (int t = num; flag2 || t < 3900; t += 5)
				{
					if (Score[0] != Score[1])
					{
						break;
					}
					if (t - num >= seconds)
					{
						Period = 2;
						return;
					}
					ChangeInjured88(t,keepers);
					if (flag2 && t > 3600 && (t - 3600) % 1200 == 0)
					{
						Horn321(t);
						Events.Add("Овертайм " + (1 + (t - 3600) / 1200) + " · до первой шайбы");
					}
					Random random = Interval(t);
					// Time is charged only after the restart is legal.
					if (t >= PenaltyEnd)
					{
						InBox = null;
					}
					int num2 = ((InBox == null) ? (-1) : ((!skaters[0].Any((MatchPlayer p) => p.Id == InBox)) ? 1 : 0));
					PenaltyVisit[][] serving = null;
					if (UnitMovement)
					{
						if (Running321 && t==3600 && !flag2) OffsetOT321(t);
						serving = new PenaltyVisit[2][]
						{
							Serving(0, t),
							Serving(1, t)
						};
						Begin321(t, serving);
						PrepareDraw321(t, random, serving, skaters);
						if (!DrawPending && random.NextDouble() < 0.014)
						{
							int side = random.Next(2);
							PenaltyVisit[] held = serving[side];
							if (held.Length <= 2 && held.Length < skaters[side].Length - 1)
							{
								MatchPlayer[] array = skaters[side].Where((MatchPlayer p) => !p.Dismissed && p.FightUntil <= t && !held.Any((PenaltyVisit v) => v.Player == p.Id)).ToArray();
								if (t > 3600 && HomeIceIds != null && AwayIceIds != null)
								{
									string[] previous = ((side == 0) ? HomeIceIds : AwayIceIds);
									MatchPlayer[] array2 = array.Where((MatchPlayer p) => previous.Contains(p.Id)).ToArray();
									if (array2.Length > 0)
									{
										array = array2;
									}
								}
								string[] rivalIds = ((side == 0) ? AwayIceIds : HomeIceIds);
								MatchPlayer[] opponents = skaters[1 - side].Where((MatchPlayer p) => !p.Dismissed && p.FightUntil <= t && !serving[1 - side].Any((PenaltyVisit v) => v.Player == p.Id) && rivalIds != null && rivalIds.Contains(p.Id)).ToArray();
								if (t > 3600)
								{
									Contact321(t, random, array, side, opponents);
									serving[1-side] = Serving(1-side, t);
								}
								serving[side] = Serving(side, t);
							}
						}
						num2 = ((serving[0].Length == serving[1].Length) ? (-1) : ((serving[0].Length <= serving[1].Length) ? 1 : 0));
					}
					if (Score[0]!=Score[1]) break;
					OvertimeSeconds += 5;
					if (Running321) StrengthOT321(t,serving[0].Length,serving[1].Length,DrawPending);
					MatchPlayer[][] array3 = new MatchPlayer[2][];
					int side2;
					for (side2 = 0; side2 < 2; side2++)
					{
						MatchPlayer[] array4 = skaters[side2].Where((MatchPlayer p) => !p.Dismissed && p.FightUntil <= t && ((serving != null) ? (!serving[side2].Any((PenaltyVisit v) => v.Player == p.Id)) : (p.Id != InBox))).ToArray();
						int num3 = (t - 3600) / 40;
						int num4 = ((!flag2) ? ((num2 == 1 - side2) ? 4 : 3) : ((num2 == side2) ? 4 : 5));
						MatchPlayer[] players = array4.Where((MatchPlayer p) => !p.Defender).ToArray();
						MatchPlayer[] players2 = array4.Where((MatchPlayer p) => p.Defender).ToArray();
						if (serving != null)
						{
							num4 = Running321 ? (side2==0?rules.HomeOT:rules.AwayOT) : (flag2 ? (5 - serving[side2].Length) : (3 + Math.Max(0, serving[1 - side2].Length - serving[side2].Length)));
						}
						int num5 = ((!flag2 || (UnitMovement && num2 == 1 - side2 && Systems[side2] != 2)) ? 1 : 2);
						IEnumerable<MatchPlayer> first = Rotate(players, num3 * (num4 - num5)).Take(num4 - num5).Concat(Rotate(players2, num3).Take(num5));
						array3[side2] = first.Concat(array4).Distinct().Take(num4)
							.ToArray();
						array3[side2] = SpecialIce418(side2,t,num2,array3[side2],array4,serving?[side2]);
						array3[side2] = Preserve321(side2, array3[side2], array4, t);
						Extra321(side2, t, array3, array4, keepers[side2]);
						foreach (MatchPlayer item in array3[side2].Concat(EmptyNet[side2] ? new MatchPlayer[0] : new MatchPlayer[1] { keepers[side2] }))
						{
							item.Played = true;
							item.IceSeconds += 5;
							if (num2 == side2)
							{
								item.KillSeconds += 5;
							}
							if (num2 == 1 - side2)
							{
								item.PowerSeconds += 5;
							}
						}
						if (num2 == 1 - side2)
						{
							PowerSeconds[side2] += 5;
						}
					}
					if (Episodes32 != null) PrepareUnits32(array3, keepers, num2);
					TrackShift41(array3, t, num2, serving);
					UpdateUnits(array3, keepers);
					if (Spatial)
					{
						Arrange(array3, keepers, t, random, num2);
					}
					int num6 = (Spatial ? Play321(random, array3, num2, t) : MovePuck(random, array3, num2));
					if (num6 < 0 || random.NextDouble() >= 0.15 * ((num2 == 1 - num6) ? 1.5 * PpVolume41 : 1.0) * (Spatial ? ShotWindow42(num6,array3[num6]) : 1.0))
					{
						FinishTick321(t+5, keepers, array3);
						continue;
					}
					MatchPlayer matchPlayer = array3[num6].FirstOrDefault((MatchPlayer p) => p.Id == Carrier);
					if (matchPlayer == null)
					{
						FinishTick321(t+5, keepers, array3);
						continue;
					}
					if (Block322(random,num6,array3[1-num6]))
					{
						FinishTick321(t+5,keepers,array3);
						continue;
					}
					matchPlayer.Shots++;
					MatchPlayer matchPlayer2 = keepers[1 - num6];
					string location;
					if (ResolveShot(random, t + 5, num6, matchPlayer, matchPlayer2, Math.Min(0.6, Rates[num6] / 20.0 * ((num2 == 1 - num6) ? PpFinish41 : 1.0)), out location, array3[1 - num6], array3[num6]))
					{
						if (!Confirm321(random,t+5,matchPlayer))
						{
							FinishTick321(t+5,keepers,array3);
							continue;
						}
						if (rules!=null && rules.Pending!=null) Settle321(t+5,true);
						UnitShot41(num6, true);
						matchPlayer.Goals++;
						Goal5(num6,array3,num2==1-num6);
						matchPlayer2.Against++;
						Score[num6]++;
						string text = CreditPasses(Spatial ? skaters[num6] : array3[num6], matchPlayer);
						if (num2 == 1 - num6)
						{
							matchPlayer.PPG41++;
							PowerGoals[num6]++;
							ReleasePenalty(t + 5, 1 - num6);
						}
						if (num2 == num6)
						{
							matchPlayer.SHG41++;
							ShortGoals[num6]++;
						}
						Event(t + 5, Club(num6) + " · решающая шайба · " + matchPlayer.Name + ((text.Length > 0) ? (" (" + text + ")") : "") + location);
						if (Spatial)
						{
							AfterSpatialShot(random, num6, true, matchPlayer2, t + 5);
						}
					}
					else
					{
						UnitShot41(num6, false);
						matchPlayer2.Saves++;
						if (Spatial)
						{
							AfterSpatialShot(random, num6, false, matchPlayer2, t + 5);
						}
						else
						{
							Possession(-1);
						}
					}
					FinishTick321(t+5, keepers, array3);
				}
				if (Score[0] == Score[1])
				{
					if (!Shootout) Horn321(3900);
					if (rules==null) rules=new State321();
					while (!ResolveShootout())
					{
						if (seconds!=int.MaxValue) { Period=2; return; }
					}
				}
			}
			int num7 = ((Score[0] <= Score[1]) ? 1 : 0);
			MatchPoints = new int[2];
			MatchPoints[num7] = 2;
			MatchPoints[1 - num7] = ((OvertimeSeconds > 0) ? 1 : 0);
			Events.Add(Outcome() + " · " + Club(num7) + " · итог " + Score[0] + ":" + Score[1] + ((Stage >= 2) ? ". Матч плей-офф." : (". Очки по правилам регулярного чемпионата " + MatchPoints[0] + ":" + MatchPoints[1] + ((Stage == 0) ? " (контрольный матч)." : "."))));
		}

		private static MatchPlayer[] Rotate(MatchPlayer[] players, int offset)
		{
			if (players.Length == 0)
			{
				return players;
			}
			int count = offset % players.Length;
			return players.Skip(count).Concat(players.Take(count)).ToArray();
		}

		internal static bool GoalEvent(string line)
		{
			if (!Regex.IsMatch(line, "^\\d+:\\d+\\s+\\d+:\\d+\\s"))
			{
				return line.Contains("· решающая шайба ·");
			}
			return true;
		}

		internal IEnumerable<string> Moments()
		{
			List<string> source = Events.Where((string e) => GoalEvent(e) || e.StartsWith("Решающий буллит")).ToList();
			Dictionary<string, string> names = Squad.ToDictionary((MatchPlayer x) => x.Id, (MatchPlayer x) => x.Name);
			IEnumerable<string> second = from s in ShotLog
				where !s.Goal && s.Chance >= 0.2
				select MatchPlayer.Clock(s.Second) + "   Опасный бросок · " + names[s.Shooter] + " · " + Zones[s.Zone] + " · шанс " + s.Chance.ToString("P0") + " · сейв " + names[s.Keeper];
			return source.Where((string e) => !e.StartsWith("Решающий буллит")).Concat(second).OrderBy(delegate(string e)
			{
				int num = e.IndexOf(':');
				return int.Parse(e.Substring(0, num)) * 60 + int.Parse(e.Substring(num + 1, 2));
			})
				.Concat(source.Where((string e) => e.StartsWith("Решающий буллит")))
				.DefaultIfEmpty("Голы и опасные броски пока не зафиксированы.");
		}

		internal PenaltyVisit[] Serving(int side, int time)
		{
			return (from v in BoxVisits
				where !v.Coincidental && v.Side == side && v.Start <= time && time < v.Released
				orderby v.Released
				select v).ToArray();
		}

		internal static double PenaltyWeight(MatchPlayer p)
		{
			return Math.Max(6.0, (double)p.FoulRisk + 0.09 * p.Wear + 0.002 * (double)p.IceSeconds);
		}

		internal void CheckContact(int time, Random rng, MatchPlayer[] eligible, int side, MatchPlayer[] opponents)
		{
			if (eligible.Length <= 1 || opponents.Length == 0 || time == 0)
			{
				return;
			}
			double num = ((time >= 3300 && Math.Abs(Score[0] - Score[1]) <= 1) ? 1.12 : 1.0);
			num *= RefereeFactor41(Stage);
			if (rng.NextDouble() >= eligible.Average((MatchPlayer x) => PenaltyWeight(x)) * num * Restraint(side, time, eligible, opponents) / 126.0)
			{
				return;
			}
			MatchPlayer p = Pick(rng, eligible, (MatchPlayer s) => (int)(PenaltyWeight(s) * ((s.Defender && Owner != side) ? 1.12 : 1.0) * ((Length(PuckX - s.X, PuckY - s.Y) < 4.0) ? 1.17 : 1.0)));
			MatchPlayer matchPlayer = (from q in opponents
				orderby Length(q.X - p.X, q.Y - p.Y), q.Order
				select q).First();
			bool flag = Owner == 1 - side;
			bool flag2 = p.Y < 4.0 || p.Y > 24.0;
			bool flag3 = Forward(side, p.X) > 52.0;
			int num2 = (p.Temper + 20) / 10 + ((time > 3000) ? 4 : 0);
			int[] array = new int[32]
			{
				0, 0, 0, 0, 11, 0, 9, 0, 0, 0,
				1, 2, 2, 4, 3, 0, 1, 2, 0, 1,
				1, 0, 1, 1, 1, 1, 1, 2, 0, 0,
				1, 1
			};
			array[0] = (flag ? 30 : 14);
			array[1] = (flag ? 22 : 7);
			array[2] = (flag2 ? 22 : 12);
			array[3] = ((Owner == side) ? 16 : 10);
			array[5] = num2;
			array[7] = (flag3 ? 11 : 5);
			array[8] = ((Forward(side, PuckX) < 20.0) ? 8 : 0);
			array[9] = (flag2 ? 7 : 0);
			array[15] = (flag2 ? 1 : 0);
			array[18] = (flag3 ? 6 : 0);
			array[21] = ((p.Temper >= 60) ? 5 : ((p.FoulRisk < 55) ? 1 : 2));
			array[28] = ((Owner == -1) ? 2 : 0);
			array[29] = ((Forward(side, PuckX) < 7.0) ? 1 : 0);
			int[] array2 = array;
			if (rng.NextDouble() > 0.13)
			{
				for (int num3 = 19; num3 < array2.Length; num3++)
				{
					array2[num3] = 0;
				}
			}
			for (int num4 = 0; num4 < array2.Length; num4++)
			{
				array2[num4] *= 10;
			}
			double num5 = Math.Max(0.14, Math.Pow((double)p.Roughness / 34.0, 1.55));
			int[] array3 = new int[15]
			{
				5, 7, 9, 10, 11, 12, 15, 16, 19, 20,
				22, 26, 27, 30, 31
			};
			foreach (int num7 in array3)
			{
				array2[num7] = (int)Math.Round((double)array2[num7] * num5);
			}
			array2[21] = (int)Math.Round(((double)p.Temper + (double)matchPlayer.Temper * 0.4) * 0.7);
			int num8 = rng.Next(array2.Sum());
			int num9 = 0;
			while ((num8 -= array2[num9]) >= 0)
			{
				num9++;
			}
			if ((num9 != 21 && (num9 != 5 || p.Temper < 65)) || !Fight(time, rng, p, matchPlayer))
			{
				int num10 = ((num9 == 15 || num9 == 16 || num9 == 19 || num9 == 20 || num9 == 22 || num9 == 26 || num9 >= 30 || ((num9 == 5 || num9 == 9 || num9 == 11 || num9 == 12) && rng.NextDouble() < 0.14 + (double)p.Roughness * 0.005)) ? 5 : ((num9 == 6 && rng.Next(4) == 0) ? 4 : 2));
				if (Running321 && flag && num10==2 && num9<=2 && !EmptyNet[side] && Carrier!=null &&
					Forward(1-side,PuckX)>42 && Math.Abs(PuckY-14)<9 &&
					!eligible.Any(d=>d.Id!=p.Id && Forward(1-side,d.X)>Forward(1-side,PuckX)+.5) &&
					rng.NextDouble()<Rules321.BreakawayFoul && Breakaway321(time,1-side,p.Id,rng)) return;
				if (Running321 && rules!=null && num10==2 && !matchPlayer.Dismissed)
				{
					var minor = new PenaltyVisit { Player=p.Id, Side=side, Opponent=matchPlayer.Id, Reason=Fouls[num9] };
					if ((num9==5 || num9==17) && rng.Next(3)==0)
					{
						Coincide321(time,minor,new PenaltyVisit {Player=matchPlayer.Id,Side=1-side,Opponent=p.Id,Reason=Fouls[num9]});
						return;
					}
					if (flag && num9!=8 && !EmptyNet[1-side] && Carrier!=null)
					{
						Signal321(minor,time);
						return;
					}
					if (Serving(side,time).Length>=2)
					{
						Assess321(minor,time);
						return;
					}
				}
				if (Running321 && Serving(side,time).Length>=2)
				{
					Assess321(new PenaltyVisit { Player=p.Id, Side=side, Minutes=num10, Opponent=matchPlayer.Id, Reason=Fouls[num9] },time);
					return;
				}
				int num11 = ((num10 == 5 && (num9 == 15 || num9 == 16 || rng.NextDouble() < 0.06 + (double)p.Roughness * 0.001) && Squad.Count((MatchPlayer x) => x.Side == side && !x.Goalie && !x.Dismissed) > 6) ? 20 : 0);
				if (num11 > 0)
				{
					p.Dismissed = true;
				}
				InBox = p.Id;
				PenaltyEnd = time + 60 * num10;
				int num12;
				switch (num9)
				{
				case 5:
				case 17:
					num12 = ((rng.NextDouble() < (double)(p.Temper + matchPlayer.Temper) / 190.0) ? 1 : 0);
					break;
				default:
					num12 = 0;
					break;
				case 21:
					num12 = 1;
					break;
				}
				bool flag4 = (byte)num12 != 0;
				bool flag5 = num9 != 1 && num9 != 2 && num9 != 8 && num9 != 13 && num9 != 14 && num9 != 17 && num9 != 18 && num9 != 23 && num9 != 24 && num9 != 25 && num9 != 28 && num9 != 29;
				int impact = (flag5 ? ((num10 == 5) ? 3 : ((num10 != 4 && num9 != 9 && num9 != 10 && num9 != 11 && num9 != 12 && num9 != 27) ? 1 : 2)) : 0);
				BoxVisits.Add(new PenaltyVisit
				{
					Player = p.Id,
					Side = side,
					Start = time,
					Released = PenaltyEnd,
					Minutes = num10,
					Misconduct = num11,
					Reason = Fouls[num9],
					Opponent = ((flag5 || flag4) ? matchPlayer.Id : null),
					Impact = impact,
					Confrontation = flag4
				});
				Penalties[side]++;
				p.Minutes += num10 + num11;
				Possession(-1);
				Event(time, Club(side) + " · удаление " + ((num11 > 0) ? "5+20 мин, до конца матча" : ((num10 == 4) ? "2+2 мин" : (num10 + " мин"))) + " · " + p.Name + " · " + Fouls[num9] + ((flag5 || flag4) ? (" · соперник " + matchPlayer.Name) : ""));
				if (flag4)
				{
					Event(time, "Стычка · " + p.Name + " и " + matchPlayer.Name + " · судьи развели игроков");
				}
			}
		}

		private static string Occupant(PenaltyVisit[] visits, int i)
		{
			if (i >= visits.Length)
			{
				return null;
			}
			return visits[i].Player;
		}

		internal void ReleasePenalty(int second, int side)
		{
			if (UnitMovement)
			{
				PenaltyVisit[] source = Serving(side, second - 1);
				PenaltyVisit penaltyVisit = (from v in source
					where v.Minutes != 5
					orderby v.NextEnd
					select v).FirstOrDefault();
				if (penaltyVisit == null && source.Length != 0) source[0].Seen41 = 0;
				if (penaltyVisit != null)
				{
					penaltyVisit.Released = ((penaltyVisit.NextEnd < penaltyVisit.Released && second <= penaltyVisit.NextEnd) ? (second + 120) : second);
					if (rules!=null) Reschedule321(second, side);
				}
				InBox = null;
			}
			else
			{
				PenaltyVisit penaltyVisit2 = BoxVisits.LastOrDefault();
				if (penaltyVisit2 != null && penaltyVisit2.Player == InBox)
				{
					penaltyVisit2.Released = second;
				}
				InBox = null;
			}
		}

		internal PenaltyVisit BoxAt(int side, int second)
		{
			PenaltyVisit penaltyVisit = BoxVisits.LastOrDefault((PenaltyVisit x) => !x.Coincidental && x.Side == side && x.Start < second && second < x.Released);
			if (penaltyVisit == null && second == ClockSeconds && second < PenaltyEnd && Squad.Any((MatchPlayer p) => p.Side == side && p.Id == InBox))
			{
				PenaltyVisit penaltyVisit2 = new PenaltyVisit();
				penaltyVisit2.Side = side;
				penaltyVisit2.Player = InBox;
				penaltyVisit2.Start = PenaltyEnd - 120;
				penaltyVisit2.Released = PenaltyEnd;
				penaltyVisit = penaltyVisit2;
			}
			return penaltyVisit;
		}

		public int TeamAt(int side)
		{
			if (side != 0)
			{
				return Visitors;
			}
			return Home;
		}

		public static MatchPlayer Pick(Random random, MatchPlayer[] group, Func<MatchPlayer, int> weight)
		{
			int num = group.Sum(weight);
			if (num <= 0)
			{
				return null;
			}
			int num2 = random.Next(num);
			foreach (MatchPlayer matchPlayer in group)
			{
				num2 -= weight(matchPlayer);
				if (num2 < 0)
				{
					return matchPlayer;
				}
			}
			return null;
		}

		private void Event(int second, string description)
		{
			Events.Add(string.Format("{0:00}:{1:00}   {2}", second / 60, second % 60, description));
		}

		private string Club(int side)
		{
			return Hockey.Clubs[TeamAt(side)];
		}

		public bool NextPeriod()
		{
			return Step(1200);
		}

		internal bool Step(int seconds, bool watchOvertime = false)
		{
			if (Period >= 3 || seconds < 5)
			{
				return false;
			}
			if (Live418!=null && Episodes32==null) new EpisodeModel32(this);
			PreparePace41();
			watchOvertime = watchOvertime && LiveModel;
			Random random = new Random(Seed + 104729 * Period);
			MatchPlayer[][] array = new MatchPlayer[2][]
			{
				Squad.Where((MatchPlayer p) => p.Side == 0 && !p.Goalie).ToArray(),
				Squad.Where((MatchPlayer p) => p.Side == 1 && !p.Goalie).ToArray()
			};
			MatchPlayer[][] array2 = new MatchPlayer[2][]
			{
				Squad.Where((MatchPlayer p) => p.Side == 0 && p.Goalie).ToArray(),
				Squad.Where((MatchPlayer p) => p.Side == 1 && p.Goalie).ToArray()
			};
			MatchPlayer[] array3 = array2.Select((MatchPlayer[] g) => g.Last((MatchPlayer p) => p.Played && !Out88(p.Id))).ToArray();
			if (PlayingOvertime)
			{
				Period = 3;
				DecideResult(array, array3, watchOvertime ? seconds : int.MaxValue);
				return true;
			}
			ShiftRotation[] array4 = ((BenchVersion == 0) ? null : new ShiftRotation[2]
			{
				new ShiftRotation(array[0], LiveModel ? BenchProfile[0] : Home, Systems[0], BenchSkill[0], Flexibility[0]),
				new ShiftRotation(array[1], LiveModel ? BenchProfile[1] : Visitors, Systems[1], BenchSkill[1], Flexibility[1])
			});
			MatchPlayer[][] array5 = new MatchPlayer[2][];
			int num = Period * 1200;
			int num2 = (LiveModel ? Elapsed : num);
			int num3 = (LiveModel ? Math.Min(num + 1200, num2 + 5 * (seconds / 5)) : (num + 1200));
			if (num2 == num)
			{
				PeriodStart = (int[])Score.Clone();
				Events.Add("Период " + (Period + 1));
				if (LiveModel)
				{
					Possession(-1);
				}
			}
			for (int num4 = num2; num4 < num3; num4 += 5)
			{
				if (LiveModel)
				{
					random = Interval(num4);
				}
				ChangeInjured88(num4,array3);
				if (num4 >= PenaltyEnd)
				{
					InBox = null;
				}
				PenaltyVisit[][] array6 = null;
				if (UnitMovement)
				{
					array6 = new PenaltyVisit[2][]
					{
						Serving(0, num4),
						Serving(1, num4)
					};
					Begin321(num4, array6);
					PrepareDraw321(num4, random, array6, array);
					if (!DrawPending && random.NextDouble() < 0.022)
					{
						int num5 = random.Next(2);
						PenaltyVisit[] array7 = array6[num5];
						if (array7.Length <= 2 && array7.Length < array[num5].Length - 1)
						{
							MatchPlayer[] eligible = array4[num5].OnIce(num4, Score[num5] - Score[1 - num5], Math.Sign(array6[1 - num5].Length - array7.Length), Occupant(array7, 0), Occupant(array7, 1), array7.Length, Systems[num5] != 2);
							int num6 = 1 - num5;
							PenaltyVisit[] array8 = array6[num6];
							MatchPlayer[] opponents = array4[num6].OnIce(num4, Score[num6] - Score[num5], Math.Sign(array7.Length - array8.Length), Occupant(array8, 0), Occupant(array8, 1), array8.Length, Systems[num6] != 2);
							if (Units418!=null && array7.Length!=array8.Length)
							{
								int shortSide=array7.Length>array8.Length?num5:num6;
								eligible=SpecialIce418(num5,num4,shortSide,eligible,array[num5],array7);
								opponents=SpecialIce418(num6,num4,shortSide,opponents,array[num6],array8);
							}
							Contact321(num4, random, eligible, num5, opponents);
							array6[num6] = Serving(num6, num4);
							array6[num5] = Serving(num5, num4);
						}
					}
				}
				else if (InBox == null && random.NextDouble() < 0.011)
				{
					int num7 = random.Next(2);
					MatchPlayer[] array9 = ((array4 == null) ? array[num7] : array4[num7].OnIce(num4, Score[num7] - Score[1 - num7], 0, null));
					MatchPlayer matchPlayer = Pick(random, array9, (MatchPlayer p) => Math.Max(10, 110 - p.Discipline));
					InBox = matchPlayer.Id;
					PenaltyEnd = num4 + 120;
					BoxVisits.Add(new PenaltyVisit
					{
						Player = matchPlayer.Id,
						Side = num7,
						Start = num4,
						Released = num4 + 120
					});
					Penalties[num7]++;
					matchPlayer.Minutes += 2;
					if (LiveModel)
					{
						Possession(-1);
					}
					Event(num4, Club(num7) + " · удаление на 2 минуты · " + matchPlayer.Name);
				}
				int num8 = ((InBox == null) ? (-1) : ((!array[0].Any((MatchPlayer p) => p.Id == InBox)) ? 1 : 0));
				if (array6 != null)
				{
					num8 = ((array6[0].Length == array6[1].Length) ? (-1) : ((array6[0].Length <= array6[1].Length) ? 1 : 0));
				}
				if (array4 != null)
				{
					for (int num9 = 0; num9 < 2; num9++)
					{
						int num10 = ((num8 >= 0) ? ((num8 != num9) ? 1 : (-1)) : 0);
						array5[num9] = ((array6 == null) ? array4[num9].OnIce(num4, Score[num9] - Score[1 - num9], num10, InBox) : array4[num9].OnIce(num4, Score[num9] - Score[1 - num9], num10, Occupant(array6[num9], 0), Occupant(array6[num9], 1), array6[num9].Length, Systems[num9] != 2));
						array5[num9] = SpecialIce418(num9,num4,num8,array5[num9],array[num9],array6?[num9]);
						array5[num9] = Preserve321(num9, array5[num9], array[num9], num4);
						if (num10 > 0)
						{
							PowerSeconds[num9] += 5;
						}
						if (Spatial && num4 >= 3300 && BenchSkill[num9] > 0 && (rules==null || rules.Pending==null))
						{
							ExtraAttacker(num9, num4, num10, array5, array[num9], array3[num9]);
						}
						Extra321(num9, num4, array5, array[num9], array3[num9]);
						if (!EmptyNet[num9])
						{
							array3[num9].IceSeconds += 5;
							if (num10 > 0)
							{
								array3[num9].PowerSeconds += 5;
							}
							if (num10 < 0)
							{
								array3[num9].KillSeconds += 5;
							}
						}
						MatchPlayer[] array10 = array5[num9];
						foreach (MatchPlayer matchPlayer2 in array10)
						{
							matchPlayer2.Played = true;
							matchPlayer2.IceSeconds += 5;
							if (num10 > 0)
							{
								matchPlayer2.PowerSeconds += 5;
							}
							if (num10 < 0)
							{
								matchPlayer2.KillSeconds += 5;
							}
						}
					}
				}
				if (Episodes32 != null) PrepareUnits32(array5, array3, num8);
				TrackShift41(array5, num4, num8, array6);
				int num12 = -1;
				if (LiveModel)
				{
					if (Spatial)
					{
						Arrange(array5, array3, num4, random, num8);
					}
					num12 = (Spatial ? Play321(random, array5, num8, num4) : MovePuck(random, array5, num8));
					UpdateUnits(array5, array3);
					if (array5[0].Length == 5 && array5[1].Length == 5)
					{
						MatchPlayer[][] array11 = array5;
						foreach (MatchPlayer[] array12 in array11)
						{
							MatchPlayer[] array13 = array12;
							foreach (MatchPlayer matchPlayer3 in array13)
							{
								matchPlayer3.EvenSeconds += 5;
							}
						}
					}
				}
				for (int num14 = 0; num14 < 2; num14++)
				{
					if (LiveModel && num12 != num14)
					{
						continue;
					}
					int num15 = 1 - num14;
					bool flag = ((array4 != null) ? (num8 == num14) : (InBox != null && array[num14].Any((MatchPlayer p) => p.Id == InBox)));
					bool flag2 = ((array4 != null) ? (num8 == num15) : (InBox != null && !flag));
					double num16 = (flag2 ? 1.65 : (flag ? 0.4 : 1.0));
					if (array6 != null && Math.Abs(array6[0].Length - array6[1].Length) == 2)
					{
						num16 *= (flag2 ? 1.35 : 0.75);
					}
					if (EmptyNet[num14])
					{
						num16 *= 1.86;
					}
					if (EmptyNet[num15])
					{
						num16 *= 2.56;
					}
					if (num4 >= 3000 && Score[0] == Score[1])
					{
						num16 *= TiedPace;
					}
					if (array4 != null)
					{
						if (flag2)
						{
							num16 *= SpecialFactor[num14] * PpVolume41;
						}
						double atk=Units418!=null && num8>=0 ? array5[num14].Average(p=>p.AttackSkill) : array4[num14].Attack;
						double def=Units418!=null && num8>=0 ? array5[num15].Average(p=>p.DefenceSkill) : array4[num15].Defence;
						num16 *= Math.Exp((atk - array4[num14].AverageAttack - 0.65 * (def - array4[num15].AverageDefence)) / 60.0);
					}
					if (random.NextDouble() >= (LiveModel ? (Running321 ? Rules321.LiveRate : 0.117) : 0.04) * num16 * (Spatial ? ShotWindow42(num14,array5?[num14]) : 1.0) * (DetailedActions ? VolumeFactor(num14) : 1.0))
					{
						continue;
					}
					MatchPlayer[] array14 = ((array4 == null) ? array[num14].Where((MatchPlayer p) => p.Id != InBox).ToArray() : array5[num14]);
					MatchPlayer shooter = (LiveModel ? array14.FirstOrDefault((MatchPlayer p) => p.Id == Carrier) : Pick(random, array14, (MatchPlayer p) => p.ShotSkill));
					if (shooter == null)
					{
						continue;
					}
					if (Block322(random,num14,array5[num15])) continue;
					shooter.Shots++;
					MatchPlayer matchPlayer4 = array3[num15];
					double num17 = array2[num15][0].KeeperRating - matchPlayer4.KeeperRating;
					double num18 = conversion41 * ((Stage > 0) ? 0.865 : 1.0) * ShotConversion[num14] * Rates[num14] / 28.8 * Math.Exp(0.35 * num17 / 40.0);
					if (array4 != null)
					{
						num18 /= Career.ExpectedSpecialFactor(SpecialFactor[num14]);
					}
					string location;
					if (flag2) num18 *= PpFinish41;
                    if (Stage >= 2 && FiveOnFive41(array5)) num18 *= PlayoffFinish41;
					bool flag3 = ResolveShot(random, Spatial ? (num4 + 5) : num4, num14, shooter, matchPlayer4, num18, out location, array5[num15], array5[num14]);
					if (flag3 && !Confirm321(random, num4+5, shooter)) continue;
					UnitShot41(num14, flag3);
					if (Spatial && TrackLocations && FiveOnFive41(array5))
					{
						TrackEven(array5, ShotLog.Last());
					}
					if (!flag3)
					{
						if (EmptyNet[num15])
						{
							shooter.Shots--;
							Drop(Forward(num14, 57.0), PuckY);
							continue;
						}
						matchPlayer4.Saves++;
						if (Spatial)
						{
							AfterSpatialShot(random, num14, false, matchPlayer4, num4 + 5);
						}
						else if (LiveModel)
						{
							Possession((random.Next(2) == 0) ? (-1) : num15);
						}
						continue;
					}
					Score[num14]++;
					shooter.Goals++;
					if(array4!=null)Goal5(num14,array5,flag2);
					if (EmptyNet[num15])
					{
						EmptyNetGoals[num14]++;
					}
					else
					{
						matchPlayer4.Against++;
					}
					string text = "";
					MatchPlayer[] array15 = array14.Where((MatchPlayer p) => p != shooter).ToArray();
					if (LiveModel)
					{
						text = CreditPasses(Spatial ? array[num14] : array14, shooter);
						if (Spatial)
						{
							AfterSpatialShot(random, num14, true, matchPlayer4, num4 + 5);
						}
						else
						{
							Possession(-1);
						}
					}
					else if (array15.Length > 0 && random.NextDouble() < 0.84)
					{
						MatchPlayer first = Pick(random, array15, (MatchPlayer p) => p.PassSkill);
						first.Assists++;
						text = first.Name;
						array15 = array15.Where((MatchPlayer p) => p != first).ToArray();
						if (array15.Length > 0 && random.NextDouble() < 0.71)
						{
							MatchPlayer matchPlayer5 = Pick(random, array15, (MatchPlayer p) => p.PassSkill);
							matchPlayer5.Assists++;
							text = text + ", " + matchPlayer5.Name;
						}
					}
					if (flag2)
					{
						shooter.PPG41++;
						PowerGoals[num14]++;
						ReleasePenalty(num4 + 5, num15);
					}
					if (flag)
					{
						shooter.SHG41++;
						ShortGoals[num14]++;
					}
					Event(Spatial ? (num4 + 5) : num4, Score[0] + ":" + Score[1] + "   " + Club(num14) + " · " + shooter.Name + ((text == "") ? "" : (" (" + text + ")")) + location + (EmptyNet[num15] ? " · в пустые ворота" : (EmptyNet[num14] ? " · с шестым полевым" : (flag2 ? " · большинство" : (flag ? " · меньшинство" : " · равные составы")))));
					if (!EmptyNet[num15] && matchPlayer4 == array2[num15][0] && array2[num15].Length > 1 && ReplaceStarter(matchPlayer4, array2[num15][1], num4 + 5, Score[num14] - Score[num15]))
					{
						array3[num15] = array2[num15][1];
						array3[num15].Played = true;
						if (Spatial)
						{
							MoveSkater(array3[num15], matchPlayer4.X, matchPlayer4.Y, num4);
						}
						if (LiveModel)
						{
							string[] array16 = ((num15 == 0) ? HomeIce : AwayIce);
							array16[array16.Length - 1] = array3[num15].Name + " (вр.)";
							string[] array17 = ((num15 == 0) ? HomeIceIds : AwayIceIds);
							array17[array17.Length - 1] = array3[num15].Id;
						}
						Event(num4 + 5, Club(num15) + " · замена вратаря · " + matchPlayer4.Name + " → " + array3[num15].Name + " · пропущено " + matchPlayer4.Against + " после " + (matchPlayer4.Saves + matchPlayer4.Against) + " бросков");
					}
				}
				FinishTick321(num4+5, array3, array5);
				for (int num19 = 0; num19 < 2; num19++)
				{
					if (EmptyNet[num19] && (rules==null || rules.ExtraSide!=num19) && (num4 == 3595 || Score[num19] >= Score[1 - num19] || Score[1 - num19] - Score[num19] > 2 || (Owner < 0 && Forward(num19, PuckX) < 35.0)))
					{
						RestoreKeeper(num19, num4 + 5, array3[num19]);
						array5[num19] = array5[num19].Take(5).ToArray();
						UpdateUnits(array5, array3);
					}
				}
			}
			if (LiveModel)
			{
				Elapsed = num3;
			}
			if (num3 < num + 1200)
			{
				return true;
			}
			Horn321(num3);
			Period++;
			Events.Add(string.Format("За период {0}:{1}   ·   после {2} мин {3}:{4}", Score[0] - PeriodStart[0], Score[1] - PeriodStart[1], Period * 20, Score[0], Score[1]));
			if (Period < 3 && LiveModel)
			{
				for (int num20 = 0; num20 < 2; num20++)
				{
					Regroup(num20, num3);
				}
			}
			if (Period == 3)
			{
				DecideResult(array, array3, (!watchOvertime) ? int.MaxValue : 0);
			}
			return true;
		}

		private void Possession(int side)
		{
			if (DetailedActions && side >= 0 && side != ReboundSide)
			{
				ReboundSide = -1;
			}
			Owner = side;
			Carrier = (LastPass = (SecondPass = null));
		}

		private Random Interval(int t)
		{
			uint num = (uint)(Seed + -1640531527 * (1 + t / 5));
			num ^= num >> 16;
			num *= 2246822507u;
			num ^= num >> 13;
			num *= 3266489909u;
			num ^= num >> 16;
			return new Random((int)(num & 0x7FFFFFFF));
		}

		private int MovePuck(Random random, MatchPlayer[][] active, int box)
		{
			if (Owner < 0)
			{
				LooseSeconds += 5;
				double num = 0.5 + ((Systems[0] == 0) ? 0.035 : 0.0) - ((Systems[1] == 0) ? 0.035 : 0.0);
				double num2;
				switch (box)
				{
				default:
					num2 = 0.0;
					break;
				case 1:
					num2 = 0.12;
					break;
				case 0:
					num2 = -0.12;
					break;
				}
				double num3 = num + num2;
				Possession((!(random.NextDouble() < num3)) ? 1 : 0);
				return -1;
			}
			int owner = Owner;
			MatchPlayer[] array = active[owner];
			ControlSeconds[owner] += 5;
			MatchPlayer player = array.FirstOrDefault((MatchPlayer p) => p.Id == Carrier) ?? Pick(random, array, (MatchPlayer p) => p.ShotSkill);
			if (player == null)
			{
				Possession(-1);
				return -1;
			}
			Carrier = player.Id;
			if (random.NextDouble() < ((Systems[owner] == 0) ? 0.8 : 0.68) && array.Length > 1)
			{
				PassAttempts[owner]++;
				double num4 = PassAccuracy(player.PassSkill, UseShotMatchups ? active[1 - owner].Average((MatchPlayer p) => p.LaneReading) : 78.0, box, owner);
				if (random.NextDouble() >= num4)
				{
					Possession((random.Next(3) == 0) ? (-1) : (1 - owner));
					return -1;
				}
				CompletedPasses[owner]++;
				MatchPlayer matchPlayer = Pick(random, array.Where((MatchPlayer p) => p != player).ToArray(), (MatchPlayer p) => p.ShotSkill);
				SecondPass = LastPass;
				LastPass = player.Id;
				Carrier = matchPlayer.Id;
			}
			else if (random.NextDouble() < 0.23)
			{
				Possession(1 - owner);
				return -1;
			}
			return owner;
		}

		private static double PassAccuracy(double passing, double laneReading, int box, int side)
		{
			return Math.Min(0.95, 0.7 + 0.002 * (passing - 50.0) - 0.0018 * (laneReading - 78.0) + ((box == side) ? (-0.08) : ((box >= 0) ? 0.035 : 0.0)));
		}

		internal void BalanceShotOpportunities()
		{
			double num = 0.5 + ((Systems[0] == 0) ? 0.035 : 0.0) - ((Systems[1] == 0) ? 0.035 : 0.0);
			double[] array = new double[2];
			double[] array2 = new double[2];
			double[] array3 = new double[2];
			int side;
			for (side = 0; side < 2; side++)
			{
				MatchPlayer[] source = Squad.Where((MatchPlayer p) => p.Side == side && !p.Goalie).ToArray();
				if (UseShotMatchups)
				{
					FinishingReference[side] = source.Sum((MatchPlayer p) => (double)p.ShotSkill * (0.7 * p.Release + 0.3 * p.PuckControl)) / (double)source.Sum((MatchPlayer p) => p.ShotSkill);
				}
				double passing = source.Average((MatchPlayer p) => p.PassSkill);
				double num2 = ((Systems[side] == 0) ? 0.8 : 0.68);
				double laneReading = (UseShotMatchups ? Squad.Where((MatchPlayer p) => p.Side != side && !p.Goalie).Average((MatchPlayer p) => p.LaneReading) : 78.0);
				double num3 = num2 * (1.0 - PassAccuracy(passing, laneReading, -1, side));
				double num4 = (1.0 - num2) * 0.23;
				array[side] = (1.0 - num3 - num4) * 0.117;
				double num5 = Rates[side] / 28.8;
				array2[side] = num3 / 3.0 + array[side] * (1.0 + num5) / 2.0;
				array3[side] = num4 + num3 * 2.0 / 3.0 + array[side] * (1.0 - num5) / 2.0;
			}
			double num6 = (array3[0] + array2[0] * (1.0 - num)) / (array3[1] + array2[1] * num);
			double num7 = num6 * array[1] / array[0];
			ShotConversion = new double[2]
			{
				(1.0 + num7) / 2.0,
				(1.0 + 1.0 / num7) / 2.0
			};
		}

		private string CreditPasses(MatchPlayer[] skaters, MatchPlayer shooter)
		{
			MatchPlayer[] array = (from id in new string[2] { LastPass, SecondPass }.Where((string id) => id != null && id != shooter.Id).Distinct()
				select skaters.FirstOrDefault((MatchPlayer p) => p.Id == id) ?? (GoaliePlay42 ? Squad.FirstOrDefault(g=>g.Goalie && g.Side==shooter.Side && g.Id==id) : null) into p
				where p != null
				select p).ToArray();
			MatchPlayer[] array2 = array;
			foreach (MatchPlayer matchPlayer in array2)
			{
				matchPlayer.Assists++;
			}
			return string.Join(", ", array.Select((MatchPlayer p) => p.Name));
		}

		public string LiveNumbers()
		{
			if (!LiveModel)
			{
				return "Владение и передачи для этого протокола не записывались.";
			}
			int num = ControlSeconds.Sum();
			string text = ((num == 0) ? "—" : string.Format("{0:F1}% / {1:F1}%", 100.0 * (double)ControlSeconds[0] / (double)num, 100.0 * (double)ControlSeconds[1] / (double)num));
			string[] array = new string[2];
			for (int i = 0; i < 2; i++)
			{
				array[i] = CompletedPasses[i] + " / " + PassAttempts[i] + ((PassAttempts[i] == 0) ? "" : (" (" + (100.0 * (double)CompletedPasses[i] / (double)PassAttempts[i]).ToString("F0") + "%)"));
			}
			return (Rules==null?"":"Вбрасывания "+Squad.Where(p=>p.Side==0).Sum(p=>p.DrawsWon)+" : "+Squad.Where(p=>p.Side==1).Sum(p=>p.DrawsWon)+" · ") + "Владение шайбой " + text + "  ·  без контроля " + MatchPlayer.Clock(LooseSeconds) + "\r\nПередачи (точные / попытки)   " + array[0] + "     —     " + array[1];
		}

		internal bool ResolveShot(Random rng, int time, int side, MatchPlayer shooter, MatchPlayer keeper, double baseChance, out string location, MatchPlayer[] opponents = null, MatchPlayer[] attack = null)
		{
			location = "";
			if (!TrackLocations)
			{
				return rng.NextDouble() < baseChance;
			}
			int num = (shooter.Defender ? 53 : 8);
			int num2 = (shooter.Defender ? 27 : 34);
			int num3 = (shooter.Defender ? 15 : 38);
			double num4 = ((double)num * Danger[0] + (double)num2 * Danger[1] + (double)num3 * Danger[2] + (double)(100 - num - num2 - num3) * Danger[3]) / 100.0;
			bool flag = UseShotMatchups && LastPass != null && LastPass != shooter.Id;
			if (UseShotMatchups && !Spatial)
			{
				double num5 = ((opponents == null || opponents.Length == 0) ? 78.0 : opponents.Average((MatchPlayer p) => p.DefenceSkill));
				double num6 = 0.45 * shooter.Skating + 0.35 * shooter.PuckControl + 0.2 * shooter.Strength;
				int num7 = (int)Math.Round(Math.Max(-8.0, Math.Min(8.0, (num6 - num5) * 0.4 + (double)(flag ? 3 : (-2)))));
				int num8 = (shooter.Defender ? (num7 / 2) : 0);
				num -= num8;
				num2 -= num7 - num8;
				num3 += num7 - num7 / 3;
			}
			if (DetailedActions)
			{
				flag = passResult == 1;
			}
			int num9 = ((!Spatial) ? rng.Next(100) : 0);
			int num10 = (Spatial ? ShotArea(side) : ((num9 >= num) ? ((num9 < num + num2) ? 1 : ((num9 < num + num2 + num3) ? 2 : 3)) : 0));
			if (EmptyNet[1 - side])
			{
				double num11 = Limit(0.81 - 0.013 * Length(Forward(side, 57.0) - PuckX, 14.0 - PuckY) + 0.003 * (shooter.Release - 78.0), 0.22, 0.92);
				location = " · " + Zones[num10];
				if (rng.NextDouble() >= num11)
				{
					return false;
				}
				ShotLog.Add(new LocatedShot
				{
					Second = time,
					Side = side,
					Zone = num10,
					X = PuckX,
					Y = PuckY,
					Shooter = shooter.Id,
					Empty = true,
					Chance = num11,
					Goal = true,
					AfterPass = flag
				});
				return true;
			}
			double num12;
			switch (num10)
			{
			default:
				num12 = 0.4 * shooter.Release + 0.35 * shooter.Strength + 0.25 * shooter.PuckControl;
				break;
			case 2:
				num12 = 0.65 * shooter.Release + 0.35 * shooter.PuckControl;
				break;
			case 1:
				num12 = 0.7 * shooter.Release + 0.3 * shooter.Skating;
				break;
			case 0:
				num12 = 0.8 * shooter.Release + 0.2 * shooter.PuckControl;
				break;
			}
			double num13 = num12;
			double keeping32 = 0;
			double num14 = (num13 - 78.0) / 100.0;
			if (UseShotMatchups)
			{
				double num15 = (keeper.Release + keeper.PuckControl + keeper.Strength + keeper.Positioning) / 4.0;
				double num16;
				switch (num10)
				{
				default:
					num16 = (keeper.PuckControl + keeper.Strength) / 2.0;
					break;
				case 2:
					num16 = (keeper.Release + keeper.Positioning) / 2.0;
					break;
				case 1:
					num16 = keeper.Release;
					break;
				case 0:
					num16 = keeper.Positioning;
					break;
				}
				double num17 = num16;
				keeping32 = num17;
				num14 = (num13 - FinishingReference[side] - (num17 - num15)) / 65.0 + ((flag && num10 >= 2) ? 0.045 : 0.0);
			}
			if (Spatial)
			{
				var ice=IceFor322(1-side,shot:true);
				double num18 = ice.Distance(ice.At(0,0),Puck322);
				double num19 = ice.Angle(Puck322);
				double num20 = 14.0 + 0.16 * (PuckY - 14.0);
				double num21 = Set322 ? 0 : IceFor322(1-side).Distance(new Spot322(keeper),new Spot322(Forward(side,56),num20));
				num14 += 0.02 + Limit((12.0 - num18) * 0.015 - 0.18 * num19 + 0.035 * num21, -0.55, 0.3);
			}
			bool flag2 = DetailedActions && ReboundSide == side && time <= ReboundUntil && !flag;
			double num22 = ((DetailedActions && flag && (Units418==null || bankWall==0) && num10 >= 2) ? LateralBonus(fromY, PuckY, keeper) : 0.0);
			if (DetailedActions)
			{
				num14 += (Set322 ? 0 : num22) + (flag2 ? Limit(0.3 - 0.006 * (keeper.Release - 78.0), 0.12, 0.5) : 0.0) - 0.035;
			}
			double num23 = Math.Max(0.002, Math.Min(0.85, baseChance * Danger[num10] / num4 * Math.Exp(num14)));
			var estimate32 = Episodes32?.Shot(shooter, keeper, PuckX, PuckY, num10, fromY,
				flag && bankWall == 0, flag2, num23, num13, keeping32);
			if (Experiment32) num23 = estimate32.Adjusted;
			double position = Position322(keeper,opponents);
			double screen = Screen42(shooter,keeper,attack,opponents,out string blocker);
            if (screen>0 || position!=0)
            {
                num23 = Limit(EpisodeSkills32.Odds(num23,screen+position),.002,.85);
                estimate32.Adjusted = num23;
            }
            bool flag3 = rng.NextDouble() < num23;
            ShotTime322(flag3,keeper);
			ShotLog.Add(new LocatedShot
			{
				Second = time,
				Side = side,
				Zone = num10,
				X = (Spatial ? PuckX : 0.0),
				Y = (Spatial ? PuckY : 0.0),
				Shooter = shooter.Id,
				Keeper = keeper.Id,
				ScreenBy42 = blocker,
				Move322 = Set322 ? clip322.Decision322(shotAt322) : null,
				Chance = num23,
				Goal = flag3,
				AfterPass = flag,
				Frozen = false,
				Rebound = flag2,
				CrossIce = (num22 > 0.0)
			});
			if (estimate32 != null) Episodes32.Forecasts.Add(ShotLog[ShotLog.Count - 1], estimate32);
			location = " · " + Zones[num10] + " (" + num23.ToString("P0") + ")" + (blocker==null ? "" : " · заслон");
			return flag3;
		}

		internal IEnumerable<string> ShotDetails()
		{
			if (!TrackLocations)
			{
				yield return "В этом протоколе зоны бросков не записывались.";
				yield break;
			}
			foreach (string item in LocationReport())
			{
				yield return item;
			}
			Dictionary<string, string> names = Squad.ToDictionary((MatchPlayer p) => p.Id, (MatchPlayer p) => p.Name);
			foreach (LocatedShot shot in ShotLog)
			{
				yield return MatchPlayer.Clock(shot.Second) + "  " + names[shot.Shooter] + " → " + (shot.Empty ? "пустые ворота" : names[shot.Keeper]) + " · " + Zones[shot.Zone] + (Spatial ? (" (" + shot.X.ToString("F1") + "; " + shot.Y.ToString("F1") + " м)") : "") + (shot.CrossIce ? " · после поперечной передачи" : (shot.AfterPass ? " · после передачи" : (shot.Rebound ? " · добивание" : ""))) + " · " + (shot.ScreenBy42==null ? "" : "заслон (" + names[shot.ScreenBy42] + ") · ") + (shot.Move322==null?"":shot.Move322+" · ") + shot.Chance.ToString("P1") + " · " + (shot.Goal ? "гол" : (shot.Frozen ? "сейв, шайба зафиксирована" : shot.Safe322?"сейв, отвод к борту":shot.Move322!=null?"сейв, шайба на пятаке":"сейв"));
			}
		}

		internal IEnumerable<string> LocationReport()
		{
			if (!TrackLocations)
			{
				yield break;
			}
			yield return "Броски в створ по зонам · голы / броски · сумма вероятностей (xG)";
			for (int s = 0; s < 2; s++)
			{
				yield return Hockey.Clubs[TeamAt(s)];
				int z;
				for (z = 0; z < Zones.Length; z++)
				{
					LocatedShot[] shots = ShotLog.Where((LocatedShot x) => x.Side == s && x.Zone == z).ToArray();
					yield return Zones[z] + "   " + shots.Count((LocatedShot x) => x.Goal) + " / " + shots.Length + "   xG " + shots.Sum((LocatedShot x) => x.Chance).ToString("F2");
				}
			}
		}

		private static double Limit(double n, double lo, double hi)
		{
			return Math.Max(lo, Math.Min(hi, n));
		}

		private static double Length(double x, double y)
		{
			return Math.Sqrt(x * x + y * y);
		}

		private static double Forward(int side, double x)
		{
			if (side != 0)
			{
				return 60.0 - x;
			}
			return x;
		}

		private void Hold(MatchPlayer p)
		{
			Owner = p.Side;
			Carrier = p.Id;
			PuckX = p.X;
			PuckY = p.Y;
		}

		private void Drop(double x, double y)
		{
			Possession(-1);
			PuckX = Limit(x, 1.0, 59.0);
			PuckY = Limit(y, 1.0, 27.0);
		}

		private void MoveSkater(MatchPlayer p, double tx, double ty, int time)
		{
			tx = Limit(tx, 1.0, 59.0);
			ty = Limit(ty, 1.0, 27.0);
			if (p.LastSpatialStep < 0 || p.LastSpatialStep != time - 5)
			{
				p.Vx = (p.Vy = 0.0);
				p.X = (p.Goalie ? Forward(p.Side, 3.0) : 30.0);
				p.Y = (p.Goalie ? 14.0 : ((time % 1200 == 0) ? ty : 26.0));
			}
			double num = tx - p.X;
			double num2 = ty - p.Y;
			double num3 = Length(num, num2);
			double num4 = 5.0 * (1.9 + 0.034 * p.Skating);
			p.StartX = p.X;
			p.StartY = p.Y;
			if (UnitMovement)
			{
				SkateTo(p, tx, ty);
				p.LastSpatialStep = time;
				return;
			}
			double num5 = ((num3 == 0.0) ? 0.0 : Math.Min(1.0, num4 / num3));
			p.Vx = num * num5 / 5.0;
			p.Vy = num2 * num5 / 5.0;
			p.X += 5.0 * p.Vx;
			p.Y += 5.0 * p.Vy;
			p.LastSpatialStep = time;
		}

		private void Arrange(MatchPlayer[][] units, MatchPlayer[] keepers, int time, Random rng, int box)
		{
			Start322(time,keepers);
			passFrom = (passTo = (passCut = null));
			passResult = 0;
			bankWall = 0;
			if (Running321 && DrawPending) { Place321(units, keepers, time); return; }
			if (!Running321 && time % 1200 == 0 && (time <= 3600 || Stage >= 2))
			{
				if (DetailedActions)
				{
					FaceoffAt(30.0, 14.0);
				}
				else
				{
					Drop(30.0, 14.0);
				}
			}
			double puckX = PuckX;
			double puckY = PuckY;
			for (int i = 0; i < 2; i++)
			{
				int num = 0;
				int num2 = 0;
				int num3 = 0;
				MatchPlayer[] array = units[i];
				foreach (MatchPlayer matchPlayer in array)
				{
					int num4 = (matchPlayer.Defender ? num2++ : num++);
					double num5 = Forward(i, puckX);
					double x;
					double num9;
					if (Owner == i)
					{
						double num6 = (rng.NextDouble() - 0.5) * 8.0;
						bool flag = (puckY < 14.0 && num4 % 3 == 0) || (puckY >= 14.0 && num4 % 3 == 2);
						double num7 = ((num4 % 3 == 1) ? 55 : (flag ? 50 : 53));
						double num8 = ((Systems[i] == 1) ? 4 : ((Systems[i] == 0) ? (-2) : 0));
						x = (matchPlayer.Defender ? Limit(num5 + 2.0 + num6, 10.0, 41 + num4 % 2 * 2) : Limit(num5 + 10.0 + num8 + num6 + (double)((num4 == 1) ? 4 : 0), 16.0, num7 + num6 * 0.45));
						num9 = ((!matchPlayer.Defender) ? ((num4 % 3 == 1) ? 14 : ((num4 % 3 != 0) ? (flag ? 24 : 19) : (flag ? 4 : 9))) : ((num4 % 2 == 0) ? 7 : 21));
						if (matchPlayer.Id == Carrier)
						{
							x = (matchPlayer.Defender ? Limit(num5 + 7.0, 10.0, 44.0) : Limit(num5 + 12.0, 12.0, 57.0));
							num9 = 0.68 * matchPlayer.Y + 4.48;
						}
						num9 += 0.2 * (puckY - 14.0) + num6 * 0.6;
					}
					else
					{
						double lo = (matchPlayer.Defender ? (5 + 4 * (num4 % 2)) : (12 + 3 * (num4 % 3)));
						double num10 = ((Systems[i] == 2) ? 4 : ((Systems[i] == 3) ? (-2) : 0));
						x = Limit(num5 - (double)(matchPlayer.Defender ? 7 : 2) + num10 + (double)((num4 - 1) * 2), lo, 54.0);
						num9 = ((!matchPlayer.Defender) ? (5 + 9 * (num4 % 3)) : ((num4 % 2 == 0) ? 10 : 18));
						num9 = 0.55 * num9 + 0.45 * puckY;
						if (Owner < 0 && num4 == 0)
						{
							x = num5;
							num9 = puckY;
						}
					}
					if (num3 == units[i].Length-1 && EmptyNet[i])
					{
						x = ((Owner == i) ? Limit(num5 + 6.0, 32.0, 53.0) : Limit(num5 - 4.0, 9.0, 47.0));
						num9 = ((puckY < 14.0) ? 18 : 10);
					}
					else if (UnitMovement)
					{
						TacticalTarget(matchPlayer, num3, units[i].Length, box, puckX, puckY, ref x, ref num9);
						Aim42(matchPlayer,array,box,puckX,puckY,ref x,ref num9);
					}
					num3++;
					MoveSkater(matchPlayer, Forward(i, x), num9, time);
					TimeEntry321(matchPlayer,time);
				}
				if (!EmptyNet[i] && !Active322)
				{
					double depth=3.0+0.035*Limit(30.0-Forward(i,puckX),0.0,30.0), lateral=14.0+0.16*(puckY-14.0);
					Guard42(keepers[i],Forward(i,puckX),puckY,ref depth,ref lateral);
					MoveSkater(keepers[i],Forward(i,depth),lateral,time);
				}
			}
		}

		internal static double LaneRisk(MatchPlayer from, double x, double y, MatchPlayer defender)
		{
			double num = x - from.X;
			double num2 = y - from.Y;
			double num3 = num * num + num2 * num2;
			double num4 = Limit(((defender.X - from.X) * num + (defender.Y - from.Y) * num2) / Math.Max(0.01, num3), 0.04, 0.99);
			double num5 = num4 * Math.Sqrt(num3) / (13.0 + 0.07 * (double)from.PassSkill);
			double num6 = Length(defender.X + defender.Vx * num5 * 0.35 - from.X - num4 * num, defender.Y + defender.Vy * num5 * 0.35 - from.Y - num4 * num2);
			double num7 = 0.9 + defender.ReachBonus + num5 * (1.1 + 0.024 * defender.Skating);
			return Limit((1.0 + 0.018 * (defender.LaneReading - 75.0)) / (1.0 + Math.Exp(Limit((num6 - num7) / 1.3, -20.0, 20.0))), 0.0, 1.35);
		}

		internal static double DeliveryChance(MatchPlayer from, MatchPlayer to, double distance, double risk, int strength)
		{
			return Limit(0.94 + 0.0038 * (double)(from.PassSkill - 78) + 0.0023 * (to.PuckControl - 78.0) - 0.006 * distance - 0.29 * risk + 0.025 * (double)strength, 0.12, 0.98);
		}

		private int SpatialPossession(Random rng, MatchPlayer[][] units, int box)
		{
			MatchPlayer[] array = ((Owner < 0) ? null : units[Owner]);
			MatchPlayer player = ((array == null) ? null : array.FirstOrDefault((MatchPlayer matchPlayer6) => matchPlayer6.Id == Carrier));
			if (player == null)
			{
				if (Owner >= 0)
				{
					Possession(-1);
				}
				if (DetailedActions && !Active322 && Outlet42(rng,units)) { ControlSeconds[passFrom.Side] += 5; return -1; }
				LooseSeconds += 5;
				if (DetailedActions && DrawPending)
				{
					ResolveDraw(rng, units);
					return -1;
				}
				if (DetailedActions)
				{
					MatchPlayer matchPlayer = null;
					double num = 0.0;
					foreach (MatchPlayer[] array2 in units)
					{
						MatchPlayer[] array3 = array2;
						foreach (MatchPlayer matchPlayer2 in array3)
						{
							double num4 = (UnitMovement ? Length(matchPlayer2.StartX - PuckX, matchPlayer2.StartY - PuckY) : Length(matchPlayer2.X - 5.0 * matchPlayer2.Vx - PuckX, matchPlayer2.Y - 5.0 * matchPlayer2.Vy - PuckY));
							double num5 = num4 / (2.0 + 0.035 * matchPlayer2.Skating);
							if (!(num5 > 5.0))
							{
								double num6 = Math.Exp(-0.77 * num5 + 0.017 * (matchPlayer2.PuckControl - 78.0) + 0.012 * (matchPlayer2.Strength - 78.0));
								if (Experiment32) num6 = Episodes32.Pickup(matchPlayer2, EmptyNet[matchPlayer2.Side] ? null : keepers32[matchPlayer2.Side], PuckX, num6);
								num += num6;
								if (rng.NextDouble() * num < num6)
								{
									matchPlayer = matchPlayer2;
								}
							}
						}
					}
					if (matchPlayer != null)
					{
						PressuredRecovery = ((PressureMovement && box < 0 && Forward(matchPlayer.Side, PuckX) < BlueLine && units[1 - matchPlayer.Side].Any((MatchPlayer d) => Length(d.X - PuckX, d.Y - PuckY) <= 4.0)) ? matchPlayer.Id : null);
						matchPlayer.Recoveries++;
						if(Episodes32!=null) Episodes32.Pickups418++;
						matchPlayer.X = PuckX;
						matchPlayer.Y = PuckY;
						matchPlayer.Vx = (matchPlayer.Vy = 0.0);
						Hold(matchPlayer);
						if (matchPlayer.Side != ReboundSide)
						{
							ReboundSide = -1;
						}
					}
					return -1;
				}
				MatchPlayer p = null;
				double num7 = double.MaxValue;
				foreach (MatchPlayer[] array4 in units)
				{
					MatchPlayer[] array5 = array4;
					foreach (MatchPlayer matchPlayer3 in array5)
					{
						double num10 = Length(matchPlayer3.X - PuckX, matchPlayer3.Y - PuckY) / (2.0 + 0.035 * matchPlayer3.Skating) - 0.009 * (matchPlayer3.PuckControl + matchPlayer3.Strength - 150.0) + rng.NextDouble() * 1.35;
						if (num10 < num7)
						{
							p = matchPlayer3;
							num7 = num10;
						}
					}
				}
				Hold(p);
				return -1;
			}
			bool flag = ReadPressure && PressuredRecovery == player.Id && box < 0;
			int owner = Owner;
			ControlSeconds[owner] += 5;
			Hold(player);
			PressuredRecovery = null;
			MatchPlayer[] array6 = units[1 - owner];
			if (ClearZone(rng, player, box))
			{
				return -1;
			}
			if (array.Length > 1 && rng.NextDouble() < ChoosePass42(player,(Systems[owner] == 0) ? 0.78 : 0.66))
			{
				double num11 = 0.0;
				double num12 = 0.0;
				foreach (MatchPlayer item in array.Where((MatchPlayer matchPlayer6) => matchPlayer6 != player))
				{
					double num13 = Length(item.X - player.X, item.Y - player.Y) / (13.0 + 0.07 * (double)player.PassSkill);
					double num14 = Limit(item.X + num13 * item.Vx * 0.5, 1.0, 59.0);
					double num15 = Limit(item.Y + num13 * item.Vy * 0.5, 1.0, 27.0);
					MatchPlayer cut = null;
					double risk = -1.0;
					MatchPlayer[] array7 = array6;
					foreach (MatchPlayer matchPlayer4 in array7)
					{
						double num17 = LaneRisk(player, num14, num15, matchPlayer4);
						if (num17 > risk)
						{
							risk = num17;
							cut = matchPlayer4;
						}
					}
					double chance = DeliveryChance(player, item, Length(num14 - player.X, num15 - player.Y), risk, (box >= 0) ? ((box != owner) ? 1 : (-1)) : 0);
					int wallCode = 0;
					if (DetailedActions)
					{
						ConsiderBank(player, item, num14, num15, array6, (box >= 0) ? ((box != owner) ? 1 : (-1)) : 0, ref chance, ref risk, ref cut, out wallCode);
					}
					if (!OpenLine322(new Spot322(player),new Spot322(num14,num15),wallCode)) continue;
					if (flag)
					{
						double num18 = (double)player.PassSkill * 0.55 + player.PuckControl * 0.45 - cut.LaneReading;
						double num19 = Limit(0.12 - 0.0025 * num18 + 0.055 * risk, 0.025, 0.23);
						chance -= num19 * ((wallCode == 0) ? 1.0 : 0.7);
					}
					chance = Limit(chance + player.PassAdjustment(item), 0.08, 0.98);
					double num20 = Math.Pow(chance, 4.0) * (item.Defender ? 0.78 : 1.2) * (0.6 + Forward(owner, num14) / 55.0) * Math.Max(0.45, item.Release / 78.0);
					double choice32 = 1;
					if (Experiment32) chance = Episodes32.Pass(player, item, cut, num14, num15, risk, wallCode != 0,
						Slot32(array, item), chance, out choice32);
					if (Experiment32) num20 *= choice32*Route42(player,item,num14,num15,risk);
					num11 += num20;
					if (!(rng.NextDouble() * num11 >= num20))
					{
						bankWall = wallCode;
						passTo = item;
						passCut = cut;
						passChance = chance;
						num12 = risk;
						aimX = num14;
						aimY = num15;
					}
				}
				if (passTo==null) return owner;
				if (DetailedActions)
				{
					player.PassesTried++;
					if (bankWall != 0)
					{
						player.BankTried++;
					}
				}
				passFrom = player;
				fromX = player.X;
				fromY = player.Y;
				PassAttempts[owner]++;
				if (TryStick322(rng,units)) return -1;
				if (rng.NextDouble() < passChance)
				{
					if (DetailedActions)
					{
						player.PassesMade++;
						if (bankWall != 0)
						{
							player.BankMade++;
						}
					}
					passResult = 1;
					passCut = null;
					CompletedPasses[owner]++;
					SecondPass = LastPass;
					LastPass = player.Id;
					passTo.X = aimX;
					passTo.Y = aimY;
					Hold(passTo);
					return owner;
				}
				if (rng.NextDouble() < Limit(0.94 * num12, 0.0, 0.95))
				{
					if (DetailedActions)
					{
						passCut.Takeaways++;
					}
					passResult = 2;
					Possession(1 - owner);
					Hold(passCut);
				}
				else
				{
					passResult = 3;
					passCut = null;
					Drop(aimX + (rng.NextDouble() - 0.5) * 5.0, aimY + (rng.NextDouble() - 0.5) * 5.0);
				}
				return -1;
			}
			MatchPlayer matchPlayer5 = array6.OrderBy((MatchPlayer matchPlayer6) => Length(matchPlayer6.X - player.X, matchPlayer6.Y - player.Y)).First();
			double num21 = Length(matchPlayer5.X - player.X, matchPlayer5.Y - player.Y);
			double num22 = Limit((0.43 - 0.042 * num21) * Math.Exp((matchPlayer5.DefenceSkill - 0.6 * player.PuckControl - 0.4 * player.Strength) / 40.0), 0.015, 0.7);
			if (num21 < 2.8 && rng.NextDouble() < (double)matchPlayer5.Contact / 81.0 * (1+.075*(matchPlayer5.IceRole42?.Battle??0)))
			{
				matchPlayer5.BodyChecks++;
				num22 = Limit(num22 + 0.035 + (matchPlayer5.Strength - player.Strength) * 0.002, 0.015, 0.76);
			}
			if (Experiment32) num22 = Episodes32.Contest(player, matchPlayer5, num22);
			if (rng.NextDouble() < num22)
			{
				Possession(1 - owner);
				Hold(matchPlayer5);
				return -1;
			}
			return owner;
		}

		private double ShotOpportunity(int side)
		{
			double num = Forward(side, PuckX);
			if (EmptyNet[1 - side] && num < 33.0)
			{
				if (!(num < 12.0))
				{
					if (!(num < 23.0))
					{
						return 1.28;
					}
					return 0.8;
				}
				return 0.25;
			}
			if (!(num < 33.0))
			{
				if (!(num < 38.0))
				{
					if (!(num < 44.0))
					{
						return 1.92;
					}
					return 1.4;
				}
				return 0.58;
			}
			return 0.0;
		}

		private int ShotArea(int side)
		{
			var ice=IceFor322(1-side);
			return Zone32(57-ice.D(Puck322),Math.Abs(ice.L(Puck322)));
		}

		private static int Zone32(double num, double num2)
		{
			if (num < 44.0)
			{
				return 0;
			}
			if (num2 > 6.3)
			{
				return 1;
			}
			if (!(num >= 53.0) || !(num2 <= 4.2))
			{
				return 2;
			}
			return 3;
		}

		private void AfterSpatialShot(Random rng, int side, bool goal, MatchPlayer keeper, int time)
		{
			if (goal)
			{
				if (DetailedActions)
				{
					if (Running321) Stop321(time, "гол", time>=3600?-1:0, side, Carrier);
					else FaceoffAt(30.0, 14.0);
				}
				else
				{
					Drop(30.0, 14.0);
				}
			}
			else if (DetailedActions)
			{
				ResolveSave(rng, side, keeper, time);
			}
			else
			{
				Drop(Forward(side, 55.0 - rng.NextDouble() * 9.0), Limit(PuckY + (rng.NextDouble() - 0.5) * 15.0, 1.0, 27.0));
			}
		}

		internal void ParkReplay()
		{
			if (ArchivedSheet != null && frames.Count != 0)
			{
				parkedFrameCount = frames.Count / 48;
				frames.Clear();
				frames.TrimExcess();
			}
		}

		private void RestoreFrames()
		{
			if (parkedFrameCount != 0)
			{
				if (Saves.IsSheet41(ArchivedSheet)) frames.AddRange(Saves.ReadFrames41(ArchivedSheet, parkedFrameCount));
                else frames.AddRange(Career.ReadOfficial(ArchivedSheet).frames);
				parkedFrameCount = 0;
			}
		}

		public bool ShouldSerializePositionFrames()
		{
			if (Spatial)
			{
				return FrameCount > 0;
			}
			return false;
		}

		internal byte FrameValue(int frame, int offset)
		{
			RestoreFrames();
			return frames[frame * 48 + offset];
		}

		private static byte QuarterMetre(double metres)
		{
			return (byte)Math.Round(Limit(metres, 0.0, 60.0) * 4.0);
		}

		private byte SquadSlot(MatchPlayer p)
		{
			if (p != null)
			{
				return (byte)Squad.IndexOf(p);
			}
			return byte.MaxValue;
		}

		private void RecordPositions(MatchPlayer[][] units, MatchPlayer[] keepers)
		{
			if (!Spatial)
			{
				return;
			}
			frames.Add(QuarterMetre(PuckX));
			frames.Add(QuarterMetre(PuckY));
			frames.Add(SquadSlot(Squad.Find((MatchPlayer p) => p.Id == Carrier)));
			frames.Add((byte)(passResult + bankWall * 16));
			frames.Add(SquadSlot(passFrom));
			frames.Add(SquadSlot(passTo));
			frames.Add(SquadSlot(passCut));
			frames.Add(QuarterMetre((passResult == 0) ? 0.0 : fromX));
			frames.Add(QuarterMetre((passResult == 0) ? 0.0 : fromY));
			frames.Add(QuarterMetre((passResult == 0) ? 0.0 : aimX));
			frames.Add(QuarterMetre((passResult == 0) ? 0.0 : aimY));
			frames.Add((byte)((passResult == 0) ? 0.0 : Math.Round(passChance * 100.0)));
			for (int num = 0; num < 2; num++)
			{
				for (int num2 = 0; num2 < 6; num2++)
				{
					MatchPlayer matchPlayer = ((num2 == 5 && !EmptyNet[num]) ? keepers[num] : ((num2 < units[num].Length) ? units[num][num2] : null));
					frames.Add(SquadSlot(matchPlayer));
					frames.Add(QuarterMetre((matchPlayer == null) ? 0.0 : matchPlayer.X));
					frames.Add(QuarterMetre((matchPlayer == null) ? 0.0 : matchPlayer.Y));
				}
			}
		}

		internal int PassOutcome(int i)
		{
			return FrameValue(i, 3) % 16;
		}

		internal int PassWall(int i)
		{
			return FrameValue(i, 3) / 16;
		}

		internal string PassCaption(int i)
		{
			int num = PassOutcome(i);
			if (num == 0)
			{
				int num2 = FrameValue(i, 2);
				if (num2 != 255)
				{
					return "С шайбой · " + Squad[num2].Name;
				}
				return "Шайба свободна";
			}
			object[] array = new object[8]
			{
				Squad[FrameValue(i, 4)].Name,
				(PassWall(i) > 0) ? " → борт → " : " → ",
				Squad[FrameValue(i, 5)].Name,
				"   ·   ",
				null,
				null,
				null,
				null
			};
			object obj;
			switch (num)
			{
			default:
				obj = "шайба свободна";
				break;
			case 2:
				obj = "перехват · " + Squad[FrameValue(i, 6)].Name;
				break;
			case 1:
				obj = "точно";
				break;
			}
			array[4] = obj;
			array[5] = "   ·   шанс паса ";
			array[6] = FrameValue(i, 11);
			array[7] = "%";
			return string.Concat(array);
		}

		private static void SkateTo(MatchPlayer p, double tx, double ty)
		{
			double val = p.Goalie ? 3.5 : 4.7 + 0.047 * (p.Skating + p.SpeedDelta342);
            double forward = (p.Goalie ? 2.3 : 1.55 + 0.016 * (p.Skating + p.BurstDelta342)) * (1.0 + p.AccelerationBonus);
            double turn = p.Goalie ? forward : (1.55 + 0.016 * (p.Skating + p.TurnDelta342)) * (1.0 + p.AccelerationBonus);
			for (int i = 0; i < 5; i++)
			{
				double num2 = tx - p.X;
				double num3 = ty - p.Y;
				double num4 = Length(num2, num3);
				// Use first-step acceleration from rest and agility on a cut or pivot.
                double velocity=Length(p.Vx,p.Vy);
                double alignment=velocity<.1 || num4<.001 ? 1 :
                    Limit((p.Vx*num2+p.Vy*num3)/(velocity*num4),0,1);
                double num=forward+(turn-forward)*(1-alignment);
                double num5 = Math.Min(val, Math.Min(num4, Math.Sqrt(2.0 * num * num4)));
				double num6 = num2 * num5 / Math.Max(0.001, num4);
				double num7 = num3 * num5 / Math.Max(0.001, num4);
				double num8 = num6 - p.Vx;
				double num9 = num7 - p.Vy;
				double num10 = Math.Min(1.0, num / Math.Max(0.001, Length(num8, num9)));
				p.Vx += num10 * num8;
				p.Vy += num10 * num9;
				p.X = Limit(p.X + p.Vx, 1.0, 59.0);
				p.Y = Limit(p.Y + p.Vy, 1.0, 27.0);
				if (p.X == 1.0 || p.X == 59.0)
				{
					p.Vx = 0.0;
				}
				if (p.Y == 1.0 || p.Y == 27.0)
				{
					p.Vy = 0.0;
				}
			}
		}

		private void TacticalTarget(MatchPlayer p, int slot, int count, int box, double px, double py, ref double x, ref double y)
		{
			int side = p.Side;
			int num = Systems[side];
			double num2 = Forward(side, px);
			double num3 = ((!(py < 14.0)) ? 1 : (-1));
			bool flag = Owner == side;
			bool flag2 = Owner < 0;
			if (PressureMovement && flag && PressuredRecovery == Carrier && box < 0 && num2 < BlueLine)
			{
				if (p.Id == Carrier)
				{
					x = num2 + 2.0 + (p.PuckControl - 65.0) * 0.065;
					y = py + num3 * 2.0;
				}
				else if (p.Defender)
				{
					x = num2 + 1.0;
					y = 14.0 - num3 * 7.0;
				}
				else
				{
					x = Math.Min(x, num2 + 7.0 + (double)(slot * 2));
					y = 0.6 * y + 0.4 * py;
				}
				return;
			}
			if (ReadPressure && !flag && !flag2 && box < 0 && count == 5)
			{
				if (PressuredRecovery == Carrier && num2 > 60.0 - BlueLine)
				{
					switch (slot)
					{
					case 0:
						x = num2 - 1.6;
						y = py + num3 * 1.7;
						return;
					case 1:
						x = num2 - (double)((num == 2) ? 4 : 6);
						y = py - num3 * 2.7;
						return;
					}
				}
				if (num2 >= BlueLine && num2 <= BlueLine + 13.0 && p.Defender && py < 14.0 == (slot % 2 == 1))
				{
					x = num2 - 9.0;
					y = 0.46 * py + 7.5600000000000005;
					return;
				}
			}
			if (box >= 0)
			{
				bool flag3 = box != side;
				bool planned=active418[side]>=0;
				if (planned) num=Units418[active418[side]].Alternate?2:0;
				if (flag3 && num2 >= 39.0 && (flag || flag2))
				{
					bool flag4 = num == 2;
					double[,] array = (flag4 ? PowerOverload : Power131);
					if (planned && flag4 && count==4 && slot==3) slot=4;
					if (count == 4 && !flag4)
					{
						switch (slot)
						{
						case 1:
							slot = 3;
							break;
						case 3:
							slot = 4;
							break;
						}
					}
					x = array[slot, 0] + 0.13 * (num2 - 48.0);
					y = array[slot, 1];
					if (flag4 && num3 > 0.0)
					{
						y = 28.0 - y;
					}
					if(planned && !flag4 && side==1) y=28-y;
					y += 0.13 * (py - 14.0);
					if (p.Id == Carrier)
					{
						x += 0.8;
						y += 0.1 * (py - y);
					}
					return;
				}
				if (!flag3 && num2 <= 23.0 && !flag)
				{
					double[,] array2 = ((num == 2) ? KillDiamond : KillBox);
					if (count == 3)
					{
						x = ((slot == 0) ? 16 : 7);
						int num4;
						switch (slot)
						{
						default:
							num4 = 19;
							break;
						case 1:
							num4 = 9;
							break;
						case 0:
							num4 = 14;
							break;
						}
						y = num4;
					}
					else
					{
						x = array2[slot, 0];
						y = array2[slot, 1];
					}
					if(planned && side==1) y=28-y;
					x += 0.19 * (num2 - 12.0);
					double num5 = ((!ReadPressure) ? (PressureMovement ? 0.4 : 0.27) : ((slot < 2) ? 0.2 : 0.13));
					y += num5 * (py - 14.0);
					if (slot < 2 && Math.Abs(y - py) < 5.0)
					{
						x += 0.27 * (num2 - x);
						y += 0.27 * (py - y);
					}
					return;
				}
				if (!flag3 && flag && num2 < 31.0)
				{
					x = ((p.Id == Carrier) ? (num2 + 7.0) : Math.Min(40.0, num2 + (double)(p.Defender ? (-3) : 13)));
					y = ((p.Id == Carrier) ? (14.0 + num3 * 10.0) : ((double)((slot % 2 == 0) ? 6 : 22)));
					return;
				}
			}
			if (box < 0 && count <= 4 && flag)
			{
				if (p.Id != Carrier)
				{
					y = ((slot % 2 == 0) ? 6 : 22);
					x = (p.Defender ? Math.Min(42.0, num2 - 5.0) : Math.Min(54.0, num2 + (double)((slot == 0) ? 13 : 7)));
					if (count == 3 && p.Defender)
					{
						y = 14.0;
					}
				}
				return;
			}
			if (flag && num2 < 38.0 && p.Id != Carrier)
			{
				if (num == 0)
				{
					x = num2 + (double)(p.Defender ? (-3) : (6 + slot * 2));
					y = 0.58 * y + 0.42 * py;
				}
				if (num == 1)
				{
					x = num2 + (double)((!p.Defender) ? ((slot == 1) ? 20 : 14) : 0);
					double num7;
					if (!p.Defender)
					{
						int num6;
						switch (slot)
						{
						default:
							num6 = 24;
							break;
						case 0:
							num6 = 4;
							break;
						case 1:
							num6 = 14;
							break;
						}
						num7 = num6;
					}
					else
					{
						num7 = y;
					}
					y = num7;
				}
			}
			if (flag || flag2)
			{
				return;
			}
			if (num == 2 && num2 > 34.0)
			{
				switch (slot)
				{
				case 0:
					x = num2;
					y = py;
					break;
				case 1:
					x = num2 - 4.0;
					y = py - num3 * 5.0;
					break;
				case 2:
					x = num2 - 9.0;
					y = 14.0;
					break;
				}
			}
			if (num == 3 && num2 >= 27.0)
			{
				x = ((slot == 0) ? Math.Min(num2 - 2.0, 39.0) : ((double)(p.Defender ? 23 : 30)));
				y = ((slot == 0) ? py : ((double)((!p.Defender) ? ((slot == 1) ? 6 : 22) : ((slot % 2 == 0) ? 18 : 10))));
			}
		}

		internal string DeploymentCaption(int frame)
		{
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < 5; i++)
			{
				if (FrameValue(frame, 12 + i * 3) != byte.MaxValue)
				{
					num++;
				}
				if (FrameValue(frame, 30 + i * 3) != byte.MaxValue)
				{
					num2++;
				}
			}
			int num3 = FrameValue(frame, 27);
			int num4 = FrameValue(frame, 45);
			bool flag = num3 != 255 && !Squad[num3].Goalie;
			bool flag2 = num4 != 255 && !Squad[num4].Goalie;
			if (flag || flag2)
			{
				return num + (flag ? 1 : 0) + " на " + (num2 + (flag2 ? 1 : 0)) + " · пустые ворота · " + Club((!flag) ? 1 : 0);
			}
			if (num == num2)
			{
				return num + " на " + num2 + " · " + Hockey.Styles[Systems[0]] + " / " + Hockey.Styles[Systems[1]];
			}
			int num5 = ((num <= num2) ? 1 : 0);
			int num6 = 1 - num5;
			if (Units418!=null && Units418.Length==8)
			{
				int attack=UnitIndex418(num5,frame*5,true), defence=UnitIndex418(num6,frame*5,false);
				var unit=Units418[attack];
				string plan=Math.Max(num,num2)==4?(unit.Alternate?"перегруз":"два фланга и трафик"):unit.Scheme;
				return num+" на "+num2+" · "+Brigade418.Title(attack)+" "+plan+" / "+Brigade418.Title(defence)+" "+
					(Math.Min(num,num2)==3?"треугольник":Units418[defence].Scheme);
			}
			double num7 = Forward(num5, (double)(int)FrameValue(frame, 0) / 4.0);
			string text = ((!(num7 >= 39.0)) ? "переход" : ((Systems[num5] == 2) ? "перегруз фланга" : "1–3–1"));
			if (Math.Max(num, num2) == 4 && num7 >= 39.0)
			{
				text = "два фланга и трафик";
			}
			return num + " на " + num2 + " · план ББ " + Hockey.Clubs[TeamAt(num5)] + " · " + text + " / " + ((Math.Min(num, num2) == 3) ? "треугольник" : ((Systems[num6] == 2) ? "ромб" : "квадрат"));
		}

		private bool ClearZone(Random rng, MatchPlayer p, int box)
		{
			if (Running321 && Forward(p.Side,p.StartX)<30 && Forward(p.Side,p.X)<30 &&
				rng.NextDouble()<(p.Side==box?.25:Rules321.DumpRate)*(p.IceRole42?.Key=="outlet"?.58:p.IceRole42?.Risk<0?1.18:1))
			{
				Drop(Forward(p.Side,58.5),rng.Next(2)==0?3:25);
				if (Active322) Rim322=1-p.Side;
				return true;
			}
			if (!UnitMovement || p.Side != box || Forward(p.Side, p.X) > 25.0)
			{
				return false;
			}
			if (rng.NextDouble() >= Limit(0.33 + (p.LaneReading - 75.0) * 0.003, 0.17, 0.5))
			{
				return false;
			}
			double x = Forward(p.Side, 43.0 + 12.0 * rng.NextDouble());
			Drop(x, (PuckY < 14.0) ? (2.0 + rng.NextDouble() * 4.0) : (22.0 + rng.NextDouble() * 4.0));
			return true;
		}
	}
}
