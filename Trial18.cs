using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed partial class Mandate17
    {
        [XmlAttribute] public bool TrialUsed18;
        [XmlAttribute] public string Declined18;
        public bool ShouldSerializeTrialUsed18()=>TrialUsed18;
        public Vacancy18 Vacancy18;
    }

    public partial class Career
    {
        // Career-local overrides for immutable opening candidates. A promoted
        // employee is a head coach on the market after the contract expires.
        public List<StaffCandidate> Promoted18=new List<StaffCandidate>();
        public bool ShouldSerializePromoted18()=>Promoted18.Count!=0;

        IEnumerable<StaffCandidate> MarketRoles18()
        {
            IEnumerable<StaffCandidate> pool=Candidates;
            if(Promoted18.Count>0)pool=pool.Where(p=>!Promoted18.Any(x=>x.Name==p.Name)).Concat(Promoted18);
            return Pensions19.Count==0?pool:pool.Where(p=>!Pensioned19(p.Name));
        }

        void StartTrial18(Snapshot62 s,StaffContract d,int due,bool vacancy,bool byManager)
        {
            int t=s.Team;
            var b=Office62(t).Board17;
            b.TrialUsed18=true;
            b.Interim=new InterimV2{Name=d.Name,Role=d.Role,Until=Day+InterimLimitV2,
                Value=StaffValue(d.Role,t),FirstGame=s.Games,Vacancy=vacancy,ByManager=byManager};
            SetStaffValue(d.Role,t,d.Previous);
            d.Role=0;
            RecordPost9(d);
            HeadMoves++;
            Accounts[t].LastBoardReview=Day;
            ChangeCoach17(t);
            SetTrialV2(s,due);
        }

        bool EligibleTrial18(Snapshot62 s,StaffContract d,out double fit)
        {
            fit=0;
            if(d==null || d.Until<=Day || d.Role<1 || d.Role>2 || !Named18(d.Name))return false;
            var p=NamedStaff41(d.Name);
            if(!ConsentsV2(s.Team,d,p))return false;
            fit=BenchScore62(s,p.ActingHeadV2());
            return fit>=68;
        }

        internal ClubResult232 VacancyTrial232(ClubActor232 actor,StaffContract d,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var b=Offices62.Find(o=>o.Team==t)?.Board17;
                if(b==null || b.Closed || b.Interim!=null || b.EarlyExitV2!=null || b.TrialUsed18 ||
                    Suspended16(t) || Post23(t,0)!=null || d==null || Post23(t,d.Role)!=d ||
                    StaffBids23.Any(x=>x.Team==t && x.Role==0))
                    return Denied232("Временная передача команды недоступна.");
                var s=SnapshotFor62(t);
                if(!EligibleTrial18(s,d,out var fit))return Denied232("Нет согласия или не подходят условия временной работы.");
                int due=TrialDateV2(t,Day+InterimLimitV2,s.Games);
                if(due<=Day)return Denied232("Для проверки нужны шесть матчей в пределах 45 дней.");
                int role=d.Role;
                string detail=d.Name+" согласен вести команду и определять сочетания. Предпочтительная система — "+
                    Hockey.Styles[Preferred41(NamedStaff41(d.Name).ActingHeadV2())]+
                    ". Должность «"+StaffCandidate.Roles[role]+"» сохранена. Договор оплачен до "+DateOf(d.Until)+
                    ", доплаты нет. Проверка после шести матчей "+DateOf(due)+".";
                return Plan232(detail,()=>{
                    StartTrial18(s,d,due,true,!actor.Automatic);
                    Record17(t,"назначение и. о.",detail+" Задача — "+b.Required+" очк.",d.Name);
                    Log("В клубе «"+Hockey.Clubs[t]+"» команду временно принял "+d.Name+".");
                },until:due);
            });
        }

        bool TryVacancyTrial18(Snapshot62 s,double alternative=68)
        {
            var b=Office62(s.Team).Board17;
            if(b.Closed || b.TrialUsed18 || b.EarlyExitV2!=null || Managed(s.Team))return false;
            var offers=StaffDeals.Where(x=>x.Club==s.Team)
                .Select(x=>new{Contract=x,Fit=EligibleTrial18(s,x,out var fit)?fit:0})
                .Where(x=>x.Fit>=Math.Max(68,alternative)).OrderByDescending(x=>x.Fit).ThenBy(x=>x.Contract.Name,StringComparer.Ordinal);
            return offers.Any(x=>VacancyTrial232(Computer232(s.Team),x.Contract,true).Applied);
        }

        // Amend the same contract. Internal staff receive the difference for
        // the remaining days. A guest receives the annual price less the advance.
        internal ClubResult232 Promote18(ClubActor232 actor,Snapshot62 s,string name,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var b=Offices62.Find(o=>o.Team==t)?.Board17;
                var d=Post23(t,0);var trial=b?.Interim;
                if(trial==null || b.Closed || trial.Name!=name || d==null || d.Name!=name ||
                    d.Until<=Day || Day>=trial.Until || !trial.Invited && Post23(t,trial.Role)!=null || s.Team!=t || s.Day!=Day ||
                    trial.DecideBy>0 && Day>=trial.DecideBy ||
                    !actor.Automatic && (!trial.ByManager || !trial.Passed) ||
                    StaffBids23.Any(x=>x.Name==name || x.Team==t && (x.Role==0 || x.Role==trial.Role)) ||
                    actor.Automatic && (s.Games<b.DueGames || s.Points-b.WarningPoints<b.Required))
                    return Denied232("Испытательный срок ещё не пройден или договор изменился.");
                var p=NamedStaff41(name);
                if(!MayLead9(p) || !CanApproach(p,t) || AliasEmployed18(p,d) || Grade(p)<72 ||
                    BenchScore62(s,p.ActingHeadV2())<68)return Denied232("Нет согласия на постоянную работу.");
                int paid=d.Salary>0?d.Salary:p.Price;
                int salary=trial.Invited?d.Salary:Math.Max(paid+1,2*Request23(p,d));
                int extra=trial.Invited?salary-trial.Advance:(int)Math.Ceiling((salary-paid)*(d.Until-Day)/365m);
                int end=trial.Invited?trial.Until-InterimLimitV2+365:d.Until;
                if(extra<=0 || salary>StaffMax232 || !CanPayStaff62(s,extra) || Available14(t)<extra*Million41)
                    return Denied232("Не покрыта доплата до конца договора.");
                string note=name+" · главный тренер до "+DateOf(end)+
                    ", годовой оклад "+ClubMoney86.Amount(t,salary*Million41)+". Доплата за остаток срока "+
                    ClubMoney86.Amount(t,extra*Million41)+".";
                return Plan232(note,()=>{
                    if(p.Role!=0 && Graduates.Contains(p)){p.Role=0;p.Price=salary;}
                    else if(p.Role!=0)
                    {
                        var head=p.ActingHeadV2();
                        head.Price=salary;
                        Promoted18.Add(head);
                    }
                    d.Salary=salary;d.Previous=70;d.Until=end;
                    b.Interim=null;b.Vacancy18=null;
                    RecordPost9(d);
                    Post(t,new ClubEntry{Day=Day,StaffCost=extra*Million41,Description="Утверждение тренера · "+name});
                    Accounts[t].LastBoardReview=Day;
                    ChangeCoach17(t);
                    b.Decision="утверждение";
                    Record17(t,"утверждение",note,name,-extra*Million41);
                    Log("Главным тренером клуба «"+Hockey.Clubs[t]+"» утверждён "+name+".");
                },-extra*Million41,end);
            });
        }
    }
}
