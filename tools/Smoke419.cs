// Standalone .NET Framework probe. Run against unpacked files with isolated TEMP and HOCKEY_HOME.
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;

internal static class Smoke419
{
    const BindingFlags Any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static object Field(object obj,string key) {return obj.GetType().GetField(key,Any).GetValue(obj);}
    static object Member(object obj,string key) {return obj.GetType().GetProperty(key,Any)?.GetValue(obj,null) ?? Field(obj,key);}
    static string Digest(object game)
    {
        var lines=((IEnumerable)Member(game,"Squad")).Cast<object>().Select(p=>string.Join("/",new[]{"Id","IceSeconds","PowerSeconds","KillSeconds","Goals"}.Select(k=>Member(p,k).ToString())));
        string all=string.Join("|",(int[])Member(game,"Score"))+"\n"+string.Join("\n",((IEnumerable)Member(game,"Events")).Cast<string>())+
            "\n"+string.Join("|",lines)+"\n"+Convert.ToBase64String((byte[])Member(game,"PositionFrames"));
        using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(all))).Replace("-","");
    }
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
        if(asm.GetName().Version.ToString()=="0.41.8.0")
        {
            Check(!File.Exists(file),"new test path required");
            var career=type.GetMethods(Any).Single(x=>x.Name=="New" && x.GetParameters().Length==2).Invoke(null,new object[]{0,42191});
            var g=type.GetMethods().Single(x=>x.Name=="CreateMatch" && x.GetParameters().Length==6).Invoke(career,
                new object[]{0,1,new int[2],Array.CreateInstance(asm.GetType("HockeyOffice.Player"),2),true,3811});
            Check((bool)type.GetMethod("PlayPeriod").Invoke(career,new[]{g}),"period");
            saves.GetMethod("Write").Invoke(null,new[]{career,file});
            for(int i=0;i<2;i++)Check((bool)type.GetMethod("PlayPeriod").Invoke(career,new[]{g}),"reference finish");
            File.WriteAllText(file+".expected",Digest(g));
            Console.WriteLine("PASS 0.41.8 synthetic first period and reference "+Digest(g));return;
        }
        Check(asm.GetName().Version.ToString()=="0.41.9.0","build");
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
        Console.WriteLine("PASS 0.41.9 Windows entry, office, roster, game with 8 units, frames and reload");
        var old=saves.GetMethod("Read").Invoke(null,new object[]{file});
        var live=((IEnumerable)Field(old,"Games")).Cast<object>().Single();
        Check(Field(live,"Live418")!=null && (int)Member(live,"Period")==1,"0.41.8 frozen skills");
        // Step recreates the non-serialized model on the first tick of period two.
        Check((bool)type.GetMethod("PlayPeriod").Invoke(old,new[]{live}) && Field(live,"Episodes32")!=null,"legacy resume");
        Check((bool)type.GetMethod("PlayPeriod").Invoke(old,new[]{live}) && (int)Member(live,"Period")==3,"legacy finish");
        Check(File.ReadAllText(file+".expected")==Digest(live),"events, minutes, score and frames differ from 0.41.8");
        Console.WriteLine("PASS identical replay "+Digest(live));
        var next=Path.Combine(home,"migrated.xml");
        saves.GetMethod("Write").Invoke(null,new[]{old,next});
        var restored=saves.GetMethod("Read").Invoke(null,new object[]{next});
        Check(restored!=null && (int)Field(restored,"PartialHistory41")==2026,"old replay and partial season");
        var accounts=(Array)Field(restored,"Accounts");
        long before=(long)Field(accounts.GetValue(0),"Accrued");
        type.GetMethod("AccrueRoster",Any).Invoke(restored,null);
        Check(before==(long)Field(accounts.GetValue(0),"Accrued"),"no duplicate salary on migration");
        Console.WriteLine("PASS old slot P2-P3 and write/read separate copy");
    }
}