using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using HockeyOffice;

internal static class Integration418
{
    static int checks;
    static void Check(bool ok,string name)
    {
        if(!ok) throw new Exception(name);
        checks++;
    }
    static string[] Ice(PeriodGame g,int side,int t)
    {
        return Enumerable.Range(0,6).Select(i=>g.FrameValue(t,12+18*side+3*i)).Where(i=>i!=255)
            .Select(i=>g.Squad[i]).Where(p=>!p.Goalie).Select(p=>p.Id).ToArray();
    }
    static string Digest(PeriodGame g)
    {
        return Wire.Hash(string.Join("\n",g.Events)+":"+Convert.ToBase64String(g.PositionFrames)+":"+
            string.Join("|",g.Squad.Select(p=>p.Id+"/"+p.IceSeconds+"/"+p.PowerSeconds+"/"+p.KillSeconds+"/"+p.Goals))+
            string.Join("|",g.Results418.Select(r=>r.Summary)));
    }
    static void Put(PeriodGame g,int side,string id,int end)
    {
        g.BoxVisits.Add(new PenaltyVisit {Player=id,Side=side,Start=0,Released=end,Reason="fixture"});
    }
    static PeriodGame Match(Career c,int seed=751)
    {
        return c.CreateMatch(0,1,new[]{c.Style,2},new Player[2],true,seed);
    }
    static void Strength(Career c)
    {
        for(int mode=0;mode<3;mode++)
        {
            var g=Match(c);
            var held=g.Units418[6].Ids[0];
            Put(g,1,held,120);
            if(mode>=1) Put(g,1,g.Units418[7].Ids[0],110);
            if(mode==2) Put(g,0,g.Units418[0].Ids[0],105);
            g.Step(5);
            var a=Ice(g,0,0); var b=Ice(g,1,0);
            Check(a.Length==(mode==2?4:5) && b.Length==(mode==0?4:3),"strength "+mode);
            Check(!a.Concat(b).Any(id=>g.BoxVisits.Any(v=>v.Player==id)),"player in box");
            Check(a.Concat(b).Distinct().Count()==a.Length+b.Length,"duplicate");
            int k=Array.FindIndex(g.Results418,r=>r.Seconds==5);
            Check(g.DeploymentCaption(0).Contains(Brigade418.Title(k)) && (mode==0 || g.DeploymentCaption(0).Contains("треугольник")),"board label");
            if(mode<2)Check(g.Units418[k].Ids.SequenceEqual(a),"real power lineup");
            Check(g.Squad.Where(p=>a.Contains(p.Id)).All(p=>p.PowerSeconds==5 && p.IceSeconds==5),"time");
            Check(g.Squad.Where(p=>b.Contains(p.Id)).All(p=>p.KillSeconds==5),"kill time");
            Console.WriteLine("Frame "+a.Length+"v"+b.Length+" · "+g.Units418[k].Scheme+" · replacement OK");
            if(mode==0)
            {
                foreach(var v in g.BoxVisits) v.Released=5;
                g.Step(5);
                Check(Ice(g,0,1).Length==5 && Ice(g,1,1).Length==5 && g.PowerSeconds[0]==5,"return");
            }
        }
        var away=c.CreateMatch(1,0,new[]{2,c.Style},new Player[2],true,822);
        Put(away,0,away.Units418[2].Ids[0],120);
        away.Step(5);
        int ix=Array.FindIndex(away.Results418,4,r=>r.Seconds==5);
        Check(away.Units418[ix].Ids.SequenceEqual(Ice(away,1,0)),"away agreement");
    }
    static void Diagnose(string folder)
    {
        var c=Career.New(0,42191);
        using(var file=new StreamWriter(Path.Combine(folder,"switches.csv")))
        {
            file.WriteLine("variant;seconds;passes;complete;across;exits;entriesByPass;drawWins;retained;pickups;shots;danger12;reboundShots;ppShots;xg;sumP;goals");
            foreach(string variant in new[]{"full","noChoice","noDelivery","noPickup","noDraw","noRebounds","noFinish","autoUnits"})
            {
                var g=Series321.Match(c,0);
                var m=g.Episodes32;
                m.Route418=variant!="noChoice";m.Delivery418=variant!="noDelivery";
                m.Pickup418=variant!="noPickup";m.Draw418=variant!="noDraw";
                m.Loose418=variant!="noRebounds";m.Shot418=variant!="noFinish";
                if(variant=="autoUnits") m.UnitsEnabled418=false;
                g.Step(1200);
                m.Finish();
                var t=m.Totals.Cast<EpisodeTotals32>().ToArray();
                file.WriteLine(string.Join(";",variant,g.Elapsed,t.Sum(x=>x.Attempts),t.Sum(x=>x.Completed),t.Sum(x=>x.Cross),
                    t.Sum(x=>x.Exits),m.Entries418,t.Sum(x=>x.DrawWins),t.Sum(x=>x.Retained),m.Pickups418,t.Sum(x=>x.Shots),
                    m.Dangerous418,t.Sum(x=>x.Rebounds),m.Totals[0,1].Shots+m.Totals[1,1].Shots,
                    t.Sum(x=>x.Xg).ToString("F4",CultureInfo.InvariantCulture),
                    g.ShotLog.Where(x=>m.Forecasts.ContainsKey(x)).Sum(x=>x.Chance).ToString("F4",CultureInfo.InvariantCulture),t.Sum(x=>x.Goals)));
            }
        }
        EpisodePairs32.Run(folder);
    }
    static void Window(Career c,string path)
    {
        Application.EnableVisualStyles();
        using(var font=new Font("Segoe UI",10))
        using(var f=new BrigadeEditor418(c,font,run=>run()))
        {
            f.Show();Application.DoEvents();
            var boxes=f.Controls.Find("player0",true);
            Check(boxes.Length==1 && ((ComboBox)boxes[0]).SelectedIndex>=0,"editor");
            using(var bmp=new Bitmap(f.Width,f.Height)) {f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));bmp.Save(path);}
            f.Close();
        }
        var p=c.ClubSelection().Forwards.First();
        using(var window=new SkillWindow31(Office.Summary31(p),i=>{}))
        {
            window.Populate(new[]{Office.Summary31(p)},new[]{c.View31(p)});
            window.RefreshGrowth33(c,p);
            window.Show(); Application.DoEvents();
            var tabs=window.Controls.OfType<TabControl>().Single();
            Check(tabs.TabPages.Count==3,"growth");
            tabs.SelectedIndex=2;Application.DoEvents();
            using(var bmp=new Bitmap(window.Width,window.Height)) {window.DrawToBitmap(bmp,new Rectangle(Point.Empty,window.Size));bmp.Save(path+".growth.png");}
            window.Close();
        }
    }

    [STAThread] public static void Main(string[] args)
    {
        try { Run(args); }
        catch(Exception ex) { Console.Error.WriteLine(ex);Environment.ExitCode=1; }
    }
    static void Run(string[] args)
    {
        string dir=Directory.CreateDirectory(args[0]).FullName;
        var c=Career.New(0,42191);
        if(args.Contains("window")) {Window(c,Path.Combine(dir,"board.png"));return;}
        if(args.Contains("diagnose")) {Diagnose(dir);return;}
        string save=Path.Combine(dir,"test.xml");
        var roster=c.ClubSelection();
        var pool=roster.Skaters.ToArray();
        var forward=roster.Forwards.Take(3).Select(p=>p.Id).ToArray();
        c.ProposeLine(false,1,forward);
        c.ProposeLine(true,1,roster.Defenders.Take(2).Select(p=>p.Id).ToArray());
        Check(c.ForwardLine.Accepted && c.DefencePair.Accepted,"line agreements");
        var units=Career.Defaults418(0);
        units[1].Alternate=units[1].TwoBack=units[3].Alternate=true;
        units=c.Pick418(pool,c.Style,units);
        var pin=units[0].Ids[1];
        units[0].Pins=2;
        units=c.Pick418(pool,c.Style,units,true);
        Check(units[0].Ids[1]==pin && units[0].Pins==2,"pin");
        Check(!units[0].Ids.Intersect(units[1].Ids).Any(),"rotation");
        Console.WriteLine(c.Agree418(units));
        Check(c.Special418!=null,"plan");
        var bad=units.Select(u=>u.Copy()).ToArray();bad[0].Ids[0]=pin;
        c.Agree418(bad); Check(c.Special418.Groups[0].Ids[0]!=pin,"duplicate accepted");
        var injured=pool.Single(p=>p.Id==pin);
        int old=injured.ReturnDay; injured.ReturnDay=4;
        Check(!Match(c).Units418.Any(u=>u.Ids.Contains(pin)),"injury");
        injured.ReturnDay=old;
        Check(Match(c).Units418[0].Ids[1]==pin,"return to plan");
        Strength(c);
        var p0=pool.First();
        c.Prescribe418(p0,3);p0.Focus31("passing");
        Check(c.Work418(p0,1)==3,"individual program");
        p0.RehabDays=1;Check(c.Work418(p0,3)==1,"rehab");p0.RehabDays=0;
        var g=Match(c,4411);
        Put(g,1,g.Units418[6].Ids[0],120);
        Check(c.PlaySlice(g,65),"play");
        Saves.Write(c,save);
        var copy=Saves.Read(save);
        var live=copy.Games.Single();
        Check(copy.Special418.Groups[0].Pins==2 && copy.ForwardLine.Accepted && copy.DefencePair.Accepted,"load plans");
        Check(copy.Players.Single(p=>p.Id==p0.Id).Intensity418==3,"load practice");
        while(g.Period<3) Check(c.PlayPeriod(g),"period");
        while(live.Period<3) Check(copy.PlaySlice(live,5,true),"tick");
        Check(Digest(g)==Digest(live),"resume differs");
        var archived=Career.ReadOfficial(Saves.PackOfficial41(g));
        Check(Digest(archived)==Digest(g) && archived.Live418==null && archived.DeploymentCaption(0)==g.DeploymentCaption(0),"packed replay");
        Check(g.FrameCount>=720 && Enumerable.Range(1,719).Any(i=>IceMotion.Continuous(g,i)),"motion");
        Check(g.Results418.Take(2).All(r=>r.Seconds>0),"both pp units");
        c.MatchLoad(g);
        foreach(var sk in g.Squad.Where(x=>x.IceSeconds>0))
        {
            var p=c.Players.Single(x=>x.Id==sk.Id);
            var snap=c.Sporting418(p);
            Check(snap.SecondsK==sk.IceSeconds && snap.Power==sk.PowerSeconds && snap.Kill==sk.KillSeconds,"double load");
            Check(snap.Permanent.Count==(sk.Goalie?20:28),"permanent skills");
        }
        Console.WriteLine("PASS live resume 65s, 5s vs periods, "+g.FrameCount+" frames, PP/PK time, "+string.Join(":",g.Score));
        var hidden=c.Players.First(x=>x.Team!=c.Club && !x.Known && c.Potential(x)=="Неизвестен");
        Check(c.Sporting418(hidden).VisiblePotential=="Неизвестен","potential");
        for(int i=0;i<5;i++)c.Advance();
        Saves.Write(c,save);
        var loaded=Saves.Read(save);
        var trained=loaded.Players.Single(x=>x.Id==p0.Id);
        Check(loaded.Day==5 && trained.Progress33.Practices>0 && trained.Profile31.Focus=="passing","practice and calendar");
        Check(Digest(loaded.Games.Single())==Digest(g),"replay");
        var ai=Career.New(0,42191);
        ai.Day=22;
        int team=Hockey.Teams.First(t=>t!=0 && ai.FarmSlot(t,ai.ReserveClub(t)) && ai.Players.Count(p=>p.Team==t && p.Position=="Нападающий")>12);
        var main=ai.Players.Where(p=>p.Team==team && p.Position=="Нападающий").OrderByDescending(p=>p.Overall).ToArray();
        var kid=main.Last();kid.BirthYear=2006;kid.TwoWay=true;kid.ClubEntryDay=kid.AssignedDay=0;kid.Overall=main[11].Overall-1;
        foreach(var x in main)x.ReturnDay=0;
        kid.Log33(ai.SeasonYear).Rust=6;
        Check(ai.DevelopmentLoan418(main,12,ai.ReserveClub(team))==kid,"prospect loan candidate");
        typeof(Career).GetMethod("FarmMorning",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(ai,null);
        Check(ai.Farm.Contains(kid) && !ai.Players.Contains(kid) && kid.WaiverUntil==0,"AI direct loan");
        Console.WriteLine("PASS day 5, saves, training, packed replay and AI loan. Checks "+checks);
    }
}