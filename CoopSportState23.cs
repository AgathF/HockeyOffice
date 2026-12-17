using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Only the host serializes these fields. Defaults are the migration for G211 rooms.
    public sealed partial class ManagerDesk
    {
        public List<string> Watch23 = new List<string>();
        public LineAgreement Forwards23, Backs23;
        public UnitAgreement418 Units23;
        public string Pick23, Promotion23;
        public int Year23, PromotionUntil23=-1, LastRequest23=-7;

        void CaptureSport23(Career c)
        {
            Watch23=c.Watchlist; Pick23=c.DraftPick; Year23=c.DraftYear;
            Forwards23=c.ForwardLine; Backs23=c.DefencePair; Units23=c.Special418;
            Promotion23=c.CoachPick; PromotionUntil23=c.CoachPickUntil; LastRequest23=c.LastLineRequest;
        }
        void ApplySport23(Career c)
        {
            c.Watchlist=Watch23; c.DraftPick=Pick23; c.DraftYear=Year23;
            c.ForwardLine=Forwards23; c.DefencePair=Backs23; c.Special418=Units23;
            c.CoachPick=Promotion23; c.CoachPickUntil=PromotionUntil23; c.LastLineRequest=LastRequest23;
        }
    }

    public partial class Career
    {
        internal void EndDeparting23(Player p,int former)
        {
            AsManager(former,()=>{
                EndPlayerCommitments(p);
                if(CoachPick==p.Id)CoachPick=null;
                if(NextStartingGoalie==p.Id)NextStartingGoalie=null;
                ClearNegotiations42(new[]{p});
            });
        }
    }

    public sealed partial class TransferRequest
    {
        // For a purchase the contractual buyer never changes. A counter reverses the right to answer.
        // For a package Buyer is always the author, Take is what the author wants.
        public bool Counter23;
        public PackageBid42 Bundle23;
        internal int Sender23 => Counter23 ? Seller : Buyer;
        internal int Recipient23 => Counter23 ? Buyer : Seller;
        internal bool Includes23(string id) => Bundle23==null ? Player==id : Bundle23.Ids.Contains(id);
        internal bool Matches23(PackageQuote42 q,int club,int day)
        {
            return Bundle23!=null && day<=Until && Seller==club && Buyer==q.Partner &&
                q.Fee==-Bundle23.Fee && q.Give.Select(x=>x.Id).SequenceEqual(Bundle23.Take) &&
                q.Take.Select(x=>x.Id).SequenceEqual(Bundle23.Give);
        }
    }

    internal sealed partial class Overview { public SportView23 Sport; }
    internal sealed partial class Letter { public string[] Choices; public string Player,Key23,Offered; public string[] Take,Give; public int Payment; }
    internal sealed partial class BidInfo
    {
        public bool Counter;
        public string[] Take, Give;
        internal int Sender23 => Counter ? Seller : Buyer;
    }
    internal sealed partial class PlayerRow
    {
        public bool Listed;
        public int Jersey;
    }
    internal sealed partial class CardInfo
    {
        public string[] Plans, Reports23, Suggestions;
        public int LastSalary, LastYears, LastFee, LastRole;
        public string Form23, Relations23, Health23, Stats23, Salary23, Promise23, Opinion23;
    }
    internal sealed class Reserve23
    {
        public PlayerRow Person;
        public string Group;
        public int Until;
        public bool Claimed, Youth, Prospect, Rights;
    }
    internal sealed class Observation23
    {
        public string Player, Name, Author, Summary;
        public int Started, Due, Width;
    }
    internal sealed class SportView23
    {
        public string[] Watched, Forwards, Defenders, Keepers, Agreements, Destinations, Friendly;
        public int[] Farms,Buyers;
        public Reserve23[] Reserve;
        public Observation23[] Reports;
        public string[] Units;
        public string Shapes,Pins;
        public Dictionary<string,PersonalPlayer23> Own=new Dictionary<string,PersonalPlayer23>();
    }
    internal sealed class PersonalPlayer23
    {
        public string[] Tasks, Selection;
        public string Mentor, Role, Condition;
        public int Intensity;
        public bool Direct, Rehab, Unhappy;
    }

    internal static partial class Projection
    {
        internal static IEnumerable<Player> Pool23(Career c,int team)
        {
            return c.Players.Where(p=>!p.InSystem).Concat(c.Farm.Where(x=>x.Team==team))
                .Concat(c.Youth41.Where(x=>x.Team==team)).Where(x=>!x.Retired && !x.Relief);
        }
        internal static Player Visible23(Career c,int team,string id) => Pool23(c,team).FirstOrDefault(x=>x.Id==id);

        // Stable key for the visible letter, independent of JSON property order.
        internal static string LetterKey23(ClubMessage l,int i)
        {
            string Field(string value)=>value==null?"-":value.Length+"#"+value;
            string List(string[] ids)=>ids==null?"-":ids.Length+"#"+String.Concat(ids.Select(Field));
            return Wire.Hash(i+"|"+l.Day+"|"+Field(l.Sender)+Field(l.Subject)+Field(l.Resolution)+
                Field(l.PlayerId)+Field(l.OfferedId)+Field(l.Body)+Field(l.CoachAtIssue)+
                List(l.Package42?.Take)+List(l.Package42?.Give)+l.Package42?.Fee);
        }

        internal static string[] Replies23(Career c,ClubMessage l)
        {
            if(!String.IsNullOrEmpty(l.Resolution) || l.Subject=="Предложение обмена")return Array.Empty<string>();
            if(c.IsRequest62(l))return Career.Answers62.ToArray();
            switch(l.Subject)
            {
                    case "Обещанная роль": return new[]{"Обсудить с тренером","Поддержать выбор тренера"};
                    case "Взаимопонимание в звене": return new[]{"Совместная тренировка"};
                    case "Разговор о работе с тренером":
                        return new[]{"Согласовать пробу на три матча","Поддержать решение штаба","Отстранить главного тренера"};
                case "После подписания": return new[]{"Подтверждаю роль"};
                case "Запрос на усиление": return new[]{"Принято в работу"};
                default: return new[]{"Принято к сведению"};
            }
        }
        internal static CardInfo Compare23(Career c,Player p)
        {
            var card=c.View31(p);
            card.Health23=c.ConditionV2(p);
            card.Stats23=PositionStats.Current(c,p);
            card.Salary23=c.VisibleWage41(p);
            card.Promise23=p.Team==c.Club ? p.Role??"не согласована" : p.Team<0?"без договора":"нет сведений";
            return card;
        }
        static void FillSport23(Career c,Player p,CardInfo card)
        {
            card.Health23=c.ConditionV2(p);
            card.Stats23=PositionStats.Current(c,p);
            var report=c.LeadingV2(p,false);
            if(report!=null)
                card.Reports23=c.ReportSectionsV2(p,report).SelectMany(s=>new[]{s.Title,s.Text}).ToArray();
            if(p.Team!=c.Club)
            {
                card.Opinion23=c.CoachOpinion(p);
                var last=c.Talks.LastOrDefault(t=>t.PlayerId==p.Id && t.Seller==p.Team);
                if(last!=null)
                {
                    card.LastSalary=last.PreviousWage; card.LastYears=last.PreviousYears;
                    card.LastFee=last.PreviousFee; card.LastRole=last.PreviousRole;
                }
                card.Plans=ScoutProfile.Market.Select(s=>{
                    var plan=c.PlanV2(p,s);
                    return s.Name+" · "+ScoutPlanV2.Grade(s)+" · "+plan.League+" · матчей "+plan.Games+
                        " · "+plan.Days+" дн. · интервал "+plan.Width+" · "+(c.AssignmentIssue(p,s)??"можно назначить");
                }).ToArray();
            }
            else if(c.Players.Contains(p))
            {
                var form=c.ReviewForm42(p);
                card.Form23=form.Summary+"\r\n"+(form.Block??form.Reason);
                card.Relations23=c.RoomReport(p);
                if(c.CanOrder42(p))card.Suggestions=Enumerable.Range(0,3).Select(i=>{
                    var d=c.Decision42(p,i);
                    return d.Unit+" · "+d.Current.Title+" · совет штаба — "+d.Advice.Title+"\r\n"+d.Reason;
                }).ToArray();
            }
        }

        static SportView23 Sport23(Career c)
        {
            var squad=c.ClubSelection();
            var farms=c.Farms7().Where(a=>a.Parent==c.Club).ToArray();
            var units=c.Pick418(squad.Skaters.ToArray(),c.Style,c.Request418(c.Club));
            var even=c.LineRoles42(squad);
            var special=units.Select((u,i)=>c.BrigadePlan42(squad.Skaters.ToArray(),u,i<2,c.Style)).ToArray();
            string Assignment(Player p,int phase)
            {
                if(phase==0)return even.TryGetValue(p.Id,out var role)?role.Title:null;
                var group=special.Skip((phase-1)*2).Take(2).FirstOrDefault(u=>u.Has(p));
                return group?.Get(p).Title;
            }
            var v=new SportView23 {
                Watched=c.Watchlist.ToArray(),
                Friendly=c.PendingFixtures || c.MatchesOn(c.Day).Any() ? null : c.Players.Where(x=>x.Team==c.Club &&
                    x.AppearanceDays.Contains(c.Day)).Select(x=>x.Id).ToArray(),
                Forwards=squad.Forwards.Select(p=>p.Id).ToArray(), Defenders=squad.Defenders.Select(p=>p.Id).ToArray(),
                Keepers=squad.Keepers.Select(p=>p.Id).ToArray(),
                Agreements=new[]{c.LineStatus(false,squad),c.LineStatus(true,squad)},
                Units=units.SelectMany(u=>u.Ids).ToArray(),
                Shapes=string.Concat(units.Select(u=>((u.Alternate?1:0)+(u.TwoBack?2:0)).ToString())),
                Pins=Order.Pins231(units),
                Buyers=c.Khl7().Where(t=>!c.Managed(t)).ToArray(),
                Farms=farms.Select(a=>a.Id).ToArray(),
                Destinations=farms.Select(a=>a.Name+" · "+c.Farm.Count(x=>x.AffiliateId==a.Id && !x.JuniorRights)+"/"+a.Limit).ToArray(),
                Reports=c.Reports.Where(r=>r.Scan31==null || r.Scan31.Club==c.Club).Select(r=>new Observation23 {
                    Player=r.PlayerId,Name=c.FindPro(r.PlayerId)?.Name??r.PlayerId,Author=r.Author,Started=r.StartedDay,
                    Due=r.ReadyDay,Width=r.Span+c.AgePenaltyV2(r),
                    Summary=r.ReadyDay>c.Day ? r.PreliminaryTerms??"В работе" : r.FinalTerms??"Готов"
                }).ToArray()
            };
            foreach(var p in c.Players.Where(x=>x.Team==c.Club && !x.Retired && !x.Relief && !x.InSystem))
                v.Own[p.Id]=new PersonalPlayer23 {
                    Tasks=Enumerable.Range(0,3).Select(p.Order42).ToArray(), Intensity=p.Intensity418,
                    Selection=Enumerable.Range(0,3).Select(i=>Assignment(p,i)).ToArray(),
                    Mentor=c.Mentoring.FirstOrDefault(x=>x.Club==c.Club && x.Student==p.Id)?.Mentor,
                    Role=p.Role,Condition=c.ConditionV2(p),Direct=p.CanGoDirect,Rehab=c.RehabLoan(p),
                    Unhappy=Career.WantsTrade42(p) || p.Morale<40
                };
            Reserve23 Row(Player p,string label,bool youth=false,bool prospect=false)
            {
                return new Reserve23{ Group=label,Youth=youth,Prospect=prospect,Until=p.WaiverUntil,
                    Claimed=p.Claims!=null && p.Claims.Contains(c.Club),Rights=p.JuniorRights,
                    Person=new PlayerRow{Id=p.Id,Name=p.Name,Position=p.Position,Actions=Actions231(c,p),Age=p.AgeIn(c.SeasonYear),
                        Team=p.Team,Rating=p.Overall,Back=p.ReturnDay,Wage=prospect || p.Team==c.Club?p.Wage:0} };
            }
            var reserves=c.Farm.Where(p=>!p.Retired && (p.Team==c.Club || p.WaiverUntil>c.Day))
                .Select(p=>Row(p,p.WaiverUntil>c.Day?"Отказы · "+c.DateOf(p.WaiverUntil):Affiliate.NameOf(p.AffiliateId)))
                .Concat(c.Youth41.Where(p=>p.Team==c.Club && !p.Retired).Select(p=>Row(p,"МХЛ",true))).ToList();
            if(c.DraftYear!=c.SeasonYear)
                reserves.AddRange(c.ProspectClass().Select(p=>Row(p,"Выбор новичка",false,true)));
            v.Reserve=reserves.ToArray();
            return v;
        }
    }
}
