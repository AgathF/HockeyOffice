using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Public identifiers and factual venue references. Keep the 32 slots stable
    // even on clients without an opening pack. Target, backing and rival are
    // scenario parameters, never financial disclosures or official objectives.
    internal static class NhlData82
    {
        // code, name, division, city, arena, latitude, longitude, UTC standard,
        // hockey capacity, backing, media, target, cups, rival, coach.
        static readonly string[][] Index = new[]{
            "ANA|Анахайм Дакс|Pacific|Анахайм|Honda Center|33.81|-117.88|-8|17174|1170|74|19|1|LAK|Джоэл Кенневилль",
            "BOS|Бостон Брюинз|Atlantic|Бостон|TD Garden|42.37|-71.06|-5|17850|1350|92|14|6|MTL|Марко Штурм",
            "BUF|Баффало Сейбрз|Atlantic|Баффало|KeyBank Center|42.88|-78.88|-5|19070|1190|75|13|0|TOR|Линди Рафф",
            "CAR|Каролина Харрикейнз|Metropolitan|Роли|Lenovo Center|35.80|-78.72|-5|18299|1320|83|3|2|NJD|Род Бриндамор",
            "CBJ|Коламбус Блю Джекетс|Metropolitan|Колумбус|Nationwide Arena|39.97|-83.01|-5|18500|1160|73|19|0|PIT|Рик Боунесс",
            "CGY|Калгари Флэймз|Pacific|Калгари|Scotiabank Saddledome|51.04|-114.05|-7|19289|1200|81|21|1|EDM|Райан Хаска",
            "CHI|Чикаго Блэкхокс|Central|Чикаго|United Center|41.88|-87.67|-6|19717|1350|92|28|6|STL|Джефф Блэшилл",
            "COL|Колорадо Эвеланш|Central|Денвер|Ball Arena|39.75|-105.01|-7|17809|1310|86|4|3|DAL|Джаред Беднар",
            "DAL|Даллас Старз|Central|Даллас|American Airlines Center|32.79|-96.81|-6|18532|1320|85|5|1|COL|Глен Галуцен",
            "DET|Детройт Ред Уингз|Atlantic|Детройт|Little Caesars Arena|42.34|-83.06|-5|19515|1310|88|17|11|CHI|Тодд Маклеллан",
            "EDM|Эдмонтон Ойлерз|Pacific|Эдмонтон|Rogers Place|53.55|-113.50|-7|18347|1360|91|6|5|CGY|Майк Бэбкок",
            "FLA|Флорида Пантерз|Atlantic|Санрайз|Amerant Bank Arena|26.16|-80.33|-5|19250|1320|86|6|2|TBL|Пол Морис",
            "LAK|Лос-Анджелес Кингз|Pacific|Лос-Анджелес|Crypto.com Arena|34.04|-118.27|-8|18145|1340|90|15|2|ANA|Питер Лавиолетт",
            "MIN|Миннесота Уайлд|Central|Сент-Пол|Grand Casino Arena|44.94|-93.10|-6|17954|1270|83|10|0|WPG|Джон Хайнс",
            "MTL|Монреаль Канадиенс|Atlantic|Монреаль|Bell Centre|45.50|-73.57|-5|20962|1380|96|9|24|BOS|Мартен Сан-Луи",
            "NJD|Нью-Джерси Девилз|Metropolitan|Ньюарк|Prudential Center|40.73|-74.17|-5|16514|1230|81|18|3|NYR|Шелдон Киф",
            "NSH|Нэшвилл Предаторз|Central|Нэшвилл|Bridgestone Arena|36.16|-86.78|-6|17159|1200|78|21|0|CHI|Эндрю Брюнетт",
            "NYI|Нью-Йорк Айлендерс|Metropolitan|Элмонт|UBS Arena|40.71|-73.73|-5|17255|1230|82|18|4|NYR|Питер Дебур",
            "NYR|Нью-Йорк Рейнджерс|Metropolitan|Нью-Йорк|Madison Square Garden|40.75|-73.99|-5|18006|1400|98|16|4|NYI|Майк Салливан",
            "OTT|Оттава Сенаторз|Atlantic|Оттава|Canadian Tire Centre|45.30|-75.93|-5|17750|1190|77|16|0|TOR|Трэвис Грин",
            "PHI|Филадельфия Флайерз|Metropolitan|Филадельфия|Xfinity Mobile Arena|39.90|-75.17|-5|19173|1300|87|16|2|PIT|Рик Токкет",
            "PIT|Питтсбург Пингвинз|Metropolitan|Питтсбург|PPG Paints Arena|40.44|-79.99|-5|18187|1290|87|17|5|PHI|Дэн Мьюз",
            "SEA|Сиэтл Кракен|Pacific|Сиэтл|Climate Pledge Arena|47.62|-122.35|-8|17151|1230|80|24|0|VAN|Лейн Ламберт",
            "SJS|Сан-Хосе Шаркс|Pacific|Сан-Хосе|SAP Center|37.33|-121.90|-8|17435|1190|76|26|0|LAK|Райан Варсофски",
            "STL|Сент-Луис Блюз|Central|Сент-Луис|Enterprise Center|38.63|-90.20|-6|18096|1220|81|18|1|CHI|Джим Монтгомери",
            "TBL|Тампа-Бэй Лайтнинг|Atlantic|Тампа|Benchmark International Arena|27.94|-82.45|-5|19092|1320|87|10|3|FLA|Джон Купер",
            "TOR|Торонто Мейпл Лифс|Atlantic|Торонто|Scotiabank Arena|43.64|-79.38|-5|18819|1400|99|15|13|MTL|Джим Хиллер",
            "UTA|Юта Маммот|Central|Солт-Лейк-Сити|Delta Center|40.77|-111.90|-7|16020|1210|74|17|0|COL|Андре Туриньи",
            "VAN|Ванкувер Кэнакс|Pacific|Ванкувер|Rogers Arena|49.28|-123.11|-8|18871|1280|86|23|0|SEA|Мэнни Малхотра",
            "VGK|Вегас Голден Найтс|Pacific|Лас-Вегас|T-Mobile Arena|36.10|-115.18|-8|17500|1370|92|5|1|SJS|Райан Крэйг",
            "WPG|Виннипег Джетс|Central|Виннипег|Canada Life Centre|49.89|-97.14|-6|15225|1160|78|12|0|MIN|Скотт Арниэл",
            "WSH|Вашингтон Кэпиталз|Metropolitan|Вашингтон|Capital One Arena|38.90|-77.02|-5|18573|1300|86|11|1|PIT|Спенсер Карбери"
        }.Select(s=>s.Split('|')).ToArray();

        static string[] Column(int i)=>Index.Select(row=>row[i]).ToArray();
        internal static readonly string[] Codes=Column(0), Names=Column(1), Divisions=Column(2), Arenas=Column(4), Coaches=Column(14);
        internal static readonly int[] Cups=Column(12).Select(int.Parse).ToArray();
        internal static readonly string[] Rivals=Index.Select(row=>Names[Array.IndexOf(Codes,row[13])]).ToArray();
        internal static readonly string[][] Regions=Index.Select((r,i)=>new[]{(201+i).ToString(CultureInfo.InvariantCulture),
            r[3],r[5],r[6],r[7],r[8],r[9],r[10],r[11],"0"}).ToArray();

        static string Local
        {
            get {
                var app=AppDomain.CurrentDomain.BaseDirectory;
                var file=Path.Combine(app,"Nhl82.dat");
                if(File.Exists(file))return file;
                var build=Directory.GetParent(app.TrimEnd(Path.DirectorySeparatorChar));
                return build!=null && build.Name.Equals("artifacts",StringComparison.OrdinalIgnoreCase)
                    ? Path.Combine(build.FullName,"Nhl82.dat") : file;
            }
        }
        internal static bool Available=>File.Exists(Local);
        static byte[] Header(BinaryReader br)
        {
            if(Encoding.ASCII.GetString(br.ReadBytes(4))!="HO82")throw new InvalidDataException("Проверьте версию пакета НХЛ.");
            int size=br.ReadInt32();
            if(size<1 || size>16384)throw new InvalidDataException("Реестр тренеров НХЛ повреждён.");
            return br.ReadBytes(size);
        }
        internal static string[][] Outside(string[][] rows)
        {
            if(!Available)return rows;
            // Do not touch the private player section while setting up a client.
            using(var br=new BinaryReader(File.OpenRead(Local)))
            {
                var skills=Encoding.UTF8.GetString(Header(br)).Split('\n').Select(x=>x.Split('\t')).ToDictionary(r=>r[0]);
                foreach(var row in rows.Where(r=>r[1]=="НХЛ" && skills.ContainsKey(r[0])))
                {
                    var values=skills[row[0]].Skip(1).ToArray();
                    if(values.Length!=10 || values.Any(s=>!int.TryParse(s,out var v) || v<1 || v>99))
                        throw new InvalidDataException("Профиль тренера НХЛ повреждён.");
                    row[4]=string.Join(" ",values);
                    row[5]+=" Характеристики штаба — предварительная оценка NHL-Opening-v3.";
                }
            }
            return rows;
        }

        // Entries hold only compact text. Parsing a section yields fresh records,
        // so concurrent careers never mutate one another's opening data.
        static readonly Lazy<Dictionary<string,List<string>>> Sections=
            new Lazy<Dictionary<string,List<string>>>(ReadPack);
        static Dictionary<string,List<string>> ReadPack()
        {
            var result=new Dictionary<string,List<string>>();
            using(var br=new BinaryReader(File.OpenRead(Local)))
            {
                Header(br);
                byte[] digest=br.ReadBytes(32);
                if(br.BaseStream.Length>16*1024*1024)throw new InvalidDataException("Размер пакета НХЛ.");
                byte[] bytes=br.ReadBytes((int)(br.BaseStream.Length-br.BaseStream.Position));
                using(var hash=SHA256.Create())
                    if(!digest.SequenceEqual(hash.ComputeHash(bytes)))throw new InvalidDataException("Неверная сумма данных НХЛ.");
                using(var lines=new StreamReader(new GZipStream(new MemoryStream(bytes),CompressionMode.Decompress),Encoding.UTF8))
                {
                    if(lines.ReadLine()!="G82\t1\t2026-08-01\texperiment-host-only")
                        throw new InvalidDataException("Неизвестный срез НХЛ. Пересоберите локальный пакет.");
                    List<string> section=null;
                    string line;
                    int count=0;
                    while((line=lines.ReadLine())!=null)
                    {
                        if(++count>50000 || line.Length>4096)throw new InvalidDataException("Превышен размер раздела НХЛ.");
                        if(line.StartsWith("@",StringComparison.Ordinal)){section=new List<string>();result.Add(line.Substring(1),section);}
                        else if(section!=null)section.Add(line);
                        else throw new InvalidDataException("Пропущен заголовок таблицы НХЛ.");
                    }
                }
            }
            return result;
        }
        internal static IEnumerable<Dictionary<string,string>> Rows(string name)
        {
            var lines=Sections.Value[name];
            var fields=lines[0].Split('\t');
            foreach(var line in lines.Skip(1))
            {
                var values=line.Split('\t');
                if(values.Length!=fields.Length)throw new InvalidDataException("Повреждена таблица "+name);
                var row=new Dictionary<string,string>(fields.Length,StringComparer.Ordinal);
                for(int i=0;i<fields.Length;i++)row.Add(fields[i],values[i]);
                yield return row;
            }
        }

        internal static int Number(string s,int fallback=0)=>
            int.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out var number)?number:fallback;
    }

    // Only on the host. This is the frozen August relationship, not current
    // ownership. Current player movement is recorded by Career and its pay book.
    public sealed class NhlPerson82
    {
        [XmlAttribute] public string NhlId, PersonId, ExistingId, CanonicalId, RatingId, Organization, OrganizationId,
            State, Employer, Rights, RightsBasis, ActualClub, Loan, AgentStatus, Availability, Camp, ExternalLeague,
            Group, Slot, Review;
        [XmlAttribute,DefaultValue(0)] public int End, Line;
        [XmlAttribute,DefaultValue(false)] public bool Held, External, Documented;
        internal IEnumerable<string> Keys=>new[]{NhlId,PersonId,ExistingId,CanonicalId,RatingId}
            .Where(s=>!string.IsNullOrEmpty(s)).Distinct(StringComparer.Ordinal);
    }

    public partial class Player
    {
        [XmlAttribute] public string NhlId82, NhlModel82, NhlCountry82;
        // Optional verified registration facts for imports, independent of the display country.
        [XmlAttribute] public string EligibleNation85;
        [XmlAttribute,DefaultValue(false)] public bool RussianCitizen85;
        [XmlAttribute,DefaultValue(0)] public int NhlPriorGames82, NhlPriorSixYears82;
        [XmlAttribute,DefaultValue(false)] public bool NhlPriorKnown82;
    }

    public partial class Career
    {
        public List<Player> Reserve82=new List<Player>();
        // Historical aliases on the international market are not NHL free agents.
        // Keep their opening profiles with the host until the existing market window.
        public List<Player> DeferredAgents84=new List<Player>();
        public bool ShouldSerializeDeferredAgents84()=>DeferredAgents84.Count>0;
        public List<NhlPerson82> August82=new List<NhlPerson82>();
        public bool ShouldSerializeReserve82()=>Reserve82.Count>0;
        public bool ShouldSerializeAugust82()=>August82.Count>0;
        Dictionary<string,NhlPerson82> index82;
        internal NhlPerson82 Identity82(string key)
        {
            if(string.IsNullOrEmpty(key))return null;
            if(index82==null)
            {
                var ids=new Dictionary<string,NhlPerson82>(StringComparer.Ordinal);
                foreach(var person in August82)
                    foreach(string alias in person.Keys)
                        if(ids.ContainsKey(alias))throw new InvalidDataException("Конфликт идентификаторов НХЛ · "+alias);
                        else ids.Add(alias,person);
                index82=ids;
            }
            NhlPerson82 entry;
            return index82.TryGetValue(key,out entry)?entry:null;
        }
        internal bool NhlMarket82(Player p)=>p!=null && (p.LastMarket85!=0?p.LastMarket85==2:p.Id.StartsWith("rook84-",StringComparison.Ordinal) || !string.IsNullOrEmpty(p.NhlModel82) ||
            p.Id.StartsWith("nhl:",StringComparison.Ordinal) || (p.Id.StartsWith("free-",StringComparison.Ordinal) &&
            Identity82(p.Id)?.State=="UFA"));
        internal bool BlockMarket82(Player p)
        {
            if(p==null || p.Retired)return true;
            if(p.LastMarket85!=0 || string.IsNullOrEmpty(p.NhlId82))return false;
            var a=Identity82(p.NhlId82);
            if(a==null)return false;
            if(a.External || a.Loan!=null || a.State=="external")return (a.End>0?a.End:2027)>SeasonYear;
            if(a.AgentStatus=="RFA" || a.Held)return SeasonYear==2026;
            return false;
        }

        static string Empty82(string s)=>string.IsNullOrEmpty(s)?null:s;
        Player AgentForMarket82(string[] row)
        {
            var ready=DeferredAgents84.Find(x=>x.Id==row[0]);
            if(ready!=null)
            {
                DeferredAgents84.Remove(ready);
                return ready;
            }
            // Legacy careers have no deferred list. Keep their original model.
            var p=AgentData.Create(row);
            if(!HasNhl82)return p;
            var a=Identity82(p.Id);
            if(a!=null && a.ExistingId==p.Id)p.NhlId82=a.NhlId;
            return p;
        }
        static void SetNhlId82(Player p,Dictionary<string,string> r)
        {
            p.NhlId82=r["nhl_id"];
            p.NhlPriorKnown82=r["maxgp"]!="";
            p.NhlPriorGames82=NhlData82.Number(r["maxgp"]);
            p.NhlPriorSixYears82=NhlData82.Number(r["six"]);
        }
        static void BindOpening82(Player p,NhlPerson82 person,Dictionary<string,string> r)
        {
            // A KHL/VHL/MHL profile may already point at the same sporting record.
            // Never replace it with a second vector, or attach a rights-holder as employer.
            if(p.Id!=person.PersonId || p.NhlId82!=null ||
                (p.Profile31==null && !OpeningSkills341.TryApply(p,"NHL",person.CanonicalId)) ||
                !p.Uses343 || p.Profile31.Origin341?.RatingId!=person.RatingId)
                throw new InvalidDataException("Проверьте связь PlayerSkills v6 · "+person.NhlId+" · "+p.Name);
            SetNhlId82(p,r);
        }

        internal void LoadNhl82()
        {
            if(SeasonYear!=2026 || Day!=0 || August82.Count!=0 || Reserve82.Count!=0)
                throw new InvalidOperationException("Срез НХЛ разрешён только при создании карьеры.");
            if(SkillsVersion341!=OpeningSkills341.Schema || SkillsHash341!=OpeningSkills341.Digest)
                throw OpeningSkills341.Invalid();
            var initial=NhlData82.Rows("PlayerAvailability").ToDictionary(r=>r["nhl_id"]);
            var players=Everyone31().ToDictionary(x=>x.Id,StringComparer.Ordinal);
            foreach(var r in initial.Values)
            {
                if(r["auto_import"]!="0" || r["host_only"]!="1" || r["release_clearance"]!="0" ||
                    r["confirmed_registration"]!="0")throw new InvalidDataException("Изменены критерии допуска НХЛ.");
                var a=new NhlPerson82{
                    NhlId=r["nhl_id"],PersonId=r["person_id"],ExistingId=Empty82(r["existing_id"]),
                    CanonicalId=r["canonical_id"],RatingId=Empty82(r["rating_id"]),Organization=Empty82(r["organization"]),
                    OrganizationId=Empty82(r["org_id"]),State=r["state"],Employer=Empty82(r["contract_owner"]),
                    Rights=Empty82(r["rights_owner"]),RightsBasis=Empty82(r["rights_basis"]),ActualClub=Empty82(r["actual_team"]),
                    Loan=Empty82(r["loan_status"]),AgentStatus=Empty82(r["free_agent_status"]),Availability=r["availability"],
                    Camp=r["camp_status"],ExternalLeague=Empty82(r["external_league"]),External=r["outside_contract"]=="1",
                    Group=r["group"],Slot=Empty82(r["slot"]),Line=NhlData82.Number(r["line"]),Review=Empty82(r["review"]),
                    Documented=r["document_screen"]=="1",Held=r["hold"]=="1",End=NhlData82.Number(r["term"])%10000
                };
                OpeningSkills341.MatchIdentity82(a);
                August82.Add(a);
                // No reassignment or duplicate for a Russian club, a free agent
                // already in the game or an alias of a filtered junior.
                Player linked;
                if(a.ExistingId!=null && players.TryGetValue(a.ExistingId,out linked))BindOpening82(linked,a,r);
                else if(a.State=="historical" && a.ExistingId!=null &&
                    AgentData.Rows.TryGetValue(a.ExistingId,out var row) && NhlData82.Number(row[13])>0)
                {
                    var pending=AgentData.Create(row);
                    BindOpening82(pending,a,r);
                    pending.Source="Международный рынок · игровое окно переговоров. Зарплата и интерес к КХЛ смоделированы.";
                    DeferredAgents84.Add(pending);
                }
            }
            if(August82.Count!=2328 || August82.Count(a=>a.ExistingId!=null)!=173)
                throw new InvalidDataException("Неполное соответствие идентификаторов НХЛ.");
            index82=null;
            var camp=NhlData82.Rows("Camp").OrderBy(x=>x["group"]=="regular"?0:x["group"]=="bench"?1:2);
            foreach(var r in camp.Concat(NhlData82.Rows("FreeAgents")))
            {
                var identity=Identity82(r["nhl_id"]);
                bool ufa=!r.ContainsKey("club");
                int club=ufa ? -1 : Array.IndexOf(NhlData82.Codes,r["club"])+Nhl82.First;
                if(identity==null || identity.Held || identity.External || identity.Loan!=null ||
                    identity.Keys.Any(players.ContainsKey) || (ufa
                    ? identity.State!="UFA" || identity.RightsBasis!="unrestricted" || identity.Employer!=null ||
                        identity.Rights!=null || identity.ActualClub!=null || identity.Organization!=null
                    : !Nhl82.Is(club) || identity.State!="contract" || identity.Camp!="projected_candidate" ||
                        identity.ExistingId!=null || identity.Employer!=r["club"] || identity.Rights!=r["club"] ||
                        identity.Organization!=r["club"] || identity.Group!=r["group"]))
                    throw new InvalidDataException("Конфликт при допуске хоккеиста НХЛ · "+r["name"]);
                bool regular=identity.Group=="regular", reserve=identity.Group=="reserve";
                int height=NhlData82.Number(r["height"]), weight=NhlData82.Number(r["weight"]);
                int wage=ufa ? 0 : (int)Math.Round(decimal.Parse(r["net"],CultureInfo.InvariantCulture)/100000m,MidpointRounding.AwayFromZero);
                var p=new Player{
                    Id=identity.PersonId,Name=r["name"],Team=club,LocationClub=club,ClubEntryDay=ufa?-1:0,
                    Position=r["position"]=="G"?"Вратарь":r["position"]=="D"?"Защитник":"Нападающий",
                    Jersey=NhlData82.Number(r["jersey"]),BirthYear=NhlData82.Number(r["birth"]),
                    HeightCm=height,BaseWeightKg=weight,VerifiedSize41=height>0 && weight>0,
                    Wage=wage,StartingMarketWage=wage,ContractStartSeason=ufa?0:2026,Years=ufa?0:int.Parse(r["years"]),Signed=!ufa,
                    Role=Hockey.Roles[regular?(identity.Line==1?2:1):0],NhlCountry82=Empty82(r["national"]),
                    Source=ufa?"НХЛ · неограниченно свободный агент на 1 августа 2026 г. · запрос оценочный":
                        "НХЛ · 1 августа 2026 г. · "+NhlData82.Names[club-Nhl82.First]+
                        (regular?" · прогноз основы":reserve?" · кандидат резерва":" · прогноз запаса")+
                        (identity.Documented?"":" · условия требуют уточнения")
                };
                Archive51.VerifyOpening82(p.Id,identity.CanonicalId);
                BindOpening82(p,identity,initial[identity.NhlId]);
                p.NhlModel82=OpeningSkills341.Schema;
                p.InjuryRisk=NhlData82.Number(r["risk"],50);
                p.PreparePhysique();
                p.Familiarity=Enumerable.Range(0,4).Select(style=>StyleLimit(p,style)*(ufa ? .58 : style==Hockey.StartingStyle[club] ? .85 : .62)).ToArray();
                if(ufa)
                {
                    // This is a negotiating anchor, not a signed contract.
                    p.Wage=p.StartingMarketWage=Math.Max(9,12+(p.Overall-80)*4-Math.Max(0,p.AgeIn(2026)-32));
                    p.Jersey=0;
                }
                else
                {
                    StartContract41(p);p.TwoWay=r["twoWay"]=="1";
                    p.EstimatedEnd41=(identity.Review??"").Contains("verify_term");
                }
                players.Add(p.Id,p);
                if(reserve)Reserve82.Add(p);
                else { Players.Add(p);if(!ufa)AssignJersey(p,club); }
            }
            if(Reserve82.Count!=269 || Players.Count(p=>Nhl82.Is(p.Team))!=727 ||
                Players.Count(p=>p.Team<0 && p.NhlModel82!=null)!=14 || DeferredAgents84.Count!=5)
                throw new InvalidDataException("Неполный набор кандидатов НХЛ.");
            foreach(int team in Nhl82.Teams)
            {
                var core=Players.Where(p=>p.Team==team && Identity82(p.Id).Group=="regular").ToArray();
                if(core.Length!=20 || core.Count(p=>p.Position=="Вратарь")!=2 || core.Count(p=>p.Position=="Защитник")!=6)
                    throw new InvalidDataException("Проверьте основную двадцатку · "+Hockey.Clubs[team]);
                // A head already exists in OutsideMarket. Remove the generic
                // graduate created by OpenOffice7 instead of employing a clone.
                Graduates.RemoveAll(s=>s.Native==team && s.Role==0 && Candidates.Any(q=>q.Role==0 && q.Name==s.Name));
                if(Head(team)==null)throw new InvalidDataException("Проверьте штаб · "+Hockey.Clubs[team]);
            }
            foreach(var r in NhlData82.Rows("Assistants"))
            {
                int team=Nhl82.First+Array.IndexOf(NhlData82.Codes,r["club"]),role=int.Parse(r["role"]);
                if(!Nhl82.Is(team) || role<1 || role>3 || StaffDeals.Any(d=>d.Name==r["name"]) ||
                    Candidates.Any(s=>s.Name==r["name"]))continue;
                var hired=StaffDeals.Single(d=>d.Club==team && d.Role==role);
                var assistant=Graduates.Single(s=>s.Native==team && s.Role==role && s.Name==hired.Name);
                assistant.Name=hired.Name=r["name"];
                assistant.Skill=75;
                SetStaffValue(role,team,assistant.Skill);
            }
            LoadCap82();
            RegisterGoalies88();
        }

        // Validate the save itself. Never reimport people or replace ratings on load.
        internal void ValidateNhl82()
        {
            if(!HasNhl82)
            {
                if(Reserve82.Count>0 || DeferredAgents84.Count>0 || August82.Count>0 || Nhl82.Is(Club) || Players.Any(p=>Nhl82.Is(p.Team)))
                    throw new InvalidDataException("Состав НХЛ без зарегистрированной лиги.");
                return;
            }
            if(August82.Count!=2328 || August82.Any(a=>a==null || string.IsNullOrEmpty(a.NhlId) ||
                string.IsNullOrEmpty(a.PersonId) || string.IsNullOrEmpty(a.CanonicalId)) ||
                August82.Count(a=>a.ExistingId!=null)!=173)
                throw new InvalidDataException("Нарушена таблица соответствий НХЛ.");
            var people=new HashSet<string>(StringComparer.Ordinal);
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in Everyone31().Concat(Reserve82).Concat(DeferredAgents84))
            {
                if(p==null || string.IsNullOrEmpty(p.Id) || !people.Add(p.Id))
                    throw new InvalidDataException("Повтор ID в резерве НХЛ.");
                if(string.IsNullOrEmpty(p.NhlId82))
                {
                    if(p.NhlModel82!=null || p.Id.StartsWith("nhl:",StringComparison.Ordinal))
                        throw new InvalidDataException("Утеряна связь с НХЛ · "+p.Id);
                    continue;
                }
                var person=Identity82(p.NhlId82);
                if(person==null || person.NhlId!=p.NhlId82 || person.PersonId!=p.Id || !seen.Add(p.NhlId82))
                    throw new InvalidDataException("Неоднозначная личность НХЛ · "+p.Id);
                if(SkillsVersion341!=OpeningSkills341.Schema || SkillsHash341!=OpeningSkills341.Digest ||
                    (p.NhlModel82!=null && p.NhlModel82!=OpeningSkills341.Schema) ||
                    !p.Uses343 || p.Profile31.Origin341?.RatingId!=person.RatingId)
                    throw new InvalidDataException("Профиль не соответствует личности НХЛ · "+p.Id);
                if(person.Camp=="projected_candidate" && (string.IsNullOrEmpty(p.NhlModel82) ||
                    p.Attributes==null || p.Attributes.Length!=6 || p.Profile31==null))
                    throw new InvalidDataException("Потерян исходный профиль НХЛ · "+p.Id);
            }
            foreach(var p in DeferredAgents84)
            {
                if(p.Team!=-1 || p.Signed || p.Profile31==null || Identity82(p.Id)?.State!="historical" ||
                    !AgentData.Rows.TryGetValue(p.Id,out var row) || NhlData82.Number(row[13])<=0)
                    throw new InvalidDataException("Неверный профиль отложенного рынка · "+p.Id);
                p.Profile31.Check(p,Day);
            }
            foreach(var p in Reserve82)
            {
                if(!Nhl82.Is(p.Team) || p.InSystem || p.Profile31==null)
                    throw new InvalidDataException("Неверная запись резерва НХЛ · "+p.Id);
                p.Profile31.Check(p,Day);
                p.Progress33?.Check(Day);
            }
            ValidateFinance82();
            RegisterGoalies88();
        }
    }
}
