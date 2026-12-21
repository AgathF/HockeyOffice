using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Threading;

namespace HockeyOffice
{
    internal static class Rc9Modes
    {
        // Diagnostic only. Two copies of the same starting slot, no calendar,
        // settlement, roster edits or changes to shot probabilities.
        static void Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            var local=Saves.Read(args[0]);
            var north=Saves.Read(args[0]);
            if(local.Day!=0 || local.Club!=0 || !local.HasNhl82)throw new InvalidDataException("Expected K1 opening");
            north.Club=NhlRules82.Team("DAL");
            var teams=local.Khl7().Where(t=>t!=local.Club && Hockey.Clubs[t]!="ЦСКА").OrderBy(t=>t).Take(18).ToArray();
            using(var output=new StreamWriter(args[1]))
            {
                output.WriteLine("pair;home;away;seed;spatial;shots;chances;xG;score;shootout");
                for(int pair=0;pair<18;pair++)
                {
                    int i=pair%9, round=pair/9;
                    int a=teams[i],b=teams[9+(i+round)%9];
                    int home=round==0?a:b,away=round==0?b:a;
                    int seed=42910+pair;
                    string unit=null;
                    var styles=new[]{local.SystemFor(home),local.SystemFor(away)};
                    foreach(var c in new[]{local,north})
                    {
                        var g=c.CreateMatch(home,away,styles,new Player[2],true,seed);
                        g.Stage=1;
                        string ids=string.Join(",",g.Squad.Select(x=>x.Id));
                        if((unit!=null && unit!=ids) || g.Spatial!=(c==local))throw new InvalidDataException("Lineup or mode");
                        unit=ids;
                        while(g.NextPeriod()){}
                        output.WriteLine(string.Join(";",pair,home,away,seed,g.Spatial,g.Squad.Sum(p=>p.Shots),
                            g.ShotLog.Count,g.ShotLog.Sum(x=>x.Chance),g.Score.Sum(),g.Shootout?1:0));
                    }
                }
            }
        }
    }
}
