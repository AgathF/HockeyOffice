using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;
using static Acceptance17.Read17;
namespace Acceptance17
{
    // One copy per sealed interval, one transition per day even if two games require review.
    // Read the morning without calling CheckSide15, FillReserve15 or Backup15.
    static class GateCopy
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidDataException(what);}
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Path.GetFullPath(args[0]);
            int from=int.Parse(args[1]),to=int.Parse(args[2]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"home"));
            var c=Saves.Read(Path.Combine(root,"slot.xml"));
            Check(c.Club==int.Parse(args[4])&&c.BargainingSeed==int.Parse(args[3])&&c.Room==null&&c.Day==from,"Career");
            var list=args.Length==7?new[]{new[]{to,int.Parse(args[5]),int.Parse(args[6])}}:
                File.ReadAllLines(Path.Combine(root,"fixtures.csv")).Select(s=>s.Split(';').Select(int.Parse).ToArray()).ToArray();
            Check(list.Length>0 && list.All(x=>x.Length==3 && x[0]>from && x[0]<=to && x[1]!=x[2]) &&
                list.Max(x=>x[0])==to && to-from<=30,"dates");
            using(var log=new StreamWriter(Path.Combine(root,"result.csv"),false,new UTF8Encoding(false))){
                void Row(params object[] o)=>log.WriteLine(string.Join(";",o));
                int slot(int id)=>(int)Call(GameType("Registry7"),"VSlot",id);
                foreach(var date in list.GroupBy(g=>g[0]).OrderBy(g=>g.Key)){
                    int d=date.Key;
                    while(c.Day<d-1){
                        int previous=c.Day;c.Advance();
                        Check(previous+1==c.Day&&!c.PendingFixtures,"day");
                    }
                    Call(c,"AdvanceToward",d);
                    Check(c.PendingFixtures&&c.Day==d,"morning");
                    var before=date.SelectMany(x=>x.Skip(1)).Distinct().ToDictionary(t=>t,t=>{
                        var players=(Player[])Call(c,"DomesticPool15",t);
                        return new{Keepers=players.Count(p=>p.Position=="Вратарь"),
                            Issue=(string)Call(typeof(Career),"Shortage15",(object)players)};
                    });
                    var signed=c.Players.ToDictionary(p=>p.Id,p=>p.Team);
                    int cursor=c.Transactions41.Count;
                    c.Advance();
                    Check(!c.PendingFixtures&&c.Day==d,"after");
                    foreach(var game in date){
                        int club=game[1],other=game[2];
                        var card=c.VhlGames.Single(m=>m.Day==d&&(slot(m.Home)==club&&slot(m.Away)==other ||
                            slot(m.Away)==club&&slot(m.Home)==other));
                        Row("game",d,slot(card.Home),slot(card.Away),card.A,card.B,card.Forfeit24);
                        foreach(int side in new[]{0,1}){
                            int t=slot(side==0?card.Home:card.Away);
                            var morning=before[t];
                            var sheet=Items(Call(GameType("Sheets24"),"Unpack",card.Sheet24)).Where(x=>(int)Get(x,"Side")==side).ToArray();
                            var raised=c.Transactions41.Skip(cursor).Where(x=>x.Buyer==t&&x.Seller==t).Select(x=>x.Player).Distinct().ToArray();
                            var reserve=c.Players.Where(x=>raised.Contains(x.Id)&&x.Team==t&&!signed.ContainsKey(x.Id)).ToArray();
                            var dressed=sheet.Where(x=>(bool)Get(x,"Goalie")&&(int)Get(x,"Ice")>0).ToArray();
                            var unseen=reserve.Where(x=>x.Position=="Вратарь"&&x.ReturnDay<=d&&x.WaiverUntil==0&&
                                !sheet.Any(p=>(string)Get(p,"Id")==x.Id)).ToArray();
                            Row("side",t,morning.Keepers,morning.Issue,raised.Length,reserve.Length,unseen.Length,sheet.Length,dressed.Length,
                                sheet.Sum(p=>(int)Get(p,"Goals")),sheet.Sum(p=>(int)Get(p,"Against")),
                                string.Join("|",reserve.Select(x=>x.Position)));
                        }
                    }
                }
            }
        }
    }
}
