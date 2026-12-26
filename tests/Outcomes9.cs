using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Outcomes9
    {
        static readonly int[] Seeds={712367,889031,935729};
        static readonly string[] Positions={"Вратарь","Защитник","Нападающий"};
        const int Schools=34, Seasons=160;
        static string Root="docs/G9-Balance";
        internal static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
        }
        static string Row(params object[] fields)=>string.Join(",",fields);
        static void Save(string file,List<string> rows)
        {
            File.WriteAllLines(Path.Combine(Root,file+".csv"),rows);
            Console.WriteLine(file+" rows "+(rows.Count-1));
        }
        sealed class Group
        {
            internal string Label;
            internal SchoolHistory9 S=new SchoolHistory9{Teaching=.36,Reach=.34,Reputation=.32};
            internal List<Batch> Batches=new List<Batch>();
            internal double Scout;
            internal Group(string title,int budget,double site,int grade,double scout=0)
            {
                Label=title;Scout=scout;
                for(int i=0;i<60;i++)S.Month(budget,site,grade,.46,.54);
            }
        }
        sealed class Batch
        {
            internal int Total,Selected,Cap,Real,Promising,Kept,LevelN,Start,Peak;
        }
        static int Peak(Career c,Player p,int from)
        {
            int best=p.Overall;
            for(int age=from;age<=32;age++)
            {
                c.SeasonLearn9(p,p.BirthYear+age,age<18?League33.Mhl:age<20?League33.Vhl:League33.Khl);
                Require(p.Overall<=p.Ceiling && p.Overall==Skills341.Round(Skills341.Level(p)),"rating drift");
                best=Math.Max(best,p.Overall);
            }
            return best;
        }
        static Player Enter(Candidate9 x,int role)
        {
            var p=Rookies84.Unsigned("paired-"+x.Seed,"Test",Positions[role],2027-x.Age);
            x.Develop(p,Career.August(2027));
            return p;
        }
        static void Pair(List<string> rows,Group before,Group after)
        {
            var a=before.Batches;
            var b=after.Batches;
            Require(a.Count==b.Count,"unpaired cohorts");
            foreach(string k in new[]{"cap93","base93","entry","peak","selected80pct"})
            {
                Func<Batch,double> num=s=>k=="cap93"?s.Cap:k=="base93"?s.Real:k=="entry"?s.Start:k=="peak"?s.Peak:s.Promising;
                Func<Batch,double> den=s=>k=="entry"||k=="peak"?s.LevelN:k=="selected80pct"?s.Selected:s.Total;
                double scale=k=="entry"||k=="peak"?1:100;
                double n=a.Sum(den),m=b.Sum(den),x=a.Sum(num)/n,y=b.Sum(num)/m;
                // Paired ratio influence functions. The unit is a whole intake including the
                // common quality shock, rather than a candidate assumed independent of team mates.
                double variance=0;
                for(int i=0;i<a.Count;i++)
                {
                    double d=(num(b[i])-y*den(b[i]))/m-(num(a[i])-x*den(a[i]))/n;
                    variance+=d*d;
                }
                int clusters=a.Count(s=>den(s)>0);
                double se=scale*Math.Sqrt(variance*clusters/(clusters-1)),effect=scale*(y-x);
                rows.Add(Row(before.Label,after.Label,k,clusters,(scale*x).ToString("F5"),(scale*y).ToString("F5"),
                    effect.ToString("F5"),(effect-1.96*se).ToString("F5"),(effect+1.96*se).ToString("F5")));
            }
        }
        static void Stats(List<string> data,Group g)
        {
            var b=g.Batches;
            int n=b.Sum(x=>x.Total),selected=b.Sum(x=>x.Selected),cap=b.Sum(x=>x.Cap),real=b.Sum(x=>x.Real);
            int sample=b.Sum(x=>x.LevelN);
            var schools=b.Select((x,i)=>new{School=i%Schools,x.Real}).GroupBy(x=>x.School)
                .Select(s=>s.Sum(x=>x.Real)).OrderByDescending(x=>x).ToArray();
            Require(real<=b.Sum(x=>x.Kept) && b.Sum(x=>x.Kept)<=cap && selected==7*b.Count,"count order");
            data.Add(Row(g.Label,b.Count,n,selected,b.Sum(x=>x.Promising),cap,b.Sum(x=>x.Kept),real,
                (100.0*cap/n).ToString("F5"),(100.0*real/n).ToString("F5"),sample,
                ((double)b.Sum(x=>x.Start)/sample).ToString("F3"),((double)b.Sum(x=>x.Peak)/sample).ToString("F3"),
                b.Count(x=>x.Real>=2),schools.Count(x=>x>0),schools.Max(),(100.0*schools.Take(5).Sum()/real).ToString("F2"),
                schools.Sum(x=>Math.Pow((double)x/real,2)).ToString("F4")));
        }
        static void Panel()
        {
            var groups=new[]{new Group("b0",0,.5,73),new Group("b6",6,.5,73),new Group("b15",15,.5,73),
                new Group("b30",30,.5,73),new Group("s0m55",15,0,55),new Group("s0m93",15,0,93),
                new Group("s1m55",15,1,55),new Group("s1m93",15,1,93),new Group("scout",15,.5,73,1)};
            // No current (or prior) winner is filtered into this register.
            var counts=new List<string>{"scenario,cohorts,candidates,admitted,selected80,cap93,selected93,peak93,cap100,peak100,nLevels,avgEntry,avgPeak,cohorts2stars,schoolsWithStars,mostStars,top5pct,hhi"};
            var pairs=new List<string>{"from,to,measure,pairedCohorts,baseline,changed,difference,low95,high95"};
            var mix=new Group("mix",0,0,55);
            var baseline=new Career();
            var tutors=new List<Comparison>();
            foreach(int seed in Seeds)
            {
                var rng=new Random(seed);
                baseline.BargainingSeed=seed;
                for(int y=0;y<Schools*Seasons;y++)
                {
                    double vintage=(rng.NextDouble()+rng.NextDouble()-1)*.19;
                    int extra=rng.Next(-2,3);
                    int[][] draws=Enumerable.Range(0,3).Select(i=>Enumerable.Range(0,20).Select(j=>rng.Next()).ToArray()).ToArray();
                    // Every group sees identical draws by position and slot, even if its depth changes.
                    foreach(var g in groups)
                    {
                        var batch=new Batch();
                        int depth=g.S.Depth+extra;
                        for(int i=0;i<3;i++)
                        {
                            int slots=(int)Math.Round(depth*new[]{3,9,15}[i]/27.0);
                            Require(slots<=draws[i].Length,"depth");
                            var pool=draws[i].Take(slots).Select(v=>Candidate9.Draw(v,17,g.S.Quality,vintage,g.Scout)).ToArray();
                            batch.Total+=pool.Length;
                            batch.Cap+=pool.Count(x=>x.Max>=93);
                            foreach(var x in pool.OrderByDescending(x=>x.Trial).Take(new[]{1,2,4}[i]))
                            {
                                batch.Selected++;
                                if(x.Max>=80)batch.Promising++;
                                if(x.Max>=93)batch.Kept++;
                                bool sample=y/Schools%40==0;
                                if(!sample && x.Max<93)continue;
                                var p=Enter(x,i);
                                int start=p.Overall,peak=Peak(baseline,p,17);
                                if(peak>=93)batch.Real++;
                                if(sample){batch.LevelN++;batch.Start+=start;batch.Peak+=peak;}
                                if(g==groups[7] && x.Max>=93)tutors.Add(new Comparison{Draw=x,Role=i,Seed=seed});
                            }
                        }
                        g.Batches.Add(batch);
                    }
                    Require(groups[2].Batches.Last().Cap==groups[8].Batches.Last().Cap,"scouting altered a ceiling");
                    mix.Batches.Add(groups[4+(y%Schools)%4].Batches.Last());
                }
                Console.WriteLine("Panel "+seed);
            }
            foreach(var g in groups.Concat(new[]{mix}))Stats(counts,g);
            foreach(var k in new[]{(0,1),(1,2),(2,3),(0,3),(4,5),(6,7),(4,6),(5,7),(4,7),(2,8)})
                Pair(pairs,groups[k.Item1],groups[k.Item2]);
            Require(groups[3].Batches.Sum(x=>x.Real)/(double)groups[3].Batches.Sum(x=>x.Total)>
                groups[0].Batches.Sum(x=>x.Real)/(double)groups[0].Batches.Sum(x=>x.Total),"funding direction");
            Require(groups[7].Batches.Sum(x=>x.Real)/(double)groups[7].Batches.Sum(x=>x.Total)>
                groups[6].Batches.Sum(x=>x.Real)/(double)groups[6].Batches.Sum(x=>x.Total),"tutors direction");
            Require(groups[8].Batches.Sum(x=>x.Promising)>groups[2].Batches.Sum(x=>x.Promising),"scouting direction");
            Save("age17",counts);
            Save("paired",pairs);
            Mentors(tutors,groups[7].Batches.Sum(x=>x.Total));
        }
        sealed class Comparison
        {
            internal Candidate9 Draw;
            internal int Role,Seed;
        }
        static void Mentors(List<Comparison> sample,int candidates)
        {
            var rows=new List<string>{"budget,mentor,nCap93,fromCandidates,avgStart,afterMhl,deltaSkill,peak,reach93,pctCap93,pctReach93,dPeak,loPeak,hiPeak,dReach100,loReach,hiReach"};
            double[][] reference=null;
            foreach(var setting in new[]{(0,55),(0,93),(30,55),(30,93)})
            {
                var club=new Career{Club=0};
                club.SchoolSpent41[0]=setting.Item1;
                club.Jobs9.Add(new Job9{School=1,Teaching=setting.Item2});
                double[][] results=sample.Select(s=>{
                    club.BargainingSeed=s.Seed;
                    var p=Enter(s.Draw,s.Role);
                    p.Team=0;p.JuniorClub41=1;
                    int start=p.Overall,skills=p.Profile31.Points.Sum(x=>(int)x);
                    for(int age=17;age<=19;age++)club.TestMhlYear9(p,p.BirthYear+age);
                    double exit=Skills341.Level(p),delta=p.Profile31.Points.Sum(x=>(int)x)-skills;
                    p.Team=-1;
                    int peak=Peak(club,p,20);
                    return new double[]{start,exit,delta,peak,peak>=93?1:0};
                }).ToArray();
                if(reference==null)reference=results;
                int n=sample.Count;
                Require(results.Zip(reference,(x,y)=>x[0]==y[0]).All(x=>x),"changed start");
                string Average(int col)=>results.Average(x=>x[col]).ToString("F4");
                string Effect(int col,double scale)
                {
                    var differences=results.Zip(reference,(x,y)=>scale*(x[col]-y[col])).ToArray();
                    double d=differences.Average();
                    double half=1.96*Math.Sqrt(differences.Sum(x=>(x-d)*(x-d))/n/(n-1));
                    return Row(d.ToString("F5"),(d-half).ToString("F5"),(d+half).ToString("F5"));
                }
                int hits=(int)results.Sum(x=>x[4]);
                if(setting.Item2==93)Require(hits>reference.Sum(x=>x[4]),"post-entry mentoring");
                rows.Add(Row(setting.Item1,setting.Item2,n,candidates,Average(0),Average(1),Average(2),Average(3),hits,
                    (100.0*n/candidates).ToString("F5"),(100.0*hits/candidates).ToString("F5"),Effect(3,1),Effect(4,100.0*n/candidates)));
            }
            Save("mentors",rows);
        }
        sealed class Distribution
        {
            readonly int[] caps=new int[3],kept=new int[3];
            readonly List<double>[] ages={new List<double>(),new List<double>(),new List<double>()};
            static readonly int[] Limits={90,93,95};
            int total,graduates,entry,max,topCap;
            double firstTop;
            internal void Add(Career c,int ceiling,Player p,bool nhl)
            {
                total++;
                topCap=Math.Max(ceiling,topCap);
                for(int i=0;i<3;i++)if(ceiling>=Limits[i])caps[i]++;
                if(p==null)return;
                graduates++;
                entry=Math.Max(entry,p.Overall);
                Require(p.Overall<90 && (p.Ceiling>=90)==(ceiling>=90),"unexpected initial rating");
                if(p.Ceiling<90)return;
                for(int i=0;i<3;i++)if(p.Ceiling>=Limits[i])kept[i]++;
                int next=0;
                for(int age=p.AgeIn(2027);age<=32;age++)
                {
                    var league=nhl?League33.Nhl:age<18?League33.Mhl:age<20?League33.Vhl:League33.Khl;
                    c.SeasonLearn9(p,p.BirthYear+age,league,onCredit:day=>{
                        while(next<3 && p.Overall>=Limits[next])
                            ages[next++].Add(p.Age9(Fixture.Start.AddDays(day)));
                        if(p.Overall>max)
                        {
                            max=p.Overall;
                            firstTop=p.Age9(Fixture.Start.AddDays(day));
                        }
                    });
                    Require(p.Overall<=ceiling && p.Overall==Skills341.Round(Skills341.Level(p)),"unearned peak");
                }
            }
            static string Bounds(int hit,int n)
            {
                double rate=(double)hit/n,z=1.96,m=1+z*z/n;
                double center=(rate+z*z/(2*n))/m,d=z*Math.Sqrt(rate*(1-rate)/n+z*z/(4.0*n*n))/m;
                return Row((100*rate).ToString("F5"),(100*Math.Max(0,center-d)).ToString("F5"),(100*Math.Min(1,center+d)).ToString("F5"));
            }
            internal void Print(string label,List<string> rows)
            {
                for(int i=0;i<3;i++)
                {
                    var a=ages[i];
                    Require(a.Count>0 && a.Count<=kept[i] && kept[i]<=caps[i],"threshold ordering");
                    rows.Add(Row(label,Limits[i],total,graduates,caps[i],kept[i],a.Count,
                        Bounds(a.Count,total),Bounds(a.Count,caps[i]),a.Average().ToString("F3"),
                        a.Min().ToString("F3"),a.Max().ToString("F3"),a.Count(x=>x<21),a.Count(x=>x>=25),
                        entry,topCap,max,firstTop.ToString("F3")));
                }
            }
        }
        static void Rates()
        {
            var rows=new List<string>{"pool,threshold,candidates,admitted,eligible,kept,reached,per100,low,high,realisedPct,loReal,hiReal,meanActualAge,minAge,maxAge,before21,from25,maxEntry,maxCap,maxBase,ageOfFirstMax"};
            var youth=new Distribution();
            var overseas=new Distribution();
            var s=new Group("b15",15,.5,73).S;
            foreach(int seed in Seeds)
            {
                var c=new Career{BargainingSeed=seed};
                var rng=new Random(seed);
                for(int y=0;y<Schools*Seasons;y++)
                {
                    double vintage=(rng.NextDouble()+rng.NextDouble()-1)*.19;
                    int depth=s.Depth+rng.Next(-2,3);
                    for(int i=0;i<3;i++)
                    {
                        var slots=Enumerable.Range(0,20).Select(j=>rng.Next()).ToArray();
                        var pool=slots.Take((int)Math.Round(depth*new[]{3,9,15}[i]/27.0))
                            .Select(v=>Candidate9.Draw(v,17,s.Quality,vintage,0)).OrderByDescending(x=>x.Trial).ToList();
                        int take=new[]{1,2,4}[i];
                        for(int j=0;j<pool.Count;j++)
                            youth.Add(c,pool[j].Max,j<take?Enter(pool[j],i):null,false);
                    }
                }
                for(int j=0;j<10000;j++)
                {
                    var p=Rookies84.Create(2027,j,1+j%7,seed,new HashSet<string>(),out _,out _,out _);
                    overseas.Add(c,p.Ceiling,p,true);
                }
            }
            youth.Print("MHL-b15",rows);
            overseas.Print("NHL",rows);
            Save("rates",rows);
        }
        static void AgePairs()
        {
            var rows=new List<string>{"role,age,pace,league,games,minutes,practices,n,avgSkills,avgBase,avgWeighted"};
            foreach(string role in Positions)
            foreach(string variant in new[]{"full","older","short","vhl","mhl","slowIce","fastIce","slowDrill","fastDrill"})
            {
                int age=variant=="older"?32:19;
                double pace=variant.StartsWith("slow")?.65:variant.StartsWith("fast")?1.8:1;
                int games=variant.EndsWith("Drill")?0:50,practice=variant.EndsWith("Ice")?0:140;
                double minutes=variant=="short"?2:Development33.NormalMinutes(role);
                var level=variant=="mhl"?League33.Mhl:variant=="vhl"?League33.Vhl:League33.Khl;
                int gains=0,baseGain=0;
                double exact=0;
                var c=new Career{BargainingSeed=5126};
                const int n=240;
                for(int i=1;i<=n;i++)
                {
                    var p=Learn9Test.Prospect(i,19,role);
                    p.Mature9=19;p.Pace9=pace;
                    // Keep the entire match calendar and deterministic skill rolls identical.
                    p.BirthYear=2026-age;
                    int start=p.Overall,skills=p.Profile31.Points.Sum(x=>(int)x);
                    double score=Skills341.Level(p);
                    c.SeasonLearn9(p,2026,level,minutes,games,practice);
                    gains+=p.Profile31.Points.Sum(x=>(int)x)-skills;
                    baseGain+=p.Overall-start;
                    exact+=Skills341.Level(p)-score;
                }
                rows.Add(Row(role,age,pace,level,games,games==0?0:minutes,practice,n,
                    (gains/(double)n).ToString("F3"),(baseGain/(double)n).ToString("F3"),(exact/n).ToString("F3")));
            }
            Save("learning",rows);
        }
        static void Lag()
        {
            var rows=new List<string>{"scenario,checkpoint,elapsedMonths,observedBudget,teaching,site,quality,depth,accumulated,retained,head"};
            string reference=null;
            double initial=0,basePipe=0;
            foreach(string policy in new[]{"none","lateCash","lateCoach","lateBoth","early","replace"})
            {
                var c=Career.NewOffice31(0,5126,solo73:true);
                const int school=8;
                var s=c.SchoolFor9(school);
                var site=c.SiteData63(0);
                site.Level[Plan63.School]=1;
                site.Opened[Plan63.School]=c.Day;
                Require(c.Active63(0,Plan63.School)==0,"opening day");
                c.Day+=45;
                Require(c.Active63(0,Plan63.School)==.5,"half ramp");
                c.Day+=45;
                Require(c.Active63(0,Plan63.School)==1,"full ramp");
                c.Day-=90;
                void Pay()
                {
                    var r=c.Academy232(c.Local232(),30,true);
                    Require(r.Ok && r.Applied && r.Delta==-30000000 && c.SchoolSpent41[0]==30,"payment "+r.Text);
                }
                var head=new Job9{Name="A",School=school,Teaching=55};
                c.Jobs9.Add(head);
                void Report(string tag,int month)
                {
                    rows.Add(Row(policy,tag,month,s.Budget.ToString("F6"),s.Teaching.ToString("F6"),s.Site.ToString("F6"),
                        s.Quality.ToString("F6"),s.Depth,site.YearCapacity9.ToString("F6"),site.Pipeline.ToString("F6"),
                        c.TestHead9(school).ToString("F3")));
                }
                void Replace()
                {
                    double old=c.TestHead9(school),q=s.Quality;
                    head.End=c.Day;
                    c.Jobs9.Add(new Job9{Name="B",School=school,Teaching=93,Start=c.Day});
                    Require(Math.Abs(c.TestHead9(school)-old-.6*(93-55))<1e-8 && s.Quality==q,"coach lag");
                }
                Require(c.SchoolSpent41[0]==0 && c.Date.Day==1 && c.Date.Month==8,"opening");
                if(policy=="early")Pay();
                Report("start",0);
                for(int month=1;month<=12;month++)
                {
                    c.Day=(int)(Fixture.Start.AddMonths(month-1)-Fixture.Start).TotalDays;
                    if(policy=="replace" && month==7){Replace();Report("changed",6);}
                    c.MonthSchools9();
                    double q=s.Quality,carry=site.YearCapacity9;
                    c.MonthSchools9();
                    Require(s.Quality==q && site.YearCapacity9==carry,"duplicate month");
                    if(new[]{1,3,6,7,9,12}.Contains(month))Report("month",month);
                }
                c.Day=Career.August(2027)-1;
                if(policy=="lateCash" || policy=="lateBoth")Pay();
                if(policy=="lateCoach" || policy=="lateBoth")Replace();
                c.MonthSchools9();
                Report("july31",12);
                c.SeasonYear=2027;c.Day++;
                c.TestMature9();
                double pipe=site.Pipeline;
                c.TestMature9();
                Require(site.Pipeline==pipe && site.YearCapacity9==0,"carry once");
                c.Youth41.Clear();c.GenerateDemo9();
                string intake=string.Join("|",c.Youth41.Where(p=>p.JuniorClub41==school)
                    .Select(x=>x.Id+"/"+x.Overall+"/"+x.Ceiling+"/"+string.Join(".",x.Profile31.Points)));
                Require(intake.Length>0,"empty");
                if(policy=="none"){initial=s.Quality;basePipe=pipe;reference=intake;}
                if(policy.StartsWith("late"))Require(s.Quality==initial && pipe==basePipe && intake==reference,"retroactive intake");
                if(policy=="early")Require(s.Quality>initial && pipe>basePipe && intake!=reference,"funded year");
                if(policy=="replace")Require(s.Quality>initial && s.Budget==0,"coach learning");
                Report("next",12);
            }
            Save("lag",rows);
        }
        static void Routes()
        {
            var rows=new List<string>{"seed,budget,site,mentor,candidates,admitted,registered,mhlPlayers,aiCalled,calledNow,offers,bought,signed,khlIce,vhlIce,khlSeconds,vhlSeconds,khlGames,vhlGames"};
            int khl=0,vhl=0;
            foreach(int seed in Seeds)
            foreach(int site in new[]{0,1})
            foreach(int coach in new[]{55,93})
            {
                var c=Career.NewOffice31(0,seed,solo73:true);
                c.Youth41.Clear();c.Schools9.Clear();
                foreach(int id in Career.JuniorClubs41().Select(row=>int.Parse(row[0])))
                {
                    var s=c.SchoolFor9(id);
                    for(int i=0;i<60;i++)s.Month(15,site,coach,.46,.54);
                    c.Jobs9.Add(new Job9{Name="Mentor"+id,School=id,Teaching=coach});
                }
                c.GenerateDemo9();
                c.RegisterYouth9();
                int candidates=c.Schools9.Sum(s=>s.Candidates);
                var students=c.Youth41.ToArray();
                int registered=students.Count(x=>x.Registered9);
                for(;c.Day<=70;c.Day++)
                {
                    c.KnowDay9();
                    c.YouthDay41();
                }
                int played=students.Count(x=>x.Progress33?.SecondsM>0);
                int automatic=students.Count(x=>x.Called9);
                int called=0,bids=0,signed=0;
                foreach(int t in c.Khl7())
                {
                    var player=c.Youth41.Where(p=>p.Team==t && p.Position!="Вратарь" && p.Progress33?.SecondsM>0 &&
                        c.YouthDepth9(p) && c.Movement9(t,p,true)==null)
                        .OrderByDescending(p=>c.MarketRating36(t,p)+c.YouthTrust9(p)).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                    if(player!=null && c.Move9(t,player,true).Ok)called++;
                }
                foreach(int t in c.Vhl7())
                {
                    var available=c.Youth41.Where(p=>p.Team<0 && p.AgeIn(c.SeasonYear)>=18 && p.Progress33?.SecondsM>0 &&
                        p.Position!="Вратарь" && c.YouthDepth9(p) && !c.PendingYouth9(p.Id))
                        .OrderByDescending(p=>c.MarketRating36(t,p)+c.YouthTrust9(p)).ThenBy(p=>p.Id,StringComparer.Ordinal).ToList();
                    if(available.Count>0 && c.YDecision9(t,available[0].Id,"youthBid").Ok)bids++;
                }
                c.Day++;
                c.YouthDayMarket9();
                var held=c.Youth41.Where(p=>p.Holder9>0).ToArray();
                c.Day++;
                foreach(var p in held)if(c.YDecision9(p.Owner9,p.Id,"youthSign").Ok)signed++;
                c.Day++;
                c.KnowDay9();
                int k=c.TestGames9(c.Khl7()),v=c.TestGames9(c.Vhl7());
                Require(k==c.Khl7().Length/2 && v==c.Vhl7().Length/2,"an incomplete set of games");
                var senior=students.Where(x=>x.Progress33?.SecondsK>0 || x.Progress33?.SecondsV>0).ToArray();
                int a=senior.Count(x=>x.Progress33.SecondsK>0),b=senior.Count(x=>x.Progress33.SecondsV>0);
                Require(a<=automatic+called && b<=signed && senior.All(x=>c.Players.Contains(x) &&
                    x.Progress33.SecondsM>0 && x.AppearanceDays.Contains(c.Day) && !c.Youth41.Contains(x)),"phantom debut");
                khl+=a;vhl+=b;
                rows.Add(Row(seed,15,site,coach,candidates,students.Length,registered,played,automatic,called,bids,held.Length,signed,a,b,
                    senior.Sum(x=>x.Progress33.SecondsK),senior.Sum(x=>x.Progress33.SecondsV),k,v));
                Console.WriteLine(rows.Last());
            }
            Save("routes",rows);
            Require(khl>0 && vhl>0,"senior teams");
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                var output=args.FirstOrDefault(x=>x.StartsWith("--output="));
                if(output!=null)Root=output.Substring(9);
                Directory.CreateDirectory(Root);
                if(args.Length==0 || args.Contains("panel"))Panel();
                if(args.Length==0 || args.Contains("rates")){AgePairs();Rates();}
                if(args.Length==0 || args.Contains("lag"))Lag();
                if(args.Length==0 || args.Contains("route"))Routes();
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal void TestMature9()=>Mature63();
        internal double TestHead9(int id)=>YouthStaff9(0,id).Head;
        internal int TestGames9(int[] teams)
        {
            int played=0;
            for(int i=1;i<teams.Length;i+=2)
            {
                int h=teams[i-1],a=teams[i];
                var m=CreateMatch(h,a,new[]{SystemFor(h),SystemFor(a)},new Player[2],true,BargainingSeed+h*173+a);
                m.Stage=1;
                if(m.Forfeit || KhlProtocol9(h,m)!=null || KhlProtocol9(a,m)!=null)continue;
                while(m.NextPeriod()){}
                FinishPlayedMatch(m);
                played++;
            }
            return played;
        }
        internal void TestMhlYear9(Player p,int year)
        {
            SeasonYear=year; Day=August(year);
            AgeSeason33(p);
            var teacher=YouthStaff9(p.Team,p.JuniorClub41);
            for(int i=1;i<=190;i++)
            {
                Day++;
                if(Day%7==6)Day++;
                if(i*50/190>(i-1)*50/190)
                    IceGrowth33(p,Development33.NormalMinutes(p.Position),League33.Mhl,Development33.Anchor(League33.Mhl));
                else ReserveMorning33(p,teacher);
            }
            Outcomes9.Require(p.Progress33.Practices==140,"reserve practice");
        }
    }
}
