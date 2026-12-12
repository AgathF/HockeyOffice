using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Affiliate
    {
        internal int Id,Parent,Limit;
        internal string Name;
        internal static readonly Affiliate[] All=LeagueData.ReadRows("VhlClubs.csv").Select(r=>
            new Affiliate{Id=int.Parse(r[0]),Name=r[1],Parent=int.Parse(r[2]),Limit=int.Parse(r[3])}).ToArray();
        internal static string NameOf(int id){var a=All.FirstOrDefault(x=>x.Id==id);return a==null?"Резерв клуба":a.Name;}
    }
    public partial class Player
    {
        public int AffiliateId,AssignedDay,ShortUntil,WaiverUntil,LastFarmGame=-1,RehabFor=-1;
        public bool TwoWay,JuniorRights,Relief;
        public List<int> Claims=new List<int>();
        public int[] WaiverRanks;
        public double MinutesCredit;
        [System.Xml.Serialization.XmlIgnore] public bool InSystem {get{return AffiliateId!=0;}}
        internal bool CanGoDirect {get{return TwoWay||JuniorRights;}}
        internal string Kind {get{return CanGoDirect?"Двусторонний":"Односторонний";}}
    }
    public partial class Career
    {
        public List<Player> Farm=new List<Player>();
        public int FarmVersion,EmergencyCalls,WaiversFiled,WaiversWon,FarmCalls,FarmSends;
        public int[] PreviousRanks;
        public bool DelegateDepth;
        internal void FillGaps(){
            foreach(int t in Hockey.Teams.Where(t=>t!=Club||DelegateDepth)){
                foreach(string pos in FarmRoles){
                    int missing=RoleSlots(pos)-Players.Count(p=>p.Team==t&&p.Position==pos&&!p.Retired);
                    if(missing<1)continue;
                    foreach(var q in Farm.Where(p=>p.Team==t&&p.Position==pos&&p.WaiverUntil==0&&p.ReturnDay<=Day)
                        .OrderByDescending(p=>p.Overall).ToArray()){
                        Recall(q);
                        if(!q.InSystem&&--missing==0)break;
                    }
                }
            }
        }
        internal Player FindPro(string id){return Players.Find(x=>x.Id==id)??Farm.Find(x=>x.Id==id);}
        internal int FarmPayroll(int team){
            return Farm.Where(p=>p.Team==team&&!p.JuniorRights).Sum(p=>CapCharge(p));
        }
        internal static readonly string[] FarmRoles={"Вратарь","Защитник","Нападающий"};
        static int RoleSlots(string pos){return pos=="Вратарь"?2:pos=="Защитник"?6:12;}
        internal static Player FromVhl(string[] row){
            int team=int.Parse(row[4]),year=int.Parse(row[3]),gp=int.Parse(row[7]);
            var a=Affiliate.All.Single(x=>x.Id==team);
            bool g=row[2]=="Вратарь",d=row[2]=="Защитник";
            // Shrink short seasons towards role averages. Stats use the previous completed season only.
            double stat=LeagueData.Number(row[8]);
            double prior=g?91:d?.25:.45;
            double signal=g?(stat>0?(stat-prior)*gp/(gp+22.0):0)*1.6:(stat-prior*gp)/(gp+24)*(d?16:13);
            double readiness=64+Math.Min(6,gp/(g?5.0:9))+Math.Min(2,Math.Max(-2,2005-year))+signal;
            string id=row[0];
            var skills=Enumerable.Range(0,6).Select(i=>(int)Math.Round(Measurements.Bound(readiness+
                (Health.Risk(id+"role"+i)-50)/7.0+(d&&i==4||g&&i==1?3:g&&i==2?-6:0),48,83))).ToArray();
            int level=People.Rating(row[2],skills);
            return new Player{Id=id,Name=row[1],Position=row[2],Team=a.Parent,AffiliateId=team,BirthYear=year,
                HeightCm=int.Parse(row[5]),BaseWeightKg=int.Parse(row[6]),Attributes=skills,Overall=level,
                Ceiling=Math.Min(94,level+Math.Max(2,8+year-2004+(Health.Risk(id+"future")-40)/5)),
                Source=a.Name+" · ВХЛ, 2025/26 · "+gp+" игр"+(gp>0?(g?" · ОБ "+stat+"%":" · "+stat+" очк."):"")+". Права клуба и контракт смоделированы."};
        }
        void AddReserve(Player p,int affiliate){
            p.AffiliateId=affiliate;p.AssignedDay=Day;p.TwoWay=p.JuniorRights=true;
            p.Wage=3;p.Years=2;p.ClubEntryDay=Day;p.InjuryRisk=Health.Risk(p.Id);
            p.FaceoffRating=p.Attributes[3];p.Familiarity=Enumerable.Repeat(42.0,4).ToArray();
            p.StartingMarketWage=3;p.StartingMarketRating=p.Overall;
            PlayerModel.Prospect(p);p.PrepareDevelopment();p.PreparePhysique();Farm.Add(p);
        }
        internal void InitFarm(){
            RestoreStaff040();
            if(FarmVersion>0)return;
            FarmVersion=1;VhlStartDay=Day;
            // 2025/26 regular season, from first place to last. Later seasons use this career's own results.
            if(SeasonYear==2026)PreviousRanks=new[]{12,4,2,3,9,1,20,5,0,18,10,17,14,19,13,15,7,8,21,6,11,16};
            else if(PreviousRanks==null)PreviousRanks=Standings(SeasonYear-1).Select(x=>x.Club).ToArray();
            foreach(var p in Players.Where(p=>p.Team>=0))
                p.TwoWay=p.Id.StartsWith("rookie-")||p.AgeIn(SeasonYear)<=23&&p.Wage<=18;
            foreach(var row in LeagueData.ReadRows("VhlReserve.csv")){
                if(FindPro(row[0])!=null)continue;
                var p=FromVhl(row);AddReserve(p,p.AffiliateId);
            }
            foreach(var team in Hockey.Teams.Where(t=>!Affiliate.All.Any(a=>a.Parent==t)))
                AddClass(team,true);
        }
        internal int ReserveClub(int t){
            var a=Affiliate.All.Where(x=>x.Parent==t).OrderBy(x=>Farm.Count(p=>p.AffiliateId==x.Id)).FirstOrDefault();
            return a==null?-1:a.Id;
        }
        void AddClass(int team,bool initial=false){
            var names=new[]{"Андрей","Матвей","Даниил","Роман","Арсений","Глеб","Александр","Игорь","Иван","Тимур","Артём","Денис","Олег","Павел","Ярослав","Пётр","Никита","Илья","Алексей","Максим","Кирилл","Михаил","Семён","Фёдор"};
            var last=new[]{"Ветров","Заречный","Берестов","Волнин","Рудин","Озеров","Малков","Туманов","Рощин","Сапрыкин","Холодов","Овсянников","Ястребов","Киселёв","Толмачёв","Савельев","Ильин","Дорофеев","Полозов","Кириллов","Гаврилов","Котов","Панов","Богатов","Климов","Носков","Жуков","Высоцкий","Акимов","Дёмин","Журавлёв","Мирный","Васильев","Сазонов","Снегирёв","Алмазов","Любимов","Фролов","Скворцов","Медведев","Скобелев","Седов","Игнатов","Серов","Корнеев","Бирюков","Кротов","Грачёв","Горелов","Киреев","Тимофеев","Михеев"};
            var rng=new Random(unchecked(BargainingSeed+SeasonYear*631+team*883));
            for(int i=0;i<3;i++){
                string pos=FarmRoles[i];
                int count=Farm.Count(p=>p.Team==team&&p.Position==pos);
                int need=initial?new[]{2,2,3}[i]:Math.Max(0,new[]{2,3,5}[i]-count);
                if(!initial&&i>0&&count<new[]{3,5,8}[i])need=Math.Max(need,i);
                for(int j=0;j<need;j++){
                    var id="academy-"+SeasonYear+"-"+team+"-"+i+"-"+j;
                    string name;int retries=0;
                    do{name=names[rng.Next(names.Length)]+" "+last[rng.Next(last.Length)];}
                    while(++retries<60&&(Farm.Any(x=>x.Name==name)||Players.Any(x=>x.Name==name)));
                    int level=rng.Next(63,73);
                    var skills=Enumerable.Range(0,6).Select(k=>level+rng.Next(-5,6)).ToArray();
                    var p=new Player{Id=id,Team=team,Position=pos,Name=name,Attributes=skills,Overall=People.Rating(pos,skills),
                        BirthYear=SeasonYear-rng.Next(18,21),Ceiling=Math.Min(95,level+rng.Next(8,24)),
                        Source="Выпускник школы · игровая генерация "+SeasonYear+"."};
                    AddReserve(p,ReserveClub(team));
                }
            }
        }
        internal bool OpenWaiverDate {get{return Date.Month>=8||Date.Month==1&&Date.Day<=23;}}
        internal bool FarmSlot(int team,int affiliate){
            var a=Affiliate.All.FirstOrDefault(x=>x.Id==affiliate&&x.Parent==team);
            return a!=null&&Farm.Count(x=>x.AffiliateId==affiliate&&!x.JuniorRights)<a.Limit;
        }
        void FarmNote(int team,string message){
            Log(Hockey.Clubs[team]+" · "+message);
            if(team==Club)Receive("Службы клуба","КХЛ и резерв",message,Day);
        }
        void StartWaiver(Player p){
            p.ShortUntil=0;p.WaiverUntil=Day+2;p.Claims.Clear();WaiversFiled++;
            p.WaiverRanks=Date<new DateTime(SeasonYear,11,15)&&PreviousRanks!=null?PreviousRanks.ToArray():Standings().Select(x=>x.Club).ToArray();
            string note=p.Name+" · список отказов до "+DateOf(p.WaiverUntil)+". Оклад "+p.Wage+" млн ₽. Заявки в разделе «ВХЛ и резерв».";
            Log(note);Receive("Лига","Список отказов",note,Day);
        }
        internal bool RehabLoan(Player p){
            if(p==null||p.CanGoDirect||p.ReturnDay<=0||Day<p.ReturnDay||p.RehabFor==p.ReturnDay)return false;
            return (p.ReturnDay==Day||p.RehabDays>0)&&Injuries.Any(i=>i.PlayerId==p.Id&&i.ReturnDay==p.ReturnDay);
        }
        internal string SendDown(Player p,int affiliate,bool shortLoan=false){
            if(p==null||!Players.Contains(p)||p.Team<0||p.Retired||p.ReturnDay>Day)return "Игрок недоступен для перевода.";
            if(!FarmSlot(p.Team,affiliate))return "Нет места у партнёра ВХЛ.";
            if(!p.CanGoDirect&&!OpenWaiverDate)return "Период списка отказов завершён 23 января.";
            if(Players.Count(q=>q.Team==p.Team&&q.Position==p.Position&&q.ReturnDay<=Day)<=1)return "Нельзя отправить последнего здорового игрока позиции.";
            if(p.Relief)return "Экстренно вызванный игрок вернётся в резерв после восстановления вратаря.";
            if(Games.Any(g=>g.Day==Day&&g.Period<3&&g.Squad.Any(s=>s.Id==p.Id)))return "Сначала завершите матч.";
            if(shortLoan&&!RehabLoan(p))return "На 21 день без отказов можно направить игрока после снятия с травмы.";
            if(!p.CanGoDirect&&shortLoan&&Date.AddDays(21)>new DateTime(SeasonYear+1,1,23))return "До 23 января осталось меньше 21 дня. Выберите список отказов.";
            EndPlayerCommitments(p);p.AssignedDay=Day;p.AffiliateId=affiliate;p.ShortUntil=0;
            if(NextStartingGoalie==p.Id)NextStartingGoalie=null;
            Players.Remove(p);Farm.Add(p);FarmSends++;
            Talks.RemoveAll(x=>x.PlayerId==p.Id);SwapTalks.RemoveAll(x=>x.PlayerId.Split('/').Contains(p.Id));
            if(!p.CanGoDirect&&!shortLoan)StartWaiver(p);
            else{
                if(!p.CanGoDirect){p.ShortUntil=Day+21;p.RehabFor=p.ReturnDay;}
                FarmNote(p.Team,p.Name+" → "+Affiliate.NameOf(affiliate)+(p.ShortUntil>0?" до "+DateOf(p.ShortUntil):""));
            }
            return p.Name+(p.WaiverUntil>0?" выставлен на 48 часов.":" переведён в "+Affiliate.NameOf(affiliate)+".");
        }
        internal bool MayClaim(Player p,int team){
            return p!=null && Farm.Contains(p)&&p.WaiverUntil>0&&p.Team!=team&&CanRegister(team,p)&&
                Payroll(team)+CapCharge(p)<=SalaryCap && CanReducePayroll(p.Team,-CapCharge(p));
        }
        internal string Claim(Player p){
            if(!MayClaim(p,Club)||Day>=p.WaiverUntil)return "Проверьте срок, лимит легионеров, потолок и пол зарплат.";
            if(p.Claims.Contains(Club)){p.Claims.Remove(Club);return "Заявка отозвана.";}
            p.Claims.Add(Club);return "Заявка подана. Оклад и срок сохраняются. Решение "+DateOf(p.WaiverUntil)+".";
        }
        void ResolveWaiver(Player p){
            int old=p.Team;
            var order=p.WaiverRanks.Reverse().Where(t=>t!=old).ToArray();
            foreach(var t in order.Where(t=>t!=Club)){
                int depth=Players.Count(x=>x.Team==t&&x.Position==p.Position&&x.ReturnDay<=Day);
                if(depth<RoleSlots(p.Position)+1 && p.Wage<=MarketWage(p)+4 && p.Overall>=(depth<RoleSlots(p.Position)?66:76) &&
                   Cash[t]>Reserve(t)&&MayClaim(p,t))p.Claims.Add(t);
            }
            int buyer=order.Where(t=>p.Claims.Contains(t)&&MayClaim(p,t)).DefaultIfEmpty(-1).First();
            p.WaiverUntil=0;p.Claims.Clear();p.WaiverRanks=null;
            if(buyer<0){FarmNote(old,p.Name+" прошёл список отказов и направлен в "+Affiliate.NameOf(p.AffiliateId)+".");return;}
            WaiversWon++;Farm.Remove(p);Players.Add(p);p.AffiliateId=0;MovePlayer(p,buyer);
            p.AppearanceDays.Clear();p.ClubEntryDay=Day;p.ReviewFrom=Day;p.RoleReview=null;p.TrustOwner=p.TrustCoach=50;
            FarmNote(old,p.Name+" перешёл в "+Hockey.Clubs[buyer]+" через отказы без компенсации.");
            if(buyer==Club)FarmNote(Club,p.Name+" присоединился к клубу через список отказов.");
        }
        internal string Recall(Player p,bool relief=false){
            if(p==null||!Farm.Contains(p)||p.WaiverUntil>0||p.ReturnDay>Day||p.LastFarmGame==Day)return "Игрок недоступен. Проверьте отказы, травму и дату последнего матча.";
            int team=p.Team;
            if(!CanRegister(team,p))return ForeignQuota.KeeperWarning;
            if(p.JuniorRights&&!relief&&Payroll(team)+p.Wage>SalaryCap)return "Для вызова из резерва нужны "+p.Wage+" млн ₽ под потолком.";
            string source=Affiliate.NameOf(p.AffiliateId);
            Farm.Remove(p);Players.Add(p);p.ShortUntil=p.AffiliateId=0;
            if(p.JuniorRights){
                if(!relief){p.Signed=true;p.JuniorRights=false;p.ContractStartSeason=SeasonYear;}
                else p.Relief=true;
                p.ClubEntryDay=Day;p.Role=Hockey.Roles[0];p.ReviewFrom=-1;
            }
            AssignJersey(p,team);FarmCalls++;
            if(p.Opening==null||p.Opening.Year!=SeasonYear)CaptureOpening(p,"Вызов из резерва");
            FarmNote(team,(relief?"Экстренный вызов · ":"Вызов · ")+p.Name+" из "+source+".");
            return p.Name+" вызван в основную команду.";
        }
        internal void CoverGoal(int team){
            if(Players.Any(p=>p.Team==team&&!p.Retired&&p.Position=="Вратарь"&&p.ReturnDay<=Day))return;
            var p1=Farm.Where(p=>p.Team==team&&p.Position=="Вратарь"&&p.ReturnDay<=Day&&p.WaiverUntil==0&&p.LastFarmGame!=Day&&CanRegister(team,p))
                .OrderByDescending(p=>p.Overall*p.Efficiency()).FirstOrDefault();
            if(p1==null)return;
            Recall(p1,true);if(Players.Contains(p1))EmergencyCalls++;
        }
        void FarmMorning(){
            foreach(var p in Players.Where(x=>x.Relief).ToArray()){
                if(!Players.Any(q=>q!=p&&q.Team==p.Team&&q.Position=="Вратарь"&&q.ReturnDay<=Day&&!q.Retired))continue;
                Players.Remove(p);Farm.Add(p);p.Relief=false;p.AffiliateId=ReserveClub(p.Team);p.AssignedDay=Day;
                if(NextStartingGoalie==p.Id)NextStartingGoalie=null;
                FarmNote(p.Team,p.Name+" завершил экстренную подмену.");
            }
            foreach(var p in Farm.Where(x=>x.ShortUntil>0&&x.ShortUntil<=Day).ToArray())StartWaiver(p);
            foreach(var p in Farm.Where(x=>x.WaiverUntil>0&&x.WaiverUntil<=Day).ToArray())ResolveWaiver(p);
            if((Day-August(SeasonYear))%14!=8)return;
            foreach(int t in Hockey.Teams.Where(t=>t!=Club)){
                foreach(var pos in FarmRoles){
                    int need=RoleSlots(pos);
                    var roster=Players.Where(p=>p.Team==t&&p.Position==pos&&p.ReturnDay<=Day).OrderByDescending(p=>p.Overall).ToArray();
                    var best=Farm.Where(p=>p.Team==t&&p.Position==pos&&p.ReturnDay<=Day&&p.WaiverUntil==0&&Day-p.AssignedDay>=7)
                        .OrderByDescending(p=>p.Overall+.012*CoachDevelopment(t,p)).FirstOrDefault();
                    if(best!=null&&(roster.Length<need&&(roster.Length>0||pos!="Вратарь")||roster.Length==need&&best.Overall>=roster.Last().Overall+2))
                        Recall(best);
                    if(roster.Length<=need+1||!OpenWaiverDate)continue;
                    var extra=roster.Last();
                    if(extra.Overall<80&&Day-extra.ClubEntryDay>40&&extra.AppearanceDays.Count(x=>x>=Day-28)<4&&
                       (extra.CanGoDirect||extra.Wage>MarketWage(extra)||extra.Overall<72))
                        SendDown(extra,ReserveClub(t));
                }
            }
        }
    }
}
