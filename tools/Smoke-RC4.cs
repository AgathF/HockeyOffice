// Separate Windows ZIP probe. References the actual packaged executable, never the study binary.
// Only local careers and demos. C# 5 so the Framework inbox compiler is sufficient.
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;
using HockeyOffice;

static class SmokeRc4
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    static readonly Assembly Game = typeof(Career).Assembly;
    static Type Kind(string n) { return Game.GetType("HockeyOffice." + n, true); }
    static object Field(object o, string n) { return o.GetType().GetField(n, Flags).GetValue(o); }
    static object Call(object o, string n, params object[] a)
    {
        Type t=o as Type ?? o.GetType();
        return t.InvokeMember(n, Flags | BindingFlags.InvokeMethod, null, o is Type ? null : o, a);
    }
    static void Check(bool good,string msg) { if(!good) throw new InvalidDataException(msg); }

    static PeriodGame Match(Career c)
    {
        return c.Games.Single(x=>x.Day==c.Day && (x.Home==c.Club || x.Visitors==c.Club));
    }
    static object[] Pose(PeriodGame m,GoalieClip322 clip)
    {
        var motion=Activator.CreateInstance(Kind("IceMotion"),Flags,null,new object[]{m,clip.Frame,.5f},null);
        object keeper=((Array)Field(motion,"Players")).GetValue(clip.Keeper);
        return new object[]{Field(motion,"Puck"),Field(keeper,"Point")};
    }

    static void DayAndReplay(Career c,string home)
    {
        Check(c.Club==(int)Call(Kind("NhlRules82"),"Team","DAL") && Call(c,"LocalCap82","register",null)==null,"Dallas roster");
        var f=((IEnumerable)Call(c,"NhlSchedule82",2026)).Cast<object>()
            .First(x=>(int)Field(x,"Home")==c.Club || (int)Field(x,"Away")==c.Club);
        int d=(int)Field(f,"Day");
        c.Day=d-1;
        c.BargainingSeed=8293;
        Call(c,"AdvanceToward",d);
        Check(c.Day==d && c.PendingFixtures && c.AiScouts36.Count>0,"morning before fixtures");
        int desks=c.AiScouts36.Count;
        c.Advance();
        Check(c.Day==d && !c.PendingFixtures && c.AiScouts36.Count==desks,"same day resumed");
        var g=Match(c);
        Check(g.IceRules322==League322.Nhl && g.Period==3 && !g.Forfeit && g.PositionFrames.Length>=48*720 &&
            g.Plays322!=null && g.Plays322.Any(x=>x.G.Count>1),"official NHL game and goalie paths");
        var clip=g.Plays322.First(x=>x.G.Count>1);
        var original=Pose(g,clip);
        var path=Path.Combine(home,"match.xml");
        Saves.Write(c,path);
        var after=Saves.Read(path);
        var m=Match(after);
        var board=Call(Kind("Projection"),"Replay",after,Call(Kind("Projection"),"GameId",m));
        foreach(var copy in new[]{m,(PeriodGame)Call(board,"ForBoard")})
        {
            Check(g.PositionFrames.SequenceEqual(copy.PositionFrames) && g.Plays322.Count==copy.Plays322.Count &&
                copy.Score.SequenceEqual(g.Score) && Pose(copy,clip).SequenceEqual(original),"replay drift");
        }
        Console.WriteLine("PASS {0:yyyy-MM-dd} {1} {2}:{3} {4}. Frames {5}, keeper clips {6}, replay {7} {8}, slot + board",
            c.Date,Hockey.Clubs[g.Home],g.Score[0],g.Score[1],Hockey.Clubs[g.Visitors],g.PositionFrames.Length/48,
            g.Plays322.Count,clip.Frame,clip.Move);
    }

    [STAThread] static int Main(string[] args)
    {
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        var mode=args.Single();
        string home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
        Check(Directory.Exists(home) && !Directory.EnumerateFileSystemEntries(home).Any(),"empty probe profile required");
        Check(Game.GetName().Version.ToString()=="0.42.0.4" && Game.Location==Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"HockeyOffice.exe"),"local RC4 exe");
        bool demo=mode=="--goalie322" || mode=="--draft84-demo";
        Check(demo || mode=="top" || mode=="lower" || mode=="north","unsupported probe");
        bool complete=false,picked=false;
        int selected=-1;
        Career start=null;
        using(var watchdog=new System.Threading.Timer(x=>{Console.Error.WriteLine("Timeout "+mode);Environment.Exit(3);},null,150000,-1))
        using(var timer=new System.Windows.Forms.Timer{Interval=220})
        {
            timer.Tick+=delegate {
                try
                {
                    var w=Application.OpenForms.Cast<Form>().LastOrDefault(x=>x.Visible);
                    if(w==null)return;
                    string kind=w.GetType().Name;
                    if(kind=="ChooseLeague73" && !picked && !demo)
                    {
                        picked=true;
                        var b=(Button)Field(w,mode);
                        Check(b.Enabled && w.Text.Contains("RC4"),"enabled league button");
                        b.PerformClick();
                        var grid=(DataGridView)Field(w,"table");
                        Check(grid.Rows.Count==(mode=="top"?22:mode=="lower"?30:32),"club count");
                        if(mode=="north")
                        {
                            int dal=(int)Call(Kind("NhlRules82"),"Team","DAL");
                            grid.CurrentCell=grid.Rows.Cast<DataGridViewRow>().Single(r=>(int)r.Tag==dal).Cells[0];
                        }
                        else grid.CurrentCell=grid.Rows[3].Cells[0];
                        selected=(int)grid.CurrentRow.Tag;
                        Check((int)Field(w,"Team")==selected && ((Label)Field(w,"detail")).Text.Contains(Hockey.Clubs[selected]),
                            "different team in club preview");
                        w.AcceptButton.PerformClick();
                        return;
                    }
                    if(kind=="Office" && picked)
                    {
                        timer.Stop();
                        var file=(string)Field(w,"activeSave");
                        Check(file.StartsWith(home+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) && File.Exists(file),"isolated autosave");
                        start=Saves.Read(file);
                        Check(start.Date==new DateTime(2026,8,1) && start.Day==0 && start.Club==selected && start.Club==((Career)Field(w,"game")).Club &&
                            (mode=="top"?start.Club<22:mode=="lower"?start.Club>=22 && start.Club<52:start.Club>=52) &&
                            start.Players.Any(p=>p.Team==start.Club && p.Profile31!=null) && w.Text.Contains("v5.1"),"local career");
                        Console.WriteLine("PASS {0} {1} {2:yyyy-MM-dd} {3}",mode,Hockey.Clubs[start.Club],start.Date,Path.GetFileName(file));
                    }
                    else if(demo && kind==(mode=="--goalie322"?"GoalieDemo322":"DraftWindow84"))
                    {
                        timer.Stop();
                        if(mode=="--goalie322") Check(((ComboBox)Field(w,"scenes")).Items.Count==6,"six goalie scenes");
                        Check(w.Controls.Count>0 && w.Text.Length>0,"demo");
                        Console.WriteLine("PASS {0} {1}",mode,w.Text);
                    }
                    else return;
                    complete=true;
                    w.Close();
                }
                catch(Exception e){Console.Error.WriteLine(e);Environment.Exit(2);}
            };
            Application.Idle+=delegate {if(!complete && !timer.Enabled) timer.Start();};
            try
            {
                Game.EntryPoint.Invoke(null,new object[]{demo?new[]{mode}:new string[0]});
                Check(complete,"startup");
                System.Threading.SynchronizationContext.SetSynchronizationContext(null);
                if(mode=="north") DayAndReplay(start,home);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
