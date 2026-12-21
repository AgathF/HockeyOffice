using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Rc11Checks
    {
        static string root;
        static string Path11(string name)=>Path.Combine(root,name);
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("RC11 · "+detail);
        }
        static void Reject(Action action,string name)
        {
            try{action();}catch(InvalidDataException){return;}
            throw new Exception("Unexpected acceptance: "+name);
        }
        static IEnumerable<Player> All(Career c)=>c.Everyone31().Concat(c.Reserve82)
            .Concat(c.DeferredAgents84).Concat(c.Draft84.Unsigned);

        internal static string Signature(Career c)
        {
            c.CheckSkills341();
            return Wire.Hash(string.Join("|",c.Day,c.SkillsHash341,c.OpeningHash11,c.DataStamp11,
                string.Join("\n",All(c).OrderBy(p=>p.Id,StringComparer.Ordinal).Select(p=>{
                    var v=p.Profile31;
                    var o=v?.Origin341;
                    return string.Join(";",p.Id,p.Team,p.AffiliateId,p.TwoWay,p.Wage,p.Years,p.ContractEnd41,
                        p.Ceiling,p.Overall,p.PracticeProgress,p.MinutesCredit,p.PeakAge,p.BirthYear,
                        v==null?"":Convert.ToBase64String(v.Points),v?.Recovery344,v?.Focus,
                        o?.RatingId,o?.SourceId,o?.Opening100,o?.Adjusted1000,o?.Weight100000,
                        o?.Used100343,o?.Lost343,o==null?0:p.Room343);
                }))));
        }
        static void Roundtrip(Career c,string name)
        {
            string key=Signature(c),path=Path11(name+".xml");
            Saves.Write(c,path);
            Check(Signature(Saves.Read(path))==key,"round trip "+name);
        }
        static void Old()
        {
            Rc7Skills.Previous(root);
            foreach(var name in new[]{"rc7","rc8","rc9","rc10"})
            {
                var c=Saves.Read(Path11(name+".slot"));
                Check(c.ValidData11 && c.SkillsHash341==OpeningSkills341.Digest &&
                    c.OpeningHash11==null && c.DataStamp11==null,"legacy stamp "+name);
                var paid=All(c).Count(p=>p.Profile31?.Origin341?.Used100343>0);
                if(name=="rc7" || name=="rc8")Check(paid>0,"legacy gains fixture");
                Roundtrip(c,name+"-after");
                Console.WriteLine("PASS {0} v6 day={1} paid profiles={2} · identities, roles, budgets, assignments",name,c.Day,paid);
            }
        }

        internal static void CheckOpening12(Career c,string work)
        {
            root=work;
            Validate(c,true);
        }
        static void Validate(Career c,bool moves)
        {
            Check(c.ValidData11 && c.Day==0 && c.HasNhl82 && c.World73,"new career");
            var list=All(c).ToArray();
            Check(list.Length==list.Select(x=>x.Id).Distinct().Count(),"duplicate ID");
            var bySource=list.Where(p=>p.Profile31?.Origin341?.Selection=="v6")
                .ToDictionary(p=>p.Profile31.Origin341.SourceId);
            Check(bySource.Count==2428 && bySource.Values.Select(p=>p.Profile31.Origin341.RatingId).Distinct().Count()==2428,
                "club identities");
            foreach(var row in Opening8.Moves)
            {
                var p=bySource[row.Source];
                Check((p.InSystem?p.AffiliateId:Registry7.VId(p.Team))==row.To,"RC8 team "+p.Id);
                Check(row.Parent<0?!p.InSystem:p.Team==row.Parent,"RC8 parent "+p.Id);
            }
            foreach(var r in Opening11.Rows.Values)
            {
                var p=bySource[r.Source];
                int team=Registry7.VSlot(moves?r.To:r.Club);
                bool loan=(moves?r.Assignment:r.Loan)!=0;
                Check(p.Team==(moves?r.Payer:r.Owner) && p.AffiliateId==(moves?r.Assignment:r.Loan) &&
                    p.TwoWay==loan && c.Loan24(p,team)==loan && c.LowerRoster7(Registry7.VId(team)).Contains(p) &&
                    p.Wage==r.Wage && p.ContractEnd41==(moves && r.End!=0?r.End:r.Term) &&
                    p.Years==p.ContractEnd41-p.ContractStartSeason && (!loan || c.VhlIssue87(p,team)!=null),"contract "+p.Id);
                if(moves && r.Changed)Check(p.EstimatedEnd41==(r.End==0),"term flag "+p.Id);
            }
            Check(bySource.Values.Count(x=>x.Profile31.Origin341.Weight100000!=0)==25,"potential");
            var nonClub=list.Where(x=>x.Team<0 || c.Youth41.Contains(x)).ToArray();
            Check(nonClub.All(x=>x.Profile31?.Origin341?.Selection!="v6"),"misassigned alias");
            Check(c.Vhl7().Count()==30,"league");
            var pool=c.Vhl7().SelectMany(t=>c.LowerRoster7(Registry7.VId(t))).Where(p=>!p.JuniorRights).ToArray();
            Check(pool.Select(p=>p.Id).Distinct().Count()==pool.Length && pool.Length==885,"VHL post-school count");
            Check(pool.Count(p=>p.InSystem)==(moves?48:46),"loan count");
            Check(pool.Sum(x=>x.Wage)==3009 && pool.Where(x=>!x.InSystem).Sum(x=>x.Wage)==(moves?2861:2862),
                "VHL wages after schools");
            var ledger=c.SeasonPay41.ToLookup(x=>x.Player);
            foreach(var p in pool)
            {
                var line=ledger[p.Id].Single();
                Check(line.Year==2026 && line.Team==p.Team && line.Seconded==p.InSystem && line.LastDay==0 &&
                    line.Cost==Career.Portion41(Package41.Read(p,p.InSystem).Club,0,KhlRules41.Days(2026)),
                    "daily payment "+p.Id);
            }
            Console.WriteLine("VHL 885 total={0} VHL={1} KHL={2} day0={3} VHLday0={4} KHLday0={5}",
                pool.Sum(x=>x.Wage),pool.Where(x=>!x.InSystem).Sum(x=>x.Wage),pool.Where(x=>x.InSystem).Sum(x=>x.Wage),
                pool.Sum(x=>ledger[x.Id].Single().Cost),pool.Where(x=>!x.InSystem).Sum(x=>ledger[x.Id].Single().Cost),
                pool.Where(x=>x.InSystem).Sum(x=>ledger[x.Id].Single().Cost));
            using(var f=new StreamWriter(Path11("Payroll.csv"),false,Encoding.UTF8))
            {
                f.WriteLine("id;club;owner;loan;annual;cash;day0");
                foreach(var p in pool)f.WriteLine(string.Join(";",p.Id,p.InSystem?p.AffiliateId:Registry7.VId(p.Team),
                    p.Team,p.InSystem,p.Wage,Package41.Read(p,p.InSystem).Club,ledger[p.Id].Single().Cost));
            }
        }

        static void Clubs(Career c)
        {
            using(var f=new StreamWriter(Path11("Clubs.csv"),false,Encoding.UTF8))
            {
                f.WriteLine("team;club;pool;registered;loan;G;D;F;25+;29+;foreign;cap;limit;ready");
                foreach(int t in c.Vhl7())
                {
                    var all=c.LowerRoster7(Registry7.VId(t)).Where(p=>!p.JuniorRights).ToArray();
                    var a=c.Eligible73(t).ToArray();
                    int Count(string role)=>a.Count(p=>p.Position==role);
                    int older=a.Count(x=>x.AgeIn(2026)>=29),senior=a.Count(x=>x.AgeIn(2026)>=25);
                    var ready=a.Where(p=>p.ReturnDay<=c.Day && p.LastFarmGame!=c.Day && p.AssignedDay<c.Day).ToArray();
                    int g=Count("Вратарь"),d=Count("Защитник"),fw=Count("Нападающий");
                    long cap=c.Limits41(t,registered:true).Cap;
                    string line=string.Join(";",t,Hockey.Clubs[t],all.Length,a.Length,a.Count(p=>p.Team!=t),
                        g,d,fw,senior,older,a.Count(p=>c.CountsAt64(t,p)),cap,c.Cap73(t),ready.Length);
                    f.WriteLine(line);
                    Check(c.RosterLimits24(t,a,new Player[0])==null && older<=7 && senior<=17 &&
                        a.Count(p=>c.CountsAt64(t,p))<=5 && cap<=1000000L*c.Cap73(t),"limits "+line);
                    Check(ready.Any(p=>p.Position=="Вратарь") && ready.Count(p=>p.Position!="Вратарь")>=2,"eligibility "+line);
                    if(g<2 || d<6 || fw<12 || all.Length!=a.Length)Console.WriteLine("DEPTH "+line);
                }
            }
            Console.WriteLine("PASS 30 VHL clubs · registration, eligibility, age, cash and foreign limits");
        }
        static void Starts()
        {
            foreach(var team in new[]{0,Registry7.VSlot(90),NhlRules82.Team("LAK")})
            {
                var c=Career.NewOffice31(team,4204,true);
                Check(c.Club==team && c.SkillsHash341==Snapshots11.Full && c.OpeningHash11==Snapshots11.Delta,"full stamp");
                if(team==0)
                {
                    Validate(c,true);
                    Roundtrip(c,"full");
                    c.OpeningHash11=Snapshots11.Rc8;
                    Reject(c.CheckSkills341,"bad ownership stamp");
                    c.OpeningHash11=Snapshots11.Delta;
                    var item=c.Players.First(x=>x.Profile31?.Origin341!=null);
                    item.Profile31.Origin341.Full11=false;
                    Reject(c.CheckSkills341,"mixed profile");
                    item.Profile31.Origin341.Full11=true;
                }
                c.Advance();
                Check(c.Day==1,"day "+team);
                if(team==0)Clubs(c);
                Roundtrip(c,"day-"+team);
                Console.WriteLine("PASS {0} new → 02.08 → save/reload",Hockey.Clubs[team]);
            }
        }
        static void Commands()
        {
            var people=CoopChecks.People(3);
            people[0].Club=0;people[1].Club=1;people[2].Club=2;
            using(var s=Session.Create(Path11("coop.hcoop"),3,false,people,4204))
            {
                var c=s.Model;
                var a=s.Enter(0,people[0].Pin);var b=s.Enter(1,people[1].Pin);var parent=s.Enter(2,people[2].Pin);
                Check(!s.Lan && !s.Handle(a,new Query{Kind="sync",Client11=Snapshots11.Stamp(false,true)}).Result.Ok,
                      "host received wrong release");
                var v=CoopChecks.See(s,b).League;
                Check(Wire.Compatible344(v) && v.Skills11==Snapshots11.Full && v.Opening11==Snapshots11.Delta,"guest");
                v.Opening11=Snapshots11.Rc8;
                Check(!Wire.Compatible344(v),"guest accepted wrong opening");
                v.Opening11=Snapshots11.Delta;
                v.Skills11=OpeningSkills341.Digest;
                Check(!Wire.Compatible344(v),"guest accepted wrong skills");
                Rc7Coop.Run(s,a,b);
                Answer Submit(Authority who,Order o)=>s.Handle(who,DeskCommands231.Request(o)).Result;
                var loan=Opening11.Changes.Where(x=>x.Payer==2 && x.Assignment!=0)
                    .Select(x=>c.Farm.Single(y=>y.Id==x.Source)).OrderBy(x=>x.Position=="Вратарь").First();
                int wage=loan.Wage,term=loan.ContractEnd41,room=loan.Room343;
                var id=loan.Id;
                Check(!Submit(a,Order.Make(CoopChecks.See(s,a),"promote",id)).Ok,"unowned recall");
                void Do(Authority who,Order order)
                {
                    var answer=Submit(who,order);
                    Check(answer.Ok,order.Kind+" "+answer.Text);
                }
                Do(parent,Order.Make(CoopChecks.See(s,parent),"promote",id));
                Check(c.Players.Contains(loan) && !loan.InSystem,"parent recall");
                Do(parent,Order.Make(CoopChecks.See(s,parent),"down",id).With(90));
                Check(c.Loan24(loan,Registry7.VSlot(90)),"new loan");
                Do(parent,Order.Make(CoopChecks.See(s,parent),"promote",id));
                Check(c.Players.Contains(loan) && !loan.InSystem && loan.Team==2 && loan.Wage==wage &&
                    loan.ContractEnd41==term && loan.Room343==room,"loan round trip");
                Console.WriteLine("PASS command loan + recall · "+id);
                var p=c.Players.Where(x=>x.Team==3 && c.Available42(x,3) && x.Position=="Нападающий")
                    .OrderBy(x=>x.Overall).First(x=>c.BuyingIssue(x,0,3,50,4,1,55,0)==null &&
                    c.Protection42(3,new[]{x},Array.Empty<Player>())==null);
                var offer=Order.Make(CoopChecks.See(s,a),"offer",p.Id);
                offer.Amount=50;offer.Years=4;offer.Seller=3;offer.Role=1;offer.Fee=55;offer.Confirm=true;
                var before=p.Room343;
                Do(a,offer);
                Check(p.Team==3 && c.LeagueBids24.Any(x=>x.Buyer==0),"day barrier");
                Do(a,Order.Make(CoopChecks.See(s,a),"skip").With(1,true));
                Check(p.Team==0 && c.Transactions41.Count(x=>x.Player==p.Id && x.Buyer==0 && x.Fee==55)==1 &&
                      p.Room343==before,"registered purchase");
                Console.WriteLine("PASS ordinary purchase · "+p.Id);
            }
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            try
            {
                Check(!string.IsNullOrEmpty(root) && Directory.Exists(root),"test directory required");
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                OpeningSkills341.Require();
                foreach(string mode in args)
                {
                    if(mode=="screens")Office.Screens11(Saves.Read(Path11("full.xml")),root);
                    else if(mode=="old")Old();
                    else if(mode=="start")Starts();
                    else if(mode=="commands")Commands();
                    else if(mode=="growth")Rc7Skills.Growth(Saves.Read(Path11("full.xml")),root);
                    else if(mode=="rollback")
                    {
                        var c=Career.NewOffice31(0,4204,true);
                        Validate(c,Snapshots11.UseMoves);
                        Check(c.SkillsHash341==(Snapshots11.UseFull?Snapshots11.Full:OpeningSkills341.Digest) &&
                            c.OpeningHash11==(Snapshots11.UseMoves?Snapshots11.Delta:Snapshots11.Rc8),"variant pairing");
                        OwnerStart11.Export(c,root);
                        Roundtrip(c,"variant");
                        c.Advance();
                        Clubs(c);
                        var full=Saves.Read(Path11("full.xml"));
                        Check(full.SkillsHash341==Snapshots11.Full && full.OpeningHash11==Snapshots11.Delta,"restore full");
                        Roundtrip(full,"restored");
                        Console.WriteLine("PASS rollback · "+c.DataLabel11+" · restore "+full.DataLabel11);
                    }
                    else if(mode=="corrupt")
                    {
                        Reject(()=>OpeningSkills341.Read(File.ReadAllBytes("Skills61.gz")),"v61 as v6");
                        Reject(()=>OpeningSkills341.ReadFull(File.ReadAllBytes("Skills344.gz")),"v6 as v61");
                        var raw=File.ReadAllBytes("Skills61.gz");raw[raw.Length/2]^=1;
                        Reject(()=>OpeningSkills341.ReadFull(raw),"corrupt full");
                        Console.WriteLine("PASS damaged or swapped resources rejected");
                    }
                    else throw new Exception("test mode");
                }
                return 0;
            }
            catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
