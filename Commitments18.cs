using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Reprice a change against one snapshot. Expiring pay has no offset in
        // the next year. A departure may create a vacancy at a different position.
        long Added18(int t,Payroll18 sheet,Player add,int wage,Player drop,bool renewal,int years=0)
        {
            int from=renewal?add.ContractEnd41:FinanceYear41;
            bool joins=sheet.Year>=from && (years>0?sheet.Year<from+years:
                wage>0 || add.ContractEnd41+add.NextTerm41>sheet.Year);
            bool leaves=drop!=null && drop.ContractEnd41+drop.NextTerm41>sheet.Year;
            long change=joins?(wage>0?wage*Million41:Rate18(add,sheet.Year)):0;
            if(leaves)change-=Rate18(drop,sheet.Year);
            long missing=0;
            for(int j=0;j<3;j++)
            {
                int n=sheet.Missing[j];
                if(joins && Side18(add.Position)==j && add.ReturnDay<=Math.Max(sheet.Start,Day))n--;
                if(leaves && !drop.InSystem && Side18(drop.Position)==j && drop.ReturnDay<=Math.Max(sheet.Start,Day))n++;
                missing+=Math.Max(0,n)*3*Million41;
            }
            return sheet.Signed+sheet.Offers+change+missing-sheet.Planned;
        }

        long Exposure18(int t,CashCalendar18 cal,Player add,int wage,int fee,Player drop,bool renewal,int years=0)
        {
            long cost=Math.Max(0,fee)*Million41;
            foreach(var s in cal.Sheets)
            {
                long increase=Added18(t,s,add,wage,drop,renewal,years);
                cost+=Hold18(t,cal,s,increase);
            }
            return cost;
        }

        long Hold18(int t,CashCalendar18 cal,Payroll18 s,long increase)
        {
            // No advance spending of wage savings due in a later month.
            if(increase<=0)return 0;
            int days=Math.Min(cal.Until+1,s.Start+s.Days)-Math.Max(Day+(LastAccrual41>=Day?1:0),s.Start);
            long part=(increase*Math.Max(0,days)+s.Days-1)/s.Days;
            return part+(part*Terms65.All[t].Bps+9999)/10000;
        }

        // Two different wing roles can share the last missing forward. Rebuild
        // the residual positional reserve once for the whole proposed portfolio.
        bool PairRoom18(int t,CashCalendar18 cal,LegV2 a,LegV2 b)
        {
            long cost=(a.Fee+b.Fee)*Million41;
            for(int i=0;i<cal.Sheets.Count;i++)
            {
                var s=cal.Sheets[i];
                long pay(LegV2 leg)
                {
                    var m=leg.Move;
                    if(m.Kind=="вызов" && !m.Add.JuniorRights)return i==0?(long)(leg.Payroll*Million41):0;
                    long wage=m.Wage>0?m.Wage*Million41:m.Kind=="выпуск" || m.Add.JuniorRights?3*Million41:Rate18(m.Add,s.Year);
                    return leg.Fill[i]*wage-(leg.Leave[i]>0?Rate18(m.Give,s.Year):0);
                }
                int holes(LegV2 leg,int j)=>(leg.Leave[i]>0 && Side18(leg.Move.Give.Position)==j?1:0)-
                    (leg.Fill[i]>0 && Side18(leg.Move.Add.Position)==j && leg.Move.Add.ReturnDay<=Math.Max(Day,s.Start)?1:0);
                long delta=pay(a)+pay(b)-s.Vacancies;
                for(int j=0;j<3;j++)
                    delta+=Math.Max(0,s.Missing[j]+holes(a,j)+holes(b,j))*3*Million41;
                cost+=Hold18(t,cal,s,delta);
            }
            return cost<=cal.Free;
        }

        bool CalendarRoom18(Snapshot62 s,Player p,int wage,int fee,Player leaving,bool renewal,bool essential,int years=0)
        {
            int t=s.Team;
            var cal=s.Cash17.Calendar;
            if(cal==null)return true;
            if(renewal && Dynamic7 && Review7Now?.Plan!=null && p.ContractEnd41==SeasonYear+1)
            {
                var field=Review7Now.Plan;
                if(field.Paused16.Contains(t))return false;
                var future=cal.Sheets.Last();
                if(field.V.Contains(t) && future.Planned+Added18(t,future,p,wage,null,true)>LowerLimit14(t)*Million41)
                    return false;
            }
            long exposure=Exposure18(t,cal,p,wage,fee,leaving,renewal,years);
            if(exposure==0)return true;
            if(essential && fee==0 && leaving==null)return true;
            if(exposure>cal.Free)return false;
            return cal.Free-exposure>=s.Cash17.Buffer || essential;
        }

        // At the rollover all remaining expiring contracts are still in the
        // roster. Compare actual renewal asks; never assume a free replacement.
        bool SummerRoom18(int t,Player p,int cost,int kept,Player[] candidates)
        {
            if(!Active65 || Managed(t) || Suspended16(t))return true;
            var cal=Calendar18(t);
            var sheet=cal.Sheets[0];
            bool required=kept<MinimumSide15(p.Position);
            long delta=Added18(t,sheet,p,cost,null,true);
            // A June salary matures before the registration check. Keeping an
            // optional veteran toward the floor must still cover the first cheque.
            long june=Math.Max(0,delta)*30/sheet.Days;
            bool covered=cal.Low35>=june+june*Terms65.All[t].Bps/10000;
            bool towardFloor=sheet.FloorBudget>0 && sheet.Planned+delta<=sheet.FloorBudget;
            if(towardFloor && covered)return true;
            if(!required && !covered && cost>(Lower7(t)?5:12))return false;
            if(required && cost>(Lower7(t)?5:12) && cal.Short>0)
            {
                int need=MinimumSide15(p.Position)-kept;
                int cheaper=0;
                foreach(var q in candidates)
                {
                    if(q==p || q.Team!=t || q.Position!=p.Position || q.InSystem || q.ReturnDay>Day ||
                        q.ContractEnd41>FinanceYear41 || q.Morale<15 || q.Cooldown41>Day || Reserved85(q.Id) || Refuses42(q))continue;
                    if(Keeper42(q) && (Lower7(t) || LowerSoon18(t)) && !LowerKeeper18(t,q))continue;
                    int years=Term62(t,q);
                    int ask=RenewalAsk41(q,years,RenewalRole64(q));
                    if(ask>=cost || ask>FutureRoom41(q,years))continue;
                    if(++cheaper>=need)return false;
                }
            }
            if(required)return true;
            // Spending below the KHL registration target can avoid a later
            // purchase and reduce exposure to the annual floor charge.
            if(delta==0 || towardFloor)return true;
            return Exposure18(t,cal,p,cost,0,null,true)<=cal.Free;
        }

        internal string Risk18(int t,CashCalendar18 cal)
        {
            string when=cal.First<0?"Покрыто до "+DateOf(cal.Until):
                DateOf(cal.First)+" · "+cal.Risk.What+" · "+ClubMoney86.Amount(t,-cal.Risk.Net);
            return when+". Минимум "+ClubMoney86.Amount(t,cal.Low)+" на "+DateOf(cal.LowDay)+
                ". Резерв "+ClubMoney86.Amount(t,cal.Reserve)+". Свободно "+ClubMoney86.Amount(t,cal.Free)+".";
        }
    }
}
