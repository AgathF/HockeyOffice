using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        static int EntryYears84(int age)=>age<=21?3:age<=23?2:1;
        long Minor84(Player p)
        {
            var r=Draft84?.Find(p.Id);
            if(r==null || r.Entry==0 || p.ContractStartSeason!=r.Entry)return 90000;
            return r.Year<=2025?85000:r.Year<=2027?87500:r.Year<=2029?90000:92500;
        }
        internal string EntryIssue84(Claim84 r,Player p,int team)
        {
            if(r==null || r.Owner!=team || !r.Held || r.Entry!=0 || Date>new DateTime(r.End,6,1))
                return "Нет действующего права переговоров.";
            if(RightsPending85(r.Id))return "Согласована передача прав. Сначала отмените её.";
            if(r.Basis=="qualifying_offer")return "RFA · квалификационное предложение, первый договор недоступен.";
            if(p==null || p.Signed || p.Team>=0 || p.Retired || !Draft84.Unsigned.Contains(p))
                return "Игрок вне свободного пула НХЛ. Выбор сохраняет его клуб и договор. Обсудите освобождение на международном рынке.";
            if(CapYear82<r.Year)return "Обсудить договор можно с 1 июля "+r.Year+".";
            int age=r.Age(CapYear82);
            if(age<18 || age>24)return "Возраст вне рамок первого контракта.";
            if(Date.Month==6 && Date.Day!=1)return "Следующий договорный год начнётся 1 июля.";
            if(Main82(team).Count()+Subs82(team).Count()>=50)return "В игровом составе уже 50 договоров.";
            // A two-way ELC starts in reserve. It creates a cash obligation,
            // but no active cap charge until the manager registers the player.
            return null;
        }
        internal string EntryTerms84(Claim84 r)
        {
            int y=Math.Max(CapYear82,r.Year);
            int length=EntryYears84(r.Age(y));
            return "Двусторонний договор до 30.06."+(y+length)+
                ". Оклад и AAV в НХЛ 1 000 000 USD, в резерве "+
                NhlRules82.Usd(r.Year<=2025?85000:r.Year<=2027?87500:r.Year<=2029?90000:92500)+
                ". Сначала резерв, для игры нужна регистрация.";
        }
        void Sign84(Claim84 r,Player p)
        {
            int team=r.Owner;
            if(EntryIssue84(r,p,team)!=null)throw new InvalidOperationException("Нельзя подписать первый договор.");
            Draft84.Unsigned.Remove(p);
            p.Team=p.LocationClub=team;p.Signed=true;p.ClubEntryDay=p.AssignedDay=Day;
            p.Wage=p.StartingMarketWage=10;p.StartingMarketRating=p.Overall;
            p.ContractStartSeason=CapYear82;p.Years=EntryYears84(r.Age(CapYear82));
            p.Role=Hockey.Roles[0];p.Jersey=0;
            StartContract41(p);p.TwoWay=true;
            Reserve82.Add(p);
            r.Entry=CapYear82;r.Owner=-1;r.End=0;r.Passed=0;r.Basis="signed";
            Book82(team).Filed=0;
            Route5(p,"Первый контракт НХЛ",-1,team,"Драфт НХЛ","Резерв · "+Hockey.Clubs[team],null,History5.N);
            MailTo(team,"Спортивный отдел",p.Name+" подписал договор",EntryTerms84(r),Day);
            HiredMammoth9(p);
        }

        void ComputerContracts84()
        {
            var people=People84().ToDictionary(p=>p.Id);
            foreach(var group in Draft84.Unsigned.Select(p=>new{p,r=Draft84.Find(p.Id)})
                .Where(x=>x.r.Held && !Managed(x.r.Owner) && x.r.Passed==0).GroupBy(x=>x.r.Owner).ToArray())
            {
                int team=group.Key,span=ScoutSpan84(team);
                var depth=Main82(team).Concat(Subs82(team)).ToList();
                var plan=DraftPlanFor86(team,people);
                var targets=group.OrderByDescending(x=>Estimate84(x.p,team,span)+(x.r.End==CapYear82+1?2:0)+
                    plan.Need[x.p.Position]*(1+plan.Pressure)).ThenBy(x=>x.p.Id,StringComparer.Ordinal).ToArray();
                foreach(var x in targets)
                {
                    bool scarce=depth.Count(p=>p.Position==x.p.Position)<RoleSlots(x.p.Position)+2;
                    double threshold=(x.r.End==CapYear82+1?69:73)-plan.Need[x.p.Position]-
                        (x.r.Age(CapYear82)<=20?plan.Patience:0);
                    double value=Estimate84(x.p,team,span);
                    bool ready=value>=75 || value>=71 && x.r.End<=CapYear82+1;
                    if(depth.Count>=50 || !scarce && ReserveContract15(team,depth.Count) || depth.Count>=44 && !scarce && !ready ||
                       !scarce && value<threshold || Money(team)<925000L || Accounts[team].Unpaid73>0 ||
                       EntryIssue84(x.r,x.p,team)!=null)continue;
                    Sign84(x.r,x.p);depth.Add(x.p);
                    plan.Need[x.p.Position]=Math.Max(-2,plan.Need[x.p.Position]-.75);
                    Trace62(team,"первый договор НХЛ · "+x.p.Name+" · резерв до 30.06."+x.p.ContractEnd41);
                }
            }
        }

        void Market84(Claim84 r,Player p)
        {
            r.Ufa=true;
            Draft84.Pool.Remove(r.Id);
            if(p==null || p.Retired || p.Signed || p.Team>=0 || !Draft84.Unsigned.Remove(p))return;
            p.Team=p.LocationClub=-1;p.Years=0;p.Signed=false;p.Jersey=0;
            p.Wage=p.StartingMarketWage=Math.Max(NhlRules82.MinOffer(CapYear82),10+Math.Max(0,Estimate9(-1,p)-76)*2);
            p.StartingMarketRating=p.Overall;
            Players.Add(p);
            CaptureOpening(p,"Свободный агент НХЛ");
        }

        void ExpireRights84()
        {
            var b=Draft84;
            foreach(var r in b.Register.Where(x=>x.Held && Date>new DateTime(x.End,6,1)).ToArray())
            {
                int team=r.Owner;
                r.Owner=-1;r.End=0;r.Passed=0;
                var p=b.Unsigned.Find(v=>v.Id==r.Id);
                bool again=r.Year<2027 && r.Attempts==1 && r.Eligible(Date.Year) &&
                    (p!=null || FindPro(r.Id)!=null || Youth41.Any(x=>x.Id==r.Id));
                if(again)
                {
                    if(!b.Pool.Contains(r.Id))b.Pool.Add(r.Id);
                }
                else Market84(r,p);
                MailTo(team,"Спортивный отдел","Права истекли · "+r.Name,again?
                    "Разрешён повторный выбор. Действующий договор сохранён.":
                    p==null?"Исключительное право переговоров истекло. Действующий договор не изменён.":
                    "Игрок вышел на рынок НХЛ. Для подписания нужна конкурентная заявка.",Day);
            }
        }

        void CampDraft84()
        {
            var b=Draft84;
            if(b==null || b.LastCamp>=SeasonYear)return;
            b.LastCamp=SeasonYear;
            foreach(var p in b.Unsigned.ToArray())
            {
                TrainingUnsigned84(p);
                var r=b.Find(p.Id);
                if(!r.Held && !r.Eligible(SeasonYear+1))Market84(r,p);
            }
        }

        internal void ValidateDraft84()
        {
            var b=Draft84;
            if(!HasNhl82 && b==null)return;
            void Assert(bool ok,string part)
            {
                if(!ok)throw new InvalidDataException("Нарушена целостность драфта НХЛ · "+part);
            }
            Assert(HasNhl82 && b!=null && b.Year>=2027 && b.Year<=SeasonYear+2,"сезон");
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var r in b.Register)
                Assert(!string.IsNullOrEmpty(r.Id) && ids.Add(r.Id) && r.Attempts>=0 && r.Attempts<=2 &&
                    ((r.Owner==-1 && r.End==0) || (Nhl82.Is(r.Owner) && r.End>=2027 && r.Entry==0 && !r.Ufa)),
                    "держатель или повтор ID");
            var seen=new HashSet<string>(Everyone31().Concat(Reserve82).Concat(DeferredAgents84).Select(p=>p.Id));
            foreach(var p in b.Unsigned)
            {
                var r=b.Find(p.Id);
                Assert(seen.Add(p.Id) && r!=null && !p.Signed && !p.Retired && p.Team==-1 && r.Entry==0 &&
                    !r.Ufa && p.Profile31!=null && (p.NhlId82==null
                        ? p.Id.StartsWith("rook84-",StringComparison.Ordinal) && p.Profile31.Model=="generated-3"
                        : Identity82(p.NhlId82)?.PersonId==p.Id && p.NhlModel82==OpeningSkills341.Schema &&
                          p.Uses343 && Identity82(p.NhlId82).RatingId==p.Profile31.Origin341?.RatingId),
                    "неподписанный игрок");
                p.Profile31.Check(p,Day);p.Progress33?.Check(Day);
            }
            var pool=new HashSet<string>(StringComparer.Ordinal);
            foreach(var id in b.Pool)Assert(pool.Add(id) && b.Find(id)?.Eligible(b.Year)==true,"список кандидатов");
            foreach(var group in b.Picks.GroupBy(x=>x.Year))
            {
                int n=0;bool open=false;
                var used=new HashSet<string>(StringComparer.Ordinal);
                Assert(group.Key<=b.Year && group.Count()==224,"длина очереди");
                foreach(var x in group)
                {
                    Assert(x.Number==++n && x.Round==(n-1)/32+1 && Nhl82.Is(x.Owner) && Nhl82.Is(x.Original),"номер выбора");
                    if(x.PlayerId==null){open=true;Assert(group.Key==b.Year,"незавершённый год");continue;}
                    var r=b.Find(x.PlayerId);
                    Assert(!open && used.Add(x.PlayerId) && r!=null && r.Year==group.Key && r.Pick==n &&
                        (!r.Held || r.Owner==x.Owner || TransferredRight85(r,x.Owner)) && !pool.Contains(r.Id),"порядок выбора или владелец");
                }
            }
        }
    }
}
