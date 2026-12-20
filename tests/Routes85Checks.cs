using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    // Prepared calendar dates. No matches, network transport or season loop.
    internal static class Routes85Checks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("G85 routes: "+detail);
        }

        static void Space(Career c,int team)
        {
            if(c.Players.Count(x=>x.Team==team)<23)return;
            var options=c.Players.Where(x=>x.Team==team).OrderBy(x=>x.Overall).ToArray();
            Check(options.Any(p=>c.CapOrder82("send",p.Id)==null),"NHL roster");
        }

        internal static void Transfer(Career c,Player p,int buyer)
        {
            int from=p.Team;
            var row=c.InternationalRow85(p,buyer);
            Check(row.CanOffer,row.Detail);
            c.AsManager(buyer,()=>{
                var o=Order.Local(c,"intl85",p.Id);
                o.Amount=row.Wage;o.Years=row.Years;o.Role=row.Role;o.Fee=row.Fee;
                var reply=c.InternationalDecision85(o);
                Check(reply.Ok,reply.Text);
            });
            c.AsManager(from,()=>{
                var b=c.InternationalBids85.Single(x=>x.Buyer==buyer && x.Player==p.Id);
                var reply=c.InternationalDecision85(Order.Local(c,"accept85",b.Id));
                Check(reply.Ok,reply.Text);
            });
            Check(p.Team==from && c.InternationalBids85.Single().Due==c.Day+2,"premature release");
            c.Day+=2;
            c.ResolveInternational85();
            Check(p.Team==buyer && p.LocationClub==buyer && p.Signed && !p.InSystem &&
                c.Players.Contains(p) && c.People84().Single(q=>q.Id==p.Id)==p && c.InternationalBids85.Count==0,
                "registration or identity");
            Console.WriteLine("PASS {0}: {1} -> {2}, wage {3}, fee {4} million RUB.",
                p.Name,Hockey.Clubs[from],Hockey.Clubs[buyer],Nhl82.Is(buyer)?NhlRules82.Usd(p.Wage*100000L):p.Wage+" million RUB",row.Fee);
        }

        static void Lower(string path)
        {
            int v=Registry7.Slot(105),n=NhlRules82.Team("DET");
            var people=CoopChecks.People(2);
            people[0].Club=v;people[1].Club=n;
            using(var session=Session.Create(path,2,false,people,8515))
            {
                var c=session.Model;
                Check(c.Lower7(v) && !session.Lan,"VHL host");
                c.AsManager(n,()=>Space(c,n));
                var p=c.Players.Where(x=>x.Team==v && !x.Retired && x.Position!="Вратарь" &&
                        x.ReturnDay<=c.Day && !c.IsForeign(x) && x.AgeIn(2026)>=22)
                    .OrderBy(x=>x.AgeIn(2026)).ThenBy(x=>x.Wage)
                    .First(x=>{
                        var r=c.InternationalRow85(x,n);
                        return r.CanOffer && !r.Entry &&
                            c.CanClose85(x,n,r.Fee,r.Wage,r.Years,r.Role,false,c.Date.AddDays(2))==null;
                    });
                var profile=p.Profile31;
                int before=c.Players.Count(x=>x.Team==v);
                Transfer(c,p,n);
                Check(!c.Eligible73(v).Contains(p) && c.Players.Count(x=>x.Team==v)==before-1,"lingering VHL registration");
                Check(c.CanNegotiate85(p,v)!=null,"early return");
                c.Day+=28;
                var foreign=c.Players.Concat(c.Reserve82).First(x=>Nhl82.Is(x.Team) && x.Position=="Вратарь" &&
                    c.IsForeign(x) && c.InternationalRow85(x,v).Detail.Contains("легионер"));
                var request=c.InternationalRow85(foreign,v);
                Check(!request.CanOffer && !request.CanRights && request.Wage==0 && request.Fee==0 &&
                    MarketRow85.Issue36(request).Contains("легионер"),"restricted terms disclosed");
                // Try a syntactically valid offer despite the disabled editor. Host must reject it as well.
                var stop=c.CanClose85(foreign,v,0,10,2,1,false,c.Date.AddDays(2));
                Check(stop!=null && stop.Contains("легионер"),"foreign goaltender quota: "+stop);
                Check(c.Registration73(v,p)==null,"no place in VHL");
                Transfer(c,p,v);
                Check(p.Profile31==profile && c.Eligible73(v).Contains(p) && c.Players.Count(x=>x.Team==v)==before &&
                    c.CapView82(n).Rows.All(r=>r.Id!=p.Id) && c.Room.Transfers.Count(x=>x.Player==p.Id)==2,"VHL return");
                Console.WriteLine("PASS VHL foreign goalie rejected, prior NHL contract gone, single profile and roster.");
            }
        }

        static void Computer()
        {
            var c=Career.NewOffice31(14,8516,true);
            // Give an AI office a real vacancy by demoting an eligible depth player.
            int det=NhlRules82.Team("DET");
            int original=c.Club;
            c.Club=det;
            try { Space(c,det); }
            finally { c.Club=original; }
            int period=59-c.Office62(det).Manager.Activity/4;
            int search=(period-17*det%period)%period;
            foreach(int day in Enumerable.Range(0,11).Concat(new[]{search}).Distinct().OrderBy(x=>x))
            {
                c.Day=day;c.InternationalAi85();
                foreach(var b in c.InternationalBids85.Where(x=>x.Created==day))
                    Console.WriteLine("AI day {0} {1} -> {2}, {3}, {4}",day,Hockey.Clubs[b.Buyer],Hockey.Clubs[b.Seller],
                        c.FindPro(b.Player).Name,b.Rights?"rights":"contract, wage "+b.Wage+", limit "+c.Cap73(b.Buyer)+
                        (c.Reserve82.Contains(c.FindPro(b.Player))?", reserve":", active"));
                foreach(var a in c.AgentOffers.Where(x=>x.Cross85 && x.Due==day+2))
                    Console.WriteLine("AI day {0} {1}, free agent {2}",day,Hockey.Clubs[a.Club],c.FindPro(a.PlayerId).Name);
                if(c.InternationalBids85.Any(x=>Nhl82.Is(x.Buyer)) && c.InternationalBids85.Any(x=>!Nhl82.Is(x.Buyer)))break;
            }
            Check((c.InternationalBids85.Count>0 || c.AgentOffers.Any(x=>x.Cross85)) &&
                c.InternationalBids85.All(x=>!c.Managed(x.Buyer)) && c.AgentOffers.Where(x=>x.Cross85).All(x=>!c.Managed(x.Club)),
                "computer activity");
        }

        [STAThread] static void Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"routes85-"+Guid.NewGuid().ToString("N"))).FullName;
            string path=Path.Combine(root,"routes.hcoop");
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try {Lower(path);Computer();}
            finally
            {
                File.Delete(path);File.Delete(path+".bak");
                if(!Directory.EnumerateFileSystemEntries(root).Any())Directory.Delete(root);
            }
        }
    }
}
