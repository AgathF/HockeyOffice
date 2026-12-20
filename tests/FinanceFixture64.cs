using System.Linq;

namespace HockeyOffice
{
    // Test setup only. Use with a fresh career in the isolated RC6 study.
    internal static class FinanceFixture64
    {
        internal static void Prepare(Career c)
        {
            int t=c.Club;
            if(!c.StaffDeals.Any(d=>d.Club==t && d.Role==5 && d.Until>c.Day))
            {
                c.StaffDeals.RemoveAll(d=>d.Club==t && d.Role==5 && d.Until<=c.Day);
                var adviser=Career.Candidates.First(x=>x.Role==5 && !c.StaffDeals.Any(d=>d.Name==x.Name && d.Until>c.Day));
                c.StaffDeals.Add(new StaffContract { Club=t,Name=adviser.Name,Role=5,Until=c.Day+365,Salary=adviser.Price });
            }
            c.Cash[t]=c.Accounts[t].LastCash=-12;
            c.Accounts[t].Remainder=0;
        }
    }
}
