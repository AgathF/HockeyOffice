using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Threading;
namespace HockeyOffice
{
    public partial class Career { internal NhlTotals82 ReplayCap10(int t)=>Count82(t,2026); }
    internal static class Rc10Replay
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            var dest=Directory.CreateDirectory(args[1]).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dest);
            var c=Saves.Read(args[0]);
            int t=NhlRules82.Team("SJS");
            if(c.BargainingSeed!=284113 || c.Club!=30 || c.Dynamic7)throw new Exception("V2");
            int bad=0,played=0,pairs=0;
            while(c.Date<new DateTime(2026,10,29))
            {
                if(c.Day==58 || c.Day==71 || c.Day==72)Saves.Write(c,Path.Combine(dest,"v2-"+c.Day+".xml"));
                var date=c.Date.AddDays(1);
                var before=c.Day;
                c.Advance();
                var g=c.Games.LastOrDefault(x=>x.Day==c.Day && (x.Home==t||x.Visitors==t));
                if(g==null && before!=58)continue;
                var v=c.ReplayCap10(t);
                Console.WriteLine("{0:MM-dd} {1} {2}/{3} cap {4}/{5} {6}",date,g==null?"file":g.Forfeit?"FORFEIT":"game",v.Active,v.Goalies,v.Used,v.Limit(2026),
                    string.Join(", ",c.Players.Concat(c.Reserve82).Where(p=>p.Team==t&&p.Position=="Вратарь").Select(p=>(c.Reserve82.Contains(p)?"R":"A")+p.Id+" "+p.Overall+" out="+Math.Max(0,p.ReturnDay-c.Day)+" wage="+p.Wage)));
                if(g!=null && date.Day>=12 && date.Month==10){
                    played++;if(g.Forfeit)bad++;
                    if(c.Players.Count(p=>p.Team==t && !p.Retired && p.Position=="Вратарь" && p.ReturnDay<=c.Day)>=2)pairs++;
                }
            }
            Console.WriteLine("SJS Oct12-29 played={0} forfeits={1} healthy pairs={2}",played,bad,pairs);
            return played==10 && bad==int.Parse(args[2]) && (bad!=0 || pairs==10)?0:1;
        }
    }
}
