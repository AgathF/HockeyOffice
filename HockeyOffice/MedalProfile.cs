using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
	internal sealed class MedalProfile
	{
		private readonly string file;

		private readonly HashSet<string> rows = new HashSet<string>();

		internal MedalProfile(string path)
		{
			file = path;
			if (File.Exists(path))
			{
				string[] array = File.ReadAllLines(path);
				foreach (string item in array)
				{
					rows.Add(item);
				}
			}
		}

		internal bool Contains(Career c, int id)
		{
			return rows.Contains(c.Badges.Key + "|" + c.Club + "|" + id);
		}

		internal void Add(Career c, int id)
		{
			if (rows.Add(c.Badges.Key + "|" + c.Club + "|" + id))
			{
				Save();
			}
		}

		internal void Reset()
		{
			rows.Clear();
			Save();
		}

		private void Save()
		{
			Directory.CreateDirectory(Path.GetDirectoryName(file));
			string text = file + ".tmp";
			File.WriteAllLines(text, rows);
			if (File.Exists(file))
			{
				File.Replace(text, file, null);
			}
			else
			{
				File.Move(text, file);
			}
		}

		internal bool Has(int id)
		{
			string[][] log = (from line in rows
				select line.Split('|') into x
				where x.Length == 3
				select x).ToArray();
			string[][] wins = log.Where((string[] x) => x[2] == "1").ToArray();
			if (id == 46)
			{
				return wins.Select((string[] x) => x[0]).Distinct().Count() >= 2;
			}
			if (id == 47)
			{
				return wins.Select((string[] x) => x[1]).Distinct().Count() >= 3;
			}
			if (id == 48)
			{
				return wins.Any((string[] p) => p[1] == "0" && wins.Any((string[] x) => x[0] != p[0] && new string[3] { "10", "17", "20" }.Contains(x[1])));
			}
			if (id == 49)
			{
				return (from x in log
					where x[2] == "26"
					select x[1]).Distinct().Count() >= 2;
			}
			if (id == 50)
			{
				return Enumerable.Range(1, Career.Awards.Length).Count((int i) => (i < 46 || i > 50) && log.Any((string[] x) => x[2] == i.ToString())) >= 35;
			}
			return log.Any((string[] x) => x[2] == id.ToString());
		}
	}
}
