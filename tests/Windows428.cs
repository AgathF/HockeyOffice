using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        void CheckWindows428(Action<Form,string> shot,Action<bool,string> check)
        {
            void Pump()=>Application.DoEvents();
            void ShotAfterProgress(Form form,string name)
            {
                // Wait for Windows to finish painting the progress-bar animation.
                for(int i=0;i<36;i++){System.Threading.Thread.Sleep(12);Pump();}
                shot(form,name);
            }
            Button Button(Control f,string text)=>Descendants14(f).OfType<Button>().Single(b=>b.Text==text);
            Form Card(string id,string test)
            {
                Pump();
                var cards=Desks.Where(f=>f.Name=="PlayerProfile36").ToArray();
                check(cards.Length==1 && (string)cards[0].Tag==id,test+" · one full card by ID");
                return cards[0];
            }
            bool Closed()=>Desks.All(f=>f.Name!="PlayerProfile36");
            void Pick(SortableTable list,ListViewItem item,string test,bool name=false)
            {
                list.SortColumn(0);Pump();
                item.EnsureVisible();Pump();
                var area=item.SubItems[name?0:1].Bounds;
                var point=new Point(area.Left+14,area.Top+area.Height/2);
                ListClick(list,point);
                check(Closed() && item.Selected,test+" · single left click selects");
                int top=list.TopItem.Index,sort=list.Sorted14;
                var pt=(IntPtr)(point.X|(point.Y<<16));
                PostMessage(list.Handle,0x203,(IntPtr)1,pt);
                PostMessage(list.Handle,0x202,IntPtr.Zero,pt);Pump();
                var f=Card(RowId42(item.Tag)??item.Tag as string,test);
                if(test=="MHL other goalie")shot(f,"junior-card");
                f.Close();Pump();
                check(item.Selected && list.TopItem.Index==top && list.Sorted14==sort,test+" · selection, sort and scroll");
            }
            void GridPick(DataGridView g,string test)
            {
                var targetCell=g.GetCellDisplayRectangle(1,1,true);
                var pt=new Point(targetCell.Left+13,targetCell.Top+9);
                MouseAt(g,0x201,pt);MouseAt(g,0x202,pt);
                check(Closed() && g.CurrentRow.Index==1,test+" · single click selects");
                string id=RowId42(g.CurrentRow.Tag);
                MouseAt(g,0x203,pt);MouseAt(g,0x202,pt);
                Card(id,test).Close();Pump();
                check(g.CurrentRow.Index==1,test+" · return");
            }

            var request=Checks428.Coach(game);
            request.Seen=true;
            pages.SelectedTab=inbox;RefreshAll(null);Pump();
            void Mail(ClubMessage m)
            {
                var row=letters.Items.Cast<ListViewItem>().Single(i=>i.Tag==m);
                row.Selected=row.Focused=true;row.EnsureVisible();ShowLetter();Pump();
                check(searchMail428.Visible && SelectedLetter==m,"inbox action · "+searchMail428.Text);
            }
            Mail(request);
            shot(this,"coach-inbox");
            Consult64(request);Pump();
            var staff=Desks.OfType<StaffDesk64>().Single();
            Button(staff,"Поручить поиск скаутам").PerformClick();Pump();
            check(Desks.OfType<SearchDesk428>().Count()==1,"direct search from staff consultation");
            staff.Close();
            searchMail428.PerformClick();Pump();
            var find=Desks.OfType<SearchDesk428>().Single();
            check(find.Tabs.SelectedIndex==0 && Descendants14(find).OfType<ComboBox>().Any(x=>x.Text=="Центр"),"coach → editable centre form");
            shot(find,"search");
            var yes=Button(find,"Подтвердить поиск");
            ConfirmSkip426(find,yes,DialogResult.Yes);
            Pump();check(game.Searches428.Count==1 && find.Tabs.SelectedIndex==1,"confirmation via common order");
            var j=game.Searches428.Single();
            var another=new Criteria428{Pos=3,League=3,From=48,To=55,Must=49};
            check(Decision231.Local(game,Checks428.Search(game,another)).Ok,"queue second request for another position");
            game.Day=j.Start+3;find.RefreshPage(game.SearchesPage428());Pump();
            check(find.Controls.Find("Queue428",true).Single().Text.Contains("В очереди"),"ongoing search and queue in one view");
            ShotAfterProgress(find,"progress");find.Close();
            game.Day=j.Due;game.FinishSearches428();
            game.Inbox.Last().Seen=true;
            RefreshAll(null);Pump();Mail(request);
            check(searchMail428.Text.Contains("отчёт"),"original request links to report");
            Mail(game.Inbox.Last());
            searchMail428.PerformClick();Pump();
            find=Desks.OfType<SearchDesk428>().Single();
            ShotAfterProgress(find,"report");
            check(find.Hits.Rows.Count>=2,"ranked results in inbox report");
            GridPick(find.Hits,"result");
            find.RefreshPage(game.SearchesPage428());
            check(find.Hits.CurrentRow.Index==1,"report selection survives a club refresh");
            var cell=find.Hits.CurrentRow.Cells[2];
            string priorClub=(string)cell.Value;
            string longClub=Hockey.Clubs.Where(x=>!string.IsNullOrEmpty(x)).OrderByDescending(x=>x.Length).First()+" · ВХЛ";
            cell.Value=longClub;Pump();
            check(cell.OwningRow.Height>=cell.OwningRow.GetPreferredHeight(cell.RowIndex,DataGridViewAutoSizeRowMode.AllCells,true) &&
                cell.InheritedStyle.WrapMode==DataGridViewTriState.True,"long club wraps in a report");
            cell.Value=priorClub;Pump();
            var watched=find.Pick.Id;
            Button(find,"Назначить скаута").PerformClick();Pump();
            var picker=Desks.Single(x=>x.Name=="ScoutPickerV2");
            check((string)picker.Tag==watched && !game.Reports.Any(x=>x.PlayerId==watched),"report → individual picker without charge");
            picker.Close();
            var subject=game.ScoutTarget36(watched);
            var clubBefore=subject.Team;
            game.MovePlayer(subject,clubBefore==1?2:1);
            Button(find,"Карточка игрока").PerformClick();Pump();
            Card(watched,"report after club change").Close();
            game.MovePlayer(subject,clubBefore);
            find.Close();
            var empty=game.Searches428.Last();
            game.Day=empty.Due;game.FinishSearches428();
            OpenSearch428(game.Inbox.Last());Pump();
            find=Desks.OfType<SearchDesk428>().Single();
            check(find.Selected==empty && !find.Hits.Visible && Descendants14(find).OfType<TextBox>().Any(x=>x.Visible && x.Text.Contains("Совпадений нет")),
                "empty search gives reasons and edit action");
            ShotAfterProgress(find,"empty");find.Close();
            OpenDepartment9();Pump();
            var dept=Desks.Single(x=>x.Name=="IntelOffice9");
            Button(dept,"Найти игроков").PerformClick();Pump();
            find=Desks.OfType<SearchDesk428>().Single();
            check(Descendants14(find).OfType<ComboBox>().Any(x=>x.Text=="Задание менеджера" && x.Items.Count>1),
                "manual search with active coach choices");
            find.ClientSize=new Size(780,510);Pump();shot(find,"search-small");
            find.Close();dept.Close();

            var forward=game.Players.First(p=>p.Team==game.Club && p.Position=="Нападающий" && !p.Relief);
            // Controlled fixture. Use the same monthly observer and card as the game.
            for(int i=1;i<=3;i++)
            {
                game.Day=(new DateTime(2026,8+i,1)-Fixture.Start).Days;
                forward.Overall++;forward.Attributes[0]++;forward.Attributes[4]--;
                forward.Profile31.Points[0]++;forward.Profile31.Points[1]--;forward.Profile31.Points[2]++;
                game.TrendsDay428();
            }
            OpenProgress(false);Pump();
            var team=Desks.Single(x=>x.Text=="Динамика сезона");
            var grid=team.Controls.OfType<DataGridView>().Single();
            grid.CurrentCell=grid.Rows.Cast<DataGridViewRow>().Single(r=>RowId42(r.Tag)==forward.Id).Cells[0];
            Button(team,"Динамика игрока").PerformClick();Pump();
            var profile=Card(forward.Id,"team dynamics");
            var tabs=profile.Controls.OfType<TabControl>().Single();
            var trend=Descendants14(profile).OfType<TrendDesk428>().Single();
            check(tabs.SelectedIndex==2 && trend.Skills.Rows.Count==30 && trend.Series.Points.Count==4,"one-click dynamics, 6 groups + 24 skills");
            shot(profile,"trend");
            trend.Changes.Checked=true;Pump();
            check(trend.Skills.Rows.Count==5,"only changed values");
            shot(profile,"trend-changes");
            tabs.SelectedIndex=1;Pump();
            check(Descendants14(profile).OfType<ListView>().Any(x=>x.Name=="SeasonLines51"),"integrated season statistics");
            profile.Close();team.Close();
            var foreign=game.Players.First(p=>p.Team==1 && p.Position=="Вратарь");
            game.LearnClub9(game.Club,foreign,1);
            game.Day+=15;game.LearnClub9(game.Club,foreign,3);
            OpenProfile(foreign);SelectTrend428(foreign);Pump();
            var goalie=Card(foreign.Id,"foreign goalie");
            trend=Descendants14(goalie).OfType<TrendDesk428>().Single();
            check(trend.Skills.Rows.Count==Skills31.Goalies.Length && trend.Skills.Rows.Cast<DataGridViewRow>()
                .All(r=>r.Cells[2].Value.ToString().Contains("–")),"foreign goalie has only ranges");
            shot(goalie,"goalie");goalie.Close();

            game=Career.NewOffice31(0,42191,true);
            OpenFarm(7);Pump();
            var farm=Desks.Single(f=>f.Text=="ВХЛ и резерв");
            var v=Descendants14(farm).OfType<SortableTable>().Single();
            var pos=Descendants14(farm).OfType<ComboBox>().Single(x=>x.Items.Contains("Все амплуа"));
            var club=Descendants14(farm).OfType<ComboBox>().Single(x=>x.Items.Contains("Все клубы ВХЛ"));
            foreach(bool own in new[]{true,false})
            {
                Button(farm,"Составы ВХЛ").PerformClick();pos.SelectedIndex=0;club.SelectedIndex=0;Pump();
                var row=v.Items.Cast<ListViewItem>().Last(i=>i.Tag is Player a && (a.Team==game.Club)==own &&
                    !a.Relief && !a.Retired && a.Position==(own?"Нападающий":"Вратарь"));
                var p=(Player)row.Tag;
                string t=row.SubItems[1].Text;
                club.SelectedItem=t;pos.SelectedItem=p.Position;Pump();
                Pick(v,v.Items.Cast<ListViewItem>().Single(i=>i.Tag==p),"VHL roster "+own,own);
                game.VhlStats.Add(new VhlStat{Id=p.Id,Name=p.Name,Position=p.Position,Team=game.PlayingV7(p),Year=game.SeasonYear,Games=1,Minutes=20});
                Button(farm,"Статистика ВХЛ").PerformClick();Pump();
                Pick(v,v.Items.Cast<ListViewItem>().Single(i=>RowId42(i.Tag)==p.Id),"VHL stats "+own,!own);
                check(pos.Text==p.Position && club.Text==t,"VHL filters and team preserved");
            }
            Button(farm,"Резерв").PerformClick();pos.SelectedIndex=0;Pump();
            Pick(v,v.Items.Cast<ListViewItem>().Last(x=>x.Tag is Player p && !p.Relief),"reserve");
            farm.Close();
            OpenAcademy41();Pump();
            var academy=Desks.Single(f=>f.Text=="МХЛ и академия");
            tabs=academy.Controls.OfType<TabControl>().Single();
            pos=Descendants14(academy).OfType<ComboBox>().Single(x=>x.Items.Contains("Все амплуа"));
            var schools=Career.JuniorClubs41();
            club=Descendants14(academy).OfType<ComboBox>().First(x=>x.Items.Count==schools.Length);
            foreach(bool own in new[]{true,false})
            {
                tabs.SelectedIndex=0;
                var p=game.Youth41.First(x=>(x.Team==game.Club)==own && !x.Retired && !x.Relief &&
                    x.Position==(own?"Защитник":"Вратарь"));
                var t=Array.FindIndex(schools,x=>int.Parse(x[0])==p.JuniorClub41);
                var twin=game.Youth41.First(x=>x!=p && x.JuniorClub41==p.JuniorClub41 && x.Position==p.Position);
                twin.Name=p.Name;
                club.SelectedIndex=t;pos.SelectedItem=p.Position;Pump();
                var list=tabs.SelectedTab.Controls.OfType<SortableTable>().Single();
                Pick(list,list.Items.Cast<ListViewItem>().Single(i=>i.Tag==p),own?"MHL own":"MHL other goalie",own);
                Pick(list,list.Items.Cast<ListViewItem>().Single(i=>i.Tag==twin),"namesake "+own);
                game.JuniorStats41.Add(new JuniorStat41{Id=p.Id,Name=p.Name,Position=p.Position,Team=p.JuniorClub41,Year=game.SeasonYear,Games=1,Minutes=20});
                tabs.SelectedIndex=1;Pump();
                list=tabs.SelectedTab.Controls.OfType<SortableTable>().Single();
                Pick(list,list.Items.Cast<ListViewItem>().Single(i=>RowId42(i.Tag)==p.Id),"MHL stats "+own);
                check(pos.Text==p.Position && club.SelectedIndex==t && tabs.SelectedIndex==1,"school, filter, stats tab preserved");
            }
            academy.Close();
            OpenYouthMarket9();Pump();
            var market=Desks.Single(f=>f.Text==YouthCaption9);
            GridPick((DataGridView)market.Controls.Find("YouthGrid9",true).Single(),"youth market");market.Close();
            game.Watchlist.Add(game.Youth41.First(x=>x.Team!=0 && !x.Retired).Id);
            OpenScoutTab36(4);Pump();
            var hub=Desks.Single(f=>f.Name=="ScoutHubV2");
            var tracked=Descendants14(hub).OfType<SortableTable>().Single(x=>x.Visible);
            Pick(tracked,tracked.Items[0],"tracked juniors");
            var bounds=tracked.Items[0].Bounds;
            typeof(Control).GetMethod("OnMouseUp",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                .Invoke(tracked,new object[]{new MouseEventArgs(MouseButtons.Right,1,24,bounds.Top+bounds.Height/2,0)});
            Pump();
            check(Closed() && currentActions42?.Visible==true && (string)currentActions42.Tag==RowId42(tracked.Items[0].Tag),
                "right click keeps existing menu and opens no extra card");
            currentActions42.Close();
            hub.Close();

            foreach(int division in new[]{1,2})
            {
                OpenSeason82(game.SeasonYear,division);Pump();
                var overview=Desks.Single(f=>f.Name=="LeagueOverview82");
                tabs=overview.Controls.OfType<TabControl>().Single();
                tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Составы сейчас");Pump();
                var players=(SortableTable)overview.Controls.Find("LeagueRoster86",true).Single();
                var player=players.Items.Cast<ListViewItem>().First(i=>i.SubItems[2].Text=="Нападающий");
                var id=(string)player.Tag;
                string name=player.Text;
                var filter=overview.Controls.Find("LeagueClub22",true).Single().Parent.Controls.OfType<TextBox>().Single();
                filter.Text=name;Pump();
                Pick(players,players.Items.Cast<ListViewItem>().Single(i=>(string)i.Tag==id),"league "+division+" squad",division==1);
                var fixture=Projection.Year(game,game.SeasonYear);
                var d=fixture.Divisions[division];
                d.Players=new[]{new StatRow{Id=id,Name=name,Club=d.Table[0].Club,Games=1,Goals=1}};
                var listed=LocalPool24();
                ((Action<SeasonData,PlayerRow[]>)overview.Tag)(fixture,listed.Concat(Projection.Additional36(game,listed.Select(x=>x.Id))).ToArray());
                tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Игроки и лидеры");Pump();
                var leaders=tabs.SelectedTab.Controls.OfType<SortableTable>().Single();
                Pick(leaders,leaders.Items[0],"league "+division+" stats",division==2);
                check(filter.Text==name && tabs.SelectedTab.Text=="Игроки и лидеры","league name filter and tab");
                overview.Close();
            }
            int vclub=Registry7.VSlot(game.VhlStats.First().Team);
            OpenClub(vclub,this);Pump();
            var rosterDesk=Desks.Single(f=>f.Text==Hockey.Clubs[vclub]+" · клуб");
            var rosterList=rosterDesk.Controls.OfType<SortableTable>().Single();
            Pick(rosterList,rosterList.Items[0],"VHL club");
            rosterDesk.Close();

            var longName=game.Players.First(p=>p.Team==game.Club && !p.Relief);
            longName.Name="Александр Александров-Добровольский";
            using(var g=CreateGraphics())
            {
                foreach(int dpi in new[]{120,144})
                {
                    LayoutWorkspace21(dpi,g.DpiX);Pump();
                    OpenSearch428();Pump();
                    find=Desks.OfType<SearchDesk428>().Single();
                    yes=Button(find,"Подтвердить поиск");
                    check(yes.Width>=TextRenderer.MeasureText(yes.Text,yes.Font).Width && find.Font.Size>11,
                        "search with scaled text "+dpi);
                    if(dpi==144)shot(find,"search-150");
                    find.Close();
                    OpenProfile(longName);SelectTrend428(longName);Pump();
                    profile=Card(longName.Id,"scaled "+dpi);
                    trend=Descendants14(profile).OfType<TrendDesk428>().Single();
                    check(trend.Skills.Visible && trend.Skills.DisplayedRowCount(false)>2 &&
                        trend.Controls.Find("Identity428",true).Single().Text.Contains(longName.Name),"scaled trend and long name "+dpi);
                    if(dpi==144)shot(profile,"trend-150");
                    profile.Close();
                }
                LayoutWorkspace21(g.DpiX,g.DpiX);
            }
            string path=System.IO.Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME"),"hotseat428.xml");
            var people=new[]{0,1}.Select(i=>new Registration{Club=i,Name="GM"+i,Pin="TEST"+i}).ToArray();
            using(var room=Session.Create(path,2,false,people,42191))
            {
                var user=room.Enter(0,people[0].Pin);
                var state=room.Handle(user,new Query{Kind="sync"}).View;
                var q=new Criteria428{Pos=1,League=3,Must=33};
                var order=Order.Make(state,"search428","manual").With(arg:q.Code);
                order.Ref23=state.Sport.Department9.Search.Plan(q).Stamp;
                check(room.Handle(user,DeskCommands231.Request(order)).Result.Ok,"hotseat manual order");
                room.Model.Day=room.Model.Searches428.Single().Due;
                room.Model.FinishSearches428();
                using(var desk=new CoopDesk(query=>room.Handle(user,query),true,true,null))
                {
                    void Wait()
                    {
                        Application.DoEvents();
                        while(desk.Busy){System.Threading.Thread.Sleep(10);Application.DoEvents();}
                    }
                    desk.Show();Wait();
                    var button=Button(desk,"Найти игроков");
                    desk.Tabs.SelectedTab=button.FindPage26();Pump();
                    button.PerformClick();Wait();
                    find=desk.OwnedForms.OfType<SearchDesk428>().Single();
                    find.Tabs.SelectedIndex=1;Pump();
                    var hits=find.Hits;
                    var area=hits.GetCellDisplayRectangle(1,1,true);
                    var pt=new Point(area.Left+14,area.Top+10);
                    MouseAt(hits,0x201,pt);MouseAt(hits,0x202,pt);Wait();
                    check(hits.CurrentRow.Index==1 && desk.OwnedForms.Length==1,"hotseat single click");
                    string picked=find.Pick.Id;
                    MouseAt(hits,0x203,pt);MouseAt(hits,0x202,pt);Wait();
                    profile=desk.OwnedForms.Single(f=>f.Controls.Find("ProfileTabs428",true).Any());
                    tabs=profile.Controls.OfType<TabControl>().Single();
                    tabs.SelectedIndex=2;Pump();
                    trend=Descendants14(profile).OfType<TrendDesk428>().Single();
                    check(trend.Series.Id==picked && trend.Series.Estimate,"hotseat report → MHL card and scout ranges");
                    profile.Close();Wait();
                    check(find.Visible && find.Pick.Id==picked && find.Tabs.SelectedIndex==1,"return to hotseat report with selection");
                }
            }
        }
    }
}
