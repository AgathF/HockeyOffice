using System;using System.Linq;using System.IO;using System.Drawing;using System.Windows.Forms;
namespace HockeyOffice
{
    static partial class Check
    {
        static void CalendarWindow()
        {
            string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Func<int,string> slot=t=>Path.Combine(root,"club-"+t+".xml");
            var career=Career.New(0);career.BargainingSeed=717171;
            while(career.Day<34)career.Advance();Saves.Write(career,slot(0));
            using(var form=new Office(slot)){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(p=>p.Text=="Матч-центр");
                Exception error=null;
                var timer=new System.Windows.Forms.Timer{Interval=220};
                timer.Tick+=(sender,args)=>{timer.Stop();
                    var dialog=form.OwnedForms.Single();try{
                        var panels=Children(dialog).OfType<TabControl>().Single();
                        var schedule=panels.TabPages[0].Controls.OfType<ListView>().Single();
                        Expect(schedule.Items.Count==68,"club season schedule");
                        var roster=Children(dialog).OfType<ComboBox>().Single(b=>b.Items.Contains("Выбор тренера"));roster.SelectedIndex=roster.Items.Count-1;
                        string selected=roster.Text;
                        Children(dialog).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();
                        var loaded=Saves.Read(slot(0));var games=loaded.Games.Where(m=>m.Stage!=0).ToArray();
                        Expect(loaded.Day==35&&games.Length==6&&loaded.Standings().Sum(r=>r.Played)==12,"opening day committed by desktop control");
                        var mine=games.Single(m=>m.Home==0);Expect(mine.Squad.First(p=>p.Side==0&&p.Goalie).Name==selected,"chosen starting goalie");
                        Expect(mine.Squad.Any(p=>p.Played&&loaded.Players.Single(x=>x.Id==p.Id).Fatigue>0),"league fatigue");
                        panels.SelectedIndex=1;Expect(panels.SelectedTab.Controls.OfType<ListView>().Single().Items.Count==22,"standings visible");
                    }catch(Exception ex){error=ex;}finally{dialog.Close();}
                };timer.Start();
                tabs.SelectedTab.Controls.OfType<Button>().Single(b=>b.Text=="Календарь и таблица").PerformClick();
                timer.Dispose();if(error!=null)throw error;
                // The ordinary office day button must update the same career as the calendar.
                Children(form).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();
                var next=Saves.Read(slot(0));Expect(next.Day==36&&next.Games.Count(g=>g.Stage==1)==Fixture.Regular.Count(x=>x.Day<=36),"second day through main office");
                var newPhoto=next.Players.First(p=>p.Id.StartsWith("sim1")&&File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits",p.Id+".jpg")));
                using(var picture=Image.FromFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits",newPhoto.Id+".jpg")))Expect(picture.Width>=80,"new portrait");
            }
        }
    }
}