using System;
using System.IO;
using System.Linq;
using System.Text;
using static CoopChecks;

namespace HockeyOffice
{
    internal static class Rc6Importance
    {
        static void Assert(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static void Opening(Career c)
        {
            var rows=c.Players.Where(p=>p.Team>=0 && !p.Retired && !p.JuniorRights && !p.Relief)
                .Select(p=>new{p,league=Nhl82.Is(p.Team)?"NHL":c.Lower7(p.Team)?"VHL":"KHL",v=c.ImportanceFor64(p)})
                .ToArray();
            Assert(rows.All(x=>x.v.Score>=0 && x.v.Score<=100 && x.v.Extra(100)<=15),"bounded score and residual");
            foreach(var group in rows.GroupBy(x=>x.league))
            {
                var sorted=group.OrderBy(x=>x.v.Score).ToArray();
                var top=sorted.Last();
                Console.WriteLine("{0} n={1} history={2} letters={3} median={4:F1} max={5:F1} leverage>0={6} top={7}",
                    group.Key,sorted.Length,sorted.Count(x=>x.p.Current64?.Seasons>0),sorted.Count(x=>x.v.Duty>0),
                    sorted[sorted.Length/2].v.Score,top.v.Score,sorted.Count(x=>x.v.Leverage>0),top.p.Name);
                var p=top.p;
                int role=c.RenewalRole64(p);
                int basis=c.BaseDemand64(p,p.Team,2,role,true),ask=c.RenewalAsk41(p,2,role);
                Console.WriteLine("Opening {0} / {1}, 2 years {2}, request {3}+{4}={5}, current {6}, market {7:F1}",
                    p.Name,Hockey.Clubs[p.Team],Hockey.Roles[role],basis,ask-basis,ask,p.Wage,c.LeagueWage42(p,p.Team));
            }
            var facts=LeagueData.ReadRows("Captains64.csv");
            foreach(var fact in facts)
            {
                var p=c.FindPro(fact[0]);
                if(p?.Current64?.Duty>0)continue;
                Console.WriteLine("Unmatched {0}/{1} {2} team {3} entry {4}",fact[0],fact[1],p?.Name,p?.Team,p?.ClubEntryDay);
            }
            Assert(facts.All(f=>c.FindPro(f[0])?.Current64?.Duty>0),"all dated C/A rows are attached to current clubs");
            Assert(facts.Where(f=>f[4]=="history").All(f=>c.FindPro(f[0]).Letter64==0),"a historical letter does not fill a new vacancy");
            Assert(facts.Where(f=>f[4]=="current").All(f=>c.FindPro(f[0]).Letter64==(f[2]=="C"?2:1)),
                "current official captain appointments");
            Assert(rows.Where(x=>x.p.Current64?.Seasons==0 && x.v.Duty==0).All(x=>x.v.Extra(100)==0),
                "no premium for missing tenure and no duty");
        }

        static Player Veteran(Career c)
        {
            var p=c.Players.Where(x=>x.Team==c.Club && c.CanWear64(x)).OrderByDescending(x=>x.Overall).First();
            p.Spell64=new ClubSpell64{Team=c.Club,From=0,Seasons=4,Sample=12,Work=12,Duty=.85};
            return p;
        }

        static void Local(Career c)
        {
            var p=Veteran(c);
            int k=c.RenewalRole64(p),wage=p.Wage,level=p.Overall,lead=p.Leadership;
            int market=c.MarketWage(p),basis=c.BaseDemand64(p,p.Team,2,k,true),ask=c.RenewalAsk41(p,2,k);
            int extra=ask-basis;
            Assert(extra>0 && extra<=basis*.15 && c.Motive64(p,2,k).Contains("Агент учитывает"),
                "residual applies only to own extension");
            Console.WriteLine("{0}, {1}, 2 years, {2}: {3} + {4} = {5} / current {6} / market {7}",
                p.Name,Hockey.Clubs[p.Team],Hockey.Roles[k],basis,extra,ask,wage,market);
            var order=Order.Local(c,"captain64",p.Id);
            Assert(Decision231.Local(c,order).Ok && Decision231.Local(c,order).Repeat && p.Letter64==2 &&
                c.RenewalAsk41(p,2,k)==ask && p.Wage==wage,"appointment does not change ask or contract");
            p.Leadership=0;
            Assert(c.ImportanceFor64(p).Extra(basis)==extra,"independent of leadership");
            p.Leadership=lead;
            Assert(Decision231.Local(c,Order.Local(c,"removeLetter64",p.Id)).Ok && c.RenewalAsk41(p,2,k)==ask,
                "removing a letter does not remove earned service");
            var goalie=c.Players.First(x=>x.Team==c.Club && x.Position=="Вратарь");
            Assert(!Decision231.Local(c,Order.Local(c,"captain64",goalie.Id)).Ok,"no goalie as captain");
            var group=c.Players.Where(x=>x!=p && x.Team==c.Club && c.CanWear64(x)).Take(3).ToArray();
            Assert(Decision231.Local(c,Order.Local(c,"alternate64",group[0].Id)).Ok &&
                Decision231.Local(c,Order.Local(c,"alternate64",group[1].Id)).Ok &&
                !Decision231.Local(c,Order.Local(c,"alternate64",group[2].Id)).Ok,"two assistants maximum");
            int arrival=1;
            var history=p.Current64;
            int from=p.Team;
            c.MovePlayer(p,arrival);
            p.ClubEntryDay=c.Day;
            int after=c.RenewalAsk41(p,2,k);
            Assert(p.Current64==null && c.ImportanceFor64(p).Duty==0 && after==c.BaseDemand64(p,arrival,2,k,true)
                && p.Overall==level && c.MarketWage(p)==market,"new club / no local carryover, same career and ability");
            Console.WriteLine("New club {0}, agent {1}, local component 0",Hockey.Clubs[arrival],after);
            c.MovePlayer(p,from);
            p.Spell64=history;
            p.ReturnDay=10;
            c.RecordService64(p,null,3600);
            Assert(history.Last==-1,"injury does not erode service");
            p.ReturnDay=0;
            c.Day=1;
            c.CaptainDay64();
            Assert(c.Players.Any(x=>x.Team==1 && x.Letter64==2) && p.Letter64==0,"AI fills vacant letters only outside managed club");
            var appearances=new MatchPlayer{IceSeconds=1100};
            c.RecordService64(p,appearances,3600);
            double credit=history.Duty;
            c.RecordService64(p,appearances,3600);
            Assert(history.Duty==credit && credit<.85,"one service observation per day");
            int farm=Registry7.Lower.First();
            p.AffiliateId=Registry7.VId(farm);
            c.Day++;
            c.RecordService64(p,null,3600);
            Assert(history.Last==1 && c.ImportanceFor64(p).Tenure==20 && !c.CanWear64(p),
                "assignment preserves service and excludes minutes for another club");
            p.AffiliateId=0;
            goalie.Spell64=new ClubSpell64{Team=c.Club};
            c.RecordService64(goalie,new MatchPlayer{IceSeconds=3600},3600);
            Assert(c.ImportanceFor64(goalie).Usage<=20.0/6,"one goalie start is a small sample");
        }

        static void Room(string slot)
        {
            var people=People(2);
            people[1].Club=NhlRules82.Team("EDM");
            string id;
            Order request;
            int ask,extra;
            using(var session=Session.Create(slot,2,false,people,4264))
            {
                var c=session.Model;
                var me=session.Enter(0,people[0].Pin);
                var other=session.Enter(1,people[1].Pin);
                var p=Veteran(c);
                id=p.Id;
                var move=Act(session,me,"captain64",id);
                Send(session,me,move);
                Send(session,other,Act(session,other,"removeLetter64",id),false);
                int k=c.RenewalRole64(p);
                var mc=c.FindPro("nhl:8478402");
                var offer=session.Handle(other,new Query{Kind="card",Target=mc.Id}).Card;
                var away=session.Handle(me,new Query{Kind="card",Target=mc.Id}).Card;
                Assert(mc.Role==Hockey.Roles[2] && c.CredibleRole42(mc,mc.Team)==0 && c.RenewalRole64(mc)==2 &&
                    offer.RenewalRole64==2 && !away.RenewalRole64.HasValue,
                    "renewing a qualifying NHL leader keeps existing place only on own extension");
                ask=c.RenewalAsk41(p,2,k);
                extra=ask-c.BaseDemand64(p,p.Team,2,k,true);
                int old=p.Wage;
                var privateCard=session.Handle(me,new Query{Kind="card",Target=id}).Card;
                var rival=session.Handle(other,new Query{Kind="card",Target=id}).Card;
                string room=Wire.Json().Serialize(Projection.Public(c));
                Assert(privateCard.Contract.Contains("Капитан команды") && !rival.Contract.Contains("Капитан команды") &&
                    !room.Contains("Spell64") && !room.Contains("Included64") && !room.Contains("Importance64"),
                    "only owner receives internal assignment, no hidden values on wire");
                request=Act(session,me,"renew",id).Terms(p.Team,ask,2,k).Confirmed();
                Send(session,me,request);
                Assert(p.Wage==old && p.NextWage41==ask && p.NextIncluded64==extra && extra>0,
                    "future extension accepted without changing present wage");
            }
            using(var session=Session.Load(slot))
            {
                var c=session.Model;
                var me=session.Enter(0,people[0].Pin);
                var p=c.FindPro(id);
                Assert(Send(session,me,request).Repeat && p.NextWage41==ask && p.Letter64==2 &&
                    p.NextIncluded64==extra && c.Transactions41.Count(d=>d.Player==id && d.Kind=="продление")==1,
                    "restore keeps letter, pending deal and receipt, retry is idempotent");
                int start=p.ContractEnd41,original=p.Wage;
                c.ActivateExtension64(p,start-1);
                Assert(p.Wage==original && p.NextIncluded64==extra,"no early activation");
                c.ActivateExtension64(p,start);
                c.ActivateExtension64(p,start);
                Assert(p.Wage==ask && p.Anchor64==ask-extra && p.NextWage41==0 &&
                    p.NextIncluded64==0 && p.ContractEnd41==start+2,"extension takes effect once");
                int repeat=c.RenewalAsk41(p,2,request.Role);
                p.Wage=p.Anchor64;p.Included64=0;
                Assert(c.RenewalAsk41(p,2,request.Role)==repeat,"repeat KHL extension equals clean salary anchor");
                var nhl=c.FindPro("nhl:8478402");
                int k=c.RenewalRole64(nhl),baseWage=nhl.Wage;
                int first=c.RenewalAsk41(nhl,2,k);
                int paid=first-c.BaseDemand64(nhl,nhl.Team,2,k,true);
                nhl.Wage=first;nhl.Included64=paid;
                int again=c.RenewalAsk41(nhl,2,k);
                nhl.Wage=first-paid;nhl.Included64=0;
                Assert(paid>0 && c.RenewalAsk41(nhl,2,k)==again,"NHL next renewal excludes already-paid local part from both anchors");
                Console.WriteLine("NHL anchor check {0}, last {1}, first {2}, local {3}, repeated {4}",nhl.Name,baseWage,first,paid,again);
            }
        }

        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                var home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                if(string.IsNullOrEmpty(home) || !Directory.Exists(home))throw new InvalidOperationException("Set isolated HOCKEY_HOME");
                var c=Career.NewOffice31(0,4264,true);
                Opening(c);
                Local(c);
                Room(Path.Combine(home,"importance-"+Guid.NewGuid().ToString("N")+".hcoop"));
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
