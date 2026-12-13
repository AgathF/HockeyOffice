using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
	internal static class BenchReport
	{
		public static string Text(PeriodGame match, int side)
		{
			if (match.BenchVersion == 0)
			{
				return "В этом протоколе версии 0.11 время смен не записывалось.";
			}
			MatchPlayer[] array = match.Squad.Where((MatchPlayer x) => x.Side == side).ToArray();
			StringBuilder stringBuilder = new StringBuilder();
			int num = match.TeamAt(side);
			stringBuilder.AppendLine(ClubStaff.Approach(match.LiveModel ? match.BenchProfile[side] : num));
			if (match.ClockSeconds > 0)
			{
				stringBuilder.AppendLine(string.Format("Голы ББ: {0}. Удаления соперника: {1}. Время ББ: {2}. Удаления своей команды: {3}.", match.PowerGoals[side], match.Penalties[1 - side], MatchPlayer.Clock(match.PowerSeconds[side]), match.Penalties[side]));
			}
			if(match.Units418!=null) stringBuilder.AppendLine(match.UnitReport418(side));
			else for (int num2 = 0; num2 < 2; num2++)
			{
				bool flag = num2 == 0;
				int num3 = ((flag && match.UnitMovement && match.Systems[side] != 2) ? 1 : 2);
				int num4 = (flag ? (5 - num3) : 2);
				MatchPlayer[] source = ShiftRotation.SpecialOrder(array.Where((MatchPlayer p) => !p.Goalie && !p.Defender), flag);
				MatchPlayer[] source2 = ShiftRotation.SpecialOrder(array.Where((MatchPlayer p) => p.Defender), flag);
				for (int num5 = 0; num5 < 2; num5++)
				{
					IEnumerable<MatchPlayer> source3 = source.Skip(num5 * num4).Take(num4).Concat(source2.Skip(num5 * num3).Take(num3));
					stringBuilder.AppendLine((flag ? "ББ " : "БМ ") + (num5 + 1) + "   " + string.Join(", ", source3.Select((MatchPlayer p) => p.Name)));
				}
			}
			stringBuilder.AppendLine();
			MatchPlayer[] array2 = array;
			foreach (MatchPlayer matchPlayer in array2)
			{
				string text = (matchPlayer.Goalie ? "Вратарь" : (matchPlayer.Defender ? ("Пара " + (matchPlayer.Order / 2 + 1)) : ("Тройка " + (matchPlayer.Order / 3 + 1))));
				string text2 = ((match.ClockSeconds == 0) ? "" : ("    " + MatchPlayer.Clock(matchPlayer.IceSeconds) + (matchPlayer.Goalie ? "" : ("    ББ " + MatchPlayer.Clock(matchPlayer.PowerSeconds) + "    БМ " + MatchPlayer.Clock(matchPlayer.KillSeconds)))));
				stringBuilder.AppendLine(text + "   " + matchPlayer.Name + text2);
			}
			return stringBuilder.ToString();
		}
	}
}
