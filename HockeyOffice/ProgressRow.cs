using System;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class ProgressRow
	{
		internal Player P;
		internal string CurrentBand9,StartBand9;
		internal int[] Last9,Initial9;
		internal int EstimateChange9;

		internal SeasonStart Start;

		internal int Fee;

		internal int Market;

		internal double WeightDelta
		{
			get
			{
				return Math.Round(P.WeightKg - Start.WeightKg, 1);
			}
		}

		internal double MuscleDelta
		{
			get
			{
				return Math.Round(P.MuscleChangeKg - Start.MuscleKg, 1);
			}
		}

		internal double FatDelta
		{
			get
			{
				return Math.Round(P.FatChangeKg - Start.FatKg, 1);
			}
		}

		internal bool BodyChanged
		{
			get
			{
				if (WeightDelta == 0.0 && MuscleDelta == 0.0)
				{
					return FatDelta != 0.0;
				}
				return true;
			}
		}

		internal int RatingDelta
		{
			get
			{
				return EstimateChange9;
			}
		}

		internal int? FeeDelta
		{
			get
			{
				if (Start.Team >= 0)
				{
					return Fee - Start.Fee;
				}
				return null;
			}
		}

		internal int MarketDelta
		{
			get
			{
				return Market - Start.MarketWage;
			}
		}

		internal int Gain
		{
			get
			{
				return Last9.Sum() - Initial9.Sum();
			}
		}

		internal string[] Labels
		{
			get
			{
				if (!(P.Position == "Вратарь"))
				{
					return Hockey.Skills;
				}
				return Hockey.GoalieSkills;
			}
		}

		internal string KeyChange
		{
			get
			{
				int num = (from k in Enumerable.Range(0, 6)
					orderby Math.Abs(Change(k)) descending, Change(k) descending
					select k).First();
				if (Change(num) != 0)
				{
					return Labels[num] + " " + Signed(Change(num));
				}
				return "—";
			}
		}

		internal int Change(int index)
		{
			return Last9[index] - Initial9[index];
		}

		internal static string Signed(int value)
		{
			return value.ToString("+0;−0;0");
		}

		internal string Detail(Career c)
		{
			string text = ((Start.Team < 0) ? "Свободный агент" : Hockey.Clubs[Start.Team]);
			string[] source = (from i in Enumerable.Range(0, 6)
				select Labels[i] + " " + c.Skill(P,i) + (Math.Abs(Change(i))<3?"":Change(i)>0?" ↑":" ↓")).ToArray();
			return P.Name + "  ·  " + P.Position + "  ·  " + Start.Source + " " + c.DateOf(Start.Day) + "  ·  " + text + "\r\n" + string.Join("    ·    ", source.Take(3)) + "\r\n" + string.Join("    ·    ", source.Skip(3)) + "\r\nРыночная зарплата " + Start.MarketWage + " → " + Market + " (" + Signed(MarketDelta) + ") млн ₽/год    ·    По контракту " + (Start.Team<0 ? "—" : Start.Team==c.Club ? Start.Wage.ToString() : "н/д") + " → " + c.VisibleWage41(P) + " млн ₽/год\r\nВес с " + c.DateOf(Start.BodyDay) + "   ·   " + Start.WeightKg.ToString("F1") + " → " + P.WeightKg.ToString("F1") + " кг    ·    Мышцы " + Player.SignedBody(MuscleDelta) + " кг    ·    Жир " + Player.SignedBody(FatDelta) + " кг\r\nЦена перехода " + ((Start.Team < 0) ? "свободный агент" : Start.Fee.ToString()) + " → " + Fee + " млн ₽. Влияют результаты, срок договора и доступность замены.";
		}
	}
}
