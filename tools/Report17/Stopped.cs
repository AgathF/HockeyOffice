using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;
using static Acceptance17.Read17;
namespace Acceptance17
{
    static class Stopped
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidDataException(what);}
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var path=Path.GetFullPath(args[0]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(path,"home"));
            var c=Saves.Read(Path.Combine(path,"slot.xml"));
            int from=int.Parse(args[1]),until=int.Parse(args[2]);
            Check(c.Day==from && c.BargainingSeed==int.Parse(args[3]) && c.Club==int.Parse(args[4]) && c.Room==null,"input");
            using(var log=new StreamWriter(Path.Combine(path,"result.csv"),false,new UTF8Encoding(false)){AutoFlush=true}){
                void Row(params object[] o)=>log.WriteLine(string.Join(";",o));
                void League(string phase)
                {
                    var y=c.Leagues.Seasons.Single(x=>x.Year==c.SeasonYear);
                    Row("field",phase,c.Day,y.Year,y.K.Length,y.V.Length,string.Join("|",y.Paused16));
                }
                League("before");
                for(int i=from+1;i<=until;i++){
                    try{
                        c.Advance();
                        Row("pass",i,c.Day);
                    }catch(Exception e){
                        var top=e.GetBaseException();
                        File.WriteAllText(Path.Combine(path,"local.txt"),e.ToString());
                        Row("stop",i,c.Day,top.GetType().Name,top.StackTrace.Contains("SnapshotFor62"),top.StackTrace.Contains("Choose62"));
                        League("after");
                        // The failed object is discarded. Diagnose only after the outcome has been recorded.
                        var y=c.Leagues.Seasons.Single(x=>x.Year==c.SeasonYear);
                        var active=Items(Get(c,"Playing16")).Cast<int>().ToArray();
                        var table=Items(Call(c,"Standings")).Select(x=>(int)Get(x,"Club")).ToArray();
                        Row("search",string.Join("|",active.Where(t=>c.Offices62.Any(a=>a.Team==t&&a.LastMarket==c.Day))));
                        foreach(int t in y.Paused16){
                            var roster=c.Players.Where(p=>p.Team==t).ToArray();
                            var offered=roster.Where(p=>(bool)Call(c,"ListedByAi62",p)).ToArray();
                            var flag=(bool)Call(c,"Lower7",t);
                            var ex="";
                            try{Call(c,"SnapshotFor62",t);}catch(Exception err){ex=err.GetBaseException().GetType().Name;}
                            Row("inactive",t,active.Contains(t),flag,table.Contains(t),roster.Length,offered.Length,ex);
                            foreach(var p in offered)Row("listed",t,p.Id,p.ListedUntil42,p.ReturnDay);
                        }
                        foreach(var p in c.Players.Where(p=>p.Team>=0&&!active.Contains(p.Team)&&(bool)Call(c,"ListedByAi62",p)))
                            Row("outside",p.Team,p.Id);
                        return;
                    }
                    if(c.Day!=i)return;
                }
            }
        }
    }
}
