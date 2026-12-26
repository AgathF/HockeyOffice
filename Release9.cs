using System;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public enum JuniorDeal9 { Unknown, School, YouthOnly, TwoWay, ThreeWay }
    public partial class Player
    {
        [XmlAttribute,DefaultValue(JuniorDeal9.Unknown)] public JuniorDeal9 JuniorDeal9;
        [XmlAttribute,DefaultValue(false)] public bool Medical9, Commission9, School9, Registered9, Called9;
        [XmlAttribute,DefaultValue(0)] public int JuniorEnd9, Search9, MoveDay9;
    }

    public partial class Career
    {
        public int Migration9;
        [XmlIgnore] internal string OldFile9;

        internal bool AgeMhl9(Player p)
        {
            int age=p.AgeIn(SeasonYear);
            if(age==16)return p.School9 && p.Medical9 && p.Commission9 && p.JuniorDeal9==JuniorDeal9.School;
            // An undated 20-year-old stays on the school list pending confirmation.
            return age>=17 && (age<20 || age==20 && p.BirthMD9>531);
        }
        internal bool YouthAllowed9(Player p)=>AgeMhl9(p) && p.Registered9 && !p.Retired &&
            (p.Team>=0 && ForeignClub9(p.Team) || !ForeignPlayer9(p)) && p.JuniorEnd9>SeasonYear;

        internal void Paper9(Player p)
        {
            bool generated=p.Id.StartsWith("intake-");
            p.Birth9(generated);
            if(generated && !ForeignClub9(p.Team))p.EligibleNation85=p.Citizenships64="RUS";
            if(p.JuniorDeal9!=JuniorDeal9.Unknown)return;
            int age=p.AgeIn(SeasonYear);
            p.School9=true;
            // Simulated registration, not a medical or contractual claim about a real player.
            p.Commission9=p.Medical9=age==16 || Health.Risk(p.Id+"/exam")<84;
            p.JuniorEnd9=Math.Max(SeasonYear+1,p.BirthYear+20+(p.BirthMD9>531?1:0));
            p.JuniorDeal9=age==16?JuniorDeal9.School:p.Team<0 || Health.Risk(p.Id+"/contract")<24?
                JuniorDeal9.YouthOnly:JuniorDeal9.ThreeWay;
        }

        internal void RegisterYouth9()
        {
            foreach(var group in Youth41.GroupBy(x=>x.JuniorClub41))
            {
                int count=0,senior=0;
                foreach(var p in group.OrderByDescending(x=>x.Registered9).ThenBy(x=>x.Id,StringComparer.Ordinal))
                {
                    if(p.AgeIn(SeasonYear)==17 && p.JuniorDeal9==JuniorDeal9.School)
                        p.JuniorDeal9=p.Team>=0?JuniorDeal9.ThreeWay:JuniorDeal9.YouthOnly;
                    p.Registered9=false;
                    if(!AgeMhl9(p) || p.Retired || count>=35 || p.JuniorEnd9<=SeasonYear ||
                       (p.Team<0 || !ForeignClub9(p.Team)) && ForeignPlayer9(p))continue;
                    if(p.AgeIn(SeasonYear)==20 && senior++>=5)continue;
                    p.Registered9=true;
                    count++;
                }
            }
        }

        internal void Migrate9(string path=null)
        {
            RestoreMammoth9();
            if(Migration9<2)PrepareGrowth9(true);
            if(Migration9>=1){Migration9=2;return;}
            foreach(var p in Players.Concat(Farm).Concat(Independent41))
                p.Birth9(p.Id.StartsWith("academy-") || p.Id.StartsWith("intake-") || p.Id.StartsWith("rookie-"));
            foreach(var p in Youth41)Paper9(p);
            if(path!=null)
            {
                OldFile9=System.IO.Path.GetFullPath(path);
                foreach(var p in Youth41.Where(q=>q.AgeIn(SeasonYear)>20 ||
                    q.AgeIn(SeasonYear)==20 && q.BirthMD9>0 && !AgeMhl9(q)).ToArray())ExitSchool9(p);
            }
            RegisterYouth9();
            Migration9=2;
        }

        internal void Free9(Player p,int former,string from,string league)
        {
            p.Team=p.LocationClub=-1;
            p.AffiliateId=p.Years=p.ContractEnd41=p.ShortUntil=p.WaiverUntil=0;
            p.JuniorRights=p.Relief=p.Signed=p.Registered9=p.Called9=false;
            p.ClubEntryDay=-1;
            p.Search9=Day+1;
            p.Role=null;
            p.Wage=p.StartingMarketWage=Math.Max(3,p.Wage);
            if(!Players.Contains(p))Players.Add(p);
            Route5(p,"Свободный выпускник",former,-1,from,"Рынок",league,null,"штаб");
        }

        // Use the club's own scouting information, never the hidden ceiling.
        // Existing rights and a real positional shortage take priority over a development seat.
        bool ReserveOffer19(Player p,int t)
        {
            if(p.Holder9>0 && p.HeldUntil9>SeasonYear || p.Signed || p.JuniorEnd9>SeasonYear)return true;
            int pos=Array.IndexOf(FarmRoles,p.Position);
            if(pos<0)return false;
            int affiliate=ReserveClub(t);
            var depth=Farm.Where(x=>!x.Retired && x.Team==t && x.AffiliateId==affiliate && x.Position==p.Position).ToArray();
            int capacity=(affiliate>0?ReserveCapacity41:InternalCapacity41)[pos];
            int core=Players.Count(x=>x.Team==t && !x.Retired && x.Position==p.Position && x.ReturnDay<=Day);
            bool shortage=core+depth.Count(x=>x.ReturnDay<=Day)<RoleSlots(p.Position);
            int level=KnownTo9(t,p)==null && p.Press9==null?60:Estimate9(t,p);
            if(shortage)return true;
            if(depth.Length>=capacity)return level>=70 && depth.Any(x=>Estimate9(t,x)+3<=level);
            return level>=(depth.Length*2<capacity?63:66);
        }

        internal void ExitSchool9(Player p)
        {
            int t=p.Owner9;
            bool offer=t>=0 && Offices7.Contains(t) && !Suspended16(t) && ReserveOffer19(p,t);
            if(!Youth41.Remove(p))return;
            YouthOffers9.RemoveAll(b=>b.Id==p.Id);
            p.Holder9=p.HeldUntil9=0;
            p.Registered9=false;
            if(p.Retired || FindPro(p.Id)!=null)return;
            // Ownership may survive the season. An independent graduate has no employer.
            if(offer && GraduateVhl41(p,t))return;
            Free9(p,t,History5.School(p.JuniorClub41),History5.M);
        }

        internal string Movement9(int t,Player p,bool up)
        {
            if(!ClearYouth9(p) || t<0 || p.Team!=t || p.Retired || Nhl82.Is(t) || Lower7(t) || Suspended16(t) ||
               !Offices7.Contains(t) || !JuniorData41.Clubs.TryGetValue(p.JuniorClub41,out var team) ||
               int.Parse(team[2])!=t || (up?!Youth41.Contains(p):!Players.Contains(p) || !p.Called9))
                return "Нужны действующие права клуба КХЛ и его молодёжная команда.";
            int age=p.AgeIn(SeasonYear);
            if(age<17 || age>20 || !KhlAge9(t,p))return "Возраст 17–20 по году начала сезона. Иностранному клубу для 17-летнего нужно УМО.";
            if(!YouthAllowed9(p) || !p.TwoWay ||
               p.JuniorDeal9!=JuniorDeal9.ThreeWay && p.JuniorDeal9!=JuniorDeal9.TwoWay)
                return "Нужны заявка МХЛ и зарегистрированный договор с основной командой.";
            if(p.ReturnDay>Day || p.WaiverUntil!=0 || p.Relief || Reserved85(p.Id))return "Проверьте здоровье и обязательства.";
            if(p.MoveDay9==Day+1 || p.LastFarmGame==Day || p.AppearanceDays.Contains(Day))
                return "Сегодня уже было перемещение или участие в игре.";
            if(up && !YouthDepth9(p))return "В МХЛ не останется смены по позиции.";
            if(up && (FindPro(p.Id)!=null || !CanRegister(t,p)))return "Регистрация в основе недоступна.";
            if(up && (Accounts[t].Unpaid73>0 || Active65 && Available14(t)<Million41/12 ||
                !RosterRoom18(t,p,1,1,true) || Limits41(t,p,null,1).Cap>SalaryCap*Million41))
                return "Не хватает средств на ставку основы или превышен потолок.";
            return null;
        }

        internal Answer Move9(int t,Player p,bool up)
        {
            string issue=Movement9(t,p,up);
            if(issue!=null)return Answer.No(issue);
            string school=History5.School(p.JuniorClub41),club=Hockey.Clubs[t];
            p.MoveDay9=Day+1;
            p.Called9=p.Signed=up;
            p.JuniorRights=!up;
            p.AssignedDay=Day;
            if(up)
            {
                Youth41.Remove(p);
                Players.Add(p);
                p.AffiliateId=0;
                p.Wage=1;
                p.Years=p.JuniorEnd9-SeasonYear;
                p.ContractStartSeason=SeasonYear;
                StartContract41(p);
                p.TwoWay=true;
                p.Role=Hockey.Roles[0];
                p.ClubEntryDay=Day;
                AssignJersey(p,t);
                if(p.Opening==null || p.Opening.Year!=SeasonYear)CaptureOpening(p,"МХЛ → КХЛ");
            }
            else
            {
                EndPlayerCommitments(p);
                Players.Remove(p);
                p.AffiliateId=1000+p.JuniorClub41;
                p.Role=null;
                Youth41.Add(p);
            }
            snapshots62.Clear();
            Route5(p,up?"Вызов МХЛ":"Возврат МХЛ",t,t,up?school:club,up?club:school,
                up?History5.M:History5.K,up?History5.K:History5.M,Managed(t)?"менеджер":"ИИ");
            return Answer.Yes(p.Name+(up?" вызван из МХЛ":" вернулся в МХЛ"));
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Move9(bool up)=>game.Move9(club,up?game.Youth41.Find(x=>x.Id==o.Target):p,up);
    }
}
