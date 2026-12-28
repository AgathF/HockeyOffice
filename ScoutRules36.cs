using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal Player ScoutTarget36(string id) =>
            string.IsNullOrEmpty(id) ? null : FindPro(id) ?? Youth41.Find(p=>p.Id==id) ?? Draft84?.Unsigned.Find(p=>p.Id==id);

        internal string ScoutMoney36(int price) => Nhl82.Is(Club)
            ? NhlRules82.Usd(price*100000L) : price+" млн ₽";

        internal bool CanPayScout36(int club,int price) => price==0 ||
            (price>0 && Accounts[club].Unpaid73==0 && Available14(club)>=price*Million41);

        // Staff expenses are outside the players' salary cap. Posting once also
        // synchronises the legacy integer cash field with the detailed journal.
        internal void ScoutPay36(int club,int price,string description)
        {
            if(price>0)Post(club,new ClubEntry {Day=Day,StaffCost=price*Million41,Description=description});
        }

        internal int Queued36(ScoutProfile s) =>
            Reports.Count(r=>r.Author==s.Name && r.ReadyDay>Day)+
            Searches428.Count(j=>!j.Done && j.Team==Club && j.Due>Day && ScoutProfile.Market[j.Scout]==s)+
            (Departments9.Any(d=>d.Team==Club && d.Scout==s.Name && d.Through>Day)?1:0);

        internal string HireIssue36(ScoutProfile s)
        {
            if(!ScoutProfile.Market.Contains(s))return "Выберите специалиста.";
            if(EmployedThrough(s)>Day)return "Договор уже оплачен.";
            if(Scouts.Count(c=>c.ThroughDay>Day)>=ScoutProfile.Limit36)
                return "В штате уже пять скаутов. Сначала освободите место.";
            // AsManager has swapped the host's office into its private desk.
            // Computer clubs use the same archetypes for their own local staff.
            if(Room!=null && Room.Members.Any(m=>m.Club==Club) &&
                Room.Members.Any(m=>m.Club!=Club && m.Private?.Scouts.Any(c=>c.Name==s.Name && c.ThroughDay>Day)==true))
                return "Специалист уже подписал договор с другим клубом.";
            return CanPayScout36(Club,s.Price)?null:ScoutPaymentIssue(s,"найм скаута");
        }

        internal string RenewIssue36(ScoutProfile s)
        {
            if(!ScoutProfile.Market.Contains(s) || EmployedThrough(s)<=Day)return "Нет действующего договора.";
            if(EmployedThrough(s)>Day+60)return "Продление доступно в последние 60 дней договора.";
            return CanPayScout36(Club,s.Price)?null:ScoutPaymentIssue(s,"продление договора скаута");
        }

        string ScoutPaymentIssue(ScoutProfile s,string purpose)=>Accounts[Club].Unpaid73>0?
            "Сначала погасите долг по зарплате. Договор скаута стоит "+ScoutMoney36(s.Price)+".":
            PaymentShortage(Club,purpose,s.Price*Million41);

        internal string FireIssue36(ScoutProfile s)
        {
            if(!ScoutProfile.Market.Contains(s) || EmployedThrough(s)<=Day)return "Нет действующего договора.";
            return Working(s)==null && AwayUntil9(Club,s.Name)<=Day?null:"Дождитесь окончания всех заданий скаута.";
        }

        internal string Fire36(ScoutProfile s)
        {
            var issue=FireIssue36(s);
            if(issue!=null)return issue;
            Scouts.RemoveAll(c=>c.Name==s.Name);
            return "Договор расторгнут · "+s.Name+". Годовая оплата не возвращается.";
        }

        internal string Renew36(ScoutProfile s) => ContractScout36(s,true);

        string ContractScout36(ScoutProfile s,bool renewal)
        {
            var issue=renewal?RenewIssue36(s):HireIssue36(s);
            if(issue!=null)return issue;
            var contract=Scouts.Find(x=>x.Name==s.Name);
            if(contract==null)Scouts.Add(contract=new ScoutContract {Name=s.Name});
            contract.ThroughDay=(renewal?contract.ThroughDay:Day)+ScoutProfile.Term36;
            contract.Salary36=s.Price;
            ScoutPay36(Club,s.Price,(renewal?"Продление договора скаута · ":"Наём скаута · ")+s.Name);
            return s.Name+" · договор до "+DateOf(contract.ThroughDay)+". Списано "+ScoutMoney36(s.Price)+".";
        }

        // Re-use a preview for UI labels only. The command always recomputes
        // and validates its own plan inside the manager's authoritative scope.
        internal string AssignmentIssue36(Player p,ScoutProfile s,ScoutPlanV2 plan,bool ifHired=false)
        {
            if(p==null || p.Retired || p.Relief || p.Profile31==null || p!=ScoutTarget36(p.Id))
                return "Нет действующего профиля для анализа.";

            if(!ScoutProfile.Market.Contains(s))return "Выберите скаута.";
            bool hire=EmployedThrough(s)<=Day;
            if(hire)
            {
                if(!ifHired)return "Сначала наймите скаута.";
                var issue=HireIssue36(s);
                if(issue!=null)return issue;
            }
            if(PendingV2(p)!=null)return "По этому игроку уже готовится отчёт.";
            if(Queued36(s)>=ScoutProfile.QueueLimit36)return "У скаута уже пять заданий, включая текущее.";
            if((hire?Day+ScoutProfile.Term36:EmployedThrough(s))<plan.ReadyDay)
                return "До конца договора не хватит времени. Продлите его или выберите другого скаута.";
            if(!CanPayScout36(Club,plan.Cost+(hire?s.Price:0)))return "В бюджете недостаточно средств для углублённого анализа.";
            return RepeatIssueV2(p,s,plan);
        }

        public string AssignmentIssue(Player p,ScoutProfile s,bool deep) =>
            AssignmentIssue36(p,s,p==null || string.IsNullOrEmpty(p.Id) || s==null?null:PlanV2(p,s,deep));

        public string Assign(Player p,ScoutProfile s,bool deep)
        {
            var plan=p==null || string.IsNullOrEmpty(p.Id) || s==null?null:PlanV2(p,s,deep);
            string issue=AssignmentIssue36(p,s,plan);
            if(issue!=null)return issue;
            ScoutPay36(Club,plan.Cost,"Углублённый анализ · "+p.Name+" · "+s.Name);
            Reports.Add(new Report {
                PlayerId=p.Id, Author=s.Name, StartedDay=plan.StartDay, ReadyDay=plan.ReadyDay,
                Span=plan.Width, Deep36=deep, Cost36=plan.Cost, FutureWidth36=plan.FutureWidth
            });
            return s.Name+" · "+p.Name+(plan.StartDay>Day?" · в очереди до "+DateOf(plan.StartDay):" · в работе")+
                ". Отчёт к "+DateOf(plan.ReadyDay)+(plan.Cost==0?".":" · списано "+ScoutMoney36(plan.Cost)+".");
        }

        internal void Acquired36(Player p,int team)
        {
            // A transfer does not cancel paid work or create a report.
            if(Managed(team))AsManager(team,()=>{
                var star=Star26(p.Id);
                if(star!=null && star.Team!=team && (star.Mask & Alerts26.Move)!=0)
                    Summary26(new[]{p.Name+" — теперь в вашем клубе."});
                Forget26(p.Id);
            });
        }

        internal void ScoutMorning36()
        {
            foreach(var c in Scouts.Where(x=>x.ThroughDay==Day+7 || x.ThroughDay==Day))
                Receive("Отдел кадров",c.ThroughDay==Day?"Договор скаута завершён":"Договор скаута заканчивается",
                    c.Name+" · "+DateOf(c.ThroughDay)+". Откройте рынок скаутов для оформления договора.",Day);
            // Do not inspect a queued player before that assignment has started.
            foreach(var r in Reports.Where(x=>x.StartedDay>=0 && x.ReadyDay>Day && x.PreliminaryTerms==null &&
                Day>=x.StartedDay+(x.ReadyDay-x.StartedDay+1)/2))
            {
                var p=ScoutTarget36(r.PlayerId);
                if(p==null || p.Retired)continue;
                r.PreliminaryTerms=FinancialEstimate(p,r.Span*2);
                Receive(r.Author,"Предварительные условия",p.Name+" · "+DateOf(Day)+"\r\n"+r.PreliminaryTerms,Day);
            }
            foreach(var r in Reports.Where(x=>x.ReadyDay<=Day && x.FinalTerms==null))
            {
                var p=ScoutTarget36(r.PlayerId);
                if(p==null || p.Retired)
                {
                    r.FinalTerms="Игрок выбыл из доступного списка в ходе наблюдения.";
                    Receive(r.Author,"Наблюдение завершено",r.FinalTerms,Day);
                    continue;
                }
                Observe31(p,r);
                r.FinalTerms=FinancialEstimate(p,r.Span);
                NotifyScoutV2(p,r);
            }
            FinishSearches428();
        }
    }
}
