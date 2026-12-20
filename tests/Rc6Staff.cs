using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Rc6Staff
    {
        internal static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static Career Fresh(string author)
        {
            var c=Career.NewOffice31(0,4206,true);
            CoachFixture64.Prepare(c,author=="finance"?"quiet":author);
            if(author=="finance")FinanceFixture64.Prepare(c);
            return c;
        }
        static ClubMessage Active(Career c)=>c.Inbox.Single(m=>m.Staff64!=null && string.IsNullOrEmpty(m.Resolution));
        static string Key(Career c,ClubMessage m)=>Projection.LetterKey23(m,c.Inbox.IndexOf(m));
        static void Single(string author)
        {
            var c=Fresh(author);
            var cash=c.Money(c.Club);
            var players=c.Players.Select(x=>x.Id+"/"+x.Team+"/"+x.Wage).ToArray();
            c.CoachMail62();
            var m=Active(c);
            Check(m.Staff64.Author==author && m.Body.Contains(c.DateOf(m.Staff64.Until)),author+" · "+m.Sender+" · "+m.Subject);
            Console.WriteLine(m.Body);
            var key=Key(c,m);
            var quote=Decision231.Estimate(c,Order.Local(c,"brief64",key));
            Check(quote.Result.Ok && quote.Briefs64.Length==1 && quote.Briefs64[0].Options.Count<=3 &&
                quote.Briefs64[0].Options.All(x=>!String.IsNullOrEmpty(x.Detail) && !String.IsNullOrEmpty(x.Label)),author+" · consultation");
            c.CoachMail62();
            Check(Active(c)==m && c.Money(c.Club)==cash && players.SequenceEqual(c.Players.Select(x=>x.Id+"/"+x.Team+"/"+x.Wage)) &&
                !c.AgentOffers.Any() && !c.InternationalBids85.Any(),author+" · single chain, no automatic action");
            if(author=="head")
            {
                var old=c.Cash[c.Club]; c.Cash[c.Club]=0;
                var refreshed=Decision231.Estimate(c,Order.Local(c,"brief64",key));
                Check(refreshed.Result.Ok && refreshed.Briefs64[0].Body!=quote.Briefs64[0].Body,"recompute budget on opening");
                c.Cash[c.Club]=old;
                var wait=Order.Local(c,"reply",key).With(1);
                Check(Decision231.Local(c,wait).Ok && Decision231.Local(c,wait).Repeat,"defer once");
                c.Day+=6;c.CoachMail62();
                Check(m.Resolution!=null,"quiet during deferral");
                c.Day++;c.CoachMail62();
                Check(Active(c)==m && Projection.Replies23(m).Length==2,"recheck after seven days");
                Check(!Decision231.Local(c,Order.Local(c,"reply",key)).Ok,"obsolete reply denied");
                CoachFixture64.Prepare(c,"quiet");
                Check(!Decision231.Estimate(c,Order.Local(c,"brief64",Key(c,m))).Result.Ok,"solved problem unavailable immediately");
                c.CoachMail62();
                Check(m.Resolution!=null,"solved thread closed");
            }
            else if(author=="finance")
            {
                c.StaffDeals.RemoveAll(x=>x.Club==c.Club && x.Role==5);
                c.CoachMail62();
                Check(m.Resolution?.Contains("сменился")==true && c.FinanceSignal64()==null,"adviser left");
            }
            else
            {
                c.Day=m.Staff64.Until+1;c.CoachMail62();
                Check(m.Resolution?.Contains("истёк")==true && !Decision231.Estimate(c,Order.Local(c,"brief64",key)).Result.Ok,
                    "expired "+author);
            }
        }

        static void Frequency()
        {
            var c=Fresh("pp");
            c.CoachMail62();
            int first=c.Day;
            Check(Active(c).Staff64.Author=="pp","assistant initiates");
            c.Games.Clear();
            FinanceFixture64.Prepare(c);
            c.Day=first+34;c.CoachMail62();
            Check(!c.Inbox.Any(x=>x.Staff64?.Author=="finance"),"shared 35-day specialist cap");
            c.Day++;c.CoachMail62();
            var m=Active(c);
            Check(m.Staff64.Author=="finance","finance eligible after group pause");
            var oldCash=c.Money(c.Club);
            Check(Decision231.Local(c,Order.Local(c,"reply",Key(c,m))).Ok && oldCash==c.Money(c.Club),"support never spends money");
            CoachFixture64.Prepare(c,"head");
            c.Day+=9;c.CoachMail62();
            Check(!c.Inbox.Any(x=>x.Staff64?.Author=="head"),"10 days between any two unsolicited notices");
            c.Day++;c.CoachMail62();
            Check(Active(c).Staff64.Author=="head","head is independent of specialist pool");
            c.Day=first+35+89;
            c.Cash[c.Club]=c.Accounts[c.Club].LastCash=1;
            c.CoachMail62();
            Check(m.Resolution!=null && m.Staff64.Reviewed>0,"finance cooldown and cash review");
        }

        static void Shared(string root)
        {
            var people=CoopChecks.People(3);
            people[1].Club=NhlRules82.Team("CHI");people[2].Club=Registry7.Lower.First();
            var path=Path.Combine(root,"staff.hcoop");
            Order reply;
            using(var s=Session.Create(path,3,false,people,4206))
            {
                var a=s.Enter(0,people[0].Pin);var b=s.Enter(1,people[1].Pin);var d=s.Enter(2,people[2].Pin);
                var c=s.Model;
                CoachFixture64.Prepare(c,"head");
                c.CoachMail62();
                var m=Active(c);
                var mine=CoopChecks.See(s,a);
                var mail=mine.Mail.Single(x=>x.Staff64);
                var json=Wire.Json();
                Check(!s.Lan && !json.Serialize(Projection.Public(c)).Contains(m.Subject) &&
                    !CoopChecks.See(s,b).Mail.Any(x=>x.Staff64) && !CoopChecks.See(s,d).Mail.Any(x=>x.Staff64),"three private mailboxes");
                var o=Order.Make(mine,"brief64",mail.Key23);
                var q=DeskCommands231.Request(o,true);
                var answer=s.Handle(a,q);
                Check(answer.Result.Ok && json.Deserialize<Response>(json.Serialize(answer)).Briefs64.Single().Author=="head","owner preview roundtrip");
                Check(!s.Handle(b,q).Result.Ok && !s.Handle(b,DeskCommands231.Request(CoopChecks.Act(s,b,"brief64",mail.Key23),true)).Result.Ok,
                    "cross-seat read denied");
                var urgent="Срок платежа";
                c.Receive("Финансовая комиссия",urgent,"Системное предупреждение",c.Day);
                reply=Order.Make(mine,"reply",mail.Key23).With(2);
                CoopChecks.Send(s,b,reply,false);
                CoopChecks.Send(s,a,reply);
                Check(CoopChecks.Send(s,a,reply).Repeat && m.Resolution!=null,"decline idempotent");
                c.Day+=3; c.CoachMail62();
                Check(c.Inbox.Count(x=>x.Staff64!=null)==1 && c.Inbox.Any(x=>x.Subject==urgent),"pause preserves urgent messages");
            }
            using(var s=Session.Load(path))
            {
                var a=s.Enter(0,people[0].Pin);
                var c=s.Model;
                Check(CoopChecks.Send(s,a,reply).Repeat,"receipt retained on reload");
                c.Day+=62;c.CoachMail62();
                var old=c.Inbox.Single(x=>x.Staff64?.Key=="depth-1");
                Check(old.Resolution!=null && c.Inbox.Count(x=>x.Staff64?.Key=="depth-1")==1,"no repeat after 60 days without material change");
                c.Players.First(x=>x.Team==c.Club && x.Position=="Нападающий").Profile31.Map="333000";
                c.CoachMail62();
                Check(Active(c)==old,"changed shortage updates same thread");
            }
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(root))throw new InvalidOperationException("Run in a temporary profile.");
            try
            {
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(!args.Contains("ui"))
                {
                    var quiet=Fresh("quiet");quiet.CoachMail62();
                    Check(!quiet.Inbox.Any(x=>x.Staff64!=null),"no issue, no unsolicited mail");
                    foreach(var author in new[]{"head","pp","pk","goalie","finance"}) Single(author);
                    Frequency();
                    Shared(root);
                }
                using(var f=new Office(i=>Path.Combine(root,"ui-"+i+".xml")){Opacity=0,ShowInTaskbar=false})
                {
                    f.Show();Application.DoEvents();f.StaffUiTest64();f.Close();
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void StaffUiTest64()
        {
            CoachFixture64.Prepare(game,"head");
            game.CoachMail62();
            var m=game.Inbox.Single(x=>x.Staff64!=null);
            bool opened=false;
            pages.SelectedTab=inbox;
            RefreshAll(null);
            var row=letters.Items.Cast<ListViewItem>().Single(x=>x.Tag==m);
            letters.SelectedItems.Clear();row.Focused=row.Selected=true;row.EnsureVisible();
            Application.DoEvents();
            using(var timer=new Timer{Interval=80})
            {
                timer.Tick+=(s,e)=>{
                    var dlg=Application.OpenForms.OfType<StaffDesk64>().FirstOrDefault();
                    if(dlg==null)return;
                    timer.Stop();
                    var button=dlg.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<FlowLayoutPanel>()
                        .SelectMany(panel=>panel.Controls.OfType<Button>()).FirstOrDefault(b=>b.Text.Contains("звенья") && b.Visible);
                    opened=button!=null;
                    if(opened)button.PerformClick();else dlg.Close();
                };
                timer.Start();
                Rc6Staff.Check(SelectedLetter==m && answer.Text=="Обсудить","mail action enabled");
                answer.PerformClick();
            }
            Rc6Staff.Check(opened && pages.SelectedTab==tactics && m.Resolution==null,"mail → discussion → lines without accepting");
        }
    }
}
