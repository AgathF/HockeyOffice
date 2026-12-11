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
            using(var f=new Form{Text="Сезон КХЛ 2026/27",Size=new Size(880,640),MinimumSize=new Size(650,460),Font=Font,StartPosition=FormStartPosition.CenterParent}){
                var tabs=new TabControl{Dock=DockStyle.Fill};
                var calendar=new TabPage("Календарь");var table=new TabPage("Таблица");var cup=new TabPage("Кубок Гагарина");
                tabs.TabPages.AddRange(new[]{calendar,table,cup});
                Func<TabPage,string[],ListView> grid=(page,columns)=>{
                    var list=new ListView{View=View.Details,FullRowSelect=true,Dock=DockStyle.Fill,HideSelection=false};
                    foreach(string name in columns)list.Columns.Add(name,name=="Хозяева"||name=="Гости"||name=="Клуб"?165:name=="Стадия"?160:name=="Дата"?92:70);
                    page.Controls.Add(list);return list;
                };
                var schedule=grid(calendar,new[]{"Дата","Хозяева","Гости","Счёт","Стадия"});
                var travel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=68,Padding=new Padding(4)};
                var next=game.NextClubGame();
                var picker=new DateTimePicker{Format=DateTimePickerFormat.Short,Width=113,Value=next==null?game.Date.AddDays(1):Fixture.Start.AddDays(next.Day)};
                var skip=new Button{Text="Симулировать до даты",AutoSize=true};
                travel.Controls.Add(picker);travel.Controls.Add(skip);
                travel.Controls.Add(new Label{AutoSize=true,Margin=new Padding(6,7,0,0),Text="Включая игры своего клуба в выбранный день."});
                calendar.Controls.Add(travel);
                var ranking=grid(table,new[]{"Место","Клуб","И","В","ВО","ВБ","Шайбы","Очки"});
                var series=grid(cup,new[]{"Стадия","Хозяева","Гости","Серия"});
                LinkClubTable(schedule,f,1,2);LinkClubTable(ranking,f,1);LinkClubTable(series,f,1,2);
                var clubFilter=Choice(new[]{"Все клубы"}.Concat(Hockey.Clubs).ToArray());clubFilter.Dock=DockStyle.Top;clubFilter.SelectedIndex=game.Club+1;calendar.Controls.Add(clubFilter);
                var conference=Choice(new[]{"Общая таблица","Запад","Восток"});conference.Dock=DockStyle.Top;conference.SelectedIndex=0;table.Controls.Add(conference);
                var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,Padding=new Padding(5),AutoScroll=true};
                actions.Controls.Add(new Label{Text="Вратарь на ближайшую игру",AutoSize=true,Margin=new Padding(2,7,5,0)});
                var keepers=game.Players.Where(p=>p.Team==game.Club&&p.Position=="Вратарь").ToArray();
                bool updatingGoalies=false;
                var goalie=Choice(new[]{"Выбор тренера"}.Concat(keepers.Select(p=>p.Name)).ToArray());goalie.Width=175;
                goalie.SelectedIndex=Array.FindIndex(keepers,p=>p.Id==game.NextStartingGoalie)+1;actions.Controls.Add(goalie);
                var advance=new Button{Text="Следующий день",AutoSize=true};actions.Controls.Add(advance);
                var date=new Label{AutoSize=true,Margin=new Padding(7,7,0,0)};actions.Controls.Add(date);
                var cupNote=new Label{Dock=DockStyle.Top,Height=32,Padding=new Padding(4)};cup.Controls.Add(cupNote);
                Action render=()=>{
                    updatingGoalies=true;
                    keepers=game.Players.Where(p=>p.Team==game.Club&&p.Position=="Вратарь").ToArray();
                    goalie.Items.Clear();goalie.Items.Add("Выбор тренера");
                    foreach(var keeper in keepers)goalie.Items.Add(keeper.Name+(keeper.ReturnDay>game.Day?" · травма":""));
                    goalie.SelectedIndex=Array.FindIndex(keepers,p=>p.Id==game.NextStartingGoalie)+1;updatingGoalies=false;
                    date.Text=game.DateOf(game.Day);int filter=clubFilter.SelectedIndex-1;
                    var seasonEnd=new DateTime(2027,7,31);
                    skip.Enabled=picker.Enabled=game.Date<seasonEnd;
                    if(skip.Enabled){picker.MaxDate=seasonEnd;picker.MinDate=game.Date.AddDays(1);}
                    var played=game.Games.Where(m=>m.Stage!=0).ToDictionary(m=>m.Day+"|"+m.Home+"|"+m.Visitors);
                    var fixtures=Fixture.Regular.Select(x=>new[]{x.Day,x.Home,x.Away,1}).ToList();
                    fixtures.AddRange(game.Games.Where(m=>m.Stage>=2).Select(m=>new[]{m.Day,m.Home,m.Visitors,m.Stage}));
                    fixtures.AddRange(game.Series.Where(s=>s.Champion()<0).Select(s=>new[]{s.NextDay(),s.Venue(),s.Venue()==s.Home?s.Away:s.Home,s.Stage}));
                    schedule.BeginUpdate();schedule.Items.Clear();ListViewItem near=null;
                    foreach(var x in fixtures.Where(v=>filter<0||v[1]==filter||v[2]==filter).OrderBy(v=>v[0])){
                        PeriodGame m;played.TryGetValue(x[0]+"|"+x[1]+"|"+x[2],out m);
                        string score=m==null?"—":m.Score[0]+":"+m.Score[1]+(m.Forfeit?" тех.":m.Shootout?" Б":m.OvertimeSeconds>0?" ОТ":"");
                        var row=new ListViewItem(new[]{game.DateOf(x[0]),Hockey.Clubs[x[1]],Hockey.Clubs[x[2]],score,Career.StageName(x[3])});
                        row.Tag=m;row.Name=x[0].ToString();schedule.Items.Add(row);if(m!=null)row.ForeColor=Color.MidnightBlue;if(near==null&&x[0]>=game.Day)near=row;
                    }
                    schedule.EndUpdate();if(near!=null)schedule.TopItem=near;
                    ranking.Items.Clear();int place=0;foreach(var r in game.Standings().Where(v=>conference.SelectedIndex==0||Fixture.West.Contains(v.Club)==(conference.SelectedIndex==1))){
                        ranking.Items.Add(new ListViewItem(new[]{(++place).ToString(),Hockey.Clubs[r.Club],r.Played.ToString(),r.Wins.ToString(),r.Overtime.ToString(),r.Shootouts.ToString(),r.For+":"+r.Against,r.Points.ToString()}));
                    }
                    series.Items.Clear();
                    foreach(var pair in game.Series)series.Items.Add(new ListViewItem(new[]{Career.StageName(pair.Stage),Hockey.Clubs[pair.Home],Hockey.Clubs[pair.Away],pair.Wins(pair.Home)+":"+pair.Wins(pair.Away)}));
                    var final=game.Series.FirstOrDefault(p=>p.Stage==5);
                    cupNote.Text=final!=null&&final.Champion()>=0?"Обладатель Кубка Гагарина — "+Hockey.Clubs[final.Champion()]:game.Series.Count>0?"Серии до четырёх побед.":"После регулярного чемпионата выходят по восемь клубов от каждой конференции.";
                };
                schedule.SelectedIndexChanged+=(s,e)=>{
                    if(schedule.SelectedItems.Count==0 || !picker.Enabled)return;
                    int day=int.Parse(schedule.SelectedItems[0].Name);
                    if(day>game.Day)picker.Value=Fixture.Start.AddDays(day);
                };
                skip.Click+=(s,e)=>{RunCalendar(f,(picker.Value.Date-Fixture.Start).Days);render();};
                schedule.DoubleClick+=(s,e)=>{
                    var row=schedule.SelectedItems.Cast<ListViewItem>().FirstOrDefault();var m=row==null?null:row.Tag as PeriodGame;
                    if(m==null)return;
                    using(var sheet=new Form{Text=game.DateOf(m.Day)+" · "+Hockey.Clubs[m.Home]+" — "+Hockey.Clubs[m.Visitors],Size=new Size(780,570),Font=Font,StartPosition=FormStartPosition.CenterParent}){
                        var lines=new List<string>{Career.StageName(m.Stage)+" · "+m.Score[0]+":"+m.Score[1]+" · "+m.Outcome()};
                        if(!m.Forfeit){lines.Add(MatchForecast(m));lines.Add(MatchFigures(m));lines.AddRange(m.ShotDetails());}
                        foreach(int side in new[]{0,1}){
                            lines.Add("");lines.Add(Hockey.Clubs[m.TeamAt(side)]);
                            foreach(var player in m.Squad.Where(p=>p.Side==side&&p.Played).OrderByDescending(p=>p.IceSeconds))
                                lines.Add("№"+player.Jersey+" "+player.Name+" · "+MatchPlayer.Clock(player.IceSeconds)+(player.Goalie?" · сейвы "+player.Saves:" · "+player.Goals+" Г + "+player.Assists+" П"));
                        }
                        lines.Add("");lines.AddRange(m.Events);
                        sheet.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Lines=lines.ToArray()});
                        sheet.ShowDialog(f);
                    }
                };
                goalie.SelectedIndexChanged+=(s,e)=>{if(updatingGoalies)return;game.NextStartingGoalie=goalie.SelectedIndex>0?keepers[goalie.SelectedIndex-1].Id:null;Saves.Write(game,activeSave);};
                advance.Click+=(s,e)=>{ManualDay(f);render();};
                clubFilter.SelectedIndexChanged+=(s,e)=>render();conference.SelectedIndexChanged+=(s,e)=>render();
                f.Controls.Add(tabs);f.Controls.Add(actions);f.Shown+=(s,e)=>render();f.ShowDialog(this);RefreshAll(null);
            }
        }
    }
}
