using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Generations9
    {
        static readonly string[] Roles={"Вратарь","Защитник","Нападающий"};
        static readonly int[] Seeds={31973,81047,162971};
        static readonly List<string> Lines=new List<string>();
        static readonly List<string> Demos=new List<string>{"source,seed,id,role,age,initial,ceiling,base,skillMax"};
        sealed class Result
        {
            internal int Total,Selected,Potential,High,Star,Top,Max,Start,Progress,Sample,Ready,Peak,Age90,Age93,Age95;
            internal int Early,Late,BestSkill,Double;
            internal void Add(Career c,Player p,int age,bool nhl,bool demo=false)
            {
                int peak=p.Overall,first=0,first90=0,first95=0,start=p.Overall;
                if(start>=93)throw new InvalidDataException("ready-made");
                var steps=demo?new List<string>():null;
                var dates=new Dictionary<int,int>();
                Action<int> mark=day=>{
                    foreach(int value in new[]{90,93,95})
                        if(p.Overall>=value && !dates.ContainsKey(value))dates[value]=day;
                };
                bool senior=false;
                for(int a=age;a<=32;a++)
                {
                    int year=p.BirthYear+a;
                    // Identical conditional opportunity. No changes to the game calendar or payroll.
                    var level=nhl?League33.Nhl:a<18?League33.Mhl:a<20?League33.Vhl:League33.Khl;
                    c.SeasonLearn9(p,year,level,onCredit:demo?mark:null);
                    if(p.Overall>p.Ceiling || p.Overall!=Skills341.Round(Skills341.Level(p)))throw new InvalidDataException("unearned");
                    if(p.Overall>=90 && first90==0)first90=a;
                    if(p.Overall>=93 && first==0)first=a;
                    if(p.Overall>=95 && first95==0)first95=a;
                    if(p.Overall>=75 && a<=21)senior=true;
                    peak=Math.Max(peak,p.Overall);
                    BestSkill=Math.Max(BestSkill,p.Profile31.Points.Max());
                    if(demo)steps.Add(string.Join(",",nhl?"NHL":"MHL",c.BargainingSeed,p.Id,p.Position,a,start,p.Ceiling,p.Overall,p.Profile31.Points.Max()));
                }
                Sample++;Peak+=peak;Ready+=start;Start=Math.Max(Start,start);Max=Math.Max(Max,peak);
                if(senior)Progress++;
                if(first90!=0){High++;Age90+=first90;}
                if(first!=0){Star++;Age93+=first;}
                if(first95!=0){Top++;Age95+=first95;}
                if(demo && (first90>0 && first90<=20 && Early==0 || first>=25 && Late==0))
                {
                    foreach(var kv in dates.OrderBy(x=>x.Key))
                    {
                        DateTime date=Fixture.Start.AddDays(kv.Value);
                        Console.WriteLine("CROSS {0} {1} {2:yyyy-MM-dd} age={3:F3}",p.Id,kv.Key,date,p.Age9(date));
                    }
                }
                if(first90>0 && first90<=20){if(demo && Early==0)Demos.AddRange(steps);Early++;}
                if(first>=25){if(demo && Late==0)Demos.AddRange(steps);Late++;}
            }
            static string Bounds(int hit,int total)
            {
                double n=total,z=1.96,p=hit/n,m=1+z*z/n;
                double center=(p+z*z/(2*n))/m,d=z*Math.Sqrt(p*(1-p)/n+z*z/(4*n*n))/m;
                return string.Format("{0:F4},{1:F4},{2:F4}",100*p,100*Math.Max(0,center-d),100*(center+d));
            }
            internal void Print(string label,int groups)
            {
                string line=string.Join(",",label,groups,Total,Selected,Potential,High,Star,Top,Early,Late,Max,Start,BestSkill,Double,
                    Bounds(Potential,Total),Bounds(Star,Total),Bounds(High,Total),Bounds(Top,Total),
                    (Age90/(double)Math.Max(High,1)).ToString("F2"),(Age93/(double)Math.Max(Star,1)).ToString("F2"),(Age95/(double)Math.Max(Top,1)).ToString("F2"),
                    Sample,(Ready/(double)Sample).ToString("F2"),(Peak/(double)Sample).ToString("F2"),Progress);
                Console.WriteLine(line);Lines.Add(line);
            }
        }

        static void Pair(string label,int cycles,int funding,double site,int coach,double scout)
        {
            var s=new SchoolHistory9{Teaching=.36,Reach=.34,Reputation=.32};
            for(int i=0;i<60;i++)s.Month(funding,site,coach,.46,.54);
            var result=new Result();
            var c=new Career();
            foreach(int seed in Seeds)
            {
                c.BargainingSeed=seed;
                for(int y=0;y<cycles;y++)
                {
                    var r=new Random(unchecked(seed+731*y));
                    double vintage=(r.NextDouble()+r.NextDouble()-1)*.19;
                    int depth=s.Depth+r.Next(-2,3);
                    int stars=0;
                    for(int i=0;i<3;i++)
                    {
                        var pool=new List<Candidate9>();
                        int count=(int)Math.Round(depth*new[]{3,9,15}[i]/27.0);
                        for(int k=0;k<count;k++)
                        {
                            int index=unchecked(seed+31*y+73493*i+373737*k);
                            var rng=new Random(index);
                            var draw=Candidate9.Draw(rng.Next(),rng.Next(16,19),s.Quality,vintage,scout);
                            result.Total++;
                            if(draw.Max>=93)result.Potential++;
                            pool.Add(draw);
                        }
                        foreach(var draw in pool.OrderByDescending(x=>x.Trial).Take(new[]{1,2,4}[i]))
                        {
                            result.Selected++;
                            // Below 90 the engine ceiling proves the outcome. A fixed unconditional
                            // subsample still follows ordinary players to measure levels at entry and peak.
                            bool sample=y%20==0;
                            if(!sample && draw.Max<90)continue;
                            var p=Rookies84.Unsigned("trial9-"+draw.Seed,"Test",Roles[i],2027-draw.Age);
                            draw.Develop(p,Career.August(2027));
                            int old=result.Star,oldReady=result.Ready,oldPeak=result.Peak,oldProgress=result.Progress;
                            result.Add(c,p,draw.Age,false);
                            if(!sample){result.Sample--;result.Peak=oldPeak;result.Ready=oldReady;result.Progress=oldProgress;}
                            stars+=result.Star-old;
                        }
                    }
                    if(stars>=2)result.Double++;
                }
            }
            result.Print(label,cycles*Seeds.Length);
        }

        static void Demo(Career c)
        {
            var demo=new Result();
            for(int i=0;i<2400 && (demo.Early==0 || demo.Late==0);i++)
            {
                c.BargainingSeed=200003+i;
                c.SeasonYear=2027;c.Day=Career.August(2027);
                c.Youth41.Clear();c.Schools9.Clear();
                c.GenerateDemo9();
                foreach(var p in c.Youth41.Where(x=>x.Ceiling>=93))demo.Add(c,p,p.AgeIn(2027),false,true);
            }
            if(demo.Early==0 || demo.Late==0 || demo.Star==0)throw new Exception("incomplete demo");
            Console.WriteLine("DEMO "+Demos[1]+" / "+Demos.Last());
        }
        [STAThread] public static int Main(string[] args)
        {
            try{
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                if(args.Length>0 && args[0]=="--demo")
                {
                    Demo(Career.New(0,5126,true));
                    if(!File.ReadAllLines("docs/G9-Balance/trajectories.csv").SequenceEqual(Demos))
                    {
                        File.WriteAllLines("artifacts/trajectories-now.csv",Demos);
                        throw new InvalidDataException("replay changed");
                    }
                    Console.WriteLine("REPLAY "+(Demos.Count-1)+" season rows identical");
                    return 0;
                }
                int cycles=args.Length>0?int.Parse(args[0]):200;
                Lines.Add("scenario,cohorts,candidates,selected,cap93,base90,base93,base95,by20at90,after24at93,maxBase,maxEntry,maxSkill,cohorts2stars,capPct,lowCap,hiCap,starPct,low93,hi93,pct90,low90,hi90,pct95,low95,hi95,age90,age93,age95,nLevels,avgEntry,avgPeak,ready75by21");
                Demo(Career.New(0,5126,true));
                foreach(var amount in new[]{0,6,15,30})Pair("budget"+amount,cycles,amount,.50,73,0);
                foreach(var a in new[]{0,1})foreach(var b in new[]{55,93})Pair("site"+a+"-coach"+b,cycles,15,a,b,0);
                Pair("scouts",cycles,15,.5,73,1);
                var result=new Result();
                foreach(int seed in Seeds)
                {
                    var c=new Career{BargainingSeed=seed};
                    for(int i=0;i<cycles*4;i++)
                    {
                        var p=Rookies84.Create(2027,i,1+i%7,seed,new HashSet<string>(),out _,out _,out _);
                        result.Total++;result.Selected++;if(p.Ceiling>=93)result.Potential++;
                        result.Add(c,p,p.AgeIn(2027),true);
                    }
                }
                result.Print("overseas",Seeds.Length);
                if(result.Star==0 && cycles>=1000)throw new Exception("NHL");
                string root=args.Length>1?args[1]:"artifacts";
                Directory.CreateDirectory(root);
                File.WriteAllLines(Path.Combine(root,"generations.csv"),Lines);
                File.WriteAllLines(Path.Combine(root,"trajectories.csv"),Demos);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
    public partial class Career
    {
        internal void GenerateDemo9()
        {
            // One ordinary recruitment into vacant slots, isolated from the frequency sample.
            Replenish41();
        }
    }
}
