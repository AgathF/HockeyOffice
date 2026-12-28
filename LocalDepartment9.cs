using System;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        const string DeptName9="Скаутский отдел";
        void OpenDepartment9()
        {
            if(FocusDesk(DeptName9))return;
            var f=LocalDepartment9(out var reload);
            ShowDesk(f,reload);
        }
        Form LocalDepartment9(out Action update)
        {
            int club=game.Club;
            var f=new Form{Name="IntelOffice9",Text=DeptName9,Font=new Font("Segoe UI",10),
                MinimumSize=new Size(780,570),ClientSize=new Size(1020,660),
                BackColor=Color.White,Padding=new Padding(10),StartPosition=FormStartPosition.CenterParent};
            var layout=Look73.Layout(new[]{48,50,0,96,132,48});
            var title=Look73.Title("",11,true);
            var table=Look73.Table(new[]{"Бюджет и поручения","Условия"},new[]{270,480});
            table.Name="Options9";
            var tabs=new TabControl{Dock=DockStyle.Fill};
            TextBox Box()=>new TextBox{ReadOnly=true,Multiline=true,BackColor=Color.White,ForeColor=Look73.Ink,
                Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BorderStyle=BorderStyle.None};
            var queue=Box();var annual=Box();var note=Box();
            tabs.TabPages.Add("Ход работы");tabs.TabPages[0].Controls.Add(queue);
            tabs.TabPages.Add("Сравнение сезонов");tabs.TabPages[1].Controls.Add(annual);
            table.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
            foreach(DataGridViewColumn column in table.Columns)column.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
            table.Columns[0].FillWeight=38;table.Columns[1].FillWeight=62;
            var apply=Look73.Button("Подтвердить…",true);
            apply.Name="ApplyIntel9";
            var close=Look73.Button("Закрыть");
            var status=Look73.Title("",10,false);
            var buttons=Look73.Layout(new[]{0});buttons.Padding=Padding.Empty;buttons.Margin=Padding.Empty;buttons.ColumnCount=3;
            buttons.ColumnStyles.Clear();
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,180));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,125));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            apply.Dock=close.Dock=DockStyle.Fill;
            buttons.Controls.Add(apply,0,0);buttons.Controls.Add(close,1,0);buttons.Controls.Add(status,2,0);
            var find=Look73.Button("Найти игроков",true);
            var results=Look73.Button("Задания и отчёты");
            find.Click+=(s,e)=>OpenSearch428();results.Click+=(s,e)=>OpenSearch428(log:true);
            var search=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
            search.Controls.AddRange(new Control[]{find,results});
            layout.Controls.Add(title,0,0);layout.Controls.Add(search,0,1);
            layout.Controls.Add(table,0,2);layout.Controls.Add(note,0,3);
            layout.Controls.Add(tabs,0,4);layout.Controls.Add(buttons,0,5);f.Controls.Add(layout);
            DepartmentOption9 Current()=>table.CurrentRow?.Tag as DepartmentOption9;
            int day=-1;
            void Select()
            {
                var o=Current();
                apply.Enabled=o!=null && o.Block==null && game.Club==club && game.Day==day;
                note.Text=o==null?"":o.Title+"\r\n"+o.Terms;
            }
            void Fill()
            {
                if(f.IsDisposed || game.Club!=club){if(!f.IsDisposed)f.Close();return;}
                day=game.Day;
                int row=table.CurrentRow?.Index??0;
                var page=game.DepartmentView9();
                results.Text="Задания и отчёты  ·  "+page.Search.Jobs.Length;
                title.Text=page.Summary;queue.Text=page.Queue;annual.Text=page.Annual;
                table.Rows.Clear();
                foreach(var o in page.Options)
                {
                    int i=table.Rows.Add(o.Title,o.Terms);
                    table.Rows[i].Tag=o;
                    if(o.Block!=null)table.Rows[i].DefaultCellStyle.ForeColor=Color.DimGray;
                }
                table.CurrentCell=table.Rows[Math.Min(table.Rows.Count-1,row)].Cells[0];
                Select();
            }
            table.CurrentCellChanged+=(s,e)=>Select();
            apply.Click+=(s,e)=>{
                var o=Current();
                if(o==null || o.Block!=null || game.Club!=club || game.Day!=day)return;
                var order=NewOrder231(o.Kind,option:o.Option);
                if(MessageBox.Show(f,o.Terms+"\r\n\r\nПодтвердить решение?",o.Title,MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                status.Text=Decide231(order);
                Fill();
            };
            close.Click+=(s,e)=>f.Close();
            f.Shown+=(s,e)=>Fill();update=Fill;return f;
        }
    }
}
