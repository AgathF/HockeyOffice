using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        void BoardReview62()
        {
            TableRow[] standings=null;
            foreach(int t in Hockey.Teams.Where(x=>!Managed(x)))
            {
                var a=Office62(t);
                if(a.LastCheck==Day) continue;
                a.LastCheck=Day;
                var expiring=StaffDeals.Where(x=>x.Club==t && x.Role<5 && x.Until<=Day).ToArray();
                bool scheduled=a.Since<0 || Day-a.Review>=21 && (Day+t)%3==0;
                bool vacancy=Head(t)==null && (Day+t)%7==0;
                if(!scheduled && !vacancy && expiring.Length==0) continue;
                if(standings==null) standings=Standings();
                var s=SnapshotFor62(t,standings);
                if(scheduled) Revisit62(s);
                bool changed=false;
                if(scheduled || vacancy || expiring.Any(d=>d.Role==0))
                    changed=HeadReview62(s,scheduled);
                foreach(var d in expiring.Where(x=>x.Role>0))
                    Assistant62(s,d.Role,true);
                if((changed || scheduled && Day-a.StaffDay>=75 && (Day+t)%4!=0) && expiring.All(d=>d.Role==0))
                {
                    int role=Enumerable.Range(1,4).OrderByDescending(i=>Department62(s,i)+
                        (78-StaffValue(i,t))*.5).First();
                    Assistant62(s,role,false);
                }
                if(scheduled)
                {
                    a.Year=SeasonYear; a.Points=s.Points; a.Games=s.Games;
                }
            }
        }

        double BenchScore62(Snapshot62 s,StaffCandidate head)
        {
            if(head==null) return 65;
            int style=Preferred41(head);
            var card=CoachCard.Find(head.Name);
            var group=s.Roster.Take(18).ToArray();
            double fit=group.Select(p=>EstimatedFit(p,s.Team,style)-p.Overall).DefaultIfEmpty().Average();
            double change=style==ClubStyle(s.Team)?0:group.Count(p=>EstimatedFit(p,s.Team,style)<
                EstimatedFit(p,s.Team,ClubStyle(s.Team))-3)*.65+1.6;
            double development=card==null ? Grade(head)-75 :
                (card.Youth-75)*Math.Min(.65,s.Young/10.0)+(card.Stars-75)*group.Count(p=>p.Overall>=83)/18.0+
                (card.Veterans-75)*group.Count(p=>p.AgeIn(s.Year)>=30)/18.0;
            return .46*Grade(head)+.54*(head.StyleRating(style)+ChangeOf(head.Name))+
                .32*development+.9*fit-change;
        }

        int Severance62(StaffContract d)
        {
            if(d==null || d.Until<=Day) return 0;
            int salary=d.Salary>0 ? d.Salary : NamedStaff41(d.Name)?.Price??0;
            return (int)Math.Ceiling(.35*salary*(d.Until-Day)/365.0);
        }

        bool CanPayStaff62(Snapshot62 s,int cost)
        {
            if(cost==0) return true;
            return Cash[s.Team]>=ProtectedFunds(s.Team)+cost &&
                s.Low>=cost && (s.Horizon[1].FreeCash>=0 || cost<=s.Balance*.12);
        }

        void ChangeStaff62(Snapshot62 s,StaffContract old,StaffCandidate next,int charge)
        {
            int t=s.Team;
            int exit=Severance62(old);
            if(old!=null) EndStaffContract(old);
            if(charge+exit>0)
                Post(t,new ClubEntry {Day=Day,StaffCost=(charge+exit)*Million41,
                    Description="Штаб · "+next.Name+" · контракт "+charge+" млн ₽, компенсация "+exit+" млн ₽"});
            if(next.Origin!=null && !ReleasedOutside.Contains(next.Name)) ReleasedOutside.Add(next.Name);
            StaffDeals.Add(new StaffContract {Name=next.Name,Club=t,Role=next.Role,Salary=charge,Until=Day+365,Previous=70});
            if(next.Role==0)
            {
                HeadMoves++;
                Accounts[t].LastBoardReview=Day;
                Office62(t).Urgent=true;
            }
            else { StaffMoves++; SetStaffValue(next.Role,t,Grade(next)); }
            s.Low-=charge+exit;
            Changed62(t);
            Trace62(t,"штаб · "+next.Name+" · контракт "+charge+" · компенсация "+exit);
            Log("Клуб «"+Hockey.Clubs[t]+"» · "+StaffCandidate.Roles[next.Role]+" · "+next.Name+
                (old==null?".":" сменяет специалиста "+old.Name+"."));
        }

        void Retain62(Snapshot62 s,StaffContract d)
        {
            if(d==null || d.Until>Day) return;
            int t=s.Team;
            if(d.Salary>0 && (!CanPayStaff62(s,d.Salary) ||
                Office62(t).Course==Direction62.Recovery && d.Role>0 && StaffValue(d.Role,t)<84))
            {
                EndStaffContract(d);
                SetStaffValue(d.Role,t,d.Previous);
                Log(Hockey.Clubs[t]+" · истёк договор "+d.Name+". Обязанности принимает штатный специалист.");
                Trace62(t,"не продлён договор · экономия "+d.Salary+" млн · "+d.Name);
                Changed62(t);
                return;
            }
            if(d.Salary>0)
            {
                Post(t,new ClubEntry{Day=Day,StaffCost=d.Salary*Million41,Description="Продление штаба · "+d.Name});
                s.Low-=d.Salary;
            }
            d.Until=Day+365;
            Changed62(t);
        }

        internal bool HeadReview62(Snapshot62 s,bool review)
        {
            int t=s.Team;
            if(Managed(t)) return false;
            var a=Office62(t);
            var current=StaffDeals.FirstOrDefault(x=>x.Club==t && x.Role==0);
            bool expired=current!=null && current.Until<=Day;
            int last=Accounts[t].LastBoardReview;
            bool grace=last>=0 && Day-last<120;
            double results=s.Rank-s.Target+.75*(s.Strength-80)-s.Injured*1.6-
                Math.Max(0,s.Shallow-1)-s.Trend*9-s.Climate*.22+(50-s.Mood)*.09;
            double bar=4.0+.04*a.Manager.Tolerance+(a.Course==Direction62.Rebuild?3:0);
            if(review)
            {
                if(a.Year!=SeasonYear) a.Warnings=0;
                bool poor=s.Games>=18 && results>=bar && s.Rank>s.Target && !grace;
                a.Warnings=poor && (a.Year!=SeasonYear || s.Games>a.Games) ? a.Warnings+1 :
                    poor ? a.Warnings : 0;
                if(a.Warnings==1 && current!=null && Day-a.PublicDay>=35)
                {
                    Log("По данным прессы · в «"+Hockey.Clubs[t]+"» обсуждают работу штаба после отставания от цели.");
                    a.PublicDay=Day;
                }
            }
            if(current!=null && !expired && (a.Warnings<2 || grace || s.Games<24 || results<bar))
            {
                Trace62(t,"тренер остаётся · игр "+s.Games+", проверок с отставанием "+a.Warnings+", травм "+s.Injured);
                return false;
            }
            int exit=Severance62(current);
            double incumbent=BenchScore62(s,Head(t));
            var best=PeopleMarket.Where(p=>p.Role==0 && (p.Origin==null || MarketOrigin(p)=="Свободен") &&
                    !StaffDeals.Any(d=>d.Name==p.Name) && CanPayStaff62(s,p.Price+exit))
                .Select(p=>new { Candidate=p, Score=BenchScore62(s,p)-(.06+.001*a.Manager.Thrift)*(p.Price+exit) })
                .OrderByDescending(x=>x.Score).FirstOrDefault();
            double threshold=incumbent+(expired?2:1)-Math.Min(9,Math.Max(0,results-bar)*.8);
            if(best==null || current!=null && best.Score<threshold)
            {
                Trace62(t,"нет доступной замены с учётом стиля и компенсации");
                Retain62(s,current);
                return false;
            }
            ChangeStaff62(s,current,best.Candidate,best.Candidate.Price);
            a.Warnings=0;
            return true;
        }

        double Department62(Snapshot62 s,int role)
        {
            switch(role)
            {
                case 1:return s.Needs.Power+(ClubStyle(s.Team)==1?2:0);
                case 2:return s.Needs.Kill+(ClubStyle(s.Team)==3?2:0);
                case 3:return Math.Max(s.Needs.Gap[5],s.Needs.Gap[6]);
                default:return Math.Max(0,(55-s.Mood)*.35-s.Climate*.5)+Math.Min(3,s.Young*.3);
            }
        }

        double Focus62(Snapshot62 s,StaffCandidate candidate)
        {
            if(candidate.Role==4) return candidate.Profile==(s.Mood<45?1:0) ? 1.5 : 0;
            int skill=SpecialtySkill41(candidate);
            if(skill<0) return 0;
            var group=s.Roster.Where(p=>Keeper42(p)==(candidate.Role==3));
            return group.Select(p=>IndividualFit41(p,skill)).DefaultIfEmpty().Average();
        }

        void Assistant62(Snapshot62 s,int role,bool expired)
        {
            int t=s.Team;
            var a=Office62(t);
            var current=StaffDeals.FirstOrDefault(d=>d.Club==t && d.Role==role);
            int exit=Severance62(current);
            double priority=Department62(s,role);
            double price=.20+a.Manager.Thrift*.003;
            var candidate=PeopleMarket.Where(p=>p.Role==role && !p.Name.Contains(" · ") &&
                    !StaffDeals.Any(d=>d.Name==p.Name) && CanPayStaff62(s,exit+p.Price))
                .Select(p=>new { Person=p, Gain=Grade(p)-StaffValue(role,t)+Math.Min(4,.45*priority)+
                    Focus62(s,p)-price*(exit+p.Price-(expired?current?.Salary??0:0)) })
                .OrderByDescending(x=>x.Gain).FirstOrDefault();
            if(candidate==null || candidate.Gain<(expired?1:4))
            {
                Retain62(s,current);
                return;
            }
            ChangeStaff62(s,current,candidate.Person,candidate.Person.Price);
            a.StaffDay=Day;
        }
    }
}
