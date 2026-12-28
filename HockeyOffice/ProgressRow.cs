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
        internal Point428 First428,Last428;
        internal decimal? Change428=>First428.Unit==Last428.Unit && First428.Day<Last428.Day?Last428.Value-First428.Value:null;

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
			if(!First428.Value.HasValue || !Last428.Value.HasValue || Nhl82.Is(c.Club) || First428.Day!=Start.Day || Start.Team!=c.Club || Start.Source=="По стартовой базе")
                return P.Name+"  ·  "+P.Position+"  ·  с "+c.DateOf(First428.Day)+"\r\n"+
                    "Рейтинг "+First428.At(0)+" → "+Last428.At(0)+"    /    "+
                    (Nhl82.Is(c.Club)?"Обменная ценность, баллы":"Оценочная стоимость, млн ₽")+"    "+
                    (First428.Value?.ToString("0.#")??"—")+" → "+(Last428.Value?.ToString("0.#")??"—")+"\r\n"+
                    "Оклад за сезон · "+c.MarketPay14(P)+"    /    "+Point428.PriceChange(First428,Last428);
            string text = ((Start.Team < 0) ? "Свободный агент" : Hockey.Clubs[Start.Team]);
			string[] source = (from i in Enumerable.Range(0, 6)
				select Labels[i] + " " + Last9[i] + (Math.Abs(Change(i))<3?"":Change(i)>0?" ↑":" ↓")).ToArray();
			return P.Name + "  ·  " + P.Position + "  ·  " + Start.Source + " " + c.DateOf(Start.Day) + "  ·  " + text + "\r\n" + string.Join("    ·    ", source.Take(3)) + "\r\n" + string.Join("    ·    ", source.Skip(3)) + "\r\nРыночная зарплата " + Start.MarketWage + " → " + Market + " (" + Signed(MarketDelta) + ") млн ₽/год    ·    По контракту " + (Start.Team<0 ? "—" : Start.Team==c.Club ? Start.Wage.ToString() : "н/д") + " → " + c.VisibleWage41(P) + " млн ₽/год\r\nВес с " + c.DateOf(Start.BodyDay) + "   ·   " + Start.WeightKg.ToString("F1") + " → " + P.WeightKg.ToString("F1") + " кг    ·    Мышцы " + Player.SignedBody(MuscleDelta) + " кг    ·    Жир " + Player.SignedBody(FatDelta) + " кг\r\nЦена перехода " + ((Start.Team < 0) ? "свободный агент" : Start.Fee.ToString()) + " → " + Fee + " млн ₽. Влияют результаты, срок договора и доступность замены.";
		}
	}
}
