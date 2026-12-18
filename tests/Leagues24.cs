using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class CheckLeagues24
    {
        static readonly int U=Registry7.Slot(105),F=Registry7.Slot(96);
        static readonly string root=Directory.CreateDirectory(Path.Combine("artifacts","g24",Guid.NewGuid().ToString("N"))).FullName;
        static string Path24(string n)=>Path.Combine(root,n+".xml");
        static Session Make(string n,params int[] teams)=>Session.Create(Path24(n),teams.Length,false,
            teams.Select((t,i)=>new Registration{Club=t,Pin="TEST"+i,Name="GM"+i}).ToArray(),72341);
        static void Check(bool valid,string label)
        {
            if(!valid)throw new Exception(label);
            Console.WriteLine("OK "+label);
        }
        static Authority Who(Session s,int index)=>s.Enter(index,"TEST"+index);
        static Response Call(Session s,Authority a,Query q)=>s.Handle(a,IpQuery.Parse(Wire.Json(),Wire.Json().Serialize(q)));
        static Overview View(Session s,Authority a)=>Call(s,a,new Query{Kind="sync"}).View;
        static Order Start(Session s,Authority a,string kind,string id=null)=>Order.Make(View(s,a),kind,id);
        static Response Apply(Session s,Authority a,Order o,bool ok=true)
        {
            var r=Call(s,a,new Query{Kind="act",Command=o});
            if(r.Result.Ok!=ok)throw new Exception(o.Kind+" · "+r.Result.Text+" expected "+ok);
            return r;
        }
        static Proposal73 Find(Career c,int seller,int buyer,params string[] exclude)
        {
            Proposal73 found=null;
            c.AsManager(buyer,()=>{
                foreach(var p in c.Players.Where(x=>x.Team==seller && !x.Retired && x.Position!="Вратарь" && !exclude.Contains(x.Id)).OrderBy(x=>x.Wage))
                {
                    var d=c.Draft73(p,buyer);
                    if(c.Check73(d).Accepted){found=d;break;}
                }
            });
            return found??throw new Exception("No terms "+seller+" -> "+buyer);
        }
        static Order Bid(Session s,Authority a,Proposal73 d)
        {
            var o=Start(s,a,"leagueTrade",d.Take.Id);
            o.Seller=d.Seller;o.Fee=d.Fee;o.Option=d.Rights?1:0;
            if(!d.Rights){o.Amount=d.Wage;o.Years=d.Years;o.Role=d.Role;}
            var r=Call(s,a,new Query{Kind="quote",Command=o});
            if(!r.Result.Ok)throw new Exception(r.Result.Text);
            return o.Confirmed();
        }
        static void Mixed()
        {
            Order order;
            string target,back,right;
            using(var s=Make("mixed",0,U,F,1))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);var farm=Who(s,2);var extra=Who(s,3);
                var v=View(s,b);
                Check(c.World73 && v.Leagues24.Upper.Length==22 && v.Leagues24.Lower.Length==30 && v.League.Seats.Length==4 &&
                    v.League.Seats[1].ClubKey24==105 && v.Club==U && v.Cap==c.Cap73(U) && v.Floor==0,"four offices, two leagues, distinct keys");
                Check(Wire.Json().Serialize(v).Length<Wire.Limit/2,"bounded projection");
                Check(Call(s,b,new Query{Kind="club23",Target="budget/0",Year=2026,Club=U}).Result.Ok &&
                    !Call(s,b,new Query{Kind="club23",Target="budget/0",Year=2026,Club=0}).Result.Ok,"private VHL office");
                Apply(s,b,Start(s,b,"dynamic24").With(1,true),false);
                var loan=c.Farm.First(x=>c.Loan24(x,F));
                Check(loan.Team==0 && View(s,farm).League.Players.Single(x=>x.Id==loan.Id).Plays24(F),"loan belongs to parent, appears at affiliate");
                Apply(s,farm,Start(s,farm,"promote",loan.Id),false);
                Apply(s,farm,Start(s,farm,"sell",loan.Id).Confirmed(),false);
                Apply(s,a,Start(s,a,"promote",loan.Id));
                Check(loan.Team==0 && c.Players.Contains(loan) && !c.Farm.Contains(loan),"recall by owner");
                var down=Start(s,a,"down",loan.Id).With(96);
                Apply(s,a,down);
                Check(c.Farm.Contains(loan) && loan.Team==0,"assignment preserves employer");
                var d=Find(c,U,0);target=d.Take.Id;
                order=Bid(s,a,d);
                Apply(s,a,order);
                var offer=View(s,b).Offers.Single(x=>x.Player==target);
                Check(!View(s,farm).Offers.Any(x=>x.Player==target) && offer.Salary==0 && !offer.Details24.Contains("×"),"negotiations and buyer salary private");
                var counter=Start(s,b,"counter",offer.Id);counter.Fee=offer.Fee+1;Apply(s,b,counter);
                Apply(s,a,Start(s,a,"accept",View(s,a).Offers.Single(x=>x.Player==target).Id));
                var returnDeal=Find(c,0,U);back=returnDeal.Take.Id;
                Apply(s,b,Bid(s,b,returnDeal));
                Apply(s,a,Start(s,a,"accept",View(s,a).Offers.Single(x=>x.Player==back).Id));
                var rights=c.Farm.First(x=>x.Team==U && c.Rights73(x));right=rights.Id;
                var r=c.Draft73(rights,0);
                Apply(s,a,Bid(s,a,r));
                Apply(s,b,Start(s,b,"accept",View(s,b).Offers.Single(x=>x.Player==right).Id));
                Apply(s,extra,Bid(s,extra,new Proposal73{Seller=U,Buyer=1,Take=rights,Rights=true,Fee=r.Fee+2}));
                Apply(s,b,Start(s,b,"accept",View(s,b).Offers.First(x=>x.Player==right && x.Buyer==1).Id),false);
                Check(c.LeagueBids24.Single(x=>x.Rights && x.Approved).Buyer==0,"seller chose lower fee, second acceptance blocked");
                Check(d.Take.Team==U && returnDeal.Take.Team==0 && rights.Team==U,"no premature settlement");
            }
            using(var s=Session.Load(Path24("mixed")))
            {
                var c=s.Model;var a=Who(s,0);
                Check(Apply(s,a,order).Result.Repeat && c.LeagueBids24.Count==4,"restore and replay accepted command");
                for(int i=0;i<4;i++){var who=Who(s,i);Apply(s,who,Start(s,who,"ready"));}
                Check(c.Day==1 && c.Room.Members.All(m=>!m.Ready) && c.LeagueBids24.Count==0,"single date, readiness reset");
                Check(c.Players.Single(x=>x.Id==target).Team==0 && c.Players.Single(x=>x.Id==back).Team==U,"VHL to KHL and KHL to VHL");
                var winner=c.Farm.Single(x=>x.Id==right);
                Check(winner.Team==0 && !winner.Signed && winner.JuniorRights && c.Transactions41.Count(t=>t.Player==right)==1,"one winning bid, rights only");
            }
        }
        static void Two()
        {
            using(var s=Make("lower",F,U))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);
                var v=View(s,b);
                Check(v.Leagues24.League=="ВХЛ" && View(s,a).Leagues24.League=="ВХЛ","two VHL managers");
                var day=c.Fixtures7(F,2026).Where(f=>c.Fixtures7(U,2026).Any(u=>u.Day==f.Day && u.Home!=F && u.Away!=F)).First().Day;
                c.Day=day-1;
                Apply(s,a,Start(s,a,"ready"));Apply(s,b,Start(s,b,"ready"));
                var results=c.VhlGames.Where(g=>g.Day==day).ToArray();
                Check(results.Count(g=>g.Full24)==2 && results.SelectMany(g=>new[]{g.Home,g.Away}).Distinct().Count()==results.Length*2,"two full VHL fixtures, no duplicates");
                Check(c.ClubRow7(F,2026).Played==1 && c.ClubRow7(U,2026).Played==1 && c.VhlStats.Any(x=>x.Team==96),"table and VHL scoring");
            }
            using(var s=Session.Load(Path24("lower")))
            {
                var b=Who(s,1);var v=View(s,b);var json=Wire.Json();
                var view=Call(s,b,new Query{Kind="season",Year=2026}).Year;
                view=json.Deserialize<SeasonData>(json.Serialize(view));
                var l=view.Divisions[1];
                Check(l.Table.Length==30 && view.Divisions[0].Table.Length==22 && l.Players.Any(p=>p.Club==F) && l.Calendar.Any(g=>g.Future24),"two public leagues, leaders and future games");
                var line=l.Players.First(x=>x.Club==F);
                var card=Call(s,b,new Query{Kind="card",Target=line.Id}).Card;
                Check(card.Notes231.Seasons24.Contains(History5.V),"scoring row opens cross-league card");
                foreach(var game in l.Calendar.Where(g=>!g.Future24 && !g.Forfeit).GroupBy(g=>g.Full24).Select(g=>g.First()))
                {
                    var sheet=Call(s,b,new Query{Kind="game",Target=game.Key}).Broadcast;
                    Check(sheet.Squad.Length>=30 && !sheet.Game.Replay,"VHL protocol after load, full="+game.Full24);
                }
                using(var f=CoopDesk.SeasonWindow24(view,1,v.League.Players,key=>{},(id,k)=>{}))
                using(var desk=new CoopDesk(q=>Call(s,b,q),false,true,null))
                {
                    f.CreateControl();desk.CreateControl();
                    typeof(CoopDesk).GetMethod("Render",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(desk,new object[]{v});
                    Check(f.Controls.Count>=3 && desk.Controls.Count>0,"VHL WinForms overview and manager desk");
                }
            }
        }
        static void Package()
        {
            using(var s=Make("swap",F,U,0))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);var parent=Who(s,2);
                var link=c.LinkFor73(F);
                int prior=link.Through;
                var renew=Start(s,a,"affiliation").With(0);renew.Amount=link.Limit;renew.Years=1;
                Apply(s,a,renew);
                var req=View(s,parent).Leagues24.Requests.Single();
                Check(link.Through==prior && View(s,b).Leagues24.Requests.Length==0,"partnership awaits private parent approval");
                Apply(s,parent,Start(s,parent,"linkReply24",req).Confirmed());
                Check(c.LinkFor73(F).Through==prior+1,"parent confirmed term");
                Apply(s,parent,Start(s,parent,"dynamic24").With(1,true),false);
                Apply(s,a,Start(s,a,"license24","bid").Confirmed(),false);
                Apply(s,a,Start(s,a,"exhibition24").With(105,true));
                Apply(s,b,Start(s,b,"exhibition24").With(96,true));
                Check(c.Games.Count(x=>x.Day==0 && x.Stage==0)==1 && !c.VhlStats.Any(x=>x.Year==2026),"mutual friendly, no official statistics");
                string[] Pair(int t)=>c.Players.Where(x=>x.Team==t && x.Position=="Нападающий" &&
                    x.AgeIn(2026)<25 && !c.IsForeign(x) && c.Block73(x,t)==null).OrderBy(x=>x.Wage).Take(2).Select(x=>x.Id).ToArray();
                var give=Pair(U);var take=Pair(F);
                Check(give.Length==2 && take.Length==2,"two eligible skaters per side");
                var o=Start(s,b,"leagueTrade",take[0]);o.Take=take;o.Give=give;o.Seller=F;o.Fee=1;
                var quote=Call(s,b,new Query{Kind="quote",Command=o});
                if(!quote.Result.Ok)throw new Exception(quote.Result.Text);
                Apply(s,b,o.Confirmed());
                Apply(s,a,Start(s,a,"accept",View(s,a).Offers.Single(x=>x.Player==take[0]).Id));
                Apply(s,a,Start(s,a,"skip").With(1,true));
                Check(take.All(id=>c.Players.Single(x=>x.Id==id).Team==U) && give.All(id=>c.Players.Single(x=>x.Id==id).Team==F),
                    "VHL package, four players, single settlement");
            }
        }
        static void Solo()
        {
            var c=Career.NewOffice31(U,72341,true);
            var d=Find(c,0,U);
            var o=Order.Local(c,"leagueTrade",d.Take.Id);
            o.Seller=d.Seller;o.Fee=d.Fee;o.Amount=d.Wage;o.Years=d.Years;o.Role=d.Role;
            var quote=Decision231.Estimate(c,o);
            if(!quote.Result.Ok)throw new Exception(quote.Result.Text);
            Check(d.Take.Team==0 && Decision231.Local(c,o.Confirmed()).Ok && c.LeagueBids24.Single().Approved,"solo AI contract through shared command");
            var file=Path24("solo");Saves.Write(c,file);
            var copy=Saves.Read(file);
            Check(copy.LeagueBids24.Single().Take[0].Id==d.Take.Id && copy.Club==U,"solo VHL pending deal restored");
        }
        static void Demotion()
        {
            using(var s=Make("down",U,0))
            {
                var c=s.Model;var chair=Who(s,0);
                Apply(s,chair,Start(s,chair,"dynamic24").With(1,true));
                foreach(var t in c.Vhl7())c.File7(t).Wants=false;
                c.Day=(new DateTime(2027,3,1)-Fixture.Start).Days;c.Commission7();
                var review=c.Review7Now;
                // Isolate the warning and calendar gates with a prepared adverse verdict.
                var file=review.Cases.Single(x=>x.Team==0);
                file.Hard=file.CanV=true;review.Stage=4;review.Warned=new int[0];
                c.Decide7(review);
                Check(review.Plan.K.Contains(0),"no demotion without prior warning");
                review.Warned=new[]{0};c.Decide7(review);
                Check(review.Plan!=null && review.Plan.V.Contains(0),"revised license admits former KHL club to VHL");
                c.Day=Career.August(2027)-1;c.Settled41=2026;
                Apply(s,chair,Start(s,chair,"skip").With(1,true));
                Check(c.Vhl7().Contains(0) && c.Khl7().Length==21 && c.Fixtures7(0,2027).Any(),"demoted guest receives new fixtures");
            }
            using(var s=Session.Load(Path24("down")))
            {
                var a=Who(s,1);var v=View(s,a);
                Check(v.Leagues24.League=="ВХЛ" && v.Club==0 && v.League.Seats[1].ClubKey24==0 && v.League.Lower24.Length==31 &&
                      Call(s,a,new Query{Kind="season",Year=2027}).Year.Divisions[1].Calendar.Any(g=>g.Home==0 || g.Away==0),"demotion and old key zero survive reload");
            }
        }
        static void PriorSolo()
        {
            var old=System.Reflection.Assembly.LoadFile(Path.GetFullPath(Environment.GetEnvironmentVariable("HOCKEY_TEST_RC2_EXE")));
            const System.Reflection.BindingFlags all=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static;
            var career=old.GetType("HockeyOffice.Career",true);
            var prior=career.GetMethod("NewOffice31",all).Invoke(null,new object[]{U,42191,true,false});
            var file=Path24("prior");
            old.GetType("HockeyOffice.Saves",true).GetMethods(all).Single(m=>m.Name=="Write" &&
                m.GetParameters().Length==2).Invoke(null,new object[]{prior,file});
            var c=Saves.Read(file);
            var p=c.Players.First(x=>x.Team==U && !x.Retired && !x.Relief && !x.InSystem);
            Check(c.Club==U && c.Room==null && c.World73 && Decision231.Local(c,Order.Local(c,"intensity",p.Id).With(2)).Ok,"previous solo VHL save and command");
            Saves.Write(c,file);
            Check(Saves.Read(file).FindPro(p.Id).Intensity418==2,"previous solo save round trip");
        }
        static void Summer()
        {
            using(var s=Make("summer",0,U))
            {
                var c=s.Model;var a=Who(s,0);var b=Who(s,1);
                Apply(s,a,Start(s,a,"dynamic24").With(1,true));
                foreach(var t in c.Vhl7())c.File7(t).Wants=false;
                Apply(s,b,Start(s,b,"license24","bid").Confirmed());
                foreach(var date in new[]{new DateTime(2027,1,15),new DateTime(2027,3,1),new DateTime(2027,3,15),new DateTime(2027,4,15)})
                {c.Day=(date-Fixture.Start).Days;c.Commission7();}
                var r=c.Review7Now;
                Check(r.Plan!=null && r.Plan.K.Length==23 && r.Plan.K.Contains(U) && !r.Plan.K.Contains(F),"independent expansion, no relegation · "+r.Summary);
                c.Day=Career.August(2027)-1;c.Settled41=2026;
                var account=c.Accounts[U];account.Debt=55000000;account.DebtMonths=11;
                var member=c.Room.Members[1];
                var order=Start(s,a,"skip").With(1,true);Apply(s,a,order);
                Check(Apply(s,a,order).Result.Repeat && member.Club==U && member.ClubKey24==105 && c.SeasonYear==2027 &&
                    c.Khl7().Contains(U) && c.Vhl7().Length==29 && account.Debt>0 && c.History72.Any(h=>h.Key==105),"season, debt, history and office survive");
            }
            using(var s=Session.Load(Path24("summer")))Check(View(s,Who(s,1)).Leagues24.League=="КХЛ","promoted manager restored");
        }
        [STAThread] static int Main(string[] args)
        {
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try
            {
                foreach(string mode in args)
                {
                    if(mode=="mixed")Mixed();
                    else if(mode=="two")Two();
                    else if(mode=="summer")Summer();
                    else if(mode=="down")Demotion();
                    else if(mode=="prior")PriorSolo();
                    else if(mode=="swap")Package();
                    else if(mode=="solo")Solo();
                    else throw new Exception(mode);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
