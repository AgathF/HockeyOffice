using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HockeyOffice
{
	internal static class LeagueData
	{
		internal static readonly string[][] Teams = ReadRows("LeagueClubs.csv");

		private static readonly Dictionary<string, string[]> Evidence = ReadRows("PlayerEvidence.csv").ToDictionary((string[] r) => r[0]);

		// Season totals are observations at the end of a completed season.
        // Undated evidence and notes cannot establish what was known at opening.
        internal static bool Observed341(string name,string[] row,DateTime asOf)
        {
            if(name=="PlayerContext.csv" || name=="PlayerEvidence.csv") return false;
            if(name!="LeagueSkillInputs.csv" && name!="PlayerRates.csv") return true;
            int season;
            return row.Length>1 && int.TryParse(row[1],out season) && season>=1900 && season<9999 &&
                new DateTime(season+1,7,1)<=asOf;
        }

        internal static string[][] ReadRows(string name)
		{
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
			{
				using (StreamReader streamReader = ((stream == null) ? File.OpenText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name)) : new StreamReader(stream)))
				{
					return (from l in streamReader.ReadToEnd().Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Skip(1)
						let r=l.Split(';')
                        where Observed341(name,r,new DateTime(2026,8,1))
                        select r).ToArray();
				}
			}
		}

		internal static int[] Extend(int[] original, int value)
		{
			return original.Concat(Enumerable.Repeat(value, Teams.Length - original.Length)).ToArray();
		}

		internal static double Number(string s)
		{
			return double.Parse(s, CultureInfo.InvariantCulture);
		}

		internal static double Distance(int team, int other)
		{
			double num = Math.PI / 180.0;
			double num2 = Number(Registry7.Locations[team][2]) * num;
			double num3 = Number(Registry7.Locations[other][2]) * num;
			double d = (Number(Registry7.Locations[team][3]) - Number(Registry7.Locations[other][3])) * num;
			return 6371.0 * Math.Acos(Math.Min(1.0, Math.Max(-1.0, Math.Sin(num2) * Math.Sin(num3) + Math.Cos(num2) * Math.Cos(num3) * Math.Cos(d))));
		}

		internal static void Rate(Player p)
		{
			string[] value;
			if (Evidence.TryGetValue(p.Id, out value))
			{
				if (p.BirthYear == 0 && int.Parse(value[4]) > 0)
				{
					p.BirthYear = 2026 - int.Parse(value[4]);
				}
				if (value.Length > 7 && value[7].Length > 0)
				{
					p.Source = value[7] + " Зарплата и навыки игровые.";
				}
				ApplySeason(p, value);
			}
		}

		internal static void ApplySeason(Player p, string[] r)
		{
            if(p.Detailed341) return;
			int num = (int)Number(r[1]);
			if (num == 0)
			{
				return;
			}
			double num2 = Number(r[2]);
			double num3 = Number(r[3]);
			Func<int, double, int> func = (int old, double target) => (int)Math.Round(Math.Min(96.0, Math.Max(55.0, 0.46 * (double)old + 0.54 * target)));
			if (p.Position == "Вратарь")
			{
				if (num2 < 50.0 || num2 > 100.0)
				{
					return;
				}
				double num4 = ((double)num * num2 + 1098.0) / (double)(num + 12);
				int[] array = new int[3] { 1, 3, 4 };
				foreach (int num6 in array)
				{
					p.Attributes[num6] = func(p.Attributes[num6], 79.0 + (num4 - 91.5) * 3.2);
				}
			}
			else
			{
				bool flag = p.Position == "Защитник";
				double num7 = (flag ? 0.065 : 0.2);
				double num8 = (flag ? 0.21 : 0.27);
				p.Attributes[1] = func(p.Attributes[1], 78.0 + 35.0 * ((num2 + 12.0 * num7) / (double)(num + 12) - num7));
				p.Attributes[2] = func(p.Attributes[2], 78.0 + 28.0 * ((num3 + 12.0 * num8) / (double)(num + 12) - num8));
			}
			p.Overall = People.Rating(p.Position, p.Attributes);
			p.Ceiling = Math.Max(p.Overall, p.Ceiling);
		}
	}
}
