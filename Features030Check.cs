using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        internal static void Check030(){
            var c=Career.New(21);var b=c.Accounts[21];
            Expect(ClubProfile.All.Length==Hockey.Clubs.Length,"profile for each participant");
            long opening=c.Money(21);
            for(int j=0;j<4;j++)c.Invest(j);
            Expect(c.Money(21)==opening && b.Work==-1 && !c.EventAllowed(21),"tenant cannot build or rent out the property");
            c.SignLease(1);c.SignLease(2);
            Expect(b.Lease==1 && c.MatchRent(21)<c.MatchRent(21,0) && c.Share(21)>c.Share(21,0),"lease term fixed");
            c.ContractPartner(21,1);c.ContractPartner(21,2);
            Expect(b.ThroughSeason==2028 && b.Agreement==1,"three year sponsor");
            var quote=c.Outlook(1);
            Expect(quote.Length==9 && c.Money(21)==opening && b.Journal.Count==0,"forecast is read only");
            c.Invest(4);c.Invest(4);
            Expect(b.Work==4 && b.Shops==0 && b.Journal.Count==1,"one construction invoice");
            c.Borrow();c.Borrow();
            Expect(b.Debt==120000000L && b.Journal.Count==2,"no concurrent loans");
            quote=c.Outlook(1);
            for(int day=1;day<=30;day++)c.Advance();
            Expect(b.Journal.Count(x=>x.Camp>0)==1 && b.Shops==1 && b.Work==-1,"camp and project completion");
            Expect(b.Debt==115000000 && b.Journal.Sum(x=>x.Interest)==1200000,"credit first payment");
            Expect(b.PassCount>0 && b.Journal.Count(x=>x.Passes>0)==1,"passes paid once");
            Expect(Math.Abs(quote[8]-quote[2]+b.Journal.Sum(x=>x.Passes)-c.Money(21))<=2,"preseason plan reconciles");
            int count=b.Journal.Count;c.FinanceDay();c.IssuePasses(21);
            Expect(b.Journal.Count==count,"daily jobs idempotent");
            var g=c.Gate(21,1,40,1,false);
            var zero=c.Gate(21,1,40,1,false,null,0);
            Expect(zero.Tickets==0 && zero.Crowd==b.PassCount && g.Crowd<=g.Capacity,"reserved seats not resold");
            Expect(c.Gate(21,1,40,2,false,null,0).Crowd==0,"regular pass excluded from playoffs");
            var game=new PeriodGame{Day=40,Home=21,Away=1,Stage=1,Period=3};
            long landlord=c.Money(0),tenant=c.Money(21);
            c.Day=40;c.SettleGate(game);c.SettleGate(game);
            Expect(c.Money(21)-tenant==g.Net && c.Accounts[0].Journal.Last().Events==g.Rent+g.Settlement
                && c.Money(0)>landlord,"tenant and operator settle once");
            c.DistributeFund();c.DistributeFund();
            Expect(c.Accounts.Sum(a=>a.Journal.Sum(e=>e.League))==Career.LeagueFund,"league pool conserved to one ruble");
            foreach(int i in Hockey.Teams){
                c.Reconcile(i);
                Expect(c.Money(i)==c.Accounts[i].OpeningMillions*Career.Million+c.Accounts[i].Journal.Sum(e=>e.Net),"club cash reconciled");
            }
            string file=Path.GetTempFileName();
            try{
                Saves.Write(c,file);var copy=Saves.Read(file);var saved=copy.Accounts[21];
                Expect(saved.Debt==b.Debt && saved.PassCount==b.PassCount && saved.Lease==1 &&
                    saved.ThroughSeason==2028 && copy.Money(21)==c.Money(21),"business state persists");
            }finally{File.Delete(file);}
            Console.WriteLine("0.30: leases, partners, pricing, debt, construction, forecast, payroll, revenue sharing and saves passed.");
        }
    }
}
