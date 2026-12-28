using System;
using System.Drawing;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        // Pin the reviewed state until the user either submits or cancels.
        // No local price calculation or career references on the client.
        void ShowDepartment9()
        {
            if(Busy || offline || State==null)return;
            var state=State;
            var page=state.Sport?.Department9;
            if(page?.Options==null){Info("Обновите сводку скаутского отдела.",true);return;}
            poll.Stop();
            try
            {
                using(var f=new Form{Name="ScoutDepartment9",Padding=new Padding(8)})
                {
                    Style(f,page.Title,960,640);
                    var area=Screen.FromControl(this).WorkingArea;
                    f.MinimumSize=new Size(Math.Min(635,area.Width),Math.Min(435,area.Height));
                    var layout=Look73.Layout(new[]{48,0,85,0,48});
                    var list=Look73.Table(new[]{"Программа или поручение","Условия"},new[]{320,350});
                    var note=TextArea();
                    var tabs=new TabControl{Dock=DockStyle.Fill};
                    var queue=TextArea();queue.Text=page.Queue;
                    var annual=TextArea();annual.Text=page.Annual;
                    tabs.TabPages.Add("Обзор");tabs.TabPages[0].Controls.Add(queue);
                    tabs.TabPages.Add("Итоги сезона");tabs.TabPages[1].Controls.Add(annual);
                    DepartmentOption9 Current()=>list.CurrentRow?.Tag as DepartmentOption9;
                    Order order=null;
                    var apply=Button("Подтвердить…",()=>{
                        var item=Current();
                        if(item==null || item.Block!=null || State!=state || Busy || offline)return;
                        if(MessageBox.Show(f,item.Terms+"\r\n\r\nПодтвердить решение?",item.Title,MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                        order=Order.Make(state,item.Kind).With(item.Option);
                        f.DialogResult=DialogResult.OK;
                    },true);
                    var close=Button("Закрыть",f.Close);f.CancelButton=close;
                    var buttons=Row(Button("Найти игроков",()=>{f.Close();Search428();},true),
                        Button("Задания и отчёты",()=>{f.Close();Search428(log:true);}),apply,close);
                    var heading=Look73.Title(page.Summary,11,true);
                    layout.Controls.Add(heading,0,0);layout.Controls.Add(list,0,1);
                    layout.Controls.Add(note,0,2);layout.Controls.Add(tabs,0,3);layout.Controls.Add(buttons,0,4);
                    f.Controls.Add(layout);
                    void Describe()
                    {
                        var item=Current();
                        apply.Enabled=item!=null && item.Block==null;
                        note.Text=item==null?"Выберите программу.":item.Title+"\r\n"+(item.Block??item.Terms);
                    }
                    foreach(var option in page.Options)
                    {
                        int i=list.Rows.Add(option.Title,option.Block??option.Terms);
                        list.Rows[i].Tag=option;
                        if(option.Block!=null)list.Rows[i].DefaultCellStyle.ForeColor=Color.DimGray;
                    }
                    list.CurrentCellChanged+=(s,e)=>Describe();
                    f.Shown+=(s,e)=>Describe();
                    if(f.ShowDialog(this)==DialogResult.OK && order!=null)Send23(order);
                }
            }
            finally{if(!Busy && !offline && !hotseat && !IsDisposed)poll.Start();}
        }
    }
}
