using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Globalization;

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
            var first = games.FirstOrDefault(g => g.SavedCoachRows != null || g.LiveImpact != null);
            string[][] rows;
            if (first == null)
            {
                // Older saves and independent full-season calculations.
                var all = new Accumulator();
                foreach (var m in games) all.Add(m);
                rows = all.Rows;
            }
            else rows = first.SavedCoachRows ?? first.LiveImpact.Rows;

            if (invariant) return rows;
            string separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
            return rows.Select(row => new[] { row[0], row[1], row[2].Replace(".", separator) });
        }

        // Preserve the exact order of the original floating-point sums. Even a
        // coach who didn't play today can be affected by the new league baseline.
        internal sealed class Accumulator
        {
            private readonly Dictionary<int, Sample> league = new Dictionary<int, Sample>();
            private readonly Dictionary<string, Dictionary<int, Sample>> byCoach = new Dictionary<string, Dictionary<int, Sample>>();
            private string[][] cached;
            private byte[] compressed;
            internal int RegularGames { get; private set; }
            internal string[][] Rows { get { return cached ?? (cached = Evaluate().ToArray()); } }

            internal void Add(PeriodGame item)
            {
                if (item.Stage != 1) return;
                RegularGames++;
                compressed = null;
                if (item.Forfeit || item.Period != 3 || item.MatchCoaches == null || item.FrameCount < 720) return;
                cached = null;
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
                                At(league, num10).Add(x);
                                Dictionary<int, Sample> value;
                                if (!byCoach.TryGetValue(text, out value))
                                {
                                    byCoach.Add(text, value = new Dictionary<int, Sample>());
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

            private IEnumerable<string[]> Evaluate()
            {
                var culture = CultureInfo.InvariantCulture;
                List<Tuple<string, double, double>> list = new List<Tuple<string, double, double>>();
                foreach (KeyValuePair<string, Dictionary<int, Sample>> item3 in byCoach)
                {
                    int num11 = 0;
                    double num12 = 0.0;
                    foreach (KeyValuePair<int, Sample> item4 in item3.Value)
                    {
                        Sample value2 = item4.Value;
                        Sample sample = league[item4.Key];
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

            private static void Put(BinaryWriter w, Dictionary<int, Sample> bins)
            {
                w.Write(bins.Count);
                foreach (var pair in bins)
                {
                    w.Write((byte)pair.Key);
                    w.Write(pair.Value.Frames);
                    w.Write(pair.Value.Xg);
                }
            }

            private static void Get(BinaryReader r, Dictionary<int, Sample> bins)
            {
                int count = r.ReadInt32();
                if ((uint)count > 162) throw Invalid();
                for (int i = 0; i < count; ++i)
                {
                    int key = r.ReadByte(), frames = r.ReadInt32();
                    double xg = r.ReadDouble();
                    if (key >= 162 || bins.ContainsKey(key) || frames < 1 ||
                        double.IsInfinity(xg) || double.IsNaN(xg)) throw Invalid();
                    bins.Add(key, new Sample { Frames = frames, Xg = xg });
                }
            }

            private static InvalidDataException Invalid()
            {
                return new InvalidDataException("Повреждена статистика тренеров.");
            }

            internal byte[] Pack()
            {
                if (compressed != null) return compressed;
                using (var buffer = new MemoryStream())
                {
                    using (var d = new DeflateStream(buffer, CompressionLevel.Fastest, true))
                    using (var w = new BinaryWriter(d))
                    {
                        w.Write(RegularGames);
                        Put(w, league);
                        w.Write(byCoach.Count);
                        foreach (var coach in byCoach)
                        {
                            w.Write(coach.Key);
                            Put(w, coach.Value);
                        }
                    }
                    return compressed = buffer.ToArray();
                }
            }

            internal static Accumulator Unpack(byte[] bytes, int expected)
            {
                var a = new Accumulator();
                using (var buffer = new MemoryStream(bytes, false))
                using (var d = new DeflateStream(buffer, CompressionMode.Decompress))
                using (var r = new BinaryReader(d))
                {
                    if (r.ReadInt32() != expected) throw Invalid();
                    a.RegularGames = expected;
                    Get(r, a.league);
                    int n = r.ReadInt32();
                    if ((uint)n > 1024) throw Invalid();
                    var totals = new int[162];
                    for (int i = 0; i < n; ++i)
                    {
                        string coach = r.ReadString();
                        if (coach.Length == 0 || coach.Length > 4096 || a.byCoach.ContainsKey(coach)) throw Invalid();
                        var bins = new Dictionary<int, Sample>();
                        Get(r, bins);
                        foreach (var pair in bins)
                        {
                            if (!a.league.ContainsKey(pair.Key)) throw Invalid();
                            totals[pair.Key] = checked(totals[pair.Key] + pair.Value.Frames);
                        }
                        a.byCoach.Add(coach, bins);
                    }
                    if (a.league.Any(p => totals[p.Key] != p.Value.Frames) || d.ReadByte() != -1) throw Invalid();
                }
                a.compressed = bytes;
                return a;
            }
        }
    }
}
