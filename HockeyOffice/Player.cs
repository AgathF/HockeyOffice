using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace HockeyOffice
{
	public partial class Player
	{
		public int LastSeasonGames;

		public int LastSeasonMissed;

		public int ContractStartSeason;

		public double LastSeasonPerformance;

		public List<int> CareerCups = new List<int>();

		[XmlIgnore] public double Fatigue;

		[XmlIgnore] public double Rhythm = 50.0;

		[XmlIgnore] public double PracticeProgress;

		public int LocationClub = -1;

		public int AffiliateId;

		public int AssignedDay;

		public int ShortUntil;

		public int WaiverUntil;

		public int LastFarmGame = -1;

		public int RehabFor = -1;

		public bool TwoWay;

		public bool JuniorRights;

		public bool Relief;

		public List<int> Claims = new List<int>();

		public int[] WaiverRanks;

		[XmlIgnore] public double MinutesCredit;

		public string Id;

		public string Name;

		public string Position;

		public string Source;

		public string Role;

		public int Team;

		public int Overall;

		public int Ceiling;

		public int Wage;

		public int Years;

		public int BirthYear;

		public int Jersey;

		public int InjuryRisk;

		public int ReturnDay;

		// Read-only compatibility with old XML. A letter is a club fact (Letter64).
		[System.Web.Script.Serialization.ScriptIgnore] public int Leadership;
		public bool ShouldSerializeLeadership() => false;

		public int Discipline;

		public int Teamwork;

		public int FightTendency;

		public bool Known;

		public bool Signed;

		public int[] Attributes;

		public double[] Familiarity;

		public int ClubEntryDay = -1;

		public List<int> AppearanceDays = new List<int>();

		[XmlIgnore] public double Morale = 50.0;

		public int TrustOwner = 50;

		public int TrustCoach = 50;

		public int ReviewFrom = -1;

		public string RoleReview;

		public int FaceoffRating;

		public int OpeningCommercial;

		public bool OpeningExempt;

		public int TrainingFocus = -1;

		[XmlAttribute]
		public int HeightCm;

		[XmlAttribute]
		public int BaseWeightKg;

		[XmlAttribute]
		public int LowLoadDays;

		[XmlAttribute]
		public double MuscleChangeKg;

		[XmlAttribute]
		public double FatChangeKg;

		[System.Web.Script.Serialization.ScriptIgnore] public int NaturalFitness;

		public int PeakAge;

		public int HockeySense;

		public int RecoveryLoss;

		public int RehabDays;

		public bool Retired;

		public int StartingMarketRating;

		public int StartingMarketWage;

		public int MarketAdjustmentAtSigning;

		public int Contact = 45;

		public int Roughness = 30;

		public double ClockGap;

		public double RoadFatigue;

		public SeasonStart Opening;

		[XmlIgnore]
		public bool InSystem
		{
			get
			{
				return AffiliateId != 0;
			}
		}

		internal bool CanGoDirect
		{
			get
			{
				if (!TwoWay)
				{
					return JuniorRights;
				}
				return true;
			}
		}

		internal string Kind
		{
			get
			{
				if (!CanGoDirect)
				{
					return "Односторонний";
				}
				return "Двусторонний";
			}
		}

		public int FoulRisk
		{
			get
			{
				return Math.Max(5, Math.Min(95, (int)(1.08 * (double)(100 - Discipline) + 0.3 * (double)Roughness + 0.12 * (double)FightTendency)));
			}
		}

		internal double WeightKg
		{
			get
			{
				return (double)BaseWeightKg + MuscleChangeKg + FatChangeKg;
			}
		}

		internal bool HasMeasurements
		{
			get
			{
				if(Detailed341)return VerifiedSize41;
				if(VerifiedSize41)return true;
				if (!AgentData.Rows.ContainsKey(Id ?? "") && !(Id ?? "").StartsWith("vhl"))
				{
					return Measurements.Profiles.ContainsKey(ForeignQuota.Key(this) ?? "");
				}
				return true;
			}
		}

		internal BodyEffect Body
		{
			get
			{
				return new BodyEffect(this);
			}
		}

		internal static int ReferencePeak344(string position) => position == "Вратарь" ? 27 : position == "Защитник" ? 26 : 25;
		internal int PositionPeak344 => ReferencePeak344(Position);
		internal string PeakBand344 => "Ориентир пика для амплуа · " + PositionPeak344 + " лет";

		internal int PhysicalPeak
		{
			get
			{
				return PeakAge + (NaturalFitness - 72) / 8;
			}
		}

		internal int Origin
		{
			get
			{
				if (LocationClub >= 0)
				{
					return LocationClub;
				}
				return Team;
			}
		}

		public int FormTier()
		{
			if (!(Rhythm < 25.0))
			{
				if (!(Rhythm < 43.0))
				{
					if (!(Rhythm < 60.0))
					{
						if (!(Rhythm < 80.0))
						{
							return 4;
						}
						return 3;
					}
					return 2;
				}
				return 1;
			}
			return 0;
		}

		public double Efficiency(double travel = 0.0, double? projectedGap = null)
		{
			return Development33.Form(Rhythm) * (1.0 - ClockPenalty(projectedGap ?? ClockGap)) * (1.0 - 0.0015 * Math.Min(100.0, Fatigue + travel)) * (1.0 - 0.004 * (double)Math.Min(21, RehabDays));
		}

		internal void PreparePhysique()
		{
			if (HeightCm <= 0 || BaseWeightKg <= 0)
			{
				string[] value;
				if (Measurements.Profiles.TryGetValue(ForeignQuota.Key(this) ?? "", out value))
				{
					HeightCm = int.Parse(value[2]);
					BaseWeightKg = int.Parse(value[3]);
				}
				else
				{
					var frame = new Frame9(this, OverseasFrame9 || !string.IsNullOrEmpty(NhlId82));
					double age = BodyYear9>0 ? Age9(new DateTime(BodyYear9,8,1)) :
						BirthYear>0 ? Measurements.Bound(2026-BirthYear,16,30) : 25;
					if(HeightCm<=0) HeightCm=frame.Height(age);
					if(BaseWeightKg<=0) BaseWeightKg=frame.Weight(age);
				}
			}
		}

		internal void ConditionBody(bool played, bool injured, int load)
		{
			int num;
			if (!injured)
			{
				if (!played)
				{
					switch (load)
					{
					case 1:
						num = ((Rhythm < 43.0) ? 1 : 0);
						break;
					default:
						num = 0;
						break;
					case 0:
						num = 1;
						break;
					}
				}
				else
				{
					num = 0;
				}
			}
			else
			{
				num = 1;
			}
			bool flag = (byte)num != 0;
			LowLoadDays = (flag ? Math.Min(120, LowLoadDays + 1) : Math.Max(0, LowLoadDays - (played ? 5 : 3)));
			double num2 = Measurements.Bound((double)(NaturalFitness - 70) / 40.0, -0.8, 0.7);
			double fatChangeKg = FatChangeKg;
			double muscleChangeKg = MuscleChangeKg;
			if (flag)
			{
				if (LowLoadDays <= 9 || (!injured && Rhythm >= 43.0))
				{
					return;
				}
				double num3 = (1.0 - 0.32 * num2) * (1.0 + (double)(Health.Risk(Id + "idle") - 50) * 0.009);
				double num4 = (injured ? 1.0 : ((load == 0) ? 0.86 : 0.4)) * num3;
				fatChangeKg += 0.037 * num4 * (1.0 - fatChangeKg / 5.0);
				muscleChangeKg -= 0.014 * num4 * Math.Max(0.0, 1.0 + muscleChangeKg / 2.0);
			}
			else
			{
				bool flag2 = Position != "Вратарь" && TrainingFocus == 5;
				double num5;
				if (!played)
				{
					switch (load)
					{
					default:
						num5 = 0.5;
						break;
					case 2:
						num5 = 1.0;
						break;
					case 3:
						num5 = 1.18;
						break;
					}
				}
				else
				{
					num5 = 1.0;
				}
				double num6 = num5 * ((Fatigue > 70.0) ? 0.55 : 1.0) * ((RehabDays > 0) ? 0.6 : 1.0);
				fatChangeKg -= num6 * ((TrainingFocus == 0) ? 0.043 : 0.032) * (1.0 + 0.18 * num2);
				double num7 = (flag2 ? 2.8 : 0.65);
				muscleChangeKg = ((muscleChangeKg < 0.0) ? (muscleChangeKg + num6 * 0.025 * (1.0 + 0.2 * num2)) : ((!(muscleChangeKg < num7)) ? (muscleChangeKg - 0.002 * num6 * (muscleChangeKg - num7)) : (muscleChangeKg + num6 * (flag2 ? 0.014 : 0.004) * (1.0 - muscleChangeKg / num7))));
			}
			FatChangeKg = Math.Round(Measurements.Bound(fatChangeKg, 0.0, 5.0), 4);
			MuscleChangeKg = Math.Round(Measurements.Bound(muscleChangeKg, -2.0, 2.8), 4);
			if (Id == Mammoth9.Id)
			{
				FatChangeKg = Math.Round(Math.Max(0, Math.Min(FatChangeKg, 105 - BaseWeightKg - MuscleChangeKg)), 4);
				MuscleChangeKg = Math.Round(Measurements.Bound(MuscleChangeKg, 90 - BaseWeightKg - FatChangeKg, 105 - BaseWeightKg - FatChangeKg), 4);
			}
		}

		internal string MeasurementsText()
		{
			PreparePhysique();
			return HeightCm + " см  ·  " + WeightKg.ToString("0.#") + " кг (" + BodyLabel9 + ")";
		}

		internal static string SignedBody(double kg)
		{
			if (!(Math.Abs(kg) < 0.05))
			{
				return kg.ToString("+0.0;−0.0;0");
			}
			return "0";
		}

		internal string BodyReport()
		{
			BodyEffect body = Body;
			return BodyHistory9()+"\r\nФизическая форма  ·  база " + BaseWeightKg + " кг  →  сейчас " + WeightKg.ToString("F1") + " кг\r\nМодель карьеры  ·  мышцы " + SignedBody(MuscleChangeKg) + " кг  ·  жир " + SignedBody(FatChangeKg) + " кг\r\nВ матче  ·  " + ((Position == "Вратарь") ? "перемещение " : "катание ") + SignedBody(body.Skating) + ((Position == "Вратарь") ? "  ·  игра вблизи " : "  ·  борьба ") + SignedBody(body.Strength) + ((Position == "Вратарь") ? ("  ·  перекрытие ворот " + SignedBody(body.Coverage)) : ("  ·  досягаемость " + SignedBody(body.Reach * 100.0) + " см")) + "  ·  усталость " + SignedBody(100.0 * (body.Load - 1.0)) + "%\r\n" + ((LowLoadDays > 9) ? "Долгий простой. После допуска возвращайте нагрузку постепенно." : ("Регулярная нагрузка поддерживает форму. " + ((Position == "Вратарь") ? "Акцент на перемещении ускоряет возврат веса." : "Акцент на силовой борьбе помогает набрать мышцы.")));
		}

		internal int AgeIn(int year)
		{
			return year - ((BirthYear > 0) ? BirthYear : (2026 - (21 + Health.Risk(Id) % 12)));
		}

		// The birthday is used only for display. Career years, draft cutoffs and
		// historical ages retain their own season conventions.
		private int AgeOn344(DateTime date, out string basis)
		{
			if (Opening8.Birthday(this, out var birth) || Career.BirthVhl344(this, out birth))
			{
				basis = "";
				return date.Year - birth.Year - (date < birth.AddYears(date.Year - birth.Year) ? 1 : 0);
			}
			int start = Profile31?.Origin341?.StartAge343 ?? 0;
			if (start > 0)
			{
				int year = date.Month < 8 ? date.Year - 1 : date.Year;
				basis = date.Month == 8 && date.Day == 1 ? "" : " на 01.08." + year;
				return start + year - 2026;
			}
			if(BirthMD9>0 && BirthYear>0){basis=ModelBirth9?" · дата модельная":" · по дате рождения";return (int)Age9(date);}
			basis = BirthYear > 0 ? " в " + date.Year + " г." : " по модели";
			return AgeIn(date.Year);
		}

		internal int DisplayAge344(DateTime date) => AgeOn344(date, out _);
		internal string AgeText344(DateTime date)
		{
			int age = AgeOn344(date, out string basis);
			if (Id == Mammoth9.Id && BirthMD9 > 0)
				basis = " · " + new DateTime(BirthYear, BirthMD9 / 100, BirthMD9 % 100).ToString("d MMMM", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
			return SkillGuideV2.AgeText(age) + basis;
		}

		internal void PrepareDevelopment()
		{
			if (NaturalFitness <= 0)
			{
				int num = ((Position == "Вратарь") ? Attributes[0] : ((Attributes[0] + Attributes[5]) / 2));
				NaturalFitness = Math.Max(36, Math.Min(97, num + (Health.Risk(Id + "fitness") - 50) / 3));
				if(PeakSpan9<=0 || PeakAge<=0)PeakAge = PositionPeak344;
				HockeySense = Attributes[4];
			}
		}

		internal double AgingRate(int year, int index)
		{
			PrepareDevelopment();
			return Development33.Rate(this,year,Skills31.Main(Position=="Вратарь",index));
		}

		internal bool CanTrainSkill(int year, int index)
		{
			return AgingRate(year, index) > -0.8;
		}

		internal double GapAt(int venue)
		{
			if (venue < 0 || Origin < 0)
			{
				return ClockGap;
			}
			return ClockGap + (double)Arena.All[venue].Zone - (double)Arena.All[Origin].Zone;
		}

		internal double EfficiencyAt(int venue)
		{
			return Efficiency(Career.Trip(this, venue), GapAt(venue));
		}

		internal double ActionFit(int venue)
		{
			double num = Efficiency(0.0 - Math.Min(Fatigue, RoadFatigue), 0.0);
			return num + 0.2 * (EfficiencyAt(venue) - num);
		}

		internal static double ClockPenalty(double gap)
		{
			return Math.Min(0.023, Math.Abs(gap) * 0.0026);
		}

		internal void Relocate(int venue)
		{
			double num = Math.Min(100.0 - Fatigue, Career.Trip(this, venue));
			RoadFatigue = Math.Min(Fatigue, RoadFatigue) + num;
			Fatigue += num;
			ClockGap = GapAt(venue);
			LocationClub = venue;
		}

		internal void Acclimate()
		{
			RoadFatigue = Math.Max(0.0, RoadFatigue - 8.0);
			ClockGap = (double)Math.Sign(ClockGap) * Math.Max(0.0, Math.Abs(ClockGap) - 1.0);
		}

		internal string JetLagText()
		{
			if (!(Math.Abs(ClockGap) < 0.01))
			{
				return Math.Abs(ClockGap).ToString("0.#") + " ч · −" + ClockPenalty(ClockGap).ToString("P1");
			}
			return "Адаптирован";
		}
	}
}
