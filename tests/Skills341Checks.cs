using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;

namespace HockeyOffice
{
    internal static class Skills341Checks
    {
        static void Check(bool ok,string text)
        {
            if(!ok) throw new InvalidDataException(text);
        }
        static readonly string Root=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));
        static string PathTo(string name)=>Path.Combine(Root,name);
        static Dictionary<string,string[]> Rows(string file)=>File.ReadAllLines(PathTo(file))
            .Skip(1).Select(x=>x.Split(';')).ToDictionary(r=>r[0]);
        // Retain the G341 harness as a compatibility check on the G342 pack. The old
        // fixture supplies the frozen games count only. New opening data are independently
        // checked against the research output outside the executable.
        static Dictionary<string,string[]> Expected()
        {
            var previous=Rows("expected341.csv");
            return OpeningSkills341.Read(File.ReadAllBytes(OpeningSkills341.Location)).Rows.Values.ToDictionary(x=>x.Id,x=>
                new[]{x.Id,x.Current100.ToString(),x.Base1000.ToString(),x.Adjusted1000.ToString(),
                    x.Future100000.ToString(),Convert.ToBase64String(x.Points),x.League,previous[x.Id][7],
                    x.Grades.Count(g=>g!='E').ToString(),x.Rating});
        }
        static string Sport(Player p)=>string.Join("|",p.Id,p.Position,p.Overall,p.Rhythm,p.Role,
            p.Profile31?.Map,p.Profile31?.Shoots,p.Profile31?.Catches,p.FaceoffRating,
            p.Discipline,p.Teamwork,p.Leadership,p.NaturalFitness,p.HockeySense,p.HeightCm,p.BaseWeightKg,
            string.Join(",",p.Familiarity??new double[0]),
            string.Join(",",p.Attributes),p.Profile31==null?"":Convert.ToBase64String(p.Profile31.Points));
        static string Signature(Career c)
        {
            var lineup=c.ClubSelection();
            var roles=c.LineRoles42(lineup);
            string rows=string.Join("\n",c.Everyone31().OrderBy(p=>p.Id,StringComparer.Ordinal).Select(Sport))
                +"\n"+string.Join(",",lineup.All.Select(p=>p.Id))+"\n"+
                string.Join(",",roles.OrderBy(x=>x.Key,StringComparer.Ordinal).Select(x=>x.Key+"="+x.Value.Key));
            using(var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(rows))).Replace("-","");
        }
        static void VerifyOpening(Career c)
        {
            var original=Rows("old341/g42.csv");
            var expected=Expected();
            var roster=c.Everyone31().ToDictionary(p=>p.Id);
            var active=expected.Values.Where(r=>r[6]=="KHL" || r[6]=="VHL").ToArray();
            int count=0, corrected=0;
            var comparison=new List<string>{"id;league;name;position;old;new;delta;v4;games25;personal;group"};
            foreach(var r in active)
            {
                var p=roster[r[0]]; var v=p.Profile31; var o=v.Origin341;
                var before=original[p.Id];
                var now=string.Join(";",p.Name,p.Team,p.AffiliateId,p.Position,p.BirthYear,p.Wage,p.Years,
                    p.ContractEnd41,p.JuniorRights,p.TwoWay);
                Check(now==string.Join(";",before.Skip(1).Take(10)),p.Id+" contract: "+now+" vs "+string.Join(";",before.Skip(1).Take(10)));
                Check(p.Jersey==int.Parse(before[14]) && p.Rhythm==double.Parse(before[12]) && (p.Role??"")==before[13],p.Id+" form or promise");
                Check(o!=null && o.RatingId==r[9] && o.Opening100==int.Parse(r[1]) &&
                    Skills341.Round(o.Opening100/100.0)==p.Overall && o.Baseline1000==int.Parse(r[2]) &&
                    o.Adjusted1000==int.Parse(r[3]) && o.Weight100000==int.Parse(r[4]) &&
                    Convert.ToBase64String(v.Points)==r[5],p.Id+" disagrees with source");
                Check(p.StartingMarketRating==p.Overall,p.Id+" stale market origin");
                Check(c.MarketFactors41(p).Last==0,p.Id+" double-counted scoring prior");
                count+=v.Points.Length;
                if(o.Adjusted1000!=o.Baseline1000) corrected++;
                var old=int.Parse(before[11]);
                comparison.Add(string.Join(";",p.Id,r[6],p.Name,p.Position,old,p.Overall,p.Overall-old,
                    o.Opening100/100.0,r[7],r[8],v.Points.Length-int.Parse(r[8])));
            }
            Check(active.Length==1432 && count==38864 && corrected==16,"register counts "+count+" "+corrected);
            Check(original.Keys.All(roster.ContainsKey) && c.Players.Count+c.Farm.Count+c.Independent41.Count==original.Count,
                "G4.2 player pool");
            Check(c.Everyone31().Where(x=>x.Id.StartsWith("academy-")).All(x=>!x.Detailed341),"generated cohort");
            foreach(string k in new[]{"sim100041","sim100254","sim100386","vhl44424"})
                Check(roster[k].Profile31.Origin341.Selection=="v4" && roster[k].Profile31.Origin341.Evidence.All(x=>x=='E'),k);
            File.WriteAllLines(PathTo("comparison342.csv"),comparison,new UTF8Encoding(true));
            Console.WriteLine("PASS 1432 IDs, {0} identical values, G4.2 roster / terms / roles / numbers, {1} adjusted. Total v4 {2}",
                count,corrected,roster.Values.Count(x=>x.Detailed341));
        }
        static void WorldTerms(Career world)
        {
            var old=Rows("old341/g42-office.csv");
            var roster=world.Everyone31().ToDictionary(p=>p.Id);
            var expected=Expected().Values.Where(r=>r[6]=="KHL" || r[6]=="VHL").ToArray();
            foreach(var r in expected)
            {
                var p=roster[r[0]];
                string live=string.Join(";",p.Id,p.Team,p.AffiliateId,p.Wage,p.Years,p.ContractEnd41,p.JuniorRights,p.TwoWay,
                    p.Role,p.Jersey,p.BirthYear,p.Position);
                string original=string.Join(";",old[p.Id]);
                Check(live==original,"world terms "+live+" vs "+original);
                Check(p.Detailed341 && Convert.ToBase64String(p.Profile31.Points)==r[5] &&
                    p.Overall==Skills341.Round(int.Parse(r[1])/100.0),"world profile "+p.Id);
            }
            Check(expected.Length==1432 && world.World73 && world.Vhl7().Count()==30,"VHL world");
            Console.WriteLine("PASS playable KHL and VHL, all 1432 agreements, rights, roles, numbers and profiles");
        }
        static void Pack()
        {
            var bytes=File.ReadAllBytes(OpeningSkills341.Location);
            var data=OpeningSkills341.Read(bytes);
            bool rejected=false;
            try { OpeningSkills341.Read(bytes.Take(bytes.Length/2).ToArray()); }
            catch(InvalidDataException){rejected=true;}
            Check(rejected,"corrupt pack accepted");
            Check(NhlSkills341.RatingId(8485673)=="sim100041" && OpeningSkills341.RatingId("KHL","sim100041")=="sim100041","alias");
            Check(OpeningSkills341.RatingId("VHL","sim100041")==null && NhlSkills341.RatingId(0)==null,"invalid registry");
            foreach(var r in new[]{data.Rows.Values.First(x=>x.League=="NHL" && x.Kind=="F" && x.Alias==""),
                    data.Rows.Values.First(x=>x.League=="NHL" && x.Kind=="G" && x.Alias==""),
                    data.Rows.Values.First(x=>x.League=="NHL" && x.Future100000!=0 && x.Alias=="")})
            {
                int id=int.Parse(r.Id.Substring(3));
                var p=new Player{Id="nhl:"+id,Position=r.Position,BirthYear=r.Birth,Wage=55,Team=66,Years=3};
                Check(NhlSkills341.TryApply(p,id) && p.Wage==55 && p.Team==66 && p.Years==3 &&
                    p.Profile31.Points.SequenceEqual(r.Points) && p.Profile31.Origin341.RatingId==r.Rating,"NHL adapter");
                Check(!NhlSkills341.TryApply(p,id),"second import");
                Check(!NhlSkills341.TryApply(new Player{Id="other",Name=p.Name,Position=p.Position,BirthYear=r.Birth},id),"same name");
            }
            Console.WriteLine("PASS pack schema, checksum, 3623 people / 25 corrected, NHL forward, goalie, adjustment, aliases");
        }
        static void DateBoundary()
        {
            var cutoff=new DateTime(2026,8,1);
            foreach(string name in new[]{"LeagueSkillInputs.csv","PlayerRates.csv"})
            {
                var rows=LeagueData.ReadRows(name);
                Check(rows.Length==(name=="PlayerRates.csv"?473:406) && rows.All(r=>r[1]=="2025"),name);
                Check(!LeagueData.Observed341(name,new[]{"x","2026"},cutoff) &&
                    !LeagueData.Observed341(name,new[]{"x",""},cutoff) &&
                    !LeagueData.Observed341(name,new[]{"x","2025"},new DateTime(2026,1,1)) &&
                    LeagueData.Observed341(name,new[]{"x","2026"},new DateTime(2027,8,1)),"date selection");
            }
            Check(!LeagueData.ReadRows("PlayerEvidence.csv").Any() && !LeagueData.ReadRows("PlayerContext.csv").Any(),"undated rows");
            Console.WriteLine("PASS observed through 2025/26 only, undated inputs excluded");
        }
        static void RoundTrip(Career c,string dir)
        {
            var p=c.Everyone31().First(x=>x.Detailed341 && x.Profile31.Origin341.Weight100000>0 && x.GrowthRoom341>0 &&
                x.Profile31.Origin341.Adjusted1000-x.Profile31.Origin341.Baseline1000<600);
            var o=p.Profile31.Origin341;
            double room=p.GrowthRoom341,fast=Development33.Trainability(p,2026);
            Check(Math.Abs(room-(o.AdjustedPotential-Skills341.Level(p)))<1e-8,"fractional room");
            int adjusted=o.Adjusted1000,limit=p.Ceiling;
            string initial=Sport(p);
            o.Adjusted1000=o.Baseline1000; p.Ceiling=Skills341.Round(o.BaselinePotential);
            Check(Sport(p)==initial && fast>Development33.Trainability(p,2026),"correction influences development only");
            o.Adjusted1000=adjusted; p.Ceiling=limit;
            string path=Path.Combine(dir,"round.xml");
            Saves.Write(c,path);
            var after=Saves.Read(path);
            var same=after.Everyone31().Single(x=>x.Id==p.Id);
            Check(Sport(same)==initial && same.Profile31.Origin341.Baseline1000==o.Baseline1000 &&
                same.Profile31.Origin341.Adjusted1000==adjusted && Math.Abs(same.GrowthRoom341-room)<1e-8 &&
                after.SkillsHash341==OpeningSkills341.Digest,"v4 roundtrip");
            var rival=after.Players.First(x=>x.Team==1 && x.Detailed341);
            double market=after.Rank419(rival,0),price=after.Assess419(0,null,rival).Required;
            rival.Ceiling=1; rival.Profile31.Origin341.Adjusted1000=1000;
            Check(after.Rank419(rival,0)==market && after.Assess419(0,null,rival).Required==price,"AI sees hidden potential");
            var rookie=after.Players.First(x=>x.Detailed341 && x.AgeIn(2026)<23 && x.GrowthRoom341>4);
            var old=(byte[])rookie.Profile31.Points.Clone();
            rookie.MinutesCredit=106;
            after.IceGrowth33(rookie,18,League33.Khl,75);
            Check(!old.SequenceEqual(rookie.Profile31.Points) && rookie.Overall==Skills341.Round(Skills341.Level(rookie)),"growth projection");
            var veteran=after.Players.First(x=>x.Detailed341 && x.AgeIn(2026)>=36);
            var original=(byte[])veteran.Profile31.Points.Clone();
            typeof(Career).GetMethod("AgeSeason33",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(after,new object[]{veteran});
            Check(!original.SequenceEqual(veteran.Profile31.Points) && veteran.Overall==Skills341.Round(Skills341.Level(veteran)),"age projection");
            var legacy=Saves.Read(PathTo("old341/previous.xml"));
            var oldPlayer=legacy.FindPro("aim");
            Check(!legacy.HasSkills341 && oldPlayer.Profile31.Model=="projection-1" && oldPlayer.Profile31.Mark("passing")==91 &&
                oldPlayer.PracticeProgress==12.375 && !legacy.Everyone31().Any(x=>x.Detailed341),"G4.2 save overwritten");
            Console.WriteLine("PASS old and new save, fractions, growth, aging and AI privacy");
        }
        static void SessionCheck(string dir)
        {
            string path=Path.Combine(dir,"host.hcoop");
            using(var s=Session.Create(path,2,false,CoopChecks.People(2),42191))
            {
                var host=s.Enter(0,"6100"); var guest=s.Enter(1,"6101");
                var v=CoopChecks.See(s,host);
                WorldTerms(s.Model);
                var local=Saves.Read(path); local.Room=null;local.ClubDesks23.Clear();
                string id=v.Sport.Forwards.First();
                var player=s.Model.FindPro(id);
                Check(player.Detailed341 && Sport(local.FindPro(id))==Sport(player),"host player");
                var request=Order.Make(v,"focus",id).Focus344("passing");
                var solo=Decision231.Local(local,Order.Local(local,"focus",id).Focus344("passing"));
                var result=s.Handle(host,DeskCommands231.Request(request)).Result;
                Check(solo.Ok && result.Ok && player.Profile31.Focus==local.FindPro(id).Profile31.Focus &&
                    solo.Text==result.Text && s.Handle(host,DeskCommands231.Request(request)).Result.Repeat,"shared decision");
                var foreign=CoopChecks.See(s,guest);
                CoopChecks.Send(s,guest,Order.Make(foreign,"focus",id).Focus344("reception"),false);
                var reply=s.Handle(guest,new Query{Kind="card",Target=id});
                string json=Wire.Json().Serialize(reply);
                Check(reply.Card!=null && reply.Card.Notes231.Body==null &&
                    new[]{"\"Ceiling\"","Origin341","Adjusted1000","Baseline1000","RatingId","PriorMask","\"Points\":["}
                    .All(x=>!json.Contains(x)),"private host data");
                Console.WriteLine("PASS in-process solo / host, duplicate, foreign command, guest privacy");
            }
        }
        static void ShortMatch(Career c,string dir)
        {
            var m=c.CreateMatch(0,1,new[]{1,2},new Player[2],true,42191);
            Check(c.PlaySlice(m,300) && m.Live418!=null && m.ClockSeconds>0,"opening shift");
            foreach(var t in m.Live418)
            {
                var p=c.FindPro(t.Id);
                Check(p.Profile31.Points.SequenceEqual(t.Points) && t.Prior==0,"live detail "+t.Id);
            }
            var path=Path.Combine(dir,"match.xml");
            Saves.Write(c,path);
            var loaded=Saves.Read(path).Games.Last();
            loaded.Step(5);m.Step(5);
            Check(m.Score.SequenceEqual(loaded.Score) && m.PuckX==loaded.PuckX && m.Carrier==loaded.Carrier,
                "resume changed match");
            Console.WriteLine("PASS one short simulation {0}s / {1} live skaters and goalies / {2} shots / {3} passes, resume",
                m.ClockSeconds,m.Live418.Length,m.ShotLog.Count,m.CompletedPasses.Sum());
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                Console.OutputEncoding=Encoding.UTF8;
                var dir=Directory.CreateDirectory(PathTo("checks342-extended-"+Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                var c=Career.NewOffice31(0,42191);
                var vhl=Career.NewOffice31(Registry7.First,42191,solo73:true);
                WorldTerms(vhl);
                string sig=Signature(c)+" "+Signature(vhl);
                if(args.Length>0 && args[0]=="contrast"){
                    Check(sig==File.ReadAllText(PathTo("sport342.txt")),"real future rows had an effect");
                    Console.WriteLine("PASS counterfactual opening "+sig);return 0;
                }
                File.WriteAllText(PathTo("sport342.txt"),sig);
                Console.WriteLine("Opening "+sig);
                Pack();DateBoundary();VerifyOpening(c);RoundTrip(c,dir);SessionCheck(dir);
                if(!args.Contains("opening")) ShortMatch(c,dir);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
