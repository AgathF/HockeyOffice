using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Xml.Serialization;
using System.Diagnostics;

namespace HockeyOffice
{
    public partial class Career
    {
        // Closed counterfactual on a detached player. No invented fixtures or
        // appearances in official history and no simulation RNG consumed.
        internal void SeasonLearn9(Player p,int year,League33 league=League33.Khl,double minutes=0,
            int games=50,int practices=140,double teaching=1,Action<int> onCredit=null)
        {
            int day=Day,season=SeasonYear;
            try
            {
                SeasonYear=year;
                int first=August(year);
                Day=first;
                p.Learn9(BargainingSeed);
                AgeSeason33(p);
                if(minutes==0)minutes=Development33.NormalMinutes(p.Position);
                double opposition=Development33.Anchor(league);
                int total=games+practices;
                for(int i=0;i<total && p.GrowthRoom341>0;i++)
                {
                    Day=first+1+i*300/total;
                    bool game=(i+1)*games/total>i*games/total;
                    Earn33(p,game,game?MatchUnits9(p,minutes,league,opposition,teaching):teaching);
                    onCredit?.Invoke(Day);
                }
            }
            finally{Day=day;SeasonYear=season;}
        }
    }

    internal static class Learn9Test
    {
        static void Check(bool success,string label)
        {
            if(!success)throw new InvalidDataException(label);
        }

        internal static Player Prospect(int i,int age,string pos,int start=73,int limit=97)
        {
            var p=Rookies84.Unsigned("learning-test-"+i,"Тест",pos,2026-age);
            GeneratedSkills342.Create(p,1,start,new Random(i+1926));
            p.Ceiling=Math.Max(p.Overall,limit);
            p.Learn9(5126);
            return p;
        }

        static readonly string[] Roles={"Нападающий","Защитник","Вратарь"};

        static void Distribution(Career c)
        {
            var all=Enumerable.Range(1,10000).Select(x=>{
                var p=new Player{Id="learn9-"+x,Position=Roles[x%3]};
                p.Learn9(5126);
                return p;
            }).ToArray();
            int mid=all.Count(p=>p.Pace9>=.8 && p.Pace9<=1.2);
            int tails=all.Count(p=>p.Pace9<=.65 || p.Pace9>=1.7);
            Check(mid>7000 && tails>1 && tails<300,"pace distribution");
            Check(all.All(p=>p.Pace9>=.6 && p.Pace9<=2 && p.Mature9>=17 && p.Mature9<=23 &&
                p.PeakAge>=22 && p.PeakAge<=30 && p.PeakSpan9>=1 && p.PeakSpan9<=4),"parameter range");
            Console.WriteLine("PACE n=10000 mean={0:F3} min={1:F3} max={2:F3} mid={3} tails={4}",
                all.Average(p=>p.Pace9),all.Min(p=>p.Pace9),all.Max(p=>p.Pace9),mid,tails);

            var actor=Prospect(1000,18,Roles[0]);
            c.SeasonLearn9(actor,2026);
            var xml=new XmlSerializer(typeof(Player));
            Player copy;
            using(var f=new MemoryStream())
            {
                xml.Serialize(f,actor);
                f.Position=0;
                copy=(Player)xml.Deserialize(f);
            }
            copy.Learn9(999);
            Check(actor.Mature9==copy.Mature9 && actor.Pace9==copy.Pace9 && actor.PeakAge==copy.PeakAge &&
                actor.PeakSpan9==copy.PeakSpan9 && actor.Decline9==copy.Decline9,"XML parameters");
            c.SeasonLearn9(actor,2027);
            c.SeasonLearn9(copy,2027);
            Check(actor.Profile31.Points.SequenceEqual(copy.Profile31.Points) &&
                copy.MinutesCredit==actor.MinutesCredit && copy.PracticeProgress==actor.PracticeProgress,"XML continuation");
        }

        static void Pairs(Career c,string role)
        {
            double[] score=new double[10];
            int[] real=new int[10];
            for(int i=1;i<=80;i++)
            {
                for(int j=0;j<score.Length;j++)
                {
                    var p=Prospect(i,19,role);
                    p.Mature9=19;
                    p.Pace9=j==0||j==2?.65:j==1||j==3?1.8:1;
                    if(j==9)p.Fatigue=95;
                    double start=Skills341.Level(p);
                    int n=p.Profile31.Points.Sum(x=>(int)x);
                    int year=j==5?2039:2026;
                    c.SeasonLearn9(p,year,j==7?League33.Mhl:j==8?League33.Vhl:League33.Khl,
                        minutes:j==6?2:0,games:j==2||j==3?0:50,practices:j<2?0:140);
                    real[j]+=p.Profile31.Points.Sum(x=>(int)x)-n;
                    score[j]+=Skills341.Level(p)-start;
                    Check(p.MinutesCredit<105 && p.PracticeProgress<24,"unspent credit");
                    Check((j>=2 || p.Progress33.PracticeGains==0) &&
                          ((j!=2 && j!=3) || p.Progress33.IceGains==0),"cross credit");
                }
            }
            Check(real[1]>real[0]*2 && real[3]>real[2]*2 && real[4]>real[5] &&
                real[4]>real[9] && score[4]>score[6] && score[7]>score[6] && score[8]>score[6],"paired learning");
            Console.WriteLine("PAIRS {0} n=80 OVR={1} skills={2}",role,
                string.Join("/",score.Select(s=>(s/80).ToString("F2"))),
                string.Join("/",real.Select(s=>(s/80.0).ToString("F2"))));

            var old=Prospect(30,37,role);
            old.NaturalFitness=72;
            old.PeakAge=26;
            bool g=role==Roles[2];
            double Rate(string key)=>Development33.Rate(old,2026,key);
            Check(Rate(g?"g_reaction":"acceleration")<Rate(g?"g_stick":"finishing") &&
                  Rate(g?"g_stick":"finishing")<Rate(g?"g_positioning":"passing") &&
                  Rate(g?"g_positioning":"passing")<Rate(g?"g_concentration":"concentration"),"decline curves");
            c.SeasonLearn9(old,2026,games:0,practices:0);
            var v=(byte[])old.Profile31.Points.Clone();
            c.SeasonLearn9(old,2026,games:0,practices:0);
            Check(v.SequenceEqual(old.Profile31.Points),"repeat decline");
            var outOfPlay=Prospect(31,18,role);
            outOfPlay.ReturnDay=int.MaxValue;
            c.SeasonLearn9(outOfPlay,2026);
            Check(outOfPlay.MinutesCredit==0 && outOfPlay.PracticeProgress==0,"injured credit");
            var active=Prospect(32,18,role);
            c.IceGrowth33(active,15,League33.Khl,78);
            double credit=active.MinutesCredit;
            c.IceGrowth33(active,15,League33.Khl,78);
            Check(credit>0 && active.MinutesCredit==credit,"same day");
        }

