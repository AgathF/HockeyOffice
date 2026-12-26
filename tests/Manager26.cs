using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Manager26
    {
        internal static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException(detail);
            Console.WriteLine("PASS "+detail);
        }

        [STAThread] static int Main(string[] args)
        {
            string root=Directory.CreateDirectory("artifacts/manager26-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try
            {
                if(args.Length>0)
                {
                    var path=Path.Combine(root,"rc25.xml");
                    File.Copy(args[0],path);
                    var old=Saves.Read(path);
                    Check(old.Favorites26.Count==0,"RC25 slot loads with empty stars");
                    old.CheckManager26(root);
                }
                else Career.NewOffice31(0,42191,solo73:true).CheckManager26(root);
                Career.Private26(root);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal Player Target26()=>Players.First(p=>p.Team>=0 && p.Team!=Club && p.Profile31!=null &&
            !p.InSystem && !p.Relief && !p.Retired && !p.JuniorRights && !Nhl82.Is(p.Team) &&
            !Lower7(p.Team) && Observe26(p).Price>0);

        internal void CheckManager26(string root)
        {
            var p=Target26();
            Action<bool,string> check=Manager26.Check;
            bool Act(string kind,int option=0,bool flag=false)=>
                Decision231.Local(this,Order.Local(this,kind,p.Id).With(option,flag)).Ok;
            var order=Order.Local(this,"favorite",p.Id).With(confirm:true);
            check(Decision231.Local(this,order).Ok && !Act("favorite",flag:true) &&
                Watchlist.Count(x=>x==p.Id)==1 && Favorites26.Count==1,"star adds once to interests");
            var f=Star26(p.Id);
            check(!Act("favoriteOptions",64) && !Act("favoriteOptions",-1) && f.Mask==63,"unknown settings rejected");
            var bad=Order.Local(this,"favorite",p.Id);
            bad.Club=p.Team;
            check(!Decision231.Local(this,bad).Ok && Star26(p.Id)==f,"another club cannot change favorites");
            int price=f.Price;
            if(price>=10)
            {
                f.Price=price+1;
                CheckFavorites26();
                check(!f.Unread && f.Price==price+1,"a small drop does not create mail or reset the reference");
            }
            f.Price=price*2;
            f.Access="Не выставлен на обмен";
            CheckFavorites26();CheckFavorites26();
            var digest=Inbox.Single(x=>x.Subject==Alerts26.Subject);
            check(f.Unread && digest.Body.Contains("с "+price*2+" до "+price+" млн") &&
                digest.Body.Contains(f.Access),"price, access and one digest");
            check(Act("favoriteOptions",Alerts26.Report|Alerts26.End),"individual opt-out");
            var path=Path.Combine(root,"favorites.xml");
            Saves.Write(this,path);
            var old=Saves.Read(path);
            var other=old.Star26(p.Id);
            check(other!=null && other.Mask==f.Mask && other.Last==f.Last && other.Unread &&
                old.Watchlist.Contains(p.Id),"HM46 settings, reference price and unread after reload");
            old.CheckFavorites26();
            check(old.Inbox.Single(x=>x.Subject==Alerts26.Subject).Body==digest.Body,"reload produces no duplicate");
            check(Act("favoriteRead",f.Changed) && !Act("favoriteRead",f.Changed) && !f.Unread,"acknowledge once");
            f.Price=price*2;f.Access=null;
            CheckFavorites26();
            check(!f.Unread && f.Price==price,"muted changes still update baseline");
            var privateReport=new Report{PlayerId=p.Id,ReadyDay=Day,Author="Scout",Span=6,FinalTerms="ready",
                Scan31=new ScoutSlice31{Club=p.Team,Id=p.Id,Day=Day,Schema344=3}};
            Reports.Add(privateReport);CheckFavorites26();
            check(!f.Unread,"other club's report stays private");
            Reports.Remove(privateReport);
            Reports.Add(new Report{PlayerId=p.Id,ReadyDay=Day,Author=ScoutProfile.Market.First().Name,Span=6});
            ScoutMorning36();CheckFavorites26();
            check(Best(p)!=null && !Inbox.Any(x=>x.Subject=="Отчёт готов" && x.PlayerId==p.Id),"real report only in digest");
            check(f.Unread && f.Last.Contains("готов отчёт") && Inbox.Count(x=>x.Subject==Alerts26.Subject)==1,
                "same day merges report");
            check(Act("favoriteRead",f.Changed),"read merged change");
            int originalDay=Day;
            Day=End26(p)-60;
            CheckFavorites26();string last=f.Last;
            CheckFavorites26();
            check(f.Unread && last.Contains("60 дней") && last==f.Last,"one 60-day reminder");
            Day=originalDay;
            check(Act("favoriteOptions",Alerts26.All),"restore preferences");
            f.Team=-1;
            CheckFavorites26();
            check(f.Last.Contains("перешёл"),"transfer");
            var free=Players.First(x=>x.Team<0 && !x.Retired && !x.Relief && x.Profile31!=null);
            check(Decision231.Local(this,Order.Local(this,"favorite",free.Id).With(confirm:true)).Ok,"free agent can be followed");
            Star26(free.Id).Team=p.Team;
            CheckFavorites26();
            check(Star26(free.Id).Last.Contains("свободным агентом"),"free agency");
            check(Act("favorite") && Watchlist.Contains(p.Id) && Star26(p.Id)==null,"unstar keeps interests");
            check(Act("favorite",flag:true) && Act("watch") && Star26(p.Id)==null && !Watchlist.Contains(p.Id),
                "removing interest clears star");
            var m=new ClubMessage{Day=Day-5,Subject="Предложение обмена",Sender="Клуб",Body="Обмен"};
            Inbox.Add(m);
            Reports.Add(new Report{PlayerId=p.Id,Author="Scout",ReadyDay=Day+5,StartedDay=Day});
            var tasks=Agenda26();
            check(tasks[0].Today && tasks.Any(t=>t.Mail==Inbox.IndexOf(m) && t.Today && !t.Notice) &&
                tasks.Any(t=>t.Route=="report" && t.Target==p.Id && t.Notice),"actual exchange deadline, upcoming job is informational");
            Resolve(m,"Отказаться");
            check(!Agenda26().Any(t=>t.Mail==Inbox.IndexOf(m)),"resolved decision leaves agenda");
            var loaded=old.ScoutTarget36(p.Id);
            var tracked=old.Star26(p.Id);
            tracked.Mask=Alerts26.All;tracked.Access=null;
            var compare=Saves.Read(path);
            compare.Star26(p.Id).Mask=Alerts26.All;compare.Star26(p.Id).Access=null;
            old.Agenda26();old.FavoriteView26(tracked);old.Agenda26();
            compare.Advance();
            old.Advance();
            check(tracked.Changed==old.Day && old.Inbox.Any(x=>x.Day==old.Day && x.Subject==Alerts26.Subject),"real day and digest");
            Saves.Write(old,path);
            var baseline=Path.Combine(root,"reference.xml");
            // The market issues random GUIDs even for identical AI offers. Match only new IDs,
            // by player and both clubs, leaving every term and the tested slot untouched.
            foreach(var bid in compare.InternationalBids85.Where(b=>b.Created==compare.Day))
            {
                var same=old.InternationalBids85.Single(b=>b.Created==bid.Created && b.Player==bid.Player &&
                    b.Buyer==bid.Buyer && b.Seller==bid.Seller);
                bid.Id=same.Id;
            }
            Saves.Write(compare,baseline);
            check(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(baseline)),"paired day matches after mapping new international bid IDs");
            check(Saves.Read(path).Star26(loaded.Id).Last==tracked.Last,"second save after advance");
        }

        internal static void Private26(string root)
        {
            // Local desks in one process. No listener, join, guest program or remote host.
            using(var pair=HockeyOffice.Session.Create(Path.Combine(root,"desk.hcoop"),2,false,CoopChecks.People(2),42191))
            {
                var c=pair.Model;
                var a=c.Room.Members.First(x=>x.Club==c.Club);
                var b=c.Room.Members.First(x=>x.Club!=c.Club);
                var p=c.Players.First(x=>x.Team==b.Club && x.Profile31!=null && !x.Retired && !x.Relief);
                var order=Order.Make(Projection.Personal(c,a,0),"favorite",p.Id).With(confirm:true);
                var people=new Participants231{Member=a};
                Manager26.Check(Rules23.Allowed(order,true,"act") && Decision231.Hosted(c,a,order,people,null).Ok,
                    "same favorite command in local shared career");
                c.Star26(p.Id).Last="private marker 26";
                var one=Projection.Personal(c,a,0);
                var two=Projection.Personal(c,b,0);
                Manager26.Check(one.Sport.Favorites26.Length==1 && two.Sport.Favorites26.Length==0 &&
                    !Wire.Json().Serialize(two).Contains("private marker 26") &&
                    !Wire.Json().Serialize(one.League).Contains("private marker 26") &&
                    !one.Sport.Favorites26[0].Info.Contains("Клубу разово"),"private desk and no guessed human price");
                a.Ready=true;
                var remove=Order.Make(one,"favorite",p.Id);
                Manager26.Check(!Decision231.Hosted(c,a,remove,people,null).Ok,"ready manager cannot change stars");
            }
        }
    }
}

