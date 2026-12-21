using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;

namespace HockeyOffice
{
    internal static class Rc9Checks
    {
        static void Require(bool ok,string text)
        {
            if(!ok)throw new InvalidDataException(text);
            Console.WriteLine("PASS "+text);
        }

        static void Hearings(string root)
        {
            int dal=NhlRules82.Team("DAL");
            var people=CoopChecks.People(3);
            people[0].Club=dal;people[1].Club=0;people[2].Club=24;
            using(var s=Session.Create(Path.Combine(root,"hearings.hcoop"),3,false,people,74699))
            {
                var c=s.Model;
                c.Enable7(true);
                int stage=0;
                foreach(var date in new[]{new DateTime(2027,1,15),new DateTime(2027,3,1),new DateTime(2027,3,15),new DateTime(2027,4,15)})
                {
                    c.Day=(date-Fixture.Start).Days;
                    c.Commission7();c.Commission7();
                    stage++;
                    var r=c.Review7Now;
                    Require(r.Stage==stage && r.Cases.Count==52 && r.Cases.All(v=>!Nhl82.Is(v.Team)),"commission stage "+stage);
                    foreach(var who in people)c.AsManager(who.Club,()=>{
                        int n=c.Inbox.Count(x=>x.Sender=="Финансовая комиссия" && x.Day==c.Day);
                        Require(n==(c.Club==dal?0:1),"personal mail "+Hockey.Clubs[c.Club]+" "+n);
                    });
                }
                Require(!s.Lan && c.Club==dal && c.Offices7.Distinct().Count()==84,"mixed offline session");
            }
            var solo=Career.NewOffice31(dal,74699,true);
            Require(Decision231.Local(solo,Order.Local(solo,"dynamic24").With(1).Confirmed()).Ok,"host can enable dynamic leagues");
            Require(!Decision231.Local(solo,Order.Local(solo,"license24","economy").Confirmed()).Ok &&
                !solo.Leagues.Files.Any(x=>x.Team==dal),"NHL cannot submit Russian licence");
            solo.Day=(new DateTime(2027,1,14)-Fixture.Start).Days;
            solo.Advance();
            Require(solo.Review7Now.Stage==1 && solo.Date==new DateTime(2027,1,15),"DAL 15 January via Advance");
        }

        static void Help(string source)
        {
            foreach(bool allowed in new[]{false,true})
            {
                var g=Saves.Read(source);
                g.DelegateDepth=allowed;
                int t=g.Club;
                Require(Nhl82.Is(t) && g.Date==new DateTime(2027,8,1) && !g.AgentOffers.Any(o=>o.Club==t),"clean NHL summer");
                long cash=g.Money(t);
                var prepare=typeof(Career).GetMethod("PrepareMarket82",BindingFlags.Instance|BindingFlags.NonPublic);
                for(int i=0;i<2;++i)prepare.Invoke(g,new object[]{t,g.SeasonYear});
                var bids=g.AgentOffers.Where(o=>o.Club==t).ToArray();
                Require(bids.Length==(allowed?1:0) && bids.All(o=>o.Due==g.Day+2 && o.Years==1 && o.Automatic41) &&
                    cash==g.Money(t),"consent "+allowed+" · one two-day bid at most, no advance payment");
            }
        }

        static void Cup(string source)
        {
            var c=Saves.Read(source);
            int t=c.Club;
            var injured=c.Players.Where(p=>p.Team==t && p.ReturnDay>c.Day && p.Position=="Нападающий").ToArray();
            Require(injured.Length==2 && !c.Reserve82.Any(p=>p.Team==t) && c.NhlNextCup82(t).Day==c.Day+1,"injury fixture");
            var roster=Rc9Decade.Ledger(c);
            Require(c.CheckRegistration82(t)==null && c.PlayoffIssue82(t,out var cost)==null &&
                    cost<=NhlRules82.Upper(c.SeasonYear) && c.LocalCap82("auto",null)==null &&
                    roster==Rc9Decade.Ledger(c),"depleted lineup, cap and contracts preserved");
            var book=c.NhlPayroll82.Single(x=>x.Team==t);
            long prior=book.ChargeTotal;
            book.ChargeTotal+=book.ChargeDays*NhlRules82.Upper(c.SeasonYear);
            Require(c.CheckRegistration82(t)?.Contains("потолка")==true,"short lineup still tested against cap");
            book.ChargeTotal=prior;
            var alt=injured.Last();
            c.Players.Remove(alt);
            Require(c.CheckRegistration82(t)!=null,"empty contract slot not excused");
            c.Reserve82.Add(alt);alt.ReturnDay=c.Day;
            Require(c.CheckRegistration82(t)!=null && c.LocalCap82("auto",null)==null && c.Players.Contains(alt),
                "available substitute required and recalled");
            c=Saves.Read(source);
            c.Advance();
            var m=c.SeasonMatches(c.SeasonYear).Single(x=>x.Day==c.Day && (x.Home==t || x.Visitors==t));
            Require(!m.Forfeit && m.Period==3 && m.Stage>=2,"real playoff game after injury shortage");
        }

        static void Slot(string root,string source)
        {
            var c=Saves.Read(source);
            var prior=Rc9Decade.Ledger(c);
            var copy=Path.Combine(root,"roundtrip.hcoop");
            Saves.Write(c,copy);
            var again=Saves.Read(copy);
            Require(Rc9Decade.Ledger(again)==prior && c.Offices7.All(t=>c.Money(t)==again.Money(t)) &&
                again.Day==c.Day && c.SkillsVersion341==again.SkillsVersion341,"RC8 slot keeps rights, practice, gains and losses");
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            try
            {
                if(args[0]=="hearing")Hearings(root);
                else if(args[0]=="cup")Cup(args[1]);
                else if(args[0]=="help")Help(args[1]);
                else if(args[0]=="prior")Slot(root,args[1]);
                else if(args[0]=="export")Rc7Skills.Export(Saves.Read(args[1]),root);
                else
                {
                    string[] suite={"CheckBalance42","BalanceProbe42","International85Checks","Routes85Checks","Expiry85Checks",
                        "Rc5Paths","Rc5Listings","Rc5Waivers","Rc6Staff","Rc6Finance","Scouting36Checks","Check7",
                        "Draft84Checks","Rc5Money","CheckEconomy41","Rc5Advice","NhlChecks82","Rc5World"};
                    if(!suite.Contains(args[0]))throw new ArgumentException("Unknown test");
                    var method=typeof(Rc9Checks).Assembly.GetType("HockeyOffice."+args[0],true)
                        .GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
                    var answer=method.Invoke(null,method.GetParameters().Length==0?null:new object[]{args.Skip(1).ToArray()});
                    return answer==null?0:(int)answer;
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e.GetBaseException());return 1;}
        }
    }
}
