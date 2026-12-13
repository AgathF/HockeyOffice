using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using HockeyOffice;

// Compile as a test against each tree. Pass invitations only via child stdin.
internal static class Versions416
{
    static int Guest()
    {
        try {
            using(var peer=new LanPeer(Console.ReadLine()))
            {
                var response=peer.Call(new Query {Kind="join",Name="Guest",Club=1});
                if(response.View==null || response.View.Club!=1)return 2;
                var ready=Order.Make(response.View,"ready");
                if(!peer.Call(new Query{Kind="act",Command=ready}).Result.Ok)return 3;
                for(int i=0;i<80;i++){
                    if(peer.Call(new Query{Kind="sync"}).View.League.Day==1)return 0;
                    System.Threading.Thread.Sleep(100);
                }
                return 4;
            }
        }
        catch(UnauthorizedAccessException){return 21;}
        catch(IOException e){return e.GetType().Name=="IpErrors"?22:23;}
    }
    static void Check(bool ok){if(!ok)throw new Exception("incompatible host or slot");}
    public static int Main(string[] args)
    {
        if(args[0]=="guest")return Guest();
        if(args[0]=="new")
        {
            using(var s=Session.Create(args[1],2,false,CoopChecks.People(2),42191))
            {
                var a=s.Enter(0,"6100");var b=s.Enter(1,"6101");
                CoopChecks.Step(s,a,30);CoopChecks.Step(s,a,11);
                CoopChecks.Send(s,b,CoopChecks.Act(s,b,"ready"));
                CoopChecks.Inspect(s.Model);
            }
            return 0;
        }
        if(args[0]=="resume")
        {
            using(var s=Session.Load(args[1]))
            {
                var a=s.Enter(0,"6100");var b=s.Enter(1,"6101");
                Check(s.Model.Day==41 && CoopChecks.See(s,b).League.Seats.Single(x=>x.Slot==1).Ready);
                CoopChecks.Send(s,a,CoopChecks.Act(s,a,"ready"));
                Check(s.Model.Day==42 && CoopChecks.See(s,b).League.Seats.All(x=>!x.Ready));
                CoopChecks.Inspect(s.Model);
            }
            using(var s=Session.Load(args[1]))
            {
                Check(CoopChecks.See(s,s.Enter(1,"6101")).League.Day==42);
                CoopChecks.Inspect(s.Model);
            }
            Console.WriteLine("PASS 0.41.5 shared save 41 -> 42, flags, seats, replay union, reload");
            return 0;
        }
        using(var room=Session.Create(Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop"),2,true,CoopChecks.People(1),42191))
        using(var host=new LanHost(room,null,0))
        {
            var owner=room.Enter(0,"6100");
            var child=new ProcessStartInfo(Path.GetFullPath(args[0]),"guest") {
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true
            };
            var guestPath=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"guest")).FullName;
            foreach(string k in new[]{"TEMP","TMP","HOCKEY_HOME"})child.EnvironmentVariables[k]=guestPath;
            if(args[1]=="0")CoopChecks.Send(room,owner,CoopChecks.Act(room,owner,"ready"),false);
            using(var proc=Process.Start(child))
            {
                proc.StandardInput.WriteLine(host.Invites[0]);proc.StandardInput.Close();
                if(args[1]=="0"){
                    for(int i=0;i<80 && CoopChecks.See(room,owner).League.Seats.Length!=2;i++)
                        System.Threading.Thread.Sleep(100);
                    CoopChecks.Send(room,owner,CoopChecks.Act(room,owner,"ready"));
                }
                Check(proc.WaitForExit(30000));
                Console.WriteLine("host={0} guest={1} code={2} registrations={3}",typeof(Versions416).Assembly.GetName().Version,
                    FileVersionInfo.GetVersionInfo(child.FileName).FileVersion,proc.ExitCode,room.Model.Room.Members.Count);
                Check(proc.ExitCode==int.Parse(args[1]));
                Check(room.Model.Room.Members.Count==(proc.ExitCode==0?2:1));
                Check(room.Model.Day==(proc.ExitCode==0?1:0));
            }
        }
        return 0;
    }
}
