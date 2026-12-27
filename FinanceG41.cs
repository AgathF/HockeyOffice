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
        public ExchangeView18 Exchange18;
        // Set by Begin41 or a pending quote, consumed only after settlement.
        internal string Intent17,Plan17;
        internal int Role17=-1;
        [XmlAttribute] public int Day, Buyer, Seller, Fee, Signing, Previous, Wage, End, OtherWage;
        [XmlAttribute] public long Before, After, CashBefore, CashAfter, ForecastBefore, ForecastAfter, SellerBefore, SellerAfter;
        [XmlAttribute] public long SellerCashBefore, SellerCashAfter, PayrollBefore, PayrollAfter, FutureBefore, FutureAfter;
    }
    internal struct Outlook41
    {
        internal long Low, End, Debt, Payroll, Charges, Conditional, LoanService, FundService, Severance, Bids;
        internal DateTime? FirstShort;
        internal long Free => Math.Max(0, Low - Conditional - Bids);
        internal void Flow(DateTime date, long change)
        {
            End += change;
            if (End < 0 && !FirstShort.HasValue) FirstShort = date;
            if (End < Low) { Low = End; LowDate = date; }
        }
        internal DateTime LowDate;
    }
    public partial class Career
    {
        public List<Decision41> Transactions41=new List<Decision41>();
        // Cash low point through the end of the current financial season.
        // Assume no playoffs and no new borrowing. Accrued salaries survive a trade.
        internal Outlook41 Forecast41(int team, long delta=0, int upFront=0,
            Player[] outgoing=null, Player[] incoming=null, long settlement=0, string replacingBid=null)
        {
            if(Active65)return Project65(team,delta:delta,upFront:upFront,players:(incoming?.Length??0)-(outgoing?.Length??0),
                settlement:settlement,replacing:replacingBid).Plan;
            var a = Accounts[team];
            var plan = new Outlook41 { LowDate=Date, Debt=a.Debt, End=Money(team)-upFront*Million41-settlement-a.Unpaid73 };
            plan.Low = plan.End;
            plan.Flow(Date, 0);
            int year = PayrollYear86(team);
            DateTime start = PayrollStart86(team,year);
            DateTime end = PayrollEnd86(team,year);
            int days = (end-start).Days;
            long salary = AnnualWages(team) + delta;
            long fixedCosts = AnnualStaff(team)/12 + AnnualOperations(team)/12;
            long income = MonthlyGuaranteed(team);
            long due = a.Accrued;
            int elapsed = (Date-start).Days+1;
            // Each active contract accrues separately. Allocate the fractional
            // rouble remainder to May so the forecast closes to the ledger.
            long accruedRates = Nhl82.Is(team)?salary*elapsed/days:OtherPayroll[team]*Million41*elapsed/days;
            var gates = a.RecentGates19(8).ToArray();
            int seats = a.PassYear == year ? a.PassCount : PassDemand(team,a.Discount);
            long gate = gates.Length == 0
                ? (long)(a.Ticket * Math.Max(0, Math.Min(Arena.All[team].Seats,Capacity(team))-seats) * .78) - MatchRent(team)
                : (long)gates.Average(e => e.Net);
            var schedule = Fixtures7(team,year);
            int index = 0;
            while (index < schedule.Length && schedule[index].Day <= Day) index++;
            var players = ContractsOf41(team);
            if (outgoing != null) players = players.Except(outgoing);
            if (incoming != null) players = players.Concat(incoming);
            foreach (var p in players)
            {
                if(Nhl82.Is(team))break;
                accruedRates += Package41.Read(p,p.InSystem,payer:team).Club*elapsed/days;
                if (!ContractPolicy42.Bonuses) continue;
                var terms = p.TermsG41;
                if (terms != null && terms.TeamPaidYear != year && Closed5(year) == null)
                    plan.Conditional += terms.TeamMax * Million41;
                if (ReviewedBonus41 == year) continue;
                if (terms != null && terms.IndividualPaidYear != year)
                    plan.Conditional += terms.IndividualMax * Million41;
                plan.Conditional += Math.Max(0,p.TopThreeBonus41-p.PaidBonus41)*Million41;
            }
            foreach (var bid in AgentOffers.Where(o => o.Club == team && o.Due >= Day && o.PlayerId != replacingBid))
                plan.Bids += ContractPolicy42.Signing(bid.Signing)*Million41 + bid.Rub29*114/100 *
                    Math.Max(0,(end-Fixture.Start).Days-bid.Due-1)/days;
            for (var date = Date.AddDays(1); date < end; date = date.AddDays(1))
            {
                if (date.Month == 8 && date.Day == 8 && a.CampYear != year)
                    plan.Flow(date,-CampCost(team,a.CampMode,(incoming?.Length ?? 0)-(outgoing?.Length ?? 0)));
                if (date.Month == 8 && date.Day == 25 && a.PassYear != year)
                    plan.Flow(date,PassSales(team,a.Discount));
                int day = (date-Fixture.Start).Days;
                long capital=Due63(team,day);
                if(capital!=0) plan.Flow(date,-capital);
                while (index < schedule.Length && schedule[index].Day == day)
                {
                    var game = schedule[index++];
                    if (game.Home == team) plan.Flow(date,gate-(ContractPolicy42.Bonuses ? 175000 : 0));
                    if (game.Away == team) plan.Flow(date,-3100000-(ContractPolicy42.Bonuses ? 175000 : 0));
                }
                due += Portion41(salary,(date-start).Days,days);
                if (date.AddDays(1)==end && (outgoing!=null || incoming!=null || delta==0))
                    due += salary*elapsed/days-accruedRates;
                if (date.Day == 1)
                {
                    long part = Due42(team,date);
                    plan.Severance += part;
                    plan.Flow(date,-part);
                }
                if (date.AddDays(1).Month == date.Month) continue;
                long month=fixedCosts+FutureUpkeep63(team,day);
                long principal = Math.Min(Principal7(team),plan.Debt);
                long service = principal + plan.Debt/100 + Math.Max(0,-(plan.End+income-month))*18/1000;
                plan.LoanService += service;
                plan.Payroll += due;
                plan.Charges += due*14/100;
                plan.Flow(date,income-month-service-due-due*14/100);
                plan.Debt -= principal;
                due = 0;
            }
            return plan;
        }

        internal string BudgetText41(int t)
        {
            if(Nhl82.Is(t))return CapText82(t);
            int y=FinanceYear41;
            var now=Limits41(t);var plan=Forecast41(t);
            long later=Departures41.Where(d=>d.Team==t).Sum(d=>d.Deferred42-d.Paid42);
            var min=Minimum41(t);
            long next=FutureCap41(t,y+1);
            long reg=Limits41(t,registered:true).Cap;
            return (World73?PayInfo73(t)+"\r\n":"")+(Lower7(t)?"ВХЛ · внутренний лимит расходов клуба, без обязательного пола.\r\n":"")+BudgetLabel73(t)+" "+Amount41(now.Cap)+" / "+Cap73(t)+" млн ₽ · свободно "+Amount41(Cap73(t)*Million41-now.Cap)
                +" · после заявки "+Amount41(Cap73(t)*Million41-reg)
                +(PartialHistory41==y ? "\r\nЧасть сезона без нового журнала. Итоговый взнос отключён." : "")
                +"\r\nЗарплаты основы "+Amount41(now.Floor)+" млн ₽ · "+(min>0 ? "минимум до 25.01 включительно "+Amount41(min) :
                Date<Registration41(t,y) ? "заявка "+Registration41(t,y).ToString("dd.MM")+" · минимум "+Amount41(Floor7(t)*900000L) : "промежуточный контроль завершён")
                +" · итоговый пол "+Floor7(t)+" (зачтено "+Amount41(FinalFloor41(t))+")"
                +"\r\nПрогноз на 31.05."+ (y+1)+" с учётом долга "+Amount41(plan.End)+" млн ₽ · минимум "+Amount41(plan.Low)+" на "+plan.LowDate.ToString("dd.MM")
                +"\r\nСледующий сезон · под потолком уже "+Amount41(next)+" из "+Cap73(t,y+1)+" млн ₽"
                +(min>now.Floor ? "\r\nДо промежуточного минимума не хватает "+Amount41(min-now.Floor)+" млн ₽." : "")
                +"\r\nДо 31 мая, млн ₽ · зарплаты "+Amount41(plan.Payroll)+" · страхование "+Amount41(plan.Charges)
                +(plan.FundService==0?"":" · возврат КХЛ "+Amount41(plan.FundService))
                +" · долг и проценты "+Amount41(plan.LoanService)+" · пособия "+Amount41(plan.Severance)
                +(later>plan.Severance ? "\r\nПособия следующих сезонов "+Amount41(later-plan.Severance)+" млн ₽" : "")
                +"\r\nЗаявки агентам "+Amount41(plan.Bids)
                +" · свободно по прогнозу "+Amount41(plan.Free)+" млн ₽"
                +"\r\nФиндиректор · "+(plan.FirstShort.HasValue ? "первый риск дефицита "+plan.FirstShort.Value.ToString("dd.MM.yyyy")
                    +". Сократите будущие выплаты или привлеките "+Amount41(-plan.Low)+" млн ₽ до этой даты."
                    : plan.Free==0 ? "отложите траты до решения агентов." : "учитывайте открытые заявки.")
                +"\r\nРасчёт до конца финансового сезона без плей-офф и новых займов.";
        }

        // Art. 39. The clock is daily, so the end of 25 January is inclusive.
        internal bool RegistrationWindow42(int team,DateTime date) =>
            Nhl82.Is(team)?date<=NhlRules82.Deadline(NhlRules82.Year(date)):
            date<=(Lower7(team) ? new DateTime(KhlRules41.Year(date)+1,2,1) : new DateTime(KhlRules41.Year(date)+1,1,25));
        internal static bool WindowG41(DateTime date)
        {
            return date<=new DateTime(KhlRules41.Year(date)+1,1,25);
        }
        internal long WinReserve41(int t)
        {
            if (!ContractPolicy42.Bonuses) return 0;
            int y=FinanceYear41;
            if(Date>Fixture.Start.AddDays(Schedule(y).Last().Day))return 0;
            int remaining=Schedule(y).Count(g=>g.Day>Day && (g.Home==t || g.Away==t));
            // Maximum regular wins and four wins per playoff round.
            return remaining*350000L+4L*(2+3+4+5)*435000;
        }
        internal string Issue41(int t,Player add,Player drop=null,int wage=0,int term=0,int signing=0,
            int fee=0,bool sendDown=false,bool rehab=false,bool automated=false,bool checkPlan=true,bool international=false,int cut29=0)
        {
            if(!Pay29.Valid(t,wage,cut29) || cut29!=0 && (!Lower7(t) && wage==1 || international))
                return "Проверьте сумму оклада и лигу.";
            if(Suspended16(t) && add!=null && add!=drop)return "Клуб приостановлен. Регистрация закрыта.";
            if(drop?.Called9==true && (add!=drop || sendDown) || add?.Called9==true && add.Team!=t)
                return "Сначала верните игрока в МХЛ.";
            if(!international && fee>0 && add!=null && add.Team>=0 && add.Team!=t && add.LastMarket85!=0 &&
                fee>Resale85(add,false))
                return "В первый год после международной сделки компенсация ограничена суммой приобретения.";
            if(!international && ((drop!=null && Reserved85(drop.Id)) || (add!=null && Reserved85(add.Id))))
                return "Согласовано международное освобождение. Сначала отмените запрос.";
            if(Nhl82.Is(t))
            {
                if(add!=null && add.Team!=t && drop==null && Main82(t).Count()+Subs82(t).Count()>=50)
                    return "В организации уже 50 договоров.";
                if(fee!=0 || sendDown || rehab)return "Используйте обмены или резерв НХЛ.";
                if(!international && add!=null && add.Team>=0 && add.Team!=t)
                    return drop==null?"Игрок НХЛ доступен только для обмена.":CanSwap82(add,drop);
                if(add!=null && add.Team!=t && !RegistrationWindow42(t,Date))return "Окно регистрации НХЛ закрыто до 1 июля.";
                if(add!=null && add.Team!=t && drop==null && !IncomingRoom18(t,add,wage))
                    return "При возвращении из списка травмированных во время паузы не хватит места или запаса под потолком.";
                int minimum=NhlRules82.MinOffer(CapYear82+Math.Max(0,term-1));
                if(wage>0 && wage<minimum)return "Минимальный оклад НХЛ на этот срок — "+Salary85(t,minimum)+
                    " за сезон. Предложено "+Salary85(t,wage)+".";
                if(add!=null && add.Team!=t && Book82(t)?.Emergency88?.Calls.Any(c=>c.Exception)==true)
                {
                    var before=Count82(t,CapYear82);
                    var preview=Count82(t,CapYear82,Main82(t).Where(p=>p!=drop).Concat(new[]{add}),Subs82(t),add,wage);
                    if(preview.Exception>before.Exception)return "Сделка увеличит перенос по 50.10(e).";
                }
                var test=Limits82(t,add,drop,wage,true,false,null,null);
                if(test.Cap>10*NhlRules82.Upper(CapYear82) && test.Cap>=Limits41(t,registered:true).Cap)
                    return PayrollLimit(t,CapYear82,10*NhlRules82.Upper(CapYear82),test.Cap);
                if(drop!=null && test.Floor<Minimum41(t))return "Сумма окажется ниже пола НХЛ.";
                if(Date<NhlRules82.Filing(CapYear82))
                {
                    long summer=Limits82(t,add,drop,wage,false,false,null,null).Cap;
                    long limit=10*NhlRules82.SummerLimit(CapYear82);
                    if(summer>limit)return OverLimit(t,"Летний лимит НХЛ на сезон "+SeasonName(CapYear82),limit,summer);
                }
                if(add!=null && drop==null && add.Team!=t && Date>=NhlRules82.Filing(CapYear82) && Count82(t,CapYear82).Active>=MaxActive82(CapYear82))
                    return "В заявке нет места. Переведите запасного в резерв.";
                for(int y=CapYear82+1;y<CapYear82+term;y++)
                {
                    long next=Projection82(t,y,add,drop,wage,term);
                    if(next>10*NhlRules82.Upper(y))return PayrollLimit(t,y,10*NhlRules82.Upper(y),next);
                }
                return null;
            }
            if(World73 && drop!=null && Keeper42(drop) && add==null &&
                ReleaseKeeper18(t,new[]{drop},Array.Empty<Player>()) is string gap18)return gap18;
            signing=ContractPolicy42.Signing(signing);
            if(add!=null && add!=drop && add.Team!=t && !RegistrationWindow42(t,Date))
                return "Период переходов и дозаявок завершён "+(Lower7(t)?"1 февраля":"25 января")+". Открытие 1 июня.";
            if(World73 && add!=null && !sendDown && add.Team!=t)
            {
                string blocked=Registration73(t,add,drop);
                if(blocked!=null)return blocked;
                if(wage>0 && !Lower7(t) && add.AgeIn(FinanceYear41)>=22 && wage<3)return "Минимум для игрока 22+ в КХЛ — 3 млн ₽.";
            }
            var after=Limits41(t,add,drop,wage,signing,null,sendDown,rehab,cut29:cut29);
            long cap=Cap73(t)*Million41;
            if(after.Cap>cap && after.Cap>=Limits41(t).Cap)
                return PayrollLimit(t,FinanceYear41,cap,after.Cap);
            if(!Registered41(t))
            {
                var registration=Limits41(t,add,drop,wage,signing,true,sendDown,rehab,cut29:cut29);
                if(registration.Cap>cap && registration.Cap>=Limits41(t,registered:true).Cap)
                    return PayrollLimit(t,FinanceYear41,cap,registration.Cap,true);
            }
            if(drop!=null && after.Floor<Minimum41(t) && after.Floor<Limits41(t).Floor)
                return "Зарплаты основы ниже 90% пола на "+Amount41(Minimum41(t)-after.Floor)+" млн ₽.";
            if((long)fee+signing>0 && Available14(t)<((long)fee+signing)*Million41)
                return PaymentShortage(t,signing>0?"разовые выплаты":"компенсацию клубу",((long)fee+signing)*Million41);
            if(add!=null)
            {
                int end=wage>0 ? FinanceYear41+term : add.ContractEnd41+add.NextTerm41;
                for(int y=FinanceYear41+1;y<end;y++)
                {
                    long next=FutureCap41(t,y,add,drop,wage,term,cut29);
                    if(next>Cap73(t,y)*Million41)
                        return PayrollLimit(t,y,Cap73(t,y)*Million41,next);
                }
                if(Limited20(t) && !sendDown && (add!=drop || wage>0))
                {
                    if(fee==0 && signing==0 && (drop==null || drop==add) && Vacancy20(t,add,wage,term,cut29))return null;
                    long spent=(Math.Max(0,fee)+signing)*Million41;
                    var denied=Room20(t,after.Payroll,(wage>0?Pay29.Rub(wage,cut29):Pay29.Rub(add.Wage,add.Cut29))+spent,spent,add.Id);
                    if(denied!=null)return denied;
                }
                if(checkPlan && (automated || !Managed(t)))
                {
                    long delta=after.Payroll-AnnualWages(t);
                    if(!sendDown && delta>0 && Essential15(t,add,drop,wage,term,fee+signing,after.Payroll))return null;
                    if(!sendDown && delta>0 && OverPlan29(t,after.Payroll,add.Id))
                        return "ВХЛ · после сделки клубу не хватит годового бюджета на оклады.";
                    var plan=Forecast41(t,delta,fee+signing,replacingBid:add.Id);
                    long bids=plan.Bids;
                    if(Active65 && Lower7(t) && (delta>0 || fee+signing>0) &&
                        (Accounts[t].Unpaid73>0 || plan.Low-bids<Math.Min(0,Forecast41(t).Low)))
                        return "ВХЛ · новая сделка не обеспечена средствами на ведомость.";
                    if(plan.Low-bids<0 && (delta>0 || fee+signing>0) && plan.Low<Forecast41(t).Low &&
                        Limits41(t).Floor>=Floor7(t)*Million41 && Players.Count(x=>x.Team==t && x.Position==add.Position)>=RoleSlots(add.Position))
                        return "Штаб прогнозирует дефицит "+Amount41(bids-plan.Low)+" млн ₽.";
                }
            }
            return null;
        }
        // Until the manager joins the auction, quoting a rival's earlier deadline
        // would reveal a competing bid near the end of the registration window.
        internal int BidDeadline231(Player p,int buyer) =>
            AgentOffers.Where(o=>o.PlayerId==p.Id && o.Club==buyer).Select(o=>o.Due).DefaultIfEmpty(Day+2).First();

        internal string BidIssue41(Player p,int buyer,int wage,int years,int bonus,int fee=0,int cut29=0)
        {
            if(p.Team>=0)
            {
                if(Nhl82.Is(buyer) || Nhl82.Is(p.Team))return "Используйте обмен НХЛ или международное освобождение.";
                if(Cooling41(p))return "Клубы не обсуждают повторный переход в первые 28 дней.";
                if(p.NextWage41>0)return "Уже есть продление. Возможен обмен с сохранением обоих договоров.";
                string seller=Issue41(p.Team,null,p);
                if(seller!=null)return "Клуб продавца не может зарегистрировать переход.";
            }
            if(fee>0 && Accounts[buyer].Unpaid73>0)return "Сначала погасите задержанные зарплаты.";
            if(p.Team<0 && !RegistrationWindow42(buyer,Fixture.Start.AddDays(BidDeadline231(p,buyer))))
                return "Решение агента придётся на закрытый период регистрации.";
            return Issue41(buyer,p,null,wage,years,bonus,fee,cut29:cut29);
        }

        internal string Preview41(Player add,Player drop,int wage,int years,int signing,int fee,int cut29=0,bool includeIssue=true)
        {
            int t=Club;
            if(Nhl82.Is(t))
            {
                var test=Limits41(t,add,drop,wage,registered:true);
                string problem=includeIssue?Issue41(t,add,drop,wage,years,fee:fee):null;
                return "Изменение расходов клуба за год "+NhlRules82.Usd((test.Payroll-AnnualWages(t))/10)+
                    "\r\nСвободно после заявки "+NhlRules82.Usd(NhlRules82.Upper(CapYear82)-test.Cap/10)+
                    (problem==null?"":"\r\n"+problem);
            }
            signing=ContractPolicy42.Signing(signing);
            bool hidden=wage==0 && add!=null && PrivatePay41(add);
            string issue=!includeIssue?null:wage>0 ? BidIssue41(add,t,wage,years,signing,fee,cut29) : Issue41(t,add,drop,0,0,0,fee);
            if(drop!=null && add!=null)issue=SwapIssue41(add,drop,fee);
            var after=Limits41(t,add,drop,wage,signing,true,cut29:cut29);
            long delta=after.Payroll-AnnualWages(t);
            var plan=Forecast41(t,delta,signing+fee);
            long next=FutureCap41(t,FinanceYear41+1,add,drop,wage,years,cut29);
            Func<long,string> fmt=v=>hidden ? "≈"+(Math.Round(v/20000000.0)*20).ToString("0") : Amount41(v);
            long current=Limits41(t,add,drop,wage,signing,cut29:cut29).Cap;
            long headroom=Cap73(t)*Million41-after.Cap;
            string cash=Amount41(Money(t)-((long)fee+signing)*Million41);
            return "Бюджет "+cash+" млн ₽   ·   прогноз минимума "+fmt(plan.Low)+" млн ₽"
                +"\r\nГодовые расходы на игроков изменятся на "+fmt(delta)+" млн ₽"
                +"\r\nМесто под потолком сейчас "+fmt(Cap73(t)*Million41-current)+"   ·   после заявки "+fmt(headroom)+" млн ₽"
                +"\r\nНа "+(FinanceYear41+1)+"/"+((FinanceYear41+2)%100)+" занято "+fmt(next)+" из "+Cap73(t,FinanceYear41+1)+" млн ₽"
                +(issue!=null ? "\r\n"+(hidden && !issue.StartsWith("Второй клуб") && !issue.Contains("28 дней") ?
                    "Проверьте бюджет и условия регистрации." : issue) : plan.Low<0 ? "\r\nРиск дефицита по месячному плану." : "");
        }
        internal string RenewPreview41(Player p,int years,int wage,int cut29=0)
        {
            if(Nhl82.Is(p.Team))
            {
                var window=RenewalWindow82(p);
                if(window!=null)return window;
                bool reserve=Reserve82.Contains(p);
                long space=ExtensionSpace86(p,years,wage,reserve);
                if(reserve)return "В резерве за сезон "+NhlRules82.Usd(ExtensionRate86(p,p.ContractEnd41,wage).Cost(true))+
                    ". Под потолком от "+NhlRules82.Usd(space)+", при вызове от "+NhlRules82.Usd(ExtensionSpace86(p,years,wage,false))+".";
                return "Свободно под потолком после продления от "+NhlRules82.Usd(space)+". За срок "+NhlRules82.Usd(wage*years*100000L)+".";
            }
            long remaining=long.MaxValue;
            int year=p.ContractEnd41;
            for (int y=p.ContractEnd41;y<p.ContractEnd41+years;y++)
            {
                long charge=p.AgeIn(y)<=20 ? 0 : Reentry42(p.Team,p,y,Pay29.Rub(wage,cut29));
                long room=Cap73(p.Team,y)*Million41-FutureCap41(p.Team,y,drop:p)-charge;
                if (room<remaining) { remaining=room; year=y; }
            }
            string warning=Active65 && Lower7(p.Team) && RenewalRisk14(p,wage)?"Риск дефицита по ведомости ВХЛ. ":"";
            return warning+"После продления под потолком от "+Amount41(remaining)+" млн ₽ ("+year+"/"+(year+1)%100+"). За срок "+Amount41(years*Pay29.Rub(wage,cut29))+" млн ₽.";
        }

        // The journal only appends complete entries or rolls back its tail. A new
        // day, a new deal or a replacement of the tail invalidates this lookup.
        readonly HashSet<string> cooled41=new HashSet<string>(StringComparer.Ordinal);
        int cooledDay41=-1,cooledCount41=-1;
        Decision41 cooledLast41;
        internal bool Cooling41(Player p)
        {
            if(p==null)return false;
            int n=Transactions41.Count;
            var last=n==0?null:Transactions41[n-1];
            if(cooledDay41!=Day || cooledCount41!=n || cooledLast41!=last)
            {
                cooled41.Clear();
                foreach(var x in Transactions41)
                    if(Day-x.Day<28 && (x.Kind=="спортивные права" || x.Kind=="переход" ||
                        x.Kind=="обмен" || x.Kind=="свободный агент" || x.Kind=="отказы"))
                    {
                        cooled41.Add(x.Player);
                        cooled41.Add(x.Other);
                        if(x.Public5?.Extra!=null)foreach(var a in x.Public5.Extra)cooled41.Add(a.Player);
                    }
                cooledDay41=Day;
                cooledCount41=n;
                cooledLast41=last;
            }
            return cooled41.Contains(p.Id);
        }
        internal string SwapIssue41(Player a,Player b,int fee,bool checkPlan=true)
        {
            if(a==null || b==null || a.Team<0 || b.Team<0 || a.Team==b.Team)return "Проверьте составы.";
            if(Nhl82.Is(a.Team) || Nhl82.Is(b.Team))return fee==0?CanSwap82(a,b):"Денежная покупка в НХЛ недоступна.";
            if(Cross73(a.Team,b.Team))return "Нужны два согласованных перехода через рынок лиг.";
            string depth=Protection42(a.Team,new[]{a},new[]{b})??Protection42(b.Team,new[]{b},new[]{a});
            if(depth!=null)return depth;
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
                .OrderByDescending(p=>Estimate9(t,p)+ScoutDeviation(p,t)).Take(12);
            foreach(var p in free)
            {
                int role=CredibleRole42(p,t);
                int offer=Demand41(p,t,2,role,false);
                if((!Managed(t) && !FitsRoster62(t,p)) || offer>MarketWage(p)*1.15 || Issue41(t,p,null,offer,2,automated:true)!=null)continue;
                SubmitFreeAgentOffer(p,t,offer,2,role,0,true);
                if(AgentOffers.Any(o=>o.Club==t))break;
            }
        }

        Decision41 Begin41(string kind,Player p,int buyer,int fee=0,int signing=0,Player other=null,bool automatic=false,bool captureIntent=true)
        {
            int t=buyer>=0 ? buyer : p.Team;
            var before=Limits41(t);
            bool acquire=captureIntent && (kind=="обмен" || kind=="переход" || kind=="свободный агент");
            return new Decision41 {Intent17=acquire?Purpose17(buyer,p,p.Wage,fee):null,
                Plan17=acquire && buyer>=0?Titles17[(int)Office62(buyer).Course]:null,Id=FinanceYear41+"-"+(Transactions41.Count+1),Kind=kind,Day=Day,Buyer=buyer,Seller=p.Team,
                Actor=automatic ? (Managed(t) ? "штаб" : "ИИ") : Managed(t) || p.Team>=0 && Managed(p.Team) ? "менеджер" : "ИИ",
                Public5=StartPublic5(p,other,kind),Player=p.Id,Other=other?.Id,Fee=fee,Signing=ContractPolicy42.Signing(signing),Previous=p.Team<0 ? 0 : p.Wage,OtherWage=other?.Wage ?? 0,
                Before=before.Cap,SellerBefore=p.Team>=0 ? Limits41(p.Team).Cap : 0,CashBefore=Money(t),ForecastBefore=Forecast41(t).Low,
                SellerCashBefore=p.Team>=0 ? Money(p.Team) : 0,PayrollBefore=before.Payroll,FutureBefore=FutureCap41(t,FinanceYear41+1)};
        }
        void Finish41(Decision41 d,Player p,bool hire=false,Player otherHire=null)
        {
            if(Transactions41.Any(x=>x.Id==d.Id))return;
            if(p.Team>=0)p.FreeFrom19=p.ReviewFree19=0;
            if(otherHire!=null && otherHire.Team>=0)otherHire.FreeFrom19=otherHire.ReviewFree19=0;
            int t=d.Buyer>=0 ? d.Buyer : d.Seller;
            d.After=Limits41(t).Cap;d.SellerAfter=d.Seller>=0 ? Limits41(d.Seller).Cap : 0;
            d.CashAfter=Money(t);d.ForecastAfter=Forecast41(t).Low;
            d.SellerCashAfter=d.Seller>=0 ? Money(d.Seller) : 0;
            d.PayrollAfter=AnnualWages(t);d.FutureAfter=FutureCap41(t,FinanceYear41+1);
            d.Wage=p.Team<0 ? 0 : d.Kind=="продление" && p.NextWage41>0 ? p.NextWage41 : p.Wage;
            d.End=p.ContractEnd41+p.NextTerm41;
            ConfirmPublic5(d,p);
            Transactions41.Add(d);
            Deal17(d,p);
            Changed62(d.Seller); Changed62(d.Buyer);
            // Maintain named stock at the confirmed roster change, never while rendering a form.
            if(d.Seller>=0 && Managed(d.Seller) && Accounts[d.Seller].Retail6!=null)RefreshShop6(d.Seller);
            if(d.Buyer>=0 && d.Buyer!=d.Seller && Managed(d.Buyer) && Accounts[d.Buyer].Retail6!=null)RefreshShop6(d.Buyer);
            if(hire)
            {
                HiredMammoth9(p);
                if(otherHire!=null)HiredMammoth9(otherHire);
            }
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
