using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void PumpDesk(Office office){
            var limit=DateTime.UtcNow.AddSeconds(12);
            while(office.Desks.Count>0 && DateTime.UtcNow<limit){Application.DoEvents();System.Threading.Thread.Sleep(5);}
            Expect(office.Desks.Count==0,"workspace window closed");
        }
        static Career ClubWithCapRoom(){
            var c=Career.New(0);
            // These auction fixtures need room for the largest test bid (90 million).
            c.Players.Where(x=>x.Team==0).OrderByDescending(x=>x.Wage).First().Wage=1;
            return c;
        }
        static void ReleaseScenarios()
        {
            CheckCareerMenu();CheckPreferences();
            var c=ClubWithCapRoom();
            var p=c.Players.Single(x=>x.Id=="free-kruch");
            int initial=c.Payroll(0);
            c.Offer(p,42,2,1,0);c.Offer(p,43,2,1,0);
            Expect(c.AgentOffers.Count==1 && p.Team<0 && c.Payroll(0)==initial,"replace uncommitted offer");
            c.SubmitFreeAgentOffer(p,1,20,2,1);
            Expect(c.AgentOffers.Count==2 && c.AgentOffers.All(o=>o.Due==1),"two managers share one day");
            string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(c,file);c=Saves.Read(file);p=c.Players.Single(x=>x.Id=="free-kruch");
                c.Advance();c.Advance();
                Expect(p.Team==0 && c.Payroll(0)==initial+43 && c.News.Count(n=>n.Text.Contains("Подписан "+p.Name))==1,"one winner after reload and repeat advance");
            }finally{if(File.Exists(file))File.Delete(file);}
            var fail=ClubWithCapRoom();p=fail.Players.Single(x=>x.Id=="free-kruch");
            fail.Offer(p,45,3,2,0);fail.OtherPayroll[0]+=950-fail.Payroll(0);
            fail.Advance();Expect(p.Team>0 && fail.Payroll(0)==950,"cap rechecked at award, second eligible bidder wins");
            var lost=ClubWithCapRoom();p=lost.Players.Single(x=>x.Id=="free-kruch");
            lost.Offer(p,18,2,1,0);lost.Advance();lost.Advance();
            Expect(p.Team>0,"player prefers rival terms");
            var withdrawn=Career.New(1);p=withdrawn.Players.Single(x=>x.Id=="free-panik");
            withdrawn.Offer(p,50,2,1,0);withdrawn.Withdraw(p);withdrawn.Withdraw(p);
            Expect(!withdrawn.AgentOffers.Any(),"withdraw once or twice");
            var styles=ClubWithCapRoom();styles.PracticePlan[0]=0;var skater=styles.Players.Single(x=>x.Id=="aim");
            double initialFast=skater.Familiarity[1],initialControl=skater.Familiarity[0];
            for(int day=0;day<14;day++)styles.Advance();
            Expect(skater.Familiarity[0]>initialControl && skater.Familiarity[1]<initialFast,"unused style decays");
            double remembered=skater.Familiarity[1];styles.AskStyle(1);
            Expect(styles.Style==1 && skater.Familiarity[1]==remembered,"switch restores retained learning");
            styles.SaveFriendlyLineup(new[]{skater.Id});styles.Advance();
            Expect(Math.Abs(skater.Familiarity[1]-remembered-1.8*styles.StyleLearning(0))<.00001,"participation accelerates learning");
            for(int i=0;i<130;i++)styles.Advance();
            Expect(Math.Abs(skater.Familiarity[1]-Career.StyleLimit(skater,1))<.001,"individual cap");
            var a=c.Profile(0,0,null);var b=c.Profile(1,1,null);
            var baseOdds=Career.Forecast(a,b,false);
            b.Goalie+=10;var strongGoalie=Career.Forecast(a,b,false);
            Expect(strongGoalie.HomeGoals<baseOdds.HomeGoals && Math.Abs(strongGoalie.AwayGoals-baseOdds.AwayGoals)<.02,"opponent goalie acts on shooting side only");
            b.Goalie-=10;b.Defence+=8;Expect(Career.Forecast(a,b,false).HomeGoals<baseOdds.HomeGoals,"opponent defence");
            b.Defence-=8;a.Attack+=8;Expect(Career.Forecast(a,b,false).HomeGoals>baseOdds.HomeGoals,"own attack");
            var ca=ClubWithCapRoom();
            var open=Career.Forecast(ca.Profile(0,2,null),ca.Profile(1,2,null),false);
            var closed=Career.Forecast(ca.Profile(0,3,null),ca.Profile(1,3,null),false);
            Expect(open.HomeGoals+open.AwayGoals>closed.HomeGoals+closed.AwayGoals,"open and closed games have distinct totals");
            for(int home=0;home<2;home++){
                var starters=new[]{ca.Players.Single(x=>x.Id=="pleshkov"),ca.Players.Single(x=>x.Id==(home==0?"sam":"skotnikov"))};
                var odds=Career.Forecast(ca.Profile(home,ca.SystemFor(home),starters[home]),ca.Profile(1-home,ca.SystemFor(1-home),starters[1-home]),true);
                Console.WriteLine("Reference {0}: {1:F3} {2:F3} {3:F3}, goals {4:F2}/{5:F2}",home,odds.HomeWin,odds.Draw,odds.AwayWin,odds.HomeGoals,odds.AwayGoals);
            }
        }
        static void CheckPreferences()
        {
            foreach(bool reverse in new[]{false,true}){
                var c=ClubWithCapRoom();var p=c.Players.Single(x=>x.Id=="free-panik");
                // Give the second team a clear competitive advantage at both ends.
                foreach(var skater in c.Players.Where(x=>x.Team==1)){
                    skater.Attributes=Enumerable.Repeat(97,6).ToArray();
                    skater.Overall=97;
                }
                foreach(int team in (reverse?new[]{1,0}:new[]{0,1}))
                    c.SubmitFreeAgentOffer(p,team,team==0?42:36,2,1);
                Expect(c.OfferStatus(p).Contains("предварительно — Северсталь") && p.Team==-1,"cup ambition outweighs bigger salary");
                c.Advance();
                Expect(p.Team==1 && c.Inbox.Any(m=>m.Body.Contains("преимущество — сила состава")),"one-day choice independent of manager order");
            }
            var room=ClubWithCapRoom();
            // Isolate the two offers under comparison from additional AI bids.
            foreach(int team in Hockey.Teams.Where(t=>t>1))room.OtherPayroll[team]+=950-room.Payroll(team);
            var youngster=room.Players.Single(x=>x.Id=="free-kruch");
            foreach(var p in room.Players.Where(x=>x.Team>=0 && x.Position==youngster.Position)){
                int skill=p.Team==0?95:59;p.Attributes=Enumerable.Repeat(skill,6).ToArray();p.Overall=skill;
            }
            room.SubmitFreeAgentOffer(youngster,0,20,2,1);room.SubmitFreeAgentOffer(youngster,1,18,2,1);
            room.Advance();
            Expect(youngster.Team==1 && room.Inbox.Any(m=>m.Body.Contains("преимущество — ожидаемое игровое время")),"realistic opportunity matters at equal promised role");
            var legacy=ClubWithCapRoom();var agent=legacy.Players.Single(x=>x.Id=="free-kruch");
            legacy.SubmitFreeAgentOffer(agent,0,35,2,1);legacy.AgentOffers[0].Due=2;
            legacy.Advance();Expect(agent.Team==-1,"existing two-day deadline respected");
            legacy.Advance();Expect(agent.Team==0,"legacy window settles");
            var initiated=ClubWithCapRoom();initiated.Advance();initiated.Advance();
            var ai=initiated.AgentOffers.Single(o=>o.Club==1);
            var target=initiated.Players.Single(x=>x.Id==ai.PlayerId);
            Expect(target.Team==-1 && ai.Due==3,"manager can answer AI opening bid");
            initiated.Offer(target,90,2,1,0);initiated.Advance();Expect(target.Team==0,"human can win AI-initiated auction");
        }

        static void CheckCareerMenu()
        {
            string dir=Path.Combine(Path.GetTempPath(),"HockeySlots-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Func<int,string> slot=t=>Path.Combine(dir,"club-"+t+".xml");
            var old=ClubWithCapRoom();old.Advance();Saves.Write(old,slot(0));
            using(var form=new Office(slot)){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                Action<string,System.Action<Form>> press=(caption,action)=>{
                    Children(form).OfType<Button>().Single(x=>x.Text==caption).PerformClick();
                    Application.DoEvents();var dlg=form.Desks.Single();
                    Expect(form.Enabled&&!dlg.Modal,"independent careers window");
                    try{action(dlg);}finally{if(!dlg.IsDisposed)dlg.Close();}
                };
                press("Карьера",dlg=>{
                    var name=Children(dlg).OfType<TextBox>().Single();name.Text="Перед переговорами";
                    Children(dlg).OfType<Button>().Single(x=>x.Text=="Сохранить игру").PerformClick();
                    Expect(Saves.Read(slot(0)).CareerName==name.Text,"save in open slot");
                    Children(dlg).OfType<Button>().Single(x=>x.Text=="Создать копию").PerformClick();
                    var table=Children(dlg).OfType<ListView>().Single();Expect(table.Items.Cast<ListViewItem>().Any(r=>r.Text==name.Text),"named snapshot in career menu");
                    name.Text="Вторая карьера";Children(dlg).OfType<ComboBox>().Single().SelectedIndex=1;
                    Children(dlg).OfType<Button>().Single(x=>x.Text=="Новая карьера").PerformClick();
                });
                var tabs=Children(form).OfType<TabControl>().Single();
                Expect(KeyAt(form,tabs,Keys.D0)&&tabs.SelectedTab.Text=="Тренировки","keyboard training page");
                Expect(KeyAt(form,tabs,Keys.NumPad1)&&tabs.SelectedIndex==0,"keyboard roster page");
                press("Карьера",dlg=>{
                    Children(dlg).OfType<Button>().Single(x=>x.Text=="Достижения").PerformClick();
                    var gallery=form.Desks.Single(x=>x!=dlg);
                    try{
                        var grid=Children(gallery).OfType<ListView>().Single();
                        var filter=Children(gallery).OfType<ComboBox>().Single();
                        Action<int,Func<int,bool>> verify=(mode,keep)=>{
                            filter.SelectedIndex=mode;
                            var expected=Career.Awards.Select(a=>int.Parse(a[0])).Where(keep).OrderBy(i=>i).ToArray();
                            var actual=grid.Items.Cast<ListViewItem>().Select(row=>(int)row.Tag).OrderBy(i=>i).ToArray();
                            Expect(actual.SequenceEqual(expected),"gallery "+filter.Text+" expected "+expected.Length+", found "+actual.Length);
                        };
                        verify(0,i=>i<46||i>50);verify(1,i=>true);
                        verify(2,i=>i==30||i>=51&&i<=65);Preview032(gallery,"memes");
                        verify(3,i=>i>=66);grid.Items[0].Selected=true;Preview032(gallery,"games");
                    }finally{gallery.Close();}
                    dlg.Close();
                });
                bool escapeMenu=false;
                form.BeginInvoke(new Action(()=>{var menu=form.Desks.Single();escapeMenu=Children(menu).OfType<Button>().Any(b=>b.Text=="Сохранить игру");menu.Close();}));
                bool escape=KeyAt(form,tabs,Keys.Escape);Application.DoEvents();Expect(escape&&escapeMenu,"escape opens careers");
                string snapshot=Directory.GetFiles(dir,"save-*.xml",SearchOption.AllDirectories).Single();
                byte[] frozen=File.ReadAllBytes(snapshot);
                Expect(form.Text.Contains("Вторая карьера") && Saves.Read(slot(0)).Day==1,"first career retained");
                Children(form).OfType<Button>().Single(x=>x.Text=="Следующий день").PerformClick();
                press("Карьера",dlg=>{
                    var table=Children(dlg).OfType<ListView>().Single();
                    table.Items.Cast<ListViewItem>().Single(r=>r.Text=="Перед переговорами"&&r.SubItems[3].Text=="Ручная копия").Selected=true;
                    Children(dlg).OfType<Button>().Single(x=>x.Text=="Загрузить выбранное").PerformClick();
                });
                Expect(form.Text.Contains("Перед переговорами"),"loaded snapshot in its own branch");
                Children(form).OfType<Button>().Single(x=>x.Text=="Следующий день").PerformClick();
                Expect(frozen.SequenceEqual(File.ReadAllBytes(snapshot)) && Saves.Read(slot(0)).Day==1,"snapshot and previous timeline untouched");
                var careers=Directory.GetFiles(dir,"auto-*.xml",SearchOption.AllDirectories).Select(Saves.Read).ToArray();
                Expect(careers.Any(c=>c.Club==1 && c.Day==1) && careers.Any(c=>c.Club==0 && c.Day==2),"independent autosaves");
            }
            using(var form=new Office(slot)){Expect(form.Text.Contains("Перед переговорами"),"resume last played on restart");}
        }
        static void MatchDeskSmoke()
        {
            string prefix=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            using(var form=new Office(i=>prefix+i+".xml")){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();
                tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(t=>t.Text=="Матч-центр");
                Application.DoEvents();
                var labels=tabs.SelectedTab.Controls.OfType<Label>();
                var odds=labels.Single(l=>l.Text.Contains("Ожидаемые шайбы"));
                string old=odds.Text;
                tabs.SelectedTab.Controls.OfType<CheckBox>().Single().Checked=false;
                Expect(old!=odds.Text,"preview recalculates from normal control");
                bool checkedArchive=false;
                Exception archiveError=null;
                var timer=new System.Windows.Forms.Timer{Interval=220};
                timer.Tick+=(s,e)=>{
                    timer.Stop();
                    var dialog=form.Desks.Single();
                    try{
                        var list=Children(dialog).OfType<ListView>().Single();
                        var details=Children(dialog).OfType<TextBox>().Single();
                        Expect(list.Items.Count==LeagueData.ReadRows("MarketValidation.csv").Length && details.Text.Contains("Рынок без маржи"),"market comparison renders");
                        Children(dialog).OfType<ComboBox>().Single().SelectedIndex=1;
                        Expect(list.Items.Count==372,"complete pilot season sample");
                        checkedArchive=true;
                    }catch(Exception ex){archiveError=ex;}finally{dialog.Close();}
                };timer.Start();
                tabs.SelectedTab.Controls.OfType<Button>().Single(x=>x.Text=="Архив сезона").PerformClick();PumpDesk(form);
                timer.Dispose();if(archiveError!=null)throw archiveError;
                Expect(checkedArchive,"archive opened and closed");
                Exception periodError=null;bool played=false;
                form.BeginInvoke(new Action(()=>{
                    var dialog=form.busyDesk;
                    try{
                        var advance=Children(dialog).OfType<Button>().Single(x=>x.Text=="До перерыва");
                        var play=Children(dialog).OfType<Button>().Single(x=>x.Text=="Сыграть период 1");
                        play.PerformClick();Expect(play.Text=="Пауза","live period starts");
                        play.PerformClick();Expect(play.Text=="Продолжить период","live period pauses");
                        for(int i=0;i<3;i++)advance.PerformClick();
                        var surface=Children(dialog).OfType<MatchIceView>().Single();
                        var toggle=Children(surface).OfType<CheckBox>().Single();
                        var board=Children(surface).OfType<RinkBoard>().Single();
                        Expect(toggle.Checked && board.Visible && board.Mode==1 && board.Frame==board.Game.FrameCount-1,"tactical board by default");
                        toggle.Checked=false;Expect(!board.Visible,"hide live board");
                        toggle.Checked=true;Expect(board.Visible,"restore live board");
                        Children(dialog).OfType<Button>().Single(b=>b.Text=="Настройки страницы").PerformClick();
                        var layout=dialog.OwnedForms.Single();
                        var cards=Children(surface).OfType<IcePanel>().Single();
                        foreach(string command in new[]{"Карточки ↑","Лёд шире →","Поменять блоки местами","Скрыть / показать карточки","Сбросить"}){
                            Children(layout).OfType<Button>().Single(b=>b.Text==command).PerformClick();
                            if(command=="Поменять блоки местами")Expect(cards.Top>=board.Bottom,"board first");
                            if(command=="Скрыть / показать карточки")Expect(!cards.Visible,"hide cards");
                        }
                        layout.Close();Expect(cards.Visible&&board.Top>=cards.Bottom,"reset layout");
                        Preview032(dialog,"full-match");
                        dialog.BeginInvoke(new Action(()=>{
                            var replay=form.Desks.Single(w=>w!=dialog);
                            try{
                                var scrub=Children(replay).OfType<TrackBar>().Single();
                                var modes=Children(replay).OfType<ComboBox>().Single();
                                scrub.Value=7;modes.SelectedIndex=2;
                                Expect(Children(replay).OfType<RinkBoard>().Single().Frame==7 && scrub.Maximum>=719,"replay scrub to second 40");
                            }catch(Exception ex){periodError=ex;}finally{replay.Close();}
                        }));
                        Children(dialog).OfType<Button>().Single(b=>b.Text=="Площадка · повтор").PerformClick();Application.DoEvents();
                        var output=Children(dialog).OfType<MatchReportBox>().Single();
                        played=!advance.Enabled&&output.Text.Contains("после 60 мин");
                        var view=Children(dialog).OfType<ComboBox>().Single(b=>b.Items.Contains("Смены гостей"));
                        view.SelectedIndex=2;played=played&&output.Text.Contains("ББ 1")&&output.Text.Contains("БМ 2")&&output.Text.Contains("Тройка 4");
                    }catch(Exception ex){periodError=ex;}finally{dialog.Close();}
                }));
                tabs.SelectedTab.Controls.OfType<Button>().Single(x=>x.Text=="Контрольный матч по периодам").PerformClick();WaitForDay(form);
                if(periodError!=null)throw periodError;Expect(played,"complete three periods in match centre");
                string savePath=prefix+"0.xml";
                string beforeTest=File.ReadAllText(savePath);
                form.BeginInvoke(new Action(()=>{
                    var dialog=form.Desks.Single();
                    try{
                        var finish=Children(dialog).OfType<Button>().Single(x=>x.Text=="До конца матча");
                        var repeat=Children(dialog).OfType<Button>().Single(x=>x.Text=="Сыграть ещё раз");
                        for(int i=0;i<3;i++){
                            if(i>0)repeat.PerformClick();
                            finish.PerformClick();
                            Expect(Children(dialog).OfType<Button>().Any(b=>b.Text=="Матч завершён"),"complete repeated test fixture");
                        }
                        Expect(Children(dialog).OfType<ComboBox>().Any(b=>b.Items.Count==3 && b.Text.StartsWith("Тест 3")),"three independent sessions");
                    }catch(Exception ex){periodError=ex;}finally{dialog.Close();}
                }));
                tabs.SelectedTab.Controls.OfType<Button>().Single(x=>x.Text=="Новый тестовый матч").PerformClick();Application.DoEvents();
                if(periodError!=null)throw periodError;
                Expect(beforeTest==File.ReadAllText(savePath),"exhibitions leave recorded career untouched");

                tabs.SelectedIndex=0;
                bool playerStats=false;
                form.BeginInvoke(new Action(()=>{
                    var dialog=form.Desks.Single();
                    try{playerStats=Children(dialog).OfType<ListView>().Single().Items.Cast<ListViewItem>().Any(row=>row.SubItems[3].Text=="Контрольные");}
                    catch(Exception ex){periodError=ex;}finally{dialog.Close();}
                }));
                tabs.SelectedTab.Controls.OfType<Button>().Single(x=>x.Text=="История и статистика").PerformClick();Application.DoEvents();
                if(periodError!=null)throw periodError;Expect(playerStats,"new appearance in real roster card");
            }
        }
    }
}
