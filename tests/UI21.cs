using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Ui21
    {
        [STAThread] static int Main(string[] args)
        {
            try
            {
                if(args.Length>0)
                {
                    var log=new StreamWriter(args[0]){AutoFlush=true};
                    Console.SetOut(log);
                    Console.SetError(log);
                }
                var id=Guid.NewGuid().ToString("N");
                var root=Directory.CreateDirectory("artifacts/ui21-"+id).FullName;
                Console.WriteLine(root);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(args.Contains("tables")){TestTables.Main();return 0;}
                string mode=args.Length>1?args[1]:"matrix";
                if(mode=="market")
                {
                    var folder=Directory.CreateDirectory(Path.GetDirectoryName(Saves.FileFor(0)));
                    File.WriteAllLines(Path.Combine(folder.FullName,"profile.columns"),new[]{
                        "market|0|112","market|1|0.5","market|6|0","market|8|0","market|10|99"});
                }
                using(var guard=new System.Threading.Timer(o=>Environment.Exit(4),null,120000,-1))
                using(var office=new Office(Saves.FileFor,Saves.PreviousFileFor,42191))
                {
                    office.Show();
                    Application.DoEvents();
                    using(var g=office.CreateGraphics())
                        Console.WriteLine("DPI "+g.DpiX+" / "+string.Join(" ",Screen.AllScreens.Select(s=>s.WorkingArea.ToString())));
                    office.CheckUi21(root,mode,args.Length>2?args[2]:null);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void CheckUi21(string root,string mode,string snapshot)
        {
            void Shot(Form f,string name)
            {
                Application.DoEvents();
                using(var b=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
                    b.Save(Path.Combine(root,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
                Console.WriteLine(name+" "+f.Size+" "+f.Text);
            }
            void Assert(bool ok,string name)
            {
                if(!ok)throw new InvalidOperationException(name);
                Console.WriteLine("PASS "+name);
            }
            void Wait(int ms)
            {
                var watch=System.Diagnostics.Stopwatch.StartNew();
                while(watch.ElapsedMilliseconds<ms){Application.DoEvents();System.Threading.Thread.Sleep(12);}
            }
            Button ButtonOf(Control form,string name)=>Descendants14(form).OfType<Button>().Single(b=>b.Text==name);
            void Event(Control c,string method)=>typeof(Control).GetMethod(method,
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(c,new object[]{EventArgs.Empty});
            var pick=Desks.OfType<ChooseLeague73>().Single();
            Shot(pick,"new");
            pick.ClientSize=new Size(900,510);
            Assert(((Button)pick.AcceptButton).Visible,"new career on small display");
            var grid=Descendants14(pick).OfType<DataGridView>().Single();
            Application.DoEvents();
            Assert(grid.CurrentRow.Displayed,"selected club visible on resize");
            Shot(pick,"new-small");
            pick.AcceptButton.PerformClick();
            Application.DoEvents();
            Assert(game!=null && Visible && roster.Items.Count>0 && pages.SelectedTab==home28,"first run opens office");
            if(mode=="scouting"){CheckWindows428(Shot,Assert);return;}
            if(mode=="roles")
            {
                if(snapshot!=null)Activate(Saves.Read(snapshot),snapshot);
                var forward=game.Farm.Single(x=>x.Id=="vhl41188");
                OpenProfile(forward);Application.DoEvents();
                var form=Desks.Single(d=>d.Name=="PlayerProfile36");
                var body=Descendants14(form).OfType<TextBox>().Single(b=>b.Text.Contains("Финансовые условия"));
                Assert(body.Text.Contains("Роль в ВХЛ · Ротация") && body.Text.Contains("СКА-ВМФ") &&
                    !body.Text.Contains("Хочу обсудить игровое время"),"private farm role in the player profile");
                Shot(form,"farm-role");
                ButtonOf(form,"Цена и контракт").PerformClick();Application.DoEvents();
                int marker=body.Text.LastIndexOf("Место в КХЛ не обещано.",StringComparison.Ordinal);
                Assert(body.SelectionStart>0 && marker>body.SelectionStart && body.GetPositionFromCharIndex(marker).Y>=0 &&
                    body.GetPositionFromCharIndex(marker).Y<body.ClientSize.Height,
                    "role details under contract");
                Shot(form,"farm-practice");
                ButtonOf(form,"К профилю").PerformClick();Application.DoEvents();
                Assert(body.SelectionStart==0,"return to player heading");
                form.Close();return;
            }
            if(mode=="awards"){CheckAwards423(Shot,Assert);return;}
            if(mode=="players"){CheckPlayers424(Shot,Assert);return;}
            if(mode=="views"){CheckViews422(Shot,Assert);return;}
            if(mode=="market"){CheckMarket425(root,Assert);return;}
            if(mode=="calendar")
            {
                // RunCalendar awaits a modeless form. Keep the WinForms message loop
                // alive so its continuation runs on the UI thread, as in Program.Main.
                using(var loop=new ApplicationContext())
                {
                    Exception failure=null;
                    BeginInvoke(new Action(()=>{
                        try{CheckCalendar426(Shot,Assert);}
                        catch(Exception ex){failure=ex;}
                        finally{loop.ExitThread();}
                    }));
                    Application.Run(loop);
                    if(failure!=null)throw new InvalidOperationException("Calendar",failure);
                }
                return;
            }
            bool quick=mode=="quick";
            Shot(this,"office28");
            var firstMail=game.Inbox[(int)desk28.Mail[1].Tag];
            Assert(!firstMail.Seen && desk28.Tasks.All(b=>b.Visible) && game.Agenda26().Length==0,
                "office preview leaves mail unread and club links outside decisions");
            desk28.Mail[1].PerformClick();Application.DoEvents();
            Assert(pages.SelectedTab==inbox && letters.SelectedItems[0].Tag==firstMail,"mail preview opens requested letter");
            Navigate(-1);Application.DoEvents();
            desk28.Tasks[0].PerformClick();Application.DoEvents();
            Assert(pages.SelectedTab==tactics,"club summary opens lines");
            Navigate(-1);Application.DoEvents();
            desk28.Tasks[1].PerformClick();Application.DoEvents();
            Assert(pages.SelectedTab==economyPage && section==8,"club summary opens budget");
            Navigate(-1);Application.DoEvents();
            desk28.Squad.PerformClick();Application.DoEvents();
            Assert(pages.SelectedTab==squad28 && !team28.Detailed,"open roster from office");
            Assert(finances.Text.Contains("Бюджет") && roster.Items.Cast<ListViewItem>().All(line27=>
                line27.SubItems[3].Text==((Player)line27.Tag).Overall.ToString()),"budget and exact roster ratings");
            Assert(!TesterView21.Enabled && !pages.TabPages.Contains(matchTab) && TermHelp21.Enabled,"default visibility");
            var term=Descendants14(pages.SelectedTab).OfType<Label>().Single(x=>x.Text=="Оценка");
            Form bubble()=>Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Name=="TermHelp21");
            Event(term,"OnMouseEnter");Wait(720);
            Assert(bubble()==null,"hover delay");
            Wait(490);
            Assert(bubble()!=null && bubble().Bottom<term.PointToScreen(Point.Empty).Y,"hover above");
            Event(term,"OnMouseLeave");Application.DoEvents();
            Assert(bubble()==null,"hover cancelled");
            team28.Overview.PerformClick();Application.DoEvents();
            HoverAll(rosterMap);
            TermHelp21.Cancel(rosterMap);
            team28.Overview.PerformClick();Application.DoEvents();
            Console.WriteLine("PASS six position hints");
            healthy21.Checked=true;
            positionFilter.SelectedIndex=3;
            var order=(SortableTable)roster;
            order.SortColumn(0);order.SortColumn(0);
            Assert(order.Descending14 && roster.Items.Count>0 && roster.Items.Cast<ListViewItem>().All(r=>
                ((Player)r.Tag).Position=="Вратарь" && ((Player)r.Tag).ReturnDay<=game.Day),"roster filters and sort");
            var goalie28=team28.CurrentId;
            team28.Modes[2].PerformClick();
            pages.SelectedTab=market28;Application.DoEvents();
            marketQuery.Focus();marketQuery.Text="НетТакогоИгрока";
            Wait(300);
            Assert(players.Items.Count==0,"market empty query");
            pages.SelectedTab=stats21;Application.DoEvents();
            Assert(table21.Items.Count>0 && fixtures21.Items.Count>0,"statistics populated");
            Navigate(-1);Application.DoEvents();
            Assert(marketQuery.Text=="НетТакогоИгрока" && pages.SelectedTab==market28,"back keeps query");
            marketQuery.Clear();
            pool73.SelectedIndex=1;Application.DoEvents();
            var row=players.Items.Cast<ListViewItem>().First(r=>{
                var p=(Player)r.Tag;
                return p.Team>=0 && game.Domestic82(game.Club,p) && !ExchangeOnly87(p) &&
                    OfferIssue36(p)==null && !game.Desk73(p.Team,game.Club) && !game.Rights73(p);
            });
            players.SelectedItems.Clear();row.Selected=true;row.EnsureVisible();Application.DoEvents();
            long funds=game.Money(game.Club);
            wage.Value=10;years.Value=2;fee.Value=4;Application.DoEvents();
            Assert(terms.Text.Contains("20 млн ₽") && terms.Text.Contains("4 млн ₽") &&
                game.Money(game.Club)==funds,"transfer preview separates compensation and salaries");
            Shot(this,"transfer");
            ButtonOf(pages.SelectedTab,"Сбросить").PerformClick();Application.DoEvents();
            Assert(pool73.SelectedIndex==0 && marketQuery.Text=="" && players.Items.Count>0,"market reset");
            Navigate(-1);Application.DoEvents();
            Assert(pages.SelectedTab==squad28 && healthy21.Checked && positionFilter.SelectedIndex==3,"back keeps filters");
            Assert(team28.Mode==2 && team28.CurrentId==goalie28 && goalie28!=null,"back keeps player and contract view");
            team28.Modes[0].PerformClick();
            Assert(order.Descending14 && order.Sorted14==0,"match view restores sorting");
            healthy21.Checked=false;positionFilter.SelectedIndex=0;
            order.ClearSort();
            RefreshAll(null);
            Event(nextFixture,"OnClick");
            Application.DoEvents();
            var calendar=Desks.Single(d=>d.Name=="LeagueOverview82");
            Assert(Descendants14(calendar).OfType<TabControl>().Any(t=>t.SelectedTab.Text=="Календарь") &&
                Descendants14(calendar).OfType<ComboBox>().Any(b=>b.Text==Hockey.Clubs[game.Club]),"club calendar link");
            Shot(calendar,"calendar");calendar.Close();
            pages.SelectedTab=stats21;
            friendly21.PerformClick();Application.DoEvents();
            Assert(pages.SelectedTab==matchTab && !projection.Text.Contains("%") && diagnostic21.All(t=>!t.Visible),"saved exhibition without odds");
            OpenMatch(true);OpenOdds();OpenHistory();Application.DoEvents();
            Assert(!Desks.Any(f=>f.Name=="Tester21"),"test commands gated");
            SetMode21();
            pages.SelectedIndex=0;
            var sizes=new[]{new Size(1040,690),new Size(1000,540),new Size(1280,640)};
            foreach(var size in sizes.Take(quick?1:sizes.Length))
            for(int i=1;i<=(quick?1:3);i++)
            {
                ClientSize=size;
                zoom.SelectedIndex=i;
                ScaleWorkspace();
                viewport.AutoScrollPosition=Point.Empty;
                Application.DoEvents();
                var lastTab=pages.GetTabRect(pages.TabCount-1);
                Assert(lastTab.Right+pages.Left<=viewport.ClientSize.Width,"all tab names visible "+size+" zoom "+i);
                foreach(TabPage page in pages.TabPages)
                {
                    pages.SelectedTab=page;
                    if(page==economyPage)sections[8].PerformClick();
                    if(page==squad28)CheckViews28(Shot,Assert,size.Width+"-"+i);
                    Assert(header.Visible && nextFixture.Visible && decisions.Visible && advanceDay.Visible && zoom.Visible &&
                        pinned21.Bottom<ClientSize.Height && pages.SelectedTab==page && !String.IsNullOrEmpty(nextFixture.Text),
                        "navigation "+i+" "+page.Text);
                    Assert(zoom.Right<=menu21.Width && decisions.Bottom<=menu21.Height && header.Width>=
                        TextRenderer.MeasureText(header.Text,header.Font).Width,"date and commands fit "+size);
                    Shot(this,(size==sizes[i-1]?"":size.Width+"-")+i+"-"+pages.SelectedIndex);
                    if(viewport.VerticalScroll.Visible || viewport.HorizontalScroll.Visible)
                    {
                        viewport.AutoScrollPosition=new Point(3000,3000);
                        Application.DoEvents();
                        Assert(canvas.Right<=viewport.ClientSize.Width+1 && canvas.Bottom<=viewport.ClientSize.Height+1 &&
                            pinned21.Top==0,"reachable lower right");
                        viewport.AutoScrollPosition=Point.Empty;
                    }
                }
                pages.SelectedIndex=0;
            }
            zoom.SelectedIndex=1;
            pages.SelectedTab=market28;
            if(!quick)
            {
                using(var surface=CreateGraphics())
                foreach(int value in new[]{96,120,144})
                {
                    ClientSize=sizes[1];
                    LayoutWorkspace21(value,surface.DpiX);
                    Assert(Math.Abs(lastScale-value/96f)<.01f && viewport.AutoScrollMinSize.Width==1000*value/96 &&
                        pages.GetTabRect(pages.TabCount-1).Right+pages.Left<=viewport.ClientSize.Width &&
                        zoom.Right<=menu21.Width && decisions.Right<=menu21.Width,"DPI geometry "+value);
                    Assert(TextRenderer.MeasureText(header.Text,header.Font).Width<=header.ClientSize.Width &&
                        TextRenderer.MeasureText(advanceDay.Text,advanceDay.Font).Width<advanceDay.Width,"DPI text "+value);
                    Shot(this,"layout-"+value);
                    pages.SelectedTab=home28;
                    LayoutWorkspace21(value,surface.DpiX);
                    Assert(desk28.Mail.Last().Bottom<=desk28.Height && desk28.Match.Bottom<desk28.Inbox.Top,
                        "office DPI geometry "+value);
                    Shot(this,"office-dpi-"+value);
                    pages.SelectedTab=squad28;
                    LayoutWorkspace21(value,surface.DpiX);
                    Assert(roster.Right<=team28.Width && team28.Club.Right<=team28.Width &&
                        team28.Modes.Last().Right<=positionFilter.Left && team28.Actions.Bottom<=team28.Height &&
                        roster.Height>=150,"roster DPI geometry "+value);
                    Shot(this,"squad-dpi-"+value);
                    pages.SelectedTab=market28;
                }
                WindowList14(windows14);Application.DoEvents();
                var menu=windowMenu14.Items.OfType<ToolStripMenuItem>().Last();
                Assert(menu.DropDownItems.Count==pages.TabCount,"F6 menu");
                menu.DropDownItems[pages.TabPages.IndexOf(stats21)].PerformClick();windowMenu14?.Close();Application.DoEvents();
                Assert(pages.SelectedTab==stats21,"F6 jump");
                pages.SelectedIndex=0;
            }
            pages.SelectedTab=squad28;
            ClientSize=sizes[0];ScaleWorkspace();
            var player=SelectedFrom(roster);
            Assert(player!=null && !player.MeasurementsText().Contains("анкета") && !CardText(player).Contains("без даты замера"),"ordinary card");
            void Window(string name,Action open)
            {
                open();
                Application.DoEvents();
                var f=Desks.Last();
                Shot(f,name);
                f.ClientSize=new Size(850,550);
                Shot(f,name+"-small");
                f.Close();
                Application.DoEvents();
            }
            Window("career",OpenCareerMenu);
            void CheckProfile(Action open)
            {
                open();Application.DoEvents();
                var profile=Desks.Single(d=>d.Name=="PlayerProfile36");
                Assert((string)profile.Tag==player.Id,"open current roster player");
                profile.Close();Application.DoEvents();
            }
            team28.Actions.PerformClick();Application.DoEvents();
            Assert(currentActions42?.Visible==true && (string)currentActions42.Tag==player.Id,"actions target selected player");
            currentActions42.Close();Application.DoEvents();
            var another=roster.Items.Cast<ListViewItem>().First(item=>(Player)item.Tag!=player);
            another.EnsureVisible();Application.DoEvents();
            var point28=new Point(16,another.Bounds.Top+another.Bounds.Height/2);
            typeof(Control).GetMethod("OnMouseUp",System.Reflection.BindingFlags.NonPublic|
                System.Reflection.BindingFlags.Instance).Invoke(roster,new object[]{new MouseEventArgs(MouseButtons.Right,1,point28.X,point28.Y,0)});
            Application.DoEvents();
            Assert(currentActions42?.Visible==true && (string)currentActions42.Tag==((Player)another.Tag).Id,
                "right click targets the clicked player");
            currentActions42.Close();Application.DoEvents();
            FocusRow42(roster,player.Id);
            CheckProfile(team28.Card.PerformClick);
            CheckProfile(()=>typeof(ListView).GetMethod("OnItemActivate",System.Reflection.BindingFlags.NonPublic|
                System.Reflection.BindingFlags.Instance).Invoke(roster,new object[]{EventArgs.Empty}));
            Window("card",()=>OpenAttributes(player));
            OpenCompare36(player);Application.DoEvents();
            var compare=Desks.OfType<SkillWindow31>().Single().Ranking.FindForm();
            var list=Descendants14(compare).OfType<ListView>().Single();
            Assert(list.Items.Count>0,"comparison choices");
            list.Items[0].Selected=true;Application.DoEvents();
            Shot(compare,"compare");compare.AcceptButton.PerformClick();Application.DoEvents();
            var paired=Desks.OfType<SkillWindow31>().Single();
            Shot(paired,"paired");paired.Close();
            Window("lines",()=>OpenCombination(false));
            Window("pairs",()=>OpenCombination(true));
            Window("academy",()=>OpenAcademy41());
            Window("youth",()=>OpenYouthMarket9());
            Window("tactic",()=>OpenTactics42(player));
            Window("scout",OpenScoutHubV2);
            Window("task",()=>OpenScoutPickerV2(player));
            Window("coach",()=>OpenCoachDesk9());
            var fileBefore=File.GetLastWriteTimeUtc(activeSave);
            OpenCareerMenu();Application.DoEvents();
            ButtonOf(Desks.Last(),"Настройки страницы").PerformClick();Application.DoEvents();
            var settings=Desks.Single(x=>x.Name=="PageSettings14");
            Shot(settings,"settings");
            var tester=(CheckBox)settings.Controls.Find("TesterView21",true).Single();
            var hints=(CheckBox)settings.Controls.Find("TermHints21",true).Single();
            hints.Checked=false;Event(term,"OnMouseEnter");Wait(1120);
            Assert(!TermHelp21.Enabled && bubble()==null && File.ReadAllText(Path.Combine(Path.GetDirectoryName(Saves.FileFor(0)),"profile.hints"))=="off","hints off");
            hints.Checked=true;
            tester.Checked=true;
            pages.SelectedTab=matchTab;Application.DoEvents();
            Assert(TesterView21.Read() && CardText(player).Contains("Дата рождения ·") && projection.Text.Contains("%") && diagnostic21.All(c=>c.Visible),"tester mode");
            Shot(this,"tester");
            int day=game.Day,count=game.Games.Count;
            OpenMatch(true);Application.DoEvents();
            var test=Desks.Single(d=>d.Name=="Tester21");
            Shot(test,"match");
            ButtonOf(test,"До конца матча").PerformClick();Application.DoEvents();
            Assert(Descendants14(test).OfType<Button>().Any(b=>b.Text=="Матч завершён"),"finished test match");
            test.ClientSize=new Size(850,550); Shot(test,"match-small");
            var log=Descendants14(test).OfType<MatchReportBox>().Single();
            var view=Descendants14(test).OfType<ComboBox>().Single(c=>c.Items.Contains("События"));
            Assert(log.Visible && log.TextLength>0 && log.Width>200 && log.Height>100 && log.Lines.Length>3 &&
                log.ClientRectangle.Contains(log.GetPositionFromCharIndex(0)),"event log text in viewport");
            for(int i=1;i<view.Items.Count;i++)
            {
                view.SelectedIndex=i;Application.DoEvents();
                Assert(log.TextLength>0 && log.SelectionStart==0 && log.Visible,"match tab "+view.Text);
            }
            Assert(!ButtonOf(test,"До конца матча").Enabled,"completed actions disabled");
            ButtonOf(test,"Сыграть ещё раз").PerformClick();
            Assert(ButtonOf(test,"До конца матча").Enabled,"repeat simulation");
            tester.Checked=false;Application.DoEvents();
            Assert(!TesterView21.Read() && !pages.TabPages.Contains(matchTab) && test.IsDisposed &&
                game.Day==day && game.Games.Count==count && !projection.Text.Contains("%"),"no test result or residual odds");
            settings.Close();Application.DoEvents();
            Assert(File.GetLastWriteTimeUtc(activeSave)==fileBefore && !CardText(player).Contains("Дата рождения ·"),"preferences independent of save");
            CheckDesk26(Shot,quick);
            if(snapshot!=null)
            {
                var old=Saves.Read(snapshot);
                string target=Path.Combine(root,"reloaded.xml");
                Saves.Write(old,target);
                var reopened=Saves.Read(target);
                Activate(reopened,target);
                pages.SelectedTab=stats21;Application.DoEvents();
                var complete=fixtures21.Items.Cast<ListViewItem>().First(item=>
                    item.Tag is GameRow g && !g.Future24 && !g.Forfeit && g.Key!=null);
                var gameRow=(GameRow)complete.Tag;
                Assert(gameRow.Day<=game.Day && (gameRow.Home==game.Club || gameRow.Away==game.Club) &&
                    complete.SubItems[2].Text==gameRow.Goals+":"+gameRow.Against,"played fixture and result");
                Shot(this,"played");
                complete.Selected=true;Application.DoEvents();
                typeof(ListView).GetMethod("OnItemActivate",System.Reflection.BindingFlags.NonPublic|
                    System.Reflection.BindingFlags.Instance).Invoke(fixtures21,new object[]{EventArgs.Empty});
                Application.DoEvents();
                var replay=Desks.OfType<CoopReplay>().Single();
                Shot(replay,"report");replay.Close();
                Assert(reopened.Day==old.Day && reopened.Games.Count==old.Games.Count,"old slot to statistics and replay");
            }
            if(!quick)
            {
                foreach(int t in new[]{Registry7.Lower.First(),Nhl82.Teams.First()})
                {
                    pages.SelectedIndex=0;
                    var fresh=Career.NewOffice31(t,42191,solo73:true);
                    Activate(fresh,Saves.FileFor(t));
                    Assert(pages.SelectedTab==home28 && team28.Mode==0,"fresh club resets views");
                    desk28.Squad.PerformClick();Application.DoEvents();
                    CheckViews28(Shot,Assert,"league-"+t);
                    pages.SelectedTab=stats21;Application.DoEvents();
                    Assert(table21.Items.Cast<ListViewItem>().Any(item=>item.SubItems[1].Text==Hockey.Clubs[t]) &&
                        friendly21.Enabled!=Nhl82.Is(t),"other league "+game.LeagueName7(t));
                    Shot(this,"league-"+t);
                    ClubCalendar21();Application.DoEvents();
                    var f=Desks.Single(d=>d.Name=="LeagueOverview82");
                    Assert(Descendants14(f).OfType<ComboBox>().Any(b=>b.Text==Hockey.Clubs[t]),"league calendar");
                    f.Close();
                }
            }
            Console.WriteLine("PASS UI matrix");
        }
    }
}
