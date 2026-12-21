using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Rc7Skills
    {
        static void Check(bool test,string what)
        {
            if(!test) throw new InvalidDataException("RC7 · "+what);
        }

        static void Reject(Action action,string what)
        {
            try { action(); }
            catch(InvalidDataException) { return; }
            throw new Exception("Unexpected acceptance: "+what);
        }

        // Test an isolated RC6 fixture in the exact assembly shipped for comparison.
        // Edit a practice balance and the current vector in memory, then re-open a new slot.
        internal static void Previous(string root)
        {
            string path=Path.Combine(root,"rc6.hcoop");
            var bin=Assembly.LoadFile(Legacy344.VerifiedFile());
            var type=bin.GetType("HockeyOffice.Saves",true);
            object Read(string file)=>type.GetMethod("Read").Invoke(null,new object[]{file});
            object Field(object obj,string name)=>obj.GetType().GetField(name).GetValue(obj);
            object First(object c)=>((IEnumerable)Field(c,"Players")).Cast<object>().First(x=>Field(x,"Profile31")!=null);
            var old=Read(path);
            Check((int)Field(old,"ProfileSchema31")==2 && (string)Field(old,"SkillsVersion341")=="PlayerSkills-v5/28-20/2","old layout");
            var p=First(old);
            var profile=Field(p,"Profile31");
            var marks=(byte[])Field(profile,"Points");
            Check(marks.Length==28 || marks.Length==20,"old vector");
            marks[0]--;
            profile.GetType().GetField("Points").SetValue(profile,marks);
            p.GetType().GetField("PracticeProgress").SetValue(p,12.25);
            bin.GetType("HockeyOffice.Skills341").GetMethod("Refresh",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{p});
            string next=Path.Combine(root,"rc6-roundtrip.hcoop");
            type.GetMethod("Write").Invoke(null,new object[]{old,next});
            var check=First(Read(next));
            Check((double)Field(check,"PracticeProgress")==12.25 &&
                ((byte[])Field(Field(check,"Profile31"),"Points")).SequenceEqual(marks),"old changes lost");
            Reject(()=>Saves.Read(path),"old container in RC7");
            Console.WriteLine("PASS RC6 copy 28/20 · edited mark, practice and reload · rejected by 24/17");
        }

        internal static void Export(Career c,string root)
        {
            var all=c.Everyone31().Concat(c.Reserve82).Concat(c.DeferredAgents84).Concat(c.Draft84.Unsigned).ToArray();
            int rows=0,roles=0;
            using(var output=new StreamWriter(Path.Combine(root,"loaded.tsv"),false,Encoding.UTF8))
            {
                foreach(var p in all)
                {
                    var v=p.Profile31;
                    if(v==null) { Check(p.Id==Skills31.Hold,"HOLD");continue; }
                    v.Check(p,c.Day);
                    var o=v.Origin341;
                    bool club=o?.Selection=="v6";
                    var results=new List<string>();
                    if(club)
                    {
                        rows++;
                        Check(p.Room343==Math.Max(0,o.Adjusted1000-10*o.Opening100) &&
                            o.Used100343==0 && o.Lost343==0 && p.Ceiling==Skills341.Round(o.AdjustedPotential),"initial budget "+p.Id);
                        foreach(var role in Skills31.Roles.Where(x=>x.Applies344(p.Position)))
                            results.Add(role.Key+"="+role.Score(v.Points));
                        foreach(var tactic in Tactic42.For(p.Position)) results.Add("t_"+tactic.Key+"="+tactic.Grade.Score(v.Points));
                        results.Add((v.Goalie?"G_load":"load")+"="+Skills31.Load100344(v));
                        roles+=results.Count;
                    }
                    string pool=c.DeferredAgents84.Contains(p)?"deferred":c.Reserve82.Contains(p)?"reserve":
                        c.Draft84.Unsigned.Contains(p)?"draft":c.Youth41.Contains(p)?"youth":c.Farm.Contains(p)?"farm":p.Team<0?"free":"active";
                    output.WriteLine(string.Join("\t",p.Id,o?.RatingId,o?.SourceId,pool,p.Team,p.Position,
                        v.Model,Convert.ToBase64String(v.Points),o?.Evidence,o?.Baseline1000,o?.Adjusted1000,o?.Weight100000,
                        o?.Opening100,p.Overall,p.PeakAge,p.Uses343?p.Room343:-1,v.Recovery344,
                        v.RecoveryGrade344,Archive51.For(p.Id,v.Goalie).Count(),p.DisplayAge344(c.Date),p.DevelopmentAge343(2026),
                        Tactic42.Leading344(p.Position,v.Points).Title,string.Join(",",results),p.Wage,p.ContractEnd41,
                        v.Aggression342,v.Decisiveness342,p.BirthYear,ForeignQuota.Country(p),v.Map,v.Catches,v.Shoots));
                }
            }
            Check(rows==2428 && roles==38263,"club count or roles "+rows+" "+roles);
            Console.WriteLine("PASS loaded {0} entries · {1} statistical rows · {2} role scores",all.Length,rows,roles);
        }

        internal static void Growth(Career c,string root)
        {
            var real=c.Players.Concat(c.Reserve82).Concat(c.Farm).Where(x=>x.Profile31?.Origin341?.Selection=="v6").ToArray();
            Player Find(string id)=>real.Single(x=>x.Profile31.Origin341.RatingId==id);
            foreach(string id in new[]{"nhl8482661","nhl8482730","vhl15802"})
            {
                var x=Find(id);var v=x.Profile31; var o=v.Origin341;
                Check(x.Room343==0 && !x.CanPay343(2026) && !x.Gain343(0) && o.Conflict344 &&
                    o.Opening100==(id=="nhl8482661"?8862:id=="nhl8482730"?8754:7761) &&
                    x.DevelopmentAge343(2026)==(id=="vhl15802"?36:23),"boundary "+id);
                o.Conflict344=false;
                Reject(()=>v.Check(x,0),"missing exception");
                o.Conflict344=true;
                o.Baseline1000--; o.Adjusted1000--;
                Reject(()=>v.Check(x,0),"forged potential");
                o.Baseline1000++; o.Adjusted1000++;
            }
            var d=real.First(x=>x.Profile31.Origin341.Role=="D" && x.Room343>2500 && x.Profile31.Mark("reception")<96);
            var profile=d.Profile31; var origin=profile.Origin341;
            var role=Skills341.Role("D");int at=profile.Find("reception").Index;
            int start=d.Room343;
            Check(!d.Gain343(profile.Find("faceoff").Index),"zero price");
            for(int i=0;i<3;i++)
            {
                int before=role.Score(profile.Points),room=d.Room343;
                Check(d.Gain343(at),"paid step");
                int cost=role.Score(profile.Points)-before;
                Check(cost>0 && d.Room343==room-cost*10,"debit");
            }
            var left=d.Room343;
            d.Role=Hockey.Roles[1];
            profile.Points[at]-=2;
            Skills341.Refresh(d);
            Check(left==d.Room343 && start-left==10*origin.Used100343,"role or rust refund");
            d.Ceiling--;origin.Lost343++;
            int post=d.Room343;
            Check(post==left-1000,"single injury debit");
            d.PracticeProgress=12.25;d.MinutesCredit=6.125;
            var tight=real.First(x=>x!=d && x.Room343>0 && x.Room343<100 && x.Profile31.Origin341.Role=="D" &&
                x.Profile31.Mark("passing")<99);
            Check(!tight.Gain343(tight.Profile31.Find("passing").Index),"overspend");
            string save=Path.Combine(root,"gains.hcoop");
            Saves.Write(c,save);
            var copy=Saves.Read(save);
            var after=copy.Everyone31().Concat(copy.Reserve82).Single(x=>x.Id==d.Id);
            Check(after.Room343==post && after.Profile31.Points.SequenceEqual(profile.Points) &&
                after.Profile31.Origin341.Used100343==origin.Used100343 && after.Profile31.Origin341.Lost343==1 &&
                after.Profile31.Recovery344==profile.Recovery344 && after.PracticeProgress==12.25 &&
                after.MinutesCredit==6.125 && after.Role==d.Role,"budget after reload");
            var reg=real.First(x=>x.Room343==10 && x.Profile31.Origin341.Role=="F" &&
                x.Debit344(x.Profile31.Find("shot_block").Index)==1);
            int final=reg.Profile31.Find("shot_block").Index;
            Check(reg.Gain343(final) && reg.Room343==0 && !reg.Gain343(final),"last exact debit");
            reg.Profile31.Points[final]--;
            Skills341.Refresh(reg);
            Check(reg.Room343==0 && !reg.CanPay343(2026),"no refill after exhaustion");
            Console.WriteLine("PASS growth · rounded debit, no refunds, injury, exhaustion, save and reload");
        }

        internal static void Paths(Career c,bool paid=false)
        {
            var junior=Rookies84.Create(2028,11,4,4207,new HashSet<string>(),out _,out _,out _);
            var v=junior.Profile31;
            v.Check(junior,v.Day);
            Check(v.Schema==3 && v.Model=="generated-3" && !junior.Uses343 &&
                v.Points.Length==(v.Goalie?17:24),"future prospect");
            var owned=c.Players.Where(x=>x.Team==c.Club && c.CanWear64(x)).OrderByDescending(x=>x.Overall).First();
            int sport=owned.Overall;
            owned.Spell64=new ClubSpell64{Team=c.Club,From=0,Seasons=4,Sample=12,Work=12,Duty=.85};
            int k=c.RenewalRole64(owned);
            int basis=c.BaseDemand64(owned,owned.Team,2,k,true),ask=c.RenewalAsk41(owned,2,k);
            Check(ask>basis && ask-basis<=basis*.15 && c.RenewalAsk41(owned,2,k)==ask &&
                owned.Overall==sport,"single renewal premium");
            int buyer=NhlRules82.Team("CHI");
            if(c.Players.Count(x=>x.Team==buyer)>=23)
                c.AsManager(buyer,()=>Check(c.Players.Where(x=>x.Team==buyer).OrderBy(x=>x.Overall).ToArray()
                    .Any(p=>c.CapOrder82("send",p.Id)==null),"NHL reserve"));
            var moved=c.Players.Where(x=>(x.Team==0 || x.Team==1) && x.Position!="Вратарь" &&
                x.Profile31?.Origin341?.Selection=="v6" && !x.Retired && x.ReturnDay<=c.Day && !x.InSystem)
                .First(x=>{
                    var row=c.InternationalRow85(x,buyer);
                    return (!paid || x.CanPay343(c.SeasonYear)) && row.CanOffer && !row.Entry &&
                        c.CanClose85(x,buyer,row.Fee,row.Wage,row.Years,row.Role,false,c.Date.AddDays(2))==null;
                });
            var prior=moved.Profile31;
            if(paid)
            {
                int budget=moved.Room343;
                var skill=prior.Keys.First(d=>moved.Debit344(d.Index)>0 && moved.Debit344(d.Index)*10<=budget);
                Check(moved.Gain343(skill.Index),"paid before transfer");
                Skills341.Refresh(moved);
                Check(moved.Room343<budget,"paid budget");
            }
            var points=(byte[])prior.Points.Clone();
            int room=moved.Room343;
            Routes85Checks.Transfer(c,moved,buyer);
            Check(moved.Profile31==prior && moved.Room343==room && moved.Profile31.Points.SequenceEqual(points),
                "profile across leagues");
            moved.Profile31.Check(moved,c.Day);
            var game=c.Room;
            try
            {
                // In this disposable fixture exercise the solo dispatcher against the same roster.
                c.Room=null;
                var p=c.Players.First(x=>x.Team==c.Club && !x.InSystem && x.Position=="Нападающий");
                var order=Order.Local(c,"focus",p.Id).Focus344("reception");
                Check(Decision231.Local(c,order).Ok && p.Profile31.Focus=="reception" &&
                    Decision231.Local(c,order).Repeat,"solo dispatch");
            }
            finally { c.Room=game; }
            Console.WriteLine("PASS generated rookie, renewal, reserve, transfer with unchanged budget and solo command");
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(root)||!File.Exists(Path.Combine(root,"rc6.hcoop")))return 2;
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                bool Do(string name)=>args.Length==0 || args.Contains(name);
                if(Do("previous"))Previous(root);
                var people=CoopChecks.People(3);
                people[0].Club=0;people[1].Club=1;people[2].Club=NhlRules82.Team("CHI");
                string path=Path.Combine(root,"opening.hcoop");
                if(Do("new"))
                using(var start=Session.Create(path,3,false,people,4204))
                {
                    Export(start.Model,root);
                }
                using(var s=Session.Load(path))
                {
                    var c=s.Model;
                    Check(c.ProfileSchema31==3 && c.SkillsVersion341==OpeningSkills341.Schema,"RC7 reload");
                    if(Do("cards"))Rc7Cards.Run(c,root);
                    if(Do("coop"))Rc7Coop.Run(s,s.Enter(0,people[0].Pin),s.Enter(1,people[1].Pin));
                    if(Do("career"))Rc7Career.Run(c);
                    if(Do("ice"))Rc7Ice.Run(c);
                    if(Do("growth"))Growth(c,root);
                    if(Do("paths"))Paths(c);
                }
                return 0;
            }
            catch(Exception e) {Console.WriteLine(e);return 1;}
        }
    }
}
