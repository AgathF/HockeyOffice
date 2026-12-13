using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal class ShiftRotation
	{
		private readonly MatchPlayer[][] groups;

		private readonly MatchPlayer[][] power;

		private readonly MatchPlayer[][] kill;

		private readonly int team;

		private readonly int attackFrom;

		private readonly int defendFrom;

		public readonly double AverageAttack;

		public readonly double AverageDefence;

		private string lastBox;

		private string lastSecondBox;

		private int lastMissing;

		private bool lastFourForwards;

		private int lastShift = -1;

		private int nextReturn = int.MaxValue;

		private int lastStrength;

		private int lastLead;

		private MatchPlayer[] current;

		public double Attack;

		public double Defence;

		private static readonly int[] TopHeavy = new int[8] { 0, 1, 2, 0, 1, 3, 0, 2 };

		private static readonly int[] Balanced = new int[8] { 0, 1, 2, 3, 0, 1, 2, 3 };

		private static readonly int[] AttackLate = new int[8] { 0, 1, 0, 2, 1, 0, 3, 1 };

		private static readonly int[] DefendLate = new int[8] { 2, 0, 1, 2, 3, 0, 2, 1 };

		public static MatchPlayer[] SpecialOrder(IEnumerable<MatchPlayer> pool, bool powerPlay)
		{
			return pool.OrderByDescending((MatchPlayer p) => (!powerPlay) ? p.KillSkill : p.PowerSkill).ThenBy((MatchPlayer p) => p.Id, StringComparer.Ordinal).ToArray();
		}

		public ShiftRotation(MatchPlayer[] skaters, int club, int style = 0, int skill = 0, int flex = 75)
		{
			team = club;
			int num = ((skill > 0) ? Math.Max(-135, Math.Min(135, 3 * (skill - 75) + 2 * (flex - 75))) : 0);
			int num2 = 3000 - num;
			int num3;
			switch (style)
			{
			default:
				num3 = 0;
				break;
			case 3:
				num3 = -60;
				break;
			case 1:
				num3 = 45;
				break;
			case 2:
				num3 = 120;
				break;
			}
			attackFrom = num2 - num3;
			int num4 = 3000 - num;
			int num5;
			switch (style)
			{
			default:
				num5 = 0;
				break;
			case 2:
				num5 = -90;
				break;
			case 3:
				num5 = 135;
				break;
			}
			defendFrom = num4 - num5;
			groups = new MatchPlayer[2][]
			{
				(from p in skaters
					where !p.Defender
					orderby p.Order
					select p).ToArray(),
				(from p in skaters
					where p.Defender
					orderby p.Order
					select p).ToArray()
			};
			power = groups.Select((MatchPlayer[] group) => SpecialOrder(group, true)).ToArray();
			kill = groups.Select((MatchPlayer[] group) => SpecialOrder(group, false)).ToArray();
			AverageAttack = skaters.Average((MatchPlayer p) => p.AttackSkill);
			AverageDefence = skaters.Average((MatchPlayer p) => p.DefenceSkill);
		}

		private static void AddGroup(int time, List<MatchPlayer> line, MatchPlayer[] pool, int start, int take, string box, string secondBox)
		{
			int count = line.Count;
			for (int i = 0; i < pool.Length; i++)
			{
				if (line.Count - count >= take)
				{
					break;
				}
				MatchPlayer matchPlayer = pool[(start + i) % pool.Length];
				if (!matchPlayer.Dismissed && matchPlayer.FightUntil <= time && matchPlayer.Id != box && matchPlayer.Id != secondBox)
				{
					line.Add(matchPlayer);
				}
			}
		}

		public MatchPlayer[] OnIce(int time, int lead, int strength, string box, string secondBox = null, int missing = -1, bool fourForwards = false)
		{
			int num = time / 45;
			int num2 = ((time >= ((lead < 0) ? attackFrom : defendFrom)) ? Math.Sign(lead) : 0);
			if (missing < 0)
			{
				missing = ((strength < 0) ? 1 : 0);
			}
			if (time < nextReturn && fourForwards == lastFourForwards && secondBox == lastSecondBox && missing == lastMissing && num == lastShift && num2 == lastLead && strength == lastStrength && box == lastBox && !current.Any((MatchPlayer p) => p.Dismissed || p.FightUntil > time))
			{
				return current;
			}
			// An expiring penalty changes the pool even inside one 45-second shift.
			nextReturn = int.MaxValue;
			foreach (var group in groups)
				foreach (var skater in group)
					if (skater.FightUntil > time) nextReturn = Math.Min(nextReturn, skater.FightUntil);
			lastFourForwards = fourForwards;
			lastSecondBox = secondBox;
			lastMissing = missing;
			lastShift = num;
			lastLead = num2;
			lastStrength = strength;
			lastBox = box;
			int[] array = ((num2 < 0) ? AttackLate : ((num2 > 0) ? DefendLate : ((team == 0) ? TopHeavy : Balanced)));
			List<MatchPlayer> list = new List<MatchPlayer>(5);
			int num3 = ((strength > 0 && fourForwards) ? 1 : 2);
			int num4 = 5 - missing - num3;
			MatchPlayer[][] array2 = ((strength > 0) ? power : ((strength < 0) ? kill : groups));
			int num5 = num + ((team == 1) ? 1 : 0);
			int num6 = ((strength == 0) ? array[num5 % array.Length] : (num5 % 2));
			int num7 = ((strength == 0) ? (num5 % 3) : (num5 % 2));
			AddGroup(time, list, array2[0], num6 * num4, num4, box, secondBox);
			AddGroup(time, list, array2[1], num7 * num3, num3, box, secondBox);
			MatchPlayer[][] array3 = array2;
			foreach (MatchPlayer[] array4 in array3)
			{
				if (list.Count >= num4 + num3)
				{
					break;
				}
				MatchPlayer[] array5 = array4;
				foreach (MatchPlayer matchPlayer in array5)
				{
					if (!matchPlayer.Dismissed && matchPlayer.FightUntil <= time && matchPlayer.Id != box && matchPlayer.Id != secondBox && !list.Contains(matchPlayer))
					{
						list.Add(matchPlayer);
					}
					if (list.Count >= num4 + num3)
					{
						break;
					}
				}
			}
			current = list.ToArray();
			Attack = current.Select((MatchPlayer p) => p.AttackSkill).DefaultIfEmpty(AverageAttack).Average();
			Defence = current.Select((MatchPlayer p) => p.DefenceSkill).DefaultIfEmpty(AverageDefence).Average();
			return current;
		}
	}
}
