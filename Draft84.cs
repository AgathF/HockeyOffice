using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One registry entry per person. It never owns a Player object. Only unsigned
    // prospects who have no employer anywhere live in Unsigned, never in two pools.
    public sealed class Claim84
    {
        [XmlAttribute] public string Id, Name, Country, Style, Source, Basis;
        [XmlAttribute] public int Born, Year, Attempts, Owner=-1, End, Passed, Entry, Pick;
        [XmlAttribute] public bool Review, Blocked, Ufa, North;
        internal int Age(int year)=>Born==0 ? -1 : year-Born/10000-(Born%10000>915?1:0);
        internal bool Held=>Owner>=0 && End>0;
        internal bool Eligible(int year)
        {
            if(Blocked || Ufa || Held || Entry>0 || Year>=year || Attempts>=2 || Age(year)<18)return false;
            // Article 8.4. European undrafted players get one more year.
            int calendar=year-Born/10000;
            return calendar<(North?21:22) || (Attempts==1 && Year<2027 && calendar<=21);
        }
    }

    public sealed class Pick84
    {
        [XmlAttribute] public int Year,Round,Number,Original,Owner;
        [XmlAttribute] public string PlayerId,Name,Method;
    }

    public sealed class DraftBook84
    {
        [XmlAttribute] public int Year, LastRenewal=2026, LastCamp;
        public List<Claim84> Register=new List<Claim84>();
        public List<Player> Unsigned=new List<Player>();
        public List<Pick84> Picks=new List<Pick84>();
        public List<string> Pool=new List<string>();
        public List<Pick84> Archive=new List<Pick84>();
        Dictionary<string,Claim84> index;
        internal Claim84 Find(string id)
        {
            if(index==null)index=Register.ToDictionary(x=>x.Id,StringComparer.Ordinal);
            return id!=null && index.TryGetValue(id,out var r)?r:null;
        }
        internal void Add(Claim84 r)
        {
            Register.Add(r);
            index?.Add(r.Id,r);
        }
        internal Pick84 Turn=>Picks.FirstOrDefault(x=>x.Year==Year && x.PlayerId==null);
    }

    public partial class Career
    {
        public DraftBook84 Draft84;
        public bool ShouldSerializeDraft84()=>Draft84!=null;
        internal IEnumerable<Player> People84()=>Everyone31().Concat(Reserve82).Concat(Draft84.Unsigned);
        static int Birth84(string date)=>NhlData82.Number(date.Replace("-",""));
        static string[] OpeningDraft84()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Draft84.dat");
            if(!File.Exists(path))throw new InvalidDataException("Для драфта нужен Draft84.dat из Windows-архива хозяина.");
            using(var f=File.OpenRead(path))
            using(var zip=new GZipStream(f,CompressionMode.Decompress))
            using(var mem=new MemoryStream())
            using(var hash=SHA256.Create())
            {
                var chunk=new byte[32768];
                int n;
                while((n=zip.Read(chunk,0,chunk.Length))>0)
                {
                    if(mem.Length+n>1024*1024)throw new InvalidDataException("Объём справочника драфта.");
                    mem.Write(chunk,0,n);
                }
                var bytes=mem.ToArray();
                var lines=Encoding.UTF8.GetString(bytes).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);
                if(lines.Length!=4652 || lines[0]!="G84\t1\t2026-08-01\thost-only" ||
                   BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()!=
                   "daba27f9ec98a0b7bbad3745ee5b6d4dd1d6bc3203b5812ca098c675fabaf8c9")
                    throw new InvalidDataException("Проверьте версию и целостность Draft84.dat.");
                return lines;
            }
        }

        internal void OpenDraftBook84(bool migrating)
        {
            if(!HasNhl82 || Draft84!=null)return;
            var book=Draft84=new DraftBook84 { LastRenewal=CapYear82 };
            var people=Everyone31().Concat(Reserve82).ToDictionary(p=>p.Id);
            var data=NhlData82.Rows("PlayerAvailability").ToDictionary(r=>r["nhl_id"]);
            foreach(string line in OpeningDraft84().Skip(1))
            {
                var x=line.Split('\t');
                var a=Identity82(x[0]);
                string id=a?.PersonId??x[1];
                if(a!=null && (a.ExistingId??"")!=x[1])throw new InvalidDataException("Несовместимый ключ драфта.");
                people.TryGetValue(id,out var p);
                int year=NhlData82.Number(x[3]),number=NhlData82.Number(x[5]);
                string name=p?.Name??(a!=null ? data[x[0]]["name_ru"] : null);
                bool provisional=x[9].EndsWith("_review",StringComparison.Ordinal) && x[8]!="";
                var r=new Claim84{Id=id,Name=name,Year=year,Pick=number,Born=Birth84(x[2]),Basis=x[9],
                    Attempts=x[10]!=""?2:year>0?1:0,Review=provisional,Source="Реестр 01.08.2026",
                    Country=p?.NhlCountry82,Blocked=x[9]=="pair_review" || x[9]=="hold" ||
                        (a!=null && (a.State=="historical" || a.State=="UFA" || a.Held && !provisional ||
                            a.External || x[9]=="active_spc" || x[9]=="qualifying_offer"))};
                if(year>=2023)
                {
                    int Team(string code)=>NhlRules82.Team(code=="ARI"?"UTA":code);
                    book.Archive.Add(new Pick84{Year=year,Round=int.Parse(x[4]),Number=number,Original=-1,
                        Owner=Team(x[6]),Name=name,PlayerId=id,Method="Архив · "+x[6]});
                    if(x[10]!="")book.Archive.Add(new Pick84{Year=int.Parse(x[10]),Round=1+(int.Parse(x[11])-1)/32,
                        Number=int.Parse(x[11]),Original=-1,Owner=Team(x[12]),Name=name,PlayerId=id,Method="Архив · "+x[12]});
                }
                if(x[9]=="qualifying_offer" || provisional)
                {
                    r.Owner=NhlRules82.Team(provisional?x[8]:x[7]);
                    // No verified expiry in Opening-v3. Do not equate an unsigned
                    // reserve-list projection with a signed agreement.
                    r.End=provisional?Math.Max(2027,year+4):2027;
                    if(provisional && a.State=="unsigned_prospect" && p==null && a.ExistingId==null &&
                       !migrating && !a.External && a.Loan==null)
                    {
                        p=Rookies84.Real(a,name);
                        if(p!=null)book.Unsigned.Add(p);
                    }
                }
                book.Add(r);
            }
            if(book.Archive.Count(x=>x.Year==2026)!=223 || book.Archive.Count!=896)
                throw new InvalidDataException("Неполная история драфта.");
            // A later legacy world never replays missed drafts or reimports skills.
            if(migrating)ExpireRights84();
            int first=SeasonYear+1;
            if(migrating && Date>=new DateTime(first,6,27))first++;
            PrepareDraft84(first);
        }

        bool CanDraft84(Player p,Claim84 r,int year)
        {
            return p!=null && !p.Retired && !p.Relief && p.Profile31!=null && !Nhl82.Is(p.Team) &&
                p.NhlPriorGames82==0 && (!NhlMarket82(p) || Draft84.Unsigned.Contains(p)) && r!=null && r.Eligible(year);
        }
        internal void PrepareDraft84(int year)
        {
            var b=Draft84;
            if(b==null || year<=b.Year)return;
            if(b.Turn!=null)throw new InvalidOperationException("Сначала завершите предыдущий драфт.");
            b.Year=year;b.Pool.Clear();
            var names=new HashSet<string>(b.Register.Where(x=>!string.IsNullOrEmpty(x.Name)).Select(x=>x.Name),StringComparer.OrdinalIgnoreCase);
            int local=0,other=0;
            foreach(var p in People84())
            {
                names.Add(p.Name);
                if(p.Retired || Nhl82.Is(p.Team) || year-p.BirthYear<18 || year-p.BirthYear>22)continue;
                var r=b.Find(p.Id);
                if(r==null)
                {
                    // A generated academy class has a birth year only. Use July 1
                    // for that class, never fill a missing real birthday this way.
                    if(!p.Id.StartsWith("intake-") && !p.Id.StartsWith("academy-") &&
                       !p.Id.StartsWith("rookie-") && p.Profile31?.Model!="generated-2")continue;
                    b.Add(r=new Claim84{Id=p.Id,Name=p.Name,Born=p.BirthYear*10000+701,Source="Школа · дата оценочная"});
                }
                if(!CanDraft84(p,r,year))continue;
                b.Pool.Add(p.Id);
                if(r.Source=="Модель")other++;else local++;
            }
            // Keep the entire eligible domestic pool. Supply the missing overseas
            // competition, allowing for returnees instead of adding a fixed cohort.
            // The 2023–26 sample contained 731 age-18 selections across 4 years.
            // Returnees cannot replace a full incoming generation.
            int deficit=Math.Max(180,288-other-Math.Min(32,local));
            for(int i=0;i<deficit;i++)
            {
                int band=Math.Min(7,1+i*7/deficit);
                var p=Rookies84.Create(year,i,band,BargainingSeed,names,out var country,out var style,out var birth);
                p.AssignedDay=p.Profile31.Day=Day;
                var r=new Claim84{Id=p.Id,Name=p.Name,Country=country,Style=style,Born=birth.Year*10000+birth.Month*100+birth.Day,
                    North=country=="CAN" || country=="USA",Source="Модель"};
                if(!r.Eligible(year))throw new InvalidDataException("Неверный возраст новичка "+p.Name);
                b.Unsigned.Add(p);b.Add(r);b.Pool.Add(p.Id);
            }
            if(b.Pool.Count<224)throw new InvalidOperationException("Недостаточно кандидатов на драфт.");
        }
    }
}
