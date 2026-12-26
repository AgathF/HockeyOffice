using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Player
    {
        // Day + 1 distinguishes opening day from an unknown spell in an old save.
        [ScriptIgnore,XmlAttribute,DefaultValue(0)] public int FreeFrom19,ReviewFree19,ContactUntil19;
    }

    public sealed class Pension19
    {
        [XmlAttribute] public string Name;
        [XmlAttribute] public int Year,Role;
    }

    public partial class Career
    {
        public List<Pension19> Pensions19=new List<Pension19>();
        public bool ShouldSerializePensions19()=>Pensions19.Count!=0;
        readonly HashSet<string> pensionKeys19=new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string,bool> pensionNames19=new Dictionary<string,bool>(StringComparer.Ordinal);

        bool Pensioned19(string name)
        {
            if(Pensions19.Count==0 || string.IsNullOrEmpty(name))return false;
            if(pensionNames19.TryGetValue(name,out bool retired))return retired;
            return pensionNames19[name]=pensionKeys19.Contains(PersonKey18(name));
        }

        internal void RestorePensions19()
        {
            pensionKeys19.Clear();
            pensionNames19.Clear();
            foreach(var p in Pensions19)
                if(p==null || !Named18(p.Name) || p.Year<2026 || p.Year>SeasonYear ||
                    p.Role<0 || p.Role>=StaffCandidate.Roles.Length || !pensionKeys19.Add(PersonKey18(p.Name)))
                    throw new InvalidDataException("Проверьте архив ушедших на пенсию.");
            if(StaffDeals.Any(d=>Pensioned19(d.Name)) || StaffBids23.Any(b=>Pensioned19(b.Name)) ||
                Graduates.Any(x=>Pensioned19(x.Name) && (AtSchool9(x) || x.FromId!=null)))
                throw new InvalidDataException("Специалист на пенсии числится в действующем штабе или заявке.");
        }

        // Only years for matching opening names. Sources and coverage in docs/RC19.
        static readonly Dictionary<string,int> openingBirth19=new Dictionary<string,int>(StringComparer.Ordinal)
        {
            {"Игорь Ларионов",1960}, {"Андрей Козырев",1973}, {"Дмитрий Квартальнов",1966},
            {"Анвар Гатиятулин",1976}, {"Ги Буше",1971}, {"Алексей Кудашов",1971},
            {"Олег Браташ",1966}, {"Александр Андриевский",1968}, {"Михаил Кравец",1963},
            {"Сергей Брылин",1974}, {"Леонид Тамбиев",1970}, {"Павел Зубов",1973},
            {"Андрей Разин",1973}, {"Игорь Гришин",1966}, {"Виктор Козлов",1975},
            {"Ярослав Люзенков",1978}, {"Андрей Миронов",1982}, {"Алексей Жамнов",1970},
            {"Алексей Исаков",1976}, {"Скотт Гордон",1963}, {"Игорь Никитин",1973},
            {"Митч Лав",1984}, {"Рик Боунесс",1955},
        };

        // For missing years this is a career stage, never a displayed birth date.
        int StaffStage19(StaffCandidate p)
        {
            if(p.CoachBirth9>0)return SeasonYear-p.CoachBirth9;
            if(openingBirth19.TryGetValue(p.Name,out int year))return SeasonYear-year;
            var key=PersonKey18(p.Name);
            int role=StaffLookup41.ByName.TryGetValue(p.Name,out var initial)?initial.Role:p.Role;
            int opening=role==0?46:34;
            double span=role==0?19:28;
            return SeasonYear-2026+opening+(int)(span*Development33.Sample(key,BargainingSeed,"work-stage"));
        }

        // One deterministic decision per person and season. No draw for a vacancy,
        // a generic department label, an internship, an offer or a continuing post.
        internal bool Pension19For(StaffCandidate p)
        {
            if(p==null || p.FromId!=null || !Named18(p.Name) || Pensioned19(p.Name) ||
                p.ReadyYear>SeasonYear || AtSchool9(p))return false;
            int age=StaffStage19(p);
            if(age<60)return false;
            string key=PersonKey18(p.Name);
            if(StaffDeals.Any(d=>SamePerson18(d.Name,key)) || StaffBids23.Any(b=>SamePerson18(b.Name,key)) ||
                Graduates.Any(s=>AtSchool9(s) && SamePerson18(s.Name,key)) ||
                LinkedPost18(p))return false;
            var record=StaffRecords.Find(r=>r.Name==p.Name);
            int idle=record?.Idle??0;
            double risk=Math.Min(.90,.02+.022*(age-60)+.035*Math.Max(0,age-66)+.025*Math.Min(4,idle));
            if(age<80 && Development33.Sample(key,BargainingSeed+SeasonYear,"staff-pension")>=risk)return false;
            Pensions19.Add(new Pension19{Name=p.Name,Role=p.Role,Year=SeasonYear});
            pensionKeys19.Add(key);
            pensionNames19.Clear();
            Log(p.Name+" · выход на пенсию. Повторный найм недоступен.");
            return true;
        }

        void StaffYear19()
        {
            foreach(var p in MarketRoles18().Concat(Graduates).Where(x=>x.FromId==null && Named18(x.Name)).ToArray())
                Pension19For(p);
        }

        // An open-ended search on the usual senior market. A missed window or a
        // blank archive row alone never starts a clock. Youth already has Search9.
        static double LeaveRisk19(int months,int age,int level,int loss)
        {
            double baseRisk=months<18?.08:months<24?.19:months<30?.36:months<36?.54:.72;
            return Measurements.Bound(baseRisk+.017*(69-level)+.018*Math.Max(0,age-29)+
                .016*Math.Min(8,Math.Max(0,loss))-(age<24?.055:0),.015,.94);
        }

        bool ProtectedExit19(Player p)=>p.ContactUntil19>Day || p.ReturnDay>Day || p.RehabDays>0 || p.Claims.Count>0 ||
            p.AppearanceDays.Contains(Day) || p.LastFarmGame==Day || BlockMarket82(p) || Committed9(p);

        void FreeDay19()
        {
            foreach(var p in Players.ToArray())
            {
                if(p.Team>=0 || p.Retired || p.Signed || p.JuniorRights || p.InSystem || p.Called9 ||
                    p.Search9>0 || p.ContractEnd41>FinanceYear41 || p.NextTerm41>0 || p.WaiverUntil>0 ||
                    p.ShortUntil>0 || p.Relief || p.Holder9>0)
                {
                    p.FreeFrom19=p.ReviewFree19=0;
                    continue;
                }
                if(p.ContactUntil19<=Day)p.ContactUntil19=0;
                if(p.FreeFrom19==0)
                {
                    if(BlockMarket82(p) || Committed9(p))continue;
                    p.FreeFrom19=Day+1;
                    p.ReviewFree19=(Date.AddYears(1)-Fixture.Start).Days;
                    continue;
                }
                if(Day<p.ReviewFree19 || ProtectedExit19(p))continue;
                DateTime first=Fixture.Start.AddDays(p.FreeFrom19-1);
                int months=12;
                while(first.AddMonths(months+6)<=Date)months+=6;
                p.ReviewFree19=(first.AddMonths(months+6)-Fixture.Start).Days;
                double risk=LeaveRisk19(months,p.AgeIn(SeasonYear),p.Overall,p.RecoveryLoss);
                if(Development33.Sample(p.Id,BargainingSeed+p.FreeFrom19+months,"unattached")>=risk)continue;
                CloseSearch9(p);
                ArchiveExit9(p,false);
            }
        }
    }
}
