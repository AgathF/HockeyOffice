using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;
using HockeyOffice;

internal static class EpisodeChecks32
{
    static int checks;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static readonly XmlSerializer Xml=new XmlSerializer(typeof(PeriodGame));
    static void Check(bool ok,string label)
    {
        checks++;
        if(!ok) throw new InvalidDataException(label);
    }
    static string Hash(PeriodGame game)
    {
        using(var stream=new MemoryStream())
        using(var h=SHA256.Create())
        {
            Xml.Serialize(stream,game);
            return BitConverter.ToString(h.ComputeHash(stream.ToArray())).Replace("-","");
        }
    }

    // One directed probe per stable v1 key. No disclosure of any actual player's vector.
    static readonly string[] Field={
        "protection","outlet","receive","pass","point","finish","crease","draw",
        "pressure","kill","solo","pressure","pass","pressure","outlet","pass","pressure",
        "support","pressure","support","pass","draw","pressure","outlet","outlet","outlet",
        "protection","draw","load","load","receive","draw","support","load"};
    static readonly string[] Net={
        "glove","blocker","low","rebound","low","rebound","freeze","save","low","breakaway",
        "retrieve","solo","save","lateral","save","freeze","solo","retrieve","save",
        "lateral","low","freeze","load","load"};
    static double Probe(EpisodeSkills32 s,string mechanism)
    {
        switch(mechanism)
        {
            case "protection":return s.Protection();
            case "outlet":return s.Outlet();
            case "receive":return s.Receive();
            case "pass":return s.Distribution();
            case "point":return s.Finish(0,false);
            case "finish":return s.Finish(2,false);
            case "crease":return s.Finish(3,false);
            case "draw":return s.Draw(75);
            case "pressure":return s.Pressure();
            case "kill":return s.Special(false,true);
            case "solo":return s.Solo(true,1);
            case "support":return s.Support();
            case "load":return s.Readiness(1800,0);
            case "glove":return s.Hands(7);
            case "blocker":return s.Hands(-7);
            case "low":return s.Save(3,0,false,false);
            case "rebound":return s.DirectRebound();
            case "freeze":return s.Catch();
            case "save":return s.Save(1,0,false,false);
            case "breakaway":return s.Solo(false,0);
            case "retrieve":return s.Retrieve();
            case "lateral":return s.Save(2,0,true,false);
            default:throw new InvalidOperationException(mechanism);
        }
    }
    static PlayerProfileV1 Profile(bool goalie)
    {
        return new PlayerProfileV1 { Kind=goalie?"G":"S",Points=Enumerable.Repeat((byte)75,goalie?24:34).ToArray() };
    }
    static void Skills(string dir)
    {
        using(var w=new StreamWriter(Path.Combine(dir,"skills.csv"),false,new UTF8Encoding(false)))
        {
            w.WriteLine("kind;index;key;name;probe;level60;level90;difference");
            foreach(bool g in new[]{false,true})
            {
                var set=Skills31.For(g);
                var tests=g?Net:Field;
                Check(set.Length==tests.Length,"v1 length");
                foreach(var k in set)
                {
                    var v=Profile(g);
                    string probe=tests[k.Index];
                    v.Points[k.Index]=60;
                    var lo=new EpisodeSkills32(v,"L",null);
                    v.Points[k.Index]=90;
                    var hi=new EpisodeSkills32(v,"L",null);
                    double a=Probe(lo,probe),b=Probe(hi,probe);
                    Check(b>a && lo.Value(k.Key)==60 && hi.Value(k.Key)==90,"sensitivity "+k.Key);
                    v.PriorMask=1L<<k.Index;
                    Check(new EpisodeSkills32(v,null,null).Value(k.Key,73)==73,"prior "+k.Key);
                    w.WriteLine(string.Join(";",v.Kind,k.Index,k.Key,k.Name,probe,a.ToString("F4",Inv),
                        b.ToString("F4",Inv),(b-a).ToString("F4",Inv)));
                }
            }
        }
        Check(ShotQuality32.Players==428 && ShotQuality32.Goals==3222 && ShotQuality32.Shots==35205,"local prior");
        var left=new EpisodeSkills32(Profile(false),"L","3?3???");
        var right=new EpisodeSkills32(Profile(false),"R","3?3???");
        var unknown=new EpisodeSkills32(null,"?",null);
        Check(left.Familiarity(0)==left.Familiarity(2) && left.Familiarity(1)==0 && unknown.Familiarity(0)==0,"universal");
        Check(new EpisodeSkills32(Profile(false),"L","30????").Familiarity(1)<0,"non-native");
        Check(left.Wall(0,4)>0 && left.Wall(0,4)==right.Wall(0,24) && left.Wall(0,4)==left.Wall(1,24)
              && unknown.Wall(1,24)==0 && right.Wall(0,14)==0,"mirror / unknown");
        var keeper=Profile(true);
        keeper.Points[0]=92; keeper.Points[1]=60;
        var gl=new EpisodeSkills32(keeper,"L",null);
        var gr=new EpisodeSkills32(keeper,"R",null);
        var gu=new EpisodeSkills32(keeper,"?",null);
        Check(gl.Hands(7)>gr.Hands(7) && gl.Hands(7)==gr.Hands(-7) && gu.Hands(7)==gu.Hands(-7),"glove");
        Check(gl.Solo(true,-1)==gr.Solo(true,1) && gu.Solo(false,-1)==gu.Solo(false,1),"duel mirror");
        Check(EpisodeModel32.Place(new MatchPlayer{Side=0},0,3)==0 &&
              EpisodeModel32.Place(new MatchPlayer{Side=1},2,3)==0 &&
              EpisodeModel32.Place(new MatchPlayer{Side=1,Defender=true},0,2)==4,"actual lanes");
        double mid=ShotQuality32.Estimate(50,4,0,false,false,0,1.3);
        Check(mid<ShotQuality32.Estimate(50,4,-6,true,false,0,1.3) &&
              mid<ShotQuality32.Estimate(50,4,0,false,true,0,1.3) &&
              mid<ShotQuality32.Estimate(50,4,0,false,false,1,1.3) &&
              mid>ShotQuality32.Estimate(43,7,0,false,false,0,.48),"geometry and context");
        Check(ShotQuality32.Estimate(49,4,-7,true,false,0,1.3)==
              ShotQuality32.Estimate(49,-4,7,true,false,0,1.3),"xG mirror");
        Check(new EpisodeTotals32().Rate60==null,"no minutes");
    }

