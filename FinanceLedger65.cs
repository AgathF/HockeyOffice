using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class Year65
    {
        [XmlAttribute] public int Year,Trust;
        [XmlAttribute] public long Net,Limit,Drawn,Arrears;
        [XmlAttribute] public string Review;
    }

    public sealed class Ledger65
    {
        [XmlAttribute] public int Version=1,Year,Bad,Serial,Key,Loans;
        [XmlAttribute] public string Club,Decision;
        [XmlAttribute] public long Opening,Advance,External,Limit,Drawn,TaxRemainder;
        [XmlAttribute] public bool Bought;
        public FarmRequest14 Request14;
        public Control20 Control;
        [XmlAttribute] public int LastAsk14=-1;
        [XmlAttribute] public bool DelegateFarm14;
        public List<Bill65> Bills=new List<Bill65>();
        public List<Year65> History=new List<Year65>();
        internal long Used(int year)=>History.Where(h=>h.Year==year).Sum(h=>h.Drawn);
        internal long Left(int trust)=>Terms65.Line(Limit,Used(Year-1),Used(Year-2),Drawn,Bad,trust,Bought);
        internal long Income=>Bills.Where(x=>x.Year==Year && x.Value>0 && x.Source!="ad" && x.Source!="farmAid").Sum(x=>x.Value);
        internal long Affiliate=>-Bills.Where(x=>x.Source=="farm" && x.Year==Year && x.Value<0).Sum(x=>x.Value);
    }

    public partial class Career
    {
        // Absent in RC10 slots. Only new three-league careers receive the opening reserve.
        public Ledger65[] Finance65;
        public bool ShouldSerializeFinance65()=>Finance65!=null;
        internal bool Active65=>Finance65!=null;
        internal bool Starting65;

        void StartFinance65()
        {
            if(!Starting65 || !HasNhl82 || Day!=0 || Active65)return;
            Starting65=false;
            var books=new Ledger65[84];
            foreach(int t in Offices7)
            {
                var a=Accounts[t];
                var p=Terms65.All[t];
                Reconcile(t);
                books[t]=new Ledger65{Version=2,Club=p.Id,Key=p.Key,Opening=p.Reserve,External=p.External,Limit=p.Limit,
                    Decision="Первый сезон · план утверждён"};
                // Replace the opening balance. Keep any genuine pre-opening expenses intact.
                long balance=p.Reserve+a.Journal.Sum(e=>e.Net);
                a.OpeningMillions=(int)(p.Reserve/Million41);
                a.LastCash=Cash[t]=(int)Math.Floor(balance/(decimal)Million41);
                a.Remainder=balance-Cash[t]*Million41;
                // RC10 marks freshly expanded offices as Started. They have no inherited arena advert.
                a.Retail6.LegacyArenaUntil=-1;
                a.Trust=80;
                a.Ticket=p.Ticket;
                a.ReferencePrice=p.Ticket;
            }
            Finance65=books;
            InitFund16();
            foreach(int t in Offices7)
            {
                foreach(var e in Accounts[t].Journal)Stamp65(t,e);
                PlanYear65(t);
            }
        }

        void PlanYear65(int t)
        {
            var p=Terms65.All[t];
            var b=Finance65[t];
            if(b.Year==SeasonYear)return;
            if(b.Year>0)
            {
                if(!b.History.Any(x=>x.Year==b.Year))CloseYear65(t);
                b.Advance=0;
                b.Bills.RemoveAll(x=>x.Year<SeasonYear && x.Remaining==0);
            }
            b.Year=SeasonYear;b.Version=2;b.Request14=null;b.LastAsk14=-1;
            b.Drawn=0;b.Bought=false;
            var schedule=Schedule14(t,b.Year,b.External,b.Advance);
            if(Lower7(t))b.External=schedule.Where(x=>x.Source=="owner").Sum(x=>x.Value)+b.Advance;
            b.Bills.AddRange(schedule);
            if(!Suspended16(t))foreach(var d in Accounts[t].Retail6.Deals)Terms65.Sponsor(b.Bills,t,b.Year,d);
        }

        void NewYear65()
        {
            if(!Active65)return;
            foreach(int t in Offices7)PlanYear65(t);
            foreach(int t in Khl7().Where(i=>!Managed(i) && Requests16(i).Any(r=>r.Active)))
                if(!Economy16(t))Economy16(Computer232(t),true);
        }

        void CloseYear65(int t)
        {
            var a=Accounts[t];var b=Finance65[t];var p=Terms65.All[t];
            int start=August(b.Year),end=August(b.Year+1);
            // Before emergency support. Remove borrowing, include principal repayments and due wages.
            long net=a.Journal.Where(e=>e.Day>=start && e.Day<end)
                .Sum(e=>e.Net-e.Rescue73-RecoveryIncome15(e)-Aid20(e)-Grant21(e)+e.Salary-e.Due73-Math.Max(0,e.DebtFlow)-Math.Max(0,e.FundFlow16));
            long unit=(long)ClubMoney86.Scale(t);
            bool bad=net < -p.Tolerance || a.Unpaid73>unit;
            b.Bad=bad?b.Bad+1:0;
            a.Trust=Math.Max(0,Math.Min(100,a.Trust+(bad?-13:3)));
            bool review=b.Bad>=3||a.Trust<25;
            bool freeze=b.Bad>=2||a.Unpaid73>1000*unit;
            bool reduce=bad||b.Drawn>0;
            b.Decision=review?"Совет рассмотрит должность менеджера":freeze?"Рост заморожен":
                reduce?"План сокращён":"Штатный план";
            long change=review||freeze?0:reduce?-50000:
                (long)(p.Growth*Math.Max(0m,Math.Min(1m,net*8m/p.Reference)));
            // Fixed commitments to affiliates and regions cannot be raised to fill losses.
            if(Lower7(t,b.Year))
            {
                b.External=p.External;
                if(!review && !freeze)b.Decision="Базовый взнос ВХЛ стабилен. "+(reduce?"Линия помощи сокращена":"Линия пересмотрена");
            }
            else b.External=External21(t,b.Year+1,b.External+b.External*change/1000000);
            b.History.Add(new Year65{Year=b.Year,Net=net,Limit=b.Limit,Drawn=b.Drawn,Arrears=a.Unpaid73,
                Review=b.Decision,Trust=a.Trust});
            b.Limit=Math.Max(0,b.Limit+b.Limit*change/1000000);
            a.Review=SeasonName(b.Year)+" · до помощи "+ClubMoney86.Amount(t,net)+" · просрочка "+
                ClubMoney86.Amount(t,a.Unpaid73)+" · помощь "+ClubMoney86.Amount(t,b.Drawn)+
                " · доверие "+a.Trust+"/100. "+b.Decision+".";
            if(Managed(t))MailTo(t,"Правление","Итоги года и решение совета",a.Review,Day);
        }

        internal long Charge65(int t,long due)=>Active65?
            (due*Terms65.All[t].Bps+Finance65[t].TaxRemainder)/10000:due*14/100;

        // A posting gets a unique cash ID. The contract ID joins both legs of a transfer and partial payments.
        void Stamp65(int t,ClubEntry e)
        {
            var b=Finance65[t];string club=b.Club;
            if(e.Trace65==null)
            {
                bool receipt=e.Net>=0;
                string other=e.Capacity>0?"Матч":e.Passes>0?"Болельщики":e.DebtFlow!=0?"Банк":
                    e.Rescue73>0?"Учредитель":e.Insurance>0?"Взносы":e.Merch>0?"Магазин":e.Description;
                e.Trace65=new Bill65{Contract=club+"/"+e.Day+"/"+(b.Serial+1),Source=e.Description,
                    From=receipt?other:club,To=receipt?club:other,Accrued=e.Day,Due=e.Day};
            }
            var trace=e.Trace65;
            trace.Id=club+"/cash/"+(++b.Serial);trace.Year=SeasonYear;trace.Currency=Terms65.All[t].Currency;
            trace.Value=trace.Paid=e.Net;trace.LastPayment=e.Day;
            if(e.Other<0 && e.Description!="Сделки, штаб и скауты")b.Bought=true;
        }

        static Bill65 TraceBill65(Bill65 bill)=>new Bill65{Source=bill.Source,Contract=bill.Contract,
            From=bill.From,To=bill.To,Accrued=bill.Accrued,Due=bill.Due,Peer=bill.Peer};

        void SettleBill65(int t,Bill65 bill,long? part=null)
        {
            long x=part??bill.Remaining;
            if(x==0)return;
            var e=new ClubEntry{Day=Day,Description=bill.Title,Trace65=TraceBill65(bill)};
            if(bill.Source=="league" && x==bill.Remaining)e.Trace65.Held16=bill.Held16;
            switch(bill.Source)
            {
                case "owner":e.Founder=x;break;
                case "region":e.Region=x;break;
                case "farmAid":if(x>0)e.Rescue73=x;goto case "farm";
                case "farm":if(x>0)e.Founder=x;else e.Operations=-x;break;
                case "staff":e.StaffCost=-x;break;
                case "operations":e.Operations=-x;break;
                case "ad":e.Partners=x;break;
                case "league":case "national":case "local":case "other":e.League=x;break;
                default:throw new InvalidDataException(bill.Source);
            }
            Post(t,e);
            bill.Paid+=x;bill.LastPayment=Day;
            if(bill.Source=="league" && bill.Held16>0 && bill.Remaining==0)CreditLeague16(t,bill,e);
        }

        void Signed65(int t,Sponsor6 d)
        {
            var bills=Finance65[t].Bills;
            int first=bills.Count;
            Terms65.Sponsor(bills,t,SeasonYear,d);
            for(int i=first;i<bills.Count;i++)
                if(bills[i].Due==Day)SettleBill65(t,bills[i]);
        }

        void UpgradeSchedule14(int t)
        {
            var b=Finance65[t];
            if(b.Version==1)
            {
                // Preserve paid dates and amounts. Retire only unsigned future legs of a severed link.
                foreach(var old in b.Bills.Where(x=>x.Source=="farm" && x.Due>Day && x.Remaining>0 && Parent14(t)!=x.Peer).ToArray())
                    EndFunding14(t,old.Peer);
                b.Version=2;
            }
        }

        void Payments65(int t)
        {
            UpgradeSchedule14(t);
            var b=Finance65[t];
            foreach(var bill in b.Bills.Where(x=>x.Source!="pay" && x.Source!="farm" && x.Due<=Day && x.Remaining!=0 &&
                (x.Source!="league" || Member16(t)))
                .OrderBy(x=>x.Due).ThenByDescending(x=>x.Value>0))
                SettleBill65(t,bill);
            if(Accounts[t].Unpaid73>0)PayWages65(t,false);
            if(!Nhl82.Is(t))SettleFarms14(t);
        }

        // Daily player accrual stays with LimitsG41 / NhlFinance82. At maturity create one FIFO obligation.
        internal void Mature65(int t)
        {
            var a=Accounts[t];var b=Finance65[t];
            long due=a.Accrued;
            if(due==0)return;
            string id=b.Club+"/pay/"+Day;
            if(b.Bills.Any(x=>x.Id==id))throw new InvalidDataException("Повтор ведомости "+id);
            int start=Math.Max(0,(new DateTime(Date.Year,Date.Month,1)-Fixture.Start).Days);
            var bill=new Bill65{Id=id,Contract=id,Source="pay",Year=SeasonYear,From=b.Club,To="Игроки",
                Accrued=start,Due=Day,Value=-due,Currency=Terms65.All[t].Currency};
            b.Bills.Add(bill);
            long charge=Charge65(t,due);
            b.TaxRemainder=(b.TaxRemainder+due*Terms65.All[t].Bps)%10000;
            Post(t,new ClubEntry{Day=Day,Insurance=charge,Due73=due,Description="Ведомость к сроку и взносы",
                Trace65=new Bill65{Contract=id,Source="charge",From=b.Club,To="Фонды",Accrued=start,Due=Day}});
            a.Unpaid73+=due;a.Accrued=0;
            if(Leagues!=null)File7(t).WageArrears=a.Unpaid73;
        }

        internal void PayWages65(int t,bool current,long earmarked=0,string fund=null)
        {
            var a=Accounts[t];
            if(current)Mature65(t);
            long available=fund!=null?earmarked:Math.Max(earmarked,Money(t));
            if(a.Unpaid73>0 && available>0)
            foreach(var x in Finance65[t].Bills.Where(b=>b.Source=="pay" && b.Remaining<0 && b.Due<=Day).OrderBy(b=>b.Due))
            {
                long paid=Math.Min(-x.Remaining,available);
                var trace=TraceBill65(x);trace.WageFund16=fund;
                Post(t,new ClubEntry{Day=Day,Salary=paid,Description=x.Due<Day?"Погашение задолженности игрокам":"Зарплата игроков",
                    Trace65=trace});
                x.Paid-=paid;x.LastPayment=Day;
                available-=paid;a.Paid73+=paid;a.Unpaid73-=paid;
                if(available==0)break;
            }
            if(Leagues!=null)File7(t).WageArrears=a.Unpaid73;
            if(current && a.Unpaid73>0 && Managed(t))MailTo(t,"Бухгалтерия","Задержка зарплаты",
                PayInfo73(t)+". Бюджет → Помощь. "+HelpText65(t),Day);
        }

        internal long Draw65(int t)
        {
            long need=Need14(t);
            var b=Finance65[t];
            if(need>0 && PayingParent14(t)>=0 && (b.Request14!=null || b.LastAsk14>=LatestWage14(t)))return 0;
            return need;
        }

        internal string HelpText65(int t)
        {
            var a=Accounts[t];var b=Finance65[t];
            bool farm=PayingParent14(t)>=0;
            string state=b.Request14!=null?"Запрос у головного клуба · "+ClubMoney86.Amount(t,b.Request14.Amount)+".":
                farm && a.Unpaid73>0 && b.LastAsk14>=LatestWage14(t)?"Запрос по этой ведомости уже рассмотрен.":b.Bought?"В этом году была добровольная покупка.":b.Bad>=2?"Два убыточных года подряд.":
                a.Trust<40?"Доверие ниже 40.":b.Left(a.Trust)==0?"Лимит исчерпан.":
                Draw65(t)==0?"Нет непокрытого долга игрокам.":(farm?"Можно запросить у родителя до ":"Совет одобрит ")+ClubMoney86.Amount(t,Draw65(t))+".";
            return state+" Выдано "+ClubMoney86.Amount(t,b.Drawn)+" из годового лимита "+ClubMoney86.Amount(t,b.Limit)+
                ". За два предыдущих года "+ClubMoney86.Amount(t,b.Used(b.Year-1)+b.Used(b.Year-2))+
                ". Доверие "+a.Trust+"/100. "+(b.Drawn==0?"Первая выдача снизит доверие на 14. ":"")+
                "Деньги идут игрокам. Помощь ограничит рост следующего плана. "+b.Decision+".";
        }

        ClubPlan232 Relief65(int t)
        {
            var b=Finance65[t];var a=Accounts[t];long value=Draw65(t);
            if(value<=0)return Denied232(HelpText65(t));
            int parent=PayingParent14(t);
            if(parent>=0)return AskFarm14(t,parent,value);
            long paid=Math.Min(a.Unpaid73,Math.Max(value,Money(t)+value));
            return Plan232(HelpText65(t),()=>{
                if(b.Drawn==0)a.Trust=Math.Max(0,a.Trust-14);
                b.Drawn+=value;a.RescueYear73=SeasonYear;
                Post(t,new ClubEntry{Day=Day,Rescue73=value,Founder=value,Description="Целевая помощь учредителя"});
                PayWages65(t,false,value);
                if(Managed(t))MailTo(t,"Правление","Одобрена выплата игрокам "+ClubMoney86.Amount(t,value),HelpText65(t),Day);
            },value-paid,cost:paid);
        }

        internal void Validate65()
        {
            if(!Active65)return;
            if(Finance65.Length!=84 || !HasNhl82 || !World73)throw new InvalidDataException("Мир ClubFinance v1");
            foreach(int t in Offices7)
            {
                var b=Finance65[t];var p=Terms65.All[t];var a=Accounts[t];
                if(b==null || (b.Version!=1 && b.Version!=2) || b.Club!=p.Id || b.Key!=p.Key || b.Year!=SeasonYear ||
                   (b.Request14!=null && (b.Request14.Parent!=PayingParent14(t) || b.Request14.Parent<0 ||
                    b.Request14.Amount<=0 || b.Request14.Day>Day || b.Request14.Due!=b.LastAsk14 ||
                    b.Request14.Due>b.Request14.Day || b.Request14.Amount>b.Limit-b.Drawn)) ||
                   b.Opening!=p.Reserve || b.Limit<0 || b.Drawn<0 || b.Drawn>b.Limit || b.Loans<0 || b.Loans>1 ||
                   b.History.Select(x=>x.Year).Distinct().Count()!=b.History.Count ||
                   b.History.Any(x=>x.Year>=b.Year || x.Drawn<0 || x.Drawn>x.Limit) ||
                   b.Bills.Any(x=>Math.Abs(x.Paid)>Math.Abs(x.Value) || x.Paid!=0 && Math.Sign(x.Value)!=Math.Sign(x.Paid)) ||
                   b.Bills.Select(x=>x.Id).Distinct().Count()!=b.Bills.Count ||
                   a.Unpaid73!=-b.Bills.Where(x=>x.Source=="pay").Sum(x=>x.Remaining) ||
                   a.Paid73+a.Accrued+a.Unpaid73!=a.Accrued73 ||
                   a.Journal.Where(x=>x.Day>=August(b.Year)).Sum(x=>x.Rescue73)!=b.Drawn ||
                   a.Journal.Any(x=>x.Trace65==null || x.Trace65.Paid!=x.Net || x.Trace65.Currency!=p.Currency) || a.Journal.Select(x=>x.Trace65.Id).Distinct().Count()!=a.Journal.Count ||
                   a.Journal.Sum(e=>e.Net)+b.Opening!=a.LastCash*Million41+a.Remainder)
                    throw new InvalidDataException("Расхождение в финансовом журнале "+p.Id);
                ValidateControl20(t,b);
                // A missing payment flag must never cause a second receipt after reload.
                var entries=a.Journal.Where(e=>e.Trace65.Source!="charge" &&
                    (e.Day>=August(b.Year) || e.Trace65.Source=="pay" || e.Trace65.Source=="farm"))
                    .ToLookup(e=>e.Trace65.Contract+"/"+e.Trace65.Due);
                foreach(var bill in b.Bills)
                {
                    if(bill.Source=="farm" || bill.Source=="farmAid")Pair14(t,bill);
                    if(bill.Paid!=entries[bill.Contract+"/"+bill.Due].Sum(e=>e.Net) ||
                        bill.Currency!=p.Currency || bill.Due<bill.Accrued || bill.LastPayment>Day ||
                        bill.Paid!=0 && bill.LastPayment<bill.Due)
                        throw new InvalidDataException("Расхождение в платеже "+bill.Id);
                }
            }
            ValidateRecovery15();
            ValidateFund16();
        }
    }
}
