using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
	internal static class ForeignQuota
	{
		internal const int Limit = 5;

		internal const string KeeperWarning = "В основной команде уже есть вратарь-легионер. Допускается только один.";

		private static readonly Dictionary<string, string[]> data = LeagueData.ReadRows("ForeignPlayers.csv").ToDictionary((string[] r) => r[0]);

		// A country alone does not establish IIHF eligibility or dual citizenship.
        // Confirmed exemptions (including KAZ) and aliases remain in ForeignPlayers.csv.
        static readonly Dictionary<string,string> countries = new Dictionary<string,string>(System.StringComparer.OrdinalIgnoreCase) {
            {"RUS","Россия"},{"RU","Россия"},{"BLR","Беларусь"},{"BY","Беларусь"},{"KAZ","Казахстан"},
            {"KGZ","Кыргызстан"},{"ARM","Армения"},{"USA","США"},{"CAN","Канада"},{"CHE","Швейцария"},
            {"SUI","Швейцария"},{"AUT","Австрия"},{"AUS","Австралия"},{"CZE","Чехия"},{"DEU","Германия"},
            {"GER","Германия"},{"DNK","Дания"},{"DEN","Дания"},{"FIN","Финляндия"},{"FRA","Франция"},
            {"LVA","Латвия"},{"LAT","Латвия"},{"NOR","Норвегия"},{"SVK","Словакия"},{"SWE","Швеция"},
            {"UKR","Украина"},{"JPN","Япония"},{"CHN","Китай"},{"GBR","Великобритания"},{"SVN","Словения"},
            {"Белоруссия","Беларусь"},{"Российская Федерация","Россия"}
        };
        static readonly Dictionary<string,string> vhl = LeagueData.ReadRows("VhlAudit.csv")
            .Where(r=>r.Length>8 && r[3]!="")
            .SelectMany(r=>new[]{r[0],r[8]}.Where(id=>id!="").Select(id=>new{Id=id,Country=r[3]}))
            .GroupBy(row=>row.Id).Where(g=>g.Select(row=>row.Country).Distinct().Count()==1)
            .ToDictionary(g=>g.Key,g=>g.First().Country);

        internal static string CountryName(string raw)
        {
            string key=(raw??"").Trim();
            return countries.TryGetValue(key,out var name)?name:key;
        }

        internal static string DisplayCountry(Player p)
        {
            string name=CountryName(Country(p));
            return name==""?"нет данных":name;
        }

        static bool Eaeu(string country)
        {
            return country=="Россия" || country=="Беларусь" || country=="Казахстан"
                || country=="Армения" || country=="Кыргызстан";
        }

        static bool Imported(string country)
        {
            var name=CountryName(country);
            return name!="" && name!="Россия" && name!="Беларусь";
        }

        internal static bool CountsFor(int club,Player p,int season)
        {
            return Applies(club) && Counts(p,season);
        }

        internal static string Profile(Player p,int season)
        {
            string country=CountryName(Country(p));
            string label="Страна · "+(country==""?"нет данных":country);
            if(p==null || p.Team<0)return label;
            if(Nhl82.Is(p.Team))return label+"   ·   НХЛ без лимита на легионеров";
            if(!Applies(p.Team))return label+"   ·   Российский лимит не действует";
            if(country=="")return label;
            return CountsFor(p.Team,p,season)?"Легионер · "+label:label+"   ·   Не занимает место легионера";
        }

        internal static bool Applies(int team)
		{
			if (team >= 0 && !Nhl82.Is(team) && team != 8 && team != 9)
			{
				return team != 21;
			}
			return false;
		}

		private static string[] Record(Player p)
		{
			string[] value;
			if (p != null && p.Id != null && AgentData.Rows.TryGetValue(p.Id, out value))
			{
				return new string[6]
				{
					p.Id,
					p.Name,
					value[3],
					Imported(value[3]) ? "1" : "0",
					"",
					""
				};
			}
			if (p == null || p.Id == null || !data.TryGetValue(p.Id, out value))
			{
				return null;
			}
			return value;
		}

		internal static bool Counts(Player p, int season)
		{
			string[] array = Record(p);
			if(p==null)return false;
            // Do not infer the eligibility of a dual national from the displayed country.
            if(p.RussianCitizen85)return false;
            if(array==null || AgentData.Rows.ContainsKey(p.Id??""))
            {
                string country=CountryName(Country(p));
                if(Eaeu(country) && Eaeu(CountryName(p.EligibleNation85)))return false;
                return Imported(country);
            }
            if (array[3] == "1")
			{
				if (!(array[5] == ""))
				{
					return season < int.Parse(array[5]);
				}
				return true;
			}
			return false;
		}

		internal static string Country(Player p)
		{
			var record=Record(p);
            if(record!=null && record[2]!="")return record[2];
            if(!string.IsNullOrEmpty(p?.NhlCountry82))return p.NhlCountry82;
            if(p?.Id!=null && vhl.TryGetValue(p.Id,out var country))return country;
            return "";
		}

		internal static string Key(Player p)
		{
			string[] array = Record(p);
			if (array == null || !(array[4] != ""))
			{
				return p.Id;
			}
			return array[4];
		}

		internal static IEnumerable<Player> Unique(IEnumerable<Player> source)
		{
			return from g in source.GroupBy(Key)
				select g.FirstOrDefault((Player p) => p.Id == g.Key) ?? g.First();
		}
	}
}