    static PeriodGame Run(Career c,int home,int away,int seed,int mode,bool step=false)
    {
        var g=c.CreateMatch(home,away,new[]{home%4,away%4},new Player[2],true,seed);
        g.Stage=1;
        if(mode!=0) new EpisodeModel32(c,g,mode==2);
        if(step) { while(g.Step(5,true)) {} } else { while(g.NextPeriod()) {} }
        if(g.Episodes32==null) return g;
        var m=g.Episodes32;
        m.Finish();
        var rows=m.Totals.Cast<EpisodeTotals32>();
        Check(g.ClockSeconds==g.FrameCount*5 && rows.Sum(r=>r.Seconds)==2*g.ClockSeconds,"exposure "+seed);
        Check(rows.Sum(r=>r.Attempts)==g.PassAttempts.Sum() && rows.Sum(r=>r.Completed)==g.CompletedPasses.Sum(),"passes "+seed);
        Check(rows.Sum(r=>r.DrawWins)==g.Squad.Sum(p=>p.DrawsWon) && rows.Sum(r=>r.Recoveries)==rows.Sum(r=>r.DrawWins),"draws "+seed);
        Check(g.Squad.Sum(p=>p.Shots)==g.Squad.Sum(p=>p.Saves+p.Goals) && g.Squad.Select(p=>p.Id).Distinct().Count()==g.Squad.Count,"roster "+seed);
        Check(rows.Sum(r=>r.Shots)==g.ShotLog.Count(s=>m.Forecasts.ContainsKey(s)) &&
            rows.Sum(r=>r.Goals)==g.ShotLog.Count(s=>s.Goal&&m.Forecasts.ContainsKey(s)),"reviews "+seed);
        foreach(var shot in g.ShotLog.Where(m.Forecasts.ContainsKey))
        {
            var f=m.Forecasts[shot];
            Check(!shot.Empty && f.Xg>0 && f.Xg<1 && f.Adjusted>=.002 && f.Adjusted<=.85 &&
                Math.Abs(shot.Chance-(mode==1?f.Base:f.Adjusted))<1e-12,"probability "+seed);
        }
        return g;
    }

    static void Report(StreamWriter w,PeriodGame g,string name)
    {
        var m=g.Episodes32;
        for(int side=0;side<2;side++) for(int state=0;state<4;state++)
        {
            var t=m.Totals[side,state];
            var group=g.ShotLog.Where(s=>s.Side==side && m.Forecasts.ContainsKey(s)).Select(s=>m.Forecasts[s])
                .Where(f=>(f.Extra?3:f.For==f.Against?0:f.For>f.Against?1:2)==state).ToArray();
            w.WriteLine(string.Join(";",g.Seed,name,g.TeamAt(side),g.TeamAt(1-side),new[]{"EV","PP","PK","EX"}[state],
                t.Seconds,t.Attempts,t.Completed,t.Cross,t.Exits,t.BoardLoss,t.DrawWins,t.Retained,t.Recoveries,
                t.Shots,t.Goals,t.Frozen,t.Rebounds,t.Xg.ToString("F6",Inv),t.Rate60?.ToString("F5",Inv)??"",
                group.Sum(x=>x.Base).ToString("F7",Inv),group.Sum(x=>x.Adjusted).ToString("F7",Inv),
                group.Sum(x=>Math.Abs(x.Adjusted-x.Base)).ToString("F7",Inv)));
        }
    }

