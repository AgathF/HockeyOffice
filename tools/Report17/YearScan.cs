using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using HockeyOffice;
using static Acceptance17.Read17;
namespace Acceptance17
{
    // Independent second read from 31 July, never the active controller's profile.
    static class YearScan
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidDataException(what);}
        static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Path.GetFullPath(args[0]);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"home"));
            var c=Saves.Read(Path.Combine(root,"slot.xml"));
            int year=c.SeasonYear,d=c.Day;
            Check(c.Club==int.Parse(args[1])&&c.BargainingSeed==int.Parse(args[2])&&c.Room==null&&
                c.Date==new DateTime(year+1,7,31)&&d==int.Parse(args[3]),"31 July");
            Call(c,"Validate65");Call(c,"ValidatePlans17");
            int start=(new DateTime(year,8,1)-new DateTime(2026,8,1)).Days;
            using(var log=new StreamWriter(Path.Combine(root,"private.csv"),false,new UTF8Encoding(false))){
                void Row(params object[] o)=>log.WriteLine(string.Join(";",o));
                var ice=new Dictionary<string,List<Tuple<int,int>>>();
                var matchDays=Enumerable.Range(0,84).Select(t=>new List<int>()).ToArray();
                string key(int t,string player)=>t+"|"+player;
                void Record(int t,string player,int day,int seconds)
                {
                    if(seconds<=0)return;
                    string k=key(t,player);
                    if(!ice.ContainsKey(k))ice[k]=new List<Tuple<int,int>>();
                    ice[k].Add(Tuple.Create(day,seconds));
                }
                int matches=0;
                foreach(var m in c.Games.Where(x=>x.Day>=start && x.Stage>0 && x.Day<=d)){
                    matches++;
                    if(m.Forfeit)continue;
                    matchDays[m.Home].Add(m.Day);matchDays[m.Visitors].Add(m.Day);
                    var sk=(bool)Get(m,"SummaryOnly")?(List<MatchPlayer>)Call(m,"SummaryRoster"):m.Squad;
                    foreach(var p in sk)Record(p.Side==0?m.Home:m.Visitors,p.Id,m.Day,p.IceSeconds);
                }
                foreach(var m in c.VhlGames.Where(x=>x.Year==year)){
                    matches++;
                    if(m.Forfeit24)continue;
                    int home=(int)Call(GameType("Registry7"),"VSlot",m.Home),away=(int)Call(GameType("Registry7"),"VSlot",m.Away);
                    matchDays[home].Add(m.Day);matchDays[away].Add(m.Day);
                    foreach(var p in Items(Call(GameType("Sheets24"),"Unpack",m.Sheet24)))
                        Record((int)Get(p,"Side")==0?home:away,(string)Get(p,"Id"),m.Day,(int)Get(p,"Ice"));
                }
                Row("count",year,matches);
                for(int t=0;t<84;t++){
                    var a=c.Accounts[t];var j=a.Journal.Where(e=>e.Day>=start&&e.Day<=d).ToArray();
                    var f=c.Finance65[t].Bills.Where(x=>x.Year==year).ToArray();
                    var s=f.Where(x=>x.Source=="operations"||x.Source=="staff"||x.Source=="farm" && x.Value<0).ToArray();
                    long fixedCost=-s.Sum(x=>x.Value);
                    Row("resources",year,t,fixedCost,-s.Sum(x=>x.Paid),j.Sum(x=>x.Insurance),j.Sum(x=>x.Lodging),
                        j.Sum(x=>x.Camp),j.Sum(x=>x.Travel),j.Sum(x=>x.StaffCost),j.Sum(x=>x.Investment),
                        j.Sum(x=>x.Tickets),j.Sum(x=>x.Passes),j.Sum(x=>x.Interest),j.Sum(x=>x.Due73),
                        j.Sum(x=>x.Bonus),j.Sum(x=>x.Parking+x.Food+x.Drinks+x.Merch),j.Sum(x=>x.Rent+x.Costs),
                        j.Sum(x=>x.Partners),j.Sum(x=>x.Operations),j.Sum(x=>x.Settlement));
                    var op=c.Offices62.Single(x=>x.Team==t);
                    if(op.Board17==null||op.Board17.Year!=year)continue;
                    var stop=op.History17.FirstOrDefault(x=>x.Year==year&&x.Trigger=="итог сезона");
                    int last=stop?.Day??d;
                    foreach(var h in op.Board17.Additions){
                        string k=key(t,h.Player);
                        var use=ice.ContainsKey(k)?ice[k].Where(x=>x.Item1>h.Day && x.Item1<=last).ToArray():new Tuple<int,int>[0];
                        Row("ice",year,t,h.Day,h.Deal,h.Purpose,matchDays[t].Count(x=>x>h.Day&&x<=last),
                            use.Length,use.Sum(x=>x.Item2/60),h.Available,h.Starts,h.Minutes,use.Length==0?-1:use.Min(x=>x.Item1)-h.Day);
                    }
                }
            }
        }
    }
}
