using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        void BoardReview62()
        {
            TableRow[] standings=null;
            foreach(int t in Playing16)
            {
                var a=Office62(t);
                if(a.LastCheck==Day) continue;
                a.LastCheck=Day;
                var b=a.Board17;
                if(b!=null && (b.Coach!=HeadName(t) || b.Style!=ClubStyle(t)))ChangeCoach17(t);
                if(Managed(t))continue;
                var expiring=StaffDeals.Where(x=>x.Club==t && x.Role<5 && x.Until<=Day).ToArray();
                bool scheduled=a.Since<0 || Day-a.Review>=21 && (Day+t)%3==0;
                if(b!=null && b.Closed)scheduled=false;
                bool vacancy=Head(t)==null && (Day+t)%7==0;
                if(!scheduled && !vacancy && expiring.Length==0) continue;
                if(standings==null) standings=Standings();
                var s=SnapshotFor62(t,standings);
                if(scheduled)
                {
                    Revisit62(s);
                    a.Review=Day;
                }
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
            if(s.Cash17?.Danger==true || s.Cash17?.Gap>0 && s.Cash17.Low<cost*Million41*3)return false;
            return Cash[s.Team]>=ProtectedFunds(s.Team)+cost &&
                s.Low>=cost && (s.Horizon[1].FreeCash>=0 || cost<=s.Balance*.12);
        }

        bool Appoint62(Snapshot62 s,StaffCandidate next)
        {
            var result=Hire232(Computer232(s.Team),next,null,Request23(next,null),Fee23(next,null),true);
            if(!result.Applied)return false;
            s.Low-=result.Cost/1e6;
            return true;
        }

        void Retain62(Snapshot62 s,StaffContract d)
        {
            if(d==null || d.Until>Day || Managed(s.Team))return;
            int t=s.Team;
            int price=Renewal232(d);
            if(CanPayStaff62(s,price) && !(Office62(t).Course==Direction62.Recovery && d.Role>0 && StaffValue(d.Role,t)<84))
            {
                var result=Contract232(Computer232(t),d,true,true);
                if(result.Applied){s.Low-=result.Cost/1e6;return;}
            }
            RemoveStaff232(d);
            if(d.Role==0)ChangeCoach17(t);
            Log(Hockey.Clubs[t]+" · истёк договор "+d.Name+". Обязанности принимает штатный специалист.");
            Trace62(t,"не продлён договор · экономия "+price+" млн · "+d.Name);
        }

        internal bool HeadReview62(Snapshot62 s,bool review)
        {
            int t=s.Team;
            var a=Office62(t);var b=a.Board17;
            if(b==null)return false;
            var current=Post23(t,0);
            bool expired=current!=null && current.Until<=Day;
            if(!Managed(t) && (expired || current==null))
                return Replace17(s,current,a.Warnings>=2?6:0,expired);
            if(!review || b.Closed || s.Games==0)return false;
            var recent=Form17For(t).TakeWhile(x=>x.Day>Accounts[t].LastBoardReview).Take(12).ToArray();
            if(recent.Length==0)return false;
            int last=recent[0].Day;
            if(last<=b.LastGame || b.DueGames>0 && s.Games<b.DueGames)return false;
            bool follow=b.DueGames>0;
            if(!follow && s.Games-b.LastDiscussion<4)return false;
            int losses=recent.TakeWhile(x=>x.Lost).Count();
            double rate=recent.Sum(x=>x.Points)/(2.0*recent.Length);
            bool slump=losses>=5 || recent.Length>=10 && recent.Take(10).Sum(x=>x.Points)<=7;
            if(!follow && !slump && (s.Games<18 || s.Rank<=b.Target))return false;
            b.LastGame=last;b.LastDiscussion=s.Games;
            var g=a.Manager;
            int deficit=s.Rank-b.Target;
            int left=Fixtures7(t,SeasonYear).Count(x=>x.Day>Day && (x.Home==t || x.Away==t));
            double tough=recent.Count(x=>ProfileFor(x.Rival).Target+3<b.Target)*.32;
            var adds=b.Additions.Where(x=>x.Purpose=="усиление" && s.Games>=x.Games+5).ToArray();
            var latest=adds.LastOrDefault();
            double failed=latest!=null && s.Points-latest.Points<s.Games-latest.Games?1.3:0;
            int bench=adds.Count(x=>x.Available>=5 && x.Starts*2<x.Available);
            double shortage=s.Injured*1.35+Math.Max(0,s.Shallow-1)+recent.Count(x=>x.Technical)*1.25;
            double trust=4.2+(Accounts[t].Trust-60)*.025+g.Tolerance*.029+g.Patience*.014+(a.Course==Direction62.Rebuild?1.8:0);
            double evidence=Math.Min(1,recent.Length/10.0);
            double score=(.52-rate)*12*evidence+Math.Min(6,losses)*.54+
                Math.Max(-6,deficit)*(left<16?.92:.56)+Math.Max(-2,Math.Min(2,(s.Strength-(Lower7(t)?72:79))*.47))+
                (b.Target<=6?1.7:b.Target>=15?-1.4:0)+failed+Math.Min(2,bench)+
                Math.Min(1.3,s.Needs.Mismatch*.15)+Math.Min(1,(50-s.Mood)*.04)-tough-shortage;
            int earned=s.Points-b.WarningPoints;
            bool recovered=follow && earned>=b.Required;
            bool poor=!recovered && score>=trust && (s.Games>=18 || slump);
            string reason=$"место {s.Rank} при цели {b.Target}, поражений подряд {losses}, темп {rate:P0}, "+
                $"осталось игр {left}, травмы лидеров {s.Injured}, сильных соперников {recent.Count(x=>ProfileFor(x.Rival).Target+3<b.Target)}, "+
                (shortage>=3?"не хватает здоровых игроков":bench>0?"новички не получают практику":failed>0?"нет отдачи от усиления":"оценка игры состава");
            if(follow)reason+=$". Набрано {earned} при задаче {b.Required}";
            b.DueGames=b.Required=0;
            bool search=false;
            if(poor)
            {
                a.Warnings=follow?a.Warnings+1:1;
                search=a.Warnings>=2 && s.Games>=24 && !Protected17(t);
                b.Decision=search?"поиск":"предупреждение";
                int games=Math.Min(Math.Max(1,left),5+g.Patience/35);
                b.WarningGames=s.Games;b.WarningPoints=s.Points;
                b.DueGames=s.Games+games;b.Required=games+(b.Target<=6?1:0);
                b.ReviewDue=Fixtures7(t,SeasonYear).Where(x=>x.Day>Day && (x.Home==t || x.Away==t)).OrderBy(x=>x.Day)
                    .Skip(games-1).Select(x=>x.Day).DefaultIfEmpty(Day).First();
                reason+=$". Задача на {games} игр — {b.Required} очк.";
                if(Protected17(t))reason+=" Действует защита после назначения.";
            }
            else
            {
                a.Warnings=0;b.Decision="поддержка";
                b.ReviewDue=Day+21;
                if(recovered)reason+=". Задача выполнена, предупреждение снято";
            }
            Record17(t,follow?"срок проверки":slump?"спад":"обсуждение",reason);
            Trace62(t,b.Decision+" · "+reason);
            if(Managed(t))
            {
                MailTo(t,"Правление","Главный тренер · "+b.Decision,reason+
                    ". Сохранить штаб или пригласить замену можно в разделе «Штаб».",Day);
                return false;
            }
            if(poor && Day-a.PublicDay>=35)
            {
                Log("В «"+Hockey.Clubs[t]+"» обсудили игру команды. Штабу поставлена задача на ближайшие матчи.");
                a.PublicDay=Day;
            }
            return search && Replace17(s,current,Math.Min(10,3+score-trust),false);
        }

        bool Protected17(int t)=>Accounts[t].LastBoardReview>=0 && Day-Accounts[t].LastBoardReview<120;

        bool Replace17(Snapshot62 s,StaffContract current,double urgency,bool expired)
        {
            int t=s.Team;var a=Office62(t);var b=a.Board17;
            if(Managed(t) || current!=null && !expired && (Protected17(t) || s.Games<24))return false;
            int exit=Severance62(current);
            double incumbent=BenchScore62(s,Head(t));
            double threshold=incumbent+(expired?2:1)-urgency;
            var options=PeopleMarket.Where(p=>p.Role==0 && (p.Origin==null || MarketOrigin(p)=="Свободен") &&
                    !StaffDeals.Any(d=>d.Name==p.Name))
                .Select(p=>new{Candidate=p,Cost=Request23(p,null)+Fee23(p,null,t)+exit})
                .Where(x=>CanPayStaff62(s,x.Cost))
                .Select(x=>new{Person=x.Candidate,x.Cost,Score=BenchScore62(s,x.Candidate)-(.06+.001*a.Manager.Thrift)*x.Cost})
                .Where(x=>current==null || x.Score>=threshold)
                .OrderByDescending(x=>x.Score).ThenBy(x=>x.Person.Name,StringComparer.Ordinal);
            foreach(var x in options)
            {
                if(StaffAvailability232(t,x.Person,null)!=null || !Appoint62(s,x.Person))continue;
                Record17(t,"назначение",Hockey.Styles[Preferred41(x.Person)]+" · компенсация "+exit,
                    x.Person.Name,-x.Cost*Million41);
                return true;
            }
            if(expired)
            {
                if(urgency>=5)
                {
                    RemoveStaff232(current);
                    ChangeCoach17(t);
                    Log(Hockey.Clubs[t]+" · тренер не продлён после оценки сезона. Команду принял штатный специалист.");
                }
                else Retain62(s,current);
                b.Decision=StaffDeals.Contains(current)?"продление":"непродление";
                Record17(t,"окончание договора","равноценной замены в бюджете нет",current.Name);
            }
            else if(current!=null)
            {
                b.Decision="поиск";
                Record17(t,"сохранение штаба","нет согласованной замены с учётом стиля, оклада и компенсации");
            }
            return false;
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
                    !StaffDeals.Any(d=>d.Name==p.Name) && CanPayStaff62(s,exit+Request23(p,null)+Fee23(p,null)))
                .Select(p=>new { Person=p, Gain=Grade(p)-StaffValue(role,t)+Math.Min(4,.45*priority)+
                    Focus62(s,p)-price*(exit+p.Price-(expired?current?.Salary??0:0)) })
                .OrderByDescending(x=>x.Gain).FirstOrDefault();
            if(candidate==null || candidate.Gain<(expired?1:4))
            {
                Retain62(s,current);
                return;
            }
            if(!Appoint62(s,candidate.Person)){Retain62(s,current);return;}
            a.StaffDay=Day;
        }
    }
}
