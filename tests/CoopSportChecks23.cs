using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using static CoopChecks;

namespace HockeyOffice
{
    internal static partial class SportChecks23
    {
        static Query WireRound(Query q) => IpQuery.Parse(Wire.Json(),Wire.Json().Serialize(q));
        static void Denied(Query q)
        {
            try { WireRound(q); } catch(InvalidDataException) { return; }
            throw new Exception("Unexpected wire permission: "+q.Kind+"/"+q.Command?.Kind);
        }
        static void Commit(Session s,Authority a,Order o,bool valid=true)
        {
            var response=s.Handle(a,WireRound(new Query{Kind="act",Command=o}));
            Check(response.Result.Ok==valid,o.Kind+" expected "+valid+", got "+response.Result.Text);
        }
        // No socket, listener or VPN adapter. Exercise entry, dispatch and replacement of a live authority in memory.
        static void Entry(string path,bool direct)
        {
            using(var s=Session.Create(path,2,true,People(1),42191,direct))
            {
                IpTicket key=null;
                Authority guest;
                string status;
                if(direct)
                {
                    var ticket=s.Issue(1,new string('X',43));
                    key=new IpTicket(ticket.Room,1,ticket.Pin,Wire.Token(),true);
                    guest=s.Admit(ticket.Proof(key),out status);
                    var migrated=IpTicket.Parse(key.Encode().Replace(IpTicket.Hello,"HO21.1.3.3.3"),true);
                    Check(migrated.Secret==key.Secret && IpTicket.Parse(key.Encode().Replace(IpTicket.Hello,"HO21.1.4.4.4"),true).Secret==key.Secret,"protected return key preserved");
                }
                else guest=s.Identify(s.Model.Room.Invitations.Single());
                var joined=s.Handle(guest,WireRound(new Query{Kind="join",Name="Гость",Club=1}));
                var v=joined.View;
                Check(v?.Club==1,"registration");
                var player=s.Model.Players.First(p=>p.Id==v.Sport.Forwards[0]);
                player.Role=null; player.Usage42=null;
                var order=Order.Make(v,"role",player.Id);
                order.Seller=1;order.Years=2;order.Amount=15;
                var preview=s.Handle(guest,WireRound(new Query{Kind="card",Target=player.Id,Command=order}));
                Check(preview.Result.Ok && preview.Card.Request.Contains("согласен") && player.Role==null,"role draft is read-only");
                order.Confirm=true;
                var action=WireRound(new Query{Kind="act",Command=order});
                s.Handle(guest,action); // lose the acknowledgement
                var next=direct?s.Admit(key.Proof(null),out status):s.Identify(s.Model.Room.Invitations.Single());
                Check(!s.Handle(guest,action).Result.Ok && s.Handle(next,action).Result.Repeat && player.Role==Hockey.Roles[0],
                    "lost acknowledgement and stale connection");
                var renew=Act(s,next,"renew",player.Id);renew.Seller=1;renew.Amount=75;renew.Years=1;
                Check(s.Handle(next,WireRound(new Query{Kind="card",Target=player.Id,Command=renew})).Result.Ok,"renew draft");
                Denied(new Query{Kind="act",Command=renew});
                renew.Confirm=true;Commit(s,next,renew);
                Check(player.NextWage41==75,"renew accepted");
                Console.WriteLine("PASS "+(direct?"direct":"LAN")+" authority, preview, confirm, lost ACK, replaced identity and renewal (in process)");
            }
        }

