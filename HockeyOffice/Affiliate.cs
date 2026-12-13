using System.Linq;

namespace HockeyOffice
{
	internal sealed class Affiliate
	{
		internal int Id;

		internal int Parent;

		internal int Limit;

		internal string Name;

		internal static readonly Affiliate[] All = (from r in LeagueData.ReadRows("VhlClubs.csv")
			select new Affiliate
			{
				Id = int.Parse(r[0]),
				Name = r[1],
				Parent = int.Parse(r[2]),
				Limit = int.Parse(r[3])
			}).ToArray();

		internal static string NameOf(int id)
		{
			Affiliate affiliate = All.FirstOrDefault((Affiliate x) => x.Id == id);
			if (affiliate != null)
			{
				return affiliate.Name;
			}
			return "Резерв клуба";
		}
	}
}
