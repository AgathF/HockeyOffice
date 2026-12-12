using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    partial class Office
    {
        void OpenLeague()
        {
            {
                var f=new Form{Text="Сезон КХЛ",Size=new Size(980,770),MinimumSize=new Size(760,640),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var tabs=new TabControl{Dock=DockStyle.Fill};
                var calendar=new TabPage("Календарь");var table=new TabPage("Таблица");var cup=new TabPage("Кубок Гагарина");
                var honours=new TabPage("Награды");var coaches=new TabPage("Вклад тренера");
                var stats=new TabPage("Статистика игроков");
                var leaders=new ScoringTable();stats.Controls.Add(leaders);
                tabs.TabPages.AddRange(new[]{calendar,table,cup,honours,coaches,stats});
                Func<TabPage,string[],ListView> grid=(page,columns)=>{
                    var list=new ListView{View=View.Details,FullRowSelect=true,Dock=DockStyle.Fill,HideSelection=false};
                    foreach(string name in columns)list.Columns.Add(name,name=="Хозяева"||name=="Гости"||name=="Клуб"?165:name=="Стадия"?160:name=="Дата"?92:70);
                    page.Controls.Add(list);return list;
                };
                var prizes=grid(honours,new[]{"Номинация","Игрок","Результат"});prizes.Columns[0].Width=205;prizes.Columns[1].Width=245;prizes.Columns[2].Width=330;
                var source=Choice(new[]{"Выбранный сезон карьеры","КХЛ 2025/26 · реальные итоги"});source.Dock=DockStyle.Top;honours.Controls.Add(source);
                var prizeNote=new Label{Dock=DockStyle.Top,Height=40};honours.Controls.Add(prizeNote);
                var impacts=grid(coaches,new[]{"Тренер","Минуты","Δ xG за 60"});impacts.Columns[0].Width=235;impacts.Columns[1].Width=110;impacts.Columns[2].Width=130;
                coaches.Controls.Add(new Label{Dock=DockStyle.Top,Height=48,Text="Разница xG с другими тренерами в сходных сменах: сила пятёрок, зона, большинство, счёт и домашний лёд. Малые выборки приближены к нулю. Общий эффект тренера и команды."});
                var schedule=grid(calendar,new[]{"Дата","Хозяева","Гости","Счёт","Стадия","Результат"});schedule.Columns[5].Width=112;
                var month=new HockeyMonth(game){Visible=false,Dock=DockStyle.Fill};
                calendar.Controls.Add(month);
                var toggle=new Button{AutoSize=true};
                var travel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=69,AutoScroll=true,Padding=new Padding(4)};
                var next=game.NextClubGame();
                var picker=new DateTimePicker{Format=DateTimePickerFormat.Short,Width=113,Value=next==null?game.Date.AddDays(1):Fixture.Start.AddDays(next.Day)};
                var skip=new Button{Text="Симулировать до даты",AutoSize=true};
                travel.Controls.Add(toggle);travel.Controls.Add(picker);travel.Controls.Add(skip);
                travel.Controls.Add(new Label{AutoSize=true,Margin=new Padding(6,7,0,0),Text="Симуляция остановится до матчей выбранного дня."});
                calendar.Controls.Add(travel);
                var ranking=new LeagueStandings();table.Controls.Add(ranking);
                var series=grid(cup,new[]{"Стадия","Хозяева","Гости","Серия"});
                var clubFilter=Choice(new[]{"Все клубы"}.Concat(Hockey.Clubs).ToArray());clubFilter.Dock=DockStyle.Top;clubFilter.SelectedIndex=game.Club+1;calendar.Controls.Add(clubFilter);
                var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(5),AutoScroll=true};
                actions.Controls.Add(new Label{Text="Вратарь на ближайшую игру",AutoSize=true,Margin=new Padding(2,7,5,0)});
                var keepers=game.Players.Where(p=>p.Team==game.Club&&p.Position=="Вратарь").ToArray();
                bool updatingGoalies=false;
                var goalie=Choice(new[]{"Выбор тренера"}.Concat(keepers.Select(p=>p.Name)).ToArray());goalie.Width=175;
                goalie.SelectedIndex=Array.FindIndex(keepers,p=>p.Id==game.NextStartingGoalie)+1;actions.Controls.Add(goalie);
                var advance=new Button{Text="Следующий день",AutoSize=true};actions.Controls.Add(advance);
                var date=new Label{AutoSize=true,Margin=new Padding(7,7,0,0)};actions.Controls.Add(date);
                var cupNote=new Label{Dock=DockStyle.Top,Height=32,Padding=new Padding(4)};cup.Controls.Add(cupNote);
                var seasonChoice=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
                int shownYear=game.SeasonYear,lastYear=0;bool fillingYears=false;
                Action render=()=>{
                    if(lastYear!=game.SeasonYear){
                        fillingYears=true;seasonChoice.Items.Clear();
                        foreach(int y in game.PastSeasons.Select(b=>b.Year).Concat(new[]{game.SeasonYear}).Reverse())
                            seasonChoice.Items.Add(Career.SeasonName(y));
                        shownYear=lastYear=game.SeasonYear;seasonChoice.SelectedIndex=0;fillingYears=false;
                    }
                    f.Text="Сезон КХЛ "+Career.SeasonName(shownYear);
                    var bracket=game.Bracket(shownYear);
                    var seasonGames=game.SeasonMatches(shownYear);
                    if(tabs.SelectedTab==stats)leaders.ShowSeason(seasonGames);
                    if(tabs.SelectedTab==honours){
                        bool history=source.SelectedIndex==1,finished=bracket.Any(p=>p.Stage==5 && p.Champion()>=0);
                        prizeNote.Text=history?"Итоги КХЛ. Лидер по передачам — статистическая категория.":(finished?"Лауреаты сезона. ":"Текущие лидеры регулярного чемпионата. ")+"Вратарь: от 900 минут, сейвы сверх среднего.";
                        prizes.Items.Clear();foreach(var row in history?SeasonHonours.History:SeasonHonours.Rows(seasonGames))prizes.Items.Add(new ListViewItem(row));
                    }
                    if(tabs.SelectedTab==coaches){impacts.Items.Clear();foreach(var row in CoachImpact.Rows(seasonGames))impacts.Items.Add(new ListViewItem(row));}
                    updatingGoalies=true;
                    keepers=game.Players.Where(p=>p.Team==game.Club&&p.Position=="Вратарь").ToArray();
                    goalie.Items.Clear();goalie.Items.Add("Выбор тренера");
                    foreach(var keeper in keepers)goalie.Items.Add(keeper.Name+(keeper.ReturnDay>game.Day?" · травма":""));
                    goalie.SelectedIndex=Array.FindIndex(keepers,p=>p.Id==game.NextStartingGoalie)+1;updatingGoalies=false;
                    advance.Text=game.PendingFixtures?"Играть сегодня":"Следующий день";date.Text=game.DateOf(game.Day);int filter=clubFilter.SelectedIndex-1;
                    var seasonEnd=new DateTime(game.SeasonYear+2,7,31);
                    skip.Enabled=picker.Enabled=game.Date<seasonEnd;
                    if(skip.Enabled){picker.MaxDate=seasonEnd;picker.MinDate=game.Date.AddDays(1);}
                    var played=seasonGames.Where(m=>m.Stage!=0).ToDictionary(m=>m.Day+"|"+m.Home+"|"+m.Visitors);
                    var fixtures=game.Schedule(shownYear).Select(x=>new[]{x.Day,x.Home,x.Away,1}).ToList();
                    fixtures.AddRange(seasonGames.Where(m=>m.Stage>=2).Select(m=>new[]{m.Day,m.Home,m.Visitors,m.Stage}));
                    fixtures.AddRange(bracket.Where(s=>s.Champion()<0).Select(s=>new[]{s.NextDay(),s.Venue(),s.Venue()==s.Home?s.Away:s.Home,s.Stage}));
                    month.RefreshMonth(shownYear,filter,fixtures,played);
                    month.Visible=game.MonthCalendar;schedule.Visible=!game.MonthCalendar;
                    toggle.Text=game.MonthCalendar?"Списком":"По месяцам";
                    schedule.BeginUpdate();schedule.Items.Clear();ListViewItem near=null;
                    foreach(var x in fixtures.Where(v=>filter<0||v[1]==filter||v[2]==filter).OrderBy(v=>v[0])){
                        PeriodGame m;played.TryGetValue(x[0]+"|"+x[1]+"|"+x[2],out m);
                        string score=m==null?"—":m.Score[0]+":"+m.Score[1]+(m.Forfeit?" тех.":m.Shootout?" Б":m.OvertimeSeconds>0?" ОТ":"");
                        var row=new ListViewItem(new[]{game.DateOf(x[0]),Hockey.Clubs[x[1]],Hockey.Clubs[x[2]],score,Career.StageName(x[3]),""});
                        row.Tag=m;row.Name=x[0].ToString();schedule.Items.Add(row);if(m!=null){
                            int club=filter<0?game.Club:filter;
                            if((m.Home==club||m.Visitors==club)&&m.Score[0]!=m.Score[1]){
                                bool won=(m.Home==club)==(m.Score[0]>m.Score[1]);
                                row.ForeColor=won?Color.DarkGreen:Color.DarkRed;
                                row.BackColor=won?Color.Honeydew:Color.MistyRose;
                                row.SubItems[5].Text=won?"Победа":"Поражение";
                                row.UseItemStyleForSubItems=false;
                                foreach(ListViewItem.ListViewSubItem cell in row.SubItems){cell.ForeColor=row.ForeColor;cell.BackColor=row.BackColor;}
                            }
                        }if(near==null&&x[0]>=game.Day)near=row;
                    }
                    schedule.EndUpdate();if(near!=null)schedule.TopItem=near;
                    ranking.ShowRows(game.Standings(shownYear));
                    series.Items.Clear();
                    foreach(var pair in bracket)series.Items.Add(new ListViewItem(new[]{Career.StageName(pair.Stage),Hockey.Clubs[pair.Home],Hockey.Clubs[pair.Away],pair.Wins(pair.Home)+":"+pair.Wins(pair.Away)}));
                    var final=bracket.FirstOrDefault(p=>p.Stage==5);
                    cupNote.Text=final!=null&&final.Champion()>=0?"Обладатель Кубка Гагарина — "+Hockey.Clubs[final.Champion()]:bracket.Count>0?"Серии до четырёх побед.":"После регулярного чемпионата выходят по восемь клубов от каждой конференции.";
                };
                toggle.Click+=(s,e)=>Change(()=>{game.MonthCalendar=!game.MonthCalendar;return "";});
                month.PickDay=d=>{if(picker.Enabled&&d>game.Day)picker.Value=Fixture.Start.AddDays(d);};
                month.ShowGames=d=>{
                    if(!game.MonthCalendar)return;
                    toggle.PerformClick();
                    var row=schedule.Items.Cast<ListViewItem>().FirstOrDefault(x=>x.Name==d.ToString());
                    if(row!=null){schedule.SelectedItems.Clear();row.Selected=true;row.EnsureVisible();schedule.Focus();}
                };
                schedule.SelectedIndexChanged+=(s,e)=>{
                    if(schedule.SelectedItems.Count==0 || !picker.Enabled)return;
                    int day=int.Parse(schedule.SelectedItems[0].Name);
                    if(day>game.Day)picker.Value=Fixture.Start.AddDays(day);
                };
                skip.Click+=(s,e)=>{RunCalendar(f,(picker.Value.Date-Fixture.Start).Days);};
                schedule.DoubleClick+=(s,e)=>{
                    var row=schedule.SelectedItems.Cast<ListViewItem>().FirstOrDefault();var m=row==null?null:row.Tag as PeriodGame;
                    if(m==null)return;
                    {
                var sheet=new Form{Text=game.DateOf(m.Day)+" · "+Hockey.Clubs[m.Home]+" — "+Hockey.Clubs[m.Visitors],Size=new Size(780,570),Font=Font,StartPosition=FormStartPosition.CenterParent};
                        var lines=new List<string>{Career.StageName(m.Stage)+" · "+m.Score[0]+":"+m.Score[1]+" · "+m.Outcome()};
                        if(!m.Forfeit){lines.Add("Голы и опасные моменты");lines.AddRange(m.Moments());lines.Add("");lines.Add(MatchForecast(m));lines.Add(MatchFigures(m));lines.AddRange(m.ShotDetails());}
                        foreach(int side in new[]{0,1}){
                            lines.Add("");lines.Add(Hockey.Clubs[m.TeamAt(side)]);
                            foreach(var player in m.Squad.Where(p=>p.Side==side&&p.Played).OrderByDescending(p=>p.IceSeconds))
                                lines.Add("№"+player.Jersey+" "+player.Name+" · "+MatchPlayer.Clock(player.IceSeconds)+(player.Goalie?" · "+PositionStats.KeeperLine(new[]{player}):" · "+player.Goals+" Г + "+player.Assists+" П"));
                        }
                        if(m.DetailedActions){lines.Add("");lines.Add("Действия игроков");lines.AddRange(m.ActionSummary());}
                        lines.Add("");lines.AddRange(m.Events);
                        var report=new MatchReportBox();sheet.Controls.Add(report);report.Display(string.Join("\r\n",lines),false);
                        var replay=RinkButton(sheet,()=>m);replay.Dock=DockStyle.Bottom;replay.Enabled=m.FrameCount>0;sheet.Controls.Add(replay);
                        ShowDesk(sheet);
                    }
                };
                goalie.SelectedIndexChanged+=(s,e)=>{if(updatingGoalies)return;game.NextStartingGoalie=goalie.SelectedIndex>0?keepers[goalie.SelectedIndex-1].Id:null;Saves.Write(game,activeSave);RefreshAll(Selected==null?null:Selected.Id);RefreshDesks();};
                advance.Click+=(s,e)=>{ManualDay(f);};
                source.SelectedIndexChanged+=(s,e)=>render();tabs.SelectedIndexChanged+=(s,e)=>render();
                clubFilter.SelectedIndexChanged+=(s,e)=>render();
                seasonChoice.SelectedIndexChanged+=(s,e)=>{if(fillingYears||seasonChoice.SelectedIndex<0)return;shownYear=game.SeasonYear-seasonChoice.SelectedIndex;render();};
                f.Controls.Add(tabs);f.Controls.Add(seasonChoice);f.Controls.Add(actions);f.Shown+=(s,e)=>render();ShowDesk(f,render);
            }
        }
    }
}
