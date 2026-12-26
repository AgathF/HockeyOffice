using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    // Game assumptions, in ledger units. No input from live wages, losses or transfers.
    internal static class Base14
    {
        internal static long Payroll(Terms65 p) =>
            Math.Min(Career.LowerLimit14(p.Slot)*1000000L,70000000L+p.Core*22/100);

        internal static long Support(Terms65 p)
        {
            long pay=Payroll(p);
            // Standard venue, game days, camp and travel. CF1 reference less core is the
            // conservative local income estimate (including partners, not a second receipt).
            long operating=p.Staff+p.Operations+162000000L;
            long local=Math.Max(0,p.Reference-p.Core);
            return Math.Max(p.Core,operating+pay+pay*p.Bps/10000-local);
        }

        internal static long Farm(Terms65 p,int parent)
        {
            if(parent<0)return 0;
            var owner=Terms65.All[parent];
            long contract=p.Parent==owner.Id?p.Transfer:0;
            long gap=Support(p)-p.Core;
            // Keep the signed floor. A dependent without a CF1 amount shares the existing
            // base. The supplement is limited at source, before any decisions are made.
            long share=contract>0?gap/2:Math.Min(p.External,p.Core/25);
            return contract+Math.Min(share,owner.Reference/50);
        }
    }

    public partial class Career
    {
        internal static int LowerLimit14(int t)=>Math.Max(135,(ProfileFor(t).Owner+ProfileFor(t).Public)*48/100);

        // Close the old period while its field and employer IDs are still authoritative.
        void CloseAugust14()
        {
            if(!Active65)return;
            foreach(int t in Offices7)
            {
                var b=Finance65[t];
                if(b.Year==SeasonYear && !b.History.Any(x=>x.Year==b.Year))CloseYear65(t);
            }
        }

        internal string LowerWarning14(int t,int year)
        {
            int limit=LowerLimit14(t);
            long load=year>FinanceYear41?FutureCap41(t,year):Limits41(t,registered:true).Cap;
            return "ВХЛ · нагрузка "+Amount41(load)+" млн ₽, лимит клуба "+limit+" млн ₽. "+
                (load>limit*Million41?"До заявки сократите нагрузку минимум на "+Amount41(load-limit*Million41)+
                " млн ₽. Рассмотрите продажу или обмен с уменьшением окладов, согласованное расторжение с учётом компенсации. ":"")+
                "Договоры сохраняются. Помощь не повышает лимит.";
        }

        internal bool ReducingSwap14(Proposal73 d)
        {
            int t=d.Buyer;
            if(!Active65 || !Lower7(t) || d.Give==null || d.Take==null || d.Take.Position!=d.Give.Position || d.Fee!=0 || d.Rights || d.Wage<=0 ||
                d.Years<1 || d.Years>d.Give.ContractEnd41-FinanceYear41 || d.Wage>=d.Give.Wage)return false;
            var after=Limits41(t,d.Take,d.Give,d.Wage,registered:true);
            var before=Limits41(t,registered:true);
            return before.Cap>Cap73(t)*Million41 && after.Payroll<before.Payroll && after.Cap<before.Cap;
        }

        internal string BudgetRisk14(int t,long payroll,int fee)
        {
            if(!Active65 || !Lower7(t) || t!=Club)return "";
            var plan=Forecast41(t,payroll-AnnualWages(t),fee);
            long low=plan.Low-plan.Bids;
            return low<0?"Риск дефицита по ведомости · "+ClubMoney86.Amount(t,-low)+". ":"";
        }

        // A sporting partner or an individual assignment is not a permanent funding contract.
        internal int Parent14(int t,Field7 field=null)
        {
            var s=field??FieldFor7();
            if(s==null || !s.V.Contains(t))return -1;
            var link=s.Links.FirstOrDefault(x=>x.Affiliate==Registry7.VId(t) && x.Dependent &&
                x.Through>=s.Year && s.K.Contains(x.Parent));
            return link?.Parent??-1;
        }

        List<Bill65> Schedule14(int t,int year,long external,long advance=0)
        {
            var field=year>SeasonYear && Dynamic7?Review7Now?.Plan:null;
            field=field??FieldFor7();
            var p=Terms65.All[t];
            bool lower=field.V.Contains(t);
            int parent=Parent14(t,field);
            if(!lower && p.Id.StartsWith("V") && Lower7(t))external=p.External;
            if(lower)external=Base14.Support(p)-p.Region-Base14.Farm(p,parent);
            // Use the ordinary CF1 split and the same parent lookup for both ledgers.
            var farms=field.K.Contains(t)?field.Links.Where(x=>x.Dependent && x.Parent==t && x.Through>=field.Year)
                .Select(x=>Registry7.VSlot(x.Affiliate)).Where(i=>field.V.Contains(i)).Select(i=>Terms65.All[i])
                :Enumerable.Empty<Terms65>();
            if(field.K.Contains(t))external=External21(t,year,external);
            var plan=p.Plan(year,lower,parent,farms,external,advance,Base14.Farm);
            if(field.K.Contains(t))Rights21(plan,t,year);
            if(field.Paused16.Contains(t))DormantSchedule16(t,plan);
            if(field.K.Contains(t))SplitLeague16(plan);
            else plan.RemoveAll(x=>x.Source=="league");
            return plan;
        }

        internal long Reserved14(int t)=>!Active65?0:-Finance65[t].Bills
            .Where(x=>x.Source=="farm" && x.Remaining<0).Sum(x=>x.Remaining);
        internal long Available14(int t)
        {
            if(!Active65)return Money(t);
            return Accounts[t].Unpaid73>0?0:Math.Max(0,Money(t)-Reserved14(t));
        }

        // RC10 explicitly charges for overdraft. CF1 has no authorised overdraft line.
        internal long Interest14(long principal,long balance)=>
            principal/100+(Active65?0:Math.Max(0,-balance)*18/1000);

        internal void EndFunding14(int t,int parent)
        {
            if(!Active65)return;
            foreach(int team in new[]{t,parent})
            {
                Finance65[team].Bills.RemoveAll(x=>x.Source=="farm" && x.Peer==(team==t?parent:t)
                    && x.Due>Day && x.Paid==0);
                Changed62(team);
            }
            Finance65[t].Request14=null;
        }

        Bill65 Pair14(int t,Bill65 bill)
        {
            if(bill.Peer<0 || bill.Peer>=Finance65.Length || bill.Peer==t)
                throw new InvalidDataException("Сторона платежа "+bill.Id);
            var pair=Finance65[bill.Peer].Bills.SingleOrDefault(x=>x.Contract==bill.Contract && x.Due==bill.Due);
            if(pair==null || pair.Peer!=t || pair.Source!=bill.Source || pair.Year!=bill.Year ||
                pair.From!=bill.From || pair.To!=bill.To || pair.Value!=-bill.Value || pair.Paid!=-bill.Paid ||
                pair.LastPayment!=bill.LastPayment || pair.Currency!=bill.Currency)
                throw new InvalidDataException("Расхождение перевода "+bill.Id);
            return pair;
        }

        void SettleFarms14(int t)
        {
            var book=Finance65[t];
            // Only the payer executes both legs. Older maturities survive a change of league.
            foreach(var bill in book.Bills.Where(x=>x.Source=="farm" && x.Remaining<0 && x.Due<=Day)
                .OrderBy(x=>x.Due).ThenBy(x=>x.Peer))
            {
                int farm=bill.Peer;
                var pair=Pair14(t,bill);
                long cash=Math.Max(0,Money(t)-Accounts[t].Unpaid73);
                long part=Math.Min(cash,-bill.Remaining);
                if(part>0)
                {
                    SettleBill65(t,bill,-part);
                    SettleBill65(farm,pair,part);
                    if(Accounts[farm].Unpaid73>0)PayWages65(farm,false);
                    Changed62(t);Changed62(farm);
                }
                if(bill.Remaining<0 && Day==bill.Due && !bill.Warned14)
                {
                    bill.Warned14=pair.Warned14=true;
                    string msg=Hockey.Clubs[t]+" → "+Hockey.Clubs[farm]+". Не хватает свободных средств у головного клуба. "+
                        "Осталось "+ClubMoney86.Amount(t,-bill.Remaining)+". После зарплат долг погашается частями в порядке сроков.";
                    foreach(int team in new[]{t,farm})
                        if(Managed(team))MailTo(team,"Бухгалтерия","Задержан взнос в бюджет фарма",msg,Day);
                }
            }
        }

        // Never call settlement from Post. Sweep after the gates, before optional deals.
        internal void Sweep14()
        {
            if(!Active65)return;
            // Before the day advances, cancel even a severed v1 agreement due tomorrow.
            foreach(int t in Offices7)if(Finance65[t].Version==1)UpgradeSchedule14(t);
            foreach(int t in Offices7)
            {
                if(Accounts[t].Unpaid73>0)PayWages65(t,false);
                if(!Nhl82.Is(t))SettleFarms14(t);
            }
        }
    }
}
