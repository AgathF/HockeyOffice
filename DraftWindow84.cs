using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Both desks receive only the authorized scouting/rights projection. A selected
    // row is never resolved against a host-side Player or a local copy of the pack.
    internal sealed class DraftWindow84 : Form
    {
        readonly int team;
        readonly Func<string,string,Order> createOrder;
        readonly Func<Order,Answer> submit;
        readonly Func<DraftView84> refresh;
        DraftView84 view;
        readonly Label title=Look73.Title("",14,true),summary=Look73.Title("",10),
            message=Look73.Title("",10,true),count=Look73.Title("",9);
        readonly TextBox details=ClubUi.TextArea(),search=ClubUi.Field(246,90);
        readonly TabControl tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(16,6)};
        readonly Button pick=Look73.Button("Выбрать игрока",true),
            sign=Look73.Button("Предложить первый контракт",true),
            pass=Look73.Button("Отказаться от подписания"),
            auto=Look73.Button("Поручить выбор штабу",true);
        readonly string[] captions={"Кандидаты","Порядок выбора","Права","История драфтов"};
        readonly SortableTable[] tables=new SortableTable[4];
        bool drawing;

        internal DraftWindow84(int club,DraftView84 initial,Func<string,string,Order> create,
            Func<Order,Answer> send,Func<DraftView84> read)
        {
            team=club;createOrder=create;submit=send;refresh=read;
            Text="Драфт и права НХЛ";Name="DraftWindow84";
            Font=new Font("Segoe UI",10);BackColor=Color.White;ForeColor=Look73.Ink;
            StartPosition=FormStartPosition.CenterParent;
            ClientSize=new Size(1170,704);MinimumSize=new Size(730,525);
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
            var layout=Look73.Layout(new[]{48,48,44,0,86,46,43});
            Controls.Add(layout);
            title.ForeColor=Color.White;title.BackColor=Look73.Ink;title.Padding=new Padding(12,0,4,0);
            layout.Controls.Add(title,0,0);
            layout.Controls.Add(summary,0,1);
            var tools=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            var filters=ClubUi.Row(ClubUi.Label("Поиск"),search,ClubUi.Button("Сбросить",()=>search.Clear()));
            filters.WrapContents=false;filters.Dock=DockStyle.Fill;
            search.Name="DraftSearch84";search.AccessibleName="Игрок, амплуа, страна, клуб или год";
            tools.Controls.Add(filters,0,0);tools.Controls.Add(count,1,0);
            layout.Controls.Add(tools,0,2);
            layout.Controls.Add(tabs,0,3);
            AddTable(0,"Хоккеист|Амплуа|Лет|Страна|Скаут|Стиль|Риск|Готовность|Клуб",
                175,100,54,76,108,136,87,107,145);
            AddTable(1,"№|Раунд|Кто выбирает|Исходный клуб|Хоккеист|Статус",58,80,164,168,173,170);
            AddTable(2,"Хоккеист|Амплуа|Лет|Права|Срок прав|Статус|Где играет",183,100,54,145,124,170,155);
            AddTable(3,"Год|№|Раунд|Клуб|Исходный клуб|Хоккеист|Решение",72,54,76,151,154,176,145);
            details.Name="DraftDetails84";details.BackColor=Look73.Pale;
            details.AccessibleName="Сведения о выбранной строке";details.BorderStyle=BorderStyle.None;
            layout.Controls.Add(details,0,4);
            var actions=new Panel{Dock=DockStyle.Fill};
            var left=ClubUi.Row(pick,sign,pass);
            left.Dock=DockStyle.Left;
            auto.Dock=DockStyle.Right;
            actions.Controls.Add(left);actions.Controls.Add(auto);
            layout.Controls.Add(actions,0,5);
            layout.Controls.Add(message,0,6);
            pick.Name="Pick84";sign.Name="Sign84";pass.Name="Pass84";auto.Name="Auto84";
            pick.BackColor=sign.BackColor=Look73.Mint;
            pick.Click+=(s,e)=>Decide("pick84",view.Number);
            auto.Click+=(s,e)=>Decide("auto84",view.Auto?0:1);
            sign.Click+=(s,e)=>Decide("elc84",1);
            pass.Click+=(s,e)=>Decide("elc84",0);
            search.TextChanged+=(s,e)=>{if(!drawing)Fill();};
            tabs.SelectedIndexChanged+=(s,e)=>{
                drawing=true;search.Clear();drawing=false;
                Fill();Hint();
            };
            KeyPreview=true;
            KeyDown+=(s,e)=>{
                if(e.Control && e.KeyCode==Keys.F){search.Focus();search.SelectAll();e.SuppressKeyPress=true;}
                if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;if(search.TextLength>0)search.Clear();else Close();}
            };
            Shown+=(s,e)=>Present(initial);
        }

        void AddTable(int index,string headers,params int[] widths)
        {
            var page=new TabPage(captions[index]){BackColor=Color.White,Padding=new Padding(3)};
            var table=new SortableTable{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,
                HideSelection=false,MultiSelect=false,ShowItemToolTips=true,ForeColor=Look73.Ink,
                BorderStyle=BorderStyle.None,Name="DraftTable84_"+index,AccessibleName=captions[index]};
            tables[index]=table;
            foreach(var text in headers.Split('|'))table.Columns.Add(text,widths[table.Columns.Count]);
            int baseWidth=widths.Sum();
            table.Resize+=(s,e)=>{
                int surplus=Math.Max(0,table.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-5-baseWidth);
                for(int i=0;i<widths.Length;i++)table.Columns[i].Width=widths[i]+surplus*widths[i]/baseWidth;
            };
            table.SelectedIndexChanged+=(s,e)=>{if(!drawing && index==tabs.SelectedIndex)Describe();};
            page.Controls.Add(table);tabs.TabPages.Add(page);
        }

        DraftRow84[] Rows(int index)=>(index==0?view.Pool:index==1?view.Picks:index==2?view.Rights:view.History)
            ??Array.Empty<DraftRow84>();

        internal void Present(DraftView84 next)
        {
            if(IsDisposed || Disposing)return;
            if(next==null){Close();return;}
            if(ReferenceEquals(view,next))return;
            view=next;
            var owner=Nhl82.Is(view.Owner)?Hockey.Clubs[view.Owner]:"";
            string turn=view.CanPick?"Ваш выбор № "+view.Number:
                view.Number>0 && owner!=""?"№ "+view.Number+" · "+owner:Hockey.Clubs[team];
            title.Text="Драфт НХЛ    /    27 июня "+view.Year+"     •     "+turn;
            title.BackColor=view.CanPick?Look73.Mint:Look73.Ink;
            summary.Text=view.Summary;
            auto.Text=view.Auto?"Вернуть выбор себе":"Поручить выбор штабу";
            for(int i=0;i<captions.Length;i++)tabs.TabPages[i].Text=captions[i]+"  ·  "+Rows(i).Length;
            Fill();Hint();
        }

        static string Number(int n)=>n>0?n.ToString():"—";
        static string[] Cells(DraftRow84 r,int index)
        {
            switch(index)
            {
                case 0:return new[]{r.Name,r.Position,Number(r.Age),r.Country,r.Scout,r.Style,r.Risk,r.Ready,r.Club};
                case 1:return new[]{Number(r.Number),Number(r.Round),r.Owner,r.Origin,r.Name,r.Status};
                case 2:return new[]{r.Name,r.Position,Number(r.Age),r.Owner,r.Until,r.Status,r.Club};
                default:return new[]{Number(r.Year),Number(r.Number),Number(r.Round),r.Owner,r.Origin,r.Name,r.Status};
            }
        }
        static string Key(DraftRow84 r,int tab)=>r==null?null:tab==0 || tab==2?r.Id:r.Number==0?r.Year+"/"+r.Round+"/"+r.Origin:r.Year+"/"+r.Number;
        DraftRow84 SelectedRow()
        {
            var table=tables[tabs.SelectedIndex];
            return table.SelectedItems.Count==1?(DraftRow84)table.SelectedItems[0].Tag:null;
        }
        void Fill()
        {
            if(view==null || tabs.SelectedIndex<0)return;
            int tab=tabs.SelectedIndex;
            var table=tables[tab];
            string query=search.Text.Trim(),was=Key(SelectedRow(),tab);
            var rows=Rows(tab);
            drawing=true;
            ListViewItem focus=null,current=null;
            table.BeginUpdate();
            try
            {
                table.Items.Clear();
                foreach(var r in rows)
                {
                    var fields=Cells(r,tab).Select(x=>string.IsNullOrWhiteSpace(x)?"—":x).ToArray();
                    if(query.Length>0 && !fields.Any(x=>x.IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0))continue;
                    var item=new ListViewItem(fields){Tag=r,ToolTipText=r.Detail??""};
                    if(tab==1 && r.Number>0 && r.Number==view.Number)current=item;
                    if(item==current || tab==2 && r.CanSign)item.BackColor=Color.FromArgb(215,244,234);
                    else if(table.Items.Count%2==1)item.BackColor=ClubUi.Paper;
                    if(was!=null && Key(r,tab)==was)focus=item;
                    table.Items.Add(item);
                }
            }
            finally{table.EndUpdate();drawing=false;}
            if(table.Items.Count>0)
            {
                var item=focus??current??table.Items[0];
                item.Selected=true;item.Focused=true;
                if(table.IsHandleCreated)item.EnsureVisible();
            }
            count.Text="Показано "+table.Items.Count+" из "+rows.Length+"     ·     Сортировка по заголовку";
            Describe();
        }

        void Describe()
        {
            if(view==null)return;
            int tab=tabs.SelectedIndex;
            var row=SelectedRow();
            pick.Visible=tab==0;pick.Enabled=view.CanPick && !string.IsNullOrEmpty(row?.Id);
            sign.Visible=pass.Visible=tab==2;
            sign.Enabled=row?.CanSign==true;pass.Enabled=row?.CanPass==true;
            // Keep contract actions visible even on smaller screens.
            auto.Visible=tab!=2;
            if(row==null)
            {
                details.Text=search.TextLength>0?"Нет совпадений. Измените поиск или сбросьте фильтр.":
                    new[]{"В этом классе пока нет доступных игроков.","Очередь появится после определения порядка выбора.",
                        "Нет действующих прав для просмотра.","После выбора здесь появятся его результат и способ принятия решения."}[tab];
                return;
            }
            string Join(params string[] values)=>string.Join("   ·   ",values.Where(x=>!string.IsNullOrWhiteSpace(x)));
            string lead=tab==0?Join(row.Name,row.Position,row.Country,row.Club,row.Origin,row.Status):
                tab==2?Join(row.Name,row.Owner,string.IsNullOrEmpty(row.Until)?null:"Права до "+row.Until,row.Status):
                Join(row.Year>0?row.Year.ToString():null,"Раунд "+Number(row.Round),"№ "+Number(row.Number),row.Owner,row.Name,row.Status);
            details.Text=lead+"\r\n"+(row.Detail??"");
        }

        void Hint()
        {
            message.ForeColor=Look73.Ink;
            message.Text=tabs.SelectedIndex==2?
                "Отказ сохраняет права до их истечения. Штаб не подпишет игрока сам. Решение можно изменить.":
                tabs.SelectedIndex==1?"Владелец пика выбирает игрока. Исходный клуб показывает, откуда получен пик.":
                tabs.SelectedIndex==3?"Поиск работает по году, клубу и имени. Действующие права и сроки показаны на вкладке «Права».":
                view.Auto?"Игроков за вас выбирает штаб. Верните выбор себе до следующего хода клуба.":
                "Оценки даёт скаут. Выбор закрепляет права НХЛ. Договор с текущим клубом продолжает действовать.";
        }

        void Decide(string kind,int option)
        {
            var row=SelectedRow();
            var reviewed=view;
            bool delegatePick=kind=="auto84";
            if(!delegatePick && string.IsNullOrEmpty(row?.Id))return;
            Order order=createOrder(kind,delegatePick?null:row.Id).With(option);
            order.Years=reviewed.Year;
            string prompt=delegatePick?(option==1?
                "Поручить штабу все следующие выборы? Текущий ход может быть выполнен сразу. Вы сможете вернуть себе будущие выборы.":
                "Вернуть себе все следующие выборы клуба?"):
                kind=="pick84"?"Выбрать игрока «"+row.Name+"» под № "+option+"? Выбор окончательный. Контракт с его клубом сохраняется.":
                option==1?"Предложить первый контракт игроку «"+row.Name+"»?\r\n\r\n"+row.Detail:
                "Отказаться от подписания игрока «"+row.Name+"»? Штаб не подпишет его автоматически. До истечения прав можно передумать.";
            Desk14.Ask(this,"Драфт НХЛ · "+reviewed.Year,prompt,()=>{
                var answer=submit(order);
                if(Desk14.Host(this)==null)Present(refresh());
                if(IsDisposed || !Visible)return;
                message.Text=DeskCommands231.Notice(answer);
                message.ForeColor=answer.Ok?Look73.Mint:Color.Firebrick;
            },()=>view.Year==reviewed.Year && view.Number==reviewed.Number && view.Owner==reviewed.Owner &&
                view.Auto==reviewed.Auto && (delegatePick || (SelectedRow()?.Id==row.Id &&
                    SelectedRow().Status==row.Status && SelectedRow().Detail==row.Detail)));
        }
    }
}
