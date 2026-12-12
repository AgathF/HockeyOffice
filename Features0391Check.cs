using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check0391(){
            var c=Career.New(0);
            Expect(c.Players.Count(p=>p.HasMeasurements)==557 && c.Players.Where(p=>!p.HasMeasurements).All(p=>p.Id.StartsWith("free")),"measured coverage");
            Expect(c.Players.All(p=>p.HeightCm>=155&&p.HeightCm<=220&&p.WeightKg>=58&&p.WeightKg<=135&&p.WeightKg==p.Opening.WeightKg),"baseline and generated physiques");
            foreach(var pair in Measurements.Profiles){
                var row=pair.Value;
                var player=c.Players.Single(p=>p.Id==pair.Key);
                Expect(row[1]==player.Name && row[4].StartsWith("https://") && player.HeightCm==int.Parse(row[2]) && player.WeightKg==int.Parse(row[3]),"measured player "+pair.Key);
            }
            Expect(c.ProspectClass().All(a=>a.HeightCm>=160 && a.WeightKg>58 && a.MeasurementsText()==c.ProspectClass().Single(r=>r.Id==a.Id).MeasurementsText()),"draft stable");
            Func<Player> make=()=>new Player{Position="Нападающий",Id="pair",HeightCm=183,BaseWeightKg=85,NaturalFitness=75,Rhythm=26};
            var trained=make();var idle=make();
            trained.MuscleChangeKg=2;idle.FatChangeKg=2;
            Expect(trained.WeightKg==idle.WeightKg && trained.Body.Strength>idle.Body.Strength && trained.Body.Skating>idle.Body.Skating &&
                trained.Body.Acceleration>idle.Body.Acceleration && trained.Body.Load<idle.Body.Load,"composition affects play at equal weight");
            trained=make();idle=make();trained.TrainingFocus=5;
            for(int i=1;i<=60;i++){
                trained.ConditionBody(false,false,2);idle.ConditionBody(false,false,0);
                if(i==9)Expect(idle.WeightKg==85,"no short rest penalty");
            }
            Expect(idle.WeightKg>85 && idle.FatChangeKg>0 && idle.MuscleChangeKg<0 && trained.FatChangeKg==0 && trained.MuscleChangeKg>0,"training and low load diverge");
            Console.WriteLine("0.39.1: 60 days, strength {0:F2} kg muscle, low rhythm + rest {1:F2} kg muscle / +{2:F2} kg fat.",trained.MuscleChangeKg,idle.MuscleChangeKg,idle.FatChangeKg);
            for(int i=0;i<120;i++)idle.ConditionBody(i%3==0,false,2);
            Expect(idle.FatChangeKg==0&&idle.MuscleChangeKg>=0,"return to games reverses idle changes");
            var first=c.CreateMatch(0,new[]{0,0},new Player[2],true,1234);
            var baseline=first.Squad.First(s=>s.Side==0&&!s.Goalie);
            var p1=c.Players.Single(p=>p.Id==baseline.Id);
            var skills=p1.Attributes.ToArray();
            p1.FatChangeKg=3;
            var changed=c.CreateMatch(0,new[]{0,0},new Player[2],true,1234).Squad.Single(s=>s.Id==p1.Id);
            Expect(changed.Skating<baseline.Skating && changed.AccelerationBonus<baseline.AccelerationBonus &&
                skills.SequenceEqual(p1.Attributes)&&c.Progress(p1).WeightDelta==3,"match modifier only");
            var keeper=make();keeper.Position="Вратарь";keeper.HeightCm=196;
            Expect(keeper.Body.Coverage>0&&keeper.Body.Reach==0,"keeper coverage");
            c.CaptureSeason();
            Expect(c.Progress(p1).WeightDelta==0&&p1.FatChangeKg==3,"season keeps body, resets comparison");
            string dir=Path.Combine(Path.GetTempPath(),"HockeyBody-"+Guid.NewGuid().ToString("N"));
            Func<int,string> file=t=>Path.Combine(dir,"club-"+t+".xml");
            try{
                Saves.Write(c,file(0));
                var copy=Saves.Read(file(0));var p2=copy.Players.Single(p=>p.Id==p1.Id);
                Expect(p2.FatChangeKg==3&&p2.WeightKg==p1.WeightKg&&copy.Progress(p2).WeightDelta==0,"physique save");
                var old=c.Players.First();
                old.BaseWeightKg=old.HeightCm=0;old.Opening.WeightKg=0;
                Saves.Write(c,file(0));
                var restored=Saves.Read(file(0)).Players.First();
                Expect(restored.HasMeasurements&&restored.HeightCm>0&&restored.Opening.WeightKg==restored.WeightKg,"missing legacy data");
                CheckSaveRemoval(file);
            }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        static void CheckSaveRemoval(Func<int,string> file){
            using(var form=new Office(file)){
                form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                var tabs=Children(form).OfType<TabControl>().Single();
                tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(p=>p.Text=="Мой состав");
                Children(tabs.SelectedTab).OfType<Button>().Single(b=>b.Text=="Физическая форма").PerformClick();Application.DoEvents();
                var desk=form.Desks.Single();
                var grid=Children(desk).OfType<DataGridView>().Single();
                Expect(grid.Rows.Count>10 && grid.Columns[5].HeaderText=="Δ мышцы","body desk");
                grid.Sort(grid.Columns[2],System.ComponentModel.ListSortDirection.Descending);
                var target=((ProgressRow)grid.CurrentRow.Tag).P;
                var focus=Children(desk).OfType<ComboBox>().Single(b=>b.Items.Contains("Тренировки · выбор штаба"));
                focus.SelectedIndex=1;Application.DoEvents();
                Expect(Saves.Read(file(0)).Players.Single(p=>p.Id==target.Id).TrainingFocus==0,"training from physique desk");
                Children(desk).OfType<Button>().Single(b=>b.Text=="Карточка игрока").PerformClick();Application.DoEvents();
                var card=form.Desks.Single(x=>x!=desk);
                Expect(Children(card).OfType<TextBox>().Any(t=>t.Text.Contains("Модель карьеры")),"profile");
                card.Close();desk.Close();
                tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(p=>p.Text=="Рынок");
                var market=Children(tabs.SelectedTab).OfType<ListView>().Single();
                var filters=Children(tabs.SelectedTab).OfType<ComboBox>().ToArray();
                var size=filters.Single(x=>x.Items.Contains("Рост, см"));
                size.SelectedItem="Рост, см";
                var bounds=Children(tabs.SelectedTab).OfType<NumericUpDown>().Where(n=>n.Maximum==230).OrderBy(n=>n.Left).ToArray();
                bounds[0].Value=190;
                filters.Single(x=>x.Items.Contains("Все амплуа")).SelectedItem="Защитник";
                Expect(market.Items.Count>0 && market.Items.Cast<ListViewItem>().All(r=>((Player)r.Tag).HeightCm>=190),"market height and role");
                size.SelectedItem="Вес, кг";bounds[0].Value=100;
                Expect(market.Items.Count>0&&market.Items.Cast<ListViewItem>().All(r=>Math.Round(((Player)r.Tag).WeightKg,1)>=100),"market weight");
                Children(tabs.SelectedTab).OfType<Button>().Single(b=>b.Text=="Сбросить").PerformClick();
                Expect(bounds[1].Maximum==100&&bounds[0].Value==1&&size.SelectedIndex==0,"reset ranges");
                string snapshot=form.SaveSnapshot("Проверка");
                Children(form).OfType<Button>().Single(b=>b.Text=="Карьера").PerformClick();Application.DoEvents();
                var menu=form.Desks.Single();
                Expect(Children(menu).OfType<Button>().Single(b=>b.Text=="Удалить выбранное").Enabled,"delete in menu");
                Preview032(menu,"saves0391");menu.Close();
                var stamp=File.GetLastWriteTimeUtc(snapshot);
                Expect(!form.DeleteSlot(snapshot,stamp,s=>false)&&File.Exists(snapshot),"cancel deletion");
                bool refused=false;
                try{form.DeleteSlot(snapshot,stamp.AddSeconds(-1),s=>true);}catch(IOException){refused=true;}
                Expect(refused&&File.Exists(snapshot),"stale save");
                string foreign=Path.Combine(Path.GetDirectoryName(snapshot),"notes.xml");
                File.WriteAllText(foreign,"not a career");refused=false;
                try{form.DeleteSlot(foreign,File.GetLastWriteTimeUtc(foreign),s=>true);}catch(IOException){refused=true;}
                Expect(refused&&File.Exists(foreign),"unrelated xml protected");
                Expect(form.DeleteSlot(snapshot,stamp,s=>true)&&!File.Exists(snapshot)&&File.Exists(file(0)),"delete copy only");
                string other=form.SaveSnapshot("Оставить");
                var older=Saves.Read(file(0));
                form.StartCareer(older.Club,"Удалить меня");
                string current=Directory.GetFiles(Path.GetDirectoryName(other),"auto-*.xml").Single();
                Expect(form.DeleteSlot(current,File.GetLastWriteTimeUtc(current),s=>s.Contains("Откроется"))&&!File.Exists(current),"active falls back to same club");
                Expect(form.DeleteSlot(file(0),File.GetLastWriteTimeUtc(file(0)),s=>s.Contains("новая игра")),"remove active");
                form.SaveSnapshot("Новая копия");
                Expect(!File.Exists(file(0))&&File.Exists(other),"active path detached; snapshots preserved");
            }
        }
    }
}