        static void Normal(Career c,string role)
        {
            int sum=0,start=0,strong=0;
            for(int i=1;i<=200;i++)
            {
                var p=Prospect(i,17,role,52+i%14,66+i%23);
                int max=p.Overall;
                start+=max;
                for(int age=17;age<=32;age++)
                {
                    c.SeasonLearn9(p,p.BirthYear+age,age<20?League33.Mhl:age<23?League33.Vhl:League33.Khl);
                    Check(p.Overall<=p.Ceiling && p.Overall<90,"ordinary ceiling "+i+" "+age+" "+max+" "+p.Overall+"/"+p.Ceiling);
                    max=Math.Max(max,p.Overall);
                }
                sum+=max;
                if(max>=85)strong++;
            }
            Console.WriteLine("NORMAL {0} n=200 start={1:F2} best={2:F2} best85={3}",role,start/200.0,sum/200.0,strong);
        }

        static void Opening()
        {
            var c=Career.NewOffice31(0,42191,solo73:true);
            c.ValidateProfiles31();
            int paid=0;
            foreach(string role in Roles)
            {
                var set=c.Players.Where(p=>p.Position==role && p.Uses343 && p.Room343>2500 &&
                    p.DevelopmentAge343(2026)<25 && p.ReturnDay<=c.Day).Take(12).ToArray();
                Check(set.Length>0,"opening samples");
                foreach(var p in set)
                {
                    var v=p.Profile31;
                    int room=p.Room343,used=v.Origin341.Used100343;
                    int before=Skills341.Role(v.Origin341.Role).Score(v.Points);
                    p.Log33(2026).LastAge=2026;
                    c.SeasonLearn9(p,2026);
                    int delta=Skills341.Role(v.Origin341.Role).Score(v.Points)-before;
                    Check(delta>=0 && delta==v.Origin341.Used100343-used && room-p.Room343==10*delta &&
                        p.Overall==Skills341.Round(Skills341.Level(p)) && room>=delta*10,"debit");
                    if(delta>0)paid++;
                }
            }
            Check(paid>=3,"opening gains");
            Console.WriteLine("OPENING debit paid="+paid);
        }

        static void Trajectories(Career c)
        {
            var watch=Stopwatch.StartNew();
            foreach(string role in Roles)
            {
                Pairs(c,role);
                Normal(c,role);
                int count=0,early=0,late=0,top=0,max=0,skill=0,potential=0,window=0;
                for(int i=0;i<200;i++)
                {
                    var p=Prospect(i,17,role,71+i%12,93+i%7);
                    int reached=0,best=p.Overall;
                    Check(best<90,"initial rating");
                    bool standout=false;
                    for(int age=17;age<=32;age++)
                    {
                        c.SeasonLearn9(p,p.BirthYear+age);
                        if(p.Overall>=93 && reached==0)reached=age;
                        if(age==20 && p.Overall>=90)early++;
                        max=Math.Max(max,p.Overall);
                        best=Math.Max(best,p.Overall);
                        standout|=p.Profile31.Points.Any(x=>x>=95);
                        Check(p.Overall<=p.Ceiling && p.Overall==Skills341.Round(Skills341.Level(p)),"unpaid rating");
                    }
                    if(reached>0)count++;
                    if(reached>=25)late++;
                    if(best>=95)top++;
                    if(standout)skill++;
                    if(p.Ceiling>=95)potential++;
                    if(reached>=21 && reached<=28)window++;
                }
                Console.WriteLine("SYNTH {0} n=200 at90_by20={1} any93={2} age25plus93={3} any95={4} max={5} skill95={6} cap95={7} window93={8}",
                    role,early,count,late,top,max,skill,potential,window);
                Check(early>0 && early<60 && count>0 && count<200 && late>0 && top>0 && window>0 && skill>top &&
                    potential>=top && max>=97,"reachable elite path");
            }
            Console.WriteLine("elapsed "+watch.Elapsed);
        }

        [STAThread] public static int Main()
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var c=new Career{BargainingSeed=5126,SeasonYear=2026,Day=5};
            Distribution(c);
            Trajectories(c);
            Opening();
            return 0;
        }
    }
}
