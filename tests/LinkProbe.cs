using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Diagnostics;
using HockeyOffice;
internal static class LinkProbe {
 public static int Main(string[] args) {
  try {
   if(args.Length>0) {
    using(var peer=new LanPeer(Console.ReadLine())) {
     Console.WriteLine("guest pid="+Process.GetCurrentProcess().Id);
     var r=peer.Call(new Query { Kind="sync" });
     return r.Lobby.Length==1?0:1;
    }
   }
   using(var s=Session.Create(Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop"),2,true,CoopChecks.People(1),42191))
   using(var host=new LanHost(s,IPAddress.Loopback,0)) {
    Console.WriteLine("host pid="+Process.GetCurrentProcess().Id+" TCP "+host.Endpoint);
    using(var child=Process.Start(new ProcessStartInfo(typeof(LinkProbe).Assembly.Location,"guest"){
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true })) {
      child.StandardInput.WriteLine(host.Invites[0]);child.WaitForExit();return child.ExitCode;
    }
   }
  } catch(Exception e) { Console.WriteLine(e.GetBaseException());return 2; }
 }
}
