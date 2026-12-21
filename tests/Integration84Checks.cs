using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One prepared regular-season date, one save and one in-process order.
    internal static class Integration84Checks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("Integration84: "+detail);
        }

        static void Opening(Career c)
        {
            c.ValidateNhl82();
            c.ValidateProfiles31();
            Check(c.HasNhl82 && c.Date==new DateTime(2026,8,1) && c.Offices7.Count()==84 &&
                c.Khl7().Length==22 && c.Vhl7().Length==30 && c.NhlSchedule82(2026).Length==1344,"calendar");
            var source=NhlData82.Rows("PlayerAvailability").ToDictionary(r=>r["nhl_id"]);
            var live=c.Everyone31().Union(c.Reserve82).ToDictionary(p=>p.Id);
            var store=OpeningSkills341.Read(File.ReadAllBytes(OpeningSkills341.Location));
            Check(store.Hash==OpeningSkills341.Digest && c.SkillsHash341==store.Hash,"requires v5.1");
            Check(source.Count==2328 && c.August82.Count==source.Count &&
                c.August82.Count(a=>a.ExistingId!=null)==173,"identity counts");
            int present=0;
            foreach(var a in c.August82)
            {
                var r=source[a.NhlId];
                Check(a.Keys.All(k=>c.Identity82(k)==a) && a.PersonId==r["person_id"] &&
                    (a.ExistingId??"")==r["existing_id"] && (a.Rights??"")==r["rights_owner"],a.NhlId);
                if(a.ExistingId==null)continue;
                if(!live.TryGetValue(a.ExistingId,out var p))
                    Console.WriteLine("Linked, outside active pools: {0} {1} {2}",r["name_ru"],a.ExistingId,a.State);
                else
                {
                    Check(p.NhlId82==a.NhlId,"missing link "+p.Name);
                    present++;
                }
            }
            var club=NhlData82.Rows("Camp").ToArray();
            var free=NhlData82.Rows("FreeAgents").ToArray();
            var market=c.Players.Where(p=>p.Team<0 && c.Domestic82(c.Club,p)).ToArray();
            var roster=c.Players.Where(p=>Nhl82.Is(p.Team)).ToArray();
            var pool=roster.Concat(c.Reserve82).Concat(market).ToDictionary(p=>p.NhlId82);
            foreach(var r in club.Concat(free))
            {
                var a=c.Identity82(r["nhl_id"]);
                Check(pool.TryGetValue(a.NhlId,out var p) && p.Id==a.PersonId && p.Uses343 &&
                    (r.ContainsKey("club") ? p.Team==NhlRules82.Team(r["club"]) && p.Signed &&
                        c.Reserve82.Contains(p)==(r["group"]=="reserve") : p.Team<0 && !p.Signed),
                    "admission "+r["name"]+" "+a.PersonId);
                var row=store.Rows[a.CanonicalId];
                var v=p.Profile31;
                Check(v.Origin341.RatingId==row.Rating && v.Points.SequenceEqual(row.Points) &&
                    v.Points.Length==(v.Goalie?20:28) && p.Room343==row.Adjusted1000-10*row.Current100 &&
                    p.Overall==Skills341.Round(row.Current100/100.0),"v5.1 "+p.Name);
            }
            Check(club.Length==996 && free.Length==14 && roster.Length==727 && c.Reserve82.Count==269 &&
                market.Length==14 && roster.Count(p=>c.Identity82(p.Id).Group=="regular")==640,"pool split");
            Console.WriteLine("PASS 2328 identities, 173 links ({0} live). 640 + 87 active, 269 reserve, 14 UFA. Exact v5.1.",present);

            var pay=c.NhlPayBook82.Where(x=>x.Year==2026 && x.Kind==null).ToArray();
            Check(c.NhlPayroll82.Count==32 && pay.Length==1306 && pay.Count(x=>x.Outside)==310,"contract inventory");
            foreach(var b in c.NhlPayroll82)
            {
                var v=c.CapView82(b.Team);
                var key=NhlData82.Codes[b.Team-52];
                Check(v.Used==b.InitialCap && v.Rows.Sum(r=>r.Charge)==v.Used &&
                    c.AnnualCash82(b.Team)==10*v.Rows.Sum(r=>r.Cash) &&
                    c.Cap73(b.Team)==1144 && c.Limits41(b.Team,registered:true).Cap==10*(v.Used+NhlRules82.Upper(2026)-v.Limit),key+" projection");
                if(v.Room<0)Console.WriteLine("Opening excess USD: {0} {1}",key,-v.Room);
            }
            Check(c.CapView82(c.Club).Rows.Any(x=>x.Kept==1500000 && x.Charge==1500000),"Dallas retention");
            Console.WriteLine("PASS 32 payrolls / 1306 contracts, including 310 ledger-only.");
        }

        static string Stamp(Player p)=>string.Join("|",p.Id,p.Team,p.Wage,p.Years,p.Overall,p.Ceiling,p.Room343,
            p.Profile31.Origin341.Used100343,p.Profile31.Origin341.RatingId,Convert.ToBase64String(p.Profile31.Points));

        static void DayAndSave(Career c,string dir)
        {
            Check(c.LocalCap82("register",null)==null,"Dallas registration");
            var schedule=c.NhlSchedule82(2026);
            var first=schedule.First(f=>(f.Home==c.Club || f.Away==c.Club) &&
                schedule.Count(x=>x.Day==f.Day)>=2 && c.Schedule(2026).Any(x=>x.Day==f.Day));
            var over=c.NhlPayroll82.Where(x=>c.CapView82(x.Team).Room<0)
                .ToDictionary(x=>x.Team,x=>c.Players.Where(p=>p.Team==x.Team).ToArray());
            c.Day=first.Day-1;
            c.Advance();
            Check(c.Day==first.Day,"expected one day");
            foreach(var entry in over)
            {
                var view=c.CapView82(entry.Key);
                Console.WriteLine("{0} room USD {1}, out of active roster [{2}], LTIR [{3}]",
                    NhlData82.Codes[entry.Key-52],view.Room,string.Join(", ",entry.Value.Except(c.Players).Select(p=>p.Name)),
                    string.Join(", ",c.NhlPayroll82.Single(x=>x.Team==entry.Key).Exempt));
                Check(view.Room>=0 && c.CheckRegistration82(entry.Key)==null,"filing "+view.Team);
            }
            NhlSimulation82Checks.Run(c);
            var divisions=Projection.Year(c,2026).Divisions;
            var north=divisions.Single(d=>d.League==History5.N);
            Check(divisions.Length==4 && divisions.All(d=>d.Table.Length>0) &&
                divisions.Single(d=>d.League==History5.K).Players.Any(p=>p.Games>0) &&
                north.Players.Any(p=>p.Games>0) && north.Groups.Count(g=>g.Seed=="Уайлд-кард")==4 &&
                north.Groups.Count(g=>g.Seed=="Топ-3")==12,"standings and playoff places");
            var game=c.MatchesOn(c.Day).Single(g=>g.Home==c.Club || g.Visitors==c.Club);
            var card=game.Squad.Where(p=>p.Played && !p.Goalie && game.TeamAt(p.Side)==c.Club)
                .Select(p=>c.FindPro(p.Id)).First(p=>Archive51.For(p.Id,false).Any(x=>x.League==History5.N));
            var rows=Projection.Seasons51(c,card);
            Check(rows.Any(x=>x.Year<2026 && x.League==History5.N) &&
                rows.Single(x=>x.Year==2026 && x.League==History5.N && x.Stage=="Регулярка").Games==1 &&
                c.View31(card).Skills.All(s=>s.Value==card.Profile31.Mark(s.Key).ToString()),"card "+card.Name);
            using(var office=new Office(i=>Path.Combine(dir,"office-"+i+".xml")))
            {
                office.Opacity=0;
                office.Show();
                Application.DoEvents();
                office.CheckSeasonCards51(c);
                office.Close();
            }
            var part=c.Players.Concat(c.Reserve82).First(p=>Nhl82.Is(p.Team) && p.Uses343 &&
                p.Room343>0 && p.Room343<1000 && p.CanPay343(2026));
            int before=part.Room343;
            var role=Skills341.Role(part.Profile31.Origin341.Role);
            var index=part.Profile31.Keys.First(d=>part.Profile31.Points[d.Index]<99 &&
                role.Cost343(d.Index)>0 && role.Cost343(d.Index)*10<=before).Index;
            Check(part.Gain343(index),"fractional room");
            Skills341.Refresh(part);
            Check(part.Room343==before-10*role.Cost343(index),"fractional debit");
            var state=c.Players.Concat(c.Reserve82).Where(p=>p.Uses343).ToDictionary(p=>p.Id,Stamp);
            var path=Path.Combine(dir,"integration.xml");
            Saves.Write(c,path);
            var restored=Saves.Read(path);
            var actual=restored.Players.Concat(restored.Reserve82).Where(p=>p.Uses343).ToArray();
            Check(actual.Length==state.Count && actual.All(p=>state[p.Id]==Stamp(p)) &&
                restored.Club==c.Club && restored.Day==c.Day && restored.CapView82(c.Club).Used==c.CapView82(c.Club).Used &&
                restored.Identity82(card.NhlId82).PersonId==card.Id &&
                Wire.Json().Serialize(rows)==Wire.Json().Serialize(Projection.Seasons51(restored,restored.FindPro(card.Id))),
                "saved roster, fractions and history");
            Console.WriteLine("PASS {0:yyyy-MM-dd}, {1} history rows for {2}, fractional room {3} -> {4} thousandths, {5} profiles restored.",
                c.Date,rows.Length,card.Name,before,part.Room343,state.Count);
        }

        static void Mixed(string path,int team)
        {
            var people=CoopChecks.People(2);
            people[1].Club=team;
            using(var s=Session.Create(path,2,false,people,8268))
            {
                var host=s.Enter(0,people[0].Pin);
                var guest=s.Enter(1,people[1].Pin);
                var khl=CoopChecks.See(s,host);
                var nhl=CoopChecks.See(s,guest);
                Check(!s.Lan && khl.Cap82==null && nhl.Cap82!=null && khl.League.North82.Length==32 &&
                    nhl.League.Table.Length==22 && nhl.League.Lower24.Length==30,"mixed views");
                var json=Wire.Json().Serialize(nhl);
                Check(Encoding.UTF8.GetByteCount(json)<Wire.Limit &&
                    !new[]{"Profile31","Origin341","Adjusted1000","NhlPayBook82","Ceiling","RatingId","August82"}.Any(json.Contains),
                    "private data in guest overview");
                foreach(bool goalie in new[]{true,false})
                {
                    var p=s.Model.Players.First(x=>x.Team==team && x.Profile31.Goalie==goalie &&
                        PublicPositions32.Hand(s.Model,x)!="?");
                    CardInfo Card(Authority a)
                    {
                        var r=s.Handle(a,new Query{Kind="card",Target=p.Id});
                        Check(r.Card!=null,"missing card "+p.Name+" "+r.Result.Text);
                        return r.Card;
                    }
                    var own=Card(guest);
                    var foreign=Card(host);
                    Check(own.Hand==foreign.Hand && own.Hand!="?" && own.Skills.Count==(goalie?20:28) &&
                        own.Skills.All(k=>k.Value==p.Profile31.Mark(k.Key).ToString()) &&
                        foreign.Skills.Values.All(v=>v=="?" || v.Contains("–")) && foreign.Focus==null,"public hand/private skills");
                }
                var order=Order.Make(nhl,"load").With(1);
                var sent=s.Handle(guest,DeskCommands231.Request(order));
                Check(sent.Result.Ok && s.Model.PracticePlan[team]==1 && s.Model.Club==khl.Club && s.Model.Day==0,
                    "in-process order "+sent.Result.Text);
                Console.WriteLine("PASS KHL / NHL mixed desk, one training order, public grip and catch, private projections.");
            }
        }

        [STAThread] static int Main(string[] args)
        {
            string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ho-integration-"+Guid.NewGuid().ToString("N"))).FullName;
            try
            {
                Console.OutputEncoding=Encoding.UTF8;
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                int team=NhlRules82.Team("DAL");
                if(!args.Contains("mixed"))
                {
                    var c=Career.NewOffice31(team,8293,true);
                    Opening(c);
                    DayAndSave(c,dir);
                }
                Mixed(Path.Combine(dir,"mixed.hcoop"),team);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
            finally
            {
                foreach(var file in new[]{"office-0.xml","integration.xml","mixed.hcoop","mixed.hcoop.bak"})
                    File.Delete(Path.Combine(dir,file));
                if(!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
            }
        }
    }
}
