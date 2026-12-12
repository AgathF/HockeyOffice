using System;using System.Linq;using System.IO;using System.Drawing;using System.Windows.Forms;
namespace HockeyOffice
{
    static partial class Check
    {
        static void ClickLink(LinkLabel label,LinkLabel.Link link)
        {
            typeof(LinkLabel).GetMethod("OnLinkClicked",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(label,new object[]{new LinkLabelLinkClickedEventArgs(link)});
        }
        static void WaitForDay(Office form){
            var limit=DateTime.UtcNow.AddSeconds(12);
            while(form.busyDesk!=null&&DateTime.UtcNow<limit){Application.DoEvents();System.Threading.Thread.Sleep(5);}
            Expect(form.busyDesk==null,"career day completed");
        }
        static void CalendarWindow()
        {
            var urgent=Career.New(0);
            urgent.Receive("Клуб","Предложение обмена","Тест срока",0);
            urgent.Day=4;
            Expect(urgent.AdvanceToEvent()!=null && urgent.Day==4,"stop before an unanswered offer expires");
            urgent.Respond(urgent.Inbox.Last(),"Отказаться");
            urgent.AdvanceToEvent();Expect(urgent.Day==5,"resolved offer releases event skip");
            var training=Career.New(0);training.PracticePlan[0]=3;training.BargainingSeed=717171;
            bool sawInjury=false;
            for(int i=0;i<130&&!sawInjury;i++){
                if(training.EventBeforeDay()!=null){training.Advance();continue;}
                int count=training.Injuries.Count;
                string reason=training.AdvanceToEvent();
                var own=training.Injuries.Skip(count).FirstOrDefault(inj=>training.Players.Any(p=>p.Id==inj.PlayerId&&p.Team==0));
                if(own!=null){sawInjury=true;Expect(reason!=null&&reason.Contains(own.Description),"injury interrupts event skip");}
            }
            Expect(sawInjury,"observed an injury in event mode");
            string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Func<int,string> slot=t=>Path.Combine(root,"club-"+t+".xml");
            var career=Career.New(0);career.BargainingSeed=717171;
            while(career.Day<34)career.Advance();Saves.Write(career,slot(0));
            Expect(career.AdvanceToEvent()!=null && career.Day==34,"event stops on eve of debut");
            var baseline=Saves.Read(slot(0));
            using(var form=new Office(slot)){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(p=>p.Text=="Матч-центр");
                Exception error=null;
                var timer=new System.Windows.Forms.Timer{Interval=220};
                timer.Tick+=(sender,args)=>{timer.Stop();
                    var dialog=form.Desks.Single();try{
                        var panels=Children(dialog).OfType<TabControl>().Single();
                        var schedule=panels.TabPages[0].Controls.OfType<ListView>().Single();
                        Expect(schedule.Items.Count==68,"club season schedule");
                        var toggle=Children(dialog).OfType<Button>().Single(x=>x.Text=="По месяцам");
                        toggle.PerformClick();Application.DoEvents();
                        var month=Children(dialog).OfType<HockeyMonth>().Single();
                        Preview032(dialog,"calendar");
                        Expect(month.Visible&&!schedule.Visible&&month.Days==30,"September in calendar");
                        month.MoveMonth(1);month.Refresh();Expect(month.Days==31,"October in calendar");
                        toggle.PerformClick();Expect(schedule.Visible&&!month.Visible,"restore list");
                        var roster=Children(dialog).OfType<ComboBox>().Single(b=>b.Items.Contains("Выбор тренера"));roster.SelectedIndex=roster.Items.Count-1;
                        string selected=roster.Text;
                        baseline.NextStartingGoalie=baseline.Players.Single(p=>p.Team==0&&p.Name==selected).Id;
                        baseline.Advance();
                        bool watched=false;
                        using(var matchTimer=new System.Windows.Forms.Timer{Interval=100}){
                            matchTimer.Tick+=(a,b)=>{
                                var live=form.busyDesk;if(live==null)return;
                                var buttons=Children(live).OfType<Button>().ToArray();
                                if(!watched){buttons.Single(x=>x.Text=="Смотреть период").PerformClick();watched=true;return;}
                                if(buttons.Any(x=>x.Text=="Пауза"))buttons.Single(x=>x.Text=="Пауза").PerformClick();
                                matchTimer.Stop();buttons.Single(x=>x.Text=="Быстрый результат").PerformClick();
                                buttons.Single(x=>x.Text=="В клуб").PerformClick();
                            };
                            matchTimer.Start();Children(dialog).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();WaitForDay(form);
                        }
                        var loaded=Saves.Read(slot(0));var games=loaded.Games.Where(m=>m.Stage!=0).ToArray();
                        Expect(loaded.Day==35&&games.Length==6&&loaded.Standings().Sum(r=>r.Played)==12,"opening day committed by desktop control");
                        var mine=games.Single(m=>m.Home==0);
                        var playedRow=schedule.Items.Cast<ListViewItem>().First(r=>r.Tag is PeriodGame);
                        Expect(playedRow.ForeColor==(mine.Score[0]>mine.Score[1]?System.Drawing.Color.DarkGreen:System.Drawing.Color.DarkRed),"result colour follows selected team");
                        Preview032(panels.SelectedTab,"calendar037");Expect(mine.Squad.First(p=>p.Side==0&&p.Goalie).Name==selected,"chosen starting goalie");
                        Expect(mine.Squad.Any(p=>p.Played&&loaded.Players.Single(x=>x.Id==p.Id).Fatigue>0),"league fatigue");
                        Expect(watched && loaded.OfficialSheets.Zip(baseline.OfficialSheets,(a,b)=>a.SequenceEqual(b)).All(b=>b),"period and quick produce identical signed sheets");
                        Expect(loaded.Players.Zip(baseline.Players,(a,b)=>a.Fatigue==b.Fatigue && a.Rhythm==b.Rhythm).All(b=>b),"same match load once");
                        panels.SelectedIndex=1;Expect(Children(panels.SelectedTab).OfType<DataGridView>().Single().Rows.Count==22,"standings visible");
                        foreach(var region in new[]{"Запад","Восток"}){
                            Children(panels.SelectedTab).OfType<RadioButton>().Single(b=>b.Text==region).Checked=true;
                            var grid=Children(panels.SelectedTab).OfType<DataGridView>().Single();
                            Expect(grid.Rows.Count>8 && grid.Rows[7].DividerHeight==3 && (string)grid.Rows[8].Cells[9].Value=="За чертой","conference cutoff");
                        }
                        panels.SelectedIndex=0;
                        var filter=panels.TabPages[0].Controls.OfType<ComboBox>().Single();filter.SelectedIndex=0;
                        Expect(schedule.Items.Count==748,"whole league calendar");
                        schedule.Items.Cast<ListViewItem>().First(x=>x.Name=="37").Selected=true;
                        var picker=Children(dialog).OfType<DateTimePicker>().Single();
                        Expect(picker.Value.Date==Fixture.Start.AddDays(37),"future fixture sets skip date");
                        using(var wait=new System.Windows.Forms.Timer{Interval=90}){
                            wait.Tick+=(a,b)=>{
                                var progress=form.busyDesk;if(progress==null)return;
                                var finish=Children(progress).OfType<Button>().FirstOrDefault(x=>x.Text=="Вернуться в клуб");
                                if(finish!=null){wait.Stop();finish.PerformClick();}
                            };
                            wait.Start();Children(dialog).OfType<Button>().Single(b=>b.Text=="Симулировать до даты").PerformClick();WaitForDay(form);
                        }
                        baseline.Advance();loaded=Saves.Read(slot(0));
                        Expect(loaded.PendingFixtures && loaded.Day==37 && loaded.OfficialSheets.Count==baseline.OfficialSheets.Count && !loaded.Games.Any(g=>g.Day==37),"stop before selected fixtures");
                        baseline.Advance();loaded.Advance();
                        Expect(loaded.Day==37 && loaded.OfficialSheets.Count==baseline.OfficialSheets.Count &&
                            loaded.OfficialSheets.Zip(baseline.OfficialSheets,(a,b)=>a.SequenceEqual(b)).All(b=>b),"pending fixtures play exactly once after reload");
                    }catch(Exception ex){error=ex;}finally{dialog.Close();}
                };timer.Start();
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Календарь и таблица").PerformClick();
                PumpDesk(form);timer.Dispose();if(error!=null)throw error;
                // A pending day already exists. Finish its games without performing a second daily update.
                using(var fast=new System.Windows.Forms.Timer{Interval=80}){
                    fast.Tick+=(a,b)=>{
                        var live=form.busyDesk;if(live==null)return;
                        var buttons=Children(live).OfType<Button>().ToArray();
                        var quick=buttons.FirstOrDefault(x=>x.Text=="Быстрый результат");
                        if(quick==null)return;
                        fast.Stop();quick.PerformClick();buttons.Single(x=>x.Text=="В клуб").PerformClick();
                    };
                    fast.Start();Children(form).OfType<Button>().Single(b=>b.Text=="Играть сегодня").PerformClick();WaitForDay(form);
                }
                Expect(Saves.Read(slot(0)).Day==37,"office finishes the selected date");
                // The ordinary office day button must update the same career as the calendar.
                Children(form).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();WaitForDay(form);
                var next=Saves.Read(slot(0));Expect(next.Day==38&&next.Games.Count(g=>g.Stage==1)==Fixture.Regular.Count(x=>x.Day<=38),"next day through main office");
                var newPhoto=next.Players.First(p=>p.Id.StartsWith("sim1")&&File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits",p.Id+".jpg")));
                using(var picture=Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits",newPhoto.Id+".jpg")))Expect(picture.Width>=80,"new portrait");
            }
        }
    }
}
