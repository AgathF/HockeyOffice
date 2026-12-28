using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // A card owns its tab state. The outer window and the source list stay
    // alive while switching between the profile, season archive and charts.
    internal static class ProfileTabs428
    {
        internal static Action Attach(Form form,string name,string position,Func<SeasonLine51[]> seasons,Func<Trend428> trend)
        {
            var tabs=new TabControl{Name="ProfileTabs428",Dock=DockStyle.Fill,Padding=new Point(16,6)};
            foreach(string text in new[]{"Профиль","Статистика по сезонам","Динамика"})
                tabs.TabPages.Add(new TabPage(text){BackColor=Color.White});
            foreach(var c in form.Controls.Cast<Control>().ToArray())tabs.TabPages[0].Controls.Add(c);
            form.Controls.Add(tabs);
            SeasonDesk51 stats=null;
            TrendDesk428 panel=null;
            void Update()
            {
                if(tabs.SelectedIndex==1)
                {
                    if(stats==null)
                    {
                        stats=new SeasonDesk51(name,position,form.Font){TopLevel=false,FormBorderStyle=FormBorderStyle.None,
                            Dock=DockStyle.Fill,MinimumSize=Size.Empty};
                        tabs.TabPages[1].Controls.Add(stats);stats.Show();
                    }
                    stats.Present(seasons());
                }
                if(tabs.SelectedIndex==2)
                {
                    if(panel==null)
                    {
                        panel=new TrendDesk428(form.Font);
                        tabs.TabPages[2].Controls.Add(panel);
                    }
                    panel.Present(trend());
                }
            }
            tabs.SelectedIndexChanged+=(s,e)=>Update();
            return Update;
        }
    }

    internal sealed class TrendDesk428:Panel
    {
        internal readonly ComboBox Season=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
        internal readonly CheckBox Changes=new CheckBox{Text="Только изменения",AutoSize=true};
        internal readonly DataGridView Skills=Look73.Table(new[]{"Характеристика","Было","Сейчас","Изменение"},new[]{157,69,76,108});
        readonly Label note=Line(),terms=Line(),value=Line(),rating=Line();
        readonly Plot428 cost=new Plot428(),overall=new Plot428(),skill=new Plot428();
        readonly Panel body=new Panel{BackColor=Color.White};
        readonly Button clear=Look73.Button("Все показатели");
        Trend428 data;
        bool updating;
        internal Series428 Series=>data.Seasons[Math.Max(0,Season.SelectedIndex)];
        static Label Line()=>new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,2,4,2),
            ForeColor=Look73.Ink,UseMnemonic=false};
        static string D(int d)=>Fixture.Start.AddDays(d).ToString("dd.MM.yyyy");
        internal TrendDesk428(Font font)
        {
            Font=font;Dock=DockStyle.Fill;AutoScroll=true;BackColor=Color.White;Name="Trend428";
            int h=font.Height;
            var layout=Look73.Layout(new[]{h+23,3*h+12,2*h+3,2*h+3,0});
            layout.Padding=new Padding(8,5,8,7);
            var menu=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
            Season.Width=h*7;
            Changes.Margin=new Padding(12,6,12,0);
            var who=Line();who.AutoSize=true;who.Name="Identity428";who.Dock=DockStyle.None;who.Margin=new Padding(8,5,0,0);
            menu.Controls.AddRange(new Control[]{Season,Changes,who});
            var indicators=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=2,Margin=Padding.Empty};
            indicators.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,54));indicators.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,46));
            foreach(var x in new[]{value,rating})
            {
                x.BackColor=Look73.Ink;x.ForeColor=Color.White;
                x.Font=new Font(font,FontStyle.Bold);x.Margin=new Padding(2,0,2,0);
                indicators.Controls.Add(x);
            }
            note.BackColor=Look73.Pale;
            var split=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=2,Margin=Padding.Empty};
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,59));split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,41));
            var charts=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1,Margin=Padding.Empty};
            for(int i=0;i<3;i++)charts.RowStyles.Add(new RowStyle(SizeType.Percent,100f/3));
            charts.Controls.Add(cost);charts.Controls.Add(overall);charts.Controls.Add(skill);
            Skills.Name="Skills428";Skills.RowTemplate.Height=h+12;Skills.ColumnHeadersHeight=h+16;
            Skills.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
            Skills.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            foreach(DataGridViewColumn col in Skills.Columns)
            {
                col.FillWeight=col.Width;col.MinimumWidth=Math.Max(54,(int)(col.Width*h/21.0));
                col.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
            }
            var table=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
            clear.Dock=DockStyle.Top;clear.Visible=false;
            clear.Click+=(s,e)=>Changes.Checked=false;
            table.Controls.Add(Skills);table.Controls.Add(clear);
            split.Controls.Add(table);split.Controls.Add(charts);
            layout.Controls.Add(menu,0,0);layout.Controls.Add(indicators,0,1);layout.Controls.Add(terms,0,2);
            layout.Controls.Add(note,0,3);layout.Controls.Add(split,0,4);
            body.Controls.Add(layout);Controls.Add(body);
            void Fit()
            {
                int w=h*41+24,ht=h*24+54;
                body.Size=new Size(Math.Max(w,ClientSize.Width),Math.Max(ht,ClientSize.Height));
            }
            Resize+=(s,e)=>Fit();Fit();
            Season.SelectedIndexChanged+=(s,e)=>{if(!updating)Render();};
            Changes.CheckedChanged+=(s,e)=>Render();
            Skills.CurrentCellChanged+=(s,e)=>{if(!updating)SelectSkill();};
        }

        internal void Present(Trend428 next)
        {
            if(next==null)return;
            updating=true;
            int keep=data!=null && data.Year==next.Year?Series.Year:next.Year;
            data=next;
            Controls.Find("Identity428",true)[0].Text=data.Name+"   /   "+(data.Estimate?"Скаутская оценка":"Данные клуба");
            Season.Items.Clear();Season.Items.AddRange(data.Seasons.Select(x=>Career.SeasonName(x.Year)).ToArray());
            Season.SelectedIndex=Math.Max(0,Array.FindIndex(data.Seasons,x=>x.Year==keep));
            updating=false;Render();
        }
        static string Diff(decimal n)=>Point428.Diff(n);
        static string Amount(decimal? n)=>n?.ToString("0.#")??"—";
        void Render()
        {
            if(data==null || updating)return;
            var list=Series.Points;
            var a=list.First();var b=list.Last();
            bool compare=a.Day!=b.Day;
            string unit=b.Unit==2?"Обменная ценность · баллы":"Оценочная стоимость · млн ₽";
            string start=a.Day==Career.August(Series.Year)?"Начало сезона":"С "+D(a.Day);
            string last=Series.Year==data.Year?"сейчас":D(b.Day);
            value.Text=unit+"\r\n"+(compare?Amount(a.Value):"—")+"   →   "+Amount(b.Value)+"     /     "+Point428.PriceChange(a,b);
            rating.Text="Общий рейтинг\r\n"+(compare?a.At(0):"—")+"   →   "+b.At(0)+"     /     "+
                (!compare?"нет данных для сравнения":data.Estimate?"оценка":Diff(b.Low[0]-a.Low[0]));
            terms.Text=Series.Year==data.Year?data.Terms:"Архив наблюдений · "+D(a.Day)+" — "+D(b.Day)+". Зарплата за прошлый сезон здесь не учитывается.";
            note.Text=start+"   →   "+last+"     /     "+(!compare?"Нет данных для сравнения. Сохранён один замер.":
                data.Estimate?"Изменение диапазона отражает уточнение оценки. Рост навыка не подтверждён.":
                "Навыки игрока. Выберите строку для графика.")+
                (a.Low.Skip(7).All(x=>x==0)?" Подробные навыки на первую дату не записаны.":"");
            cost.Present(unit,list,-1);overall.Present("Общий рейтинг",list,0);
            int keep=Skills.CurrentRow?.Tag as int? ?? -1;
            updating=true;
            Skills.Rows.Clear();
            var defs=Skills31.For(data.Keeper);
            var group=data.Keeper?Hockey.GoalieSkills:Hockey.Skills;
            int chosen=0;
            for(int i=data.Estimate?7:1;i<b.Low.Length;i++)
            {
                if(b.Low[i]==0)continue;
                int index=i;
                var first=list.First(x=>x.Low[index]>0);
                bool valid=first.Day!=b.Day;
                bool changed=valid && first.At(i)!=b.At(i);
                if(Changes.Checked && !changed)continue;
                string label=i<7?group[i-1]+" · группа":defs[i-7].Name;
                string delta=!valid?"—":data.Estimate?changed?"Уточнено":"Без изменений":Diff(b.Low[i]-first.Low[i]);
                string before=!valid?"—":first.At(i)+(first==a?"":"\n"+D(first.Day));
                int row=Skills.Rows.Add(label,before,b.At(i),delta);
                if(i==keep)chosen=row;
                var r=Skills.Rows[row];r.Tag=i;
                var cell=r.Cells[3];
                if(changed)
                {
                    var color=data.Estimate?Look73.Blue:b.Low[i]>first.Low[i]?Look73.Mint:Color.Firebrick;
                    cell.Style.ForeColor=cell.Style.SelectionForeColor=color;
                    cell.Value=data.Estimate?delta:(b.Low[i]>first.Low[i]?"▲  ":"▼  ")+delta;
                }
                if(i<7)r.DefaultCellStyle.BackColor=Look73.Pale;
                r.Cells[1].ToolTipText=valid?D(first.Day):"Нет данных для сравнения";
            }
            clear.Visible=Skills.Rows.Count==0 && Changes.Checked;
            clear.Text=compare?"Изменений нет · показать всё":"Один замер · показать всё";
            if(Skills.Rows.Count>0)Skills.CurrentCell=Skills.Rows[chosen].Cells[0];
            updating=false;SelectSkill();
        }
        void SelectSkill()
        {
            if(data==null)return;
            var row=Skills.CurrentRow;
            skill.Present(row?.Cells[0].Value as string??"Выберите характеристику",Series.Points,row?.Tag as int? ?? -2);
        }
    }
    // The shaded strip is the published interval. Lines are never drawn across
    // missing observations or a change of valuation unit.
    internal sealed class Plot428:Control
    {
        readonly ToolTip hover=new ToolTip();
        List<Point428> points;
        int field;
        Point428 current;
        internal Plot428()
        {
            Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;BackColor=Look73.Pale;
            MouseLeave+=(s,e)=>{current=null;Invalidate();};
            MouseMove+=(s,e)=>{
                if(points==null || points.Count==0)return;
                var p=points.OrderBy(x=>Math.Abs(X(x)-e.X)).First();
                if(current==p)return;
                current=p;
                hover.SetToolTip(this,Date(p)+"   ·   "+Label(p));Invalidate();
            };
            Disposed+=(s,e)=>hover.Dispose();
        }
        internal void Present(string title,List<Point428> list,int index)
        {
            current=null;Text=title;field=index;points=list;hover.RemoveAll();Invalidate();
        }
        bool Known(Point428 p)=>field==-1?p.Unit!=0 && p.Unit==points.Last().Unit:field>=0 && p.Low[field]>0;
        string Date(Point428 p)=>Fixture.Start.AddDays(p.Day).ToString("dd.MM.yy");
        string Label(Point428 p)=>!Known(p)?"—":field==-1?p.Value.Value.ToString("0.#"):p.At(field);
        int X(Point428 p)=>points.Count==1?Width/2:44+(int)((Width-88.0)*(p.Day-points.First().Day)/(points.Last().Day-points.First().Day));
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(points==null || Width<110)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            int h=Font.Height;
            void draw(string text,int x,int y0,int w,Color color,TextFormatFlags side=TextFormatFlags.Left)=>
                TextRenderer.DrawText(g,text,Font,new Rectangle(x,y0,w,h+3),color,side|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
            draw(Text,7,3,Width-12,Look73.Ink);
            var valid=points.Where(Known).ToArray();
            if(valid.Length==0){draw("Нет доступных замеров",6,Height/2,Width-12,Look73.Blue,TextFormatFlags.HorizontalCenter);return;}
            double low(Point428 p)=>field==-1?(double)p.Value.Value:p.Low[field];
            double high(Point428 p)=>p.High==null || field<0?low(p):p.High[field];
            double min=valid.Min(low),max=valid.Max(high);
            int top=h*2+10,bottom=Math.Max(top+5,Height-h-10);
            int y(double n)=>max==min?(top+bottom)/2:bottom-(int)((bottom-top)*(n-min)/(max-min));
            using(var line=new Pen(Look73.Blue,2.2f))
            using(var marker=new SolidBrush(Look73.Mint))
            using(var shade=new SolidBrush(Color.FromArgb(78,55,147,193)))
            {
                Point428 last=null;
                foreach(var p in points)
                {
                    if(!Known(p)){last=null;continue;}
                    var a=new Point(X(p),y(low(p)));var b=new Point(a.X,y(high(p)));
                    if(last!=null)
                    {
                        var l=new Point(X(last),y(low(last)));var r=new Point(l.X,y(high(last)));
                        if(a!=b || l!=r){g.FillPolygon(shade,new[]{l,r,b,a});g.DrawLine(line,r,b);}
                        g.DrawLine(line,l,a);
                    }
                    if(a!=b)g.DrawLine(line,a,b);
                    foreach(var dot in new[]{a,b})g.FillEllipse(marker,dot.X-3,dot.Y-3,6,6);
                    last=p;
                }
                if(current!=null)
                {
                    int x=X(current);g.DrawLine(Pens.SteelBlue,x,top,x,bottom);
                    draw(Date(current)+"   ·   "+Label(current),2,h+4,Width-4,Look73.Blue,TextFormatFlags.HorizontalCenter);
                }
                else
                {
                    draw(Label(valid.First()),6,h+4,Width/2-6,Look73.Blue);
                    if(valid.Length>1)draw(Label(valid.Last()),Width/2,h+4,Width/2-6,Look73.Blue,TextFormatFlags.Right);
                }
                draw(Date(valid.First()),6,Height-h-5,Width/2-6,Look73.Ink);
                draw(valid.Length>1?Date(valid.Last()):"Один замер",Width/2,Height-h-5,Width/2-6,Look73.Ink,TextFormatFlags.Right);
            }
        }
    }
}