namespace HockeyOffice
{
    internal partial class Office
    {
        void CheckDesk26(Action<Form,string> shot,bool quick)
        {
            Action<bool,string> check=Manager26.Check;
            pages.SelectedIndex=0;
            zoom.SelectedIndex=1;
            var p=game.Target26();
            Decide231(NewOrder231("watch",p,confirm:true));
            pages.SelectedTab=recruiting;
            Application.DoEvents();
            check(ShortlistPlayer==p && star26.Enabled,"interests: selected target");
            star26.PerformClick();
            check(game.Star26(p.Id)!=null && options26.Enabled,"star button");
            options26.PerformClick();Application.DoEvents();
            var dialog=Desks.Single(d=>d.Name=="Alerts26");
            var boxes=Descendants14(dialog).OfType<CheckBox>().ToArray();
            check(boxes.Length==6 && boxes.All(b=>b.Checked),"all notification types");
            boxes.Single(b=>b.Text==Alerts26.Names[2]).Checked=false;
            shot(dialog,"settings26");
            dialog.AcceptButton.PerformClick();Application.DoEvents();
            check(Saves.Read(activeSave).Star26(p.Id).Mask==(Alerts26.All ^ Alerts26.Report),"per-player preferences persist");
            var others=game.Players.Where(x=>x.Team>0 && x.Team!=game.Club && x.Team!=p.Team &&
                x.Profile31!=null && !x.Retired && !x.InSystem && !x.Relief && !x.JuniorRights).Take(2).ToArray();
            foreach(var other in others)Star26(other);
            var f=game.Star26(p.Id);
            f.Price+=Math.Max(8,f.Price/4);
            game.CheckFavorites26();
            var exchange=new ClubMessage{Day=game.Day,Subject="Предложение обмена",Sender=Hockey.Clubs[p.Team],
                Body="Клуб предложил обмен.",PlayerId=SelectedFrom(roster).Id,OfferedId=p.Id};
            game.Inbox.Add(exchange);
            game.Reports.Add(new Report{PlayerId=others[0].Id,ReadyDay=game.Day+3,StartedDay=game.Day,Span=5,Author="Скаут"});
            RefreshAll(null);
            pages.SelectedIndex=0;
            Application.DoEvents();
            check(desk28.Tasks[0].Visible && ((AgendaItem26)desk28.Tasks[0].Tag).Mail==game.Inbox.IndexOf(exchange),"home shows exchange");
            desk28.All.PerformClick();Application.DoEvents();
            var desk=Desks.Single(d=>d.Name=="Agenda26");
            var rows=Descendants14(desk).OfType<ListView>().Single();
            check(rows.Items.Count>=3 && rows.Items[0].Selected,"task details list");
            shot(desk,"agenda26");
            rows.Items.Cast<ListViewItem>().Single(x=>((AgendaItem26)x.Tag).Route=="report").Selected=true;
            desk.AcceptButton.PerformClick();Application.DoEvents();
            var hub=Desks.Single(d=>d.Name=="ScoutHubV2");
            check(Descendants14(hub).OfType<ListView>().Any(l=>l.Visible && l.SelectedItems.Count==1 &&
                l.SelectedItems[0].Tag==others[0]),"task selects exact scouting job");
            hub.Close();
            for(int i=1;i<=(quick?1:3);i++)
            {
                zoom.SelectedIndex=i;
                ClientSize=i==1?new System.Drawing.Size(1040,690):new System.Drawing.Size(1000,540);
                pages.SelectedIndex=0;ScaleWorkspace();Application.DoEvents();
                check(desk28.Tasks.All(b=>b.Top>desk28.All.Bottom && b.Right<desk28.Mail[0].Left &&
                    b.Bottom<=desk28.ClientSize.Height),"agenda bounds "+i);
                shot(this,"tasks26-"+i);
                pages.SelectedTab=recruiting;
                shortlistMode.SelectedIndex=2;
                shortlist.Items.Cast<ListViewItem>().Single(x=>x.Tag==p).Selected=true;
                check(ShortlistPlayer==p && read26.Enabled && reportBody.Text.Contains("компенсация снизилась") &&
                    shortlist.Items.Count==3 && star26.Right<options26.Left && options26.Right<read26.Left &&
                    read26.Right+pages.Left<viewport.ClientSize.Width && reportBody.Right+pages.Left<viewport.ClientSize.Width &&
                    reportBody.Left>shortlist.Right && nameFilter.Width>60,"favorites bounds and details "+i);
                shot(this,"favorites26-"+i);
            }
            zoom.SelectedIndex=1;
            pages.SelectedIndex=0;
            desk28.Tasks[0].PerformClick();Application.DoEvents();
            check(pages.SelectedTab==inbox && SelectedLetter==exchange,"home selects exact letter");
            decline.PerformClick();Application.DoEvents();
            check(!game.Agenda26().Any(t=>t.Mail==game.Inbox.IndexOf(exchange)),"answer clears task");
            ShowStars26();Application.DoEvents();
            check(shortlistMode.SelectedIndex==3 && ShortlistPlayer==p && shortlist.Items.Count==1,"changes filter");
            read26.PerformClick();
            check(shortlist.Items.Count==0 && !f.Unread,"acknowledge removes only change");
            shortlistMode.SelectedIndex=2;
            shortlist.Items.Cast<ListViewItem>().Single(x=>x.Tag==p).Selected=true;
            star26.PerformClick();
            check(game.Star26(p.Id)==null && game.Watchlist.Contains(p.Id),"unstar keeps the player");
            pages.SelectedIndex=0;
        }
    }
}
