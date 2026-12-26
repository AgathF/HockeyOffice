using System;
using System.Globalization;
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

        // Immutable opening facts, joined on demand. A read of an RC5 save never
        // changes its country, registration, roster, or the player's current team.
        sealed class Fact64
        {
            internal string Country,Citizenships,Eligible,Kind,Other;
            internal bool Conflict;
        }

        static readonly Dictionary<string,Fact64> facts64=ReadFacts64();
        static Dictionary<string,Fact64> ReadFacts64()
        {
            var result=new Dictionary<string,Fact64>(StringComparer.Ordinal);
            var aliases=new Dictionary<string,Fact64>(StringComparer.Ordinal);
            foreach(var r in LeagueData.ReadRows("CountryFacts64.csv"))
            {
                if(r.Length<9 || r[0]=="" || r[2]=="" ||
                    !DateTime.TryParseExact(r[7],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var date) ||
                    date>new DateTime(2026,8,1) || (r[5]!="bio" && r[5]!="sport" && r[5]!="citizen"))continue;
                var fact=new Fact64 {Country=CountryName(r[2]),Citizenships=r[3],Eligible=CountryName(r[4]),
                    Kind=r[5],Conflict=r[8]=="1",Other=r.Length>9?CountryName(r[9]):""};
                result.Add(r[0],fact);
                // Only an unambiguous alias may resolve a historical game ID.
                if(r[1]!="" && r[1]!=r[0])aliases[r[1]]=aliases.ContainsKey(r[1])?null:fact;
            }
            foreach(var a in aliases)
                if(a.Value!=null && !result.ContainsKey(a.Key))result.Add(a.Key,a.Value);
            return result;
        }

        static Fact64 Fact(Player p)=>p?.Id!=null && facts64.TryGetValue(p.Id,out var value)?value:null;
        static readonly Dictionary<string,string[]> canonical64=data.Values.Where(r=>r[4]!="")
            .GroupBy(r=>r[4]).Where(g=>g.Select(r=>r[2]+"|"+r[3]+"|"+r[5]).Distinct().Count()==1)
            .ToDictionary(g=>g.Key,g=>g.First());
        static string[] Record(Player p)=>p?.Id!=null &&
            (data.TryGetValue(p.Id,out var value) || canonical64.TryGetValue(p.Id,out value))?value:null;

        // Separate directory values from registration facts. A biography must
        // never change the quota result just by filling a blank display field.
        static string Directory64(Player p)
        {
            if(p==null)return "";
            if(!string.IsNullOrWhiteSpace(p.NhlCountry82))return p.NhlCountry82;
            if(p.Id!=null && AgentData.Rows.TryGetValue(p.Id,out var agent))return agent[3];
            if(p.Id!=null && vhl.TryGetValue(p.Id,out var c))return c;
            return "";
        }

        internal static string Evidence64(Player p)
        {
            if(p?.RussianCitizen85==true || !string.IsNullOrWhiteSpace(p?.Citizenships64))return "citizen";
            var fact=Fact(p);
            if(fact!=null)return fact.Kind;
            if(Record(p)!=null)return "registry";
            return Directory64(p)!=""?"directory":"missing";
        }

        internal static bool Conflict64(Player p)=>Fact(p)?.Conflict==true;

        static string Citizenship64(Player p,Fact64 fact)
        {
            if(!string.IsNullOrWhiteSpace(p?.Citizenships64))return p.Citizenships64;
            return fact!=null && fact.Kind=="citizen"?fact.Citizenships:"";
        }

        static bool Includes64(string raw,Func<string,bool> test)
        {
            if(string.IsNullOrWhiteSpace(raw))return false;
            if(raw.IndexOf('|')<0)return test(CountryName(raw));
            return raw.Split('|').Any(x=>test(CountryName(x)));
        }

        internal static string Country(Player p)
        {
            var fact=Fact(p);
            string citizens=Citizenship64(p,fact);
            if(citizens!="")
            {
                var nations=citizens.Split('|').Select(CountryName).Where(n=>n!="").Distinct();
                if(p.RussianCitizen85)nations=nations.Union(new[]{"Россия"});
                return string.Join(" / ",nations);
            }
            if(p?.RussianCitizen85==true)return "Россия";
            if(!string.IsNullOrWhiteSpace(p?.NhlCountry82))return p.NhlCountry82;
            var record=Record(p);
            if(record!=null && record[2]!="")return record[2];
            return fact?.Country??Directory64(p);
        }

        internal static string Label64(Player p)
        {
            string kind=Evidence64(p);
            string prefix=kind=="citizen"?"Гражданство":kind=="bio"?"По биографии":
                kind=="sport"?"Страна в статистике":kind=="directory"?"Страна по справочнику":"Страна";
            string text=prefix+" · "+DisplayCountry(p);
            if(Conflict64(p))
            {
                var fact=Fact(p);
                text+=" · источники расходятся"+(fact.Other==""?"":" (справочник · "+fact.Other+")");
            }
            return text;
        }

        internal static bool Applies(int team)=>team>=0 && !Nhl82.Is(team) && team!=8 && team!=9 && team!=21;

        // RC5's API describes a Russian KHL destination. Career callers pass
        // actual competition membership, including promoted or relegated clubs.
        internal static bool Counts(Player p,int season)=>Resolve64(p,season,false,out _);
        internal static bool CountsFor(int club,Player p,int season)=>
            CountsFor(club,p,season,club>=Registry7.First && !Nhl82.Is(club));
        internal static bool CountsFor(int club,Player p,int season,bool lower)=>
            club>=0 && !Nhl82.Is(club) && (Applies(club)?Resolve64(p,season,lower,out _):
                lower && Abroad64(club,p,out _));

        static string Eligible64(Player p,Fact64 fact)=>
            !string.IsNullOrWhiteSpace(p?.EligibleNation85)?CountryName(p.EligibleNation85):
            fact?.Eligible??"";

        // Eligibility is an independent fact. A Russian passport removes the
        // import charge, but cannot reserve an extra place for a national player.
        internal static bool Russia9(Player p)=>Eligible64(p,Fact(p))=="Россия";

        internal static bool? Local9(Player p,string host)
        {
            if(p.RussianCitizen85)return true;
            var citizenship=Citizenship64(p,Fact(p));
            if(citizenship=="")return null;
            return Includes64(citizenship,c=>c=="Россия" || c==host);
        }

        // A non-Russian KHL club may participate in a later VHL season.
        static bool Abroad64(int team,Player p,out string reason)
        {
            string eligible=Eligible64(p,Fact(p));
            if(eligible==""){reason=null;return false;}
            bool local=eligible=="Россия" || (team==21?eligible=="Китай":Eaeu(eligible));
            reason="право на сборную · "+eligible;
            return !local;
        }

        static bool Resolve64(Player p,int season,bool lower,out string reason)
        {
            reason=null;
            if(p==null)return false;
            var record=Record(p);
            if(record!=null && int.TryParse(record[5],out var exempt))
            {
                if(season<exempt){reason="по реестру до сезона "+exempt+"/"+((exempt+1)%100);return true;}
                reason="освобождение с сезона "+exempt+"/"+((exempt+1)%100);
                return false;
            }
            var fact=Fact(p);
            string citizens=Citizenship64(p,fact);
            bool russian=p.RussianCitizen85 || Includes64(citizens,x=>x=="Россия");
            string eligible=Eligible64(p,fact);
            if(eligible=="Россия"){reason="допуск за Россию";return false;}
            if(!lower && russian){reason="гражданство РФ";return false;}
            if(Includes64(citizens,x=>x=="Беларусь")){reason="гражданство Беларуси";return false;}
            if(Eaeu(eligible) && (russian || Includes64(citizens,Eaeu)))
            {reason="ЕАЭС и допуск за сборную";return false;}
            // In the VHL a Russian passport alone does not supersede an explicit
            // foreign IIHF eligibility. Preserve individually registered exemptions.
            if(lower && russian && eligible!="" && !Eaeu(eligible))
            {reason="допуск за сборную вне ЕАЭС";return true;}
            if(record!=null)
            {
                reason=record[3]=="1"?"статус по реестру":"исключение по реестру";
                return record[3]=="1";
            }
            if(russian){reason="допуск за сборную не подтверждён";return false;}
            var directory=CountryName(Directory64(p));
            if(eligible!="" && !Eaeu(eligible) && directory!="Беларусь")
            {reason="допуск за сборную вне ЕАЭС";return true;}
            if(citizens=="" && directory=="")return false;
            if(citizens=="" && (directory=="Россия" || directory=="Беларусь"))
            {reason="по справочнику, статус не подтверждён";return false;}
            if(Includes64(citizens,Eaeu) || citizens=="" && Eaeu(directory))
            {
                if(Eaeu(eligible)){reason="ЕАЭС и допуск за сборную";return false;}
                reason=eligible==""?"допуск ЕАЭС не подтверждён":"допуск за сборную вне ЕАЭС";
                return true;
            }
            reason=citizens!=""?"нет подтверждённого исключения":"по справочнику, статус не подтверждён";
            return true;
        }

        internal static string Reason64(int team,Player p,int season,bool lower)
        {
            if(team<0)return "статус зависит от клуба";
            if(Nhl82.Is(team))return "НХЛ без лимита на легионеров";
            if(!lower && !Applies(team))return "российский лимит не действует";
            string reason;
            bool counts=Applies(team)?Resolve64(p,season,lower,out reason):Abroad64(team,p,out reason);
            if(reason==null)return "статус не подтверждён · без списания места";
            if(counts && lower && Applies(team) && p?.Position=="Вратарь")return "вратарь-легионер запрещён в ВХЛ · "+reason;
            return (counts?"легионер · ":"вне лимита · ")+reason;
        }

        internal static string Profile(Player p,int season)=>Label64(p)+" · "+
            Reason64(p?.Team??-1,p,season,p?.Team>=Registry7.First);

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

    public partial class Player
    {
        // Optional explicit override for later saves, never copied from a flag or NHL code.
        [System.Xml.Serialization.XmlAttribute] public string Citizenships64;
    }

    public partial class Career
    {
        internal bool QuotaApplies64(int team)=>ForeignQuota.Applies(team) || World73 && Lower7(team);
        internal int KeeperLimit64(int team)=>World73 && Lower7(team) && ForeignQuota.Applies(team)?0:1;
        internal bool CountsAt64(int team,Player p)=>ForeignQuota.CountsFor(team,p,SeasonYear,World73 && Lower7(team));
        internal string MarketCountry64(Player p,int team)
        {
            string label=ForeignQuota.Label64(p);
            string reason=ForeignQuota.Reason64(team,p,SeasonYear,World73 && Lower7(team));
            return label+" · "+reason;
        }
        internal string CountryCard64(Player p)
        {
            int club=p.Team;
            if(p.AffiliateId>0 && !p.JuniorRights && Loan24(p,Registry7.VSlot(p.AffiliateId)))
                club=Registry7.VSlot(p.AffiliateId);
            string result=MarketCountry64(p,club);
            if(club!=Club && Club>=0)
                result+="\r\nДля вашего клуба · "+ForeignQuota.Reason64(Club,p,SeasonYear,World73 && Lower7(Club));
            return result;
        }
    }
}