        static void AI(Session s,Authority a,Authority b)
        {
            var c=s.Model;
            var target=c.Players.Where(x=>x.Team==3 && c.Available42(x,3) && x.Position=="Нападающий")
                .OrderBy(x=>x.Overall).First();
            var low=Act(s,b,"offer",target.Id);low.Amount=3;low.Seller=3;low.Years=2;low.Role=1;low.Confirm=true;
            Commit(s,b,low);
            var card=s.Handle(b,new Query{Kind="card",Target=target.Id}).Card;
            Check(card.LastSalary==3 && !String.IsNullOrEmpty(card.Talk) &&
                s.Handle(a,new Query{Kind="card",Target=target.Id}).Card.Talk==null,"AI counter kept private");
            var give=c.Players.Where(x=>c.Available42(x,1) && x.Position==target.Position).OrderByDescending(x=>x.Overall).First();
            var exchange=Act(s,b,"package");
            exchange.Seller=3;exchange.Take=new[]{target.Id};exchange.Give=new[]{give.Id};
            exchange.Fee=5;
            var refused=s.Handle(b,WireRound(new Query{Kind="quote",Command=exchange}));
            Check(!refused.Result.Ok && target.Team==3 && give.Team==1,"AI refuses deficit without movement");
            exchange.Fee=110;
            var quote=s.Handle(b,WireRound(new Query{Kind="quote",Command=exchange}));
            Check(quote.Result.Ok && target.Team==3,"AI quote "+quote.Result.Text);
            exchange.Confirm=true;Commit(s,b,exchange);
            Check(target.Team==3 && give.Team==1 && Send(s,b,exchange).Repeat,"AI exchange awaits day close");
            c.SettleLeague24();
            Check(target.Team==1 && give.Team==3,"AI exchange");
            Console.WriteLine("PASS private AI counter, AI package preview, acceptance and duplicate");
        }

