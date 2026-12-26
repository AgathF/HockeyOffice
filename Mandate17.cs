using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private office state. No advice, UI action or read of the history advances a clock.
    public sealed partial class Mandate17
    {
        [XmlAttribute] public int Version=1, Year, Fixed, Target, Cup, Horizon, HoldUntil, ReviewDue, ProjectEnd;
        [XmlAttribute] public string PreviousBet;
        [XmlAttribute] public int Style, Failures, LastGame=-1, DueGames, Required, WarningGames, WarningPoints;
        [XmlAttribute] public int LastDiscussion=-100, SafeFrom=-1, Reconsider=-1, Sequence;
        [XmlAttribute] public string Coach, Decision, Goal, Bet, Outcome;
        [XmlAttribute] public Direction62 Original, BeforeCrisis;
        [XmlAttribute] public bool Closed, Crisis, Late, CutRentals;
        public List<Addition17> Additions=new List<Addition17>();
        public List<Contact17> Contacts=new List<Contact17>();
    }

    public sealed class Contact17
    {
        [XmlAttribute] public string Player;
        [XmlAttribute] public int Until;
    }

    public sealed partial class Addition17
    {
        [XmlAttribute] public string Deal, Player, Sent, Purpose, Role, Plan;
        [XmlAttribute] public int Day, End, Wage, Games, Points, Starts, Available, Minutes;
        [XmlAttribute] public long Cost, Annual;
    }

    public sealed class Decision17
    {
        [XmlAttribute] public int Team, Year, Number, Day, Fixed, Target, Cup, ReviewDue, DueGames, Required, Games, Points, Horizon;
        [XmlAttribute] public Direction62 Before, After;
        [XmlAttribute] public string Trigger, Reason, Head, Coach, Action;
        [XmlAttribute] public long Amount;
    }

    public partial class Career
    {
        static readonly string[] Titles17={"сохранение состава","борьба за Кубок","выход в плей-офф",
            "развитие молодёжи","перестройка","оздоровление"};
        internal void Record17(int t,string cause,string why,string action=null,long amount=0,Direction62? before=null)
        {
            var a=Offices62.Find(o=>o.Team==t);
            var b=a?.Board17;
            if(b==null)return;
            bool vacancy=cause=="вакансия" && b.Vacancy18!=null;
            a.History17.Add(new Decision17{Team=t,Year=b.Year,Number=++b.Sequence,Day=Day,Fixed=b.Fixed,Target=b.Target,
                Cup=b.Cup,Horizon=b.Horizon,ReviewDue=vacancy?b.Vacancy18.Next:b.ReviewDue,
                DueGames=vacancy?0:b.DueGames,Required=vacancy?0:b.Required,Games=b.WarningGames,
                Points=b.WarningPoints,Before=before??a.Course,After=a.Course,Trigger=cause,Reason=why,
                Head=b.Coach,Coach=b.Decision,Action=action,Amount=amount});
        }

        // Stable key per event and participant. An exponential race gives a weighted
        // draw independent of candidate order, evaluation count and the game stream.
        double Draw17(int t,string key)
        {
            unchecked
            {
                uint h=2166136261;
                foreach(char ch in FormattableString.Invariant($"{BargainingSeed}/{t}/{SeasonYear}/{key}"))
                    h=(h^ch)*16777619;
                h^=h>>16; h*=0x7feb352d; h^=h>>15; h*=0x846ca68b; h^=h>>16;
                return (h+.5)/4294967296.0;
            }
        }

        Direction62 Courses17(Snapshot62 s,out string why)
        {
            int t=s.Team;
            var a=Office62(t);var g=a.Manager;
            int gap=s.Games>=14?s.Rank-s.Target:0;
            if(s.Balance<0 || Accounts[t].Unpaid73>0 || s.Cash17.Danger || s.Balance-s.Debt< -45)
            {
                why="приоритет ближайших зарплат и погашения долга";
                return Direction62.Recovery;
            }
            double youth=Math.Min(6,s.Young)+Math.Min(3,s.Horizon[1].Graduates);
            double age=Measurements.Bound(s.Age-27,-2,5)+Math.Min(4,s.Horizon[1].Aging*.45);
            double squeeze=(s.Horizon.Skip(1).Any(h=>h.Space<0 || h.FreeCash<0)?2:0)+
                (s.Cash17.Gap>0?2:0)+(s.Low<0?1:0);
            double ambition=(12-s.Target)*.55;
            double power=Measurements.Bound(s.Strength-(Lower7(t)?72:Nhl82.Is(t)?82:79),-5,6);
            double turnover=Math.Min(4,s.Expiring*.43);
            double bench=(Grade17(t)-75)*.09;
            double market=Math.Min(2,Board62().Count(p=>p.Team<0 && p.Position==Need62.Position(s.Needs.Main) &&
                p.Wage<=Math.Max(5,s.Balance/15))*.35);
            var scores=new Dictionary<Direction62,double>{
                [Direction62.Stable]=7+.024*g.Loyalty+.022*g.Veterans+.018*g.Patience+market-.45*turnover-.35*Math.Abs(gap),
                [Direction62.Playoffs]=10+ambition*.68+power*.54+bench+.026*g.Activity+.018*g.Veterans-.66*gap-.59*squeeze+market*.6,
                [Direction62.Youth]=4+.70*youth+.044*g.Youth+.025*g.Term+.53*age+.47*squeeze-.56*ambition+bench+gap*.25,
                [Direction62.Rebuild]=2+turnover+age+.041*g.Trade+.018*g.Term-.61*ambition-.5*power+.52*squeeze+gap*.55-.018*g.Loyalty
            };
            if(s.Strength>=(Lower7(t)?73:80) && s.Shallow<=2 && gap<=5 &&
                (s.Target<=6 || s.Games>=24 && s.Rank<=4))
                scores[Direction62.Cup]=10+ambition+power+bench+.032*g.Stars+.035*g.Risk-.025*g.Thrift-.75*squeeze-.42*gap;
            if(youth<1)scores.Remove(Direction62.Youth);
            if(a.Since>=0 && scores.ContainsKey(a.Course))
                scores[a.Course]+=a.Board17?.ProjectEnd>SeasonYear && gap<6?2.2:1;
            double high=scores.Values.Max();
            var pick=scores.Where(x=>high-x.Value<=1.4).OrderBy(x=>
                -Math.Log(Draw17(t,"course/"+x.Key))*Math.Exp((high-x.Value)*1.6)).ThenBy(x=>x.Key).First().Key;
            why=new[]{"глубина состава и доверие к ядру","сильное ядро и высокие ожидания","место в таблице и доступные усиления",
                "готовый резерв и истекающие контракты","обновление ядра и снижение обязательств"}[(int)pick];
            Trace62(t,"план "+pick+" · "+string.Join(" / ",scores.OrderByDescending(x=>x.Value).Select(x=>x.Key+" "+x.Value.ToString("F1"))));
            return pick;
        }

        int Grade17(int t)=>Head(t)==null?70:Grade(Head(t));

        void OpenPlans17()
        {
            if(Forming23)return;
            var table=Standings();
            foreach(int t in Playing16)
            {
                var a=Office62(t);var prior=a.Board17;
                if(prior?.Year==SeasonYear)continue;
                bool late=Day>August(SeasonYear);
                bool carry=prior!=null && prior.Year==SeasonYear-1;
                if(prior!=null)ReturnInterimV2(t);
                var s=SnapshotFor62(t,table);
                string reason="действующий план";
                Direction62 start=a.Course;
                if(!Managed(t) && (!late || a.Since<0) && (!carry || prior.HoldUntil<=Day))
                    start=Recommend62(s,out reason);
                // Targets are frozen BEFORE bidding. 0 = no cup target, 1 = berth, 2..5 = series won + 1.
                int cup=s.Target<=4 && start==Direction62.Cup && s.Strength>=82?4:
                    s.Target<=6 && s.Strength>=79?3:s.Target<=9 && s.Strength>=77?2:
                    s.Target<=16 || start==Direction62.Playoffs || start==Direction62.Cup?1:0;
                var b=a.Board17=new Mandate17{Version=2,Year=SeasonYear,Fixed=Day,Target=s.Target,Original=start,
                    Cup=late?0:cup,Late=late,Coach=HeadName(t),Style=ClubStyle(t),Decision="поддержка",
                    Goal=late?"переход со старого слота":$"место {s.Target}, ядро {s.Strength:F1}, {Titles17[(int)start]}",
                    Horizon=start==Direction62.Rebuild || start==Direction62.Youth?2+a.Manager.Term/65:1,
                    ReviewDue=Fixtures7(t,SeasonYear).Where(f=>f.Home==t || f.Away==t).Select(f=>f.Day).DefaultIfEmpty(August(SeasonYear+1)-1).Max(),
                    Failures=carry?prior.Failures:0,PreviousBet=carry?prior.Bet:null,
                    HoldUntil=carry?prior.HoldUntil:0,CutRentals=carry && prior.CutRentals && prior.HoldUntil>Day,
                    Crisis=carry && prior.Crisis,BeforeCrisis=carry?prior.BeforeCrisis:start};
                b.ProjectEnd=carry && start==a.Course && prior.ProjectEnd>SeasonYear?prior.ProjectEnd:SeasonYear+b.Horizon;
                a.History17.RemoveAll(x=>x.Year<SeasonYear-3);
                if(carry)
                {
                    if(Post23(t,0)==null)b.Vacancy18=prior.Vacancy18;
                    // June/July signings are first assessed in the coming season.
                    // The prior decision and the original transaction keep their own IDs.
                    foreach(var h in prior.Additions.Where(x=>x.ForYearV2==SeasonYear &&
                        (s.Roster.Any(p=>p.Id==x.Player) || s.Reserve.Any(p=>p.Id==x.Player))))
                    {
                        b.Additions.Add(h);
                        if(h.Purpose=="усиление" && b.Bet==null)b.Bet=h.Plan;
                    }
                    b.Contacts.AddRange(prior.Contacts.Where(x=>x.Until>Day));
                    b.Alternative=prior.Alternative?.Until>=Day?prior.Alternative:null;
                    b.RequestsV2.AddRange(prior.RequestsV2.Where(x=>x.Day>=Day-14));
                    if(prior.FocusUntilV2>=Day)
                    {
                        b.FocusV2=prior.FocusV2;
                        b.FocusUntilV2=prior.FocusUntilV2;
                    }
                    a.Warnings=0;
                }
                if(late && a.Warnings>0)
                {
                    var dates=ReviewDatesV2(t,s.Games).Take(6).ToArray();
                    if(dates.Length==0)a.Warnings=0;
                    else
                    {
                        b.WarningGames=s.Games;b.WarningPoints=s.Points;b.DueGames=s.Games+dates.Length;
                        b.Required=dates.Length;b.ReviewDue=dates.Last();
                        b.Decision="повторная оценка";b.LastGame=Day;
                    }
                }
                if(!Managed(t) && (!late || a.Since<0))
                {
                    a.Reason=reason;a.Course=a.Pending=start;a.Confirm=1;a.Since=Day;
                }
                Record17(t,"задача",b.Goal);
            }
        }

        void Adopt17(Snapshot62 s,Direction62 next,string trigger,string reason)
        {
            int t=s.Team;var a=Office62(t);var b=a.Board17;
            var old=a.Course;
            if(b!=null && next!=old && next!=Direction62.Recovery)
            {
                b.Horizon=next==Direction62.Rebuild || next==Direction62.Youth?2+a.Manager.Term/65:1;
                b.ProjectEnd=SeasonYear+b.Horizon;
            }
            if(!Managed(t))
            {
                if(old!=next || a.Since<0)a.Since=Day;
                a.Course=a.Pending=next;a.Confirm=1;a.Reason=reason;
                if(old!=next)
                {
                    a.Urgent=true;
                    if(b!=null)b.Reconsider=Day;
                    if(Day-a.PublicDay>=35)
                    {
                        Log("Правление «"+Hockey.Clubs[t]+"» меняет курс. Новый приоритет — "+Titles17[(int)next]+".");
                        a.PublicDay=Day;
                    }
                }
            }
            else MailTo(t,"Правление",trigger,reason+". Рекомендация — "+Titles17[(int)next]+". Решение остаётся за вами.",Day);
            Record17(t,trigger,reason,before:old);
        }

        // Capture intent when quoting, before movement or cash changes. A loaded
        // bid with no intent is explicitly unknown, even if the club now wants a cup.
        string Purpose17(int t,Player p,int wage,int fee,int role=-1,int years=0,int signing=0)
        {
            if(t<0 || p==null || Managed(t))return null;
            var a=Offices62.Find(o=>o.Team==t);
            var b=a?.Board17;
            if(b==null)return null;
            // Delayed offers carry their original quote. Begin41 at settlement must not invent one.
            if(role>=0 || p.Team>=0 && Domestic82(t,p))QuoteV2(t,p,b,wage,fee,role,years,signing);
            if(Players.Any(q=>q.Team==t && q!=p && q.Position==p.Position && q.ReturnDay>Day+6) &&
                Players.Count(q=>q.Team==t && q!=p && q.Position==p.Position && !q.Relief && !q.Retired && q.ReturnDay<=Day)<RoleSlots(p.Position))
                return "замена";
            if(!b.CutRentals && (a.Course==Direction62.Cup || a.Course==Direction62.Playoffs) &&
                (Deadline62 || p.AgeIn(SeasonYear)>=27 || fee>0 || wage>=30))return "усиление";
            return "развитие";
        }

        internal void ValidatePlans17()
        {
            ValidateStaffYear18();
            if(Promoted18.Any(p=>p==null || p.Role!=0 || p.Price<=0 || p.Price>StaffMax232 ||
                !Candidates.Any(x=>x.Name==p.Name && (x.Role==1 || x.Role==2))) ||
                Promoted18.GroupBy(p=>PersonKey18(p.Name)).Any(g=>g.Count()!=1))
                throw new System.IO.InvalidDataException("Проверьте назначения тренеров.");
            if(Offices62.GroupBy(x=>x.Team).Any(g=>g.Count()!=1))throw new System.IO.InvalidDataException("Повтор офиса.");
            foreach(var a in Offices62.Where(x=>x.Board17!=null))
            {
                var b=a.Board17;
                if(b.Alternative!=null && (string.IsNullOrEmpty(b.Alternative.Lost) || b.Alternative.Slot<0 || b.Alternative.Slot>6 ||
                    b.Alternative.Limit<=0 || b.Alternative.Until<0) || !ValidInterimV2(a.Team,b) || !ValidEvidenceV2(b) || (b.Version!=1 && b.Version!=2) || b.Year>SeasonYear || b.Fixed<August(b.Year) || b.Cup<0 || b.Cup>5 ||
                    !ValidVacancy18(b.Vacancy18) || b.Required<0 || b.DueGames<0 || b.DueGames>0 && b.DueGames<=b.WarningGames ||
                    b.Additions.GroupBy(x=>x.Deal).Any(g=>g.Count()>1) ||
                    a.History17.Any(x=>x.Team!=a.Team || x.Year>b.Year) ||
                    a.History17.GroupBy(x=>new{x.Year,x.Number}).Any(g=>g.Count()>1))
                    throw new System.IO.InvalidDataException("Проверьте версию и историю решений правления.");
            }
        }

        void Deal17(Decision41 d,Player p)
        {
            int t=d.Buyer;
            if(t<0 || t>=Accounts.Length)return;
            var a=Offices62.Find(x=>x.Team==t);var b=a?.Board17;
            if(b==null || b.Year!=SeasonYear)return;
            if(d.Kind=="продление" || d.Kind=="вызов" || d.Kind=="выпуск МХЛ")
            {
                CoverAlternativeV2(t,p);
                if(b.Closed || b.Crisis || b.CutRentals)Record17(t,d.Kind,p.Id,d.Id,d.CashAfter-d.CashBefore);
                return;
            }
            if(d.Kind!="обмен" && d.Kind!="переход" && d.Kind!="свободный агент")return;
            if(d.Seller>=0 && d.Seller!=t && Offices62.Find(o=>o.Team==d.Seller)?.Board17!=null)
                Record17(d.Seller,"отдан игрок",p.Id,d.Id,d.SellerCashAfter-d.SellerCashBefore);
            string purpose=d.Intent17??"неизвестно";
            bool push=purpose=="усиление";
            CoverAlternativeV2(t,p);
            var request=d.Intent17==null?null:b.RequestsV2.Find(q=>q.Player==p.Id && q.Day>=Day-14);
            b.RequestsV2.RemoveAll(q=>q.Player==p.Id);
            if(request!=null && request.Slot==FocusSlotV2(t))b.FocusV2=b.FocusUntilV2=-1;
            if(!b.Closed || request!=null)
            {
                var row=b.Closed?null:ClubRow7(t,SeasonYear);
                int role=d.Role17>=0?d.Role17:request?.Role??-1;
                b.Additions.Add(new Addition17{Day=Day,Deal=d.Id,Player=d.Player,Sent=d.Other,Purpose=purpose,
                    Plan=d.Plan17,Role=p.Position+" · "+(role<0?"роль неизвестна":Hockey.Roles[role]),Cost=d.CashBefore-d.CashAfter,
                    ForYearV2=b.Closed?b.Year+1:b.Year,RequestV2=request,SentWageV2=d.OtherWage,FutureV2=d.FutureAfter-d.FutureBefore,
                    Wage=d.Wage,End=d.End,Annual=d.PayrollAfter-d.PayrollBefore,Games=row?.Played??0,Points=row?.Points??0});
                if(!b.Closed && push && b.Bet==null)b.Bet=d.Plan17;
            }
            Record17(t,purpose,p.Id+(request==null?"":" · "+request.SummaryV2),d.Id,d.CashAfter-d.CashBefore);
        }
    }
}
