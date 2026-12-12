using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        readonly PictureBox portrait=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom};
        readonly Label trainingInfo=new Label();
        readonly ListView practiceList=new SortableTable();
        ComboBox plan;
        bool showingPlan;
        void BuildTraining(TabControl tabs)
        {
            var page=new TabPage("Тренировки"){BackColor=Color.White};tabs.TabPages.Add(page);
            Title(LabelAt(page,"Тренировки",16,12,270,36),16);
            plan=Choice(new[]{"По решению тренера"}.Concat(Career.Loads).ToArray());
            Place(page,plan,290,15,230,30);
            Place(page,trainingInfo,16,56,945,70);
            SetupTable(practiceList);
            string[] headings={"Хоккеист","Усталость","Игровая форма","Ритм","Допуск","Акклиматизация"};
            int[] widths={207,103,158,78,135,190};
            for(int i=0;i<headings.Length;i++)practiceList.Columns.Add(headings[i],widths[i]);
            Place(page,practiceList,16,132,945,369);
            plan.SelectedIndexChanged+=(s,e)=>{
                if(showingPlan||game==null||plan.SelectedIndex<0)return;
                Change(()=>{game.PracticePlan[game.Club]=plan.SelectedIndex-1;return "";});
            };
        }
        void ShowPractice()
        {
            showingPlan=true;
            try{plan.SelectedIndex=game.PracticePlan[game.Club]+1;}finally{showingPlan=false;}
            int mode=game.LoadFor(game.Club);
            trainingInfo.Text="План на "+game.DateOf(game.Day)+" · "+Career.Loads[mode]+
                ". Участники матча освобождены от тренировки в день игры.\r\nИнтенсивная работа ускоряет развитие и набор формы, повышает усталость и риск травмы. Восстановление возвращает свежесть. Ритм выше 67 поддерживают матчи.";
            practiceList.BeginUpdate();practiceList.Items.Clear();
            foreach(var p in game.Players.Where(p=>p.Team==game.Club).OrderBy(p=>p.Name)){
                practiceList.Items.Add(new ListViewItem(new[]{p.Name,p.Fatigue.ToString("F0"),Career.FormNames[p.FormTier()],p.Rhythm.ToString("F0"),p.ReturnDay>game.Day?game.DateOf(p.ReturnDay):"Готов",p.JetLagText()}));
            }
            practiceList.EndUpdate();
        }
        void ShowPortrait(Player p)
        {
            string id=p==null?null:p.Id;
            if((string)portrait.Tag==id)return;
            var scroll=rosterCard.Parent as Panel;if(scroll!=null)scroll.AutoScrollPosition=Point.Empty;
            var old=portrait.Image;portrait.Image=null;if(old!=null)old.Dispose();portrait.Tag=id;
            if(id==null||Path.GetFileName(id)!=id)return;
            string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits",id+".jpg");
            if(File.Exists(file)){
                try{using(var input=Image.FromFile(file))portrait.Image=new Bitmap(input);}
                catch(ArgumentException){}catch(IOException){}catch(OutOfMemoryException){}
            }
            portrait.AccessibleName=p.Name;
        }
        void EditNumber()
        {
            var p=SelectedFrom(roster);if(p==null)return;
            {var dlg=new Form{Text="Номер · "+p.Name,Font=Font,ClientSize=new Size(400,135),StartPosition=FormStartPosition.CenterParent};
                var value=new NumericUpDown{Minimum=1,Maximum=99,Value=Math.Max(1,p.Jersey)};
                value.SetBounds(14,12,90,30);dlg.Controls.Add(value);
                var note=new Label{Text="Номер в клубе от 1 до 99."};note.SetBounds(14,60,370,60);dlg.Controls.Add(note);
                var ok=new Button{Text="Изменить номер",AutoSize=true};ok.SetBounds(120,10,160,32);dlg.Controls.Add(ok);dlg.AcceptButton=ok;
                ok.Click+=(s,e)=>{string result=Change(()=>game.ChangeNumber(p,(int)value.Value));if(p.Jersey==(int)value.Value)dlg.Close();else note.Text=result;};
                ShowDesk(dlg,()=>{if(p.Team!=game.Club)dlg.Close();});
            }
        }
    }
}