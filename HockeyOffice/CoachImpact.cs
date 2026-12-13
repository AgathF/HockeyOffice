using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class CoachImpact
	{
		private sealed class Sample
		{
			public int Frames;

			public double Xg;

			public void Add(double x)
			{
				Frames++;
				Xg += x;
			}
		}

		private static Sample At(Dictionary<int, Sample> samples, int key)
		{
			Sample value;
			if (!samples.TryGetValue(key, out value))
			{
				samples.Add(key, value = new Sample());
			}
			return value;
		}

		internal static IEnumerable<string[]> Rows(IEnumerable<PeriodGame> games, bool invariant = false)
		{
			var previous = games.FirstOrDefault(g => g.SavedCoachRows != null);
            var culture = invariant ? System.Globalization.CultureInfo.InvariantCulture : System.Globalization.CultureInfo.CurrentCulture;
            if (previous != null)
                return previous.SavedCoachRows.Select(row => new[] { row[0], row[1],
                    row[2].Replace(".", culture.NumberFormat.NumberDecimalSeparator) });
			Dictionary<int, Sample> dictionary = new Dictionary<int, Sample>();
			Dictionary<string, Dictionary<int, Sample>> dictionary2 = new Dictionary<string, Dictionary<int, Sample>>();
			foreach (PeriodGame item in games.Where((PeriodGame g) => g.Stage == 1 && !g.Forfeit && g.Period == 3 && g.MatchCoaches != null && g.FrameCount >= 720))
			{
				bool framesParked = item.FramesParked;
				try
				{
					ILookup<int, LocatedShot> lookup = item.ShotLog.Where((LocatedShot s) => s.Second > 0 && s.Second <= 3600).ToLookup((LocatedShot s) => (s.Second - 1) / 5);
					int num = 0;
					for (int num2 = 0; num2 < 720; num2++)
					{
						if (num2 % 240 == 0)
						{
							num += lookup[num2].Where((LocatedShot s) => s.Goal).Sum((LocatedShot s) => (s.Side == 0) ? 1 : (-1));
							continue;
						}
						int[] array = new int[2];
						double[] array2 = new double[2];
						double[] array3 = new double[2];
						for (int num3 = 0; num3 < 2; num3++)
						{
							for (int num4 = 0; num4 < 5; num4++)
							{
								int num5 = item.FrameValue(num2 - 1, 12 + 18 * num3 + num4 * 3);
								if (num5 != 255)
								{
									MatchPlayer matchPlayer = item.Squad[num5];
									array[num3]++;
									array2[num3] += (matchPlayer.AttackSkill + matchPlayer.DefenceSkill) * 0.5;
								}
							}
						}
						if (array.Min() == 0)
						{
							continue;
						}
						foreach (LocatedShot item2 in lookup[num2])
						{
							array3[item2.Side] += item2.Chance;
						}
						for (int num6 = 0; num6 < 2; num6++)
						{
							string text = item.MatchCoaches[num6];
							if (!string.IsNullOrEmpty(text))
							{
								int num7 = 1 - num6;
								double num8 = array2[num6] / (double)array[num6] - array2[num7] / (double)array[num7];
								double num9 = (double)(int)item.FrameValue(num2 - 1, 0) / 4.0;
								if (num6 == 1)
								{
									num9 = 60.0 - num9;
								}
								int num10 = num6 * 3 + ((!(num9 < 18.0)) ? ((!(num9 > 42.0)) ? 1 : 2) : 0);
								num10 = num10 * 3 + Math.Sign(array[num6] - array[num7]) + 1;
								num10 = num10 * 3 + Math.Sign((num6 == 0) ? num : (-num)) + 1;
								num10 = num10 * 3 + ((!(num8 < -3.0)) ? ((!(num8 > 3.0)) ? 1 : 2) : 0);
								double x = array3[num6] - array3[num7];
								At(dictionary, num10).Add(x);
								Dictionary<int, Sample> value;
								if (!dictionary2.TryGetValue(text, out value))
								{
									dictionary2.Add(text, value = new Dictionary<int, Sample>());
								}
								At(value, num10).Add(x);
							}
						}
						num += lookup[num2].Where((LocatedShot s) => s.Goal).Sum((LocatedShot s) => (s.Side == 0) ? 1 : (-1));
					}
				}
				finally
				{
					if (framesParked)
					{
						item.ParkReplay();
					}
				}
			}
			List<Tuple<string, double, double>> list = new List<Tuple<string, double, double>>();
			foreach (KeyValuePair<string, Dictionary<int, Sample>> item3 in dictionary2)
			{
				int num11 = 0;
				double num12 = 0.0;
				foreach (KeyValuePair<int, Sample> item4 in item3.Value)
				{
					Sample value2 = item4.Value;
					Sample sample = dictionary[item4.Key];
					int num13 = sample.Frames - value2.Frames;
					if (num13 != 0)
					{
						num11 += value2.Frames;
						num12 += value2.Xg - (double)value2.Frames * (sample.Xg - value2.Xg) / (double)num13;
					}
				}
				if (num11 > 0)
				{
					list.Add(Tuple.Create(item3.Key, (double)num11 / 12.0, 720.0 * num12 / (double)(num11 + 2160)));
				}
			}
			return from r in list
				orderby r.Item3 descending
				select new string[3]
				{
					r.Item1,
					r.Item2.ToString("F0", culture),
					r.Item3.ToString("+0.00;-0.00;0.00", culture)
				};
		}
	}
}
