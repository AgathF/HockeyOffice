using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Expect(bool ok,string name) { if(!ok)throw new Exception(name); }
        static IEnumerable<Control> Children(Control root)
        {foreach(Control c in root.Controls){yield return c;foreach(var child in Children(c))yield return child;}}
        static void CheckClubObservation()
        {
            var club=Career.New(0);club.PracticePlan[0]=0;var rival=Career.New(1);
            var defender=club.Players.Single(p=>p.Id=="sev");
            var outside=rival.Players.Single(p=>p.Id=="sev");
            // Fixed inputs test the width of the scout's ranges independently of roster updates.
            defender.Attributes[0]=outside.Attributes[0]=79;
            Expect(club.Potential(defender).Contains("штаба") && rival.Potential(outside)=="Неизвестен","private staff forecast for original squad");
            Expect(club.Skill(defender,0)=="79–80" && rival.Skill(outside,0)=="65–80","staff knows original roster");
            var signing=club.Players.Single(p=>p.Id=="free-kruch");signing.Attributes[0]=88;signing.Ceiling=87;club.Advance();
            Expect(club.Skill(signing,0)=="81–96","market skill");
            foreach(int t in Hockey.Teams.Where(t=>t!=club.Club))club.OtherPayroll[t]+=950-club.Payroll(t);
            club.Offer(signing,26,2,1,0);club.Advance();
            Expect(signing.ClubEntryDay==2 && club.Skill(signing,0)=="85–88" && club.Potential(signing).StartsWith("81–88"),"immediate assessment on signing");
            for(int i=0;i<10;i++)club.Advance();
            Expect(club.Skill(signing,0)=="85–88","ten days alone");
            club.SaveFriendlyLineup(new[]{signing.Id});club.SaveFriendlyLineup(new[]{signing.Id});
            Expect(signing.AppearanceDays.Count==1 && club.Skill(signing,0)=="87–88" && club.Potential(signing).StartsWith("85–88"),"one appearance counts once");
            club.SaveFriendlyLineup(new[]{defender.Id});
            Expect(signing.AppearanceDays.Count==0 && club.Skill(signing,0)=="85–88","corrected lineup excludes bench");
            // Isolate elapsed observation time without adding official appearances.
            club.Day=86;
            Expect(club.Skill(signing,0)=="87–88" && club.Potential(signing).StartsWith("87–88"),"long observation without matches");
            for(int i=0;i<5;i++){club.SaveFriendlyLineup(new[]{signing.Id});club.Day++;}
            Expect(club.Skill(signing,0)=="88" && club.Potential(signing).StartsWith("87–88") && signing.Ceiling==87,"skills and forecast mature differently");
            var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(club,file);var restored=Saves.Read(file);
                var copy=restored.Players.Single(p=>p.Id==signing.Id);
                Expect(copy.AppearanceDays.Count==5 && copy.ClubEntryDay==2 && restored.Skill(copy,0)=="88","club observation roundtrip");
                var xml=new System.Xml.XmlDocument();xml.Load(file);
                foreach(System.Xml.XmlNode node in xml.SelectNodes("//Player/ClubEntryDay | //Player/AppearanceDays"))node.ParentNode.RemoveChild(node);
                xml.Save(file);restored=Saves.Read(file);copy=restored.Players.Single(p=>p.Id==signing.Id);
                Expect(copy.ClubEntryDay==2 && copy.AppearanceDays.Count==0 && restored.Players.First(p=>p.Id=="sev").ClubEntryDay==0,"legacy dates from signing and no invented games");
            }finally{if(File.Exists(file))File.Delete(file);}
        }
        [STAThread] static void Main()
        {
            try{RunChecks();}catch(Exception error){Console.Error.WriteLine(error);Environment.ExitCode=1;}
        }
        static void RunChecks()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Check040();Check0391();Check039();Check038();Check037();Check036();Check035();Check034();Check033();Check032();Check031();Check030();Check029();Check028();Check027();Check026();CheckCoachBook();CheckSpatial();CheckCareerValues();CheckReviewedSeason();
            if(Environment.GetEnvironmentVariable("HOCKEY_SIM_SAMPLE")=="1")SimulationProbes.RunScenarios(2500);
            CalendarWindow();Console.WriteLine("Calendar passed.");
            CheckSeasonTools();CheckExpansion();CheckNewMarket();CheckBench();CheckPeriods();
            Console.WriteLine("Testing desktop...");
            ReleaseScenarios();MatchDeskSmoke();
            if(Environment.GetEnvironmentVariable("HOCKEY_BENCH_SAMPLE")=="1")SampleBench();
            CheckManagement();
            CheckClubObservation();
            var g=Career.New(0);
            g.Players.Where(p=>p.Team==0).OrderByDescending(p=>p.Wage).First().Wage=1;
            var player=g.Players.First(p=>p.Id=="free-kruch");
            Expect(g.Potential(player)=="Неизвестен","initial scouting");
            var fast=ScoutProfile.Market[0];var expert=ScoutProfile.Market[2];
            Expect(g.Scouts.Count==1 && g.Scouts[0].Name==ScoutProfile.Market[3].Name,"SKA starter");
            g.Assign(player,fast);Expect(g.Reports.Count==0,"cannot scout without staff");
            int beforeHire=g.Cash[0],initialPayroll=g.Payroll(0);
            g.Hire(fast);g.Hire(fast);
            Expect(g.Cash[0]==beforeHire-fast.Price && g.Payroll(0)==initialPayroll,"hire once outside cap");
            string beforeSkill=g.Skill(player,1);
            g.Assign(player,fast);g.Assign(g.Players[0],fast);
            g.Hire(expert);g.Assign(player,expert);g.Assign(g.Players[0],expert);
            Expect(g.Reports.Count==2 && g.Reports[0].ReadyDay==2 && g.Reports[1].ReadyDay==3,"one per scout and one per target");
            Expect(g.Skill(player,1)==beforeSkill,"pending report is private");
            g.Advance();
            Expect(g.ReportTerms(player).Contains("Предварительный") && g.ReportTerms(player).Contains("0 ₽"),"free agent preliminary estimate");
            g.Advance();g.Advance();
            Expect(g.ReportTerms(player).Contains("Итоговый") && g.ReportTerms(player).Contains("17–24"),"free agent final estimate");
            Expect(g.Potential(player).Contains("скаута") && g.Inbox.Any(m=>m.Subject=="Запрос на усиление") && g.News.Count>=1,"scouting and private coach inbox");
            Expect(g.Working(fast)==null && g.Skill(player,1)!=beforeSkill,"release and improve estimates");
            g.Assign(player,fast);Expect(g.Reports.Count==2,"repeat offers no improvement");
            g.Assign(player,expert);Expect(g.Reports.Count==3 && g.Working(expert)!=null,"stronger scout second opinion");
            var styleProbe=g.Players.First(p=>p.Team==0&&Hockey.Fit(p,0)!=Hockey.Fit(p,1));
            int oldFit=Hockey.Fit(styleProbe,g.Style);
            g.AskStyle(1);
            Expect(g.Style==1 && Hockey.Fit(styleProbe,1)!=oldFit,"style affects fit");
            int payroll=g.Payroll(0);
            g.Offer(player,300,2,1,0);
            Expect(g.Talks.Count==0,"cap check before round");
            for(int i=0;i<3;i++) g.Offer(player,1,1,0,0);
            Expect(g.Talks[0].BlockedUntil==8,"cooldown set");
            g.Offer(player,45,2,2,0); Expect(player.Team==-1,"cooldown respected");
            for(int i=0;i<5;i++) g.Advance();
            g.Offer(player,45,2,2,0);g.Advance();g.Advance();
            Expect(player.Team==0 && g.Payroll(0)==payroll+45,"free agent signed once");
            g.Offer(player,45,2,2,0); Expect(g.Payroll(0)==payroll+45,"duplicate");
            var other=g.Players.First(p=>p.Id=="lis"); int before=g.Cash[0],seller=g.Payroll(1);
            int wage=(int)Math.Ceiling(g.MarketWage(other)*1.1);
            g.Offer(other,wage,2,1,0); Expect(other.Team==1,"club compensation");
            int sellerFee=90+g.RivalPremium(other,0);
            g.Offer(other,wage,2,1,sellerFee);
            Expect(other.Team==0 && g.Cash[0]==before-sellerFee && g.Payroll(1)==seller-40,"transfer");
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try {
                Saves.Write(g,path); Saves.Write(g,path);
                var restored=Saves.Read(path);
                Expect(restored.Day==10 && restored.Payroll(0)==g.Payroll(0) && restored.Potential(restored.Players.First(p=>p.Id=="free-kruch")).Contains("скаута"),"save and load");
            } finally { if(File.Exists(path))File.Delete(path); }
            var away=Career.New(1); Expect(away.Scouts.Count==1 && away.EmployedThrough(fast)==30,"Severstal starter");
            away.Assign(away.Players[0],fast); away.Advance();away.Advance();
            string financial=away.ReportTerms(away.Players[0]);
            var range=System.Text.RegularExpressions.Regex.Match(financial,@"Ориентир скаута по окладу: (\d+)–(\d+)");
            int expectedAsk=(int)Math.Ceiling(away.MarketWage(away.Players[0])*1.1);
            Expect(financial.Contains(away.Players[0].Wage+" млн") && financial.Contains("Ориентир скаута по компенсации") && range.Success && int.Parse(range.Groups[1].Value)<=expectedAsk && int.Parse(range.Groups[2].Value)>=expectedAsk,"contract player salary and fee");
            Expect(Hockey.Styles.Select((s,i)=>away.VisibleFit(away.Players[0],i)).Distinct().Count()>1,"all styles evaluated");
            away.AskStyle(3); Expect(away.Style==3,"other coach adaptability");
            var home=Career.New(0); home.AskStyle(3); Expect(home.Style==0,"coach refusal");
            var legacy=Career.New(0);
            legacy.Reports.Add(new Report{PlayerId="aim",ReadyDay=0});
            legacy.Reports.Add(new Report{PlayerId="ata",ReadyDay=3});
            legacy.Reports.Add(new Report{PlayerId="sev",ReadyDay=3});
            legacy.ImportLegacyReports();legacy.ImportLegacyReports();
            Expect(legacy.Reports[0].ReadyDay==0 && legacy.Reports[1].ReadyDay==3 && legacy.Reports[2].ReadyDay==6,"legacy schedule stable on reload");
            var expiring=Career.New(1);expiring.Hire(fast);expiring.Day=29;expiring.Assign(expiring.Players[0],fast);
            Expect(expiring.Reports.Count==0,"contract covers observation");expiring.Advance();expiring.Hire(fast);
            Expect(expiring.EmployedThrough(fast)==60,"renew expired contract");
            legacy.Journal.Add("03.08   Запрос штаба: тест");
            legacy.Journal.Add("04.08   Подписан игрок.");
            legacy.ImportLegacyJournal(); legacy.ImportLegacyJournal();
            Expect(legacy.Inbox.Count==2 && legacy.Inbox.Last().Day==2 && legacy.News.Last().Day==3,"legacy entries routed once");
            string prefix=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            Func<int,string> slot=i=>prefix+"-"+i+".xml";
            using(var form=new Office(slot))
            {
                form.Opacity=0; form.ShowInTaskbar=false; form.Show(); Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();
                var zoom=Children(form).OfType<ComboBox>().Single(c=>c.Items.Contains("125%"));
                var rosterPage=tabs.TabPages[0];
                var title=rosterPage.Controls.OfType<Label>().Single(l=>l.Text=="Мой состав");
                var roleFilter=rosterPage.Controls.OfType<ComboBox>().Single();
                foreach(var level in new[]{"85%","100%","125%","150%"}){
                    zoom.SelectedItem=level;Application.DoEvents();
                    Expect(!title.Bounds.IntersectsWith(roleFilter.Bounds)&&roleFilter.SelectedItem.ToString()=="Все амплуа","zoom keeps filter clear "+level);
                }
                zoom.SelectedItem="100%";
                // A headless Windows agent can clamp the top-level window to a narrow virtual display.
                // Exercise the same resize event with a controlled viewport on every monitor.
                var view=(ScrollableControl)tabs.Parent.Parent;
                var docking=view.Dock;view.Dock=DockStyle.None;
                view.Size=new System.Drawing.Size(1040,690);Application.DoEvents();
                int startWidth=tabs.Width;view.Size=new System.Drawing.Size(1480,860);Application.DoEvents();
                Expect(tabs.Width>startWidth+200,"large window expands content");
                view.Size=new System.Drawing.Size(830,600);zoom.SelectedItem="150%";Application.DoEvents();
                Expect(tabs.Width>=1300 && ((ScrollableControl)tabs.Parent.Parent).HorizontalScroll.Visible,"small window and zoom support scrolling");
                view.Dock=docking;zoom.SelectedItem="100%";form.ClientSize=new System.Drawing.Size(1040,690);Application.DoEvents();
                var list=tabs.TabPages[0].Controls.OfType<ListView>().Single();
                Expect(list.Items.Count==24 && list.SelectedItems.Count==1,"desktop roster selection");
                bool cardRead=false;
                form.BeginInvoke(new Action(()=>{
                    var dialog=form.Desks.Single();var table=dialog.Controls.OfType<ListView>().Single();
                    cardRead=new[]{"Чтение линии передачи","Контактность","Грубость","Склонность к стычкам","Риск удаления"}
                        .All(label=>table.Items.Cast<ListViewItem>().Any(item=>item.Text==label && item.SubItems[1].Text!="Нет оценки"))
                        && table.Columns.Count==4 && table.Groups.Count>=4;
                    dialog.Close();
                }));
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Характеристики").PerformClick();Application.DoEvents();
                Expect(cardRead,"grouped player skills with current and future ranges");
                tabs.SelectedIndex=7;Application.DoEvents();
                Expect(tabs.SelectedTab.Controls.OfType<ListView>().Single().Items.Count==24,"coach draws partial units");
                tabs.SelectedIndex=0;Application.DoEvents();
                Expect(!tabs.SelectedTab.Controls.OfType<Button>().Any(b=>b.Text=="Протокол контрольного матча"),"automatic match sheet replaces manual roster action");
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Выбрать скаута").PerformClick();
                Application.DoEvents();Expect(tabs.SelectedTab.Text=="Скауты","scout navigation");
                var back=Children(form).OfType<Button>().Single(b=>b.Text=="←");
                var forward=Children(form).OfType<Button>().Single(b=>b.Text=="→");
                back.PerformClick();Expect(tabs.SelectedIndex==0&&forward.Enabled,"back to roster");
                forward.PerformClick();Expect(tabs.SelectedIndex==5,"forward to assignment");
                back.PerformClick();tabs.SelectedIndex=4;Expect(!forward.Enabled,"new tab discards forward branch");
                back.PerformClick();tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Выбрать скаута").PerformClick();
                var scoutMarket=tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Рынок скаутов");
                var assign=tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Поручить наблюдение");
                var owned=tabs.SelectedTab.Controls.OfType<ListBox>().Single();
                Expect(assign.Enabled && owned.Items.Count==1 && !owned.Items.Contains(fast),"only hired scouts in assignment");
                Exception hiringError=null;
                form.BeginInvoke(new Action(()=>{
                    var dlg=form.Desks.Single();try{
                    var available=Children(dlg).OfType<ListView>().Single();
                    available.Items.Cast<ListViewItem>().Single(x=>x.Tag==fast).Selected=true;
                    Children(dlg).OfType<Button>().Single().PerformClick();}catch(Exception ex){hiringError=ex;}finally{dlg.Close();}
                }));
                scoutMarket.PerformClick();Application.DoEvents();if(hiringError!=null)throw hiringError;owned.SelectedItem=fast;assign.PerformClick();
                var active=tabs.SelectedTab.Controls.OfType<ListView>().Single();
                Expect(active.Items.Count==1 && active.Items[0].Text==list.SelectedItems[0].Text && !assign.Enabled && Saves.Read(slot(0)).Reports.Count==1,"active assignments only");
                tabs.SelectedIndex=0; Application.DoEvents();
                Expect(Children(tabs.TabPages[0]).OfType<Label>().Any(l=>l.Text.Contains("Потенциал:")) && Children(tabs.TabPages[0]).OfType<PictureBox>().Single().Image!=null,"desktop player card");
                tabs.SelectedIndex=1; Application.DoEvents();
                var market=tabs.SelectedTab.Controls.OfType<ListView>().Single();
                int marketCount=Saves.Read(slot(0)).Players.Count(p=>p.Team!=0);
                var search=tabs.SelectedTab.Controls.OfType<TextBox>().Single(t=>!t.ReadOnly);
                var marketPage=tabs.SelectedTab;
                var boxes=marketPage.Controls.OfType<ComboBox>().ToArray();
                var pos=boxes.Single(b=>b.Items.Contains("Все амплуа"));
                var skill=boxes.Single(b=>b.Items.Contains("Отбор"));
                var marketSystem=boxes.Single(b=>b.Items.Contains("Любой стиль"));
                var bounds=marketPage.Controls.OfType<NumericUpDown>().Where(n=>n.Maximum==100).OrderBy(n=>n.Left).ToArray();
                pos.SelectedItem="Защитник";skill.SelectedItem="Отбор";bounds[1].Value=60;bounds[2].Value=80;
                marketSystem.SelectedIndex=1;bounds[0].Value=65;
                var initial=Saves.Read(slot(0));
                var expected=initial.Players.Where(p=>p.Team!=0 && p.Position=="Защитник" && initial.MeetsStyle(p,0,65) &&
                    initial.FilterBand(p,"Отбор")[0]>=60 && initial.FilterBand(p,"Отбор")[1]<=80).Select(p=>p.Id).OrderBy(i=>i);
                Expect(market.Items.Count>0 && market.Items.Cast<ListViewItem>().Select(row=>((Player)row.Tag).Id).OrderBy(i=>i).SequenceEqual(expected),"combined visible market bounds");
                pos.SelectedItem="Вратарь";Expect(!skill.Items.Contains("Отбор")&&skill.Items.Contains("Реакция"),"keeper-specific filters");
                marketPage.Controls.OfType<Button>().Single(b=>b.Text=="Сбросить").PerformClick();
                search.Text="иванов";Expect(!market.Items.Cast<ListViewItem>().Any(item=>item.Text=="Иван Дроздов"),"surname query ignores fuzzy first-name matches");
                search.Text="скаранов";Expect(market.Items.Cast<ListViewItem>().Any(item=>((Player)item.Tag).Id=="sko"),"fuzzy market UI");
                search.Text="неттакогоимени";Expect(market.Items.Count==0,"empty market UI");search.Clear();
                Expect(market.Items.Count==marketCount && market.Items.Cast<ListViewItem>().All(item=>((Player)item.Tag).Team!=0),"market only external");
                market.Items.Cast<ListViewItem>().Single(item=>((Player)item.Tag).Id=="free-kruch").Selected=true;
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="В список интересов").PerformClick();
                Expect(Saves.Read(slot(0)).Watchlist.SequenceEqual(new[]{"free-kruch"}),"interest persists");
                tabs.SelectedIndex=6;Application.DoEvents();
                var watched=tabs.SelectedTab.Controls.OfType<ListView>().Single();
                var filter=tabs.SelectedTab.Controls.OfType<TextBox>().Single(t=>!t.ReadOnly);
                Expect(watched.Items.Count==1 && ((Player)watched.Items[0].Tag).Id=="free-kruch","manual shortlist independent of reports");
                filter.Text="___";Expect(watched.Items.Count==0,"name filter");filter.Clear();
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Выбрать скаута").PerformClick();
                Expect(tabs.SelectedIndex==5 && assign.Enabled,"available hired scout chosen first");
                assign.PerformClick();active.Items.Cast<ListViewItem>().Single(x=>((Player)x.Tag).Id=="free-kruch").Selected=true;
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="К переговорам").PerformClick();
                Expect(tabs.SelectedIndex==1&&((Player)market.SelectedItems[0].Tag).Id=="free-kruch","approach scouted player directly");
                tabs.SelectedTab.Controls.OfType<NumericUpDown>().Single(n=>n.Minimum==1 && n.Maximum==300).Value=40;
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Сделать предложение").PerformClick();
                Application.DoEvents();
                var advance=Children(form).OfType<Button>().Single(b=>b.Text=="Следующий день");advance.PerformClick();
                Expect(market.Items.Count==marketCount-1 && list.Items.Count==25,"signed player moves across tabs");
                tabs.SelectedIndex=2; Application.DoEvents();
                var messages=tabs.SelectedTab.Controls.OfType<ListView>().Single();
                var welcome=messages.Items.Cast<ListViewItem>().Single(item=>((ClubMessage)item.Tag).Subject=="После подписания");
                welcome.Selected=true; tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Visible&&b.Text=="Подтверждаю роль").PerformClick();
                var saved=Saves.Read(slot(0));
                Expect(saved.Inbox.Single(m=>m.Subject=="После подписания").Resolution=="Подтверждаю роль","private response persisted");
                tabs.SelectedIndex=3; Application.DoEvents();
                var feed=Children(tabs.SelectedTab).OfType<LinkLabel>().Single();var dates=tabs.SelectedTab.Controls.OfType<ComboBox>().Single();
                Expect(feed.Text.Contains("Подписан")&&!feed.Text.Contains("подтвердить"),"public feed");
                var playerLink=feed.Links.Cast<LinkLabel.Link>().First(l=>l.LinkData is Player && ((Player)l.LinkData).Id=="free-kruch");
                bool profileOpened=false,clubOpened=false;
                form.BeginInvoke(new Action(()=>{
                    var profile=form.Desks.Single();profileOpened=profile.Text.Contains("Кручинин");
                    var team=profile.Controls.OfType<Button>().Single(b=>b.Text.StartsWith("Карточка клуба"));
                    profile.BeginInvoke(new Action(()=>{
                        var clubPage=form.Desks.Single(f=>f!=profile);clubOpened=clubPage.Text.Contains("СКА") &&
                            clubPage.Controls.OfType<ListView>().Single().Items.Cast<ListViewItem>().Any(i=>((Player)i.Tag).Id=="free-kruch");
                        clubPage.Close();
                    }));
                    team.PerformClick();Application.DoEvents();profile.Close();
                }));
                ClickLink(feed,playerLink);Application.DoEvents();Expect(profileOpened&&clubOpened,"news to player to current club and back");
                Children(form).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();
                Expect(dates.Items.Count==3 && !feed.Text.Contains("Подписан"),"quiet day");
                dates.SelectedIndex=1; Expect(feed.Text.Contains("Подписан"),"previous day");
                Children(form).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();
                tabs.SelectedIndex=5;Application.DoEvents();Expect(active.Items.Count==0,"finished observation leaves active table");
                tabs.SelectedIndex=6;Application.DoEvents();
                tabs.SelectedTab.Controls.OfType<ComboBox>().Single().SelectedIndex=1;
                Expect(watched.Items.Count==2 && watched.Items.Cast<ListViewItem>().Any(x=>x.Text==list.Items[0].Text),"unmarked player and signed target in archive");
                watched.Items.Cast<ListViewItem>().Single(x=>x.Text==list.Items[0].Text).Selected=true;
                Expect(tabs.SelectedTab.Controls.OfType<TextBox>().Single(t=>t.ReadOnly).Text.Contains("Оклад"),"archived terms available");
                tabs.SelectedTab.Controls.OfType<ComboBox>().Single().SelectedIndex=0;
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Убрать из интересов").PerformClick();
                Expect(watched.Items.Count==0 && Saves.Read(slot(0)).Watchlist.Count==0,"remove saved interest");
                tabs.SelectedIndex=0; Application.DoEvents();
                Children(form).OfType<ComboBox>().Single(c=>c.Items.Contains("СКА") && !(c.Parent is TabPage)).SelectedIndex=1;
                Expect(list.Items.Count==25 && list.Items.Cast<ListViewItem>().All(item=>((Player)item.Tag).Team==1),"desktop switch club");
                form.Close();
            }
            if(File.Exists(slot(0)))File.Delete(slot(0));
            Saves.Write(legacy,slot(0));
            var oldXml=new System.Xml.XmlDocument();oldXml.Load(slot(0));
            var marks=oldXml.DocumentElement.SelectSingleNode("Watchlist");
            if(marks!=null)oldXml.DocumentElement.RemoveChild(marks);
            oldXml.Save(slot(0));
            using(var form=new Office(slot)){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();
                tabs.SelectedIndex=5;Application.DoEvents();
                var active=tabs.SelectedTab.Controls.OfType<ListView>().Single();
                Expect(active.Items.Count==1 && active.Items[0].Text==legacy.Players.First(p=>p.Id=="ata").Name,"only current legacy assignment displayed");
                for(int i=0;i<3;i++)Children(form).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();
                Expect(active.Items.Count==1 && active.Items[0].Text==legacy.Players.First(p=>p.Id=="sev").Name,"next legacy job becomes active");
                tabs.SelectedIndex=6;Application.DoEvents();
                tabs.SelectedTab.Controls.OfType<ComboBox>().Single().SelectedIndex=1;
                Expect(tabs.SelectedTab.Controls.OfType<ListView>().Single().Items.Count==2,"legacy reports retained without an old watchlist");
            }
            File.Delete(slot(0));
            Console.WriteLine("Passed: negotiation, scouting, tactics, budget, save/load and desktop smoke checks.");
        }
        static void CheckManagement()
        {
            var equal=MatchOdds.Calculate(0);var better=MatchOdds.Calculate(10);var worse=MatchOdds.Calculate(-10);
            Expect(Math.Abs(equal.AwayWin-equal.HomeWin)<1e-10 && Math.Abs(1-better.AwayWin-better.HomeWin-better.Draw)<1e-10,"probabilities sum to one");
            Expect(Math.Abs(better.HomeWin-worse.AwayWin)<1e-10 && better.AwayWin>.24 && better.HomeWin>.58,"neutral rink mirror and upsets");
            var club=Career.New(0);club.PracticePlan[0]=0;var rookie=club.Players.Single(p=>p.Id=="free-kruch");
            club.Offer(rookie,30,2,2,0);club.Advance();club.Advance();
            for(int i=0;i<3;i++){club.SaveFriendlyLineup(new[]{"aim"});club.Advance();}
            var letter=club.Inbox.Single(m=>m.Subject=="Обещанная роль");
            Expect(rookie.TrustOwner==46 && rookie.TrustCoach==47 && rookie.RoleReview.Contains("0 из 3"),"promise assessed from actual games");
            club.Respond(letter,"Поддержать выбор тренера");club.Respond(letter,"Поддержать выбор тренера");
            Expect(rookie.TrustOwner==44,"one response only");
            while(club.Day<10)club.Advance();
            var bid=club.Inbox.First(m=>m.Subject=="Предложение обмена");
            string take=bid.OfferedId,give=bid.PlayerId;
            club.Respond(bid,"Принять обмен");club.Respond(bid,"Принять обмен");
            Expect(club.Players.Single(p=>p.Id==take).Team==0 && club.Players.Single(p=>p.Id==give).Team==1,"AI initiates atomic swap");
            var goalie=club.Players.Single(p=>p.Id=="sam");
            club.Players.RemoveAll(p=>p.Team==1 && p.Position=="Вратарь" && p!=goalie);
            club.Offer(goalie,60,2,1,120);
            Expect(goalie.Team==1,"last goalie protected");
            var older=club.Players.Single(p=>p.Id=="free-panik");int speed=older.Attributes[0];
            Expect(club.SkillOutlook(older,0,false)=="Неизвестно","unscouted market outlook hidden");
            while(club.Day<17)club.Advance();
            Expect(club.Players.Any(x=>x.Team>0 && x.Id.StartsWith("free")),"AI signs free agent on the competitive market");
            var isolated=Career.New(0);
            foreach(int team in Hockey.Teams.Where(t=>t>1))isolated.OtherPayroll[team]+=950-isolated.Payroll(team);
            for(int i=0;i<5;i++)isolated.Advance();
            Expect(isolated.Players.Any(x=>x.Team==1 && x.Id.StartsWith("free")),"opponent signs free agent without other bids");
            club.Day=364;club.Advance();Expect(older.Attributes[0]<speed,"ageing affects speed");
            var human=Career.New(0);var want=human.Players.Single(p=>p.Id=="lis");var offer=human.Players.Single(p=>p.Id=="aim");
            int oldCash=human.Cash.Sum();human.ProposeSwap(want,offer,60);
            Expect(want.Team==0 && offer.Team==1 && oldCash==human.Cash.Sum(),"human swaps with cash");
            string basis=Path.Combine(Environment.CurrentDirectory,"KHL_2026-08-01_research.json");
            if(File.Exists(basis))using(var book=new ResearchBook(basis)){
                var table=Children(book).OfType<ListView>().Single();var filters=Children(book).OfType<ComboBox>().Single();
                Expect(table.Items.Count>=600,"desktop league reference loaded");filters.SelectedItem="Свободные агенты";Expect(table.Items.Count==8,"historical UFA separate from June");
                filters.SelectedItem="НСА на 1 июня";Expect(table.Items.Count==327,"dated league register");
            }
        }
    }
}
