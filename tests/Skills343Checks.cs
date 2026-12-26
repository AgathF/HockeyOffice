using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HockeyOffice
{
public partial class Career
{
    internal void Annual343Test() { DevelopPlayers(); }
    internal void Minutes343Test(Player p,double min,League33 level)
    {
        LoadAndLearn33(p,min,level,Development33.Anchor(level));
    }
}
internal static class Skills343Checks
{
    sealed class Hit:Random
    {
        public override double NextDouble()=>0;
        public override int Next(int min,int max)=>min;
    }
    static void Check(bool ok,string s) { if(!ok) throw new Exception(s); }
    static string Key(Player p)=>string.Join("|",p.Overall,p.Ceiling,p.PracticeProgress,p.MinutesCredit,
        p.GrowthRoom341,Convert.ToBase64String(p.Profile31.Points));
    static void Legacy(string dir,string old)
    {
        string path=Path.Combine(dir,"previous.xml");
        File.Copy(old,path);
        var c=Saves.Read(path);
        Check(c.Preserve343 && c.SkillsVersion341==OpeningSkills341.Previous342,"legacy stamp");
        var before=c.Everyone31().Where(p=>p.Detailed341).ToDictionary(p=>p.Id,Key);
        Check(before.Count>0,"empty fixture");
        Saves.Write(c,path);
        var backup=path+".pre-g343.bak";
        var copy=Saves.Read(path);
        Check(copy.Compatible343 && !copy.Preserve343 && copy.Everyone31().Where(p=>p.Detailed341)
             .All(p=>!p.Uses343 && before[p.Id]==Key(p)),"legacy changed");
        Saves.Write(copy,path);
        Check(File.ReadAllBytes(old).SequenceEqual(File.ReadAllBytes(backup)),"lost backup");
        Console.WriteLine("PASS G342 slot, {0} profiles, two writes and byte exact rollback",before.Count);
    }
    static void Develop(Career c,Player p)
    {
        var o=p.Profile31.Origin341;
        int n=p.Room343;
        p.PracticeProgress=23.999999;
        c.EarnForTest33(p,1);
        Check(p.Room343<n && p.PracticeProgress<10 && o.Used100343>0,"training "+p.Id);
        p.MinutesCredit=104.999999;
        int pre=p.Room343;
        c.Minutes343Test(p,p.Profile31.Goalie?55:18,League33.Khl);
        Check(p.MinutesCredit<60 && p.Room343<pre && p.Room343>=0,"match "+p.Id);
        string now=Key(p);
        c.Minutes343Test(p,16,League33.Khl);
        c.FarmGrowth(p,20,p.Profile31.Goalie);
        Check(Key(p)==now,"duplicate");
        Console.WriteLine("PASS {0} practice / match / duplicate, remaining {1} {2} {3} thousandths",o.Role,n,pre,p.Room343);
    }
    static void Trial(Career c,Player p)
    {
        var o=p.Profile31.Origin341;
        var v=p.Profile31;
        var role=Skills341.Role(o.Role);
        var d=v.Keys.Where(k=>role.Cost343(k.Index)>0 && v.Points[k.Index]<99).OrderBy(k=>role.Cost343(k.Index)).First();
        int tick=role.Cost343(d.Index)*10;
        int available=tick-1;
        o.Adjusted1000=o.Baseline1000=10*o.Opening100+available;
        o.Weight100000=0;
        p.Ceiling=Skills341.Round(o.AdjustedPotential);
        v.Focus=d.Key; p.TrainingFocus=d.Channel;
        p.PracticeProgress=24;
        var before=Key(p);
        c.EarnForTest33(p,1);
        Check(before==Key(p) && p.Room343==available,"fraction charged");
        o.Adjusted1000++; o.Baseline1000++;
        p.Ceiling=Skills341.Round(o.AdjustedPotential);
        c.EarnForTest33(p,1);
        Check(p.Room343==0 && o.Used100343*10==tick && p.PracticeProgress<10,"fraction overrun");
        Console.WriteLine("PASS stopped at {0} and spent exactly {1} thousandths",available,tick);
    }
    static void Opportunity(Career c, Player p)
    {
        double[] a=new double[4];
        for(int i=0;i<4;i++)
        {
            p.Progress33=null; p.MinutesCredit=p.PracticeProgress=0;
            if(i==3)
                for(int d=1;d<=16;d++) Development33.Opportunity(p,2026,d,0);
            else
            {
                var level=i==1 ? League33.Vhl:League33.Khl;
                c.IceGrowth33(p,i==2?1:18,level,Development33.Anchor(level));
            }
            a[i]=p.MinutesCredit;
            c.EarnForTest33(p,1);
            a[i]+=p.PracticeProgress;
        }
        Check(a[0]>a[2] && a[1]>a[2] && a[2]>a[3],"practice opportunities");
        double lo=0,hi=0;
        for(int i=0;i<5;i++){ lo+=1/Development33.Learning(60+i,5-i); hi+=1/Development33.Learning(85+i,5-i); }
        Check(lo<hi && Development33.Teaching42(1.3,facility:1.3)<1.6,"rates");
        double ready=Development33.Readiness(p);
        p.Fatigue=95; p.RehabDays=10;
        Check(Development33.Readiness(p)<ready,"fatigue");
        Console.WriteLine("PASS practice + ice credits K18/V18/K1/bench {0}, relative cost 85-90 vs 60-65 {1:F2}",string.Join("/",a.Select(x=>x.ToString("F3"))),hi/lo);
    }
    static void Lines(Career c, Player[] players, string league, int neutral)
    {
        int[] teams=league=="KHL"?c.Khl7():c.Vhl7();
        var copy=players.ToDictionary(p=>p,p=>(byte[])p.Profile31.Points.Clone());
        Dictionary<string,int> Choose()
        {
            var result=new Dictionary<string,int>();
            foreach(int team in teams)
            {
                var s=c.SelectSquad(team,c.Style,null);
                void Assign(Player[] group,int n)
                {
                    for(int i=0;i<group.Length;i++) result[team+"/"+group[i].Id]=i/n+1;
                }
                Assign(s.Forwards,3); Assign(s.Defenders,2); Assign(s.Keepers,1);
            }
            return result;
        }
        var a=Choose();
        foreach(var p in players)
        {
            var v=p.Profile31;
            foreach(string k in (v.Goalie?"g_stick g_behind_net":"speed acceleration agility").Split(' '))
            {
                int i=v.Find(k).Index;
                if(v.Origin341.Evidence[i]=='E') v.Points[i]=(byte)(v.Goalie?70:neutral);
            }
            Skills341.Refresh(p);
        }
        var b=Choose();
        foreach(var p in players) {p.Profile31.Points=copy[p]; Skills341.Refresh(p);}
        var again=Choose();
        Check(a.Count==again.Count && a.All(x=>again[x.Key]==x.Value),"line restoration");
        Console.WriteLine("PASS {0} SelectSquad {1} teams / {2} selections, neutral E: {3} moved, {4} out, {5} in",league,
            teams.Length,a.Count,a.Count(x=>b.TryGetValue(x.Key,out var value) && x.Value!=value),a.Keys.Except(b.Keys).Count(),b.Keys.Except(a.Keys).Count());
    }
    public static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding=Encoding.UTF8;
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"skills343-"+Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            var store=Snapshots11.UseFull?OpeningSkills341.ReadFull(File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Skills61.gz"))):OpeningSkills341.Read(File.ReadAllBytes(OpeningSkills341.Location));
            var c=Career.NewOffice31(0,42191,solo73:true);
            c.ValidateProfiles31();
            var roster=c.Everyone31().ToDictionary(p=>p.Id);
            var people=new Dictionary<string,string>();
            int nhl=0;
            foreach(var x in store.Rows.Values)
            {
                Player p;
                if(x.League=="NHL")
                {
                    int n=int.Parse(x.Id.Substring(3));
                    p=new Player { Id="nhl:"+n, Position=x.Position, BirthYear=x.Birth, Wage=16, Team=82 };
                    Check(NhlSkills341.TryApply(p,n) && p.Wage==16 && p.Team==82 &&
                        !NhlSkills341.TryApply(p,n) && NhlSkills341.RatingId(n)==x.Rating,"NHL "+x.Id);
                    nhl++;
                }
                else p=roster[x.Id];
                var v=p.Profile31;
                Check(p.Uses343 && v.Points.Length==Skills31.For(v.Goalie).Length && v.Points.SequenceEqual(x.Points) &&
                     v.Origin341.RatingId==x.Rating && v.Origin341.Baseline1000==x.Base1000 &&
                     v.Origin341.Adjusted1000==x.Adjusted1000 && p.Overall==Skills341.Round(x.Current100/100.0)
                     && Skills341.Role(x.Kind).Score(v.Points)==x.Current100 && p.Room343==Math.Max(0,x.Adjusted1000-10*x.Current100),"origin "+x.Id);
                string key=Key(p);
                if(people.ContainsKey(x.Rating)) Check(people[x.Rating]==key,"linked "+x.Id);
                people[x.Rating]=key;
                Skills341.Refresh(p);
                Check(Key(p)==key,"refresh");
            }
            Check(people.Count==3623 && nhl==2328 && store.Rows.Count==3760,"register");
            Console.WriteLine("PASS {0} 3760 IDs, 3623 people, 1432 Career + 2328 adapter, 24/17",store.Hash);
            foreach(string lg in new[]{"KHL","VHL"})
            {
                var group=store.Rows.Values.Where(x=>x.League==lg).Select(x=>roster[x.Id]).ToArray();
                Lines(c,group,lg,lg=="KHL"?75:71);
            }
            int blocked=0;
            foreach(var p in roster.Values.Where(p=>p.Uses343 && p.Room343>0))
            {
                if(!p.CanPay343(2026)) blocked++;
            }
            Console.WriteLine("INFO K/V positive but currently unspendable {0}",blocked);
            var young=c.Players.Where(p=>p.Uses343 && p.DevelopmentAge343(2026)<23 && p.Room343>2500 && p.ReturnDay<=c.Day).ToList();
            var sk=young.Where(p=>!p.Profile31.Goalie).ToList();
            var nearPeak=sk.Last();
            int checkYear=2026+nearPeak.PhysicalPeak+2-nearPeak.DevelopmentAge343(2026);
            Check(Development33.Rate(nearPeak,checkYear,"speed")<0 && Development33.Rate(nearPeak,checkYear,"passing")>0,"individual peak");
            var own=sk.First(p=>p.Team==0);
            Check(c.View31(own).Skills.All(s=>s.Value.Contains("–")),"own skills");
            var zero=c.Players.First(p=>p.Uses343 && p.Room343==0 && p.ReturnDay<=c.Day);
            var z=Key(zero);
            c.EarnForTest33(zero,999);
            c.IceGrowth33(zero,60,League33.Khl,75);
            Check(Key(zero)==z,"zero");
            Develop(c,own);
            Develop(c,young.First(p=>p.Profile31.Goalie));
            int room=own.Room343,ceiling=own.Ceiling;
            var injury=new Injury {Day=c.Day, ReturnDay=c.Day+65};
            c.RegisterInjury(own,injury,new Hit());
            Check(injury.PotentialLoss==1 && own.Room343==room-1000,"injury");
            own.Ceiling=ceiling;
            Check(own.Room343==room-1000,"revived loss");
            own.Ceiling--;
            var path=Path.Combine(dir,"new.xml");
            var state=c.Everyone31().Where(p=>p.Uses343).ToDictionary(p=>p.Id,Key);
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            Check(copy.Everyone31().Where(p=>p.Uses343).All(p=>state[p.Id]==Key(p)),"save/load");
            var a=copy.Players.First(p=>p.Id==own.Id);
            a.Log33(copy.SeasonYear).SecondsK=50000;
            copy.Annual343Test();
            var post=Key(a);
            copy.Annual343Test();
            Check(post==Key(a) && a.Room343<=room-1000,"annual");
            copy.PastSeasons.Add(new SeasonBook{Year=2026});
            copy.SeasonYear=2027; copy.Day=Career.August(2027);
            a.Log33(2027);
            Skills341.Refresh(a);
            Check(Key(a)==post && a.DevelopmentAge343(2027)==own.DevelopmentAge343(2026)+1,"year");
            Console.WriteLine("PASS zero room, injury, save/load, annual development twice, 2027 journal");
            var foreign=c.Players.First(p=>p.Uses343 && p.Team>0 && !p.Known && c.Best(p)==null);
            var card=c.View31(foreign);
            string json=Wire.Json().Serialize(card)+Wire.Json().Serialize(c.View31(own));
            Check(card.Skills.Values.All(v=>v=="?" || v.Contains("–")) && new[]{"Ceiling","Origin341","Adjusted1000","RatingId","PriorMask","StartAge343","Used100343","Lost343","Weight100000","Decisiveness342"}.All(k=>!json.Contains(k)),"projection");
            double ranking=c.Rank419(foreign,0), required=c.Assess419(0,null,foreign).Required;
            foreign.Ceiling=1; foreign.Profile31.Origin341.Adjusted1000=1000;
            Check(c.Rank419(foreign,0)==ranking && c.Assess419(0,null,foreign).Required==required,"AI leaked hidden potential");
            Console.WriteLine("PASS owner / foreign projection and AI");
            // A synthetic bound intentionally breaks the signed opening provenance. Test it after the save.
            Trial(c,sk.First(p=>p!=own && p!=sk.Last()));
            Opportunity(c,sk.Last());
            var high=sk.First(p=>p!=own && p.Room343>2500 && p!=sk.Last());
            high.Focus31("speed");
            int index=high.Profile31.Find("speed").Index;
            var highMarks=high.Profile31.Points;
            highMarks[index]=94;
            var origin=high.Profile31.Origin341;
            origin.Opening100=origin.Role100=Skills341.Role(origin.Role).Score(highMarks);
            origin.Adjusted1000=origin.Baseline1000=origin.Opening100*10+3000;
            high.Ceiling=Skills341.Round(origin.AdjustedPotential);
            high.PracticeProgress=24;
            for(int d=0;d<24 && highMarks[index]==94;d++) {c.Day++;c.EarnForTest33(high,35);}
            Check(highMarks[index]>94 && high.Ceiling+3<94,"specialty cap");
            Console.WriteLine("PASS physical/technical peaks, speed 94+ with ceiling {0}",high.Ceiling);
            if(args.Length>0) Legacy(dir,args[0]);
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
}
