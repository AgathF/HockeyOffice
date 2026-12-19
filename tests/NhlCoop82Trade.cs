using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class NhlCoopTradeChecks82
    {
        static void Check(bool ok,string text)
        {
            if(!ok)throw new InvalidOperationException("G8.2 trade: "+text);
            Console.WriteLine("OK coop "+text);
        }

        [STAThread] static void Main()=>Run();

        internal static void Run()
        {
            int club=NhlRules82.Team("ANA"),other=NhlRules82.Team("WSH"),third=NhlRules82.Team("VGK");
            var people=new[]{Registry7.Opening.First(),club,other,third}.Select((t,i)=>
                new Registration{Club=t,Name="GM"+i,Pin="TEST"+i}).ToArray();
            string path=Path.Combine(Path.GetTempPath(),"G82-trade-"+Guid.NewGuid().ToString("N")+".hcoop");
            var json=Wire.Json();
            try
            {
                using(var s=Session.Create(path,4,false,people,8283))
                {
                    var auth=people.Select((p,i)=>s.Enter(i,p.Pin)).ToArray();
                    Response Query82(int i,Query q)=>s.Handle(auth[i],IpQuery.Parse(json,json.Serialize(q)));
                    Overview View(int i)=>Query82(i,new Query{Kind="sync"}).View;
                    Response Send(int i,Order order)=>Query82(i,DeskCommands231.Request(order));
                    var c=s.Model;
                    var pair=(from a in c.Players where a.Team==club
                              from b in c.Players where b.Team==other && b.Position==a.Position
                              where c.CanSwap82(a,b)==null select new{a,b}).First();
                    var own=View(1);var theirs=View(2);
                    var a0=own.Cap82.Rows.Single(x=>x.Active && x.Id==pair.a.Id);
                    var b0=theirs.Cap82.Rows.Single(x=>x.Active && x.Id==pair.b.Id);
                    Check(own.Sport.Reserve.All(x=>x.Person.Team==club) &&
                        !own.Sport.Reserve.Any(x=>theirs.Sport.Reserve.Any(y=>y.Person.Id==x.Person.Id)) &&
                        !own.Trades82.Choices.Any(x=>x.Team!=club && x.Caption.Contains("млн $")),
                        "host projects private reserves and contract data per club");
                    Check(Query82(1,new Query{Kind="club23",Target="wages/0",Year=2026,Club=club}).Club23.Rows.Count==own.Cap82.Rows.Length,
                        "shared payroll panel mirrors ledger");
                    var offer=Order.Make(own,"swap82",pair.a.Id).NhlSwap82(pair.b.Id,"offer");
                    var sent=Send(1,offer);
                    if(!sent.Result.Ok)throw new Exception(sent.Result.Text);
                    Check(pair.a.Team==club && pair.b.Team==other && View(2).Trades82.Pending.Length==1 &&
                        !View(3).Trades82.Pending.Any(),"private offer without prior movement");
                    var stale=Order.Make(theirs,"swap82",pair.b.Id).NhlSwap82(pair.a.Id,"accept");
                    Check(!Send(2,stale).Result.Ok,"stale reply rejected");
                    var accept=Order.Make(View(2),"swap82",pair.b.Id).NhlSwap82(pair.a.Id,"accept");
                    var done=Send(2,accept);
                    if(!done.Result.Ok)throw new Exception(done.Result.Text);
                    Check(done.View.Cap82.Rows.Single(x=>x.Active && x.Id==pair.a.Id).Aav==a0.Aav &&
                        View(1).Cap82.Rows.Single(x=>x.Active && x.Id==pair.b.Id).Aav==b0.Aav &&
                        pair.a.Team==other && pair.b.Team==club && !c.NhlOffers82.Any() &&
                        Send(2,accept).Result.Repeat && c.Room.Transfers.Count==2 && c.Club==people[0].Club,
                        "two authenticated desks, original AAV, two transfers, one exchange");
                    c.Day=(new DateTime(2026,9,28)-Fixture.Start).Days;
                    var host=View(0);
                    var skip=Send(0,Order.Make(host,"skip").With(1,true));
                    Check(!skip.Result.Ok && c.Day==host.League.Day && !skip.Result.Text.Contains("$"),
                        "registration blocks forced skip, financial details remain private");
                    var vegas=View(3);
                    var medical=vegas.Cap82.Rows.Single(x=>x.Eligible);
                    var claim=Send(3,Order.Make(vegas,"cap82",medical.Id).With(arg:"ltir"));
                    Check(claim.Result.Ok && Send(3,Order.Make(claim.View,"cap82").With(arg:"register")).Result.Ok &&
                        c.CheckRegistration82(third)==null,"private relief claim and registration");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(path+".bak");
            }
        }
    }
}
