using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Preview032(Control panel,string file){
            string folder=Environment.GetEnvironmentVariable("HOCKEY_PREVIEW_032");
            if(string.IsNullOrEmpty(folder))return;
            using(var image=new Bitmap(panel.Width,panel.Height)){
                panel.DrawToBitmap(image,new Rectangle(Point.Empty,panel.Size));
                image.Save(Path.Combine(folder,file+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        static void Check032(){
            var c=Career.New(0);
            var fixture=c.Schedule(c.SeasonYear).First(f=>f.Home==0);
            var advisor=Career.Candidates.Last(x=>x.Role==5&&x.Native<0);
            int balance=c.Cash[0];c.SignStaff(advisor);
            Expect(c.Cash[0]==balance-advisor.Price&&c.AdvisorNote(fixture,1).Contains(advisor.Name),"advisor salary and advice");
            int[] prices;
            int fare=c.Accounts[0].Ticket;c.AdvisorNote(fixture,1,out prices);
            Expect(prices.Length==5&&prices[0]>=200&&prices[0]<=10000&&c.Accounts[0].Ticket==fare,"advisor suggests five prices without changing sales");
            c.Day=365;Expect(!c.AdvisorNote(fixture,1).Contains(advisor.Name),"expired advisor");
            c=Career.New(0);
            var series=new CupSeries{Stage=5,Home=20,Away=0,FirstDay=270,Winners=new List<int>{0,20,0,20,0,20}};
            c.Series.Add(series);
            var m=new PeriodGame{Day=282,Stage=5,Period=3,Home=20,Away=0,OvertimeSeconds=25,Score=new[]{5,6},PeriodStart=new[]{3,0},UnitMovement=true};
            m.Squad.Add(new MatchPlayer{Side=0,Shots=35});
            m.Squad.Add(new MatchPlayer{Side=1,Goals=4,Assists=1,Shots=20});
            m.Squad.Add(new MatchPlayer{Side=1,Goalie=true,Saves=36});
            m.ShortGoals[1]=1;m.PowerSeconds[1]=120;
            m.BoxVisits.Add(new PenaltyVisit{Side=1,Player="1",Start=15,Released=135});
            m.BoxVisits.Add(new PenaltyVisit{Side=1,Player="2",Start=30,Released=150});
            c.PlayedForAwards(m);
            c.PlayedForAwards(new PeriodGame{Day=283,Home=20,Away=0,Stage=1,Period=3,Score=new[]{0,1},Shootout=true,
                Squad={new MatchPlayer{Side=1,Goalie=true,Saves=36}}});
            Expect(!c.Badges.Earned.Contains(53)&&!c.Badges.Earned.Contains(58),"0:0 shootout is not a regulation/OT shutout win");
            c.PlayedForAwards(new PeriodGame{Day=284,Home=20,Away=0,Stage=1,Period=3,Score=new[]{0,1},
                Squad={new MatchPlayer{Side=1,Goalie=true,Saves=35}}});
            c.Accounts[0].Journal.Add(new ClubEntry{Day=285,Capacity=500,Crowd=500});
            c.PlayedForAwards(new PeriodGame{Day=285,Home=0,Away=20,Stage=1,Period=3,Score=new[]{1,0}});
            series.Winners.Add(0);c.Day=282;
            for(int i=0;i<24;i++)c.Games.Add(new PeriodGame{Home=0,Away=20,Day=282-i*2,Stage=5,Period=3,Score=new[]{1,0}});
            c.CheckSeasonAwards();c.Day=Career.August(c.SeasonYear+1)-1;c.Cash[0]=400;c.CheckSeasonAwards();
            var missing=Enumerable.Range(51,15).Except(c.Badges.Earned).ToArray();
            Expect(missing.Length==0,"missing memes "+string.Join(",",missing));
            c=Career.New(0);
            var live=c.CreateMatch(0,new[]{c.SystemFor(0),c.SystemFor(1)},new Player[2],true,7741);
            live.Step(5,true);
            using(var host=new Form{Opacity=0,ShowInTaskbar=false})
            using(var view=new MatchIceView(c){Dock=DockStyle.Fill}){
                host.Controls.Add(view);host.Show();view.ShowShift(live);
                var cards=view.Controls.OfType<IcePanel>().Single();
                var rink=view.Controls.OfType<RinkBoard>().Single();
                foreach(int width in new[]{320,440,535,680,850,1220})
                foreach(int zoom in new[]{85,100,125,150})
                using(var font=new Font("Segoe UI",9*zoom/100f)){
                    host.ClientSize=new Size(width,width==440?440:width==680?580:870);view.Font=font;
                    foreach(int part in new[]{20,48,80})
                    foreach(bool first in new[]{false,true}){
                        c.CardsPercent=part;c.BoardFirst=first;view.Arrange();Application.DoEvents();
                        Expect(first?rink.Bottom<=cards.Top:cards.Bottom<=rink.Top,"no ice view overlap");
                        using(var image=new Bitmap(cards.Width,cards.Height))cards.DrawToBitmap(image,cards.ClientRectangle);
                        var boxes=cards.Cells;
                        Expect(!cards.VerticalScroll.Visible&&boxes.All(x=>cards.ClientRectangle.Contains(x)),"all portraits fit in one scroll surface");
                        Expect(boxes.Length==12&&boxes.All(x=>boxes.Count(y=>y.IntersectsWith(x))==1),"distinct ice cards");
                        if(part==48&&!first&&zoom==125)Preview032(view,"match-"+width);
                    }
                    view.Font=Control.DefaultFont;
                }
            }
            CheckInbox032();
            Console.WriteLine("0.32: 15 memes, advisor, 144 layouts, links, independent windows and persistent read state passed.");
        }
        static void CheckInbox032(){
            string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            Directory.CreateDirectory(root);
            Func<int,string> slot=t=>Path.Combine(root,"club-"+t+".xml");
            try{
                var c=Career.New(0);var names=c.Players.Take(2).Select(x=>x.Name).ToArray();
                c.Receive(c.HeadName(0),"Запрос на усиление",string.Join(" и ",names)+" • "+Hockey.Clubs[1],0);
                Saves.Write(c,slot(0));
                using(var office=new Office(slot)){
                    office.Opacity=0;office.ShowInTaskbar=false;office.Show();Application.DoEvents();
                    var pages=Children(office).OfType<TabControl>().Single();pages.SelectedIndex=2;
                    var tab=pages.SelectedTab;Application.DoEvents();
                    var letters=tab.Controls.OfType<ListView>().Single();
                    letters.Items.Cast<ListViewItem>().First(x=>((ClubMessage)x.Tag).Subject=="Запрос на усиление").Selected=true;
                    Application.DoEvents();
                    var message=Children(tab).OfType<LinkLabel>().First(x=>x.Text.Contains(names[0]));
                    var links=message.Links.Cast<LinkLabel.Link>().ToList();
                    Expect(links.Any(x=>x.LinkData is int)&&links.Any(x=>x.LinkData is StaffCandidate),"team and coach links");
                    foreach(var l in links.Where(x=>x.LinkData is Player).Take(2))
                        typeof(LinkLabel).GetMethod("OnLinkClicked",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                            .Invoke(message,new object[]{new LinkLabelLinkClickedEventArgs(l)});
                    Application.DoEvents();Expect(office.Enabled&&office.Desks.Count==2,"parallel profile windows");
                    office.Desks[0].Close();Expect(office.Desks.Count==1,"close first profile independently");
                    tab.Controls.OfType<Button>().Single(x=>x.Text=="Прочитать все").PerformClick();
                    Expect(!tab.Text.Contains("(")&&Saves.Read(slot(0)).Inbox.All(x=>x.Seen&&string.IsNullOrEmpty(x.Resolution)),"read does not answer");
                    pages.SelectedTab=pages.TabPages.Cast<TabPage>().Single(p=>p.Text=="Экономика");
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Продажи").PerformClick();
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Бюджет").PerformClick();Application.DoEvents();
                    var budget=Children(pages.SelectedTab).OfType<ListView>().Single();
                    Expect(budget.Items.Count==4,"four ticket strategies");Preview032(pages.SelectedTab,"budget039");
                    var mode=Children(pages.SelectedTab).OfType<ComboBox>().Single(x=>x.Items.Contains("Заполняемость"));
                    mode.SelectedIndex=2;
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Сохранить режим").PerformClick();Application.DoEvents();
                    Expect(Saves.Read(slot(0)).Accounts[0].PricePlan==2,"policy saved");
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Продажи").PerformClick();Application.DoEvents();
                    var zoom=Children(office).OfType<ComboBox>().Single(b=>b.Items.Contains("125%"));
                    foreach(int i in new[]{0,2,3,1}){
                        zoom.SelectedIndex=i;Application.DoEvents();
                        Preview032(pages.SelectedTab,"sales-"+i);
                    }
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text.Contains("Рынок штаба")).PerformClick();
                    Application.DoEvents();
                    var market=office.Desks.Last();var people=Children(market).OfType<ListView>().Single();
                    Expect(people.Items.Count==3+Hockey.Clubs.Length-1 && people.Items.Cast<ListViewItem>().All(r=>((StaffCandidate)r.Tag).Role==5),"advisors and transferable directors");
                    var criteria=Children(market).OfType<NumericUpDown>().ToArray();
                    criteria[3].Value=6;Expect(people.Items.Count>=2&&people.Items.Cast<ListViewItem>().All(r=>((StaffCandidate)r.Tag).Price<=6),"salary constraint");
                    string candidate=people.Items[0].Text;
                    Children(market).OfType<TextBox>().Single(x=>!x.ReadOnly&&x.Parent is FlowLayoutPanel).Text=candidate;
                    Expect(people.Items.Count==1,"staff search");Preview032(market,"staff");
                    people.Items[0].Selected=true;
                    Children(market).OfType<Button>().Single(b=>b.Text.StartsWith("Заключить контракт")).PerformClick();
                    Application.DoEvents();
                    var preview=Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Подставить цены советника");
                    var before=Saves.Read(slot(0)).Accounts[0].Shirt;
                    preview.PerformClick();
                    Expect(Saves.Read(slot(0)).Accounts[0].Shirt==before,"suggestions remain a preview");
                    Preview032(pages.SelectedTab,"advisor");
                    Children(pages.SelectedTab).OfType<Button>().Single(b=>b.Text=="Применить цены и условия").PerformClick();
                    Expect(Saves.Read(slot(0)).Accounts[0].Shirt!=before,"confirmed advisor prices persist");
                    pages.SelectedIndex=0;
                    Children(office).OfType<Button>().Single(x=>x.Text=="Карьера").PerformClick();Application.DoEvents();
                    var menu=office.Desks.Last();
                    Children(menu).OfType<Button>().Single(x=>x.Text=="Настройки страницы").PerformClick();Application.DoEvents();
                    Expect(menu.IsDisposed&&office.Enabled&&market.Visible,"page settings close career, keep staff market");
                    var layout=office.Desks.Last();
                    foreach(var caption in new[]{"→","Скрыть / показать","Сбросить"})
                        Children(layout).OfType<Button>().Single(x=>x.Text==caption).PerformClick();
                    office.Close();Expect(office.Desks.Count==0,"main closes with profiles open");
                }
            }finally{Directory.Delete(root,true);}
        }
    }
}
