using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Globalization;

namespace HockeyOffice
{
    internal static class CoachYear18
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Encoding.UTF8;
            Rosters15.Root=Directory.CreateDirectory("artifacts/coachyear18-"+Guid.NewGuid().ToString("N")).FullName;
            Console.WriteLine(Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                Career.TestYear18(args);
                Console.WriteLine("PASS CoachYear18");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal static void TestYear18(string[] args)
        {
            if(args.Length>0 && args[0]=="market"){CompareOpening18(args[1]);return;}
            if(args.Length>0 && args[0]=="live"){LiveYear18(args[1]);return;}
            if(args.Length>0 && args[0]=="audit")
            {
                foreach(string file in args.Skip(1))AuditYear18(file);
                return;
            }
            Scenarios18();
        }

        // Same engine, two new-world datasets. Simulate only the opening of a
        // post on day 75. Count people, then clubs with an actionable offer.
        static void CompareOpening18(string file)
        {
            var oldNames=new HashSet<string>(Saves.Read(file).PeopleMarket.Select(p=>p.Name));
            foreach(bool expanded in new[]{false,true})
            {
                var c=expanded?Fresh15(0):Saves.Read(file);
                Check17(c.Day==0 && c.PeopleMarket.Any(p=>p.Name=="Люк Ричардсон")==expanded,"opening data isolation");
                var copy=Reload15(c,"opening-"+expanded);
                Check17(Fingerprint18(copy)==Fingerprint18(c) && CoachHash18(copy)==CoachHash18(c),"opening preserved");
                foreach(var league in c.Playing16.Where(t=>League18(c,t)!="KHL").GroupBy(t=>League18(c,t)))
                {
                    c=expanded?Fresh15(0):Saves.Read(file);
                    c.Day=75;
                    int named=0,proposals=0,clubs=0;
                    var eligible=new List<StaffContract>();
                    foreach(int t in league)
                    {
                        Vacate18(c,t);
                        var actor=c.Computer232(t);
                        var assistants=c.StaffDeals.Where(a=>a.Club==t && (a.Role==1 || a.Role==2) && Named18(a.Name)).ToArray();
                        named+=assistants.Length;
                        var ok=assistants.Where(a=>c.VacancyTrial232(actor,a,false).Ok).ToArray();
                        if(ok.Length>0){clubs++;eligible.Add(ok[0]);}
                        proposals+=ok.Length;
                    }
                    Console.WriteLine($"{league.Key} expanded={expanded}, named={named}, offers={proposals}, clubs={clubs}/{league.Count()}");
                    bool lower=league.Key=="VHL";
                    Check17(named==(expanded?(lower?54:64):(lower?9:17)) && proposals==named &&
                        clubs==(expanded?league.Count():lower?5:10),"opening role and actionable offer count");
                    if(!expanded)continue;
                    var d=eligible.First(x=>!oldNames.Contains(x.Name));
                    int team=d.Club;
                    long cash=c.Money(team);
                    Check17(c.VacancyTrial232(c.Computer232(team),d,true).Applied &&
                        c.Post23(team,0)==d && c.Money(team)==cash,"trial in "+league.Key);
                    c.Adjust14(team,3500000000);c.Changed62(team);
                    var branch=Reload15(c,"trial-"+league.Key);
                    foreach(var z in new[]{c,branch})
                    {
                        Period18(z,team,10);
                        if(z.Office62(team).Board17.Interim!=null)Period18(z,team,10);
                        Check17(z.Post23(team,0)?.Name==d.Name && z.NamedStaff41(d.Name).Role==0 &&
                            z.Office62(team).Board17.Interim==null && z.StaffDeals.Count(a=>a.Name==d.Name)==1,"promotion in "+league.Key);
                    }
                    Check17(Fingerprint18(c)==Fingerprint18(branch),"trial replay in "+league.Key);
                    Console.WriteLine("promoted "+d.Name+" "+Hockey.Clubs[team]);
                }
            }
        }

        // Audit a sealed legacy world before advancing or evaluating. Do not assign
        // a current employee to games for which actual bench evidence is missing.
        static void AuditYear18(string file)
        {
            var c=Saves.Read(file);
            Console.WriteLine(Path.GetFileName(file)+" year="+c.SeasonYear);
            var all=c.SeasonMatches(c.SeasonYear).Where(m=>m.Period==3 && !m.Forfeit && m.Stage==1).ToArray();
            foreach(var league in c.Playing16.GroupBy(t=>League18(c,t)))
            {
                var teams=new HashSet<int>(league);
                var people=c.StaffRecords.Where(r=>teams.Contains(r.Team) && r.Games>0).ToArray();
                var fixtures=all.Where(m=>teams.Contains(m.Home)).ToArray();
                Split18(c,teams,fixtures,league.Key);
                int total=fixtures.Length,fast=0,power=0,converted=0,shots=0,allowed=0,nominal=0;
                foreach(var m in fixtures)
                {
                    if(m.PowerHome41>=0 && m.PowerAway41>=0)
                    {
                        power+=m.PowerHome41+m.PowerAway41;
                        converted+=m.PowerGoals.Sum();
                    }
                    foreach(var keeper in m.Squad.Where(x=>x.Goalie))
                    {
                        shots+=keeper.Saves+keeper.Against;
                        allowed+=keeper.Against;
                    }
                    nominal+=m.MatchPoints.Sum();
                }
                if(league.Key=="VHL")
                foreach(var m in c.VhlGames.Where(m=>m.Year==c.SeasonYear && m.Stage==0 && !m.Forfeit24))
                {
                    total++;
                    if(!m.Full24)fast++;
                    nominal+=m.Extra?3:2;
                    foreach(var keeper in Sheets24.Unpack(m.Sheet24).Where(x=>x.Goalie))
                    {
                        shots+=keeper.Saves+keeper.Against;
                        allowed+=keeper.Against;
                    }
                }
                Console.WriteLine($"{league.Key} games={total}, fast={fast}, staffGames={people.Sum(r=>r.Games)}/{total*10}, clubs={people.Select(x=>x.Team).Distinct().Count()}/{teams.Count}, points={nominal}/{4*total}, special={converted}/{power}, conceded={allowed}/{shots}");
            }
        }

        static string CoachHash18(Career c)
        {
            var xml=new System.Xml.Serialization.XmlSerializer(typeof(List<StaffRecord>));
            using(var output=new StringWriter())
            {
                xml.Serialize(output,c.StaffRecords);
                return output.ToString();
            }
        }

        static void LiveYear18(string folder)
        {
            foreach(string name in new[]{"K1-851","V2-851","K2-364"})
            {
                var c=Saves.Read(Path.Combine(folder,name+".xml"));
                int initial=c.Day,year=c.SeasonYear;
                Check17(c.StaffRecords.All(r=>r.Work18.Count==0) &&
                    !c.PeopleMarket.Any(p=>p.Name=="Люк Ричардсон"),"unchanged legacy roster");
                c.Advance();
                var d=Reload15(c,"year-"+name);
                Check17(CoachHash18(c)==CoachHash18(d),"legacy staff roundtrip");
                int days=name=="K2-364"?2:3;
                for(int i=1;i<days;i++)
                {
                    c.Advance();d.Advance();
                    Check17(CoachHash18(c)==CoachHash18(d) && Fingerprint18(c)==Fingerprint18(d),"continued year "+name);
                }
                Console.WriteLine(name+" through "+c.Day);
                if(c.SeasonYear!=year)
                {
                    Check17(c.StaffRecords.All(r=>r.Games==0 && r.Work18.Count==0) &&
                        c.StaffRecords.Any(r=>r.Trend18.Count==1),"including legacy placeholders");
                    continue;
                }
                var spans=c.StaffRecords.SelectMany(r=>r.Work18).ToArray();
                var low=c.VhlGames.Where(g=>g.Year==year && g.Day>initial && !g.Forfeit24 && g.Stage==0).ToArray();
                var fast=low.Where(g=>!g.Full24).ToArray();
                var full=low.Where(g=>g.Full24).ToArray();
                Console.WriteLine($"Fast {fast.Length}, full {full.Length}, staff observations "+
                    string.Join("/",Enumerable.Range(0,3).Select(i=>spans.Where(x=>x.League==i).Sum(x=>x.Games))));
                Check17(spans.Any(x=>x.Fast && x.Role==3 && x.Attempts>0) &&
                    spans.All(x=>!x.Fast || x.Role==3 || x.Attempts==0),"abbreviated evidence");
                foreach(var x in spans.Where(x=>x.League==1))
                {
                    int id=Registry7.VId(x.Team);
                    Check17(x.Games<=(x.Fast?fast:full).Count(g=>g.Home==id || g.Away==id),"one appearance per fixture");
                }
                Check17(spans.Any(x=>x.League==0) && spans.Any(x=>x.League==2) &&
                    (full.Length==0 || spans.Any(x=>x.League==1 && !x.Fast)),"league and format coverage");
                if(name=="V2-851")Check17(full.Length>0,"VHL managed game");
                Check17(spans.Where(x=>x.Role==3).All(x=>x.Attempts>=x.Goals),"shots");
            }
        }

        static CoachSpan18 Example18(int t,int job,int games,int points,int expect,int attempts=0,int goals=0)
        {
            return new CoachSpan18{Year=2026,Team=t,Role=job,LastDay=75,Games=games,
                Expected=games*expect,Points=points,Attempts=attempts,Goals=goals};
        }

        static void Scenarios18()
        {
            var c=Fresh15(0);c.Day=75;
            int Rate(CoachSpan18 x,params CoachSpan18[] peer)
            {
                var r=new StaffRecord{Games=x.Games,Work18={x}};
                return c.AssessYear18(r,peer);
            }
            int low=Rate(Example18(0,0,48,54,410));
            int high=Rate(Example18(0,0,48,54,700));
            int neutral=Rate(Example18(0,0,48,54,562));
            Console.WriteLine($"54 points in 48 games, expectations .41/.562/.70 => {low}/{neutral}/{high}");
            Check17(low>0 && high<0 && neutral==0,"same points, different expectation");
            Check17(Rate(Example18(0,0,6,12,300))==0 && Rate(Example18(0,0,11,0,700))==0 &&
                Rate(Example18(0,0,48,96,270))==3 && Rate(Example18(0,0,48,0,700))==-3,"small samples and caps");
            var good=Example18(0,0,48,54,562);good.Playoff=16;good.Wins=14;
            var bad=Example18(0,0,48,54,562);bad.Playoff=16;bad.Wins=2;
            Check17(Rate(good)>Rate(bad),"bounded playoff component");
            var sample=new AvailabilityV2{Day=c.Day};
            c.slateV2[0]=sample;
            int healthy=c.ExpectStaff18(0,1,true,out var none);
            sample.Missing=5;sample.StarOut=true;
            int hurt=c.ExpectStaff18(0,1,true,out var missing);
            Check17(!none && missing && hurt<healthy && c.ExpectStaff18(0,1,false,out var flag)<hurt,"pregame and home");
            int pp=Rate(Example18(0,1,48,54,562,150,52),Example18(1,1,48,54,562,150,27));
            int pk=Rate(Example18(0,2,48,54,562,150,52),Example18(1,2,48,54,562,150,27));
            int gk=Rate(Example18(0,3,48,54,562,1500,100),Example18(1,3,48,54,562,1500,165));
            Check17(pp==2 && pk==-2 && gk==2 && Rate(Example18(0,1,48,54,562,20,20),Example18(1,1,48,54,562,150,27))==0,
                "specialist sample sizes and direction");
            var different=Example18(1,3,48,54,562,1500,165);different.League=1;
            var same=Example18(0,3,48,54,562,1500,100);same.League=1;same.Fast=true;
            Check17(Rate(same,different)==0,"separate simulation formats");
            same.League=0;same.Fast=false;
            Check17(Rate(same,different)==0 && Rate(Example18(0,1,48,96,300))==1,"separate leagues and limited fallback");
            Console.WriteLine($"healthy={healthy} hurt={hurt}, PP/PK/goalies {pp}/{pk}/{gk}");

            var one=Example18(0,1,24,46,500);
            var two=Example18(2,0,24,0,600);
            var split=new StaffRecord{Games=48,Work18={one,two}};
            int oldPost=c.AssessYear18(split,new[]{one,two});
            Check17(oldPost<0 && split.LastReview.Contains(Hockey.Clubs[0]) && split.LastReview.Contains(Hockey.Clubs[2]),
                "transfer and promotion");
            var former=c.PeopleMarket.First(p=>p.Origin==StaffPool18.Break);
            var idle=new StaffRecord();
            Check17(c.AnnualChange18(idle,former,null,null)==0 && c.AnnualChange18(idle,former,null,null)==-1 &&
                c.AnnualChange18(idle,former,new StaffContract(),null)==0 && idle.Idle==0,"only actual idle years decline");

            var game=new PeriodGame{Home=0,Away=1,Day=75,Stage=1,Period=3,Forfeit=true,MatchPoints=new[]{2,0}};
            c.RecordBench(game);
            game.Forfeit=false;game.Stage=0;c.RecordBench(game);
            Check17(c.StaffRecords.All(r=>r.Work18.Count==0),"technical and preseason");
            game.Stage=1;game.PowerHome41=3;game.PowerAway41=2;
            game.PowerGoals=new[]{1,0};game.Score=new[]{3,1};
            c.RecordBench(game);c.RecordBench(game);
            var contract=c.Post23(0,1);
            var log=c.StaffRecords.Single(r=>r.Name==contract.Name);
            Check17(c.Development18(contract.Name,0).Contains("— 11."),"remaining games before review");
            Check17(log.Games==1 && log.Work18.Single().Attempts==3 && log.Work18.Single().Goals==1,"duplicate and side");
            var head=c.Post23(0,0);
            c.RemoveStaff232(head);contract.Role=0;
            c.Day++;game.Day++;
            c.RecordBench(game);
            Check17(log.Games==2 && log.Work18.Count==2 && log.Work18.Last().Role==0,"actual post change");
            log.Work18.First().Goals=4;
            try{c.ValidateStaffYear18();throw new Exception("invalid tally accepted");}catch(InvalidDataException){}
            log.Work18.First().Goals=1;

            var world=Fresh15(0);
            world.Day=75;
            var chief=world.Head(0);var deputy=world.Post23(0,1);
            int style=world.HeadStyle(0,0),skill=world.StaffValue(1,0);
            var plus=Example18(0,0,48,75,500);
            var minus=Example18(0,1,48,54,562,150,8);
            world.StaffRecords.Add(new StaffRecord{Name=chief.Name,Team=0,Games=48,Work18={plus}});
            world.StaffRecords.Add(new StaffRecord{Name=deputy.Name,Team=0,Games=48,Work18={minus}});
            world.StaffRecords.Add(new StaffRecord{Name=world.Post23(1,1).Name,Team=1,Games=48,
                Work18={Example18(1,1,48,54,562,150,45)}});
            Check17(world.Development18(chief.Name,0).Contains("при прогнозе") &&
                !world.Development18(chief.Name,1).Contains("при прогнозе"),"private forecast");
            var copy=Reload15(world,"observations");
            Check17(CoachHash18(copy)==CoachHash18(world),"work saved");
            foreach(var z in new[]{world,copy})
            {
                z.EvaluateStaff();
                string first=CoachHash18(z);
                z.EvaluateStaff();
                Check17(first==CoachHash18(z) && z.StaffRecords.All(r=>r.Work18.Count==0 && r.Games==0),"once a season");
                Check17(z.HeadStyle(0,0)>style && z.StaffValue(1,0)<skill &&
                    z.Grade(z.NamedStaff41(deputy.Name))==z.StaffValue(1,0),"actual staff and style");
                Check17(z.Development18(chief.Name,0).Contains("2026") &&
                    z.Inbox.Any(x=>x.Subject=="Итоги работы штаба"),"trend and mail");
            }
            Check17(CoachHash18(copy)==CoachHash18(world) && CoachHash18(Reload15(copy,"ratings"))==CoachHash18(world),
                "annual roundtrip");
            Console.WriteLine($"head style {style}->{world.HeadStyle(0,0)}, assistant {skill}->{world.StaffValue(1,0)}");
        }

        // Anonymous club-level stability diagnostic on completed regular seasons.
        // Never reconstruct a coach, a missing event or the strengths of an earlier lineup.
        sealed class ClubSample18
        {
            internal int Day,Points,Expected,Power,Made,Kill,Allowed,Shots,Conceded;
            internal bool Fast;
        }

        // Sensitivity check only. Hold a fictitious employee in each job for
        // the whole regular season. No historic lineups or individual ratings.
        static void Projection18(Career c,Dictionary<int,List<ClubSample18>> clubs,string league)
        {
            Check17(c.slateV2.Count==0,"no end-of-year roster in historical forecast");
            for(int job=0;job<=3;job++)
            {
                var samples=new List<CoachSpan18>();
                foreach(var club in clubs)
                foreach(var part in club.Value.GroupBy(x=>x.Fast))
                {
                    samples.Add(new CoachSpan18{Team=club.Key,Role=job,League=c.CoachLeague18(club.Key),Fast=part.Key,
                        Points=part.Sum(x=>x.Points),Games=part.Count(),Expected=part.Sum(x=>x.Expected),
                        Attempts=part.Sum(x=>job==1?x.Power:job==2?x.Kill:job==3?x.Shots:0),
                        Goals=part.Sum(x=>job==1?x.Made:job==2?x.Allowed:job==3?x.Conceded:0)});
                }
                var peers=samples.ToArray();
                foreach(int years in new[]{0,7})
                {
                    var changes=samples.GroupBy(x=>x.Team).Select(g=>c.AssessYear18(
                        new StaffRecord{Years=years,Games=g.Sum(x=>x.Games),Work18=g.ToList()},peers)).ToArray();
                    Check17(changes.Length==clubs.Count && changes.All(n=>Math.Abs(n)<=(job==0?3:2)),"projected limits");
                    Console.WriteLine($"projection {league} {job} {years} {changes.Count(n=>n>0)} {changes.Count(n=>n==0)} {changes.Count(n=>n<0)} {changes.Sum()}");
                }
            }
        }

        static void Split18(Career c,HashSet<int> teams,PeriodGame[] matches,string league)
        {
            var clubs=teams.ToDictionary(t=>t,t=>new List<ClubSample18>());
            foreach(var m in matches)
            for(int i=0;i<2;i++)
            {
                var goalies=m.Squad.Where(x=>x.Goalie && x.Side==i).ToArray();
                var row=new ClubSample18{Day=m.Day,Points=m.MatchPoints[i],
                    Expected=c.ExpectStaff18(m.TeamAt(i),m.TeamAt(1-i),i==0,out _),
                    Shots=goalies.Sum(x=>x.Saves+x.Against),Conceded=goalies.Sum(x=>x.Against)};
                if(m.Chances41(i)>0 && m.PowerGoals[i]<=m.Chances41(i))
                {row.Power=m.Chances41(i);row.Made=m.PowerGoals[i];}
                if(m.Chances41(1-i)>0 && m.PowerGoals[1-i]<=m.Chances41(1-i))
                {row.Kill=m.Chances41(1-i);row.Allowed=m.PowerGoals[1-i];}
                clubs[m.TeamAt(i)].Add(row);
            }
            if(league=="VHL")
            foreach(var m in c.VhlGames.Where(g=>g.Year==c.SeasonYear && g.Stage==0 && !g.Forfeit24))
            {
                var sheet=Sheets24.Unpack(m.Sheet24);
                for(int i=0;i<2;i++)
                {
                    int id=i==0?m.Home:m.Away;
                    var goalies=sheet.Where(x=>x.Side==i && x.Goalie).ToArray();
                    clubs[Registry7.VSlot(id)].Add(new ClubSample18{Day=m.Day,Points=m.Winner==id?2:m.Extra?1:0,
                        Fast=!m.Full24,Expected=c.ExpectStaff18(Registry7.VSlot(id),Registry7.VSlot(i==0?m.Away:m.Home),i==0,out _),
                        Shots=goalies.Sum(x=>x.Saves+x.Against),Conceded=goalies.Sum(x=>x.Against)});
                }
            }
            Projection18(c,clubs,league);
            var ordered=clubs.Values.Select(list=>list.OrderBy(x=>x.Day).ToArray()).ToArray();
            string Metric(Func<ClubSample18,int> a,Func<ClubSample18,int> b,int minimum,int first=0)
            {
                var pairs=new List<double[]>();
                foreach(var seq in ordered)
                {
                    int count=first==0?seq.Length/2:first;
                    var part=seq.Take(count).ToArray();var rest=seq.Skip(count).ToArray();
                    if(part.Sum(b)<minimum || rest.Sum(b)<minimum)continue;
                    pairs.Add(new[]{part.Sum(a)/(double)part.Sum(b),rest.Sum(a)/(double)rest.Sum(b)});
                }
                if(pairs.Count<3)return "n/a";
                double x=pairs.Average(r=>r[0]),y=pairs.Average(r=>r[1]);
                double rxy=pairs.Sum(r=>(r[0]-x)*(r[1]-y))/
                    Math.Sqrt(pairs.Sum(r=>Math.Pow(r[0]-x,2))*pairs.Sum(r=>Math.Pow(r[1]-y,2)));
                return $"{rxy:F2} ({pairs.Count})";
            }
            Console.WriteLine("team r: first6="+Metric(x=>x.Points,x=>2,12,6)+
                " halves="+Metric(x=>x.Points,x=>2,24)+" PP="+Metric(x=>x.Made,x=>x.Power,36)+
                " PK="+Metric(x=>x.Allowed,x=>x.Kill,36)+" SV="+Metric(x=>x.Conceded,x=>x.Shots,400));
        }
    }
}
