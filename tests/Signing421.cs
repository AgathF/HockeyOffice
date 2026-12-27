using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.Signing421;

namespace HockeyOffice
{
    internal static class Signing421
    {
        internal static void Require(bool ok,string label)
        {
            if(!ok)throw new InvalidDataException(label);
            Console.WriteLine("PASS "+label);
        }

        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
            Console.OutputEncoding=System.Text.Encoding.UTF8;
            string root=Directory.CreateDirectory("artifacts/signing-"+Guid.NewGuid().ToString("N")).FullName;
            Console.WriteLine(root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            try
            {
                using(var window=new Office(i=>Path.Combine(root,i+".xml")){ShowInTaskbar=false,Opacity=0})
                {
                    window.Show();
                    Application.DoEvents();
                    window.SigningScreens421(root,args.Contains("photos"));
                    window.Close();
                }
                Career.SigningLimits421();
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void SigningScreens421(string root,bool photos)
        {
            void SaveView(Control control,string name)
            {
                Application.DoEvents();
                using(var b=new Bitmap(control.Width,control.Height))
                {
                    control.DrawToBitmap(b,new Rectangle(Point.Empty,control.Size));
                    b.Save(Path.Combine(root,name+".png"));
                }
            }
            int ska=Array.IndexOf(Hockey.Clubs,"СКА");
            if(game.Club!=ska)Activate(Career.NewOffice31(ska,42191,true),Path.Combine(root,"ska.xml"));
            int t=game.Club;
            long start=game.Money(t);
            var skater=game.FindPro("khl42070");
            var target=game.FindPro("nhl:8482982");
            var row=game.InternationalRow85(target,t);
            Require(!row.CanOffer && row.Wage==0 && row.Block36.Contains("250 млн ₽") &&
                row.Block36.Contains("Превышение"),target.Name+" · "+row.Block36);
            Require(Mammoth9.LoadHeadshot("../invalid")==null && Mammoth9.LoadHeadshot("nhl:../invalid")==null,
                "unknown keys cannot address other directories");
            pages.SelectedTab=market28;
            ClientSize=new Size(1580,940);
            Application.DoEvents();
            void SelectMarket(Player p)
            {
                var item=players.Items.Cast<ListViewItem>().First(x=>x.Tag==p);
                players.SelectedItems.Clear();
                item.Selected=true;
                item.EnsureVisible();
                Application.DoEvents();
            }
            SelectMarket(target);
            var portrait=marketCard.Controls.OfType<PlayerPortrait>().Single();
            Require((string)portrait.Tag==target.Id && (!photos || portrait.Image!=null) &&
                portrait.Left>card.Parent.Right && !send.Enabled && signingWarning.Visible &&
                signingWarning.Text.Contains(row.Block36),"right portrait and separate market refusal");
            SaveView(market28,"market");
            foreach(var scale in new[]{0,1,2,3})
            {
                ClientSize=new Size(1040,690);
                zoom.SelectedIndex=scale;
                Application.DoEvents();
                Require(portrait.Left>card.Parent.Right && portrait.Right<=marketCard.Width &&
                    portrait.Bottom<=marketCard.Height && signingWarning.Top==0 &&
                    !((Panel)terms.Parent).HorizontalScroll.Visible,"market zoom "+zoom.Text);
            }
            zoom.SelectedIndex=1;
            SaveView(market28,"small");
            var international=Projection.International85(game,t);
            using(var desk=new InternationalWindow85(t,international,(k,id)=>Order.Local(game,k,id),
                o=>throw new InvalidOperationException("unexpected order"),()=>international,target.Id))
            {
                desk.ShowInTaskbar=false;
                desk.Opacity=0;
                desk.Show();
                SaveView(desk,"international");
                var photo=(PlayerPortrait)desk.Controls.Find("InternationalPortrait",true).Single();
                var summary=desk.Controls.Find("InternationalDetails85",true).Single();
                Require((string)photo.Tag==target.Id && (!photos || photo.Image!=null) &&
                    photo.Left>=summary.Right && summary.Text.Contains(row.Block36),"international portrait and reason");
                desk.Close();
            }
            OpenProfile(skater);
            var form=Desks.Single(x=>x.Name=="PlayerProfile36");
            var view=form.Controls.OfType<ProfilePositions>().Single();
            var head=view.Controls.OfType<PlayerPortrait>().Single();
            foreach(var size in new[]{new Size(1058,712),new Size(790,550),new Size(450,340)})
            {
                form.Size=size;
                SaveView(form,"profile-"+size.Width);
                Require((string)head.Tag==skater.Id && (!photos || head.Image!=null) &&
                    head.Visible && view.ClientRectangle.Contains(head.Bounds) &&
                    view.Controls.Cast<Control>().All(x=>x==head || !x.Visible || !x.Bounds.IntersectsWith(head.Bounds)),
                    "profile photo and positions "+size.Width);
            }
            form.Close();
            var missing=players.Items.Cast<ListViewItem>().Select(x=>(Player)x.Tag)
                .First(p=>!File.Exists(Mammoth9.Portrait(p.Id)));
            SelectMarket(missing);
            Require(portrait.Image==null && (string)portrait.Tag==missing.Id,"no previous face when file absent");
            marketQuery.Text="zzzzQnoMatchingPlayer";
            ApplyMarket();
            Require(Selected==null && portrait.Tag==null && !signingWarning.Visible,"no stale selection");
            marketQuery.Clear();
            ApplyMarket();
            var free=game.Players.First(p=>p.Team<0 && !p.Retired && p.Position=="Нападающий" &&
                p.AgeIn(game.SeasonYear)>=22 && game.Domestic82(t,p) && OfferIssue36(p)==null &&
                game.BuyingIssue(p,t,-1,10,1,0,0,0)==null);
            SelectMarket(free);
            role.SelectedIndex=0;
            years.Value=1;
            wage.Value=250;
            SaveView(market28,"cap");
            Require(terms.Top>=signingWarning.Bottom && !((Panel)terms.Parent).HorizontalScroll.Visible,
                "salary cap warning above the terms");
            Require(!send.Enabled && signingWarning.Visible && signingWarning.Text.Contains("Потолок КХЛ") &&
                signingWarning.Text.Contains("2026/27"),signingWarning.Text);
            var refused=Decision231.Local(game,Contract231(free,"offer",250m,1,0).Confirmed());
            Require(!refused.Ok && signingWarning.Text.Contains(refused.Text) && game.Money(t)==start &&
                !game.AgentOffers.Any(o=>o.PlayerId==free.Id && o.Club==t),"same command refusal, no bid or debit");
            wage.Value=10;
            Require(send.Enabled && !signingWarning.Visible,"correcting the wage clears the warning");

            var coach=game.PeopleMarket.First(p=>p.Role==0 && game.StaffAvailability232(t,p,null)==null &&
                game.Hire232(game.Local232(),p,null,game.Request23(p,null),game.Fee23(p,null),false).Ok);
            NegotiateStaff(coach,null);
            var staff=Desks.Single(x=>x.Name=="StaffNegotiation");
            var pay=(NumericUpDown)staff.Controls.Find("StaffSalary",true).Single();
            var note=staff.Controls.Find("StaffQuote",true).Single();
            var sendStaff=staff.Controls.Find("Сделать предложение",true).Single();
            Require(sendStaff.Enabled,"affordable coach");
            pay.Value=pay.Maximum;
            SaveView(staff,"staff");
            Require(!sendStaff.Enabled && note.Text.Contains("Доступно") && note.Text.Contains("Не хватает") &&
                note.Text.Contains("выкуп") && note.Text.Contains("замену"),note.Text);
            pay.Value=pay.Minimum;
            Require(sendStaff.Enabled && !note.Text.Contains("Не хватает") && game.Money(t)==start,
                "staff editor recalculates without signing");
            staff.Close();

            var employed=(from member in game.PeopleMarket
                          join deal in game.StaffDeals on member.Name equals deal.Name
                          where member.Role==0 && game.StaffAvailability232(t,member,deal)==null
                              && game.Fee23(member,deal)>0
                          select new {member,deal}).First();
            NegotiateStaff(employed.member,employed.deal);
            staff=Desks.Single(x=>x.Name=="StaffNegotiation");
            var feeBox=(NumericUpDown)staff.Controls.Find("StaffBuyout",true).Single();
            note=staff.Controls.Find("StaffQuote",true).Single();
            feeBox.Value=0;
            Require(note.Text.Contains("Клуб просит компенсацию"),"selling club's buyout request");
            feeBox.Value=feeBox.Maximum;
            Require(note.Text.Contains("выкуп "+Career.FeeMax232+" млн ₽") && note.Text.Contains("Не хватает")
                && game.Money(t)==start,"replacement and buyout quoted without debit");
            staff.Close();
        }
    }

    public partial class Career
    {
        internal static void SigningLimits421()
        {
            var c=NewOffice31(0,42191,true);
            int t=c.Club;
            var p=c.PeopleMarket.First(x=>x.Role==0 && c.StaffAvailability232(t,x,null)==null);
            var old=c.Post23(t,p.Role);
            var salary=c.Request23(p,null);
            int fee=c.Fee23(p,null);
            long total=StaffPay30.Cash(salary+fee+c.Exit23(old));
            c.Adjust14(t,total-1+c.Reserved14(t));
            var q=c.Hire232(c.Local232(),p,null,salary,fee,false);
            var order=Order.ClubLocal231(c,ClubBoard23.StaffKey231(c,p,null),(int)salary,fee,StaffPay30.Digit(salary));
            var denied=Decision231.Local(c,order);
            Require(!q.Ok && !denied.Ok && q.Text==denied.Text && denied.Text.Contains("Не хватает 1 ₽") &&
                q.Text.Contains(ClubMoney86.Cash(t,total)) && q.Text.Contains(ClubMoney86.Cash(t,total-1)) &&
                c.Post23(t,p.Role)==old && c.Available14(t)==total-1,"staff preview matches refusal down to one rouble");
            c.Adjust14(t,total+c.Reserved14(t));
            Require(c.Hire232(c.Local232(),p,null,salary,fee,false).Ok,"exact funds cover replacement");
            c.Adjust14(t,0);
            var agent=c.Players.First(x=>x.Team<0 && c.Domestic82(t,x) && x.Position=="Нападающий" &&
                !x.Retired && !x.JuniorRights && x.AgeIn(2026)>22);
            var due=c.Issue41(t,agent,null,10,1,fee:12);
            Require(due!=null && due.Contains("компенсацию") && due.Contains("Не хватает 12 млн ₽"),due);
            var own=c.Players.First(x=>x.Team==t && x.AgeIn(2026)>22 && c.RenewalIssue86(x,1,15,0)==null);
            c.OtherPayroll[t]+=1200;
            var renew=Order.Local(c,"renew",own.Id).Salary29(t,15.5m,1,0);
            var preview=Decision231.Estimate(c,renew);
            var result=Decision231.Local(c,renew.Confirmed());
            Require(!result.Ok && preview.Card.SigningIssue==result.Text && result.Text.Contains(SeasonName(own.ContractEnd41)) &&
                result.Text.Contains("Превышение") && own.NextWage41==0,result.Text);
            c.OtherPayroll[t]-=1200;
            own.Wage=600;
            int ask=c.RenewalAsk41(own,1,0);
            var next=Order.Local(c,"renew",own.Id).Salary29(t,15.5m,1,0);
            var quote=Decision231.Estimate(c,next);
            var rejection=Decision231.Local(c,next.Confirmed());
            Require(ask>Pay29.MaxWage && quote.Card?.Request?.Contains(WageLimit(t,ask))==true &&
                rejection.Text.Contains(WageLimit(t,ask)) && own.NextWage41==0 && own.Cooldown41==c.Day+7,
                "renewal above individual limit, same explanation from preview and refusal");
            string usd=WageLimit(Nhl82.First,257);
            Require(usd.Contains("25,7 млн USD") && usd.Contains("25 млн USD") && usd.Contains("0,7 млн USD") &&
                !usd.Contains("₽"),usd);
        }
    }
}
