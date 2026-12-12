using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class HockeyHistory
    {
        static readonly Lazy<string[][]> History=new Lazy<string[][]>(Read);
        static string[][] Read()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PlayerHistory.csv");
            if(!File.Exists(path))return new string[0][];
            return File.ReadAllLines(path).Skip(1).Select(l=>l.Split(';')).Where(c=>c.Length==11).ToArray();
        }
        public static IEnumerable<string[]> Rows(string id){return History.Value.Where(r=>r[0]==id);}
        public static string PreviousClub(Player p)
        {
            if(p.Retired)return "Завершил игровую карьеру";
            if(p.Team<0)return "Свободный агент";
            var all=Rows(p.Id).Where(r=>r[2]==Hockey.Clubs[p.Team] && r[3]=="КХЛ").ToArray();
            if(all.Length==0)return "Матчи КХЛ за этот клуб до 01.08.2026: нет подтверждённых записей";
            return string.Format("КХЛ за {0} до 01.08.2026: {1} матч. ({2} в регулярке, {3} в плей-офф) по архиву",
                Hockey.Clubs[p.Team],all.Sum(r=>int.Parse(r[5])),all.Where(r=>r[4]=="РЧ").Sum(r=>int.Parse(r[5])),
                all.Where(r=>r[4]=="ПО").Sum(r=>int.Parse(r[5])));
        }
    }
    partial class Office
    {
        void ChooseTraining(Player p,int index){
            if(p.Team!=game.Club||p.TrainingFocus==index)return;
            int before=p.TrainingFocus;
            p.TrainingFocus=index;
            try{Saves.Write(game,activeSave);}
            catch(Exception ex){p.TrainingFocus=before;MessageBox.Show(this,ex.Message,"Не удалось изменить тренировку");}
            RefreshDesks();
        }
        void OpenPlayerHistory(Player p)
        {
            if(p==null)return;
            {
                var dialog=new Form{Text=p.Name+" · история и статистика",ClientSize=new Size(910,480),MinimumSize=new Size(600,360),StartPosition=FormStartPosition.CenterParent,Font=Font};
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                bool keeper=p.Position=="Вратарь";
                var columns=new[]{"Сезон","Клуб","Лига","Этап","И"}.Concat(keeper?
                    new[]{"Бр","ОБ","ПШ","%ОБ","КН","Время"}:new[]{"Г","П","О","Бр","Штр"}).ToArray();
                for(int i=0;i<columns.Length;i++)table.Columns.Add(columns[i],i==0?94:i==1?148:i==2||i==3?90:65);
                var note=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Bottom,Height=65,BackColor=Color.White};
                var top=new Label{Dock=DockStyle.Top,Height=46,Padding=new Padding(6),Text=PositionStats.Current(game,p)};
                var detailed=PositionStats.History[p.Id].ToArray();
                var history=new List<ListViewItem>();
                if(keeper)foreach(var r in detailed){
                    int shots=int.Parse(r[5]),saves=int.Parse(r[6]);
                    history.Add(new ListViewItem(new[]{r[1],r[2],"КХЛ",r[3],r[4]}.Concat(
                        PositionStats.Keeper(shots,saves,shots-saves,int.Parse(r[7]))).ToArray()){Tag=r[8]});
                }
                foreach(var r in HockeyHistory.Rows(p.Id)){
                    if(keeper && r[3]=="КХЛ" && detailed.Any(x=>x[1]==r[1]&&x[3]==r[4]&&x[2]==r[2]))continue;
                    var stats=keeper?new[]{"—","—",r[9],"—","—","—"}:
                        new[]{r[6],r[7],r[6]!=""&&r[7]!=""?(int.Parse(r[6])+int.Parse(r[7])).ToString():"","—",r[8]};
                    history.Add(new ListViewItem(r.Skip(1).Take(5).Concat(stats).Select(v=>v==""?"—":v).ToArray()){Tag=r[10]});
                }
                string[] previous;
                if(!keeper && !history.Any(row=>row.Text=="2025/2026" && row.SubItems[2].Text=="КХЛ" && row.SubItems[3].Text=="РЧ")
                    && Career.PreviousRegular.TryGetValue(p.Id,out previous))
                    history.Add(new ListViewItem(new[]{"2025/2026",previous[2],"КХЛ","РЧ",previous[7],previous[5],previous[6],previous[4],"—","—"}){Tag=previous[8]});
                foreach(var s in game.VhlStats.Where(s=>s.Id==p.Id)){
                    var line=keeper?new[]{(s.Shots-s.Against).ToString(),s.SaveRate,s.Against.ToString(),(60.0*s.Against/Math.Max(1,s.Minutes)).ToString("F2"),s.Minutes+" мин"}:
                        new[]{s.Goals.ToString(),s.Assists.ToString(),(s.Goals+s.Assists).ToString(),"—","—"};
                    history.Add(new ListViewItem(new[]{Career.SeasonName(s.Year),Affiliate.NameOf(s.Team),"ВХЛ",s.Stage==0?"РЧ":"ПО",s.Games.ToString()}.Concat(line).ToArray()){Tag="Карьера ВХЛ · игровое время "+s.Minutes+" мин"});
                }
                var played=from m in game.Games where m.Period==3&&!m.Forfeit from sk in m.Squad where sk.Played&&sk.Id==p.Id
                    let date=Fixture.Start.AddDays(m.Day)
                    group sk by new {Year=date.Month>=8?date.Year:date.Year-1,Team=m.TeamAt(sk.Side),Stage=Math.Min(2,m.Stage)};
                foreach(var g in played){
                    int against=g.Sum(x=>x.Against),saves=g.Sum(x=>x.Saves);
                    var stats=keeper?PositionStats.Keeper(saves+against,saves,against,g.All(x=>x.IceSeconds>0)?g.Sum(x=>x.IceSeconds):0):
                        new[]{g.Sum(x=>x.Goals),g.Sum(x=>x.Assists),g.Sum(x=>x.Goals+x.Assists),g.Sum(x=>x.Shots),g.Sum(x=>x.Minutes)}.Select(n=>n.ToString()).ToArray();
                    history.Add(new ListViewItem(new[]{g.Key.Year+"/"+(g.Key.Year+1),Hockey.Clubs[g.Key.Team],"Карьера",g.Key.Stage==0?"Контрольные":g.Key.Stage==1?"РЧ":"ПО",g.Count().ToString()}.Concat(stats).ToArray()){
                        Tag="Матчи этой карьеры · ББ "+MatchPlayer.Clock(g.Sum(x=>x.PowerSeconds))+" · БМ "+MatchPlayer.Clock(g.Sum(x=>x.KillSeconds))+
                        " · решающие буллиты "+g.Count(x=>x.WinningShootout)+(keeper?"":" · силовые "+g.Sum(x=>x.BodyChecks)+" · штраф за игру "+g.Average(x=>x.Minutes).ToString("F2")+" мин")});
                }
                table.Items.AddRange(history.OrderByDescending(row=>row.Text).ThenBy(row=>row.SubItems[3].Text=="ПО").ToArray());
                string guide=(keeper?"ОБ — отражённые броски, %ОБ — их доля в процентах. КН — пропущенные шайбы за 60 минут игры. ":"Г — голы, П — передачи, О — очки, Бр — броски в створ. ")+"Прочерк — нет данных. Выберите строку для источника.";
                note.Text=guide;
                table.SelectedIndexChanged+=(s,e)=>note.Text=guide+(table.SelectedItems.Count==0?"":"\r\n"+table.SelectedItems[0].Tag);
                top.Height=68;top.Text+="\r\n"+LeagueAssessment.Basis(p)+(p.FaceoffRating>0?" · вбрасывания "+game.VisibleAttribute(p,p.FaceoffRating):"");
                dialog.Controls.Add(table);dialog.Controls.Add(top);dialog.Controls.Add(note);
                if(p.Team==game.Club){
                    var focus=new ComboBox {Dock=DockStyle.Bottom,DropDownStyle=ComboBoxStyle.DropDownList};
                    focus.Items.Add("Индивидуальная тренировка · выбор штаба");
                    foreach(var skill in keeper?Hockey.GoalieSkills:Hockey.Skills)focus.Items.Add("Индивидуальная тренировка · "+skill);
                    focus.SelectedIndex=p.TrainingFocus+1;
                    focus.SelectedIndexChanged+=(s,e)=>ChooseTraining(p,focus.SelectedIndex-1);dialog.Controls.Add(focus);
                    ShowDesk(dialog,()=>{focus.Enabled=p.Team==game.Club;focus.SelectedIndex=p.TrainingFocus+1;});
                }else ShowDesk(dialog);
            }
        }

        async void OpenMatch(bool test=false)
        {
            if(!test && game.PendingFixtures){ManualDay(this);return;}
            var existing=test?null:game.Games.FirstOrDefault(g=>g.Day==game.Day && (g.Stage==0 || g.Home==homeClub.SelectedIndex && g.Visitors==awayClub.SelectedIndex));
            if(!test && existing==null && game.MatchDays.Contains(game.Day) && !game.Games.Any(g=>g.Day==game.Day)){
                MessageBox.Show(this,"За сегодня уже заполнен ручной протокол. Для нового контрольного матча перейдите на следующий день.");return;
            }
            int home=homeClub.SelectedIndex<0?game.Club:homeClub.SelectedIndex;
            if(!test && existing==null && game.Games.Any(g=>g.Day==game.Day && (g.Home==home||g.Visitors==home||g.Home==awayClub.SelectedIndex||g.Visitors==awayClub.SelectedIndex))){
                MessageBox.Show(this,"Один из клубов сегодня уже играл. Для повторной симуляции выберите «Новый тестовый матч».");return;
            }
            if(existing==null && !game.CanPlay(home,awayClub.SelectedIndex)){MessageBox.Show(this,"Для матча у каждого клуба должны быть здоровые вратарь и два полевых.");return;}
            var goalies=new Player[2];
            for(int i=0;i<2;i++)goalies[i]=game.Players.FirstOrDefault(p=>p.Team==(i==0?home:awayClub.SelectedIndex)&&p.Name==trialGoalie[i].Text);
            Func<PeriodGame> fresh=()=>game.CreateMatch(home,awayClub.SelectedIndex,trialStyle.Select((c,i)=>c.SelectedIndex<0?game.SystemFor(i==0?home:awayClub.SelectedIndex):c.SelectedIndex).ToArray(),goalies,homeAdvantage.Checked,Guid.NewGuid().GetHashCode());
            var match=existing??fresh();
            {var dialog=new Form{Text=(test?"Тестовый матч · без записи в карьеру · ":match.Stage==0?"Контрольный матч · ":"Официальный матч · ")+game.DateOf(game.Day),ClientSize=MatchWindowSize(),MinimumSize=new Size(760,490),StartPosition=FormStartPosition.CenterParent,Font=Font};
                var timer=new System.Windows.Forms.Timer{Interval=200};
                dialog.FormClosed+=(s,e)=>timer.Dispose();
                var top=new Label{Dock=DockStyle.Top,AutoEllipsis=true,Height=110,Padding=new Padding(8)};
                var events=new MatchReportBox();
                var split=new SplitContainer{Dock=DockStyle.Fill,Size=new Size(1000,360),SplitterDistance=400};
                var rink=new MatchIceView(game){Dock=DockStyle.Fill};split.Panel1.Controls.Add(events);split.Panel2.Controls.Add(rink);
                var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=80,AutoScroll=true,Padding=new Padding(4)};
                var next=new Button{AutoSize=true};
                var finish=new Button{AutoSize=true,Text="До перерыва"};
                var speed=Choice(MatchSpeeds);speed.Width=78;speed.SelectedIndex=2;
                var archive=new ComboBox{Width=260,DropDownStyle=ComboBoxStyle.DropDownList};
                var archiveGames=new[]{match}.Concat(game.Games.Where(g=>!test&&g!=match).OrderByDescending(g=>g.Day)).ToList();
                foreach(var g in archiveGames)archive.Items.Add(game.DateOf(g.Day)+" · "+Hockey.Clubs[g.Home]+" — "+Hockey.Clubs[g.Visitors]);
                archive.SelectedIndex=0;
                var view=Choice(new[]{"События","Смены хозяев","Смены гостей","Броски по зонам","Голы и моменты","Действия игроков"});
                view.Width=192;view.DropDownWidth=230;
                var repeat=new Button{Text="Сыграть ещё раз",AutoSize=true,Visible=test};
                var toEnd=new Button{Text="До конца матча",AutoSize=true,Visible=test};
                bar.Controls.AddRange(new Control[]{next,finish,speed,archive,view,toEnd,repeat});
                Action render=()=>{
                    var g=archiveGames[archive.SelectedIndex];
                    top.Text=string.Format("{0}    {1}:{2}    {3}     ·     {4}    {5}\r\nБроски {6}:{7}    ·    удаления {8}:{9}    ·    голы в ББ {10}:{11}    ·    в БМ {12}:{13}\r\n",
                        Hockey.Clubs[g.Home],g.Score[0],g.Score[1],Hockey.Clubs[g.Visitors],MatchPlayer.Clock(g.ClockSeconds),
                        g.Period==3?g.Outcome():g.ClockSeconds%1200==0&&!timer.Enabled?"Перерыв / до начала периода":g.PlayingOvertime?"Овертайм":"Период "+(g.Period+1),
                        g.Squad.Where(p=>p.Side==0).Sum(p=>p.Shots),g.Squad.Where(p=>p.Side==1).Sum(p=>p.Shots),
                        g.Penalties[0],g.Penalties[1],g.PowerGoals[0],g.PowerGoals[1],g.ShortGoals[0],g.ShortGoals[1])+g.LiveNumbers();
                    rink.ShowShift(g);
                    string log=view.SelectedIndex==5?string.Join("\r\n",g.ActionSummary()):view.SelectedIndex==4?string.Join("\r\n",g.Moments()):view.SelectedIndex==3?string.Join("\r\n",g.ShotDetails()):view.SelectedIndex>0?BenchReport.Text(g,view.SelectedIndex-1):
                        g.Events.Count==0?"Стартовые вратари: "+string.Join(" и ",g.Squad.Where(p=>p.Goalie&&p.Played).Select(p=>p.Name))+"\r\nВыберите скорость и запустите первый период.":string.Join("\r\n",g.Events);
                    events.Display(log,view.SelectedIndex==0);
                    next.Text=timer.Enabled?"Пауза":g.Period==3?"Матч завершён":g.PlayingOvertime?"Продолжить овертайм":g.ClockSeconds%1200==0?"Сыграть период "+(g.Period+1):"Продолжить период";
                    next.Enabled=finish.Enabled=g==match&&g.Period<3;speed.Enabled=next.Enabled&&g.LiveModel;
                };
                bar.Controls.Add(RinkButton(dialog,()=>{timer.Stop();render();return archiveGames[archive.SelectedIndex];}));
                bool dirty=false;
                Action save=()=>{if(!dirty)return;try{Saves.Write(game,activeSave);dirty=false;}
                    catch(Exception ex){timer.Stop();MessageBox.Show(dialog,"Не удалось сохранить матч: "+ex.Message);}};
                Broadcast broadcast=null;
                Action<int> tick=seconds=>{
                    if(seconds==5)broadcast.Before(match);
                    int oldPeriod=match.Period,oldClock=match.ClockSeconds;
                    if(!(test?match.Step(seconds,timer.Enabled):game.PlaySlice(match,seconds,timer.Enabled))){timer.Stop();render();return;}
                    dirty=!test;
                    if(oldPeriod!=match.Period)timer.Stop();
                    if(seconds==5)broadcast.After(match);
                    if(oldClock/60!=match.ClockSeconds/60||oldClock==0||!timer.Enabled)save();
                    render();
                };
                timer.Tick+=(s,e)=>tick(5);
                speed.SelectedIndexChanged+=(s,e)=>timer.Interval=MatchIntervals[speed.SelectedIndex];
                view.SelectedIndexChanged+=(s,e)=>render();
                archive.SelectedIndexChanged+=(s,e)=>{timer.Stop();save();render();};
                next.Click+=(s,e)=>{
                    if(timer.Enabled){timer.Stop();save();render();return;}
                    if(!match.LiveModel){tick(1200);return;}
                    timer.Start();tick(5);
                };
                finish.Click+=(s,e)=>{timer.Stop();tick(1200);};
                toEnd.Click+=(s,e)=>{timer.Stop();while(match.Period<3)match.NextPeriod();archive.SelectedIndex=archiveGames.IndexOf(match);render();};
                repeat.Click+=(s,e)=>{timer.Stop();match=fresh();archiveGames.Add(match);archive.Items.Add("Тест "+archiveGames.Count+" · "+Hockey.Clubs[match.Home]+" — "+Hockey.Clubs[match.Visitors]);archive.SelectedIndex=archiveGames.Count-1;render();};
                dialog.FormClosing+=(s,e)=>{timer.Stop();save();if(dirty)e.Cancel=true;};
                dialog.Controls.Add(split);dialog.Controls.Add(top);dialog.Controls.Add(bar);
                broadcast=new Broadcast(dialog,game,()=>archiveGames[archive.SelectedIndex],timer,speed,bar,render);
                render();MatchPageSettings(dialog,bar,rink,split,test?"test":"career-match",timer,render);if(test)ShowDesk(dialog);
                else{await RunBusyDesk(dialog);RefreshAll(null);RefreshDesks();FinishBusyDesk();}
            }
        }
    }
}
