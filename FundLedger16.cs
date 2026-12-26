using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One account for the entire career. Cash and claims are derived, never copied
    // into the bank principal or the club's list of recurring CF1 bills.
    public sealed class FundBook16
    {
        [XmlAttribute] public int Version=1;
        public List<FundEntry16> Journal=new List<FundEntry16>();
        public List<FundRequest16> Requests=new List<FundRequest16>();
        public List<FundFine16> Fines=new List<FundFine16>();
        internal long Cash=>Journal.Sum(e=>e.Amount);
        internal long Reserved=>Requests.Sum(r=>r.Reserved);
        internal long Free=>Cash-Reserved;
        internal long Receivable=>Requests.Sum(r=>r.Debt);
    }

    public sealed class FundEntry16
    {
        [XmlAttribute] public string Id,Source,Contract,CashId;
        [XmlAttribute] public int Team,Day;
        [XmlAttribute] public long Amount;
    }

    public sealed class FundFine16
    {
        [XmlAttribute] public int Team,Year,Day;
        [XmlAttribute] public long Assessed,Paid;
        internal string Contract=>"floor16/"+Team+"/"+Year;
    }

    public sealed class FundRequest16
    {
        [XmlAttribute] public int Team,Year,Day,Decision=-1,PayDay=-1,IssuedOn=-1;
        [XmlAttribute] public long Asked,Gap,Approved,Reserved,Issued,Backing;
        [XmlAttribute] public bool Repeat;
        [XmlAttribute] public string Reason;
        public List<FundPart16> Parts=new List<FundPart16>();
        public Entry21 Entry;
        internal string Contract=>(Entry==null?"loan16/":"entry21/")+Team+"/"+Year;
        internal long Debt=>Parts.Sum(x=>x.Left);
        internal bool Active=>Reserved>0 || Debt>0;
    }

    public sealed class FundPart16
    {
        [XmlAttribute] public int Due;
        [XmlAttribute] public long Amount,Paid;
        [XmlAttribute] public bool Reminder,Late;
        internal long Left=>Amount-Paid;
    }

    public partial class Career
    {
        internal const long FundSeed16=500000000L,FundMax16=250000000L;
        const string FundName16="Стабилизационный фонд КХЛ";
        internal bool Member16(int t)=>Active65 && !Nhl82.Is(t) && Khl7().Contains(t);
        public FundBook16 Fund16;
        public bool ShouldSerializeFund16()=>Fund16!=null;

        internal void InitFund16()
        {
            if(!Active65 || Fund16!=null)return;
            if(Finance65.Length!=84 || Finance65.Any(x=>x==null))
                throw new InvalidDataException("Проверьте журнал ClubFinance v1 перед переносом.");
            Fund16=new FundBook16();
            Fund16.Journal.Add(new FundEntry16{Id="seed16",Day=Day,Team=-1,Source="seed",Amount=FundSeed16});
            // Only the undistributed portion of a legacy contract is eligible.
            foreach(int t in Khl7())SplitLeague16(Finance65[t].Bills);
        }

        static void SplitLeague16(IEnumerable<Bill65> bills)
        {
            foreach(var x in bills.Where(b=>b.Source=="league" && b.Held16==0 && b.Remaining>0))
            {
                x.Held16=x.Remaining*15/100;
                x.Value-=x.Held16;
            }
        }

        void Link16(int t,ClubEntry e,string source,long value)
        {
            Fund16.Journal.Add(new FundEntry16{Id="fund16/"+e.Trace65.Id,Day=Day,Team=t,Source=source,
                Contract=e.Trace65.Contract,CashId=e.Trace65.Id,Amount=value});
            Changed62(t);
        }

        void CreditLeague16(int t,Bill65 bill,ClubEntry receipt)
        {
            if(!Member16(t))throw new InvalidDataException("Проверьте состав КХЛ для "+bill.Id);
            // The club leg is the net receipt itself. No negative second posting.
            Link16(t,receipt,"league",bill.Held16);
        }

        void Transfer16(int t,string source,string contract,string title,int due,long value)
        {
            var id=Terms65.Club(t);
            var e=new ClubEntry{Day=Day,Description=title,Trace65=new Bill65{Contract=contract,Source=source,
                From=value<0?FundName16:id,To=value<0?id:FundName16,Due=due,Accrued=Math.Min(Day,due)}};
            if(source=="floor16")e.Settlement=value;
            else e.FundFlow16=-value;
            Post(t,e);
            Link16(t,e,source,value);
        }

        void AssessFloor16(FloorLog41 row)
        {
            if(!Member16(row.Team) || Fund16.Fines.Any(f=>f.Team==row.Team && f.Year==row.Year))return;
            Fund16.Fines.Add(new FundFine16{Team=row.Team,Year=row.Year,Assessed=row.Levy,Day=Day});
            Changed62(row.Team);
            FundMail16(row.Team,"Взнос за годовой пол · ст. 60",Rub16(row.Levy)+
                ". Начислен по итогам сезона. В фонд поступит только оплаченная часть.");
        }

        internal long UnpaidFine16(int t)=>Fund16?.Fines.Where(f=>f.Team==t).Sum(f=>f.Assessed-f.Paid)??0;
        internal IEnumerable<FundRequest16> Requests16(int t)=>Loans16(t).Where(r=>r.Entry==null);
        internal IEnumerable<FundRequest16> Loans16(int t)=>Fund16==null?
            Enumerable.Empty<FundRequest16>():Fund16.Requests.Where(r=>r.Team==t);
        IEnumerable<FundPart16> Parts16(int t)=>Loans16(t).SelectMany(r=>r.Parts).Where(p=>p.Left>0);
        internal long FundDebt16(int t)=>Loans16(t).Sum(r=>r.Debt);
        internal long FundPastDue16(int t)=>Parts16(t).Where(p=>p.Due<Day).Sum(p=>p.Left);
        internal long FundService16(int t,int year)=>Parts16(t)
            .Where(p=>p.Due>=Math.Max(Day,August(year)) && p.Due<August(year+1)).Sum(p=>p.Left);
        internal int FundApprovals16(int t,int year)=>Requests16(t)
            .Count(r=>r.Approved>0 && r.Year>=year-3 && r.Year<=year);
        // Optional implementation exists only in the study build. A production
        // executable cannot switch policy via a slot, UI or environment variable.
        partial void PaidWindow18(ref int firstDay);
        bool PaidPolicy18(int day)
        {
            int first=int.MaxValue;
            PaidWindow18(ref first);
            return day>=first;
        }
        internal int FundPlaces18(int t,int year)=>PaidPolicy18(Day)?
            Requests16(t).Count(r=>r.Year>=year-3 && r.Year<=year && (r.Issued>0 || r.Reserved>0)):
            FundApprovals16(t,year);

        bool CorrectWindow18(FundRequest16 r)
        {
            // A continuation can include prior decisions made under policy A.
            if(!PaidPolicy18(r.Day))return FundApprovals16(r.Team,r.Year)<=2 &&
                (r.Approved==0 || r.Repeat==(FundApprovals16(r.Team,r.Year)==2));
            int prior=Requests16(r.Team).Count(p=>p.Year>=r.Year-3 && p.Year<r.Year &&
                (p.Issued>0 || p.Reserved>0 || p.Approved>0 && p.PayDay>r.Day));
            return r.Approved==0 || prior<2 && r.Repeat==(prior==1);
        }
        internal bool FundPlanOk16(int t)
        {
            if(!Requests16(t).Any(r=>r.Active))return true;
            return Economy16(t) && FundPastDue16(t)==0 && Capacity16(t,Requests16(t).Any(r=>r.Active && r.Repeat))>=
                Required16(t);
        }
        static string Rub16(long n)=>n.ToString("N0")+" ₽";
        void FundMail16(int team,string subject,string text)
        {
            if(Managed(team))MailTo(team,FundName16,subject,text,Day);
        }

        // At payment time Sweep14 has already settled wages from every other actual
        // source. The targeted receipt and the tagged FIFO legs must net to zero.
        void Release16(FundRequest16 r)
        {
            if(r.Reserved<=0 || r.PayDay>Day)return;
            int t=r.Team;
            long actual=Member16(t) && Economy16(t) && FundPastDue16(t)==0 &&
                Capacity16(t,r.Repeat)>=Required16(t) ?
                Math.Min(r.Reserved,Math.Max(0,Accounts[t].Unpaid73-Math.Max(0,Money(t)))):0;
            long released=r.Reserved-actual;
            r.Reserved=0;
            if(actual>0)
            {
                long before=Accounts[t].Unpaid73,cash=Money(t);
                Transfer16(t,"issue16",r.Contract,"Заём КХЛ · на оплату ведомости",Day,-actual);
                PayWages65(t,false,actual,r.Contract);
                if(cash!=Money(t) || before-Accounts[t].Unpaid73!=actual)
                    throw new InvalidDataException("Расхождение целевой выплаты "+r.Contract);
                r.Issued=actual;r.IssuedOn=Day;
                for(int j=0;j<3;j++)
                    r.Parts.Add(new FundPart16{Due=(Date.AddMonths((j+1)*12)-Fixture.Start).Days,
                        Amount=Terms65.Part(actual,3,j)});
            }
            r.Reason=actual>0?"Оплачены зарплаты "+Rub16(actual):"Нет остатка к оплате или не выполнены условия плана";
            if(released>0)r.Reason+=". Освобождено "+Rub16(released);
            Changed62(t);
            FundMail16(t,"Итог целевой выплаты",r.Reason+(actual>0?". Первый срок "+DateOf(r.Parts[0].Due)+".":""));
        }

        // Scheduled service and voluntary repayment share the same oldest-first
        // allocator. A missed instalment keeps its original date and residual.
        long Spendable16(int t)
        {
            var a=Accounts[t];
            return Math.Max(0,Available14(t)-a.Accrued-Charge65(t,a.Accrued));
        }

        void Return16(int t,long budget,bool early)
        {
            var order=from r in Loans16(t) from p in r.Parts
                      where p.Left>0 && (early || p.Due<=Day)
                      orderby p.Due,r.IssuedOn select new{r,p};
            foreach(var x in order)
            {
                long part=Math.Min(x.p.Left,budget);
                if(part==0)break;
                Transfer16(t,"return16",x.r.Contract,"Возврат займа КХЛ · "+DateOf(x.p.Due),x.p.Due,part);
                x.p.Paid+=part;budget-=part;
            }
        }

        internal long Early16(int t)=>Math.Min(FundDebt16(t),Math.Max(0,Spendable16(t)-UnpaidFine16(t)));
        internal ClubResult232 Repay16(ClubActor232 actor,int amount,bool apply)=>Decide232(actor,apply,t=>{
            if(amount<=0 || amount>Early16(t))return Denied232("Проверьте остаток долга и свободные деньги после обязательств.");
            return Plan232("Возврат в фонд КХЛ "+Rub16(amount)+". Сначала ближайшие платежи.",()=>Return16(t,amount,true),-amount);
        },mandatory:true);

        void Collect16(int t)
        {
            Return16(t,Spendable16(t),false);
            foreach(var f in Fund16.Fines.Where(x=>x.Team==t && x.Paid<x.Assessed).OrderBy(x=>x.Day))
            {
                long amount=Math.Min(Spendable16(t),f.Assessed-f.Paid);
                if(amount==0)break;
                Transfer16(t,"floor16",f.Contract,"Взнос за годовой пол · ст. 60",f.Day,amount);
                f.Paid+=amount;
            }
            foreach(var p in Parts16(t))
            {
                if(!p.Reminder && Day>=p.Due-7 && Day<=p.Due)
                {
                    p.Reminder=true;
                    FundMail16(t,"Срок возврата займа "+DateOf(p.Due),Rub16(p.Left)+". Возможен досрочный возврат в бюджете.");
                }
                if(!p.Late && Day>p.Due)
                {
                    p.Late=true;
                    FundMail16(t,"Просрочен платёж КХЛ от "+DateOf(p.Due),"Осталось вернуть "+Rub16(p.Left)+". Платёж будет повторён при поступлении средств.");
                }
            }
        }

        void SettleFundDay16()
        {
            if(!Active65)return;
            lock(Transactions41)
            {
                foreach(int t in Fund16.Requests.Where(r=>r.Debt>0).Select(r=>r.Team)
                    .Union(Fund16.Fines.Where(f=>f.Paid<f.Assessed).Select(f=>f.Team)).ToArray())Collect16(t);
                foreach(var r in Fund16.Requests.Where(r=>r.Reserved>0 && r.PayDay<=Day))Release16(r);
            }
        }
    }
}
