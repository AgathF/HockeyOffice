using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Persistent keys are those of LeagueClubs (0..21) and VhlClubs (77..106).
    // Only the old array-based services see additional, never recycled office slots.
    internal static class Registry7
    {
        internal static readonly string[][] Regions = LeagueData.ReadRows("Regions7.csv").OrderBy(row=>int.Parse(row[0])).Concat(NhlData82.Regions).ToArray();
        internal static readonly int First = LeagueData.Teams.Length;
        internal static readonly int[] Keys = Enumerable.Range(0,First).Concat(Regions.Select(r=>int.Parse(r[0]))).ToArray();
        internal static readonly string[][] Locations = LeagueData.Teams.Concat(Regions.Select((r,i)=>
            Nhl82.Is(i+First)?new[]{NhlData82.Names[i+First-Nhl82.First],NhlData82.Coaches[i+First-Nhl82.First],r[2],r[3]}:
            new[]{Affiliate.All.Single(x=>x.Id==int.Parse(r[0])).Name,"Штаб · "+r[1],r[2],r[3]})).ToArray();
        internal static readonly int[] Opening = Enumerable.Range(0,First).ToArray();
        internal static readonly int[] Lower = Affiliate.All.Select(a=>Slot(a.Id)).ToArray();
        internal static int Slot(int key) { return Array.IndexOf(Keys,key); }
        // Zero already means "senior team" on a Player. Never assign a demoted
        // club's players to a minor affiliate to represent league membership.
        internal static int VId(int t) { return t<First ? 1000+t : Keys[t]; }
        internal static int VSlot(int id) { return id>=1000 ? id-1000 : Slot(id); }
        internal static string[] Region(int t) { return Regions[t-First]; }
        internal static double Lon(int t) { return LeagueData.Number(Locations[t][3]); }
        internal static int Budget(int t) { return int.Parse(Region(t)[6]); }
        internal static IEnumerable<string[]> Extra(string kind)
        {
            for(int t=First;t<Keys.Length;t++)
            {
                var r=Region(t);
                if(Nhl82.Is(t)) { yield return Nhl82.OfficeRow(t,r,kind); continue; }
                if(kind=="arena") yield return new[]{t.ToString(),r[1],"Ледовый дворец · "+r[1],r[5],r[4],"790",
                    (int.Parse(r[7])/100.0).ToString(System.Globalization.CultureInfo.InvariantCulture),"78","26"};
                else if(kind=="profile") yield return new[]{t.ToString(),"Договор на сезон · модель","Гарантии учредителей · модель",
                    "2",(Budget(t)-100).ToString(),"100","760","20","18",r[7],"65"};
                else yield return new[]{t.ToString(),"Региональный партнёр","Игровая оценка","65"};
            }
        }
        // The shipping data is calibrated for the original clubs only. Use the
        // column means as the neutral baseline for an entrant. No formula changes.
        internal static double[][] Calibration(double[][] source)
        {
            var neutral=Enumerable.Range(0,source[0].Length).Select(i=>source.Average(r=>r[i])).ToArray();
            return source.Concat(Enumerable.Repeat(neutral,Regions.Length)).ToArray();
        }
    }

    internal sealed class Competition7
    {
        internal readonly string Code,Currency;
        internal readonly int Floor,Cap,Playoff;
        internal Competition7(string code,string currency,int floor,int cap,int playoff)
        { Code=code;Currency=currency;Floor=floor;Cap=cap;Playoff=playoff; }
        internal static Competition7 K(int year) => new Competition7("КХЛ","RUB",KhlRules41.Floor(year),KhlRules41.Ceiling(year),16);
        internal static readonly Competition7 V=new Competition7("ВХЛ","RUB",0,0,16);
    }

    public sealed class Date7
    {
        [XmlAttribute] public int Day,Home,Away;
    }

    public sealed class Link7
    {
        [XmlAttribute] public int Parent,Affiliate,Limit,Through;
        [XmlAttribute] public bool Dependent;
    }

    public sealed class Field7
    {
        [XmlAttribute] public int Year;
        [XmlAttribute] public bool Custom,ManagedLinks;
        [XmlAttribute] public int Manager=-1;
        public int[] K,V,West,Alternative;
        public int[] Separate=new int[0];
        public int[] Paused16=new int[0];
        public bool ShouldSerializePaused16()=>Paused16.Length>0;
        public List<Link7> Links=new List<Link7>();
        [XmlArrayItem("F")] public List<Date7> Top=new List<Date7>(),Lower=new List<Date7>();
        public string News;
        internal string Division(int t)
        {
            if(Paused16.Contains(t))return "Вне соревнований";
            if(!K.Contains(t))return "ВХЛ";
            bool west=West.Contains(t);
            var side=K.Where(x=>West.Contains(x)==west).OrderBy(Registry7.Lon).ThenBy(x=>x).ToArray();
            bool near=Array.IndexOf(side,t)<side.Length/2;
            return west ? (near?"Запад · Бобров":"Запад · Тарасов") : (near?"Восток · Харламов":"Восток · Чернышёв");
        }
    }

    public sealed class Leagues7
    {
        [XmlAttribute] public bool Enabled;
        public List<Field7> Seasons=new List<Field7>();
        public List<int> Promoted=new List<int>();
        public List<Review7> Reviews=new List<Review7>();
        public List<Application7> Files=new List<Application7>();
        [XmlAttribute] public int LastCheck=-1;
    }

    public partial class Career
    {
        public Leagues7 Leagues;
        internal bool Dynamic7 => (Room==null || World73) && Leagues!=null && Leagues.Enabled;
        internal Field7 FieldFor7(int year=0) => Leagues?.Seasons.LastOrDefault(s=>s.Year==(year==0?SeasonYear:year));
        internal int[] Khl7(int year=0) => FieldFor7(year)?.K ?? Registry7.Opening;
        internal int[] Vhl7(int year=0) => FieldFor7(year)?.V ?? Registry7.Lower;
        internal bool Lower7(int t,int year=0) => t>=0 && !Nhl82.Is(t) && Vhl7(year).Contains(t);
        internal bool Suspended16(int t,int year=0)=>t>=0 && t<Nhl82.First && FieldFor7(year)?.Paused16.Contains(t)==true;
        internal IEnumerable<int> Playing16=>Offices7.Where(t=>!Suspended16(t));
        internal bool West7(int t,int year=0) => Nhl82.Is(t)?Nhl82.West(t):FieldFor7(year)?.West.Contains(t) ?? Fixture.West.Contains(t);
        internal IEnumerable<int> Offices7 => Leagues==null ? Hockey.Teams : Hockey.Teams.Concat(Leagues.Promoted);
        internal int Floor7(int t) => Suspended16(t)?0:Nhl82.Is(t)?(SeasonYear==2026?769:839):Lower7(t) ? 0 : SalaryFloor;
        internal int HomeCount7(int t) => Suspended16(t)?0:Nhl82.Is(t)?42:Lower7(t) ? Vhl7().Length-1 : 34;
        internal string LeagueName7(int t,int year=0) => Suspended16(t,year)?"Приостановлен":Nhl82.Is(t)?"НХЛ":Lower7(t,year) ? Competition7.V.Code : Competition7.K(year==0?SeasonYear:year).Code;
        internal string SeasonNews7(int year) => FieldFor7(year+1)?.News ?? Leagues?.Reviews.Find(r=>r.Year==year)?.Summary;
        internal bool Alternative7(int t,int y=0) => FieldFor7(y)?.Alternative?.Contains(t)==true;
        internal int Seats7(int t) => Math.Max(9000,Arena.All[t].Seats);
        internal Affiliate[] Farms7(int year=0)
        {
            var field=FieldFor7(year);
            if(field==null || (!field.Custom && !field.ManagedLinks)) return Affiliate.All;
            return field.V.Select(t=>{
                int id=Registry7.VId(t);
                var link=field.Links.Find(l=>l.Affiliate==id);
                return new Affiliate{Id=id,Name=Hockey.Clubs[t],Parent=link?.Parent??-1,Limit=link?.Limit??0};
            }).ToArray();
        }
        internal int[] Independent7() => Farms7().Where(a=>a.Parent<0 && !Offices7.Contains(Registry7.VSlot(a.Id))).Select(a=>a.Id).ToArray();

        internal void Enable7(bool enabled)
        {
            if(Room!=null && !World73)throw new InvalidOperationException("Для динамики нужна новая совместная карьера.");
            if(Leagues==null && !enabled)return;
            if(Leagues==null)Leagues=new Leagues7();
            Leagues.Enabled=enabled;
            if(enabled && FieldFor7()==null)
                Leagues.Seasons.Add(new Field7{Year=SeasonYear,Manager=Club,K=Registry7.Opening,V=Registry7.Lower,
                    West=Fixture.West.ToArray(),Alternative=new int[0]});
        }

        internal void CheckRegistry7()
        {
            if(Leagues==null)return;
            if((Room!=null && !World73) || (World73 && (FieldFor7()==null || Registry7.Lower.Except(Offices7).Any())) || Leagues.Seasons.GroupBy(x=>x.Year).Any(g=>g.Count()!=1) ||
                Leagues.Promoted.Distinct().Count()!=Leagues.Promoted.Count ||
                Leagues.Promoted.Except(Registry7.Lower).Except(HasNhl82?Nhl82.Teams:Array.Empty<int>()).Any() || (HasNhl82 && Nhl82.Teams.Except(Offices7).Any()) || !Offices7.Contains(Club))
                throw new System.IO.InvalidDataException("Состав лиг G7 несовместим с этой карьерой.");
            foreach(var s in Leagues.Seasons)
            {
                string error;
                if(!Calendar7.Validate(s,out error))throw new System.IO.InvalidDataException("Сезон "+s.Year+" · "+error);
                if(s.K.Concat(s.Paused16).Except(Offices7).Any()) throw new System.IO.InvalidDataException("Нет офиса участника КХЛ.");
            }
            if(!HasNhl82 && Leagues.Promoted.Count>0 && Accounts.Length==Nhl82.First) ExpandLegacy82();
            if(Leagues.Promoted.Count>0 && (Accounts.Length!=Hockey.Clubs.Length || Staff.Length!=Accounts.Length ||
                Cash.Length!=Accounts.Length || PracticePlan.Length!=Accounts.Length || OtherPayroll.Length!=Accounts.Length))
                throw new System.IO.InvalidDataException("Повреждены данные клубов G7.");
        }
    }
}
