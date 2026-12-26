using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Check62
    {
        internal static void Verify(bool pass,string message)
        {
            if(!pass) throw new Exception(message);
            Console.WriteLine("OK "+message);
        }

        [STAThread] public static int Main(string[] args)
        {
            try
            {
                string dir=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                string which=args.Length>1 ? args[1] : "all";
                if(which=="ui")
                {
                    Application.EnableVisualStyles();
                    string session=Guid.NewGuid().ToString("N");
                    using(var app=new Office(t=>Path.Combine(dir,session+"-desk-"+t+".xml")))
                    {
                        app.Show();
                        Application.DoEvents();
                        app.MailUi62(dir);
                        app.Close();
                    }
                    return 0;
                }
                var c=Career.New(1,42191);
                if(which=="all" || which=="day")
                {
                    var path=Path.Combine(dir,"legacy.xml");
                    if(File.Exists(path)) c=Saves.Read(path);
                    Verify(c.Offices62.Count==0,"A1 compatible start without manager state");
                    c.Advance();
                    Verify(c.Offices62.Count(x=>x.Team!=c.Club && x.Since>=0)==Hockey.Clubs.Length-1,"one live career day");
                    Console.WriteLine(string.Join(" / ",c.Offices62.Where(a=>a.Team!=c.Club).GroupBy(a=>a.Course).Select(g=>g.Key+"="+g.Count())));
                    string save=Path.Combine(dir,"g62.xml");
                    Saves.Write(c,save);
                    var back=Saves.Read(save);
                    Verify(back.Office62(0).Manager.Trade==c.Office62(0).Manager.Trade &&
                        back.Office62(0).Reason==c.Office62(0).Reason && back.Office62(0).Review==c.Day,
                        "manager, strategy and review date restored");
                    var outside=back.Players.First(p=>p.Team==2);
                    outside.Known=true;
                    var first=back.Rank419(outside,0);
                    outside.Ceiling=99;
                    var second=back.Rank419(outside,0);
                    outside.Ceiling=1;
                    Verify(first==second && second==back.Rank419(outside,0) &&
                        back.Sporting418(outside,0).VisiblePotential=="Неизвестен","AI ignores hidden potential");
                }
                if(which=="all" || which=="trade") Career.New(1,42191).TradeTest62();
                if(which=="all" || which=="market") Career.New(1,42191).MarketTest62();
                if(which=="all" || which=="money") Career.New(1,42191).MoneyTest62();
                if(which=="all" || which=="staff") Career.New(1,42191).StaffTest62();
                if(which=="all" || which=="mail") c.MailTest62();
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }

    public partial class Career
    {
        internal void MarketTest62()
        {
            int t=4;
            Cash[t]+=600;
            var injury=Players.Where(p=>p.Team==t && Keeper42(p)).OrderByDescending(p=>p.Overall).First();
            injury.ReturnDay=Day+42;
            var s=SnapshotFor62(t);
            Revisit62(s);
            var plan=Office62(t);
            Check62.Verify(plan.Course==Direction62.Cup && s.Horizon.Length==3 && s.Horizon[2].Year==2028,
                Hockey.Clubs[t]+" · претендент, травма "+injury.Name+" на 42 дня");
            var chosen=Choose62(s);
            Console.WriteLine(Decisions62.Last());
            Check62.Verify(chosen.Add!=null && Keeper42(chosen.Add) && Execute62(t,chosen),"goalie reinforcement");
            Check62.Verify(Limits41(t,registered:true).Cap<=SalaryCap*Million41 && !ContractPolicy42.Bonuses,"cap respected, no bonus");
            Day=36;
            var current=SnapshotFor62(t);
            current.Balance=-50;
            Revisit62(current);
            Check62.Verify(plan.Course==Direction62.Cup && plan.Pending==Direction62.Recovery,"one bad review does not change direction");
            Check62.Verify(Extend62(current),"early extension");
            Console.WriteLine(Decisions62.Last());
        }

        internal void MoneyTest62()
        {
            int t=16;
            var s=SnapshotFor62(t);
            Revisit62(s);
            var a=Office62(t);
            Console.WriteLine("team="+Hockey.Clubs[t]+" age="+s.Age+" expiring="+s.Expiring+" target="+s.Target+" "+a.Course);
            Check62.Verify(a.Course==Direction62.Rebuild,"rebuilding");
            var veteran=ListAsset62(s);
            Check62.Verify(veteran!=null && veteran.AgeIn(SeasonYear)>=30 && ListedByAi62(veteran),
                "ветеран на рынке · "+veteran?.Name+" · "+veteran?.AgeIn(SeasonYear)+" г.");
            Console.WriteLine(Decisions62.Last());
            int poor=9;
            Accounts[poor].Debt=450*Million41;
            var cash=SnapshotFor62(poor);
            Revisit62(cash);
            Check62.Verify(Office62(poor).Course==Direction62.Recovery,"recovery from debt");
            var d=StaffDeals.First(x=>x.Club==poor && x.Role==4);
            d.Until=Day; d.Salary=9;
            var before=Money(poor);
            Assistant62(cash,4,true);
            Check62.Verify(!StaffDeals.Contains(d) && Money(poor)==before && StaffValue(4,poor)==d.Previous,
                Hockey.Clubs[poor]+" · не продлён истёкший договор на 9 млн, штатный специалист");
            Console.WriteLine(Decisions62.Last());
        }

        internal void TradeTest62()
        {
            int t=4, seller=16;
            Cash[t]+=600;
            var selling=SnapshotFor62(seller);
            Revisit62(selling);
            var veteran=ListAsset62(selling);
            foreach(var p in Players.Where(p=>p.Team==t && Keeper42(p))) p.ReturnDay=Day+42;
            foreach(var p in Farm.Where(p=>p.Team==t && Keeper42(p))) p.WaiverUntil=Day+3;
            var buyer=SnapshotFor62(t);
            Revisit62(buyer);
            var choice=Choose62(buyer);
            Console.WriteLine(string.Join(Environment.NewLine,Decisions62));
            long before=Money(t)+Money(seller);
            int count=Transactions41.Count;
            Check62.Verify(choice.Add==veteran && Execute62(t,choice),"deal with rebuilding club");
            Check62.Verify(veteran.Team==t && Transactions41.Count==count+1 &&
                Transactions41.Last().Actor=="ИИ" && before==Money(t)+Money(seller) &&
                !ListedByAi62(veteran) && Cooling41(veteran),"single settlement, fee, listing and cooldown");
        }

        internal void StaffTest62()
        {
            int t=4;
            Cash[t]+=600;
            var s=SnapshotFor62(t);
            var a=Office62(t);
            Revisit62(s);
            var old=HeadName(t);
            s.Games=6; s.Points=1; s.Rank=22;
            Check62.Verify(!HeadReview62(s,true) && old==HeadName(t),"retain after six games");
            s.Games=24; s.Points=10; s.Trend=-.3;
            a.Year=SeasonYear;
            Check62.Verify(!HeadReview62(s,true) && a.Warnings==1,"first sustained miss");
            a.Games=s.Games; s.Games=35; s.Points=13;
            Day+=21;
            var start=Money(t);
            decimal exit=Severance62(StaffDeals.Single(x=>x.Club==t && x.Role==0));
            bool fired=HeadReview62(s,true);
            Console.WriteLine(Decisions62.Last());
            var deal=StaffDeals.Single(x=>x.Club==t && x.Role==0);
            Check62.Verify(fired && deal.Name!=old && start-Money(t)==(deal.Salary+exit)*Million41,
                Hockey.Clubs[t]+" · "+old+" → "+deal.Name+" · контракт "+deal.Salary+" млн + компенсация "+exit+" млн");
        }

        internal void MailTest62()
        {
            Day=3;
            foreach(var p in Players.Where(p=>p.Team==Club && p.Position=="Защитник").Take(3)) p.ReturnDay=Day+40;
            CoachMail62();
            var m=Inbox.Last(IsRequest62);
            Respond(m,Answers62[1]);
            int count=Inbox.Count;
            Day+=13; CoachMail62();
            Check62.Verify(Inbox.Count==count,"quiet during deferral");
            Day++; CoachMail62();
            Check62.Verify(Inbox.Count==count+1,"still relevant after 14 days");
            Respond(Inbox.Last(),Answers62[2]);
            Check62.Verify(Dialogue62()<0 && !string.IsNullOrEmpty(Inbox.Last().Resolution),"decline affects dialogue");
        }
    }

    internal partial class Office
    {
        internal void MailUi62(string dir)
        {
            game.Day=3;
            foreach(var p in game.Players.Where(x=>x.Team==game.Club && x.Position=="Защитник").Take(3)) p.ReturnDay=37;
            game.CoachMail62();
            var letter=game.Inbox.Last(game.IsRequest62);
            pages.SelectedTab=inbox;
            RefreshAll(null);
            var item=letters.Items.Cast<ListViewItem>().First(x=>x.Tag==letter);
            item.Selected=true;
            ShowLetter();
            Application.DoEvents();
            Check62.Verify(response.Visible && response.Items.Count==3,"inbox options");
            foreach(int width in new[]{1100,1380})
            {
                zoom.SelectedIndex=width==1100 ? 1 : 2;
                ClientSize=new Size(width,width==1100?800:950);
                Application.DoEvents();
                using(var bitmap=new Bitmap(Width,Height))
                {
                    DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));
                    bitmap.Save(Path.Combine(dir,"inbox-"+width+".png"));
                }
            }
            answer.PerformClick();
            Check62.Verify(letter.Resolution!=null && game.Office62(game.Club).Dialogue==2,"accept in WinForms");
        }
    }
}