        static void Run(string path,string part)
        {
            if(part=="unified"){Parity231(path);return;}
            if(part=="soloUi"){SoloUi231(Path.GetDirectoryName(path));return;}
            if(part=="vhl"){Vhl231(Path.GetDirectoryName(path));return;}
            if(part=="legacy")
            {
                string baseline=Environment.GetEnvironmentVariable("HOCKEY_TEST_RC2_EXE");
                var old=System.Reflection.Assembly.LoadFile(Path.GetFullPath(baseline));
                var session=old.GetType("HockeyOffice.Session",true);
                var registration=old.GetType("HockeyOffice.Registration",true);
                const System.Reflection.BindingFlags Hidden=System.Reflection.BindingFlags.NonPublic;
                var records=Array.CreateInstance(registration,2);
                for(int i=0;i<2;i++)
                {
                    var mock=Activator.CreateInstance(registration,true);
                    void Field(string name,object value)=>registration.GetField(name,Hidden|System.Reflection.BindingFlags.Instance).SetValue(mock,value);
                    Field("Name","Test"+i);Field("Club",i);Field("Pin","610"+i);records.SetValue(mock,i);
                }
                using(var temp=(IDisposable)session.GetMethod("Create",Hidden|System.Reflection.BindingFlags.Static)
                    .Invoke(null,new object[]{path,2,false,records,42191,false})){}
                using(var upgraded=Session.Load(path))
                {
                    var guest=upgraded.Enter(1,"6101");var current=See(upgraded,guest);
                    var mark=Order.Make(current,"watch",current.League.Players.First(x=>x.Team==3).Id);
                    mark.Confirm=true;Commit(upgraded,guest,mark);
                }
                using(var reopened=Session.Load(path))
                    Check(See(reopened,reopened.Enter(1,"6101")).Sport.Watched.Length==1,"RC2 migration");
                Console.WriteLine("PASS synthetic RC2 LAN hotseat save -> G2.3 decision -> reload");return;
            }
            if(part=="direct" || part=="lan"){ Entry(path,part=="direct");return; }
            Order saved=null;
            using(var s=Session.Create(path,3,false,People(3),42191))
            {
                var a=s.Enter(0,"6100");var b=s.Enter(1,"6101");var z=s.Enter(2,"6102");
                var c=s.Model;
                var home=See(s,a);var view=See(s,b);
                var own=view.Sport.Forwards.First();
                var player=c.Players.Single(p=>p.Id==own);
                var other=c.Players.First(x=>x.Team==3 && !x.Known && !x.Retired && !x.InSystem);
                var json=Wire.Json();
                if(part=="inbox")
                {
                    var item=new ClubMessage{Day=c.Day,Subject="Предложение обмена",Sender=Hockey.Clubs[3],Body="draft",PlayerId=own,OfferedId=other.Id};
                    c.Desk(1).Mail.Add(item);
                    var letter=See(s,b).Mail.First();
                    var read=Act(s,b,"read",letter.Key23,letter.Index);
                    var exchange=Act(s,b,"exchange",letter.Key23,letter.Index);exchange.Confirm=true;
                    item.Body="changed";
                    Commit(s,b,read,false);Commit(s,b,exchange,false);
                    Check(!item.Seen && item.Resolution==null,"stale mail");
                    read.Target=See(s,b).Mail.First().Key23;Commit(s,b,read);
                    Check(item.Seen && Send(s,b,read).Repeat,"mail receipt");
                    var offer=Act(s,b,"offer",other.Id);offer.Amount=55;offer.Seller=other.Team;offer.Years=2;
                    Denied(new Query{Kind="act",Command=offer});
                    Check(s.Handle(b,WireRound(new Query{Kind="card",Target=other.Id,Command=offer})).Result.Ok,"preview draft");
                    Console.WriteLine("PASS replaced letter blocked, read receipt, draft cannot commit");
                    return;
                }
                if(part=="extra")
                {
                    var sheet=Act(s,b,"friendly");sheet.Confirm=true;sheet.Take=new[]{home.Sport.Forwards.First()};Commit(s,b,sheet,false);
                    sheet.Take=new[]{own};Commit(s,b,sheet);
                    Check(See(s,b).Sport.Friendly.SequenceEqual(sheet.Take) && See(s,a).Sport.Friendly.Length==0,"separate friendly lineups");
                    player.Morale=33;Commit(s,b,Act(s,b,"psychology",own));
                    Commit(s,b,Act(s,b,"psychology",own),false);
                    var candidate=view.Sport.Reserve.First(x=>x.Prospect);
                    Commit(s,b,Act(s,b,"draft",candidate.Person.Id));
                    Check(c.DraftPick==null && !See(s,b).Sport.Reserve.Any(x=>x.Prospect) && See(s,a).Sport.Reserve.Any(x=>x.Prospect),"separate drafts");
                    var reserve=view.Sport.Reserve.First(x=>x.Person.Team==1 && !x.Prospect && !x.Youth);
                    Check(s.Handle(b,WireRound(new Query{Kind="card",Target=reserve.Person.Id})).Card!=null &&
                        s.Handle(a,WireRound(new Query{Kind="card",Target=reserve.Person.Id})).Card==null,"private reserve profile");
                    Console.WriteLine("PASS separate friendly lineups, psychologist, school draft and reserve profile");
                    return;
                }
                if(part=="ai"){ AI(s,a,b);return; }
                if(part=="trade") { Trades(s,a,b,z);return; }
                if(part=="ui") { Screens(s,b);return; }
                if(part=="roster") { Roster(s,a,b);return; }
                var number=Act(s,b,"number",own,Enumerable.Range(1,99).First(k=>!c.Players.Any(x=>x.Team==1 && x.Jersey==k)));
                var falseClub=Act(s,a,"number",own,99);Commit(s,a,falseClub,false);
                Commit(s,a,number,false);
                foreach(var kind in new[]{"offer","renew","role"})
                {
                    var p=kind=="offer"?other:player;
                    var order=Order.Make(view,kind,p.Id);order.Role=order.Option=0;order.Amount=52;order.Years=2;order.Seller=p.Team;
                    var q=new Query{Kind="card",Target=p.Id,Command=order};
                    var r=s.Handle(b,WireRound(q));
                    Check(r.Result.Ok && !String.IsNullOrEmpty(r.Card.Request) && See(s,b).Next==view.Next,"private preview "+kind);
                    order.Kind="number";Denied(q);
                    order.Kind=kind;order.Bonus=1;Denied(q);
                    order.Bonus=0;order.Club=0;Check(!s.Handle(b,WireRound(q)).Result.Ok,"preview authority");
                }
                Denied(new Query{Kind="sync",Command=number});Denied(new Query{Kind="bad"});
                var tamper=json.Serialize(new Query{Kind="sync"}).Replace("{","{\"Kind\":\"sync\",");
                bool duplicate=false;try{IpQuery.Parse(json,tamper);}catch(InvalidDataException){duplicate=true;}
                Check(duplicate,"duplicate property");
                var stale=Act(s,a,"number",home.Sport.Forwards.First(),97);
                Commit(s,b,number);Commit(s,a,stale,false);
                Check(player.Jersey==number.Option && Send(s,b,number).Repeat,"number once");
                Console.WriteLine("PASS strict LAN/IP schema, three previews, no bonus/foreign owner, stale revision, replay");
                var tasks=Tactic42.For(player.Position);
                for(int phase=0;phase<3;phase++)
                {
                    var t=Act(s,b,"tactic",own,phase);t.Arg=tasks[phase].Key;Commit(s,b,t);
                    Check(player.Order42(phase)==t.Arg,"tactic stored");
                }
                var bad=Act(s,b,"tactic",own,0);bad.Arg="invalid";Commit(s,b,bad,false);
                var lines=Act(s,b,"line",null,1);lines.Take=See(s,b).Sport.Forwards.Take(3).ToArray();Commit(s,b,lines);
                var u=See(s,b).Sport;
                var units=Act(s,b,"units");units.Arg=u.Shapes;units.Take=u.Units;Commit(s,b,units);
                Check(c.Special418==null && c.ForwardLine==null && c.Desk(1).Units23!=null && c.Desk(1).Forwards23!=null,"private units");
                var opening=c.CreateMatch(0,1,new[]{home.Style,view.Style},new Player[2],true,19);
                var frozen=opening.Live418.First(x=>x.Id==own);
                Check(frozen.Even42==tasks[0].Key && frozen.Power42==tasks[1].Key && frozen.Kill42==tasks[2].Key &&
                      opening.Units418.Skip(4).SelectMany(x=>x.Ids).SequenceEqual(u.Units),"visitor simulation");
                Check(!See(s,a).Sport.Own.ContainsKey(own),"private instructions");
                Console.WriteLine("PASS guest line, special units and three tactical roles in match snapshot");
                var watch=Act(s,b,"watch",other.Id);watch.Confirm=true;Commit(s,b,watch);
                var scouting=Act(s,b,"scout",other.Id,0);Commit(s,b,scouting);
                var report=c.Desk(1).Reports.Single();
                report.ReadyDay=c.Day;report.FinalTerms="PRIVATE-23";
                c.AsManager(1,()=>c.Observe31(other,report));
                var card=s.Handle(b,WireRound(new Query{Kind="card",Target=other.Id})).Card;
                Check(card.Reports23.Any(x=>x.Contains("PRIVATE-23")),"full report");
                var outsider=json.Serialize(s.Handle(a,new Query{Kind="card",Target=other.Id}));
                Check(!outsider.Contains("PRIVATE-23") && !outsider.Contains("Ceiling") && !outsider.Contains("Credential") &&
                    See(s,a).Sport.Watched.Length==0 && See(s,a).Sport.Reports.Length==0,"report privacy");
                var comp=s.Handle(b,new Query{Kind="compare",Target=own});
                var data=json.Serialize(comp);
                Check(System.Text.Encoding.UTF8.GetByteCount(data)<Wire.Limit && json.Deserialize<Response>(data).Comparison.Any(x=>x.Id==own),"comparison wire");
                Console.WriteLine("PASS private scouting, visible bands, watchlist and comparison");
                var role=Act(s,b,"role",own);role.Seller=1;role.Amount=20;role.Years=2;role.Confirm=true;
                player.Role=null;player.Usage42=null;
                Commit(s,b,role);
                Check(player.Role==Hockey.Roles[0] && player.Order42(0)==tasks[0].Key,"role separate");
                var renew=Act(s,b,"renew",own);renew.Seller=1;renew.Amount=1;renew.Years=2;renew.Confirm=true;
                Commit(s,b,renew);
                Check(player.Cooldown41>c.Day || player.NextWage41==1,"renewal agent decision");
                saved=Act(s,b,"intensity",own,2);Commit(s,b,saved);
                Check(c.Club==0 && c.Room.Members[0].Private==null,"host restored");
            }
            using(var s=Session.Load(path))
            {
                var b=s.Enter(1,"6101");
                var v=See(s,b);
                Check(Send(s,b,saved).Repeat && v.Sport.Watched.Length==1 && v.Sport.Reports.Length==1 &&
                    v.Sport.Own[saved.Target].Intensity==2 && v.Sport.Own[saved.Target].Tasks.All(x=>x!=null) &&
                    s.Model.Desk(1).Units23!=null && s.Model.Desk(1).Forwards23!=null,"reload decisions");
                saved.Option=1;Commit(s,b,saved,false);
                Console.WriteLine("PASS role, renewal, save/reload, identical and changed retry");
            }
        }
        static void Trades(Session s,Authority a,Authority b,Authority z)
        {
            var c=s.Model;
            var seller=c.Players.Where(p=>p.Team==0 && p.Position!="Вратарь" && !p.InSystem && !p.Relief && !p.Retired)
                .OrderBy(x=>x.Wage).First(p=>c.BuyingIssue(p,1,0,85,2,2,12,0)==null);
            var offer=Act(s,b,"offer",seller.Id);
            offer.Seller=0;offer.Amount=85;offer.Years=2;offer.Role=2;offer.Fee=12;offer.Confirm=true;
            Commit(s,b,offer);
            var bid=See(s,a).Offers.Single();
            Check(bid.Salary==0 && bid.Term==0 && See(s,z).Offers.Length==0,"offer private");
            var counter=Act(s,a,"counter",bid.Id);counter.Fee=13;Commit(s,a,counter);
            Commit(s,a,Act(s,a,"accept",bid.Id),false);
            var accept=Act(s,b,"accept",See(s,b).Offers.Single().Id);
            int before=c.Cash[1];Commit(s,b,accept);
            Check(c.Cash[1]==before && seller.Team==0 && Send(s,b,accept).Repeat,"counter staged without payment");
            c.SettleLeague24();
            c.SettleLeague24();
            Check(c.Cash[1]==before-13 && seller.Team==1,"counter fee once");
            Console.WriteLine("PASS human sale, counter, old ID rejected, salary hidden, one payment");

            Player[] Pair(int club) => c.Players.Where(p=>c.Available42(p,club) && p.Position=="Нападающий")
                .OrderBy(p=>p.Wage).Take(2).ToArray();
            var take=Pair(0);var give=Pair(1);
            var package=Act(s,b,"package");
            package.Take=take.Select(p=>p.Id).ToArray();package.Give=give.Select(p=>p.Id).ToArray();
            package.Seller=0;package.Fee=3;
            var quote=s.Handle(b,WireRound(new Query{Kind="quote",Command=package}));
            Check(quote.Result.Ok && !quote.Preview.Contains("Под потолком"),"private preview "+quote.Result.Text);
            package.Confirm=true;
            var original=package.Take[0];package.Take[0]=package.Take[1];Commit(s,b,package,false);package.Take[0]=original;
            Commit(s,b,package);
            var received=See(s,a).Offers.Single();
            Check(received.Take.Length==2 && See(s,z).Offers.Length==0,"package scoped");
            Commit(s,z,Act(s,z,"accept",received.Id),false);
            var reply=Act(s,a,"package");
            reply.Take=received.Give;reply.Give=received.Take;reply.Seller=1;
            reply.Ref23=received.Id;reply.Fee=-4;reply.Confirm=true;
            Commit(s,a,reply);
            var pending=See(s,b).Offers.Single();
            var yes=Act(s,b,"accept",pending.Id);
            int money=c.Cash[1];int old=c.Transactions41.Count;
            c.Cash[1]=0;
            Commit(s,b,yes,false);
            Check(take.All(x=>x.Team==0) && give.All(x=>x.Team==1) && c.Transactions41.Count==old,"no partial settlement");
            c.Cash[1]=money;
            Commit(s,b,yes);
            Check(c.Cash[1]==money && take.All(x=>x.Team==0),"package waits for day close");
            c.SettleLeague24();
            Check(take.All(x=>x.Team==1) && give.All(x=>x.Team==0) && c.Cash[1]==money-4 &&
                Send(s,b,yes).Repeat && c.Transactions41.Count==old+1 && c.Desk(1)!=null,"2x2 single settlement");
            Console.WriteLine("PASS 2x2 counter, participant scope, budget recheck and atomic settlement");

            var free=c.Players.Where(p=>p.Team<0 && !p.InSystem && !p.Retired && !p.Relief && p.Position!="Вратарь")
                .OrderBy(x=>x.Overall).First();
            foreach(var who in new[]{b,z})
            {
                var o=Act(s,who,"offer",free.Id);o.Amount=45;o.Seller=-1;o.Years=2;o.Role=1;o.Confirm=true;
                Commit(s,who,o);
            }
            Check(c.AgentOffers.Count(o=>o.PlayerId==free.Id && c.Managed(o.Club))==2 &&
                !See(s,a).Offers.Any(o=>o.Player==free.Id) && See(s,z).Offers.Count(o=>o.Player==free.Id)==1,"competing private bids");
            Console.WriteLine("PASS simultaneous private offers for one free agent");
        }
        static void Roster(Session s,Authority a,Authority b)
        {
            var c=s.Model;var v=See(s,b);
            var pair=(from mentor in c.Players where mentor.Team==1 && !mentor.InSystem && !mentor.Retired
                      from pupil in c.Players where pupil.Team==1 && !pupil.InSystem && !pupil.Retired &&
                      pupil.BirthYear>0 && c.Date.Year-pupil.BirthYear<=23 && pupil.BirthYear-mentor.BirthYear>=8
                      select new{mentor,pupil}).First();
            var link=Act(s,b,"mentor",pair.pupil.Id);link.Arg=pair.mentor.Id;
            Commit(s,b,link);
            Check(See(s,b).Sport.Own[link.Target].Mentor==link.Arg,"mentor assigned");
            Commit(s,b,Act(s,b,"unmentor",link.Target));
            var p=c.Players.First(x=>c.Available42(x,1) && x.Position=="Нападающий" && x.ReturnDay<=c.Day);
            var list=Act(s,b,"list",p.Id);list.Confirm=true;Commit(s,b,list);
            Check(See(s,a).League.Players.Single(x=>x.Id==p.Id).Listed,"public listing");
            Commit(s,b,Act(s,b,"list",p.Id));
            var member=c.Desk(1);
            member.Mail.Add(new ClubMessage{Subject="Обещанная роль",PlayerId=p.Id,Body="test",Sender=p.Name});
            var complaint=See(s,b).Mail.First();
            Commit(s,a,Act(s,a,"reply",complaint.Key23,1),false);
            Commit(s,b,Act(s,b,"reply",complaint.Key23,1));
            Commit(s,b,Act(s,b,"reply",complaint.Key23,1),false);
            Console.WriteLine("PASS mentorship, trade listing and single private complaint reply");
            var farm=v.Sport.Farms.First(x=>c.FarmSlot(1,x));
            var farmPlayer=c.Players.Where(x=>x.Team==1 && x.CanGoDirect && x.Position!="Вратарь" &&
                x.ReturnDay<=c.Day && !x.InSystem && !x.Relief && !x.Retired).OrderBy(x=>x.Wage).First();
            Commit(s,b,Act(s,b,"down",farmPlayer.Id,farm));
            Check(See(s,b).Sport.Reserve.Any(x=>x.Person.Id==farmPlayer.Id) &&
                !See(s,a).Sport.Reserve.Any(x=>x.Person.Id==farmPlayer.Id),"private reserve");
            Commit(s,a,Act(s,a,"promote",farmPlayer.Id),false);
            Commit(s,b,Act(s,b,"promote",farmPlayer.Id));
            var release=c.Players.Where(x=>x.Team==1 && x.Position=="Нападающий").OrderBy(x=>x.Wage)
                .First(x=>c.ReleaseTerms42(x,false,100).Issue==null);
            var drop=Act(s,b,"release",release.Id,100);
            Check(s.Handle(b,WireRound(new Query{Kind="quote",Command=drop})).Result.Ok && release.Team==1,"release preview");
            drop.Confirm=true;Commit(s,b,drop);
            Check(release.Team==-1 && Send(s,b,drop).Repeat,"release once");
            Console.WriteLine("PASS down, recall, foreign recall denied, release preview and settlement");
            c.Day+=3;
            var skater=c.Players.First(x=>x.Team==1 && x.Position=="Нападающий" && !x.InSystem && !x.Retired && !x.Relief);
            for(int i=1;i<=2;i++)
            {
                var mock=new PeriodGame{Day=i,Home=1,Away=2,Period=3};
                mock.Squad.Add(new MatchPlayer{Id=skater.Id,Side=0,Played=true,IceSeconds=1100,Goals=2,Shots=6});
                c.Games.Add(mock);
            }
            Commit(s,b,Act(s,b,"feedback",skater.Id));
            Commit(s,b,Act(s,b,"feedback",skater.Id),false);
            Check(skater.Conversation?.Club==1,"praise");
            Console.WriteLine("PASS praise and cooldown on synthetic box scores");
        }
        static void Screens(Session s,Authority b)
        {
            using(var f=new CoopDesk(q=>s.Handle(b,WireRound(q)),false,true,null))
            {
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-4000,-4000);
                f.Show();
                void Wait(Func<bool> done)
                {
                    var end=DateTime.UtcNow.AddSeconds(15);
                    do {Application.DoEvents();Thread.Sleep(10);}while(!done() && DateTime.UtcNow<end);
                    Check(done(),"WinForms timed out");
                }
                Wait(()=>!f.Busy && f.State!=null);
                void Save(string name,string file)
                {
                    f.Tabs.SelectedTab=f.Tabs.TabPages.Cast<TabPage>().First(x=>x.Text.StartsWith(name));
                    Application.DoEvents();
                    using(var bmp=new Bitmap(f.ClientSize.Width,f.ClientSize.Height))
                    {
                        f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.ClientSize));
                        bmp.Save("artifacts/"+file+".png");
                    }
                }
                var own=f.State.League.Players.First(x=>x.Team==1 && x.Position=="Нападающий");
                var other=f.State.League.Players.First(x=>x.Team==0);
                using(var menu=f.Actions23(own))using(var external=f.Actions23(other))
                {
                    Check(menu.Items.Cast<ToolStripItem>().Any(x=>x.Text.Contains("Тактическая")) &&
                        external.Items.Cast<ToolStripItem>().Any(x=>x.Text.Contains("обмен")) &&
                        !external.Items.Cast<ToolStripItem>().Any(x=>x.Text.Contains("Расторгнуть")),"context ownership");
                }
                Save("Звенья","lines23");
                f.Size=new Size(845,640);Save("Резерв","reserve23");
                f.Size=new Size(1150,770);Save("Скаутинг","scout23");
                f.Fetch(new Query{Kind="card",Target=other.Id});
                Wait(()=>!f.Busy && f.OwnedForms.Length==1);
                f.Fetch(new Query{Kind="compare",Target=own.Id});
                Wait(()=>!f.Busy && f.OwnedForms.Length==2);
                f.Close();Application.DoEvents();
                Console.WriteLine("PASS WinForms guest desk, contextual menu, tabs, profile and comparison");
            }
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                var dir=Directory.CreateDirectory(Path.GetFullPath("artifacts/isolated-"+Wire.NewId())).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Application.EnableVisualStyles();
                foreach(string part in args.Length>0?args:new[]{"sport","trade","roster","ui","direct","lan","ai","extra","inbox"})
                    Run(Path.Combine(dir,part+".hcoop"),part);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
