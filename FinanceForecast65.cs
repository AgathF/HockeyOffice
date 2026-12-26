using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Projection65
    {
        internal Outlook41 Plan;
        internal string Reason;
        internal long[] Parts=new long[9];
        internal void Flow(DateTime date,int column,long amount,string reason)
        {
            Parts[column]+=amount;
            Plan.Flow(date,amount);
            if(Reason==null && Plan.FirstShort.HasValue)Reason=reason;
        }
    }

    public partial class Career
    {
        void Tenant65(ClubEntry gate)
        {
            // Keep the arena percentage separate from rent. Preserve the actual gate for reports.
            void Transfer(string key,string name,long amount)
            {
                if(amount==0)return;
                string id="arena/"+gate.Day+"/"+key;
                Bill65 leg()=>new Bill65{Source=key,Contract=id,From="K21",To="K00",Accrued=gate.Day,Due=gate.Day};
                Post(21,new ClubEntry{Day=gate.Day,Description=name,Rent=key=="rent"?amount:0,
                    Settlement=key=="share"?amount:0,Trace65=leg()});
                Post(0,new ClubEntry{Day=gate.Day,Description=name,Events=amount,Trace65=leg()});
            }
            Transfer("rent","Аренда · Шанхай → СКА",gate.Rent);
            Transfer("share","Доля оператора · Шанхай → СКА",gate.Settlement);
            Post(0,new ClubEntry{Day=gate.Day,Description="Обслуживание арены · Шанхай",Costs=1800000+gate.Crowd*115L});
            gate.Rent=0;gate.Settlement=0;
        }

        internal long GateNet65(int t,ClubEntry e)
        {
            if(!Active65 || t!=21 || e.Rent!=0)return e.Net;
            return e.Net-Accounts[t].Journal.Where(x=>x.Day==e.Day && (x.Trace65?.Source=="rent" ||
                x.Trace65?.Source=="share")).Sum(x=>x.Rent+x.Settlement);
        }

        internal long Average65(int t)
        {
            var b=Finance65[t];
            return (b.Income+b.Bills.Where(x=>x.Source=="ad" && x.Year==b.Year).Sum(x=>x.Value))/12;
        }

        internal long Cost65(int t)
        {
            var p=Terms65.All[t];var a=Accounts[t];
            long annual=AnnualWages(t);
            return ((annual+annual*p.Bps/10000)*365/PayrollDays86(t,PayrollYear86(t))+
                p.Staff+p.Operations+Finance65[t].Affiliate)/12+MonthlyUpkeep(t)+Math.Min(a.Debt,Principal7(t))+
                Interest14(a.Debt,Money(t));
        }

        // Same forecast for the general manager, AI, trades and the shared panel. No RNG or subsidy assumption.
        internal Projection65 Project65(int t,int horizon=0,double demand=1,long delta=0,int upFront=0,
            int players=0,long settlement=0,string replacing=null)
        {
            var a=Accounts[t];var book=Finance65[t];var p=Terms65.All[t];
            int y=PayrollYear86(t);
            var view=new Projection65();
            DateTime end=horizon==0?PayrollEnd86(t,y):Date.AddDays(horizon+1);
            long now=Money(t)-upFront*Million41-settlement;
            view.Plan=new Outlook41{End=now,Low=now,LowDate=Date,Debt=a.Debt};
            view.Parts[0]=now;
            view.Flow(Date,4,-a.Unpaid73,now<0?"касса уже отрицательная":"просроченная зарплата");
            // A missed receipt is a claim, not spendable cash. Keep the payer liability.
            var flows=book.Bills.Where(x=>x.Source!="pay" && x.Remaining!=0 &&
                !(x.Source=="farm" && x.Remaining>0 && x.Due<=Day)).ToList();
            int last=(end-Fixture.Start).Days;
            // Scheduled principal stays outside bank debt and loan interest.
            var fundParts=Parts16(t).Where(pmt=>pmt.Due<last).OrderBy(pmt=>pmt.Due).ToArray();
            int payment=0;
            void FundFlow(DateTime date,int day)
            {
                while(payment<fundParts.Length && fundParts[payment].Due<=day)
                {
                    long part=fundParts[payment++].Left;
                    view.Plan.FundService+=part;
                    view.Flow(date,7,-part,"возврат займа КХЛ");
                }
            }
            FundFlow(Date,Day);
            long fines=UnpaidFine16(t);
            if(fines>0)view.Flow(Date,4,-fines,"взнос за пол зарплат");
            if(last>August(SeasonYear+1))
            {
                // Indicative renewal only. Do not write future contracts, assistance, growth or fixtures.
                var next=Schedule14(t,SeasonYear+1,book.External);
                if(!Suspended16(t))foreach(var d in a.Retail6.Deals)Terms65.Sponsor(next,t,SeasonYear+1,d);
                flows.AddRange(next);
            }
            var dues=flows.Where(x=>x.Due<last).OrderBy(x=>x.Due).ToArray();
            int nextBill=0;
            var fixtures=Fixtures7(t,SeasonYear);
            int nextGame=0;
            while(nextGame<fixtures.Length && fixtures[nextGame].Day<=Day)nextGame++;
            long salary=AnnualWages(t)+delta,owed=a.Accrued,tax=book.TaxRemainder;
            // Domestic rates expire or change on 1 June. Use the same individual
            // integer accruals as AccrueEconomy41, including existing extensions.
            var signed=Nhl82.Is(t)?null:ContractsOf41(t).ToArray();
            var sheet=signed==null?null:Sheet18(t,y,signed);
            int first=Day+1;
            int days=PayrollDays86(t,y);
            foreach(var bid in AgentOffers.Where(o=>o.Club==t && o.Due>=Day && o.PlayerId!=replacing))
                view.Plan.Bids+=ContractPolicy42.Signing(bid.Signing)*Million41+
                    bid.Wage*Million41*(10000+p.Bps)/10000*Math.Max(0,Math.Min(days,last-bid.Due-1))/days;
            var recent=a.Journal.Where(e=>e.Capacity>0).Reverse().Take(8).ToArray();
            int seats=a.PassYear==SeasonYear?a.PassCount:PassDemand(t,a.Discount);
            long gate=recent.Length>0?(long)recent.Average(e=>GateNet65(t,e)):
                (long)(a.Ticket*Math.Max(0,Capacity(t)-seats)*.78)-MatchRent(t);
            var start=PayrollStart86(t,y);
            bool pending=sheet!=null && Date.AddDays(1).Month!=Date.Month && a.LastMonth<Day && LastAccrual41==Day;
            for(var date=pending?Date:Date.AddDays(1);date<end;date=date.AddDays(1))
            {
                int day=(date-Fixture.Start).Days;
                while(nextBill<dues.Length && dues[nextBill].Due<=day)
                {
                    var x=dues[nextBill++];
                    view.Flow(date,x.Value>0?1:4,x.Remaining,x.Title);
                }
                FundFlow(date,day);
                if(date.Day==1)
                {
                    long part=Due42(t,date);
                    view.Plan.Severance+=part;
                    view.Flow(date,4,-part,"пособия");
                }
                if(!Suspended16(t) && date.Month==8 && date.Day==8 && a.CampYear!=date.Year)
                    view.Flow(date,6,-CampCost(t,a.CampMode,players),"сборы");
                if(!Suspended16(t) && date.Month==8 && date.Day==25 && a.PassYear!=date.Year)
                    view.Flow(date,2,(long)(PassSales(t,a.Discount)*demand),"абонементы");
                if(day>Day)view.Flow(date,5,-Due63(t,day),"платёж по стройке");
                while(nextGame<fixtures.Length && fixtures[nextGame].Day==day)
                {
                    var game=fixtures[nextGame++];
                    if(game.Home==t)view.Flow(date,3,gate+(long)(Math.Abs(gate)*(demand-1)),"расходы матча");
                    if(game.Away==t)view.Flow(date,6,Lower7(t)?-48000000L/HomeCount7(t):-3100000L,"выезд с проживанием");
                }
                if(date>=PayrollEnd86(t,y))
                {
                    y++;start=PayrollStart86(t,y);days=PayrollDays86(t,y);
                    if(Nhl82.Is(t))salary=Count82(t,y).Cash*10+delta;
                    else sheet=Sheet18(t,y,signed);
                }
                if(sheet==null)owed+=Portion41(salary,(date-start).Days,days);
                else if(day>Day && delta!=0)owed+=Portion41(delta,(date-start).Days,days);
                if(date.AddDays(1).Month==date.Month)continue;
                if(sheet!=null){owed+=sheet.Period(first,day);first=day+1;}
                view.Flow(date,5,-FutureUpkeep63(t,day),"содержание арены");
                long principal=Math.Min(Principal7(t),view.Plan.Debt);
                long service=principal+Interest14(view.Plan.Debt,view.Plan.End);
                view.Plan.LoanService+=service;view.Plan.Debt-=principal;
                view.Flow(date,7,-service,"кредит и проценты");
                long fee=(owed*p.Bps+tax)/10000;
                tax=(owed*p.Bps+tax)%10000;
                view.Plan.Payroll+=owed;view.Plan.Charges+=fee;
                view.Flow(date,4,-owed-fee,"зарплата и взносы");
                owed=0;
            }
            view.Plan.Conditional=Math.Max(0,view.Plan.Low-Available14(t));
            view.Parts[8]=view.Plan.End;
            return view;
        }
    }
}
