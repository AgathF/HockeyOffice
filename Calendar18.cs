using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // A snapshot of the remaining obligations. No ledger writes, saved balances or random draws.
    internal sealed class Payroll18
    {
        internal readonly List<long> Rates=new List<long>();
        internal readonly int[] Missing=new int[3];
        internal int Year,Start,Days;
        internal long Signed,Vacancies,FloorBudget,Offers;
        // The statutory annual floor is checked at registration and by final
        // earned base. It is not a June invoice on unsigned contracts.
        internal long Planned=>Signed+Offers+Vacancies;
        internal long Period(int first,int last)
        {
            int a=Math.Max(0,first-Start),b=Math.Min(Days,last-Start+1);
            if(a>=b)return 0;
            long total=0;
            foreach(long rate in Rates)total+=rate*b/Days-rate*a/Days;
            return total;
        }
    }

    internal sealed class CashCalendar18
    {
        internal struct Point
        {
            internal int Day,Order;
            internal long Net;
            internal string What;
        }
        internal readonly List<Point> Events=new List<Point>();
        internal readonly List<Payroll18> Sheets=new List<Payroll18>();
        internal long Cash,Low,Low35,Reserve,Receipts,Costs,Promises,Payroll,Charges,Farm,PotentialFine,NextBase;
        internal int LowDay,First=-1,Until,Serial;
        internal Point Risk;
        // An open search is a budget request, not another wage payable.
        internal long HeadPlan;
        internal long HeldHead=>Math.Min(Math.Max(0,Low),HeadPlan);
        internal long Free=>Math.Max(0,Low)-HeldHead;
        internal long Short=>Math.Max(0,-Low);
        internal void Add(int day,int order,long net,string what)
        {
            if(net!=0 && day<=Until)Events.Add(new Point{Day=day,Order=order,Net=net,What=what});
        }

        // Prefix deficit, not a second payment. At equal dates receipts precede
        // operating bills, payroll precedes evening debt service and match costs.
        internal void Close(int today)
        {
            long balance=Cash;
            Low35=Low=Cash;LowDay=today;
            if(Cash<0){First=today;Risk=new Point{Day=today,Net=Cash,What="отрицательный остаток бюджета"};}
            foreach(var e in Events.OrderBy(x=>x.Day).ThenBy(x=>x.Order))
            {
                balance+=e.Net;
                if(e.Day<=today+35)Low35=Math.Min(Low35,balance);
                if(e.Net>0)Receipts+=e.Net;else Costs-=e.Net;
                if(balance<Low){Low=balance;LowDay=e.Day;}
                if(balance<0 && First<0){First=e.Day;Risk=e;}
            }
            Reserve=Cash-Low;
        }
    }

    public partial class Career
    {
        static int Side18(string pos)=>pos=="Вратарь"?0:pos=="Защитник"?1:2;
        long Rate18(Player p,int year)
        {
            if(p.ContractEnd41+p.NextTerm41<=year)return 0;
            if(year==FinanceYear41 && p.ContractEnd41>year)return Package41.Read(p,p.InSystem).Club;
            return WageRub29(p,year);
        }

        Payroll18 Sheet18(int t,int y,Player[] players)
        {
            var s=new Payroll18{Year=y,Start=(KhlRules41.Start(y)-Fixture.Start).Days,Days=KhlRules41.Days(y)};
            s.Rates.Add(OtherPayroll[t]*Million41);
            foreach(string pos in FarmRoles)s.Missing[Side18(pos)]=MinimumSide15(pos);
            foreach(var p in players)
            {
                if(p.ContractEnd41+p.NextTerm41<=y)continue;
                s.Rates.Add(Rate18(p,y));
                if(!p.InSystem && p.ReturnDay<=Math.Max(s.Start,Day))s.Missing[Side18(p.Position)]--;
            }
            s.Signed=s.Rates.Sum();
            return s;
        }

        // The June boundary belongs to payroll. A new August CF1 agreement is
        // indicative until PlanYear65 signs it. Only an existing ad can carry over.
        internal CashCalendar18 Calendar18(int t,LeagueBid24 omit=null)
        {
            var a=Accounts[t];var book=Finance65[t];
            int next=SeasonYear+1,aug=August(next);
            var field=(Dynamic7?Review7Now?.Plan:null)??FieldFor7();
            bool dormant=Suspended16(t),paused=field.Paused16.Contains(t);
            var cal=new CashCalendar18{Cash=Money(t),Until=aug+30,Farm=Reserved14(t),Serial=book.Serial};
            var roster=ContractsOf41(t).ToArray();
            for(int y=FinanceYear41;y<=next;y++)
            {
                var sheet=Sheet18(t,y,roster);
                if(World73 && !dormant && !(y==next && paused))
                {
                    // Payroll follows the employer. Usable depth follows the
                    // registration list, including legal loans and tomorrow's availability.
                    int review=Math.Max(Day+1,sheet.Start);
                    var eligible=Roster18(t).Where(p=>!p.Relief && !p.JuniorRights &&
                        p.ContractEnd41+p.NextTerm41>y && (y==FinanceYear41 || p.Team==t) &&
                        (y!=next || !field.V.Contains(t) || !Keeper42(p) || LowerKeeper18(t,p)));
                    var pool=OnDate18(t,eligible,review);
                    foreach(var pos in FarmRoles)sheet.Missing[Side18(pos)]=MinimumSide15(pos)-pool.Count(p=>p.Position==pos);
                }
                // Keep the registration target separate from contracted cash.
                if(y==next && field.K.Contains(t) && !dormant)sheet.FloorBudget=KhlRules41.Floor(y)*Million41;
                cal.Sheets.Add(sheet);
            }
            cal.Add(Day,0,-a.Unpaid73,"просроченная зарплата");
            cal.Add(Day,0,-UnpaidFine16(t),"взнос за пол");
            cal.Add(Day,0,-cal.Farm,"защищённые взносы фарму");
            foreach(var b in book.Bills)
            {
                if(b.Remaining==0 || b.Source=="pay" || b.Source=="farm" && (b.Remaining<0 || b.Due<=Day) ||
                    b.Source=="league" && !Member16(t))continue;
                cal.Add(Math.Max(Day,b.Due),b.Remaining>0?1:2,b.Remaining,b.Title);
            }
            var plan=Schedule14(t,next,book.External);
            if(!paused)foreach(var deal in a.Retail6.Deals)Terms65.Sponsor(plan,t,next,deal);
            foreach(var b in plan)
            {
                if(b.Value>0 && b.Source!="ad"){cal.NextBase+=b.Value;continue;}
                cal.Add(b.Due,b.Value>0?1:2,b.Value,b.Title);
            }
            foreach(var part in Parts16(t))cal.Add(Math.Max(Day,part.Due),7,-part.Left,"возврат займа КХЛ");
            foreach(var part in Payments63(t))cal.Add(Math.Max(Day,part.Key),3,-part.Value,"стройка");
            if(!dormant)
            {
                foreach(var f in Fixtures7(t,SeasonYear))
                {
                    if(f.Day<=Day)continue;
                    if(f.Away==t)cal.Add(f.Day,6,Lower7(t)?-48000000L/HomeCount7(t):-3100000L,"выезд, оценка");
                    if(f.Home==t)cal.Add(f.Day,6,-MatchRent(t),"аренда на матч");
                }
                if(a.CampYear!=SeasonYear && Day<=August(SeasonYear)+7)
                    cal.Add(August(SeasonYear)+7,3,-CampCost(t,a.CampMode),"сборы");
            }
            if(!paused)cal.Add(aug+7,3,-CampCost(t,a.CampMode),"следующие сборы, оценка");
            int may=(KhlRules41.End(FinanceYear41)-Fixture.Start).Days-1;
            if(!dormant && Member16(t) && may<=cal.Until && may>=Day && PartialHistory41!=FinanceYear41 &&
                !FloorChecks41.Any(r=>r.Team==t && r.Year==FinanceYear41 && r.Closed))
            {
                // In May the season sample is known. Earlier, keep the statutory
                // floor separate from the estimate of the annual levy.
                if(Date.Month==5)
                {
                    long remaining=cal.Sheets[0].Period(Day+1,may);
                    long gap=Math.Max(0,SalaryFloor*Million41-FinalFloor41(t)-remaining);
                    cal.PotentialFine=FloorChecks41.Any(r=>r.Team==t && r.Year==FinanceYear41-1 && r.Levy>0)?gap:gap/2;
                    cal.Add(may,7,-cal.PotentialFine,"риск взноса за пол, оценка");
                }
            }

            Promises18(t,cal,omit);
            if(!dormant && !StaffBids23.Any(o=>o.Team==t && o.Role==0 && o.Day==Day))
                cal.HeadPlan=StaffPay30.Cash(StaffNeed18(t));
            foreach(var s in cal.Sheets)
                if(!dormant && !(s.Year==next && paused))s.Vacancies=s.Missing.Sum(x=>Math.Max(0,x))*3*Million41;
            long owed=a.Accrued,tax=book.TaxRemainder,debt=a.Debt;
            int first=Day+(LastAccrual41>=Day?1:0);
            for(var month=new DateTime(Date.Year,Date.Month,1);month<=Fixture.Start.AddDays(cal.Until);month=month.AddMonths(1))
            {
                var end=month.AddMonths(1).AddDays(-1);
                int start=(month-Fixture.Start).Days,last=(end-Fixture.Start).Days;
                if(start>Day)cal.Add(start,2,-Due42(t,month),"пособия");
                if(last<Day || last==Day && a.LastMonth==Day)continue;
                cal.Add(last,4,-FutureUpkeep63(t,last),"содержание объектов");
                long principal=Math.Min(Principal7(t),debt);
                cal.Add(last,4,-principal-Interest14(debt,0),"кредит и проценты");
                debt-=principal;
                var sheet=cal.Sheets.First(x=>x.Year==KhlRules41.Year(end));
                owed+=sheet.Period(first,last);
                long fee=(owed*Terms65.All[t].Bps+tax)/10000;
                tax=(owed*Terms65.All[t].Bps+tax)%10000;
                cal.Payroll+=owed;cal.Charges+=fee;
                cal.Add(last,5,-owed-fee,"ведомость и взносы");
                // A bid filling an opening replaces its minimum wage allowance.
                long extra=Math.Max(0,sheet.Planned-sheet.Signed);
                int days=Math.Max(0,last-first+1);
                long hold=extra*days/sheet.Days;
                cal.Add(last,5,-hold-hold*Terms65.All[t].Bps/10000,"заявки и минимум состава");
                first=last+1;owed=0;
            }
            cal.Close(Day);
            return cal;
        }

        void Promises18(int t,CashCalendar18 cal,LeagueBid24 omit)
        {
            var seen=new HashSet<string>();
            void Hold(string id,int wage,int years,int fee,Player p,int cut29=0)
            {
                if(!seen.Add(id))return;
                cal.Promises+=Math.Max(0,fee)*Million41;
                foreach(var s in cal.Sheets)
                {
                    if(years>0 && s.Year>=FinanceYear41+years)continue;
                    long amount=wage>0?Pay29.Rub(wage,cut29):p!=null?Rate18(p,s.Year):0;
                    if(amount<=0)continue;
                    s.Offers+=amount;
                    if(p!=null)s.Missing[Side18(p.Position)]--;
                }
            }
            foreach(var o in AgentOffers.Where(o=>o.Club==t && o.Due>=Day))
                Hold(o.PlayerId,o.Wage,o.Years,ContractPolicy42.Signing(o.Signing),Person85(o.PlayerId),o.Cut29);
            foreach(var o in InternationalBids85.Where(o=>o.Buyer==t && (o.Approved?o.Due:o.Until)>=Day))
                Hold(o.Player,o.Rights?0:o.Wage,o.Years,o.Fee,o.Rights?null:Person85(o.Player));
            var released=new HashSet<string>();
            foreach(var o in LeagueBids24.Where(o=>o!=omit && o.Has(t) && (o.Approved || o.Sender==t && o.Until>=Day)))
            {
                cal.Promises+=Math.Max(0,o.Buyer==t?o.Fee:-o.Fee)*Million41;
                if(o.Rights)continue;
                // A binding package replaces its outgoing salaries only once.
                if(o.Approved && o.Registration18>0)
                foreach(var leg in o.Buyer==t?o.Give:o.Take)
                {
                    var p=leg.Resolve(this);
                    if(p==null || p.Team!=t || !released.Add(p.Id))continue;
                    foreach(var s in cal.Sheets)
                    {
                        if(p.ContractEnd41+p.NextTerm41<=s.Year)continue;
                        s.Offers-=Rate18(p,s.Year);
                        if(!p.InSystem && p.ReturnDay<=Math.Max(s.Start,Day))s.Missing[Side18(p.Position)]++;
                    }
                }
                foreach(var leg in o.Buyer==t?o.Take:o.Give)Hold(leg.Id,leg.Wage,leg.Years,0,leg.Resolve(this));
            }
            foreach(var o in StaffBids23.Where(o=>o.Team==t && o.Day==Day))
                cal.Promises+=StaffPay30.Cash(o.Salary+o.Fee+Severance62(Post23(t,o.Role)));
            cal.Add(Day,0,-cal.Promises,"предложения и компенсации");
        }
    }
}
