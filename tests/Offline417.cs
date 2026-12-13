// Entry point of the private, precompiled offline kit. No arbitrary commands.
using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Security.Cryptography;
using HockeyOffice;

internal static class Offline417
{
    static string root, output;
    static string In(string relative) { return Path.Combine(root,relative); }
    static string Out(string relative) { return Path.Combine(output,relative); }
    static void Check(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
    static string Hash(string path)
    {
        using(var file=File.OpenRead(path))
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
    }
    static string Case(string label,string program,params string[] args)
    {
        Console.WriteLine("Running "+label);
        string home=Directory.CreateDirectory(Out(label+"-home")).FullName;
        var start=new ProcessStartInfo(In(program),string.Join(" ",args.Select(a=>"\""+a+"\""))) {
            UseShellExecute=false,WorkingDirectory=root,RedirectStandardOutput=true
        };
        foreach(string key in new[]{"TEMP","TMP","HOCKEY_HOME"})start.EnvironmentVariables[key]=home;
        start.EnvironmentVariables.Remove("HOCKEY_OPENING31");
        using(var child=Process.Start(start))
        {
            string log=child.StandardOutput.ReadToEnd();
            child.WaitForExit();
            File.WriteAllText(Out(label+".log"),log);
            Console.Write(log);
            Check(child.ExitCode==0,label+" exit "+child.ExitCode);
            return log;
        }
    }
    static void Verify()
    {
        root=AppDomain.CurrentDomain.BaseDirectory;
        output=Directory.CreateDirectory(In("run-"+Guid.NewGuid().ToString("N"))).FullName;
        Console.WriteLine("Offline 0.41.7   "+output);
        foreach(var line in File.ReadAllLines(In("inputs.sha256")))
        {
            var name=line.Substring(66);
            Check(Hash(In(name))==line.Substring(0,64),"file mismatch "+name);
        }
        var rules=Case("rules","Check417.exe","rules");
        Check(rules.Contains("PASS 240 triples") && rules.Contains("PASS rules checks=3144"),"rules");
        string old=Out("old413.xml");
        Case("legacy","CompatG2.exe",In("old/HockeyOffice.exe"),"new",old);
        string before=null,frames=null;
        foreach(string mode in new[]{"base","on","off"})
        {
            string game=mode=="base"?"base":"game";
            var result=Case("match-"+mode,game+"/Compare.exe",mode,Out("Motion-0.41.7.gif"));
            var saved=Case("replay-"+mode,"Frames321.exe",In(game+"/HockeyOffice.exe"),old);
            if(mode=="base"){before=result;frames=saved;}
            Check(result==before && saved==frames && result.Contains("score=6:1 frames=720 bytes=34560 events=155")
                && saved.Contains("replays=60 frames=43743"),"motion "+mode);
        }
        Case("motion","Check417.exe","motion",Out("motion"),old);
        foreach(string mode in new[]{"none","strict","archive"})
            Case("ui-"+mode,"Smoke.exe",In("game/HockeyOffice.exe"),mode,Out("profiles"),In("original"));
        Case("seeds","base/Season417.exe",Out("slots"),"seed",In("original"));
        File.Copy(In("match.csv"),Out("slots/match.csv"));
        Case("cards","Check417.exe","cards",In("OpeningSides32.dat"),Out("slots"),Out("cards"));
        foreach(string mode in new[]{"strict","archive"})
            Case("trial-"+mode,"Check417.exe","trial","G31-start-v2",mode,In("data"),In("prepared"),Out(mode));
        var baseline=Case("base-season","base/Season417.exe",Out("base-season"),old);
        var candidate=Case("season","game/Season417.exe",Out("season"),old);
        Check(baseline==candidate,"season drift");
        File.WriteAllText(Out("PASS.txt"),"HockeyOffice 0.41.7 offline\n"+before+frames+candidate);
        Console.WriteLine("PASS 0.41.7 offline");
    }
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            if(args.Length==0)Verify();
            else
            {
                string[] pass=args.Skip(1).ToArray();
                switch(args[0])
                {
                    case "rules": RulesCheck321.Main(pass);break;
                    case "motion": MotionChecks.Main(pass.Concat(new[]{"--office"}).ToArray());break;
                    case "cards": OpeningCards.Main(pass);break;
                    case "trial": OpeningTrial.Main(pass);break;
                    case "demo": MotionChecks.Main(new[]{"--demo"});break;
                    default:throw new ArgumentException("unknown offline command");
                }
            }
            return Environment.ExitCode;
        }
        catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
