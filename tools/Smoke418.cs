// Standalone .NET Framework probe. Run against unpacked files with isolated TEMP and HOCKEY_HOME.
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;

internal static class Smoke418
{
    const BindingFlags Any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static object Field(object obj,string key) {return obj.GetType().GetField(key,Any).GetValue(obj);}
    static void Check(bool ok,string key) { if(!ok) throw new Exception(key); }
    [STAThread] public static void Main(string[] args)
    {
        try { Run(args); }
        catch(Exception e) {Console.WriteLine(e); Environment.ExitCode=1;}
    }
    static void Run(string[] args)
    {
        var path=Path.GetFullPath(args[0]);
        var home=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
        var asm=Assembly.LoadFrom(path);
        var saves=asm.GetType("HockeyOffice.Saves");
        var type=asm.GetType("HockeyOffice.Career");
        var match=asm.GetType("HockeyOffice.PeriodGame");
        var file=Path.GetFullPath(args[1]);
        if(asm.GetName().Version.ToString()=="0.41.7.0")
        {
            Check(!File.Exists(file),"new test path required");
            var career=type.GetMethods(Any).Single(x=>x.Name=="New" && x.GetParameters().Length==2).Invoke(null,new object[]{0,42191});
            var g=type.GetMethods().Single(x=>x.Name=="CreateMatch" && x.GetParameters().Length==6).Invoke(career,
                new object[]{0,1,new int[2],Array.CreateInstance(asm.GetType("HockeyOffice.Player"),2),true,3811});
            Check((bool)type.GetMethod("PlayPeriod").Invoke(career,new[]{g}),"period");
            saves.GetMethod("Write").Invoke(null,new[]{career,file});
            Console.WriteLine("PASS 0.41.7 synthetic first period");return;
        }
        Check(asm.GetName().Version.ToString()=="0.41.8.0","build");
        string slot=null;
        using(var timer=new Timer { Interval=150 })
        {
            timer.Tick+=(a,b)=>{
                var office=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Visible && f.GetType().Name=="Office");
                if(office==null)return;
                timer.Stop();
                try
                {
                    slot=(string)Field(office,"activeSave");
                    Check(((ListView)Field(office,"roster")).Items.Count>0,"empty roster");
                    var game=Field(office,"game");
                    var g=type.GetMethods().Single(x=>x.Name=="CreateMatch" && x.GetParameters().Length==6).Invoke(game,
                        new object[]{0,1,new int[2],Array.CreateInstance(asm.GetType("HockeyOffice.Player"),2),true,4512});
                    Check(Field(g,"Episodes32")!=null && ((Array)Field(g,"Units418")).Length==8,"model");
                    while((bool)match.GetMethod("NextPeriod").Invoke(g,null)) {}
                    Check(((byte[])match.GetProperty("PositionFrames").GetValue(g,null)).Length>=720*48,"frames");
                    office.Close();
                }
                catch(Exception e) {Console.WriteLine(e);Environment.Exit(1);}
            };
            Application.Idle+=(a,b)=>{if(!timer.Enabled && slot==null) timer.Start();};
            asm.EntryPoint.Invoke(null,new object[]{new string[0]});
        }
        Check(slot!=null && File.Exists(slot) && Path.GetFullPath(slot).StartsWith(home,StringComparison.OrdinalIgnoreCase),"slot");
        Check(saves.GetMethod("Read").Invoke(null,new object[]{slot})!=null,"reload");
        Console.WriteLine("PASS 0.41.8 Windows entry, office, roster, game with 8 units, frames and reload");
        var old=saves.GetMethod("Read").Invoke(null,new object[]{file});
        var live=((IEnumerable)Field(old,"Games")).Cast<object>().Single();
        Check(Field(live,"Episodes32")==null && Field(live,"Live418")==null,"legacy rules");
        for(int i=0;i<2;i++)Check((bool)type.GetMethod("PlayPeriod").Invoke(old,new[]{live}),"legacy resume");
        var next=Path.Combine(home,"migrated.xml");
        saves.GetMethod("Write").Invoke(null,new[]{old,next});
        var restored=saves.GetMethod("Read").Invoke(null,new object[]{next});
        Check(restored!=null,"old replay");
        Console.WriteLine("PASS old slot P2-P3 and write/read separate copy");
    }
}