using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace HockeyOffice
{
    // Prepared dates only. Local Session calls exercise the same authority and
    // receipt checks as ManagerDesk, with no transport and no season simulation.
    internal static class International85Checks
    {
        const int Russia=14;
        static int Detroit=>NhlRules82.Team("DET");
        static int Seattle=>NhlRules82.Team("SEA");

        static void Check(bool ok,string context)
        {
            if(!ok)throw new InvalidDataException("G85: "+context);
        }

        static void Run(Career c,string method)=>
            typeof(Career).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,null);

        static string Stamp(Player p)=>string.Join("|",p.Id,p.Overall,p.Ceiling,p.Room343,p.ReturnDay,
            p.InjuryRisk,p.Progress33?.SecondsK,p.Progress33?.SecondsN84,Convert.ToBase64String(p.Profile31.Points));

        static string Contract(Player p)=>string.Join("|",p.Id,p.Team,p.LocationClub,p.Wage,p.Years,p.Signed,
            p.ContractStartSeason,p.ContractEnd41,p.TwoWay,p.AffiliateId,p.Role);

        static Order Terms(Order o,MarketRow85 row,int wage)
        {
            o.Amount=wage;o.Years=row.Years;o.Role=row.Role;o.Fee=row.Fee;
            return o;
        }

        static void Space(Career c,int team)
        {
            c.AsManager(team,()=>{
                if(c.Players.Count(p=>p.Team==team)<23)return;
                var candidates=c.Players.Where(p=>p.Team==team).OrderBy(p=>p.Overall).ToArray();
                Check(candidates.Any(p=>c.CapOrder82("send",p.Id)==null),"no reserve slot");
            });
        }

        static void Local()
        {
            var c=Career.NewOffice31(Detroit,8501,true);
            Space(c,Detroit);
            var desk=Projection.International85(c,c.Club);
            Check(desk!=null && desk.Nhl && c.Date==new DateTime(2026,8,1) &&
                Projection.International85(c,Seattle)==null,"local projection scope");
            var row=desk.Players.First(x=>x.CanOffer && !x.Entry && c.FindPro(x.Id)?.Team<0);
            var bad=Terms(Order.Local(c,"intl85",row.Id),row,row.Wage);
            bad.Fee=-1;
            Check(!Decision231.Local(c,bad).Ok && !c.AgentOffers.Any(x=>x.PlayerId==row.Id),"negative compensation");
            var proposal=Terms(Order.Local(c,"intl85",row.Id),row,Math.Max(15,row.Wage));
            var sent=Decision231.Local(c,proposal);
            Check(sent.Ok && Decision231.Local(c,proposal).Repeat &&
                c.AgentOffers.Single(o=>o.PlayerId==row.Id).Due==c.Day+2,"local bid and repeat: "+sent.Text);
            var pending=c.InternationalDesk85().Inbox.Single(x=>x.Id==row.Id);
            Check(pending.CanCancel && Decision231.Local(c,Order.Local(c,"cancel85",pending.Ref)).Ok &&
                !c.AgentOffers.Any(x=>x.PlayerId==row.Id) && c.FindPro(row.Id).Team<0,"withdraw without a signing");
            Console.WriteLine("PASS single-player order, repeat, withdrawal, negative fee and private desk.");
        }

        // Create one known holder, rather than relying on any estimated holder
        // of a historical pick. The player still works for the Russian club.
        static void Rights(Session s,Authority buyer,Authority holder)
        {
            var c=s.Model;
            var p=c.Players.First(x=>x.Team>=0 && !Nhl82.Is(x.Team) && !x.Retired && !x.JuniorRights &&
                !x.Relief && !x.InSystem && x.NhlId82==null && x.AgeIn(2026)>=20 && x.AgeIn(2026)<=22 &&
                c.Draft84.Find(x.Id)!=null && !c.Draft84.Find(x.Id).Held);
            var r=c.Draft84.Find(p.Id);
            r.Owner=Seattle;r.Year=2025;r.End=2029;r.Basis="draft";r.Attempts=1;
            r.Review=r.Blocked=r.Ufa=false;r.Entry=0;
            c.Draft84.Pool.Remove(p.Id);
            var before=Contract(p);
            var view=CoopChecks.See(s,buyer);
            var row=view.International85.Players.Single(x=>x.Id==p.Id);
            Check(row.CanRights && !row.CanOffer && !string.IsNullOrEmpty(row.Detail),"rights gate: "+row.Detail);
            CoopChecks.Send(s,buyer,Terms(Order.Make(view,"intl85",p.Id),row,15),false);
            var offer=Order.Make(view,"rights85",p.Id);
            offer.Fee=Math.Max(1,row.Fee);
            CoopChecks.Send(s,buyer,offer);
            var other=CoopChecks.See(s,holder);
            var review=other.International85.Inbox.Single(x=>x.Id==p.Id);
            Check(review.CanAccept && r.Owner==Seattle && Contract(p)==before,"request does not move rights");
            CoopChecks.Send(s,holder,Order.Make(other,"accept85",review.Ref));
            c.Day+=2;c.ResolveInternational85();
            Check(r.Owner==Detroit && r.End==2029 && Contract(p)==before &&
                c.People84().Single(x=>x.Id==p.Id)==p && !c.Room.Transfers.Any(x=>x.Player==p.Id),
                "rights only, without modifying term, employer, registration or contract");
            Console.WriteLine("PASS exclusive rights only: {0}, SEA -> DET, original registration intact.",p.Name);
        }

        static void Rollback(string path,string id)
        {
            // Check final solvency on a separate copy of the pending transaction.
            var c=Saves.Read(path);
            var p=c.FindPro(id);
            string prior=Contract(p);
            c.Cash[Detroit]=0;c.Accounts[Detroit].Remainder=0;
            long seller=c.Money(Russia);
            c.Day+=2;c.ResolveInternational85();
            Check(Contract(p)==prior && c.Money(Detroit)==0 && c.Money(Russia)==seller &&
                !c.Room.Transfers.Any(t=>t.Player==id) && !c.Transactions41.Any(d=>d.Player==id) &&
                c.InternationalBids85.Count==0,"final budget failure left partial changes");
        }

        static void Mixed(string path)
        {
            var people=CoopChecks.People(4);
            people[0].Club=Russia;people[1].Club=Detroit;people[2].Club=Seattle;people[3].Club=Registry7.Lower.First();
            Order proposal;
            string id,prior,profile;
            using(var s=Session.Create(path,4,false,people,8502))
            {
                var c=s.Model;
                var seller=s.Enter(0,people[0].Pin);var buyer=s.Enter(1,people[1].Pin);
                var third=s.Enter(2,people[2].Pin);var lower=s.Enter(3,people[3].Pin);
                Space(c,Detroit);Space(c,Seattle);
                Rights(s,buyer,third);
                var v=CoopChecks.See(s,buyer);
                var json=Wire.Json().Serialize(v);
                Check(!s.Lan && Encoding.UTF8.GetByteCount(json)<Wire.Limit &&
                    !new[]{"Profile31","Origin341","NhlPayBook82","Ceiling","RatingId","August82","BargainingSeed"}
                    .Any(json.Contains),"private model or oversized overview");
                var candidate=(from r in v.International85.Players
                               join x in c.Players on r.Id equals x.Id
                               where r.CanOffer && !r.Entry && x.Team==Russia && !c.IsForeign(x) &&
                                   x.AgeIn(2026)>=25 && x.Position!="Вратарь" && x.ReturnDay<=c.Day
                               orderby r.Wage, x.Wage, x.Id
                               select new{row=r,player=x}).First();
                var p=candidate.player;var row=candidate.row;
                id=p.Id;prior=Contract(p);profile=Stamp(p);
                proposal=Terms(Order.Make(v,"intl85",id),row,Math.Max(13,row.Wage));
                proposal.Fee=Math.Max(1,row.Fee);
                CoopChecks.Send(s,seller,proposal,false);
                var stale=Terms(Order.Make(v,"intl85",id),row,proposal.Amount);
                stale.Revision++;
                CoopChecks.Send(s,buyer,stale,false);
                CoopChecks.Send(s,buyer,proposal);
                Check(Contract(p)==prior && c.InternationalBids85.Count==1 &&
                    !CoopChecks.See(s,lower).International85.Inbox.Any(x=>x.Id==id),
                    "pending terms stay private, no one-click exit");
            }
            using(var s=Session.Load(path))
            {
                var c=s.Model;
                var seller=s.Enter(0,people[0].Pin);var buyer=s.Enter(1,people[1].Pin);
                var outsider=s.Enter(2,people[2].Pin);
                var p=c.People84().Single(x=>x.Id==id);
                Check(CoopChecks.Send(s,buyer,proposal).Repeat && c.InternationalBids85.Count==1 &&
                    Contract(p)==prior && Stamp(p)==profile,"pending bid survives reload exactly once");
                var v=CoopChecks.See(s,seller);
                var request=v.International85.Inbox.Single(x=>x.Id==id);
                Check(request.CanAccept,"seller may release");
                CoopChecks.Send(s,outsider,CoopChecks.Act(s,outsider,"accept85",request.Ref),false);
                var accept=Order.Make(v,"accept85",request.Ref);
                CoopChecks.Send(s,seller,accept);
                Check(CoopChecks.Send(s,seller,accept).Repeat && Contract(p)==prior,"consent is not registration");
                Rollback(path,id);
                long rub=c.Money(Russia),usd=c.Money(Detroit),salary=c.AnnualCash82(Detroit);
                c.Day++;c.ResolveInternational85();
                Check(Contract(p)==prior && c.Money(Russia)==rub && c.Money(Detroit)==usd,"first day unchanged");
                c.Day++;c.ResolveInternational85();c.ResolveInternational85();
                Check(p.Team==Detroit && p.LocationClub==Detroit && p.Signed && !p.InSystem &&
                    p.TermsG41.Currency=="USD" && c.People84().Single(x=>x.Id==id)==p && Stamp(p)==profile &&
                    c.Room.Transfers.Count(t=>t.Player==id)==1 && c.InternationalBids85.Count==0,"registered once in NHL");
                var rate=c.CapView82(Detroit).Rows.Single(x=>x.Id==id);
                Check(rate.Active && rate.Aav==proposal.Amount*100000L && rate.Charge==rate.Aav &&
                    c.AnnualCash82(Detroit)==salary+rate.Cash*10 &&
                    c.Money(Russia)-rub==proposal.Fee*1000000L && usd-c.Money(Detroit)==proposal.Fee*100000L,
                    "single compensation in two currencies, salary and AAV");
                Run(c,"AccrueEconomy41");
                long posted=c.Accounts[Detroit].Accrued;
                Run(c,"AccrueEconomy41");
                Check(c.Accounts[Detroit].Accrued==posted && !c.SeasonPay41.Any(x=>x.Player==id && x.LastDay==c.Day),
                    "no same-day salary duplication");
                Check(!c.InternationalDesk85().Players.Any(x=>x.Id==id && x.CanOffer),"immediate resale blocked");
                Console.WriteLine("PASS {0}: {1} -> DET, fee {2} million RUB, AAV {3} USD. Reload, authority, rollback, one payment.",
                    p.Name,Hockey.Clubs[Russia],proposal.Fee,rate.Aav);

                c.Day+=28;
                var back=CoopChecks.See(s,seller);
                var row=back.International85.Players.Single(x=>x.Id==id);
                Check(row.CanOffer,"return negotiations: "+row.Detail);
                var offer=Terms(Order.Make(back,"intl85",id),row,Math.Max(150,row.Wage));
                CoopChecks.Send(s,seller,offer);
                var response=CoopChecks.See(s,buyer);
                var release=response.International85.Inbox.Single(x=>x.Id==id && x.CanAccept);
                CoopChecks.Send(s,buyer,Order.Make(response,"accept85",release.Ref));
                c.Day+=2;c.ResolveInternational85();c.ResolveInternational85();
                Check(p.Team==Russia && p.LocationClub==Russia && p.Signed && p.Wage==offer.Amount &&
                    c.People84().Single(x=>x.Id==id)==p && Stamp(p)==profile &&
                    !c.CapView82(Detroit).Rows.Any(x=>x.Id==id) && c.AnnualCash82(Detroit)==salary &&
                    c.Room.Transfers.Count(t=>t.Player==id)==2,"return, single identity, no former NHL salary");
                Saves.Write(c,path);
                Console.WriteLine("PASS DET -> {0}, {1} million RUB, same profile and one live contract.",Hockey.Clubs[Russia],p.Wage);
            }
            var restored=Saves.Read(path);
            Check(restored.People84().Single(p=>p.Id==id).Team==Russia && Stamp(restored.FindPro(id))==profile &&
                restored.InternationalBids85.Count==0,"round trip reload");
        }

        static int Contest(string path,bool reverse)
        {
            var c=Saves.Read(path);
            InternationalView85 Desk(int t)
            {
                InternationalView85 desk=null;
                c.AsManager(t,()=>desk=c.InternationalDesk85());
                return desk;
            }
            var det=Desk(Detroit);var sea=Desk(Seattle);
            var pair=(from a in det.Players join b in sea.Players on a.Id equals b.Id
                      where a.CanOffer && b.CanOffer && !a.Entry && !b.Entry && c.FindPro(a.Id)?.Team<0
                      orderby a.Wage,a.Id select new{a,b}).First();
            var player=c.FindPro(pair.a.Id);
            int due=c.Day+2;
            void Submit(int team,MarketRow85 row,int extra)
            {
                c.AsManager(team,()=>{
                    var o=Terms(Order.Local(c,"intl85",player.Id),row,Math.Max(row.Wage,15)+extra);
                    var result=c.InternationalDecision85(o);
                    Check(result.Ok,"free-agent bid: "+result.Text);
                });
            }
            if(reverse)Submit(Seattle,pair.b,0);
            Submit(Detroit,pair.a,0);
            if(!reverse)Submit(Seattle,pair.b,0);
            c.Day++;Submit(Detroit,pair.a,6);
            Run(c,"ResolveAgents");
            var bids=c.AgentOffers.Where(o=>o.PlayerId==player.Id).ToArray();
            Check(player.Team<0 && bids.Length==2 && bids.All(o=>o.Due==due) &&
                bids.Single(o=>o.Club==Detroit).Wage==Math.Max(15,pair.a.Wage)+6,"revision preserves two-day deadline");
            c.Day++;Run(c,"ResolveAgents");Run(c,"ResolveAgents");
            Check((player.Team==Detroit || player.Team==Seattle) && player.Signed && player.LocationClub==player.Team &&
                !c.AgentOffers.Any(o=>o.PlayerId==player.Id) && c.Transactions41.Count(d=>d.Player==player.Id)==1 &&
                c.People84().Single(p=>p.Id==player.Id)==player,"one free-agent signature");
            Console.WriteLine("PASS two-day competition, first {0}, {1} chose {2}.",
                reverse?"SEA":"DET",player.Name,Hockey.Clubs[player.Team]);
            return player.Team;
        }

        [STAThread] static int Main()
        {
            var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ho85-"+Guid.NewGuid().ToString("N"))).FullName;
            var path=Path.Combine(root,"international.hcoop");
            try
            {
                Console.OutputEncoding=Encoding.UTF8;
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                Local();Mixed(path);
                Check(Contest(path,false)==Contest(path,true),"order-dependent free-agent award");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
            finally
            {
                File.Delete(path);File.Delete(path+".bak");
                if(!Directory.EnumerateFileSystemEntries(root).Any())Directory.Delete(root);
            }
        }
    }
}
