using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Saved with the host's career. A competing salary never belongs in the seller's page.
    public sealed class StaffBid23
    {
        public string Id,Name,Previous;
        public int Team,Day,Role,Fee,Seller,Until;
        public decimal Salary;
        public int PreviousUntil=-1;
        public bool Accepted;
    }

    public partial class Career
    {
        public List<StaffBid23> StaffBids23=new List<StaffBid23>();
        public bool ShouldSerializeStaffBids23()=>Room!=null && StaffBids23.Count>0;
        internal const int StaffMax232=500, FeeMax232=2000;
        internal StaffContract Post23(int team,int role)=>StaffDeals.FirstOrDefault(x=>x.Club==team && x.Role==role);
        internal decimal Exit23(StaffContract contract)=>Severance62(contract);
        internal decimal Request23(StaffCandidate p,StaffContract deal,int team=-1)=>
            Rate30(team<0?Club:team,p,deal);
        // The proposal is entered in the buyer's payroll units. Compare bids
        // and credit the seller at the same fixed game rate as G8.5.
        internal static long StaffCredit86(int buyer,int seller,int fee)=>
            Cost85(seller,Rubles85(buyer,fee));
        internal int Fee23(StaffCandidate p,StaffContract deal,int buyer=-1)
        {
            if(deal==null)return p.Origin==null?0:OutsideFee(p);
            return (int)Math.Ceiling(StaffCredit86(deal.Club,buyer<0?Club:buyer,AskFee(p,deal))/(decimal)Million41);
        }
        internal decimal Renewal232(StaffContract d)
        {
            var p=NamedStaff41(d.Name);
            return Math.Max(d.Salary,p==null?1m:Rate30(d.Club,p,d));
        }

        bool ValidInterimV2(int t,Mandate17 b)
        {
            var trial=b.Interim;
            if(trial==null)return true;
            var d=Post23(t,0);
            if(b.Closed || d==null || d.Name!=trial.Name || trial.DecideBy<0 || trial.DecideBy>trial.Until ||
                trial.DecideBy>0 && (!trial.ByManager || !trial.Passed) || trial.Passed && !trial.ByManager)return false;
            if(trial.Invited)
            {
                var p=NamedStaff41(d.Name);
                if(!trial.Vacancy || p==null || p.Role<0 || p.Role>2 || d.Until!=trial.Until ||
                    d.Salary<=0 || d.Salary>StaffMax232 || trial.Advance!=TrialCost18(d.Salary,!trial.Fine30 || Nhl82.Is(t)) ||
                    trial.Until-InterimLimitV2>Day || trial.Until<=Day-1)return false;
            }
            else if(d.Until<=trial.Until || trial.Advance!=0 || trial.Role<1 || trial.Role>2 || Post23(t,trial.Role)!=null)return false;
            return (b.EarlyExitV2!=null || trial.Vacancy && b.TrialUsed18) &&
                (!trial.Vacancy || trial.Until>0 && b.ReviewDue<trial.Until && Named18(trial.Name)) &&
                b.DueGames==b.WarningGames+6 && (b.WarningGames==trial.FirstGame || b.WarningGames==trial.FirstGame+6);
        }

        ClubResult232 Interim232(ClubActor232 actor,Snapshot62 s,StaffContract old,StaffContract assistant,bool resign,bool apply,string evidence=null)
        {
            return Decide232(actor,apply,t=>{
                var a=Offices62.Find(o=>o.Team==t);var b=a?.Board17;
                if(!actor.Automatic || Managed(t) || Suspended16(t) || b==null || b.Closed || b.Interim!=null ||
                    b.EarlyExitV2!=null || b.TrialUsed18 || a.Warnings<2 || s.Team!=t || s.Day!=Day ||
                    s.Games<10 || s.Games>=24 || Protected17(t) || old==null || old.Until<=Day ||
                    old!=Post23(t,0) || assistant==null || assistant!=Post23(t,assistant.Role) ||
                    !ConsentsV2(t,assistant,NamedStaff41(assistant.Name)) ||
                    StaffBids23.Any(x=>x.Name==old.Name || x.Team==t && x.Role==0))
                    return Denied232("Временная передача команды недоступна.");
                int due=TrialDateV2(t,Day+InterimLimitV2,s.Games);
                if(due<=Day)return Denied232("До конца срока недостаточно матчей.");
                decimal exit=Severance62(old);
                long cost=StaffPay30.Cash(exit);
                if(cost>Available14(t) || !CanPayStaff62(s,exit))return Denied232("Нет средств на компенсацию.");
                string cause=resign?"заявление тренера в связи с потерей доверия команды":"решение клуба после невыполненного предупреждения";
                string note=old.Name+" · "+cause;
                return Plan232(note+". Команду временно принимает "+assistant.Name,()=>{
                    RemoveStaff232(old);
                    if(cost>0)Post(t,new ClubEntry{Day=Day,StaffCost=cost,Description=note+" · компенсация"});
                    b.EarlyExitV2=old.Name;
                    StartTrial18(s,assistant,due,false,false);
                    Record17(t,"назначение и. о.",evidence+". "+note+$". Компенсация {exit} млн. Оклад помощника сохранён. "+
                        $"Задача на 6 игр — {b.Required} очк. до "+DateOf(due),assistant.Name,-cost);
                    Log("В клубе «"+Hockey.Clubs[t]+"» команду временно принял "+assistant.Name+".");
                },-cost,due);
            });
        }

        // A guest has no reserved position in this club. The guaranteed
        // trial pay stays with the coach even if the club declines the option.
        void ReturnInterimV2(int t)
        {
            lock(Transactions41)
            {
                var b=Offices62.Find(o=>o.Team==t)?.Board17;
                var trial=b?.Interim;
                if(trial==null)return;
                var d=Post23(t,0);
                if(trial.Invited)
                {
                    b.Declined18=trial.Name;
                    if(d!=null && d.Name==trial.Name)RemoveStaff232(d);
                }
                else if(d!=null && d.Name==trial.Name && Post23(t,trial.Role)==null)
                {
                    d.Role=trial.Role;
                    RecordPost9(d);
                    SetStaffValue(d.Role,t,trial.Value);
                }
                b.Interim=null;
                b.DueGames=b.Required=b.WarningGames=b.WarningPoints=0;
                Changed62(t,true);
                if(b.Year==SeasonYear && !Suspended16(t))ChangeCoach17(t);
                b.Decision="завершение работы и. о.";
                if(trial.Invited)Record17(t,"конец пробы",trial.Name+" · договор завершён, тренер снова доступен.",trial.Name);
                else Record17(t,"возврат помощника",trial.Name+" · "+StaffCandidate.Roles[trial.Role],trial.Name);
                if(trial.ByManager)MailTo(t,"Штаб","Испытательный срок завершён",trial.Name+
                    (trial.Invited?" вернулся на рынок.":" вернулся на прежнюю должность."),Day);
            }
        }

        internal ClubResult232 Contract232(ClubActor232 actor,StaffContract d,bool renew,bool apply,decimal? offered=null)
        {
            return Decide232(actor,apply,t=>{
                if(d!=null && d.Role==0 && Offices62.Find(o=>o.Team==t)?.Board17?.Interim!=null)
                    return Denied232("Временная должность не меняет срок договора помощника.");
                bool expiry=actor.Automatic && renew && d!=null && d.Until==Day;
                if(d==null || d.Club!=t || Post23(t,d.Role)!=d || d.Until<=Day && !expiry)
                    return Denied232("Договор уже не действует.");
                if(renew && d.Until>Day+365)return Denied232("Продление доступно в последний год.");
                decimal cost=renew?Renewal232(d):Severance62(d);
                if(renew && offered.HasValue)
                {
                    if(!StaffPay30.Grid(offered.Value,t))return Denied232("Проверьте шаг оклада.");
                    if(offered.Value<cost || offered.Value>StaffMax232)
                        return Denied232("Для продления нужен оклад от "+SigningMoney(t,StaffPay30.Cash(cost))+
                            " до "+SigningMoney(t,StaffMax232*Million41)+". Предложено "+SigningMoney(t,StaffPay30.Cash(offered.Value))+".");
                    cost=offered.Value;
                }
                long charge=StaffPay30.Cash(cost);
                if(renew && Limited20(t) && Room20(t,AnnualWages(t),charge,charge) is string limit20)
                    return Denied232(limit20);
                if(actor.Automatic && Active65 && !Nhl82.Is(t) && cost>0 &&
                    StaffBlock18(SnapshotFor62(t),cost,d.Role==0)!=null)
                    return Denied232("План выплат не покрывает договор.");
                if(charge>Available14(t))return Denied232(PaymentShortage(t,renew?"продление договора":"расторжение договора",charge));
                int end=renew?d.Until+365:Day;
                string note=(renew?"Продление до "+DateOf(end):"Расторжение")+" · "+d.Name;
                return Plan232(note+" · "+cost+" млн ₽.",()=>{
                    if(renew)
                    {
                        decimal current=BaseStaff30(d);
                        d.FirstSalary30=!Nhl82.Is(t) && d.Until>Day && current!=cost?current:0;
                        d.Until=end;d.Salary=cost;
                    }
                    else RemoveStaff232(d);
                    if(cost>0)Post(t,new ClubEntry{Day=Day,StaffCost=charge,Description=note});
                },-charge,end);
            });
        }

        void RemoveStaff232(StaffContract d)
        {
            EndStaffContract(d);
            SetStaffValue(d.Role,d.Club,d.Previous);
            if(d.Role==0 && d.Club==Club)
                foreach(var m in Inbox.Where(x=>IsRequest62(x) && x.CoachAtIssue==d.Name && string.IsNullOrEmpty(x.Resolution)))
                    Resolve(m,"Главный тренер сменился.");
            Changed62(d.Club,true);
        }

        internal bool CanApproach(StaffCandidate p,int team)
        {
            int num = MovePremium(p);
            bool returning=MarketOrigin(p)==StaffPool18.Break;
            if (num == 0 && MarketOrigin(p)!="МХЛ" && !returning)
            {
                return true;
            }
            int num2 = BargainingSeed;
            string name = p.Name;
            foreach (char c in name)
            {
                num2 = num2 * 31 + c;
            }
            num2 = num2 * 31 + team * 101 + Day / 90;
            int window = 90 * (Day / 90);
            PeriodGame[] array = (from g in Games
                where g.Stage > 0 && g.Period == 3 && g.Day < window && (g.Home == team || g.Visitors == team)
                orderby g.Day descending
                select g).Take(12).ToArray();
            int num3 = ((array.Length >= 6) ? ((int)Math.Round(20.0 * (array.Average((PeriodGame g) => (g.Score[(g.Home != team) ? 1 : 0] <= g.Score[(g.Home == team) ? 1 : 0]) ? 0.0 : 1.0) - 0.5))) : 0);
            int barrier=returning ? (Lower7(team)?55:30) : num==80 ? 80 : 35;
            return new Random(num2).Next(100) >= barrier-num3;
        }

        internal string StaffAvailability232(int t,StaffCandidate p,StaffContract source)
        {
            if(p==null || p.Role<0 || p.Role>=StaffCandidate.Roles.Length || !PeopleMarket.Contains(p) ||
               StaffDeals.FirstOrDefault(x=>x.Name==p.Name)!=source ||
               source!=null && (source.Club==t || source.Until<=Day || source.Role!=p.Role))
                return "Специалист недоступен. Обновите рынок.";
            if(p.Role<5 && (!Named18(p.Name) || LinkedPost18(p)))
                return "Штатная должность не выставлена на рынок.";
            if(source!=null && Offices62.Find(o=>o.Team==source.Club)?.Board17?.Interim?.Name==p.Name)
                return "До завершения временной работы переход недоступен.";
            if(p.Role<5 && AliasEmployed18(p,source))return "У специалиста уже есть договор.";
            if(p.Origin!=null && !CanApproach(p,t))
                return (MarketOrigin(p)==StaffPool18.Break?"Пока не готов вернуться.":"Агент отклонил переезд.")+
                    " Новый контакт с "+DateOf(90*(Day/90+1))+".";
            return null;
        }

        internal ClubResult232 Hire232(ClubActor232 actor,StaffCandidate p,StaffContract source,decimal salary,int fee,bool apply)
        {
            return Decide232(actor,apply,t=>Appointment232(actor,p,source,salary,fee,null));
        }

        // Submission, direct appointment and final settlement share the very same quote.
        ClubPlan232 Appointment232(ClubActor232 actor,StaffCandidate p,StaffContract source,decimal salary,int fee,StaffBid23 bid)
        {
            int t=actor.Team;
            if(Case20(t)?.Phase==Phase20.Paused)return Denied232("Банкротство · найм закрыт на сезон.");
            string issue=StaffAvailability232(t,p,source);
            if(issue!=null)return Denied232(issue);
            if(actor.Automatic && StaffBids23.Any(x=>x.Name==p.Name))
                return Denied232("Есть открытая заявка на специалиста.");
            var trial=Offices62.Find(o=>o.Team==t)?.Board17?.Interim;
            if(trial!=null && (p.Role==0 || p.Role==trial.Role))
                return Denied232("Должность занята до завершения временной работы помощника.");
            var old=Post23(t,p.Role);
            if(bid!=null)
            {
                if(!StaffBids23.Contains(bid) || bid.Team!=t || bid.Day!=Day || bid.Name!=p.Name ||
                   bid.Role!=p.Role || bid.Seller!=(source?.Club??-1) || bid.Until!=(source?.Until??-1) ||
                   bid.Previous!=old?.Name || bid.PreviousUntil>=0 && bid.PreviousUntil!=old?.Until)
                    return Denied232("Условия заявки изменились.");
            }
            else if(StaffBids23.Any(x=>x.Team==t && x.Role==p.Role))
                return Denied232("Отзовите прежнюю заявку на эту должность в разделе «Штаб».");

            decimal ask=Request23(p,source,t);
            int buyout=Fee23(p,source,t);
            if(!StaffPay30.Grid(salary,t))return Denied232("Проверьте шаг оклада.");
            if(salary<ask)return Denied232("Специалист просит "+SigningMoney(t,StaffPay30.Cash(ask))+
                " в год. Предложено "+SigningMoney(t,StaffPay30.Cash(salary))+".");
            if(salary>Math.Max(ask,StaffMax232))
                return Denied232("Максимальный оклад за год — "+SigningMoney(t,StaffPay30.Cash(Math.Max(ask,StaffMax232)))+
                    ". Предложено "+SigningMoney(t,StaffPay30.Cash(salary))+".");
            if(fee<0 || fee>FeeMax232)return Denied232("Компенсация клубу должна быть от нуля до "+SigningMoney(t,FeeMax232*Million41)+".");
            bool consent=source!=null && Managed(source.Club);
            if(source==null && fee!=buyout || source!=null && !consent && fee<Math.Ceiling(.84*buyout))
                return Denied232("Клуб просит компенсацию "+SigningMoney(t,buyout*Million41)+
                    ". Предложено "+SigningMoney(t,fee*Million41)+".");
            bool pending=actor.Member!=null && bid==null;
            if(consent && !pending && (bid==null || !bid.Accepted))
                return Denied232("Нет согласия владельца на переход.");
            decimal exit=Severance62(old),total=salary+fee+exit;
            long cost=StaffPay30.Cash(total);
            if(Limited20(t) && Room20(t,AnnualWages(t),cost,cost) is string limit20)
                return Denied232(limit20+"\r\n"+StaffBreakdown(t,salary,fee,exit));
            if(actor.Automatic && (p.Role==0 || Active65 && !Nhl82.Is(t)) &&
                StaffBlock18(SnapshotFor62(t),total,p.Role==0)!=null)
                return Denied232("План выплат не покрывает назначение.");
            if(Available14(t)<cost)return Denied232(PaymentShortage(t,"найм",cost)+"\r\n"+StaffBreakdown(t,salary,fee,exit));
            if(pending)
                return Plan232(p.Name+" · заявка до конца дня. При успехе будет списано "+total+" млн ₽.",()=>{
                    StaffBids23.Add(new StaffBid23 { Id=Guid.NewGuid().ToString("N"),Team=t,Day=Day,Name=p.Name,Role=p.Role,
                        Previous=old?.Name,PreviousUntil=old?.Until??-1,Salary=salary,Fee=fee,Seller=source?.Club??-1,Until=source?.Until??-1 });
                    if(consent) MailTo(source.Club,"Кадровая служба","Запрос на переход специалиста",
                        Hockey.Clubs[t]+" предлагает "+ClubMoney86.Cash(source.Club,StaffCredit86(t,source.Club,fee))+
                        " за "+p.Name+". До перехода дня откройте «Мой клуб» → «Штаб». Без согласия перехода не будет.",Day);
                },until:Day+365,cost:cost,pending:true);

            return Plan232(p.Name+" · до "+DateOf(Day+365)+" · оклад "+salary+" млн ₽, выкуп "+fee+
                " млн ₽, замена "+exit+" млн ₽.",()=>{
                if(source!=null)
                {
                    if(consent) AsManager(source.Club,()=>RemoveStaff232(source));
                    else RemoveStaff232(source);
                    if(source.Role==0)ChangeCoach17(source.Club);
                    long received=StaffCredit86(t,source.Club,fee);
                    if(received>0)Post(source.Club,new ClubEntry{Day=Day,Other=received,Description="Компенсация за "+p.Name});
                    MailTo(source.Club,"Кадровая служба","Переход согласован",
                        p.Name+" · "+Hockey.Clubs[t]+" · получено "+ClubMoney86.Cash(source.Club,received)+".",Day);
                }
                if(fee>0)Post(t,new ClubEntry{Day=Day,StaffCost=fee*Million41,Description="Компенсация за "+p.Name});
                if(old!=null)RemoveStaff232(old);
                Post(t,new ClubEntry{Day=Day,StaffCost=StaffPay30.Cash(salary+exit),
                    Description="Штаб · "+p.Name+" · контракт "+salary+" млн ₽, компенсация "+exit+" млн ₽"});
                if(p.Origin!=null && !ReleasedOutside.Contains(p.Name))ReleasedOutside.Add(p.Name);
                StaffDeals.Add(new StaffContract{Name=p.Name,Club=t,Role=p.Role,Salary=salary,Until=Day+365,Previous=p.Role==5?60:70});
                RecordPost9(StaffDeals.Last());
                if(p.Role==0)
                {
                    HeadMoves++;
                    Accounts[t].LastBoardReview=Day;
                    ChangeCoach17(t);
                }
                else if(p.Role<5){StaffMoves++; SetStaffValue(p.Role,t,Grade(p));}
                Trace62(t,"штаб · "+p.Name+" · контракт "+salary+" · компенсация "+exit);
                Log("Клуб «"+Hockey.Clubs[t]+"» · "+StaffCandidate.Roles[p.Role]+" · "+p.Name+
                    (old==null?".":" сменяет специалиста "+old.Name+"."));
            },-cost,Day+365);
        }

        internal ClubResult232 AnswerBid232(ClubActor232 actor,StaffBid23 bid,bool? accept,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(actor.Member==null || bid==null || !StaffBids23.Contains(bid) || bid.Day!=Day ||
                   (accept.HasValue ? t!=bid.Seller : t!=bid.Team))
                    return Denied232("Заявка недоступна.");
                if(!accept.HasValue)return Plan232("Заявка отозвана · "+bid.Name,()=>StaffBids23.Remove(bid));
                if(accept.Value)
                {
                    var source=Post23(t,bid.Role);
                    if(source?.Name!=bid.Name || source.Until!=bid.Until || source.Until<=Day)
                        return Denied232("Договор изменился.");
                    return Plan232(bid.Name+" · переход разрешён.",()=>bid.Accepted=true);
                }
                return Plan232(bid.Name+" · отказ.",()=>{
                    StaffBids23.Remove(bid);
                    MailTo(bid.Team,"Кадровая служба","Переход отклонён",bid.Name+" остаётся в клубе.",Day);
                });
            });
        }

        internal void ResolveStaff23()
        {
            lock(Transactions41)
            {
                if(Room==null)return;
                foreach(var group in StaffBids23.GroupBy(x=>x.Name).OrderBy(g=>g.Key,StringComparer.Ordinal))
                {
                    var p=PeopleMarket.FirstOrDefault(x=>x.Name==group.Key);
                    bool taken=false;
                    foreach(var b in group.Where(x=>Room.Members.Any(m=>m.Club==x.Team)).OrderByDescending(x=>Rubles85(x.Team,1)*x.Salary)
                        .ThenByDescending(x=>p!=null && p.Role==0?p.StyleRating(SystemFor(x.Team)):0)
                        .ThenBy(x=>Health.Risk(BargainingSeed+"/"+Day+"/"+x.Name+"/"+x.Team)).ThenBy(x=>x.Team))
                    {
                        ClubResult232 decision=null;
                        if(!taken)AsManager(b.Team,()=>{
                            var actor=Owner232(Room.Members.First(x=>x.Club==b.Team));
                            var source=StaffDeals.FirstOrDefault(x=>x.Name==b.Name);
                            decision=Decide232(actor,true,t=>Appointment232(actor,p,source,b.Salary,b.Fee,b),settlement:true);
                        });
                        bool ok=decision?.Applied==true;
                        MailTo(b.Team,"Кадровая служба",ok?"Назначение в штабе":"Заявка не прошла",b.Name+
                            (ok?" · оклад за год "+SigningMoney(b.Team,StaffPay30.Cash(b.Salary))+". Договор заключён до "+DateOf(Day+365)+".":
                            taken?" · выбран другой клуб. Средства не списаны.":" · "+decision.Text+" Списаний нет."),Day);
                        taken|=ok;
                    }
                }
                StaffBids23.Clear();
            }
        }
    }
}
