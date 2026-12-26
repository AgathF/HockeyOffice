using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Price both directions in their own ledgers, at proposal and again
        // after earlier registrations. Replace this bid's hold, never stack it.
        bool PackageRoom18(int t,LeagueBid24 b,Player[] given,Leg24[] terms,Player[] incoming,
            int fee,bool needed)
        {
            if(!Active65 || Managed(t) || Nhl82.Is(t))return true;
            var cal=LeagueBids24.Contains(b)?Calendar18(t,b):SnapshotFor62(t).Cash17.Calendar;
            if(cal==null)return true;
            // Conditional on the entire registration, the fee settles simultaneously.
            // No expected sale proceeds are carried into unrelated decisions.
            long charge=fee*Million41;
            long cost=charge;
            long near=charge;
            foreach(var s in cal.Sheets)
            {
                long change=-s.Vacancies;
                int[] holes=(int[])s.Missing.Clone();
                foreach(var p in given)
                {
                    if(p.ContractEnd41+p.NextTerm41<=s.Year)continue;
                    change-=Rate18(p,s.Year);
                    if(!p.InSystem && p.ReturnDay<=Math.Max(Day,s.Start))holes[Side18(p.Position)]++;
                }
                for(int i=0;i<terms.Length;i++)
                {
                    if(FinanceYear41+terms[i].Years<=s.Year)continue;
                    change+=terms[i].Wage*Million41;
                    holes[Side18(incoming[i].Position)]--;
                }
                change+=holes.Sum(x=>Math.Max(0,x))*3*Million41;
                if(LowerSoon18(t) && s.Year==SeasonYear+1 && change>0 &&
                   s.Planned+change>LowerLimit14(t)*Million41)return false;
                cost+=Hold18(t,cal,s,change);
                int days=Math.Max(0,Math.Min(s.Start+s.Days,Day+36)-Math.Max(Day,s.Start));
                long part=(Math.Max(0,change)*days+s.Days-1)/s.Days;
                near+=part+(part*Terms65.All[t].Bps+9999)/10000;
            }
            if(cost<=cal.Free)return true;
            // A real shortfall in the legal line-up has priority over extra
            // depth. Keep the 35-day wages, other bids and farm payments intact.
            return needed && Accounts[t].Unpaid73==0 && near<=cal.Low35 && near<=Available14(t);
        }

        bool RosterRoom18(int t,Player p,int wage,int years,bool needed)
        {
            if(!Active65 || Managed(t) || Nhl82.Is(t))return true;
            var cal=SnapshotFor62(t).Cash17.Calendar;
            if(cal==null || Exposure18(t,cal,p,wage,0,null,false,years)<=cal.Free)return true;
            if(!needed || Accounts[t].Unpaid73>0)return false;
            long extra=Math.Max(0,Added18(t,cal.Sheets[0],p,wage,null,false,years));
            long near=(extra*36+364)/365;
            return near+(near*Terms65.All[t].Bps+9999)/10000<=cal.Low35;
        }
    }
}
