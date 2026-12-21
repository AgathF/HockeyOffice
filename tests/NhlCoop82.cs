using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    // One prepared hot-seat session, no socket or transport startup.
    internal static class NhlCoopChecks82
    {
        static void Check(bool ok,string text)
        {
            if(!ok)throw new InvalidOperationException("G8.2 coop: "+text);
            Console.WriteLine("OK coop "+text);
        }

        internal static void Run()
        {
            var slots=new[]{Nhl82.Teams.First(),Registry7.Opening.First(),Registry7.Lower.First(),Nhl82.Teams.Last()};
            var people=slots.Select((t,i)=>new Registration{Club=t,Name="GM"+i,Pin="TEST"+i}).ToArray();
            string path=Path.Combine(Path.GetTempPath(),"G82-"+Guid.NewGuid().ToString("N")+".hcoop");
            var json=Wire.Json();
            try
            {
                Order ready=null;
                using(var s=Session.Create(path,4,false,people,8268))
                {
                    var auth=people.Select((p,i)=>s.Enter(i,p.Pin)).ToArray();
                    Response Query82(int i,Query q)=>s.Handle(auth[i],IpQuery.Parse(json,json.Serialize(q)));
                    Overview View(int i)=>Query82(i,new Query{Kind="sync"}).View;
                    Response Send(int i,Order order)=>Query82(i,DeskCommands231.Request(order));
                    var c=s.Model;
                    Check(c.HasNhl82 && c.Offices7.Count()==84 && !s.Lan && Directory24.Names.Count()==84 &&
                        Enumerable.Range(0,84).Select(Directory24.At).Distinct().Count()==84,"84 unique offices");
                    var host=View(0);var russian=View(1);var guest=View(3);
                    Check(host.Cap82!=null && guest.Cap82!=null && guest.Trades82!=null &&
                        russian.Cap82==null && russian.Trades82==null && View(2).Leagues24.League=="ВХЛ" &&
                        host.Leagues24.League=="НХЛ" && guest.Club==slots[3] && host.Club==slots[0],"four seats across three leagues");
                    var packed=json.Serialize(guest);
                    int bytes=Encoding.UTF8.GetByteCount(packed);
                    var roundtrip=json.Deserialize<Overview>(packed);
                    Check(bytes<Wire.Limit && roundtrip.Cap82!=null && roundtrip.League.North82.Length==32 &&
                        roundtrip.League.Table.Length==22 && roundtrip.League.Lower24.Length==30 &&
                        !packed.Contains("rating_id") && !packed.Contains("release_clearance") &&
                        !packed.Contains("Ceiling") && !packed.Contains("Profile31"),"filtered guest JSON, "+bytes+" bytes");
                    var one=guest.League.Players.First(x=>x.Team==guest.Club && x.Rating>0);
                    var hidden=russian.League.Players.Single(x=>x.Id==one.Id);
                    var band=SkillGuideV2.Band(hidden.RatingText36);
                    Check(hidden.Wage==0 && band!=null && band[0]<band[1] && hidden.Rating==(band[0]+band[1])/2 &&
                        Projection.Public(c).Players.All(x=>x.Rating==0) &&
                        !Query82(1,new Query{Kind="club23",Target="budget/0",Year=2026,Club=guest.Club}).Result.Ok,
                        "private payroll and rating");
                    Check(Query82(3,new Query{Kind="club23",Target="budget/0",Year=2026,Club=guest.Club}).Result.Ok &&
                        Query82(3,new Query{Kind="club23",Target="staff/0",Year=2026,Club=guest.Club}).Result.Ok,
                        "private NHL budget and coaches");
                    var forged=Order.Make(guest,"cap82").With(arg:"auto");
                    Check(!Send(1,forged).Result.Ok,"manager cannot alter another seat");
                    var wrong=Order.Make(guest,"cap82",host.League.Players.First(x=>x.Team==host.Club).Id).With(arg:"send");
                    Check(!Send(3,wrong).Result.Ok,"manager cannot demote another team's player");
                    var purchase=Order.Make(russian,"offer",one.Id).Terms(guest.Club,10,1,1,1).Confirmed();
                    Check(!Rules23.Allowed(purchase,true,"act"),"cash purchase blocked");
                    var selection=Order.Make(View(3),"load").With(1);
                    var response=Send(3,selection);
                    Check(response.Result.Ok && c.PracticePlan[guest.Club]==1 && c.Club==host.Club,"authenticated training, host restored");
                    ready=Order.Make(View(3),"ready");
                    Check(Send(3,ready).Result.Ok && c.Day==0 && !Send(3,Order.Make(View(3),"cap82").With(arg:"auto")).Result.Ok,
                        "ready locks registration");
                    foreach(int i in new[]{0,1,2})Check(Send(i,Order.Make(View(i),"ready")).Result.Ok,"ready "+i);
                    Check(c.Day==1 && c.Room.Members.All(m=>!m.Ready),"one shared day");
                }
                using(var loaded=Session.Load(path))
                {
                    var a=loaded.Enter(3,people[3].Pin);
                    var r=loaded.Handle(a,DeskCommands231.Request(ready));
                    Check(r.Result.Repeat && r.View.Club==slots[3] && r.View.Cap82!=null && loaded.Model.Day==1,
                        "restore private desk and idempotent command");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(path+".bak");
            }
        }
        [STAThread] static void Main()=>Run();
    }
}
