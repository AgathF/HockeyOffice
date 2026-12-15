using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class Decision41
    {
        [XmlAttribute] public string Id, Kind, Actor, Player, Other;
        public PublicDeal5 Public5;
        [XmlAttribute] public int Day, Buyer, Seller, Fee, Signing, Previous, Wage, End, OtherWage;
        [XmlAttribute] public long Before, After, CashBefore, CashAfter, ForecastBefore, ForecastAfter, SellerBefore, SellerAfter;
        [XmlAttribute] public long SellerCashBefore, SellerCashAfter, PayrollBefore, PayrollAfter, FutureBefore, FutureAfter;
    }
    internal struct Outlook41
    {
        internal long Low, End, Debt;
        internal DateTime LowDate;
    }
    public partial class Career
    {
        public List<Decision41> Transactions41=new List<Decision41>();
        // Cash low point through the end of the current financial season.
        // Assume no playoffs and no new borrowing. Accrued salaries survive a trade.
        internal Outlook41 Forecast41(int team,long delta=0,int upFront=0)
        {
            var a=Accounts[team];
            var plan=new Outlook41 { LowDate=Date,Debt=a.Debt,End=Money(team)-upFront*Million41 };
            plan.Low=plan.End;
            int y=FinanceYear41, days=KhlRules41.Days(y);
            var end=KhlRules41.End(y);
            long salary=AnnualWages(team)+delta;
            long fixedNet=MonthlyGuaranteed(team)-(AnnualStaff(team)+AnnualOperations(team))/12-MonthlyUpkeep(team);
            long due=a.Accrued;
            var gates=a.Journal.Where(e=>e.Capacity>0).Reverse().Take(8).ToArray();
            long gate=gates.Length==0 ? (long)(Arena.All[team].Ticket*Capacity(team)*.67)-MatchRent(team)
                : (long)gates.Average(e=>e.Net);
            var schedule=Schedule(y);
            var d=Date.AddDays(1);
            while(d<end)
            {
                DateTime until=new DateTime(d.Year,d.Month,1).AddMonths(1);
                int from=(d-Fixture.Start).Days,to=(until-Fixture.Start).Days;
                int home=0,away=0;
                foreach(var f in schedule)
                    if(f.Day>=from && f.Day<to){if(f.Home==team)home++;else if(f.Away==team)away++;}
                if(d.Month==8)
                {
                    if(a.CampYear!=y && d.Day<=8)plan.End-=CampCost(team,a.CampMode);
                    if(a.PassYear!=y && d.Day<=25)plan.End+=(long)(Capacity(team)*.17*34*Arena.All[team].Ticket);
                }
                due+=salary*(until-d).Days/days;
                long principal=Math.Min(5000000L,plan.Debt);
                plan.End+=fixedNet+home*gate-away*3100000L-due*114/100-principal-plan.Debt/100-Math.Max(0,-plan.End)*18/1000;
                plan.Debt-=principal;
                if(plan.End<plan.Low){plan.Low=plan.End;plan.LowDate=until.AddDays(-1);}
                due=0;d=until;
            }
            return plan;
        }

        internal string BudgetText41(int t)
        {
            int y=FinanceYear41;
            var now=Limits41(t);var plan=Forecast41(t);
            var min=Minimum41(t);
            long next=FutureCap41(t,y+1);
            long reg=Limits41(t,registered:true).Cap;
            return "Потолок "+Amount41(now.Cap)+" / "+SalaryCap+" млн ₽ · свободно "+Amount41(SalaryCap*Million41-now.Cap)
                +" · после заявки "+Amount41(SalaryCap*Million41-reg)+" · резерв премий "+Amount41(WinReserve41(t))
                +(PartialHistory41==y ? "\r\nЧасть сезона без нового журнала. Итоговый взнос отключён." : "")
                +"\r\nОклады основы "+Amount41(now.Floor)+" млн ₽ · "+(min>0 ? "минимум до 25.01 включительно "+Amount41(min) :
                Date<Registration41(t,y) ? "заявка "+Registration41(t,y).ToString("dd.MM")+" · минимум "+Amount41(SalaryFloor*900000L) : "промежуточный контроль завершён")
                +" · итоговый пол "+SalaryFloor+" (зачтено "+Amount41(FinalFloor41(t))+")"
                +"\r\nПрогноз на 31.05."+ (y+1)+" с учётом долга "+Amount41(plan.End)+" млн ₽ · минимум "+Amount41(plan.Low)+" на "+plan.LowDate.ToString("dd.MM")
                +"\r\nСледующий сезон · под потолком уже "+Amount41(next)+" из "+KhlRules41.Ceiling(y+1)+" млн ₽"
                +(min>now.Floor ? "\r\nДо промежуточного минимума не хватает "+Amount41(min-now.Floor)+" млн ₽." : "")
                +(plan.Low<0 ? "\r\nРиск кассового разрыва. Отложите необязательные сделки." : "")
                +"\r\nОценка без плей-офф и новых кредитов. Учитываются календарь, касса, поездки, платежи и проценты.";
        }

        // Art. 39. The clock is daily, so the end of 25 January is inclusive.
        internal static bool WindowG41(DateTime date)
        {
            return date<=new DateTime(KhlRules41.Year(date)+1,1,25);
        }
        internal long WinReserve41(int t)
        {
            int y=FinanceYear41;
            if(Date>Fixture.Start.AddDays(Schedule(y).Last().Day))return 0;
            int remaining=Schedule(y).Count(g=>g.Day>Day && (g.Home==t || g.Away==t));
            // Maximum regular wins and four wins per playoff round.
            return remaining*350000L+4L*(2+3+4+5)*435000;
        }
        internal string Issue41(int t,Player add,Player drop=null,int wage=0,int term=0,int signing=0,
            int fee=0,bool sendDown=false,bool rehab=false,bool automated=false,bool checkPlan=true)
        {
            if(add!=null && add!=drop && add.Team!=t && !WindowG41(Date))
                return "Период переходов и дозаявок завершён 25 января. Открытие 1 июня.";
            var after=Limits41(t,add,drop,wage,signing,null,sendDown,rehab);
            long cap=SalaryCap*Million41;
            if(after.Cap>cap && after.Cap>=Limits41(t).Cap)
                return "Потолок превышен на "+Amount41(after.Cap-cap)+" млн ₽.";
            if(!Registered41(t))
            {
                var registration=Limits41(t,add,drop,wage,signing,true,sendDown,rehab);
                if(registration.Cap>cap && registration.Cap>=Limits41(t,registered:true).Cap)
                    return "При заявке не хватит "+Amount41(registration.Cap-cap)+" млн ₽ под потолком.";
            }
            if(add!=null && add!=drop)
            {
                var ready=Registered41(t) ? after : Limits41(t,add,drop,wage,signing,true);
                if(ready.Cap+WinReserve41(t)>cap && ready.Cap>Limits41(t,registered:true).Cap)
                    return "Не хватает места под потолком для резерва командных премий ("+Amount41(WinReserve41(t))+" млн ₽).";
            }
            if(drop!=null && after.Floor<Minimum41(t) && after.Floor<Limits41(t).Floor)
                return "Оклады основы ниже 90% пола на "+Amount41(Minimum41(t)-after.Floor)+" млн ₽.";
            if((long)fee+signing>0 && Money(t)<((long)fee+signing)*Million41)return "Недостаточно денег на разовые выплаты.";
            if(add!=null)
            {
                int end=wage>0 ? FinanceYear41+term : add.ContractEnd41+add.NextTerm41;
                for(int y=FinanceYear41+1;y<end;y++)
                {
                    long next=FutureCap41(t,y,add,drop,wage,term);
                    if(next>KhlRules41.Ceiling(y)*Million41)
                        return "Превышен потолок сезона "+y+"/"+(y+1)+" на "+Amount41(next-KhlRules41.Ceiling(y)*Million41)+" млн ₽.";
                }
                if(checkPlan && (automated || !Managed(t)))
                {
                    long delta=after.Payroll-AnnualWages(t);
                    var plan=Forecast41(t,delta,fee+signing);
                    if(plan.Low<0 && (delta>0 || fee+signing>0) && plan.Low<Forecast41(t).Low &&
                        Limits41(t).Floor>=SalaryFloor*Million41 && Players.Count(x=>x.Team==t && x.Position==add.Position)>=RoleSlots(add.Position))
                        return "Штаб прогнозирует дефицит "+Amount41(-plan.Low)+" млн ₽.";
                }
            }
            return null;
        }
        internal string BidIssue41(Player p,int buyer,int wage,int years,int bonus,int fee=0)
        {
            if(p.Team>=0)
            {
                if(Cooling41(p))return "Клубы не обсуждают повторный переход в первые 28 дней.";
                if(p.NextWage41>0)return "Уже есть продление. Возможен обмен с сохранением обоих договоров.";
                string seller=Issue41(p.Team,null,p);
                if(seller!=null)return "Клуб продавца не может зарегистрировать переход.";
            }
            if(p.Team<0 && !WindowG41(Fixture.Start.AddDays(AgentOffers.Where(o=>o.PlayerId==p.Id).Select(o=>o.Due).DefaultIfEmpty(Day+2).First())))
                return "Решение агента придётся на закрытый период регистрации.";
            return Issue41(buyer,p,null,wage,years,bonus,fee);
        }

        internal string Preview41(Player add,Player drop,int wage,int years,int signing,int fee)
        {
            int t=Club;
            bool hidden=wage==0 && add!=null && PrivatePay41(add);
            string issue=wage>0 ? BidIssue41(add,t,wage,years,signing,fee) : Issue41(t,add,drop,0,0,0,fee);
            if(drop!=null && add!=null)issue=SwapIssue41(add,drop,fee);
            var after=Limits41(t,add,drop,wage,signing,true);
            long delta=after.Payroll-AnnualWages(t);
            var plan=Forecast41(t,delta,signing+fee);
            long next=FutureCap41(t,FinanceYear41+1,add,drop,wage,years);
            Func<long,string> fmt=v=>hidden ? "≈"+(Math.Round(v/20000000.0)*20).ToString("0") : Amount41(v);
            long current=Limits41(t,add,drop,wage,signing).Cap;
            long headroom=SalaryCap*Million41-after.Cap;
            string cash=Amount41(Money(t)-((long)fee+signing)*Million41);
            return "Касса "+cash+" млн ₽   ·   прогноз минимума "+fmt(plan.Low)+" млн ₽"
                +"\r\nГодовые расходы на игроков изменятся на "+fmt(delta)+" млн ₽"
                +"\r\nМесто под потолком сейчас "+fmt(SalaryCap*Million41-current)+"   ·   после заявки "+fmt(headroom)+" млн ₽"
                +"\r\nНа "+(FinanceYear41+1)+"/"+((FinanceYear41+2)%100)+" занято "+fmt(next)+" из "+KhlRules41.Ceiling(FinanceYear41+1)+" млн ₽"
                +(issue!=null ? "\r\n"+(hidden && !issue.StartsWith("Второй клуб") && !issue.Contains("28 дней") ?
                    "Проверьте бюджет и условия регистрации." : issue) : plan.Low<0 ? "\r\nРиск дефицита по месячному плану." : "");
        }
        internal string RenewPreview41(Player p,int years,int wage)
        {
            int next=FinanceYear41+1;
            long committed=FutureCap41(p.Team,next);
            if(next>=p.ContractEnd41 && next<p.ContractEnd41+years && p.AgeIn(next)>20)committed+=wage*Million41;
            return "На следующий сезон занято "+Amount41(committed)+" из "+KhlRules41.Ceiling(next)+" млн ₽. За весь срок "+(years*wage)+" млн ₽.";

        }
        internal bool Cooling41(Player p)
        {
            return p!=null && Transactions41.Any(x=>Day-x.Day<28 &&
                (x.Kind=="переход" || x.Kind=="обмен" || x.Kind=="свободный агент" || x.Kind=="отказы") &&
                (x.Player==p.Id || x.Other==p.Id));
        }
        internal string SwapIssue41(Player a,Player b,int fee,bool checkPlan=true)
        {
            if(a==null || b==null || a.Team<0 || b.Team<0 || a.Team==b.Team)return "Проверьте составы.";
            if(Cooling41(a)||Cooling41(b))return "Клубы не обсуждают повторный переход в первые 28 дней.";
            var own=Issue41(b.Team,a,b,fee:fee,checkPlan:checkPlan);
            if(own!=null)return b.Team==Club && PrivatePay41(a) ? "Наш клуб · "+PublicReason419(own) : own;
            var other=Issue41(a.Team,b,a,fee:-fee,checkPlan:checkPlan);
            return other==null ? null : "Второй клуб · "+PublicReason419(other);
        }
        void SeekFloor41(int t)
        {
            if(AgentOffers.Any(o=>o.Club==t) || Date>new DateTime(FinanceYear41+1,1,25))return;
            var free=Players.Where(p=>p.Team<0 && !p.Retired && CanRegister(t,p))
                .OrderByDescending(p=>p.Overall+ScoutDeviation(p,t)).Take(12);
            foreach(var p in free)
            {
                int offer=Demand41(p,t,2,1,false);
                if(offer>MarketWage(p)*1.15 || Issue41(t,p,null,offer,2,automated:true)!=null)continue;
                SubmitFreeAgentOffer(p,t,offer,2,1,0,true);
                if(AgentOffers.Any(o=>o.Club==t))break;
            }
        }

        Decision41 Begin41(string kind,Player p,int buyer,int fee=0,int signing=0,Player other=null,bool automatic=false)
        {
            int t=buyer>=0 ? buyer : p.Team;
            var before=Limits41(t);
            return new Decision41 {Id=FinanceYear41+"-"+(Transactions41.Count+1),Kind=kind,Day=Day,Buyer=buyer,Seller=p.Team,
                Actor=automatic ? (Managed(t) ? "штаб" : "ИИ") : Managed(t) || p.Team>=0 && Managed(p.Team) ? "менеджер" : "ИИ",
                Public5=StartPublic5(p,other,kind),Player=p.Id,Other=other?.Id,Fee=fee,Signing=signing,Previous=p.Team<0 ? 0 : p.Wage,OtherWage=other?.Wage ?? 0,
                Before=before.Cap,SellerBefore=p.Team>=0 ? Limits41(p.Team).Cap : 0,CashBefore=Money(t),ForecastBefore=Forecast41(t).Low,
                SellerCashBefore=p.Team>=0 ? Money(p.Team) : 0,PayrollBefore=before.Payroll,FutureBefore=FutureCap41(t,FinanceYear41+1)};
        }
        void Finish41(Decision41 d,Player p)
        {
            if(Transactions41.Any(x=>x.Id==d.Id))return;
            int t=d.Buyer>=0 ? d.Buyer : d.Seller;
            d.After=Limits41(t).Cap;d.SellerAfter=d.Seller>=0 ? Limits41(d.Seller).Cap : 0;
            d.CashAfter=Money(t);d.ForecastAfter=Forecast41(t).Low;
            d.SellerCashAfter=d.Seller>=0 ? Money(d.Seller) : 0;
            d.PayrollAfter=AnnualWages(t);d.FutureAfter=FutureCap41(t,FinanceYear41+1);
            d.Wage=p.Team<0 ? 0 : d.Kind=="продление" && p.NextWage41>0 ? p.NextWage41 : p.Wage;
            d.End=p.ContractEnd41+p.NextTerm41;
            ConfirmPublic5(d,p);
            Transactions41.Add(d);
        }
        void PayFee41(Decision41 d)
        {
            if(d.Fee==0)return;
            string description="Переход "+d.Id+" · "+d.Actor+" · "+d.Player;
            Post(d.Buyer,new ClubEntry {Day=Day,Other=-d.Fee*Million41,Description=description});
            Post(d.Seller,new ClubEntry {Day=Day,Other=d.Fee*Million41,Description=description});
        }
    }
}
