using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class CashPlan17
    {
        internal long Low, Guaranteed, Local, Fixed, Payroll, Service, Gap, Buffer;
        internal bool Danger;
        internal CashCalendar18 Calendar;
        internal string Basis=>$"минимум 35 дней {Low}, договоры {Guaranteed}, местная выручка {Local}, "+
            $"постоянные расходы {Fixed}, состав со взносами {Payroll}, обслуживание {Service}, разрыв {Gap}"+
            (Calendar==null?"":$", резерв до конца августа {Calendar.Reserve}, свободно {Calendar.Free}");
    }

    public partial class Career
    {
        // Re-use CF1's net schedule. Amounts in whole ledger units. No expected
        // new sponsor, commercial loan, owner rescue or future fund draw is cash.
        CashPlan17 Liquidity17(Snapshot62 s)
        {
            int t=s.Team;
            var plan=new CashPlan17{Low=(long)(s.Low*1e6)};
            if(!Active65 || Nhl82.Is(t))return plan;
            var a=Accounts[t];var p=Terms65.All[t];
            plan.Calendar=Calendar18(t);
            var near=Project65(t,35).Plan;
            plan.Low=near.Low-near.Bids;
            plan.Danger=plan.Low<0 || a.Unpaid73>0;
            int y=SeasonYear+1;
            var schedule=Schedule14(t,y,Finance65[t].External);
            foreach(var d in a.Retail6.Deals)Terms65.Sponsor(schedule,t,y,d);
            plan.Guaranteed=schedule.Where(x=>x.Value>0).Sum(x=>x.Value);
            int homes=HomeCount7(t);
            var gates=a.RecentGates19(12,Day).ToArray();
            long gate=gates.Length==0?(long)(a.Ticket*Math.Max(0,Capacity(t)-PassDemand(t,a.Discount))*
                Math.Min(.78,Arena.All[t].Demand))-MatchRent(t):(long)gates.Average(e=>GateNet65(t,e));
            plan.Local=(long)(.92*PassSales(t,a.Discount))+homes*gate;
            plan.Fixed=-schedule.Where(x=>x.Value<0).Sum(x=>x.Value)+
                AnnualSiteCost63(t,August(y),August(y+1))+CampCost(t,a.CampMode)+
                (Lower7(t)?48000000:3100000L*homes);
            long debt=a.Debt;
            for(int i=0;i<12 && debt>0;i++)
            {
                long part=Math.Min(debt,Principal7(t));
                plan.Service+=part+Interest14(debt,0);
                debt-=part;
            }
            plan.Service+=FundService16(t,y);
            var signed=ContractsOf41(t).Where(x=>x.ContractEnd41+x.NextTerm41>y).ToArray();
            int holes=FarmRoles.Sum(pos=>Math.Max(0,MinimumSide15(pos)-signed.Count(x=>x.Position==pos && !x.InSystem)));
            long payroll=(OtherPayroll[t]+3*holes)*Million41+signed.Sum(x=>WageRub29(x,y));
            if(!Lower7(t))payroll=Math.Max(payroll,KhlRules41.Floor(y)*Million41);
            plan.Payroll=payroll+payroll*p.Bps/10000;
            plan.Gap=Math.Max(0,plan.Fixed+plan.Service+plan.Payroll-plan.Guaranteed-plan.Local);
            plan.Buffer=Math.Min(p.Reserve/4,(long)(AnnualWages(t)*(.01+.0003*Office62(t).Manager.Thrift)));
            return plan;
        }

        // Called after receipts and before optional commercial orders. Require a
        // week of actual coverage before abandoning a confirmed workout.
        void CheckCash17(int t)
        {
            if(!Active65 || Nhl82.Is(t))return;
            var a=Office62(t);var b=a.Board17;
            if(b==null)return;
            bool deadline=Deadline62 && WindowG41(Date.AddDays(17));
            if(Member16(t) && (deadline || Date.Month==2 && Date.AddDays(1).Month==3 ||
                Date.Month==5 && Date.Day==15 || Date.Month==8 && Date.Day==15))
            {
                var calendar=Calendar18(t);
                Record17(t,"бюджет",Risk18(t,calendar));
                if(!Managed(t) && calendar.Short>0 && Offers6(t).Any())ChooseDeals6(t,3);
            }
            if(b.CutRentals && !b.Closed && b.HoldUntil>0 && Day>=b.HoldUntil)b.CutRentals=false;
            var near=Project65(t,35).Plan;
            long low=near.Low-near.Bids;
            bool danger=low<0 || Accounts[t].Unpaid73>0;
            var search=b.Vacancy18;
            if(search!=null && search.Trigger35>0 && !danger && low>=search.Trigger35*Million41)
                search.Next=Math.Min(search.Next,Day);
            if(danger || low<AnnualWages(t)/100)b.SafeFrom=-1;
            else if(b.SafeFrom<0)b.SafeFrom=Day;
            if(b.Crisis==danger || !danger && (b.SafeFrom<0 || Day-b.SafeFrom<7))return;
            // A receipt can cover the first payroll while the second one is
            // about to enter the 35-day window. Never delay entering protection.
            if(!danger)
            {
                var second=new DateTime(Date.Year,Date.Month,1).AddMonths(2).AddDays(-1);
                if(Accounts[t].LastMonth==Day)second=second.AddDays(1).AddMonths(1).AddDays(-1);
                int days=(second-Date).Days;
                var two=days>35?Project65(t,days).Plan:near;
                if(two.Low-two.Bids<AnnualWages(t)/100)return;
            }
            Changed62(t);
            var s=SnapshotFor62(t);
            b.Crisis=danger;
            if(danger)
            {
                if(a.Course!=Direction62.Recovery)b.BeforeCrisis=a.Course;
                Adopt17(s,Direction62.Recovery,"риск зарплат",s.Cash17.Basis);
                if(!Managed(t))
                {
                    if(Member16(t) && Economy16(Computer232(t),true).Applied)
                        Record17(t,"экономия","снижение расходов на поездки и неоплаченные сборы");
                    ChooseDeals6(t,3);
                    SetPrices6(t,3);
                }
            }
            else
            {
                var next=Recommend62(s,out string why);
                if(b.CutRentals && next!=Direction62.Recovery)next=s.Young>=3?Direction62.Youth:Direction62.Stable;
                else if(b.HoldUntil>Day && b.BeforeCrisis!=Direction62.Recovery)next=b.BeforeCrisis;
                Adopt17(s,next,"покрытие восстановлено",why);
            }
            Recheck17(t);
        }

        bool Room17(Snapshot62 s,Player p,int wage,int fee,Player leaving=null,bool renewal=false)
            =>RoomForTerm18(s,p,wage,fee,0,leaving,renewal);

        bool RoomForTerm18(Snapshot62 s,Player p,int wage,int fee,int years,Player leaving=null,bool renewal=false)
        {
            int t=s.Team;
            if(!Active65 || Nhl82.Is(t) || Managed(t))return true;
            var a=Office62(t);var b=a.Board17;
            bool need=!renewal && s.Roster.Count(x=>x!=leaving && x.Position==p.Position && x.ReturnDay<=Day)<RoleSlots(p.Position);
            int annual=wage>0?wage:p.Wage;
            int net=annual-(leaving?.Wage??(renewal?p.Wage:0));
            if(!need && !renewal && b?.CutRentals==true && p.AgeIn(s.Year)>=28 && (fee>0 || annual>12))return false;
            var plan=s.Cash17;
            bool essential=need && (Keeper42(p) || annual<=(Lower7(t)?5:12));
            if(!CalendarRoom18(s,p,wage,fee,leaving,renewal,essential,years))return false;
            if(net<=0 && fee<=0 && !renewal)return true;
            if(renewal && plan.Calendar!=null &&
                Exposure18(t,plan.Calendar,p,wage,fee,null,true)==0)return true;
            if(!essential && (plan.Danger || b?.Crisis==true))return false;
            if(!essential && plan.Gap>0 && (long)(s.Balance*1e6)<plan.Gap+plan.Buffer && net>0)return false;
            if(renewal)return plan.Low>=plan.Buffer;
            // A full year's net cost plus employer charges is an upper bound
            // on the next 35 days. Only borderline cases need a second projection.
            long bound=Math.Max(0,fee)*Million41+Math.Max(0,net)*Million41*2;
            if(plan.Low>=plan.Buffer+bound)return true;
            var near=Project65(t,35,delta:net*Million41,upFront:Math.Max(0,fee)).Plan;
            return near.Low-near.Bids>=(essential?0:plan.Buffer);
        }

        void Declined17(int t,string id)
        {
            if(Managed(t) || Nhl82.Is(t))return;
            var b=Office62(t).Board17;
            if(b==null)return;
            b.Contacts.RemoveAll(x=>x.Player==id || x.Until<=Day);
            b.Contacts.Add(new Contact17{Player=id,Until=Day+21});
            // Only a live domestic bid has a role and price to carry forward.
            var offer=AgentOffers.FirstOrDefault(x=>x.Club==t && x.PlayerId==id && !x.Cross85);
            if(offer==null || offer.Role<1 || Suspended16(t))return;
            var target=Players.Find(p=>p.Id==id);
            if(target==null || target.Retired || target.Team==t)return;
            var request=b.RequestsV2.Find(q=>q.Player==id && q.Day>=Day-14);
            if(request!=null)AlternativeAfterV2(t,target,request.Slot,offer.Wage,false);
        }

        bool Eligible17(int t,Player p,bool international=false)
        {
            if(Office62(t).Board17?.Contacts.Any(x=>x.Player==p.Id && x.Until>Day)==true ||
                !international && Reserved85(p.Id) || AgentOffers.Any(x=>x.Club==t && x.PlayerId==p.Id))return false;
#if PERF_INDEX1
            if(!PerfStudy1.Indexed)return !Transactions41.AsEnumerable().Reverse().TakeWhile(d=>d.Day>=Day-28)
                .Any(d=>(d.Kind=="обмен" || d.Kind=="переход") &&
                    (d.Seller==t && d.Player==p.Id || d.Buyer==t && d.Other==p.Id));
#endif
            return !Recent21(t,p);
        }

        void Recheck17(int t)
        {
            if(Managed(t) || Nhl82.Is(t))return;
            var a=Office62(t);var b=a.Board17;
            if(b==null)return;
            bool stale(Player p,int role,int wage)
            {
                if(p==null || p.Retired)return true;
                var s=SnapshotFor62(t);
                bool vital=Keeper42(p) && s.Roster.All(q=>!Keeper42(q) || q.ReturnDay>Day);
                return !vital && (b.Crisis || s.Cash17.Danger || b.CutRentals && p.AgeIn(s.Year)>=28 && wage>12 ||
                    role>CredibleRole42(p,t,MarketRating36(t,p)));
            }
            lock(Transactions41)
            {
                foreach(var bid in AgentOffers.Where(x=>x.Club==t && x.Due>=Day).ToArray())
                    if(stale(Players.Find(p=>p.Id==bid.PlayerId),bid.Role,bid.Wage) &&
                        !Vacancy20(t,Players.Find(p=>p.Id==bid.PlayerId),bid.Wage,bid.Years,bid.Cut29) &&
                        !DepthBid29(bid,Players.Find(p=>p.Id==bid.PlayerId)))
                    {
                        AgentOffers.Remove(bid);
                        Declined17(t,bid.PlayerId);
                        Record17(t,"отзыв","изменились возможности клуба или роль",bid.PlayerId);
                    }
                foreach(var bid in InternationalBids85.Where(x=>x.Buyer==t && (x.Approved?x.Due:x.Until)>=Day).ToArray())
                    if(stale(Person85(bid.Player),bid.Role,bid.Wage))
                    {
                        CloseRequest85(bid,"Покупатель отозвал предложение после пересмотра плана.");
                        Record17(t,"отзыв","пересмотр условий",bid.Player);
                    }
            }
        }
    }
}
