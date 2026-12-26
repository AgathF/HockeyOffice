using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Rc8Pretest
    {
        static void Check(bool test,string why)
        {
            if(!test)throw new InvalidDataException("RC8 · "+why);
        }
        static Player Find(Career c,string id)=>c.Players.Concat(c.Farm).Concat(c.Reserve82)
            .Single(p=>p.Profile31?.Origin341?.RatingId==id);

        static void Age(Career c)
        {
            int club=c.Club;
            foreach(string k in new[]{"vhl15802","nhl8482661","nhl8482730","nhl8482095","nhl8475200"})
            {
                var p=Find(c,k);
                Check(Opening8.Birthday(p,out var birth),"missing date "+k);
                DateTime b=birth.AddYears(2026-birth.Year);
                int initial=p.DevelopmentAge343(2026);
                c.Club=p.Team;
                string result=c.SkillOutlook(p,0,false);
                var estimate=c.Observe41(p,p.Team).ExpectedGain;
                Console.WriteLine("{0} {1:yyyy-MM-dd} · age {2} / Dec {3} · dev {4} · room {5} · {6} AI {7:F3}",
                    k,birth,p.DisplayAge344(c.Date),p.DisplayAge344(new DateTime(2026,12,31)),initial,p.Room343,result,estimate);
                Check(initial==p.DisplayAge344(c.Date) && p.DisplayAge344(b.AddDays(-1))+1==p.DisplayAge344(b) &&
                    p.DevelopmentAge343(2026)==initial && p.DevelopmentAge343(2027)==initial+1,"calendar "+k);
                if(!p.CanPay343(2026)) Check(estimate<=0 && !result.Contains("рост"),"false promise "+k);
                if(k=="nhl8475200")
                    Check(p.Room343==10 && !p.CanPay343(2026) && !p.Profile31.Keys.Any(d=>p.Gain343(d.Index)),"unpayable");
                if(k=="nhl8482095") Check(p.Room343>0 && p.CanPay343(2026),"young development");
            }
            c.Club=club;
        }
        static string Signature(Career c)=>string.Join("|",c.Players.Concat(c.Farm).Concat(c.Reserve82)
            .Where(p=>p.Profile31?.Origin341?.Selection=="v6").OrderBy(p=>p.Id).Select(p=>
            string.Join(",",p.Id,p.Team,p.AffiliateId,p.Wage,p.ContractEnd41,p.Room343,p.Profile31.Origin341.Used100343,
                p.Profile31.Origin341.Lost343,Convert.ToBase64String(p.Profile31.Points))));
        static void Payment(Career c)
        {
            foreach(var k in new[]{"sim100077","nhl8477384","nhl8482095"})
            {
                var p=Find(c,k);
                int start=p.Room343,score=p.Overall;
                var skill=p.Profile31.Find("net_front");
                int cost=p.Debit344(skill.Index)*10;
                bool paid=p.Gain343(skill.Index);
                Skills341.Refresh(p);
                Check(cost==10 && paid==(k!="nhl8477384") && p.Room343==start-(paid?cost:0) &&
                    p.Overall==score+(k=="sim100077"?1:0),"first step "+k);
                Console.WriteLine("PASS "+k+" paid="+paid+" room "+start+" -> "+p.Room343+" rating "+score+" -> "+p.Overall);
            }
        }

        static void Previous(string root)
        {
            Rc7Skills.Previous(root);
            using(var prev=Session.Load(Path.Combine(root,"rc7-copy.hcoop")))
            {
                var c=prev.Model;
                foreach(var r in Opening8.Moves) Check(Find(c,r.Rating).Team==Registry7.VSlot(r.From) ||
                    Find(c,r.Rating).AffiliateId==r.From,"overlay on load");
                string path=Path.Combine(root,"copy-reopened.hcoop");
                string before=Signature(c);
                Saves.Write(c,path);
                Check(before==Signature(Saves.Read(path)),"RC7 roundtrip");
                Console.WriteLine("PASS RC7 unchanged clubs, rights, wages, marks and balances");
            }
        }
        static void Teams(Career c,string root)
        {
            var pool=c.Players.Concat(c.Farm).Concat(c.Independent41).Concat(c.Reserve82).Concat(c.DeferredAgents84)
                .Concat(c.Youth41).Concat(c.Draft84.Unsigned).ToArray();
            Check(pool.Select(p=>p.Id).Distinct().Count()==pool.Length,"duplicate player");
            c.CheckSkills341();
            Check(!ContractPolicy42.Bonuses,"bonuses");
            foreach(var r in Opening8.Moves)
            {
                var p=Find(c,r.Rating);
                int t=Registry7.VSlot(r.To);
                Check(c.LowerRoster7(r.To).Contains(p) && (r.Parent<0?p.Team==t && !c.Loan24(p,t):
                    p.Team==r.Parent && c.Loan24(p,t) && c.VhlIssue87(p,t)!=null),"ownership "+p.Id);
            }
            int original=c.Day; c.Day=original+1; // Match-day eligibility after the day-zero assignment.
            using(var f=new StreamWriter(Path.Combine(root,"clubs.csv"),false,Encoding.UTF8))
            {
                f.WriteLine("team;club;pool;registered;loan;G;D;F;payroll;cap;ready;waivers;buy;exchange");
                foreach(int t in c.Vhl7().Concat(new[]{3,20,11,17,19}))
                {
                    bool lower=c.Lower7(t);
                    var all=lower?c.LowerRoster7(Registry7.VId(t)).Where(p=>!p.JuniorRights).ToArray():
                        c.Players.Where(p=>p.Team==t).ToArray();
                    var a=lower?c.Eligible73(t).ToArray():all;
                    var ready=a.Where(p=>p.ReturnDay<=c.Day && p.LastFarmGame!=c.Day && p.AssignedDay<c.Day).ToArray();
                    int Count(string role)=>a.Count(p=>p.Position==role);
                    int buyer=t==Registry7.VSlot(79)?Registry7.VSlot(86):Registry7.VSlot(79);
                    var line=string.Join(";",t,Hockey.Clubs[t],all.Length,a.Length,a.Count(p=>p.Team!=t),Count("Вратарь"),
                        Count("Защитник"),Count("Нападающий"),c.Limits41(t,registered:true).Cap,c.Cap73(t),
                        ready.Any(p=>p.Position=="Вратарь") && ready.Count(p=>p.Position!="Вратарь")>=2,
                        lower?all.Count(p=>c.VhlIssue87(p,t)==null):0,all.Count(p=>c.DirectIssue87(p,buyer)==null),
                        all.Count(p=>c.ExchangeIssue87(p,buyer)==null));
                    f.WriteLine(line);
                    Check(c.Limits41(t,registered:true).Cap<=1000000L*c.Cap73(t),"payroll "+line);
                    if(lower) Check(ready.Any(p=>p.Position=="Вратарь") && ready.Count(p=>p.Position!="Вратарь")>=2,"forfeit "+line);
                    if(lower)Check(c.RosterLimits24(t,a,new Player[0])==null && a.Count(p=>p.AgeIn(2026)>=29)<=7 &&
                        a.Count(p=>p.AgeIn(2026)>=25)<=17 && a.Count(p=>c.CountsAt64(t,p))<=5,"limits "+line);
                }
            }
            c.Day=original;
            Console.WriteLine("PASS 30 lower rosters, limits, ownership, 5 parent payrolls and match eligibility");
        }
        static void Advice(Session s,string root)
        {
            var c=s.Model;
            string log="";
            foreach(int key in new[]{85,79})
            {
                int t=Registry7.VSlot(key);
                c.AsManager(t,()=>{
                    var list=c.StaffShortlist86();
                    Check(list.Length>0 && list.All(x=>x.Terms.Contains("Бюджет") && x.Terms.Contains("₽")),"budget");
                    foreach(var offer in list)
                    {
                        var p=c.ScoutTarget36(offer.Id);
                        string issue=c.DirectIssue87(p,t);
                        if(p.Team==t)Check(c.Farm.Contains(p) || c.Youth41.Contains(p),"own pool");
                        else if(!offer.Conditional && !c.Domestic82(t,p))
                        {
                            var row=c.InternationalRow85(p,t);
                            Check(row.CanOffer && c.CanClose85(p,t,row.Fee,row.Wage,row.Years,row.Role,false,c.Date.AddDays(2))==null,"international offer");
                        }
                        else if(!offer.Conditional)Check(issue==null || c.ExchangeIssue87(p,t)==null,"recommendation "+offer.Id+" "+issue);
                    }
                    var target=Find(c,"vhl40858");
                    Check(c.DirectIssue87(target,t)==null && c.ExchangeIssue87(target,t)==null,"market permission");
                    var lead=c.StaffLeadFor86(target);
                    int cash=c.Cash[t];
                    c.Cash[t]=0;
                    var blocked=c.StaffLeadFor86(target);
                    c.Cash[t]=cash;
                    Check(blocked.Conditional && c.Money(t)>0,"cash check "+blocked.Text);
                    var loan=Find(c,"vhl23546");
                    Check(c.VhlIssue87(loan,t)!=null && c.StaffLeadFor86(loan).Conditional,"loan is not owned");
                    Check(c.Players.Any(p=>c.VhlIssue87(p,t)==null),"no one-way contract");
                    log+=Hockey.Clubs[t]+" · "+string.Join(" / ",list.Select(x=>x.Id+" "+x.Route+" "+x.Terms))+
                        "\n"+lead.Text+"\nБюджет 0 · "+blocked.Text+"\nЦСКА · "+c.StaffLeadFor86(loan).Text+"\n";
                });
            }
            File.WriteAllText(Path.Combine(root,"advice.txt"),log,Encoding.UTF8);
            CoachFixture64.Prepare(c,"head");
            c.CoachMail62();
            var m=c.Inbox.First(x=>x.Staff64!=null);
            Check(!Wire.Json().Serialize(Projection.Public(c)).Contains(m.Subject) &&
                !c.Room.Members.Skip(1).Any(x=>Projection.Personal(c,x,0).Mail.Any(mail=>mail.Staff64)),"private mail");
            Console.WriteLine("PASS two VHL offices, cash, parent loan, offers, waivers, private letter");
        }

        static void Game(Career c)
        {
            int home=Registry7.VSlot(104),away=Registry7.VSlot(97);
            c.Day++;
            var game=c.CreateMatch(home,away,new[]{c.SystemFor(home),c.SystemFor(away)},new Player[2],true,4208);
            while(game.NextPeriod()){}
            Check(game.Score[0]!=game.Score[1] && game.Squad.All(p=>c.Eligible73(game.TeamAt(p.Side)).Any(x=>x.Id==p.Id)),"lineup");
            Console.WriteLine("PASS Челмет / Сокол · "+game.Score[0]+"–"+game.Score[1]+" · "+game.Squad.Count()+" participants");
        }
        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(root)||!File.Exists(Path.Combine(root,"rc7-copy.hcoop")))return 2;
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                bool Do(string name)=>args.Length==0 || args.Contains(name);
                var people=CoopChecks.People(4);
                people[0].Club=0;people[1].Club=1;
                people[2].Club=Registry7.VSlot(85);people[3].Club=Registry7.VSlot(79);
                string path=Path.Combine(root,"opening.hcoop");
                if(Do("new"))
                using(var start=Session.Create(path,4,false,people,4204))
                {
                    Rc8Snapshot.Write(start.Model,Path.Combine(root,"players.csv"));
                    File.WriteAllText(Path.Combine(root,"signature.txt"),Signature(start.Model));
                }
                using(var s=Session.Load(path))
                {
                    var c=s.Model;
                    Check(Signature(c)==File.ReadAllText(Path.Combine(root,"signature.txt")),"reload");
                    if(Do("teams")) Teams(c,root);
                    if(Do("age")) Age(c);
                    if(Do("cards")) Rc7Cards.Run(c,root);
                    if(Do("coop")) Rc7Coop.Run(s,s.Enter(0,people[0].Pin),s.Enter(1,people[1].Pin));
                    if(Do("growth")) Rc7Skills.Growth(c,root);
                    if(Do("paths"))
                    {
                        var trio=CoopChecks.People(3);
                        trio[0].Club=0;trio[1].Club=1;trio[2].Club=NhlRules82.Team("CHI");
                        using(var pathSession=Session.Create(Path.Combine(root,"paths-"+Guid.NewGuid().ToString("N")+".hcoop"),3,false,trio,4204))
                            Rc7Skills.Paths(pathSession.Model,true);
                    }
                    if(Do("payment"))Payment(Saves.Read(path));
                    if(Do("game"))Game(Saves.Read(path));
                    if(Do("advice"))Advice(s,root);
                }
                if(Do("previous"))Previous(root);
                return 0;
            }
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}