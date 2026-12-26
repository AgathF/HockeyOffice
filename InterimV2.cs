using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // A club assistant keeps the original contract and reserved role. An
    // invited coach has a single short contract and no previous post here.
    public sealed class InterimV2
    {
        [XmlAttribute] public string Name;
        [XmlAttribute] public int Role,Value,Until,FirstGame;
        [XmlAttribute] public bool Vacancy,ByManager;
        [XmlAttribute] public decimal Advance;
        [XmlAttribute] public int DecideBy;
        [XmlAttribute,System.ComponentModel.DefaultValue(false)] public bool Fine30;
        [XmlAttribute] public bool Passed;
        [XmlIgnore] public bool Invited=>Role==-1;
        public bool ShouldSerializeAdvance()=>Advance!=0;
        public bool ShouldSerializeDecideBy()=>DecideBy!=0;
        public bool ShouldSerializePassed()=>Passed;
    }

    public sealed partial class Mandate17
    {
        [XmlAttribute] public string EarlyExitV2;
        public InterimV2 Interim;
    }

    public partial class Career
    {
        const int InterimLimitV2=45;

        int[] RegularDatesV2(int t)=>(Nhl82.Is(t)?NhlSchedule82(SeasonYear):Fixtures7(t,SeasonYear))
            .Where(x=>x.Home==t || x.Away==t).Select(x=>x.Day).OrderBy(day=>day).ToArray();

        // Before the game today's fixture still counts. After it the table already includes it.
        int[] ReviewDatesV2(int t,int played)
        {
            var days=RegularDatesV2(t);
            return days.Where((day,index)=>day>Day || day==Day && index==played)
                .Take(Math.Max(0,days.Length-played)).ToArray();
        }

        // Old history is immutable. Repair only a pending regular-season deadline.
        internal void RestoreDeadlinesV2()
        {
            foreach(var a in Offices62)
            {
                var b=a.Board17;
                if(b==null || b.Version!=1)continue;
                b.Version=2;
                if(b.Closed || b.Year!=SeasonYear || b.DueGames==0 || Suspended16(a.Team))continue;
                var days=RegularDatesV2(a.Team);
                if(b.DueGames<=days.Length)b.ReviewDue=days[b.DueGames-1];
                else
                {
                    b.Required=b.DueGames=b.ReviewDue=a.Warnings=0;
                    b.Decision="поддержка";
                }
            }
        }

        int TrialDateV2(int t,int end,int played)=>ReviewDatesV2(t,played)
            .Where(day=>day<end).Skip(5).FirstOrDefault();

        // Internal coverage is an offer at the current salary. The specialist
        // must be willing and available for the full trial, including an extension.
        bool ConsentsV2(int t,StaffContract d,StaffCandidate p)
        {
            return d!=null && d.Club==t && (d.Role==1 || d.Role==2) && d.Until>Day+InterimLimitV2 &&
                MayLead9(p) && Named18(d.Name) && p.Name==d.Name && p.Role==d.Role && Grade(p)>=72 &&
                (d.Salary>0 || d.Salary==0 && StaffPool18.OpeningJob(p,t) && AnnualStaff(t)>0) &&
                !AliasEmployed18(p,d) &&
                !StaffDeals.Any(other=>other!=d && other.Name==d.Name) &&
                CanApproach(p,t) && !StaffBids23.Any(x=>x.Name==d.Name || x.Team==t && x.Role==d.Role);
        }

        bool TryInterimV2(Snapshot62 s,StaffContract head,double margin,double shortage,int losses,int earned,int required,string evidence)
        {
            int t=s.Team;
            var a=Office62(t);var b=a.Board17;
            if(Managed(t) || b.Closed || b.EarlyExitV2!=null || b.TrialUsed18 || Protected17(t) ||
                s.Games<10 || s.Games>=24 || shortage>=3 || earned*2>required ||
                !CanPayStaff62(s,Severance62(head)))return false;

            // A coach who has lost the dressing room may initiate the separation.
            // A board-led exit instead requires a clear excess over its trust threshold.
            bool resign=s.Climate< -2 && s.Mood<45 && losses>=6;
            if(!resign && (s.Rank-b.Target<6 || margin<2))return false;
            var options=StaffDeals.Where(x=>x.Club==t && (x.Role==1 || x.Role==2))
                .Select(x=>new{Contract=x,Person=NamedStaff41(x.Name)})
                .Where(x=>ConsentsV2(t,x.Contract,x.Person))
                .Select(x=>new{x.Contract,Fit=BenchScore62(s,x.Person.ActingHeadV2())})
                .Where(x=>x.Fit>=68).OrderByDescending(x=>x.Fit).ThenBy(x=>x.Contract.Name,StringComparer.Ordinal);
            foreach(var x in options)
            {
                var result=Interim232(Computer232(t),s,head,x.Contract,resign,true,evidence);
                if(!result.Applied)continue;
                s.Low-=result.Cost/1e6;
                return true;
            }
            return false;
        }

        void SetTrialV2(Snapshot62 s,int due)
        {
            int t=s.Team;
            var b=Office62(t).Board17;
            b.WarningGames=s.Games;b.WarningPoints=s.Points;
            b.DueGames=s.Games+6;b.Required=6+(b.Target<=6?1:0);
            b.ReviewDue=due;b.LastGame=Day;b.LastDiscussion=s.Games;
            b.Decision="исполняющий обязанности";
        }

        bool ReviewInterimV2(Snapshot62 s)
        {
            int t=s.Team;
            var b=Office62(t).Board17;var trial=b.Interim;
            if(trial==null)return false;
            if(trial.DecideBy>0)
            {
                if(Day<trial.DecideBy)return false;
                return EndTrial18(t);
            }
            if(s.Games<b.DueGames && Day<trial.Until)
            {
                if(!Managed(t) && !trial.Invited && trial.Vacancy && SearchDue18(t,b))
                    VacancyPlan18(s,SearchCoach18(s,null,0,false));
                return false;
            }
            int earned=s.Points-b.WarningPoints;
            string detail=$"{trial.Name} · за {s.Games-b.WarningGames} игр {earned} очк. при задаче {b.Required}";
            int next=TrialDateV2(t,trial.Until,s.Games);
            bool success=Day<trial.Until && s.Games>=b.DueGames && earned>=b.Required;
            if((!Managed(t) || trial.ByManager) && success && s.Games-trial.FirstGame==6 && next>Day)
            {
                if(trial.ByManager)
                {
                    trial.Passed=true;
                    MailTo(t,"Правление","Можно утвердить главного тренера",detail+
                        ". Откройте «Мой клуб → Штаб». Без решения продолжим проверку ещё на шесть матчей до "+DateOf(next)+".",Day);
                }
                SetTrialV2(s,next);
                Record17(t,"продолжение работы и. о.",detail+". Ещё 6 матчей до "+DateOf(next),trial.Name);
                return false;
            }
            Record17(t,"итоги работы и. о.",detail,trial.Name);
            if(success && !Managed(t) && Promote18(Computer232(t),s,trial.Name,true).Applied)return true;
            if(success && Managed(t) && trial.ByManager)
            {
                trial.Passed=true;
                trial.DecideBy=Math.Min(trial.Until,Day+4);
                MailTo(t,"Правление","Решение по главному тренеру",detail+
                    ". Утвердите тренера в разделе «Штаб» до "+DateOf(trial.DecideBy)+" или проба завершится.",Day);
                return false;
            }
            return EndTrial18(t);
        }

        bool EndTrial18(int t)
        {
            var b=Office62(t).Board17;
            ReturnInterimV2(t);
            b.Vacancy18=null;
            var after=SnapshotFor62(t);
            if(Managed(t)){ManagerVacancy18(after);return false;}
            return Replace17(after,null,0,false);
        }

        void CloseInterimV2(Snapshot62 s)
        {
            int t=s.Team;
            var b=Office62(t).Board17;
            if(b.Interim==null)return;
            // An eliminated team may finish its sixth game on this very day.
            if(!Managed(t) && s.Games>=b.DueGames && s.Points-b.WarningPoints>=b.Required &&
                Promote18(Computer232(t),s,b.Interim.Name,true).Applied)return;
            ReturnInterimV2(t);
        }
    }
}
