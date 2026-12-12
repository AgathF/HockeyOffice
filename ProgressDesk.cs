using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        void OpenProgress(bool body=false){
            string title=body?"Физическая форма":"Динамика сезона";
            if(FocusDesk(title))return;
            var f=new Form{Text=title,Font=Font,ClientSize=new Size(1000,626),MinimumSize=new Size(735,480),BackColor=Color.White};
            var top=new TableLayoutPanel{Dock=DockStyle.Top,Height=78,ColumnCount=3,RowCount=1,BackColor=ink};
            var summary=new Label[3];
            for(int i=0;i<3;i++){
                top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));
                summary[i]=new Label{Dock=DockStyle.Fill,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,0,2,0),AutoEllipsis=true};
                top.Controls.Add(summary[i],i,0);
            }
            var filters=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,WrapContents=true,Padding=new Padding(7,5,0,4)};
            var role=Choice(new[]{"Все амплуа","Нападающий","Защитник","Вратарь"});role.Width=170;
            var only=new CheckBox{AutoSize=true,Text="Только изменения",Margin=new Padding(10,6,8,0)};
            var card=new Button{Text="Карточка игрока",AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White};
            filters.Controls.AddRange(new Control[]{role,only,card,new Label{Text=body?"Изменения за сезон, кг":"Цены в млн ₽   ·   Сортировка по заголовку",AutoSize=true,Margin=new Padding(10,8,0,0)}});
            ComboBox training=null;
            if(body){
                training=new ComboBox{Width=240,DropDownStyle=ComboBoxStyle.DropDownList};
                filters.Controls.Add(training);filters.Controls.SetChildIndex(training,3);
            }
            var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor=Color.White,AllowUserToResizeRows=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
                RowHeadersVisible=false,AutoGenerateColumns=false,BorderStyle=BorderStyle.None,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor=Color.FromArgb(224,232,238),ColumnHeadersHeight=46,EnableHeadersVisualStyles=false};
            grid.RowTemplate.Height=27;
            grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(226,237,245);
            grid.ColumnHeadersDefaultCellStyle.ForeColor=ink;
            grid.DefaultCellStyle.ForeColor=ink;
            grid.DefaultCellStyle.SelectionBackColor=blue;
            grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(244,248,251);
            var names=new[]{"Хоккеист","Ур. был","Сейчас","Δ ур.","Цена была","Цена сейчас","Δ цена","Δ навыки","Главное изменение"};
            int[] widths={184,66,74,60,78,87,74,86,190};
            if(body){
                names=new[]{"Хоккеист","Рост, см","Было, кг","Вес, кг","Δ вес","Δ мышцы","Δ жир","Усталость","Форма"};
                widths=new[]{186,78,82,82,74,95,78,100,180};
            }
            for(int i=0;i<names.Length;i++){
                var col=new DataGridViewTextBoxColumn{HeaderText=names[i],Name="col"+i,Width=widths[i],SortMode=DataGridViewColumnSortMode.Automatic,ValueType=i==0||i==8?typeof(string):body&&i>=2&&i<=6?typeof(double):typeof(int)};
                if(i!=0 && i!=8)col.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
                if(body && i>=2 && i<=6)col.DefaultCellStyle.Format=i<4?"0.0":"+0.0;−0.0;0.0";
                if(!body&&(i==3||i==6||i==7))col.DefaultCellStyle.Format="+0;−0;0";
                col.DefaultCellStyle.NullValue="—";
                grid.Columns.Add(col);
            }
            grid.Columns[0].Frozen=true;grid.Columns[8].MinimumWidth=180;grid.Columns[8].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
            var detail=new TextBox{Dock=DockStyle.Bottom,Height=body?148:145,BackColor=Color.FromArgb(239,246,250),ForeColor=ink,BorderStyle=BorderStyle.FixedSingle,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,TabStop=false};
            var hint=filters.Controls.OfType<Label>().Last();
            Action compact=()=>{
                hint.Visible=f.ClientSize.Width>=(body?932:880);
                bool small=f.ClientSize.Height<535;
                top.Height=small?58:78;
                detail.Height=small?112:body?148:145;
            };
            f.ClientSizeChanged+=(s,e)=>compact();compact();
            Func<ProgressRow> selected=()=>grid.CurrentRow==null?null:grid.CurrentRow.Tag as ProgressRow;
            bool syncingFocus=false;
            Action describe=()=>{
                var r=selected();card.Enabled=r!=null;
                if(body){
                    syncingFocus=true;
                    try{
                        training.Enabled=r!=null;
                        training.Items.Clear();
                        if(r!=null){
                            training.Items.Add("Тренировки · выбор штаба");
                            foreach(var label in r.Labels)training.Items.Add("Тренировки · "+label);
                            training.SelectedIndex=r.P.TrainingFocus+1;
                        }
                    }finally{syncingFocus=false;}
                }
                detail.Text=r==null?"Нет игроков по выбранным условиям.":body?r.P.Name+"  ·  "+r.P.Position+"  ·  "+(r.Start.Day==r.Start.BodyDay?r.Start.Source:"С обновления")+" "+game.DateOf(r.Start.BodyDay)+
                    "\r\n"+r.P.BodyReport()+"\r\nАкцент тренировок  ·  "+(r.P.TrainingFocus<0?"Выбор штаба":r.Labels[r.P.TrainingFocus])+
                    "    ·    Выберите акцент в списке над таблицей":r.Detail(game);
                detail.Select(0,0);
            };
            if(body)training.SelectedIndexChanged+=(s,e)=>{
                var r=selected();
                if(!syncingFocus && r!=null && training.SelectedIndex>=0 && r.P.TrainingFocus!=training.SelectedIndex-1)
                    ChooseTraining(r.P,training.SelectedIndex-1);
            };
            bool updating=false;
            Action show=()=>{
                var previous=selected();int column=grid.SortedColumn==null?3:grid.SortedColumn.Index;
                bool ascending=grid.SortOrder==SortOrder.Ascending;
                var all=game.ClubProgress().Where(r=>role.SelectedIndex==0||r.P.Position==role.Text).ToArray();
                var visible=all.Where(r=>!only.Checked||r.BodyChanged||!body&&(r.RatingDelta!=0||r.MarketDelta!=0||r.FeeDelta.GetValueOrDefault()!=0||
                    r.Start.Wage!=r.P.Wage||!r.Start.Skills.SequenceEqual(r.P.Attributes))).ToArray();
                Action<int,string,Func<ProgressRow,int>,string> leader=(i,label,metric,unit)=>{
                    var best=visible.OrderByDescending(metric).ThenBy(r=>r.P.Name).FirstOrDefault();
                    summary[i].Text=label+"\r\n"+(best==null||metric(best)<=0?"Пока без роста":best.P.Name+"  "+ProgressRow.Signed(metric(best))+unit);
                };
                if(body){
                    summary[0].Text="СРЕДНИЙ РОСТ  /  ВЕС\r\n"+(visible.Length==0?"—":visible.Average(r=>r.P.HeightCm).ToString("F1")+" см  ·  "+visible.Average(r=>r.P.WeightKg).ToString("F1")+" кг");
                    summary[1].Text="НАБРАЛИ МЫШЦЫ\r\n"+visible.Count(r=>r.MuscleDelta>0)+" из "+visible.Length;
                    summary[2].Text="ДОЛГИЙ ПРОСТОЙ\r\n"+visible.Count(r=>r.P.LowLoadDays>9)+" из "+visible.Length;
                }else{
                leader(0,"РЕЙТИНГ",r=>r.RatingDelta,"");leader(1,"ЦЕНА ПЕРЕХОДА",r=>r.FeeDelta.GetValueOrDefault()," млн ₽");leader(2,"СУММА НАВЫКОВ",r=>r.Gain,"");
                }
                updating=true;grid.SuspendLayout();
                try{
                    grid.Rows.Clear();
                    foreach(var r in visible.OrderBy(r=>r.P.Name)){
                        int i=body?grid.Rows.Add(r.P.Name,r.P.HeightCm,Math.Round(r.Start.WeightKg,1),Math.Round(r.P.WeightKg,1),r.WeightDelta,r.MuscleDelta,r.FatDelta,(int)Math.Round(r.P.Fatigue),Career.FormNames[r.P.FormTier()]):
                            grid.Rows.Add(r.P.Name,r.Start.Rating,r.P.Overall,r.RatingDelta,r.Start.Team<0?(int?)null:r.Start.Fee,r.Fee,r.FeeDelta,r.Gain,r.KeyChange);
                        var line=grid.Rows[i];line.Tag=r;
                        line.Cells[0].ToolTipText=r.Start.Source+" · "+game.DateOf(r.Start.Day)+" · двойной щелчок открывает карточку";
                        if(body){
                            if(r.MuscleDelta!=0)line.Cells[5].Style.ForeColor=r.MuscleDelta>0?Color.SeaGreen:Color.Firebrick;
                            if(r.FatDelta!=0)line.Cells[6].Style.ForeColor=r.FatDelta<0?Color.SeaGreen:Color.Firebrick;
                        }else foreach(int j in new[]{3,6,7}){
                            int delta=Convert.ToInt32(line.Cells[j].Value);
                            if(delta!=0)line.Cells[j].Style.ForeColor=delta>0?Color.SeaGreen:Color.Firebrick;
                        }
                    }
                    grid.Sort(grid.Columns[column],ascending?System.ComponentModel.ListSortDirection.Ascending:System.ComponentModel.ListSortDirection.Descending);
                    if(grid.Rows.Count>0){
                        var kept=previous==null?null:grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row=>((ProgressRow)row.Tag).P==previous.P);
                        grid.CurrentCell=(kept??grid.Rows[0]).Cells[0];
                    }
                }finally{grid.ResumeLayout();updating=false;}
                describe();
            };
            grid.CurrentCellChanged+=(s,e)=>{if(!updating)describe();};grid.Sorted+=(s,e)=>{if(!updating)describe();};
            role.SelectedIndexChanged+=(s,e)=>show();only.CheckedChanged+=(s,e)=>show();
            card.Click+=(s,e)=>{var r=selected();if(r!=null)OpenProfile(r.P,f);};
            grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)card.PerformClick();};
            f.Controls.Add(grid);f.Controls.Add(detail);f.Controls.Add(filters);f.Controls.Add(top);
            show();ShowDesk(f,show);
        }
    }
}
