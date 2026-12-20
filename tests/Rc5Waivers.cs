using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Rc5Waivers
    {
        static void Check(bool success,string detail)
        {
            if(!success)throw new InvalidOperationException(detail);
            Console.WriteLine("OK "+detail);
        }

        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                string home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                if(string.IsNullOrEmpty(home) || !Directory.Exists(home))throw new Exception("Set isolated HOCKEY_HOME");
                int ana=NhlRules82.Team("ANA"),van=NhlRules82.Team("VAN"),chi=NhlRules82.Team("CHI");
                string path=Path.Combine(home,"Waivers-"+Guid.NewGuid().ToString("N")+".hcoop");
                string id="nhl:8481754";
                var people=CoopChecks.People(4);
                people[0].Club=ana;people[1].Club=chi;people[2].Club=van;people[3].Club=Registry7.VSlot(96);
                Order last;
                long from,first,second,original;
                using(var s=Session.Create(path,4,false,people,4204))
                {
                    var auth=people.Select((r,i)=>s.Enter(i,r.Pin)).ToArray();
                    var c=s.Model;
                    Overview View(int i)=>CoopChecks.See(s,auth[i]);
                    Order Request(int i,string who,string action)=>Order.Make(View(i),"cap82",who).With(arg:action);
                    var p=c.FindPro(id);
                    Check(!s.Lan && c.ReserveIssue36(p,false)?.Contains("17.09")==true,"1 August closed for a non-exempt player");
                    c.Day=(new DateTime(2026,9,17)-Fixture.Start).Days;
                    foreach(int i in new[]{1,2})
                    {
                        Player spare=null;
                        c.AsManager(people[i].Club,()=>spare=c.Players.First(x=>x.Team==c.Club &&
                            c.ReserveIssue36(x,false)==null && c.Exempt87(x,out _)));
                        var submit=Request(i,spare.Id,"send");
                        CoopChecks.Send(s,auth[i],submit);
                        Check(CoopChecks.Send(s,auth[i],submit).Repeat && c.Reserve82.Contains(spare) && spare.WaiverUntil==0,
                            "exempt "+spare.Name+" in reserve without waivers");
                    }
                    var placement=Request(0,id,"send");
                    CoopChecks.Send(s,auth[0],placement);
                    CoopChecks.Send(s,auth[0],Request(0,id,"send"),false);
                    CoopChecks.Send(s,auth[1],Request(1,id,"send"),false);
                    Check(p.Team==ana && c.Players.Contains(p) && p.WaiverUntil==c.Day+1 &&
                        c.CanSwap82(p,c.Players.First(x=>x.Team==van))!=null,"24h open, no transfer or trade");
                    Check(View(3).Sport.Waivers87.All(x=>x.Id!=id),"no NHL waiver in VHL");
                    original=View(0).Cap82.Rows.Single(x=>x.Id==id).Aav;
                    from=c.Money(ana);first=c.Money(chi);second=c.Money(van);
                    CoopChecks.Send(s,auth[1],Request(1,id,"claim87"));
                    Check(View(1).Cap82.Wire87.Single(x=>x.Id==id).Arg=="unclaim87" &&
                        View(2).Cap82.Wire87.Single(x=>x.Id==id).Arg=="claim87","claim is private");
                    CoopChecks.Send(s,auth[1],Request(1,id,"unclaim87"));
                    CoopChecks.Send(s,auth[1],Request(1,id,"claim87"));
                    last=Request(2,id,"claim87");
                    CoopChecks.Send(s,auth[2],last);
                    Check(CoopChecks.Send(s,auth[2],last).Repeat && p.Claims.SequenceEqual(new[]{chi,van}) &&
                        p.WaiverRanks.First()==van,"two bids, VAN before CHI despite later submission");
                }
                using(var s=Session.Load(path))
                {
                    var c=s.Model;
                    var auth=s.Enter(2,people[2].Pin);
                    var p=c.FindPro(id);
                    Check(CoopChecks.Send(s,auth,last).Repeat && p.Claims.Count==2,"repeat after reload");
                    c.Day++;
                    c.ResolveWaivers87();c.ResolveWaivers87();
                    long delta=c.Money(ana)-from;
                    Check(p.Team==van && c.Club==ana && c.Money(chi)==first && delta>0 && c.Money(van)==second-delta &&
                        c.CapView82(van).Rows.Single(x=>x.Id==id && x.Active).Aav==original &&
                        c.Transactions41.Count(d=>d.Player==id && d.Kind=="отказы")==1 && c.Room.Transfers.Count==1 &&
                        c.People84().Count(x=>x.Id==id)==1 && !p.Claims.Any() && p.WaiverUntil==0,
                        "ANA → VAN "+p.Name+", fee "+delta/10+" USD AAV "+original+", one transfer");
                    Check(c.CanSwap82(p,c.Players.First(x=>x.Team==chi))?.Contains("отказов")==true,"claimed contract cannot be immediately flipped");
                }

                var game=Career.NewOffice31(ana,4204,true);
                game.Day=47;
                var veteran=game.FindPro("nhl:8473986");
                var start=Order.Local(game,"cap82",veteran.Id).With(arg:"send");
                Check(Decision231.Local(game,start).Ok && Decision231.Local(game,start).Repeat && veteran.WaiverUntil==48,"one local placement");
                var picked=game.FindPro("nhl:8481563");
                Check(game.LocalCap82("send",picked.Id)==null && picked.WaiverUntil==48,"another contract available to AI");
                game.Day++;
                game.ResolveWaivers87();game.ResolveWaivers87();
                Check(game.Reserve82.Contains(veteran) && veteran.Team==ana && game.Inbox.Any(x=>x.PlayerId==veteran.Id &&
                    x.Body.Contains("заявок нет")) && game.Transactions41.Count(x=>x.Player==veteran.Id && x.Kind=="Перевод в резерв")==1,
                    veteran.Name+" cleared, reserve and result once");
                Check(picked.Team==NhlRules82.Team("DAL") && game.WaiversWon==1,"AI Dallas claims "+picked.Name);
                Check(game.LocalCap82("recall",veteran.Id)==null && game.Exempt87(veteran,out _),"recall keeps clearance");
                veteran.ActiveDays87=29;
                game.Day++;
                game.ResolveWaivers87();game.ResolveWaivers87();
                Check(veteran.ActiveDays87==30 && !game.Exempt87(veteran,out _),"30 cumulative days, idempotent morning");

                var lower=Career.NewOffice31(Registry7.VSlot(96),4204,true);
                var loan=lower.Farm.First(x=>lower.Loan24(x,lower.Club));
                Check(!Decision231.Local(lower,Order.Local(lower,"vhlwaiver87",loan.Id)).Ok,"VHL may not waive the parent's player");
                var own=lower.Players.Where(x=>lower.VhlIssue87(x,lower.Club)==null).OrderBy(x=>x.AgeIn(2026)).First();
                var put=Order.Local(lower,"vhlwaiver87",own.Id);
                Check(Decision231.Local(lower,put).Ok && own.WaiverUntil==2 && !lower.Eligible73(lower.Club).Contains(own),
                    "VHL one-way contract out of lineup for 48 hours");
                int taker=lower.Vhl7().First(t=>lower.ClaimIssue87(own,t)==null);
                Check(lower.SetClaim87(own.Id,taker,true)==null,"VHL claim by "+Hockey.Clubs[taker]);
                lower.Day=2;
                lower.ResolveWaivers87();
                var route=lower.Transactions41.Single(x=>x.Player==own.Id && x.Kind=="отказы").Public5;
                Check(own.WaiverUntil==0 && !own.Claims.Any() && own.Team!=lower.Club && lower.Vhl7().Contains(own.Team) &&
                    route.FromLeague==History5.V && route.FromClub==96 && route.ToClub==Registry7.VId(own.Team),"VHL resolution and history");
                var khl=Career.NewOffice31(0,4204,true);
                var down=khl.Players.Where(x=>x.Team==khl.Club && !x.CanGoDirect).First(x=>
                    khl.WaiverChoices87(x,khl.Club).Where(o=>o.Kind=="down").Any(o=>
                        Decision231.Local(khl,Order.Local(khl,o.Kind,x.Id).With(o.Option)).Ok));
                Check(down.WaiverUntil==2 && khl.Farm.Contains(down) && !khl.MayClaim(down,van) &&
                    !khl.MayClaim(down,Registry7.VSlot(96)),"KHL farm route, no cross-league claim");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
