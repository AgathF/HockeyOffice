using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;
using static Acceptance17.Read17;
namespace Acceptance17
{
    // One ordinary slate on a copy. Do not call CheckSide15, FillReserve15 or Backup15.
    static class GateCopy
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidDataException(what);}
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Path.GetFullPath(args[0]);
            int from=int.Parse(args[1]),to=int.Parse(args[2]),club=int.Parse(args[5]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"home"));
            var c=Saves.Read(Path.Combine(root,"slot.xml"));
            Check(c.Club==int.Parse(args[4])&&c.BargainingSeed==int.Parse(args[3])&&c.Room==null&&c.Day==from,"Career");
            while(c.Day<to-1){
                int previous=c.Day;c.Advance();
                Check(previous+1==c.Day&&!c.PendingFixtures,"day");
            }
            Call(c,"AdvanceToward",to);
            Check(c.PendingFixtures&&c.Day==to,"morning");
            var before=new System.Collections.Generic.Dictionary<int,Player[]>();
            foreach(int t in new[]{club,int.Parse(args[6])})
                before[t]=(Player[])Call(c,"DomesticPool15",t);
            var signed=c.Players.ToDictionary(p=>p.Id,p=>p.Team);
            int cursor=c.Transactions41.Count;
            c.Advance();
            Check(!c.PendingFixtures&&c.Day==to,"after");
            int slot(int id)=>(int)Call(GameType("Registry7"),"VSlot",id);
            var card=c.VhlGames.Single(m=>m.Day==to&&(slot(m.Home)==club||slot(m.Away)==club));
            using(var log=new StreamWriter(Path.Combine(root,"result.csv"),false,new UTF8Encoding(false))){
                void Row(params object[] o)=>log.WriteLine(string.Join(";",o));
                Row("game",to,slot(card.Home),slot(card.Away),card.A,card.B,card.Forfeit24);
                foreach(int side in new[]{0,1}){
                    int t=slot(side==0?card.Home:card.Away);
                    var morning=before[t];
                    var sheet=Items(Call(GameType("Sheets24"),"Unpack",card.Sheet24)).Where(x=>(int)Get(x,"Side")==side).ToArray();
                    var raised=c.Transactions41.Skip(cursor).Where(x=>x.Buyer==t&&x.Seller==t).Select(x=>x.Player).Distinct().ToArray();
                    var reserve=c.Players.Where(x=>raised.Contains(x.Id)&&x.Team==t&&!signed.ContainsKey(x.Id)).ToArray();
                    var dressed=sheet.Where(x=>(bool)Get(x,"Goalie")&&(int)Get(x,"Ice")>0).ToArray();
                    var unseen=reserve.Where(x=>x.Position=="Вратарь"&&x.ReturnDay<=to&&x.WaiverUntil==0&&
                        !sheet.Any(p=>(string)Get(p,"Id")==x.Id)).ToArray();
                    Row("side",t,morning.Count(x=>x.Position=="Вратарь"),(string)Call(typeof(Career),"Shortage15",(object)morning),
                        raised.Length,reserve.Length,unseen.Length,sheet.Length,dressed.Length,
                        sheet.Sum(p=>(int)Get(p,"Goals")),sheet.Sum(p=>(int)Get(p,"Against")),
                        string.Join("|",reserve.Select(x=>x.Position)));
                }
            }
        }
    }
}