    static void Series(Career c,string dir)
    {
        var control=c.CreateMatch(0,1,new[]{0,1},new Player[2],true,7741);
        while(control.Step(5,true)) {}
        string digest=Hash(control);
        Console.WriteLine("control="+digest);
        Check(digest=="1323437F98167E82B65747518D2605DA461171B51E345B68B307BCAD3FA54DEB","reference game 0.41.7");
        int changed=0,plans=0;
        // Reverse fixtures with independent seeds check the apparent goal jump in the first 22 games.
        foreach(bool reverse in new[]{false,true})
        using(var w=new StreamWriter(Path.Combine(dir,reverse?"reverse.csv":"matches.csv"),false,new UTF8Encoding(false)))
        {
            w.WriteLine("seed;mode;club;opponent;state;seconds;passes;complete;across;exits;boardMiss;drawWins;retained;possession;shots;goals;frozen;reboundShots;xg;xg60;sumPBase;sumP32;sumAbsoluteChange");
            for(int i=0;i<22;i++)
            {
                int next=(i+1)%22,seed=(reverse?810017:42191)+i*751;
                int home=reverse?next:i,away=reverse?i:next;
                var normal=Run(c,home,away,seed,0);
                var shadow=Run(c,home,away,seed,1);
                var model=Run(c,home,away,seed,2);
                Check(Hash(normal)==Hash(shadow),"observer altered XML "+seed);
                var sliced=Run(c,home,away,seed,2,true);
                Check(Hash(model)==Hash(sliced),"slicing "+seed);
                Check(model.Episodes32.Totals.Cast<EpisodeTotals32>().Sum(t=>t.Xg)==
                    sliced.Episodes32.Totals.Cast<EpisodeTotals32>().Sum(t=>t.Xg),"slicing xG "+seed);
                Check(!Saves.ReadOfficial41(Saves.PackOfficial41(model)).ShotLog.Any(s=>s.Chance<0 || s.Chance>1),"packing");
                changed+=model.ShotLog.Count(s=>model.Episodes32.Forecasts.ContainsKey(s) &&
                    model.Episodes32.Forecasts[s].Adjusted!=model.Episodes32.Forecasts[s].Base);
                plans+=model.Episodes32.PlanChanges;
                Report(w,shadow,"base"); Report(w,model,"model");
            }
        }
        Check(changed>0 && plans>0,"active mode");
        Console.WriteLine("PASS 44 match pairs, XML controls and 5s steps, changed forecasts="+changed+" reordered unit-ticks="+plans);
    }

    // Fixed holdout to distinguish a systematic change in conversion from changed trajectories.
    // Both models score the same shots for each run. Only the active one determines outcomes.
    static void CheckSeeds(Career c,string dir)
    {
        var seeds=new Random(731903);
        using(var w=new StreamWriter(Path.Combine(dir,"seeds.csv"),false,new UTF8Encoding(false)))
        {
            w.WriteLine("fixture;seed;mode;shots;goals;xg;sumPBase;sumP32");
            for(int i=0;i<44;i++)
            {
                int a=i%22,b=(a+1)%22,key=seeds.Next(1000000,99000000);
                foreach(int mode in new[]{1,2})
                {
                    var g=Run(c,i<22?a:b,i<22?b:a,key,mode);
                    var m=g.Episodes32;
                    var shots=g.ShotLog.Where(m.Forecasts.ContainsKey).ToArray();
                    w.WriteLine(string.Join(";",i,key,mode==1?"base":"model",shots.Length,shots.Count(s=>s.Goal),
                        shots.Sum(s=>m.Forecasts[s].Xg).ToString("F7",Inv),
                        shots.Sum(s=>m.Forecasts[s].Base).ToString("F7",Inv),
                        shots.Sum(s=>m.Forecasts[s].Adjusted).ToString("F7",Inv)));
                }
            }
        }
        Console.WriteLine("PASS 44 holdout pairs for goal shift");
    }

    public static void Main(string[] args)
    {
        string dir=Directory.CreateDirectory(args[0]).FullName;
        Skills(dir);
        EpisodePairs32.Run(dir);
        var c=Career.New(0,42191); c.CompareOnly418=true;
        Series(c,dir);
        if(args.Contains("--seeds")) CheckSeeds(c,dir);
        Console.WriteLine("PASS episode checks="+checks);
    }
}
