using System;
using System.IO;
using System.Linq;
using System.Text;
using HockeyOffice;

// Compiled only by probe.ps1. The game assembly and save slots are never opened.
internal static class G34Probe
{
    static int Main(string[] args)
    {
        if(args.Length==3 && args[0]=="package") return Import31.Main(args);
        if(args.Length!=1) throw new ArgumentException("Expected a snapshot filename.");
        var c=Career.New(0,42191);
        if(c.Day!=0) throw new Exception("Expected season opening.");
        using (var output = new StreamWriter(args[0], false, new UTF8Encoding(false))) {
            output.WriteLine("id,league,position,overall,ceiling,points,attrs,wage,years");
            foreach(var p in c.Players.Where(x=>x.Team>=0).Concat(c.VhlPlayers41()).OrderBy(x=>x.Id,StringComparer.Ordinal)) {
                if(p.Profile31==null) throw new Exception(p.Id);
                output.WriteLine(string.Join(",",p.Id,c.Players.Contains(p)?"KHL":"VHL",
                    p.Profile31.Goalie?"G":p.Position=="Защитник"?"D":"F",p.Overall,p.Ceiling,
                    string.Join(" ",p.Profile31.Points), string.Join(" ",p.Attributes),
                    p.Wage,p.Years));
            }
        }
        return 0;
    }
}
