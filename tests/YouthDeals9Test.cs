using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class YouthDeals9Test
    {
        [STAThread] static void Main()
        {
            string root=Directory.CreateDirectory("artifacts/qa9-deals-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            var c=Career.New(0,5126,true);
            c.TestDeals9(Path.Combine(root,"bid.xml"));
        }
    }
    public partial class Career
    {
        internal void TestDeals9(string slot)
        {
            void Check(bool ok,string s){if(!ok)throw new Exception(s);}
            var kids=Youth41.Where(p=>p.Team<0 && p.AgeIn(SeasonYear)>=18 && p.Registered9 && YouthDepth9(p) &&
                ConsentYouth9(Club,p) && CanRegister(Club,p) && YouthIssue9(p,"youthBid")==null).ToArray();
            Console.WriteLine(Date+" candidates "+kids.Length);
            var rival=Khl7().First(t=>t!=Club && YIssue9(t,kids.First(),"youthBid")==null);
            var kid=kids.First(p=>!ConsentYouth9(rival,p));
            var bid=Order.Local(this,"youthBid",kid.Id);
            var ans=Decision231.Local(this,bid);
            Check(ans.Ok,ans.Text);
            Check(!Decision231.Local(this,bid).Ok,"duplicate bid");
            Check(YDecision9(rival,kid.Id,"youthBid").Ok && YouthOffers9.Count==2,"two bids");
            Saves.Write(this,slot);
            var c=Saves.Read(slot);
            int team=Club;
            var z=c.ScoutTarget36(kid.Id);
            long start=c.Money(team),other=c.Money(rival),fee=YouthCost9(kid)*Million41;
            Check(z.Team<0 && c.YouthOffers9.Count==2,"before");
            c.Day++;
            c.YouthDayMarket9();
            Check(z.Owner9==team && z.Team<0 && c.Youth41.Contains(z) && c.YouthOffers9.Count==0,"rights");
            Check(start-c.Money(team)==fee && other==c.Money(rival),"sum");
            c.YouthDayMarket9();
            Check(start-c.Money(team)==fee && !Decision231.Local(c,bid).Ok && !c.YDecision9(team,z.Id,"youthSign").Ok,"repeat");
            c.Day++;
            int n=c.Transactions41.Count;
            var sign=Order.Local(c,"youthSign",z.Id);
            long bonus=c.TutorPay9(z,3,c.YouthYears9(z));
            var claim=c.Draft84.Find(z.Id);
            ans=Decision231.Local(c,sign);
            Check(ans.Ok,ans.Text);
            Check(!Decision231.Local(c,sign).Ok && z.Team==team && z.Signed && !z.JuniorRights && z.PaidCoaches9 &&
                c.Players.Contains(z) && c.Everyone31().Count(q=>q.Id==z.Id)==1 && c.Transactions41.Count==n+1 &&
                start-c.Money(team)==fee+bonus && c.Draft84.Find(z.Id)==claim,"first contract");
            c.Validate65();
            Console.WriteLine("PASS 2 bids, save, one acquisition, one first contract, fee="+fee+", tutors="+bonus);
            Day=August(2026)+200;
            Check(!YDecision9(team,kids.Last().Id,"youthBid").Ok,"window");
        }
    }
}
