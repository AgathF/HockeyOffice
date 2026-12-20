using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using static CoopChecks;

namespace HockeyOffice
{
    internal static partial class SportChecks23
    {
        static void Parity231(string path)
        {
            // No socket. Migrate only the return credential inside a locally stored key.
            var roomId=Wire.NewId();
            var ticket=new IpTicket(roomId,1,new string('X',43),Wire.Token(),true);
            foreach(string prefix in new[]{"HO21.1.4.5.4","HO21.1.5.6.4","HO21.1.6.7.4","HO21.1.6.8.5"})
            {
                string old=ticket.Encode().Replace(IpTicket.Hello,prefix);
                Check(IpTicket.Parse(old,true).Encode()==ticket.Encode(),"legacy return key");
                bool blocked=false;
                try { IpTicket.Parse(old.Replace("|R|","|I|")); }
                catch(IpErrors ex){blocked=ex.Code=="version";}
                Check(blocked,"old invitation rejected");
            }
            Order replay=null;
            string id=null,other=null,contract=null;
            string soloPath=path+".xml";
            using(var room=Session.Create(path,2,false,People(2),42191))
            {
                var a=room.Enter(0,"6100");var b=room.Enter(1,"6101");
                var live=room.Model;
                // Same saved world, same manager and same seed. Only remove room
                // bookkeeping in the detached copy. Also test real solo creation below.
                var local=Saves.Read(path);
                local.Room=null;
                local.ClubDesks23.Clear();
                var view=See(room,a);
                id=view.Sport.Forwards.First();
                var player=live.FindPro(id);
                var twin=local.FindPro(id);
                contract=player.Role;
                other=live.Players.First(x=>x.Team==3 && !x.Retired && !x.InSystem && !x.Relief && !x.Known).Id;
                Check(twin.Role==contract && twin.Jersey==player.Jersey && local.Day==live.Day,"identical input");
                Order Both(string kind,string target,Action<Order> setup=null)
                {
                    var direct=Order.Local(local,kind,target);
                    var network=Order.Make(view,kind,target);
                    setup?.Invoke(direct);setup?.Invoke(network);
                    var response=room.Handle(a,WireRound(DeskCommands231.Request(network)));
                    var result=Decision231.Local(local,direct);
                    Check(result.Ok && response.Result.Ok && result.Text==response.Result.Text,
                        kind+" local="+result.Text+" host="+response.Result.Text);
                    Check(Decision231.Local(local,direct).Repeat,"local double submit "+kind);
                    view=response.View;
                    return network;
                }
                var free=live.Players.First(x=>x.Team<0 && !x.Retired && !x.Relief && !x.InSystem);
                var due=live.BidDeadline231(free,0);
                var rival=new AgentOffer{PlayerId=free.Id,Club=1,Due=live.Day+1};
                live.AgentOffers.Insert(0,rival);
                Check(live.BidDeadline231(free,0)==due && live.BidDeadline231(free,1)==rival.Due,"private bid deadlines");
                live.AgentOffers.Remove(rival);
                var amount=Enumerable.Range(1,99).First(n=>!live.Players.Any(x=>x.Team==0 && x.Jersey==n));
                Both("number",id,o=>o.With(amount));
                Both("load",null,o=>o.With(1));
                Both("focus",id,o=>o.Focus344("passing"));Both("intensity",id,o=>o.With(2));
                Check(twin.Jersey==amount && twin.Jersey==player.Jersey && local.PracticePlan[0]==live.PracticePlan[0] &&
                    twin.Profile31.Focus==player.Profile31.Focus && twin.Intensity418==player.Intensity418,"training effects");
                var oldFocus=twin.Profile31.Focus;
                Check(!Decision231.SaveTraining(local,twin,Order.Local(local,"focus",id).Focus344("finishing"),
                    ()=>{throw new IOException("test");}).Ok && oldFocus==twin.Profile31.Focus,"failed save rolls back");
                var roles=Tactic42.For(player.Position);
                for(int phase=0;phase<3;phase++)Both("tactic",id,o=>o.With(phase,arg:roles[phase].Key));
                Check((view.League.Players.First(x=>x.Id==id).Actions & PlayerOptions231.ResetRoles)!=0 &&
                    (Projection.Actions231(local,twin) & PlayerOptions231.ResetRoles)!=0,"same action visible");
                var guest=See(room,b);
                Check((guest.League.Players.First(x=>x.Id==id).Actions & PlayerOptions231.ResetRoles)==0,"private assignment");
                Send(room,b,Order.Make(guest,"coachRoles",id),false);
                Check(!Decision231.Local(live,Order.Local(live,"coachRoles",id)).Ok,"local bypass denied");
                replay=Both("coachRoles",id);
                Check(Enumerable.Range(0,3).All(i=>player.Order42(i)==null && twin.Order42(i)==null) &&
                    twin.Role==contract && player.Role==contract,"coach regained all three contexts, promise unchanged");
                Both("tactic",id,o=>o.With(0,arg:roles[0].Key));
                Check(Send(room,a,replay).Repeat && player.Order42(0)==roles[0].Key,"retry cannot erase later assignment");
                Both("watch",other,o=>o.Confirm=true);
                Check(live.Watchlist.SequenceEqual(local.Watchlist) && !See(room,b).Sport.Watched.Contains(other),"watch privacy");
                var groups=live.Pick418(live.ClubSelection().Skaters.ToArray(),live.Style,null);
                groups[0].Pins=5;
                Both("units",null,o=>o.Brigades(groups));
                Check(local.Special418.Groups[0].Pins==5 && live.Special418.Groups[0].Pins==5 && view.Sport.Pins.StartsWith("10100"),"retained pins");
                var remote=Order.Make(view,"renew",id).Terms(0,40,2,1);
                var draft=Order.Local(local,"renew",id).Terms(0,40,2,1);
                var estimate=Decision231.Estimate(local,draft);
                var quote=room.Handle(a,WireRound(DeskCommands231.Request(remote,true)));
                Check(estimate.Result.Ok && quote.Result.Ok && estimate.Card.Request==quote.Card.Request &&
                    player.NextWage41==0 && twin.NextWage41==0 && See(room,a).Next==view.Next,"same non-binding preview");
                Check(!Decision231.Local(local,draft).Ok,"draft cannot apply");
                var foreign=Order.Local(local,"number",id).With(42);foreign.Club=1;
                Check(!Decision231.Local(local,foreign).Ok,"spoofed club");
                var forged=Order.Make(view,"leagueTrade").Confirmed();
                Denied(DeskCommands231.Request(forged));
                var ownCard=room.Handle(a,new Query{Kind="card",Target=id}).Card;
                var localCard=Projection.PlayerCard231(local,twin);
                var otherCard=room.Handle(b,new Query{Kind="card",Target=id});
                Check(ownCard.Notes231.Styles.SequenceEqual(localCard.Notes231.Styles) &&
                    ownCard.Notes231.Body==localCard.Notes231.Body && ownCard.Notes231.Body!=null &&
                    ownCard.Notes231.Observation!=null && otherCard.Card.Notes231.Body==null &&
                    otherCard.Card.Notes231.Season==null && otherCard.Card.Notes231.Observation==null,"profile visibility by manager");
                var json=Wire.Json().Serialize(otherCard);
                Check(!json.Contains("\"Ceiling\"") && !json.Contains("\"Credential\"") &&
                    !json.Contains("\"Instructions42\"") && !json.Contains("\"BargainingSeed\""),"no private state");
                Saves.Write(local,soloPath);
                Console.WriteLine("PASS identical results and effects, tactical reset, pins, preview, scope, privacy, no double submit");
            }
            using(var reopened=Session.Load(path))
            {
                var a=reopened.Enter(0,"6100");
                var solo=Saves.Read(soloPath);
                var one=solo.FindPro(id);var two=reopened.Model.FindPro(id);
                Check(Send(reopened,a,replay).Repeat && one.Order42(0)!=null && one.Order42(0)==two.Order42(0) &&
                    one.Role==contract && two.Role==contract && one.Profile31.Focus==two.Profile31.Focus &&
                    solo.Special418.Groups[0].Pins==5 && reopened.Model.Special418.Groups[0].Pins==5 &&
                    solo.Watchlist.Contains(other) && See(reopened,a).Sport.Watched.Contains(other),"persisted local and room");
                Console.WriteLine("PASS solo + room roundtrip, receipt still protects later instruction");
            }
        }

