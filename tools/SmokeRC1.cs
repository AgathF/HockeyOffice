// Standalone .NET Framework probe. Run against unpacked files with isolated TEMP and HOCKEY_HOME.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

internal static class SmokeRC1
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
        Check(asm.GetName().Version.ToString()=="0.42.0.1","wrong assembly");
        string slot=null;
        using(var watchdog = new System.Threading.Timer(_=>Environment.Exit(2),null,60000,-1))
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
                    Check(office.Text.Contains("0.42"),"wrong office title");
                    office.Close();
                }
                catch(Exception e) {Console.WriteLine(e);Environment.Exit(1);}
            };
            Application.Idle+=(a,b)=>{if(!timer.Enabled && slot==null) timer.Start();};
            asm.EntryPoint.Invoke(null,new object[]{new string[0]});
        }
        Check(slot!=null && File.Exists(slot) && Path.GetFullPath(slot).StartsWith(home,StringComparison.OrdinalIgnoreCase),"slot");
        Check(saves.GetMethod("Read").Invoke(null,new object[]{slot})!=null,"reload");
        Console.WriteLine("PASS RC1: Windows entry point, roster, isolated slot, reload");
    }
}
