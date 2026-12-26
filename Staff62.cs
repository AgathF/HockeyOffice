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
                if(b?.Interim!=null && (Managed(t) && !b.Interim.ByManager || Day>=b.Interim.Until ||
                    b.Interim.DecideBy>0 && Day>=b.Interim.DecideBy))
                {
                    if(Managed(t) && !b.Interim.ByManager)ReturnInterimV2(t);
                    else ReviewInterimV2(SnapshotFor62(t));
                }
                if(b!=null && (b.Coach!=HeadName(t) || b.Style!=ClubStyle(t)))
                {
                    if(b.Interim!=null && b.Coach==HeadName(t))
                    {
                        // A manager's tactical edit must not erase the six-game trial.
                        b.Style=ClubStyle(t);
                        if(b.Alternative?.Style!=b.Style)b.Alternative=null;
                        Changed62(t);
                    }
                    else ChangeCoach17(t);
                }
                if(Managed(t))
                {
                    if(SearchDue18(t,b))
                    {
                        var owner=SnapshotFor62(t);
                        HeadReview62(owner,true);
                    }
                    continue;
                }
                var expiring=StaffDeals.Where(x=>x.Club==t && x.Role<5 && x.Until<=Day).ToArray();
                bool scheduled=a.Since<0 || Day-a.Review>=21 && (Day+t)%3==0;
                if(b!=null && b.Closed)scheduled=false;
                bool vacancy=SearchDue18(t,b);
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
                    changed=HeadReview62(s,scheduled || vacancy);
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
            double fit=group.Select(p=>EstimatedFit(p,s.Team,style)-Estimate9(s.Team,p)).DefaultIfEmpty().Average();
            double change=style==ClubStyle(s.Team)?0:group.Count(p=>EstimatedFit(p,s.Team,style)<
                EstimatedFit(p,s.Team,ClubStyle(s.Team))-3)*.65+1.6;
            double development=card==null ? Grade(head)-75 :
                (card.Youth-75)*Math.Min(.65,s.Young/10.0)+(card.Stars-75)*group.Count(p=>Estimate9(s.Team,p)>=83)/18.0+
                (card.Veterans-75)*group.Count(p=>p.AgeIn(s.Year)>=30)/18.0;
            return .46*Grade(head)+.54*(head.StyleRating(style)+ChangeOf(head.Name))+
                .32*development+.9*fit-change;
        }

        decimal Severance62(StaffContract d)
        {
            if(d==null || d.Until<=Day) return 0;
            return StaffPay30.Up(.35m*RemainingStaff30(d)/365m,Nhl82.Is(d.Club));
        }

        bool CanPayStaff62(Snapshot62 s,decimal cost)
        {
            return StaffBlock18(s,cost)==null;
        }

        string StaffBlock18(Snapshot62 s,decimal cost,bool head=true)
        {
            if(cost==0)return null;
            if(s.Cash17?.Danger==true)return "угроза текущим выплатам";
            if(s.Cash17?.Gap>0 && s.Cash17.Low<cost*Million41*3)return "разрыв и недостаточный резерв на 35 дней";
            if(Money(s.Team)<StaffPay30.Cash(ProtectedFunds(s.Team)+cost))return "защищённые средства";
            var cal=s.Cash17?.Calendar;
            if(cal!=null && !Managed(s.Team))
            {
                // Appointments are prepaid. Replace the tentative hiring request
                // with the actual offer, never pay the assistant twice.
                long room=cal.Free+(head?cal.HeldHead:0);
                if(room<cost*Million41)return "не покрыт платёжный календарь до августа";
            }
            if(s.Low<(double)cost)return "минимальный остаток бюджета ниже цены";
            if(s.Horizon[1].FreeCash<0 && (double)cost>s.Balance*.12)return "обязательства следующего года";
            return null;
        }

        bool Appoint62(Snapshot62 s,StaffCandidate next)
        {
            var result=Hire232(Computer232(s.Team),next,null,Request23(next,null,s.Team),Fee23(next,null,s.Team),true);
            if(!result.Applied)return false;
            s.Low-=result.Cost/1e6;
            return true;
        }

        void Retain62(Snapshot62 s,StaffContract d)
        {
            if(d==null || d.Until>Day || Managed(s.Team))return;
            int t=s.Team;
            decimal price=Renewal232(d);
            if(StaffBlock18(s,price,d.Role==0)==null && !(Office62(t).Course==Direction62.Recovery && d.Role>0 && StaffValue(d.Role,t)<84))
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
            if(b.Interim!=null)return ReviewInterimV2(s);
            var current=Post23(t,0);
            bool expired=current!=null && current.Until<=Day;
            if(expired && !Managed(t))return Replace17(s,current,a.Warnings>=2?6:0,true);
            if(current!=null && !expired)return SportingReview18(s,current,review);
            SportingReview18(s,null,review);
            if(Managed(t)){ManagerVacancy18(s);return false;}
            return SearchDue18(t,b) && Replace17(s,null,0,false);
        }

        bool SportingReview18(Snapshot62 s,StaffContract current,bool review)
        {
            int t=s.Team;
            var a=Office62(t);var b=a.Board17;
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
            var dates=ReviewDatesV2(t,s.Games);
            int left=dates.Length;
            var assessment=EvidenceV2For(s,recent);
            int bench=assessment.Bench;
            double shortage=assessment.Shortage;
            string units=Units18(s,recent,out var unitPressure);
            double trust=4.2+(Accounts[t].Trust-60)*.025+g.Tolerance*.029+g.Patience*.014+(a.Course==Direction62.Rebuild?1.8:0);
            double evidence=Math.Min(1,recent.Length/10.0);
            double score=(assessment.Expected-rate)*12*evidence+Math.Min(6,losses)*.54+
                Math.Max(-6,deficit)*(left<16?.92:.56)+assessment.Strength+
                (b.Target<=6?1.7:b.Target>=15?-1.4:0)+Math.Min(2,bench)+unitPressure+
                Math.Min(1.3,s.Needs.Mismatch*.15)+Math.Min(1,(50-s.Mood)*.04)-shortage;
            int earned=s.Points-b.WarningPoints;
            bool recovered=follow && earned>=b.Required;
            bool outsideControl=assessment.Recruiting>0 || shortage>=3 || recent.Count(x=>x.Technical)>=2;
            bool poor=left>0 && !recovered && score>=trust && (s.Games>=18 || slump) &&
                (!outsideControl || bench>0 && shortage<3);
            string reason=$"место {s.Rank} при цели {b.Target}, поражений подряд {losses}, темп {rate:P0}, "+
                $"осталось игр {left}, {units}. "+assessment.Reason;
            int previousRequired=b.Required;
            if(follow)reason+=$". Набрано {earned} при задаче {b.Required}";
            if(current==null)
            {
                ReviewVacancy18(s,assessment,recent,dates,reason,slump,follow);
                return false;
            }
            b.DueGames=b.Required=0;
            bool search=false;
            if(poor)
            {
                a.Warnings=follow?a.Warnings+1:1;
                if(follow && TryInterimV2(s,current,score-trust,shortage,losses,earned,previousRequired,reason))
                {
                    Trace62(t,b.Decision+" · "+reason);
                    return true;
                }
                search=a.Warnings>=2 && s.Games>=24 && !Protected17(t);
                b.Decision=search?"поиск":"предупреждение";
                int games=Math.Min(left,5+g.Patience/35);
                b.WarningGames=s.Games;b.WarningPoints=s.Points;
                b.DueGames=s.Games+games;b.Required=games+(b.Target<=6?1:0);
                b.ReviewDue=dates[games-1];
                reason+=$". Задача на {games} игр — {b.Required} очк.";
                if(Protected17(t))reason+=" Действует защита после назначения.";
            }
            else
            {
                a.Warnings=0;b.Decision="поддержка";
                b.ReviewDue=left>0?dates[Math.Min(4,left-1)]:0;
                if(left==0)reason+=". Регулярный чемпионат завершён, далее оценка сезона";
                if(outsideControl)
                {
                    reason+=s.Injured>=3?". Медицинской службе проверить сроки возвращения":
                        ". Генменеджеру проверить допуск и глубину состава";
                    if(!Managed(t))FocusV2(s,Day+21);
                }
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
            if(Managed(t) || b.Interim!=null || current!=null && !expired && (Protected17(t) || s.Games<24))return false;
            if(current==null && b.Vacancy18?.Checked==Day)return false;
            var search=SearchCoach18(s,current,urgency,expired);
            if(current==null && search.Options.Count>0 && TryVacancyTrial18(s,search.Options.Max(x=>x.Score)))
                return true;
            if(SignCoach18(s,search))return true;
            if(expired)
            {
                int last=b.LastGame;
                decimal renewal=Renewal232(current);
                if(urgency>=5)
                {
                    RemoveStaff232(current);
                    ChangeCoach17(t);
                    Log(Hockey.Clubs[t]+" · тренер не продлён после оценки сезона. Команду принял штатный специалист.");
                }
                else Retain62(s,current);
                b.Decision=StaffDeals.Contains(current)?"продление":"непродление";
                string why=StaffDeals.Contains(current)?"Продление на год":urgency>=5?"Отказ после оценки результатов":
                    current.Until<Day?"Срок договора прошёл":"Продление не покрыто бюджетом";
                Record17(t,"окончание договора",why+" · "+renewal+" млн. Поиск — "+search.Block+". "+search.Summary,current.Name);
                if(StaffDeals.Contains(current))return false;
                b.LastGame=last;
                SportingReview18(s,null,true);
            }
            else if(current!=null)
            {
                b.Decision="поиск";
                Record17(t,"сохранение штаба",search.Block+". "+search.Summary);
                return false;
            }
            if(TryVacancyTrial18(s))
            {
                if(search.Consent>0 && search.Affordable==0)VacancyPlan18(s,search);
                return true;
            }
            if(TryInvite18(s))return true;
            VacancyPlan18(s,search);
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
            return group.Select(p=>IndividualFit41(p,skill,s.Team)).DefaultIfEmpty().Average();
        }

        void Assistant62(Snapshot62 s,int role,bool expired)
        {
            int t=s.Team;
            var a=Office62(t);
            if(a.Board17?.Interim?.Role==role)return;
            var current=StaffDeals.FirstOrDefault(d=>d.Club==t && d.Role==role);
            decimal exit=Severance62(current);
            double priority=Department62(s,role);
            double price=.20+a.Manager.Thrift*.003;
            var candidate=PeopleMarket.Where(p=>p.Role==role && p.Name!=a.Board17?.Declined18 && !p.Name.Contains(" · ") &&
                    !StaffDeals.Any(d=>d.Name==p.Name) && !StaffBids23.Any(bid=>bid.Name==p.Name) &&
                    StaffBlock18(s,exit+Request23(p,null,t)+Fee23(p,null,t),false)==null && StaffAvailability232(t,p,null)==null)
                .Select(p=>new { Person=p, Gain=Grade(p)-StaffValue(role,t)+Math.Min(4,.45*priority)+
                    Focus62(s,p)-price*(double)(exit+Request23(p,null,t)-(expired?current?.Salary??0:0)) })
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