        static void Vhl231(string folder)
        {
            int club=Registry7.Slot(105);
            var c=Career.NewOffice31(club,42191,true);
            var p=c.Players.First(x=>x.Team==club && !x.InSystem && !x.Relief && !x.Retired);
            Check(c.World73 && c.Lower7(club) && Decision231.Local(c,Order.Local(c,"intensity",p.Id).With(2)).Ok,"VHL command");
            string file=Path.Combine(folder,"vhl.xml");
            Saves.Write(c,file);
            var loaded=Saves.Read(file);
            Check(loaded.Club==club && loaded.Lower7(club) && loaded.FindPro(p.Id).Intensity418==2 &&
                Rules23.Valid(new Query{Kind="join",Name="VHL",Club=Registry7.Keys[club]}) &&
                !Rules23.Valid(new Query{Kind="join",Name="VHL",Club=club}),"VHL restored, external key required");
            Console.WriteLine("PASS solo VHL creation, training and reload, join uses key instead of slot");
        }

        static void SoloUi231(string folder)
        {
            Func<int,string> path=t=>Path.Combine(folder,"club-"+t+".xml");
            var old=Assembly.LoadFile(Path.GetFullPath(Environment.GetEnvironmentVariable("HOCKEY_TEST_RC2_EXE")));
            const BindingFlags all=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
            var career=old.GetType("HockeyOffice.Career",true);
            var legacy=career.GetMethod("NewOffice31",all).Invoke(null,new object[]{0,42191,true,false});
            old.GetType("HockeyOffice.Saves",true).GetMethods(all).Single(m=>m.Name=="Write" &&
                m.GetParameters().Length==2).Invoke(null,new object[]{legacy,path(0)});
            using(var office=new Office(path){Opacity=0,ShowInTaskbar=false})
            {
                office.Show(); Application.DoEvents();
                const BindingFlags access=BindingFlags.NonPublic|BindingFlags.Instance;
                var c=(Career)typeof(Office).GetField("game",access).GetValue(office);
                var player=c.Players.First(p=>p.Team==0 && !p.InSystem && !p.Retired && !p.Relief && p.Position=="Нападающий");
                var rival=c.Players.First(p=>p.Team==1 && !p.InSystem && !p.Retired && !p.Relief);
                void Open(string method,params object[] args)
                {
                    typeof(Office).GetMethod(method,access).Invoke(office,args);
                    Application.DoEvents();
                    Check(office.Desks.Any(w=>w.Visible && w.Width>250 && w.Height>100),method+" open");
                    foreach(var window in office.Desks.ToArray())window.Close();
                    Application.DoEvents();
                }
                Open("OpenProfile",player,null);
                Open("OpenProfile",rival,null);
                Open("OpenAttributes",player);
                Open("OpenCombination",false);
                Open("ViewBrigades");
                Open("TalkWindow42",player,Feedback42.Praise);
                Open("OpenRole42",player);
                Open("OpenRenewal41",player);
                Open("OpenScoutPickerV2",rival);
                var order=Order.Local(c,"intensity",player.Id).With(2);
                typeof(Office).GetMethod("Decide231",access).Invoke(office,new object[]{order,null});
                Check(Saves.Read(path(0)).FindPro(player.Id).Intensity418==2,"decision persisted from office");
                office.Close();
            }
            Console.WriteLine("PASS previous solo save, 9 WinForms openings, command refresh + reload");
        }
    }
}
