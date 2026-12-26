using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private snapshot for the club. The public board only publishes the outcome.
    public sealed class Record16
    {
        [XmlAttribute] public long Principal,Past,Current,Next,Fine,Late,Missing,Reserved,LowerFunds,LowerPlan,Carry;
        [XmlAttribute] public int Used,Opens,Days;
        [XmlAttribute] public bool PlanOk,Material,Persistent,Crisis,Sporting;
        public string Evidence;
    }

    public partial class Career
    {
        // Model the two applications independently. CF1 is the source of the
        // operating budget. Terms65.Sponsor prorates each signed contract once.
        long Commitment16(int t,bool lower,List<string> evidence)
        {
            var p=Terms65.All[t];
            int y=SeasonYear+1;
            var deals=Accounts[t].Retail6.Deals;
            long external=lower?Base14.Support(p)-p.Region:
                (Lower7(t)||Suspended16(t)?p.External:External21(t,y,Finance65[t].External));
            var farms=lower?Enumerable.Empty<Terms65>():FieldFor7().Links
                .Where(l=>l.Dependent && l.Parent==t).Select(l=>Terms65.All[Registry7.VSlot(l.Affiliate)]);
            var schedule=p.Plan(y,lower,-1,farms,external,0,Base14.Farm);
            if(!lower){SplitLeague16(schedule);Rights21(schedule,t,y);}
            foreach(var d in deals)Terms65.Sponsor(schedule,t,y,d);
            if(evidence!=null)
                foreach(var g in schedule.Where(x=>x.Source=="owner" || x.Source=="region" || x.Source=="ad")
                    .GroupBy(x=>new{x.Contract,x.From}))
                    evidence.Add(g.Key.From+" · "+Rub16(g.Sum(x=>x.Value))+" ("+DateOf(g.Min(x=>x.Due))+" – "+DateOf(g.Max(x=>x.Due))+")");
            // Staff and operations are included on the expenditure side.
            return schedule.Where(x=>x.Source!="staff" && x.Source!="operations").Sum(x=>x.Value);
        }

        void FinancialReview16(Verdict7 v,Application7 f,ref long lowerPlan)
        {
            int t=v.Team,y=SeasonYear;
            var a=Accounts[t];var b=Finance65[t];
            var x=v.Finance16=new Record16{Principal=FundDebt16(t),Past=FundPastDue16(t),
                Current=FundService16(t,y),Next=FundService16(t,y+1),PlanOk=FundPlanOk16(t),
                Used=FundApprovals16(t,y),Reserved=Reserved14(t),Fine=UnpaidFine16(t)};
            if(x.Used>0)x.Opens=Requests16(t).Where(r=>r.Approved>0 && r.Year>=y-3 && r.Year<=y).Min(r=>r.Year)+4;
            var overdue=b.Bills.Where(q=>q.Remaining<0 && q.Due<Day && (q.Source=="pay" || q.Source=="farm")).ToArray();
            x.Late=f.Overdue+x.Past+x.Fine-overdue.Sum(q=>q.Remaining);
            x.Days=overdue.Select(q=>Day-q.Due).Concat(Parts16(t).Where(q=>q.Due<Day).Select(q=>Day-q.Due))
                .Concat(Fund16.Fines.Where(q=>q.Team==t && q.Paid<q.Assessed).Select(q=>Day-q.Day)).DefaultIfEmpty().Max();
            // The common projection already deducts arrears, unpaid farm bills, accrued
            // wages, fines and all loan maturities through July. Do not subtract them again.
            int horizon=August(y+1)-Day-1;
            var end=Project65(t,Math.Max(1,horizon));
            long liquid=v.Cash-a.Unpaid73-a.Accrued-Charge65(t,a.Accrued)-x.Reserved-x.Current-x.Past-x.Fine;
            x.Carry=Math.Min(liquid,horizon>0?end.Plan.End-end.Plan.Bids:liquid)-f.Overdue;
            var sources=new List<string>();
            v.Funds=x.Carry+Commitment16(t,false,sources);
            x.LowerFunds=x.Carry+Commitment16(t,true,null);
            x.Evidence=string.Join(" · ",sources);
            long balance=horizon>0?end.Plan.Debt:v.Debt;
            long bank=0;
            for(int month=0;month<12 && balance>0;month++)
            {
                long part=Math.Min(balance,Principal7(t));
                bank+=part+Interest14(balance,0);balance-=part;
            }
            long change=bank+x.Next-(Math.Min(v.Debt,12*Principal7(t))+v.Debt*12/100);
            int bps=Terms65.All[t].Bps;
            v.Plan+=change+Math.Max(v.Future,Math.Max(v.Floor,Competition7.K(y+1).Cap*55*Million/100))*(bps-1400)/10000;
            lowerPlan=Math.Max(200*Million,lowerPlan+change+Math.Max(v.Future,70*Million)*(bps-1400)/10000);
            x.LowerPlan=lowerPlan;
            x.Missing=Math.Max(0,v.Plan-v.Funds-v.Receipts);
            long threshold=Math.Max(5000000L,v.Plan/100);
            bool sustained=f.Short16>=0 && Day-f.Short16>=30;
            bool history=b.History.Any(h=>h.Year==y-1 && h.Arrears>=threshold) || b.Bad>=2;
            x.Material=x.Late>=threshold || x.Missing>=threshold ||
                !x.PlanOk && (x.Past>0 || v.Funds+v.Receipts<v.Plan);
            x.Persistent=x.Days>=30 || a.OverdraftDays>=60 || a.RedDays>=90 || history || sustained;
            x.Crisis=x.Material && x.Persistent &&
                (x.Late>=threshold || x.Missing>=threshold && (x.Used>=2 || !x.PlanOk || history ||
                    a.OverdraftDays>=60 || a.RedDays>=90 || v.Funds+v.Receipts<v.Plan*65/100 || v.Funds<v.Floor && v.Cash<=0));
        }

        // Suspend sports income and new commercial accruals. Only a documented
        // owner/region commitment can settle inherited claims, up to their face
        // value. It is not a subsidy for future sporting expenses.
        internal void DormantSchedule16(int t,List<Bill65> bills)
        {
            // A dissolved senior team has neither a new operating plan nor a second
            // subsidy. Prior invoices are carried separately by PlanYear65.
            if(Case20(t)?.Phase==Phase20.Finish || Case20(t)?.Phase==Phase20.Paused)
            {
                bills.Clear();return;
            }
            bills.RemoveAll(x=>x.Value>0 && x.Source!="owner" && x.Source!="region");
            long outstanding=Math.Max(0,Accounts[t].Unpaid73+FundPastDue16(t)+UnpaidFine16(t)+
                Reserved14(t)-Math.Max(0,Money(t)));
            foreach(var b in bills.Where(x=>x.Value>0).OrderBy(x=>x.Due))
            {
                b.Value=Math.Min(outstanding,b.Value);
                outstanding-=b.Value;
            }
            bills.RemoveAll(x=>x.Value==0);
        }

        // A club may ask to move a single already contracted tranche forward.
        // The outstanding gross commitment does not change. No new credit line.
        internal Bill65 Tranche16(int t,out long amount)
        {
            amount=0;
            if(!Active65 || Nhl82.Is(t) || Review7Now==null || Review7Now.Stage>=4 ||
               File7(t).Advance16!=null || Date>new DateTime(SeasonYear+1,4,15))return null;
            long need=Accounts[t].Unpaid73+FundPastDue16(t)+UnpaidFine16(t);
            if(need<=0)return null;
            var bill=Finance65[t].Bills.Where(b=>b.Year==SeasonYear && b.Paid==0 && b.Value>0 &&
                b.Due>Day && b.Accrued<=Day && (b.Source=="owner" || b.Source=="region"))
                .OrderBy(x=>x.Due).ThenByDescending(x=>x.Value).FirstOrDefault();
            if(bill!=null)amount=Math.Min(need,bill.Value);
            return bill;
        }

        internal string TrancheText16(int t)
        {
            var b=Tranche16(t,out long amount);
            return b==null?null:b.From+" · "+Rub16(amount)+" из платежа "+DateOf(b.Due)+
                ". Срок переносится на сегодня для расчёта по долгам. Остаток по договору уменьшится на эту сумму.";
        }

        internal ClubResult232 Accelerate16(ClubActor232 actor,bool apply)=>Decide232(actor,apply,t=>{
            var bill=Tranche16(t,out long amount);
            if(bill==null)return Denied232("Нет доступного транша или срок уже изменён.");
            string note=TrancheText16(t);
            return Plan232(note,()=>{
                var moved=new Bill65{Year=bill.Year,Source=bill.Source,Contract=bill.Contract+"/advance16",Id=bill.Id+"/advance16",
                    From=bill.From,To=bill.To,Currency=bill.Currency,Accrued=bill.Accrued,Due=Day,Value=amount};
                bill.Value-=amount;
                Finance65[t].Bills.Add(moved);
                File7(t).Advance16=DateOf(Day)+" · "+note;
                SettleBill65(t,moved);
                PayWages65(t,false);
                SettleFarms14(t);
                Collect16(t);
                if(Managed(t))MailTo(t,"Бухгалтерия","Поступил досрочный взнос",note,Day);
            });
        });

        internal string LicenseKey16(int t)
        {
            var f=File7(t);
            var b=Active65?Finance65[t]:null;
            return string.Join("/",SeasonYear,Day,Review7Now?.Stage??0,Dynamic7?1:0,b?.Serial??0,
                f.Wants?1:0,f.Support21?1:0,f.Economy?1:0,f.Rented?1:0,f.Rescheduled?1:0,Accounts[t].Unpaid73,FundPastDue16(t),Money(t));
        }

        internal Order LicenseOrder16(string kind)
        {
            var order=Order.Local(this,"license24",kind).Confirmed();
            order.Arg=LicenseKey16(Club);
            return order;
        }

        internal string CaseText16(Verdict7 v)
        {
            var x=v.Finance16;
            if(x==null)return v.Reason+"\r\n"+v.Advice;
            var lines=new List<string>{
                "15 января · оценка     1 марта · заявки и план     15 марта · документы     15 апреля · решение     1 августа · переход",
                "Бюджет "+Rub16(v.Cash)+", зарплатный долг "+Rub16(v.Arrears)+", резерв фармам "+Rub16(x.Reserved)+
                ". Срок просрочки до "+x.Days+" дн. По всем статьям "+Rub16(x.Late)+".",
                "Фонд КХЛ · "+x.Used+"/2 за четыре сезона. "+(x.Used>=2?"Усиленный контроль. Лимит исчерпан. ":x.Used==1?"Контроль возврата. ":"")+
                (x.Opens>0?"Старое одобрение выйдет из окна 01.08."+x.Opens+". ":"")+"План "+(x.PlanOk?"соблюдён или не требуется.":"нарушен."),
                "Тело займа "+Rub16(x.Principal)+", из него просрочено "+Rub16(x.Past)+". По графику до августа "+Rub16(x.Current)+
                ", в следующем сезоне "+Rub16(x.Next)+". Штрафы "+Rub16(x.Fine)+".",
                (v.Entry?.Net!=null?
                    "КХЛ · свои гарантии и бюджет "+Rub16(v.Funds)+", план "+Rub16(v.Plan)+
                    (v.Entry.Approved?". С пакетом план покрыт":". Без пакета не хватает "+Rub16(Math.Max(0,v.Plan-v.Funds))):
                    "КХЛ · покрытие "+Rub16(v.Funds)+" / "+Rub16(v.Plan)+", прогноз билетов "+Rub16(v.Receipts)+
                    ", не хватает "+Rub16(x.Missing))+". Будущие зарплаты "+Rub16(v.Future)+". Банк "+Rub16(v.Debt)+".",
                "Источники на будущий сезон · "+x.Evidence+". До срока они не пополняют бюджет.",
                "ВХЛ · "+(v.CanV?"условия допуска выполнены":"нет допуска")+". Покрытие "+Rub16(x.LowerFunds)+" / "+Rub16(x.LowerPlan)+
                ". При финансовом кризисе сначала назначается оздоровление. Вне соревнований доступен раздел «Состав лиг».",
                v.Decision+" · "+v.Reason+". "+v.Advice};
            if(v.Entry!=null)
            {
                var q=v.Entry;
                string state=q.Approved?"С поддержкой":q.Requested?"Поддержка запрошена":"Поддержка по заявке";
                lines.Insert(0,state+" · рейтинг "+IndexText23(v.Index72)+" из 100 · порог 75 · сезонов "+v.Seasons72+"/3 · спорт 20% · не больше одного повышения за сезон.\r\n"+Details21(q));
            }
            if(Review7Now?.Stage==4 && Active65)
            {
                lines.Insert(0,"Сегодня · тело займа "+Rub16(FundDebt16(v.Team))+", просрочено "+Rub16(FundPastDue16(v.Team))+
                    ", платежи до августа "+Rub16(FundService16(v.Team,SeasonYear))+", зарплатный долг "+Rub16(Accounts[v.Team].Unpaid73)+
                    ". Ниже приведены данные на заседание 15 апреля.");
            }
            var record=Leagues.Files.FirstOrDefault(q=>q.Team==v.Team && q.Year==SeasonYear);
            if(record?.Advance16!=null)lines.Add(record.Advance16);
            if(Case20(v.Team)?.Phase==Phase20.Paused)return Status20(v.Team);
            if(Suspended16(v.Team))lines.Add("Сохранены счета, договоры и права. Для возвращения устраните просрочки, подтвердите бюджет, арену и состав и подайте заявку в ВХЛ до 1 марта.");
            if(!Dynamic7)lines.Add("Приём в КХЛ выключен. Санкции за провал санации действуют. Долг и график его возврата сохраняются.");
            if(Review7Now?.Stage!=4)lines.Add("До 15 апреля погасите просрочки, выполните план и обеспечьте покрытие. Подайте документы к 15 марта.");
            return string.Join("\r\n",lines);
        }
    }
}
