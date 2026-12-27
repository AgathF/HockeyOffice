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
            Favorites26=c.Favorites26; Watch23=c.Watchlist; Pick23=c.DraftPick; Year23=c.DraftYear;
            Forwards23=c.ForwardLine; Backs23=c.DefencePair; Units23=c.Special418;
            Promotion23=c.CoachPick; PromotionUntil23=c.CoachPickUntil; LastRequest23=c.LastLineRequest;
        }
        void ApplySport23(Career c)
        {
            c.Favorites26=Favorites26; c.Watchlist=Watch23; c.DraftPick=Pick23; c.DraftYear=Year23;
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
        public bool Listed, Extra36, International36;
        public int Jersey;
    }
    internal sealed partial class CardInfo
    {
        public string[] Reports23, Suggestions;
        public GuestPlan36[] Options36;
        public int LastSalary, LastCut29, LastYears, LastFee, LastRole;
        public string Form23, Relations23, Health23, Stats23, Salary23, Promise23, Opinion23;
    }
    internal sealed class Reserve23
    {
        public PlayerRow Person;
        public string Group,FirstOffer29;
        public int Until;
        public bool Claimed, Youth, Prospect, Rights;
    }
    internal sealed class Observation23
    {
        public string Player, Name, Author, Summary;
        public int Started, Due, Width;
        public bool Deep;
    }
    internal sealed class SportView23
    {
        public FavoriteView26[] Favorites26;
        public AgendaItem26[] Agenda26,Brief28;
        public string[] Watched, Forwards, Defenders, Keepers, Agreements, Destinations, Friendly;
        public int[] Farms,Buyers;
        public Reserve23[] Reserve;
        public WaiverChoice87[] Waivers87;
        public PlayerRow[] Additional36;
        public Observation23[] Reports;
        public DepartmentPage9 Department9;
        public StaffLead86[] Advice86;
        public string[] Units;
        public string Shapes,Pins;
        public Dictionary<string,PersonalPlayer23> Own=new Dictionary<string,PersonalPlayer23>();
    }
    internal sealed class PersonalPlayer23
    {
        public SquadLine28 Squad28;
        public string[] Tasks, Selection;
        public string[] MentorOptions344;
        public string Mentor, Role, Condition;
        public int Intensity;
        public bool Direct, Rehab, Unhappy;
    }

    internal static partial class Projection
    {
        internal static IEnumerable<Player> Pool23(Career c,int team)
        {
            return c.Players.Where(p=>!p.InSystem).Concat(c.Farm.Where(x=>x.Team==team || c.Rights73(x) || c.Loan24(x,team) || c.World73 && x.AffiliateId>0 && !x.JuniorRights && x.WaiverUntil==0))
                .Concat(c.Youth41.Where(x=>x.Team==team))
                .Concat(c.Reserve82.Where(x=>x.Team==team)).Where(x=>!x.Retired && !x.Relief);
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

        internal static string[] Replies23(ClubMessage l)
        {
            if(!String.IsNullOrEmpty(l.Resolution) || l.Subject=="Предложение обмена")return Array.Empty<string>();
            var available=Career.Replies232(l);
            if(available.Length>0)return available;
            switch(l.Subject)
            {
                case "После подписания": return new[]{"Подтверждаю роль"};
                case "Запрос на усиление": return new[]{"Принято в работу"};
                default: return new[]{"Принято к сведению"};
            }
        }
        internal static CardInfo Compare23(Career c,Player p)
        {
            var card=c.View31(p);
            card.Health23=c.ConditionV2(p);
            card.Stats23=c.CurrentStats36(p);
            card.Salary23=c.VisibleWage41(p);
            card.Promise23=p.Team==c.Club ? p.RoleLabel427??"не согласована" : p.Team<0?"без договора":"нет сведений";
            return card;
        }
        static void FillSport23(Career c,Player p,CardInfo card)
        {
            card.Health23=c.ConditionV2(p);
            card.Stats23=c.CurrentStats36(p);
            var report=c.LeadingV2(p,false);
            if(report!=null)
                card.Reports23=c.ReportSectionsV2(p,report).SelectMany(s=>new[]{s.Title,s.Text}).ToArray();
            if(p.Team!=c.Club)
            {
                card.Opinion23=c.CoachOpinion(p);
                var last=c.Talks.LastOrDefault(t=>t.PlayerId==p.Id && t.Seller==p.Team);
                if(last!=null)
                {
                    card.LastSalary=last.PreviousWage; card.LastCut29=last.PreviousCut29; card.LastYears=last.PreviousYears;
                    card.LastFee=last.PreviousFee; card.LastRole=last.PreviousRole;
                }

            }
            else if(c.Players.Contains(p))
            {
                card.Listing87=c.ListingView87(p);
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
                Advice86=c.StaffShortlist86(),Department9=c.DepartmentView9(),
                Waivers87=c.WaiverBoard87(c.Club),
                Watched=c.Watchlist.ToArray(), Agenda26=c.Agenda26(), Brief28=c.Brief28(squad),
                Favorites26=c.Favorites26.Select(c.FavoriteView26).Where(x=>x!=null).ToArray(),
                Friendly=c.PendingFixtures || c.Played24(c.Club) ? null : c.Players.Where(x=>x.Team==c.Club &&
                    x.AppearanceDays.Contains(c.Day)).Select(x=>x.Id).ToArray(),
                Forwards=squad.Forwards.Select(p=>p.Id).ToArray(), Defenders=squad.Defenders.Select(p=>p.Id).ToArray(),
                Keepers=squad.Keepers.Select(p=>p.Id).ToArray(),
                Agreements=new[]{c.LineStatus(false,squad),c.LineStatus(true,squad)},
                Units=units.SelectMany(u=>u.Ids).ToArray(),
                Shapes=string.Concat(units.Select(u=>((u.Alternate?1:0)+(u.TwoBack?2:0)).ToString())),
                Pins=Order.Pins231(units),
                Buyers=c.Offices7.Where(t=>!c.Managed(t) && !Nhl82.Is(t) && !Nhl82.Is(c.Club)).ToArray(),
                Farms=farms.Select(a=>a.Id).ToArray(),
                Destinations=farms.Select(a=>a.Name+" · "+c.Farm.Count(x=>x.AffiliateId==a.Id && !x.JuniorRights)+"/"+a.Limit).ToArray(),
                Reports=c.Reports.Where(r=>PrivateReport9(c,r)).Select(r=>new Observation23 {
                    Player=r.PlayerId,Name=c.ScoutTarget36(r.PlayerId)?.Name??r.PlayerId,Author=r.Author,Started=r.StartedDay,Deep=r.Deep36,
                    Due=r.ReadyDay,Width=Math.Max(2,r.Span+c.AgePenaltyV2(r)),
                    Summary=ReportNote9(c,r)
                }).ToArray()
            };
            foreach(var p in c.Players.Where(x=>x.Team==c.Club && !x.Retired && !x.Relief && !x.InSystem))
                v.Own[p.Id]=new PersonalPlayer23 {
                    Squad28=SquadLine28.From(c,p,squad),
                    Tasks=Enumerable.Range(0,3).Select(p.Order42).ToArray(), Intensity=p.Intensity418,
                    Selection=Enumerable.Range(0,3).Select(i=>Assignment(p,i)).ToArray(),
                    Mentor=c.Mentoring.FirstOrDefault(x=>x.Club==c.Club && x.Student==p.Id)?.Mentor,
                    // The client must not reconstruct eligibility from displayed ages.
                    MentorOptions344=c.MentorOptions344(p).Where(m=>c.AvailableMentor344(m,p)).Select(m=>m.Id).ToArray(),
                    Role=p.RoleLabel427,Condition=c.ConditionV2(p),Direct=p.CanGoDirect,Rehab=c.RehabLoan(p),
                    Unhappy=Career.WantsTrade42(p) || p.Morale<40
                };
            Reserve23 Row(Player p,string label,bool youth=false,bool prospect=false)
            {
                var person=ExtraRow36(c,p,prospect?label:c.ClubNameV2(p));
                if(p.Team==c.Club && person.Wage>0)person.Cut29=p.Cut29;
                return new Reserve23{Group=label,FirstOffer29=p.JuniorRights && p.Team==c.Club?c.FirstOffer29(c.Club,p):null,Youth=youth,Prospect=prospect,Until=p.WaiverUntil,
                    Claimed=p.Claims!=null && p.Claims.Contains(c.Club),Rights=p.JuniorRights,Person=person};
            }
            var reserves=c.Farm.Where(p=>!p.Retired && !Nhl82.Is(c.Club) && p.Team==c.Club)
                .Concat(!Nhl82.Is(c.Club)?c.WaiverPool87(c.Club).Where(p=>!c.Farm.Contains(p) || p.Team!=c.Club):Enumerable.Empty<Player>())
                .Select(p=>Row(p,p.WaiverUntil>c.Day?"Отказы · "+c.DateOf(p.WaiverUntil):Affiliate.NameOf(p.AffiliateId)))
                .Concat(c.Youth41.Where(p=>p.Team==c.Club && !p.Retired).Select(p=>Row(p,"МХЛ",true))).ToList();
            if(Nhl82.Is(c.Club))
                reserves.AddRange(c.Reserve82.Where(p=>p.Team==c.Club && !p.Retired && !p.Relief)
                    .Select(p=>Row(p,"Резерв НХЛ")));
            else if(c.DraftYear!=c.SeasonYear)
            {
                var picks=new HashSet<string>(c.ProspectClass().Select(p=>p.Id));
                foreach(var r in reserves.Where(r=>picks.Contains(r.Person.Id)))
                {
                    r.Prospect=true;
                    r.Group+=" · выпускник";
                }
            }
            v.Reserve=reserves.ToArray();
            return v;
        }
    }
}
