using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public enum Phase20 { Warning, Workout, Demotion, Finish, Paused }

    // One active case per club. Receipts, liabilities and contract costs stay in CF1.
    public sealed class Control20
    {
        [XmlAttribute] public Phase20 Phase;
        [XmlAttribute] public int Since,Year,Failure=-1,Checked=-1,Market=-1,Deadline;
        [XmlAttribute] public bool Strict,NewOwner;
        [XmlAttribute] public string Cause;
    }

    public partial class Career
    {
        internal Control20 Case20(int t)=>Active65 && t>=0 && t<Nhl82.First?Finance65[t]?.Control:null;
        internal bool Limited20(int t)=>Case20(t) is Control20 x && x.Phase!=Phase20.Warning;
        bool Order20(int t)=>Limited20(t) && !Suspended16(t);
        const string Capital20="capital20",LicenceRisk20="невыполнение гарантий КХЛ";
        static long Aid20(ClubEntry e)=>e.Trace65?.Source==Capital20?e.Founder:0;

        void ValidateControl20(int t,Ledger65 book)
        {
            var x=book.Control;
            if(x==null)return;
            if(Nhl82.Is(t) || !Enum.IsDefined(typeof(Phase20),x.Phase) || x.Year>SeasonYear || x.Year<2026 ||
                x.Since<August(x.Year) || x.Since>Day || x.Phase==Phase20.Warning && (x.Deadline<x.Since || x.Deadline>x.Since+30) || x.Checked>Day || x.Market>Day || x.Failure>Day ||
                x.Failure!=-1 && x.Failure<x.Since || (x.Phase==Phase20.Paused)!=Suspended16(t) ||
                x.Phase==Phase20.Demotion && Lower7(t) || x.Phase==Phase20.Finish && !Lower7(t) ||
                x.Phase==Phase20.Paused && (StaffDeals.Any(d=>d.Club==t) ||
                    Players.Concat(Farm).Any(p=>p.Team==t && !p.Retired && !p.JuniorRights && p.Signed)))
                throw new InvalidDataException("Стадия финансового оздоровления · "+book.Club);
        }

        // No VHL payroll subsidy hidden in the cap. KHL's base leaves room above the statutory floor.
        long Basis20(int t)=>Lower7(t)?ReferencePay15(t):ReferencePay15(t)*5/4;
        int BudgetPct20(Control20 x)=>x.Strict?75:x.Year==SeasonYear?85:95;
        int SinglePct20(Control20 x)=>x.Strict?7:x.Year==SeasonYear?10:15;
        long Limit20(int t)=>Basis20(t)*BudgetPct20(Case20(t))/100;
        long Single20(int t)=>Basis20(t)*SinglePct20(Case20(t))/100;
        long Spent20(int t)=>Accounts[t].Journal.Where(e=>e.Day>=Math.Max(August(SeasonYear),Case20(t).Since))
            .Sum(e=>Math.Max(0,-e.Other)+e.Signing*Million41+e.Investment+(e.Detail6?.StockPaid??0)+(e.Detail6?.Campaign==true?e.Costs:0)+
                  (e.Trace65?.Source=="staff"?0:e.StaffCost));
        int CoverLimit20(int t)=>Case20(t)?.NewOwner==true?(int)(Single20(t)/Million41):Lower7(t)?5:6;
        long Overage20(int t)=>Math.Max(0,AnnualWages(t)-Limit20(t));
        Player[] Ready20(int t)=>OnDate18(t,Roster18(t).Where(p=>!p.Relief && !p.JuniorRights),Day+7);
        bool Vacancy20(int t,Player p,int wage,int term,int cut29=0)
        {
            if(!Order20(t) || p==null || wage<1 || wage>CoverLimit20(t) || p.Retired || p.Relief ||
                (p.Team<0?term!=1:p.Team!=t || !p.JuniorRights) || Accounts[t].Unpaid73>0 ||
                Available14(t)<Pay29.Rub(wage,cut29)/12+(p.Team==t?TutorPay9(p,wage,term):0))return false;
            if(Case20(t).NewOwner && AnnualWages(t)+Spent20(t)+Pay29.Rub(wage,cut29)>Limit20(t))return false;
            return Ready20(t).Count(q=>q.Position==p.Position)<MinimumSide15(p.Position);
        }

        // Also called on settlement, after any earlier registrations on the same day.
        string Room20(int t,long payroll,long operation,long fee,string except=null)
        {
            if(!Active65 || t<0 || Nhl82.Is(t))return null;
            var x=Case20(t);
            if(x?.Phase==Phase20.Paused)return "Банкротство · в сезоне паузы договоры закрыты.";
            if(!Limited20(t))return null;
            if(x.NewOwner && fee>0 && payroll<=AnnualWages(t) && Shortage15(Ready20(t))!="")
                return "Новый владелец · сначала укомплектуйте минимальный состав.";
            if(operation>Single20(t))return OverLimit(t,"Санация · лимит одной сделки",Single20(t),operation);
            long current=AnnualWages(t);
            if(payroll<current && fee<=0)return null;
            long pending=AgentOffers.Where(o=>o.Club==t && o.PlayerId!=except).Sum(o=>o.Rub29+o.Signing*Million41);
            long total=payroll+pending+Spent20(t)+fee;
            if(total>Limit20(t))
                return OverLimit(t,"Санация · лимит на сезон "+SeasonName(SeasonYear),Limit20(t),total)+
                    " Учтены оклады, открытые заявки и разовые расходы.";
            return null;
        }

        string Renewal20(Player p,int wage,int cut29=0)
        {
            int t=p.Team;
            if(!Limited20(t))return null;
            int year=p.ContractEnd41;
            long amount=Pay29.Rub(wage,cut29);
            long next=OtherPayroll[t]*Million41+amount+ContractsOf41(t).Where(q=>q!=p && q.ContractEnd41+q.NextTerm41>year)
                .Sum(q=>WageRub29(q,year));
            if(Suspended16(t))return "Санация · регистрация договоров приостановлена.";
            if(amount>Single20(t))return OverLimit(t,"Санация · лимит одной сделки",Single20(t),amount);
            if(next>Limit20(t))return OverLimit(t,"Санация · лимит на сезон "+SeasonName(year),Limit20(t),next);
            if(Overage20(t)>0 && amount>=Pay29.Rub(p.Wage,p.Cut29))
                return "Санация · ведомость выше лимита на "+SigningMoney(t,Overage20(t))+
                    ". Предложите меньше текущего оклада "+SigningMoney(t,Pay29.Rub(p.Wage,p.Cut29))+".";
            return null;
        }

        internal string Label20(int t)
        {
            var c=Case20(t);
            if(c==null)return "";
            switch(c.Phase)
            {
                case Phase20.Warning:return "Предупреждение";
                case Phase20.Paused:return "Пауза";
                case Phase20.Demotion:return "Перевод в ВХЛ";
                case Phase20.Finish:return "До конца сезона";
                default:return c.Strict?"Жёсткий контроль":c.NewOwner?"Новый владелец":"Санация";
            }
        }

        internal string Status20(int t)
        {
            var x=Case20(t);
            if(x==null)return "";
            if(x.Phase==Phase20.Paused)return "Банкротство · сезон без матчей и найма. Новый владелец и возвращение в ВХЛ 1 августа "+(x.Year+1)+".";
            if(x.Phase==Phase20.Warning)return "Предупреждение · "+x.Cause+". Повторная проверка "+DateOf(x.Deadline)+".";
            string state=x.Phase==Phase20.Demotion?"Переход в ВХЛ и усиленный контроль с 1 августа":
                x.Phase==Phase20.Finish?"Доиграть сезон. С 1 августа банкротство, расчёт по договорам и год паузы":
                x.Strict?"Усиленная санация в ВХЛ":x.NewOwner?"Новый владелец · восстановление":"Санация";
            long excess=Overage20(t);
            string reason=x.Failure<0?"Основание ввода контроля · ":"Нарушение · ";
            return state+". "+reason+x.Cause+". За сезон "+BudgetPct20(x)+"% ("+Rub16(Limit20(t))+
                "), на сделку "+SinglePct20(x)+"% ("+Rub16(Single20(t))+"). Ведомость и покупки "+Rub16(AnnualWages(t)+Spent20(t))+
                ". "+(excess>0?"Сократите оклады на "+Rub16(excess)+" через продажу или обмен. ":"")+
                "Минимум для заявки — 2 вратаря, 5 защитников, 10 нападающих."+
                (x.Phase==Phase20.Workout && x.Failure>=0?" Устраните нарушение до "+DateOf(x.Failure+90)+".":"");
        }

        void Notify20(int t,string title)
        {
            Changed62(t,true);
            Log("Совет лиги · "+Hockey.Clubs[t]+" · "+title+".");
            if(Managed(t))MailTo(t,"Совет лиги",title,Case20(t)==null?"Клуб выполнил требования. Ограничения сняты.":Status20(t),Day);
        }

        // A single, explicitly external contribution. No withdrawal from another
        // manager, no fictitious transfer fee, no erasure of a ledger liability.
        void Capitalise20(int t,long reserve,string purpose)
        {
            var a=Accounts[t];var b=Finance65[t];
            b.Request14=null;
            long cash=Money(t);
            long overdue=Math.Max(0,File7(t).Overdue);
            long claims=overdue+a.Unpaid73+a.Accrued+Charge65(t,a.Accrued)+Reserved14(t)+a.Debt+FundDebt16(t)+UnpaidFine16(t);
            long amount=Math.Max(0,claims+reserve-cash);
            if(amount>0)Post(t,new ClubEntry{Day=Day,Founder=amount,Description=purpose,
                Trace65=new Bill65{Contract=Capital20+"/"+t+"/"+Day+"/"+b.Serial,Source=Capital20,
                    From="Гарант клуба",To=b.Club,Accrued=Day,Due=Day}});
            PayWages65(t,false);
            if(overdue>0)
            {
                Post(t,new ClubEntry{Day=Day,Settlement=overdue,Description="Оздоровление · погашение подтверждённой просрочки"});
                File7(t).Overdue=0;
            }
            SettleFarms14(t);
            if(a.Debt>0)
            {
                Post(t,new ClubEntry{Day=Day,DebtFlow=-a.Debt,Description="Оздоровление · погашение кредита"});
                a.Debt=0;a.DebtMonths=0;
            }
            Return16(t,FundDebt16(t),true);
            Collect16(t);
            Changed62(t,true);
        }

        void Begin20(int t,string cause,bool strict=false,bool owner=false)
        {
            Finance65[t].Control=new Control20{Phase=Phase20.Workout,Since=Day,Year=SeasonYear,
                Cause=cause,Strict=strict,NewOwner=owner};
            Capitalise20(t,owner?90*Million41:Basis20(t)/3,owner?"Капитал нового владельца":"Взнос гаранта · "+cause);
            Notify20(t,owner?"Новый владелец · возвращение в ВХЛ":strict?"Усиленная санация в ВХЛ":"Начата санация");
        }

        string Risk20(int t,Control20 x)
        {
            var a=Accounts[t];
            long basis=Basis20(t);
            if(x!=null && !Lower7(t) && Date.Month<=4 &&
                Review7Now!=null && Evaluate7(t).Finance16?.Crisis==true)return LicenceRisk20;
            if(a.Unpaid73>=5*Million41 || FundPastDue16(t)>0 || UnpaidFine16(t)>0 ||
                Finance65[t].Bills.Any(q=>q.Source=="farm" && q.Remaining<0 && q.Due+30<=Day))return "просроченные платежи";
            if(Money(t)<-basis/10 && (a.OverdraftDays>=30 || a.Unpaid73>0))return "дефицит бюджета";
            if(x?.Phase==Phase20.Workout && AnnualWages(t)>Limit20(t) && (Money(t)<basis/6 ||
                x.Strict || AnnualWages(t)>basis && Headroom18(Forecast41(t))<0))return "непосильная ведомость";
            if(Date.Month!=6 && Date.Month!=7 && Shortage15(Ready20(t))!="")return "не хватает игроков";
            return null;
        }

        void Warning20(int t,string cause)
        {
            // Allow ordinary August tranches to arrive. Urgent shortages get a faster hearing.
            bool urgent=Shortage15(Ready20(t))!="" || cause==LicenceRisk20;
            int oldest=Finance65[t].Bills.Where(q=>q.Remaining<0 && (q.Source=="pay" || q.Source=="farm") && q.Due<=Day)
                .Select(q=>Day-q.Due).DefaultIfEmpty().Max();
            int grace=urgent?7:Math.Max(7,30-oldest);
            Finance65[t].Control=new Control20{Since=Day,Year=SeasonYear,Cause=cause,Checked=Day,Deadline=Day+grace};
            Notify20(t,"Предупреждение · "+cause);
        }

        void ControlDay20()
        {
            if(!Active65)return;
            foreach(int t in Khl7().Concat(Vhl7()))
            {
                var x=Case20(t);
                if(x==null && Day%7!=t%7 && Accounts[t].Unpaid73<5*Million41)continue;
                if(x?.Checked==Day)continue;
                if(x==null)
                {
                    var problem=Risk20(t,null);
                    if(problem!=null)Warning20(t,problem);
                    continue;
                }
                x.Checked=Day;
                if(x.Phase==Phase20.Warning && Day<x.Deadline)continue;
                if(x.Phase==Phase20.Warning || x.Phase==Phase20.Workout &&
                    ((Day-x.Since)%7==0 || x.Failure>=0 && Day>=x.Failure+90))
                {
                    var cause=Risk20(t,x);
                    if(cause==null)
                    {
                        x.Failure=-1;
                        if(x.Phase==Phase20.Warning || (Day-x.Since>=365 && Overage20(t)==0) || Day-x.Since>=730)
                        {
                            Finance65[t].Control=null;
                            Notify20(t,"Контроль снят");
                            continue;
                        }
                    }
                    else if(x.Phase==Phase20.Warning)
                    {
                        Begin20(t,cause);
                        x=Case20(t);x.Checked=Day;
                    }
                    else
                    {
                        x.Cause=cause;
                        if(x.Failure<0)x.Failure=Day;
                        if(Day-x.Failure>=90)
                        {
                            x.Phase=Lower7(t)?Phase20.Finish:Phase20.Demotion;
                            Notify20(t,Lower7(t)?"Банкротство по окончании сезона":"Переход в ВХЛ после сезона");
                        }
                    }
                }
                if(!Order20(t) || !RegistrationWindow42(t,Date))continue;
                if((Day-x.Since)%2==0 && (Day-x.Since<=30 || (Day-x.Since)%6==0))Cover20(t);
                if((x.Market<0 || Day-x.Market>=14) && Overage20(t)>0 && WindowG41(Date))
                {
                    x.Market=Day;
                    Sell20(t);
                }
            }
        }

        void Cover20(int t)
        {
            var pool=Ready20(t);
            if(Shortage15(pool)=="")return;
            FillReserve15(t,DomesticPool15(t),true);
            if(!RegistrationWindow42(t,Date.AddDays(2)))return;
            pool=Ready20(t);
            foreach(string role in FarmRoles)
            {
                int need=MinimumSide15(role)-pool.Count(p=>p.Position==role);
                if(need<=0 || LoanCover15(t,role))continue;
                var bids=AgentOffers.Where(o=>o.Club==t).Select(o=>o.PlayerId).ToArray();
                need-=Players.Count(p=>p.Position==role && bids.Contains(p.Id));
                if(need<=0)continue;
                bool rebuild=Case20(t).NewOwner;
                var free=Players.Where(p=>p.Team<0 && p.Position==role && !p.JuniorRights && !p.InSystem &&
                    Available15(p) && !p.Relief && (!Lower7(t) || Domestic82(t,p)) && !Cooling41(p) && !Reserved85(p.Id) && CanRegister(t,p) &&
                    !AgentOffers.Any(o=>o.PlayerId==p.Id))
                    .OrderBy(p=>Lower7(t)?MarketWage(p):p.Wage).ThenByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(40);
                if(rebuild)free=free.OrderBy(p=>AgentFloor29(p,t,Quote(p,t,false,1,0,2).Accept,0));
                int missing=rebuild?FarmRoles.Sum(pos=>Math.Max(0,MinimumSide15(pos)-pool.Count(p=>p.Position==pos))):0;
                foreach(var p in free)
                {
                    int ask=Quote(p,t,false,1,0,2).Accept;
                    if(ask<1 || ask>CoverLimit20(t))continue;
                    int cut=EntryCut29(p,t,ask,0);
                    if(rebuild)
                    {
                        var active=AgentOffers.Where(o=>o.Club==t).ToArray();
                        int reserve=6*Math.Max(0,missing-active.Length-1);
                        if(AnnualWages(t)+Spent20(t)+Pay29.Rub(ask+reserve,cut)+active.Sum(o=>o.Rub29)>Limit20(t))continue;
                    }
                    SubmitFreeAgentOffer(p,t,ask,1,0,automatic:true,cut29:cut);
                    if(AgentOffers.Any(o=>o.Club==t && o.PlayerId==p.Id) && --need==0)break;
                }
                if(need>0 && rebuild && !Managed(t) && Day-Case20(t).Since>=4)
                    FindReplacement20(t,role);
            }
        }

        // Reopening clubs may have exhausted the affordable free-agent pool.
        // Buy a surplus contract on its actual terms through next-day registration.
        void FindReplacement20(int t,string role)
        {
            if(LeagueBids24.Any(b=>b.Buyer==t && b.Take.Any(l=>l.Resolve(this)?.Position==role)))return;
            var options=Players.Where(p=>p.Team>=0 && p.Team!=t && p.Position==role && p.Wage>0 &&
                p.Wage*Million41<Single20(t) && p.ContractEnd41>FinanceYear41 && p.NextTerm41==0 &&
                Lower7(p.Team) && !Limited20(p.Team) && Open18(p) && CanRegister(t,p))
                .OrderBy(p=>p.Wage).ThenBy(p=>Estimate9(p.Team,p)).ThenBy(p=>p.Id,StringComparer.Ordinal);
            foreach(var p in options.Where(p=>!Thin73(p.Team,p,null)).Take(24))
            {
                var b=ValueBid42(Draft73(p,t));
                if((p.Wage+b.Fee)*Million41>Single20(t))continue;
                b.Approved=true;b.Registration18=b.Until=Day+1;
                if(Queue18(b))break;
            }
        }

        bool RecoveryBid20(LeagueBid24 b)
        {
            if(!Active65 || b.Take.Length!=1 || b.Give.Length>1)return false;
            var p=b.Take[0].Resolve(this);
            if(p==null || p.Team!=b.Seller)return false;
            if(Order20(b.Seller) && Overage20(b.Seller)>0 && p.Wage>b.Give.Sum(l=>l.Wage))return true;
            return Case20(b.Buyer)?.NewOwner==true && Lower7(b.Buyer) && b.Give.Length==0 &&
                Ready20(b.Buyer).Count(q=>q.Position==p.Position)<MinimumSide15(p.Position);
        }

        void Sell20(int t)
        {
            var players=Players.Where(p=>p.Team==t && !p.Relief && !p.JuniorRights && !p.Retired && p.Wage>3)
                .OrderByDescending(p=>p.Wage).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(3).ToArray();
            if(Managed(t))
            {
                if(players.Length>0 && (Day-Case20(t).Since)%28<14)MailTo(t,"Правление","Поручение · сократить ведомость",Status20(t)+" Кандидаты на продажу или обмен · "+
                    string.Join(", ",players.Select(p=>p.Name))+". Выберите предложение на рынке.",Day);
                return;
            }
            foreach(var p in players.Where(Open18))
            {
                p.ListedBy42=t;p.ListedUntil42=Day+28;
                board62=null;Changed62(t);
                if(LeagueBids24.Any(b=>b.All.Any(l=>l.Id==p.Id)))continue;
                var buyers=Khl7().Concat(Vhl7()).Where(i=>i!=t && !Managed(i) && !Limited20(i) &&
                    Accounts[i].Unpaid73==0 && Available14(i)>0).OrderByDescending(i=>MarketRating36(i,p)).ThenBy(i=>i);
                foreach(int buyer in buyers.Take(12))
                {
                    var own=Roster18(buyer).Where(q=>!q.Relief && !q.JuniorRights).ToArray();
                    var line=own.Where(q=>q.Position==p.Position).OrderBy(q=>Estimate9(buyer,q)).ToArray();
                    bool shortLine=line.Length<RoleSlots(p.Position);
                    if(!shortLine && Estimate9(buyer,line[0])>=MarketRating36(buyer,p))continue;
                    if(shortLine && !Thin73(t,p,null) && Queue18(Draft18(buyer,new[]{p},Array.Empty<Player>(),false)))return;
                    foreach(var q in line.Where(q=>Open18(q) && q.Wage<p.Wage).Take(2))
                    {
                        var bid=Draft18(buyer,new[]{p},new[]{q},false);
                        if(bid.Give[0].Wage<p.Wage && Queue18(bid))return;
                    }
                }
            }
        }
    }
}
