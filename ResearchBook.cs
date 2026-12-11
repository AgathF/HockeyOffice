using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    public class SalaryReference {public double millionRubPerSeason; public bool verifiedForStart;}
    public class ResearchPlayer
    {
        public string club,position,name,status,formerClub,fullName,noteAugust;
        public SalaryReference salaryReference;
    }
    public class ResearchData
    {
        public ResearchPlayer[] roster,freeAgentReview,recentReleases,juneUfaReference;
    }
    class ResearchBook : Form
    {
        public ResearchBook(string path)
        {
            var data=new JavaScriptSerializer().Deserialize<ResearchData>(File.ReadAllText(path));
            Text="База КХЛ · реконструкция на 1 августа 2026";Font=new Font("Segoe UI",10);
            ClientSize=new Size(870,530);StartPosition=FormStartPosition.CenterParent;
            var filter=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=195};
            filter.Items.Add("Все клубы");
            filter.Items.AddRange(data.roster.Select(p=>p.club).Distinct().OrderBy(x=>x).ToArray());
            filter.Items.AddRange(new[]{"Свободные агенты","Расторжения 30–31 июля","НСА на 1 июня"});filter.SelectedIndex=0;
            var name=new TextBox{Width=180};var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=48,Padding=new Padding(6)};
            bar.Controls.Add(filter);bar.Controls.Add(new Label{Text="Поиск по имени",AutoSize=true});bar.Controls.Add(name);
            var stats=new Label{Dock=DockStyle.Bottom,Height=62,Padding=new Padding(6)};
            var list=new SortableTable{View=View.Details,Dock=DockStyle.Fill,FullRowSelect=true};
            list.Columns.Add("Хоккеист",180);list.Columns.Add("Клуб",145);list.Columns.Add("Амплуа",105);
            list.Columns.Add("млн ₽/сезон",110);list.Columns.Add("Основание",275);
            Action render=()=>{
                bool free=filter.Text=="Свободные агенты",released=filter.Text=="Расторжения 30–31 июля";
                bool june=filter.Text=="НСА на 1 июня";
                var rows=(free?data.freeAgentReview:released?data.recentReleases:june?data.juneUfaReference:data.roster)
                    .Where(p=>(free||released||june||filter.SelectedIndex==0||filter.Text==p.club) &&
                        (p.name??p.fullName).IndexOf(name.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).OrderBy(p=>p.name??p.fullName).ToArray();
                list.BeginUpdate();list.Items.Clear();
                foreach(var p in rows){
                    string basis=june?p.noteAugust:free?"Обзор от 02.08":released?"Ушёл из клуба, права уточняются":
                        p.status=="tryout"?"Просмотр":p.status=="documented_contract"?"Сообщение о контракте":p.status=="check_rights"?"Права требуют сверки":"Июльская сводка, требует сверки";
                    var salary=p.salaryReference;
                    list.Items.Add(new ListViewItem(new[]{p.name??p.fullName,p.club??p.formerClub??"—",p.position??"—",
                        salary==null?"—":salary.millionRubPerSeason+(salary.verifiedForStart?"":" *"),basis}));
                }
                list.EndUpdate();
                var known=rows.Where(p=>p.salaryReference!=null).ToArray();
                stats.Text="Записей: "+rows.Length+". Оклад известен по публикациям для "+known.Length+
                    (known.Length>0?". Среднее по этой выборке: "+known.Average(p=>p.salaryReference.millionRubPerSeason).ToString("F1")+" млн ₽.":".")+
                    "\r\n* Сезонная оценка прессы. Применимость к договору на утро 1 августа требует проверки.";
            };
            filter.SelectedIndexChanged+=(s,e)=>render();name.TextChanged+=(s,e)=>render();
            Controls.Add(list);Controls.Add(stats);Controls.Add(bar);render();
        }
    }
}
