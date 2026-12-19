using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HockeyOffice
{
    internal static class Expiry85Checks
    {
        static void Check(bool ok,string context)
        {
            if(!ok)throw new InvalidDataException(context);
        }
        static void Run(Career c,string method)=>
            typeof(Career).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);

        [STAThread] static void Main()
        {
            int n=NhlRules82.Team("DET");
            var c=Career.NewOffice31(n,8531,true);
            var pair=c.Players.Where(x=>x.Team>=0 && !Nhl82.Is(x.Team) && !x.Retired && !x.JuniorRights &&
                !x.Relief && !x.InSystem && x.NhlId82==null && x.AgeIn(2026)>=20 && x.AgeIn(2026)<=22 &&
                c.Draft84.Find(x.Id)!=null && !c.Draft84.Find(x.Id).Held && x.NextWage41==0).Take(2).ToArray();
            foreach(var x in pair)
            {
                var claim=c.Draft84.Find(x.Id);
                claim.Owner=n;claim.Year=2025;claim.End=2027;claim.Basis="draft";claim.Attempts=1;
                claim.Review=claim.Blocked=claim.Ufa=false;claim.Entry=0;
                c.Draft84.Pool.Remove(x.Id);
            }
            var p=pair[0];var r=c.Draft84.Find(p.Id);
            var profile=p.Profile31;
            // Prepare the final day after a Russian contract ran out. Draft exclusivity survives.
            p.Team=p.LocationClub=-1;p.ContractEnd41=2026;p.Years=0;p.Signed=false;
            Check(c.CanNegotiate85(p,NhlRules82.Team("SEA"))!=null,"missing exclusivity");
            var row=c.InternationalRow85(p,n);
            Check(row.CanOffer && row.Entry && row.Fee==0 && row.Wage==10,row.Detail);
            long before=c.AnnualCash82(n);
            var o=Order.Local(c,"intl85",p.Id);
            o.Amount=row.Wage;o.Years=row.Years;o.Role=0;
            var reply=Decision231.Local(c,o);
            Check(reply.Ok,reply.Text);
            c.Day+=2;Run(c,"ResolveAgents");
            var cap=c.CapView82(n).Rows.Single(x=>x.Id==p.Id);
            Check(cap.Reserve && !cap.Active && cap.Charge==0 && cap.Aav==1000000 &&
                c.AnnualCash82(n)-before==850000L && c.Reserve82.Contains(p) && !c.Players.Contains(p) &&
                p.Profile31==profile && r.Entry==2026 && !r.Held && c.People84().Single(x=>x.Id==p.Id)==p,
                "entry contract, reserve salary or identity");
            Console.WriteLine("PASS Russian expiry to ELC, 1M AAV, 85k reserve, no active charge, one ID.");
            int old=pair[1].Team;
            c.Day=(new DateTime(2027,6,2)-Fixture.Start).Days;
            Run(c,"ExpireRights84");
            Check(!c.Draft84.Find(pair[1].Id).Held && pair[1].Team==old,"expiry changed Russian registration");
            Console.WriteLine("PASS rights expire independently of employment.");
            c.Day=(new DateTime(2027,7,1)-Fixture.Start).Days;
            var nhl=c.Players.First(x=>x.Team==n && x.ContractEnd41==2027 && x.NextWage41==0 &&
                !c.NhlPayBook82.Any(a=>a.Id==x.Id && a.Year==2027));
            Run(c,"RenewNhl82");
            Check(nhl.Team==-1 && nhl.LocationClub==-1 && !nhl.Signed && !c.CapView82(n).Rows.Any(x=>x.Id==nhl.Id),
                "expired NHL contract");
            Check(c.CanNegotiate85(nhl,14)==null && c.InternationalRow85(nhl,14).Fee==0,"NHL free agency abroad");
            Console.WriteLine("PASS NHL expiry to free agency, zero release fee and no old charge.");
        }
    }
}
