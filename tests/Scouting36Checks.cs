using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Text;
using System.Reflection;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One test slot, synthetic morning calls and one in-process pair of managers.
    // No simulation, transport, sockets, user profile or installed save paths.
    internal static class Scouting36Checks
    {
        internal static void Verify(bool ok,string label)
        {
            if(!ok)throw new InvalidDataException(label);
            Console.WriteLine("PASS "+label);
        }
        internal static int Spread(CardInfo card)
        {
            return card.Skills.Values.Sum(x=>{
                var band=SkillGuideV2.Band(x);
                if(band==null || band[0]>=band[1])throw new InvalidDataException("Foreign skill: "+x);
                return band[1]-band[0];
            });
        }
        internal static void Estimated(Career c,Player p)
        {
            var v=c.View31(p);
            Verify(v.Skills.Count==Skills31.For(p.Position=="Вратарь").Length &&
                PrivacyDesk9Test.Exact(v,p) && v.Positions.Count==6 && c.Rating36(p)==p.Overall.ToString() &&
                c.Potential(p)!=p.Ceiling.ToString(),"own profile "+v.Skills.Count);
        }
        static void Shared(string path)
        {
            var managers=CoopChecks.People(2);
            managers[1].Club=NhlRules82.Team("DAL");
            using(var room=Session.Create(path,2,false,managers,3572))
            {
                var a=room.Enter(0,managers[0].Pin);
                var b=room.Enter(1,managers[1].Pin);
                var c=room.Model;
                var home=CoopChecks.See(room,a);
                var away=CoopChecks.See(room,b);
                var p=c.Players.First(x=>x.Team==home.Club && x.Position=="Нападающий" && !x.InSystem && !x.Relief);
                var visible=away.League.Players.Single(x=>x.Id==p.Id);
                var band=SkillGuideV2.Band(visible.RatingText36);
                Verify(!room.Lan && band!=null && band[1]>band[0] && visible.Wage==0 &&
                    visible.Rating==(band[0]+band[1])/2 && Projection.Public(c).Players.All(x=>x.Rating==0),"guest public ratings");
                var json=Wire.Json().Serialize(away);
                Verify(Encoding.UTF8.GetByteCount(json)<Wire.Limit &&
                    !new[]{"Profile31","Origin341","Adjusted1000","NhlPayBook82","Ceiling","RatingId","August82","AiScouts36","Scan31"}.Any(json.Contains),
                    "private data excluded, overview bytes="+Encoding.UTF8.GetByteCount(json));
                var card=room.Handle(b,new Query{Kind="card",Target=p.Id}).Card;
                Verify(card!=null && card.Focus==null && Spread(card)>0 && card.Options36.Any(x=>x.Deep && x.Issue==null),
                    "guest gets assignment preview, no private skills");
                var junior=c.Youth41.First(x=>!x.Retired && x.Position!="Вратарь" && x.Team!=away.Club && x.Profile31!=null);
                var prospect=room.Handle(b,new Query{Kind="card",Target=junior.Id}).Card;
                var first=room.Handle(b,new Query{Kind="compare",Target=p.Id}).Comparison;
                var pair=room.Handle(b,new Query{Kind="compareList36",Target=p.Id,Candidate36=junior.Id}).Comparison;
                Verify(first.Length==1 && pair.Length==2 && pair[1].Id==junior.Id && Spread(prospect)>0 &&
                    pair.All(x=>Spread(x)>0 && x.Focus==null),"only requested cards, private junior comparison");
                var offer=card.Options36.First(x=>x.Deep && x.Issue==null);
                var o=Order.Make(away,"scoutDeep",p.Id).With(offer.Index);
                int budget=c.Cash[away.Club],hostBudget=c.Cash[home.Club];
                var spoof=room.Handle(a,DeskCommands231.Request(o));
                Verify(!spoof.Result.Ok && c.Cash[away.Club]==budget,"wrong authority rejected");
                var applied=room.Handle(b,DeskCommands231.Request(o));
                var again=room.Handle(b,DeskCommands231.Request(o));
                Verify(applied.Result.Ok && again.Result.Repeat && c.Cash[away.Club]==budget-1 &&
                    c.Cash[home.Club]==hostBudget && c.Club==home.Club,"one charge despite replay, USD office");
                var x1=CoopChecks.See(room,a);
                var x2=CoopChecks.See(room,b);
                Verify(!x1.Sport.Reports.Any(x=>x.Player==p.Id) &&
                    x2.Sport.Reports.Count(x=>x.Player==p.Id && x.Deep)==1 &&
                    x1.Staff36.All(x=>!x.Hired || !x2.Staff36[x.Index].Hired),"private queue and distinct staff");
                var hire=Order.Make(x1,"hire").With(x2.Staff36.First(x=>x.Hired).Index);
                Verify(!room.Handle(a,DeskCommands231.Request(hire)).Result.Ok && c.Cash[home.Club]==hostBudget,
                    "cannot hire a rival manager's scout");
                var watch=Order.Make(CoopChecks.See(room,b),"watch",junior.Id).With(confirm:true);
                Verify(room.Handle(b,DeskCommands231.Request(watch)).Result.Ok,"watch at guest desk");
                var watchGuest=room.Handle(b,new Query{Kind="compare",Target=p.Id}).WatchColumns36;
                var watchHost=room.Handle(a,new Query{Kind="compare",Target=p.Id}).WatchColumns36;
                Verify(watchHost.Length==0 && watchGuest.Length==1 && watchGuest[0].Card.Id==junior.Id &&
                    Spread(watchGuest[0].Card)>0,"watch comparison visible to the requesting desk only");
                c.AsManager(away.Club,()=>{c.Day=offer.Due;c.ScoutMorning36();});
                var theirCard=Projection.Card(c,c.Room.Members.Single(x=>x.Club==away.Club),p.Id);
                var ownCard=Projection.Card(c,c.Room.Members.Single(x=>x.Club==home.Club),p.Id);
                Verify(theirCard.Reports23?.Length>0 && Spread(theirCard)<Spread(card) &&
                    ownCard.Reports23==null && PrivacyDesk9Test.Exact(ownCard,p) && ownCard.Options36!=null,
                    "private completed report, exact owner view");
            }
        }

        [STAThread] public static int Main(string[] args)
        {
            try
            {
                var outDir=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
                var scratch=Directory.CreateDirectory(Path.Combine(outDir,Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",scratch);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(!args.Contains("shared"))
                using(var window=new Office(i=>Path.Combine(scratch,"slot-"+i+".xml")))
                {
                    window.Show(); Application.DoEvents();
                    window.Check36(outDir,scratch);
                    window.Close();
                }
                if(!args.Contains("solo"))Shared(Path.Combine(scratch,"offline.hcoop"));
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void Check36(string dir,string scratch)
        {
            Action<bool,string> check=Scouting36Checks.Verify;
            void Shot(Form f,string file)
            {
                f.BringToFront();Application.DoEvents();
                ScoutingV2Smoke.Capture(f,Path.Combine(dir,"G36-"+file+".png"));
            }
            var c=game;
            var ours=c.Players.Where(x=>x.Team==c.Club && !x.InSystem && !x.Relief);
            var own=ours.Where(x=>x.Position=="Нападающий").OrderByDescending(x=>x.Overall).First();
            var goalie=ours.First(x=>x.Position=="Вратарь");
            Scouting36Checks.Estimated(c,own);
            Scouting36Checks.Estimated(c,goalie);
            var market=ScoutProfile.Market;
            int starter=Array.FindIndex(market,s=>c.EmployedThrough(s)>c.Day);
            Answer Do(string name,int index,Player player=null)=>Decision231.Local(c,Order.Local(c,name,player?.Id).With(index));
            var other=c.Players.Where(x=>x.Team>=0 && x.Team!=c.Club && !x.Retired && !x.InSystem && !x.Relief &&
                !Nhl82.Is(x.Team) && x.Position=="Нападающий" && x.Profile31!=null)
                .OrderByDescending(x=>x.Overall).First(x=>c.AssignmentIssue(x,market[starter])==null);
            var past=Projection.Seasons51(c,other);
            check(past.Any(x=>x.Year<2026 && !String.IsNullOrEmpty(x.League) && !String.IsNullOrEmpty(x.Stage)),
                "History51 "+past.Length+" rows");
            string beforeBand=c.Rating36(other);
            int before=Scouting36Checks.Spread(c.View31(other));
            Console.OutputEncoding=Encoding.UTF8;
            int money=c.Cash[c.Club],log=c.Accounts[c.Club].Journal.Count;
            check(Do("scoutRenew",starter).Ok && !Do("scoutRenew",starter).Ok &&
                c.Cash[c.Club]==money-market[starter].Price && c.Accounts[c.Club].Journal.Count==log+1,"annual renewal once");
            check(c.AssignmentIssue(own,market[starter])==null && !Do("scout",market.Length,other).Ok,"own scout allowed, invalid index rejected");
            var list=roster;
            var row=list.Items.Cast<ListViewItem>().First(x=>x.Tag is Player);
            row.EnsureVisible(); Application.DoEvents();
            var hit=new Point(120,row.Bounds.Top+row.Bounds.Height/2);
            typeof(Control).GetMethod("OnMouseUp",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(list,
                new object[]{new MouseEventArgs(MouseButtons.Right,1,hit.X,hit.Y,0)});
            Application.DoEvents();
            check(currentActions42!=null && currentActions42.Visible && (string)currentActions42.Tag==RowId42(row.Tag) &&
                currentActions42.Items.Count>=4,"context menu hit ID");
            var popup=currentActions42;
            using(var frame=new Bitmap(Width,Height))
            using(var overlay=new Bitmap(popup.Width,popup.Height))
            {
                DrawToBitmap(frame,new Rectangle(Point.Empty,frame.Size));
                popup.DrawToBitmap(overlay,new Rectangle(Point.Empty,overlay.Size));
                using(var g=Graphics.FromImage(frame))
                    g.DrawImageUnscaled(overlay,popup.Left-Left,popup.Top-Top);
                frame.Save(Path.Combine(dir,"G36-Menu.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            popup.Close();
            Application.DoEvents();
            typeof(Control).GetMethod("OnMouseUp",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(list,
                new object[]{new MouseEventArgs(MouseButtons.Left,1,hit.X,hit.Y,0)});
            Application.DoEvents();
            check(!Desks.Any(x=>x.Name=="PlayerProfile36"),"left click selects only");
            row.Selected=true;
            DoubleClickRow(list);
            check(Desks.Any(x=>x.Name=="PlayerProfile36" && (string)x.Tag==RowId42(row.Tag)),"double click profile");
            CloseDesks();
            foreach(var candidate in c.Players.Where(x=>x.Team>=0 && x.Team!=c.Club && x.Position==own.Position &&
                !x.Relief && !x.InSystem && !x.Retired && x.Profile31!=null).OrderByDescending(x=>x.Overall).Take(4))
                check(Decision231.Local(c,Order.Local(c,"watch",candidate.Id).With(confirm:true)).Ok,"watch shortlist");
            OpenAttributes(own);
            var skills=Desks.OfType<SkillWindow31>().Last();
            var original=skills.Size;
            skills.Size=new Size(Math.Min(1180,skills.Width),Math.Min(665,skills.Height));
            Application.DoEvents();
            check(skills.Controls.OfType<TabControl>().Single().ClientSize.Height>220,"short screen scroll area");
            skills.Size=original;
            Shot(skills,"Skills");
            var tabs=skills.Controls.OfType<TabControl>().Single();
            var board=(ListView)skills.Controls.Find("WatchComparison36",true).Single();
            tabs.SelectedTab=(TabPage)board.Parent;
            check(board.Columns.Count==6 && board.Items.Count==5+Skills31.For(false).Length,"four watched players + current, role and 24 skills");
            Shot(skills,"Watch");tabs.SelectedIndex=0;
            skills.Compare(other.Id);
            check(skills.Detail.Columns[3].Text==other.Name,"lazy comparison");
            Shot(skills,"Comparison");
            OpenAttributes(goalie); Shot(Desks.OfType<SkillWindow31>().Last(),"Goalie");
            OpenProfile(other);
            var profile=Desks.Single(x=>x.Name=="PlayerProfile36" && (string)x.Tag==other.Id);
            Shot(profile,"Profile");
            ((Button)profile.Controls.Find("ProfileScout36",true).Single()).PerformClick();
            Application.DoEvents();
            var picker=Desks.Single(x=>x.Name=="ScoutPickerV2");
            Shot(picker,"Assign");
            var button=(Button)picker.Controls.Find("AssignV2",true).Single();
            button.PerformClick();Application.DoEvents();
            var one=c.PendingV2(other);
            check(one!=null && one.Author==market[starter].Name && !one.Deep36 && one.Cost36==0,"assignment through profile");
            money=c.Cash[c.Club]; log=c.Accounts[c.Club].Journal.Count;
            check(Do("hire",2).Ok && !Do("hire",2).Ok && c.Cash[c.Club]==money-market[2].Price &&
                c.Accounts[c.Club].Journal.Count==log+1 && c.Accounts[c.Club].Journal.Last().StaffCost==market[2].Price*1000000L,"salary ledger once");
            var target=c.Players.First(x=>Nhl82.Is(x.Team) && !x.Retired && !x.InSystem && !x.Relief && x.Profile31!=null);
            var junior=c.Youth41.First(x=>x.Team!=c.Club && !x.Retired && x.Profile31!=null);
            check(Do("watch",0,junior).Ok==false && Decision231.Local(c,Order.Local(c,"watch",junior.Id).With(confirm:true)).Ok &&
                c.Watchlist.Contains(junior.Id),"junior watch");
            check(Do("scout",starter,junior).Ok && c.PendingV2(junior).StartedDay==one.ReadyDay &&
                Do("scout",2,target).Ok && c.PendingV2(target).StartedDay==c.Day &&
                !Do("scoutDeep",2,other).Ok && !Do("scoutFire",starter).Ok,"queue, simultaneous work and no duplicate");
            check(Do("hire",1).Ok && Do("hire",4).Ok && Do("hire",5).Ok && !Do("hire",6).Ok,"five staff limit");
            OpenScoutHubV2(); var hub=Desks.Single(x=>x.Name=="ScoutHubV2");
            Shot(hub,"Market");OpenScoutTab36(1);Shot(hub,"Work");
            OpenScoutTab36(0);ScoutLayoutV2.Zoom(hub,1.25f);Application.DoEvents();
            Shot(hub,"Market125");
            check(hub.Controls.Find("SpecialistsV2",true).Single().ClientSize.Height>=150,"125% market layout");
            check(Do("scoutFire",5).Ok && !Do("scoutFire",5).Ok,"dismissal");
            CloseDesks();
            foreach(var r in c.Reports.Where(x=>x.ReadyDay>c.Day).OrderBy(x=>x.ReadyDay).ToArray())c.CompleteScoutV2(r);
            string afterBand=c.Rating36(other);
            int after=Scouting36Checks.Spread(c.View31(other));
            check(after<before && one.Scan31!=null && c.Inbox.Any(x=>x.PlayerId==other.Id && x.Subject=="Отчёт готов") &&
                !Do("scout",starter,other).Ok,"report improvement and fresh repeat guard "+before+" -> "+after);
            money=c.Cash[c.Club];
            check(Do("scoutDeep",2,other).Ok && !Do("scoutDeep",2,other).Ok && c.Cash[c.Club]==money-1,"deep charge once");
            c.CompleteScoutV2(c.PendingV2(other));
            int refined=Scouting36Checks.Spread(c.View31(other));
            Console.WriteLine("Overall: "+other.Name+" "+beforeBand+" -> "+afterBand+" -> "+c.Rating36(other));
            check(refined<after && !Do("scoutDeep",2,other).Ok && c.Cash[c.Club]==money-1,"refined "+after+" -> "+refined);
            OpenScoutReportV2(other);Shot(Desks.Single(x=>x.Name=="ScoutReportV2"),"Report");
            CloseDesks();
            c.ScoutAiDay36();
            check(c.AiScouts36.Any(x=>x.Scouts.Count>0 && x.Reports.Count>0) && c.AiScouts36.All(x=>x.Club!=c.Club),"AI staff and assignments");
            string saveFile=Path.Combine(scratch,"roundtrip.xml");
            Saves.Write(c,saveFile);var copy=Saves.Read(saveFile);var saved=copy.FindPro(other.Id);
            check(copy.View31(saved).Skills.SequenceEqual(c.View31(other).Skills) && copy.Cash[copy.Club]==c.Cash[c.Club] &&
                copy.Scouts.Count==c.Scouts.Count && copy.AiScouts36.Count==c.AiScouts36.Count &&
                copy.Potential(saved)==c.Potential(other) && copy.AssignmentIssue(saved,market[2],true)!=null,"save and stable replay");
            var desk=copy.AiScouts36.First(x=>x.Reports.Any());
            var assignment=desk.Reports.OrderBy(x=>x.ReadyDay).First();
            copy.Day=assignment.ReadyDay;
            copy.ScoutAiDay36();
            check(assignment.Scan31?.Club==desk.Club && copy.AiReport36(desk.Club,copy.FindPro(assignment.PlayerId))==assignment,
                "AI private report completed");
            var priorTeam=saved.Team;
            var priorForecast=copy.Potential(saved);
            saved.Team=copy.Club;
            Scouting36Checks.Estimated(copy,saved);
            check(copy.Potential(saved).Contains("Потенциал"),"acquisition opens club assessment");
            saved.Team=priorTeam;
            check(copy.Potential(saved)==priorForecast,"prior forecast restored on departure");
            copy.Day+=Career.ScoutExpiryV2;
            check(copy.View31(saved).Observed.Contains("устарело"),"stale warning at 60 days");
            copy.Day+=15;
            check(Scouting36Checks.Spread(copy.View31(saved))>refined,"stale observation widens by 75 days");
        }
    }
}
