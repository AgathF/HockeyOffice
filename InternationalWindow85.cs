using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Both clients use only the authorized desk projection. Incoming negotiations
    // are addressed by their own reference, never by the player's public id.
    internal sealed class InternationalWindow85 : Form
    {
        readonly Func<string,string,Order> create;
        readonly Func<Order,Answer> send;
        readonly Func<InternationalView85> read;
        InternationalView85 view;
        readonly TabControl tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(16,6)};
        readonly SortableTable[] tables=new SortableTable[2];
        readonly Label count=Look73.Title("",9),notice=Look73.Title("",10,true);
        readonly PlayerPortrait portrait=new PlayerPortrait{Name="InternationalPortrait",Width=88,Dock=DockStyle.Right};
        readonly TextBox details=ClubUi.TextArea(),search=ClubUi.Field(215,90);
        readonly ComboBox league=ClubUi.Choice(new[]{"Все лиги"},128),
            position=ClubUi.Choice(new[]{"Все амплуа","Нападающий","Защитник","Вратарь"},138),
            role=ClubUi.Choice(Hockey.Roles,162);
        readonly CheckBox available=new CheckBox{Text="Доступные",AutoSize=true,Margin=new Padding(8,10,5,3)};
        readonly NumericUpDown wage=ClubUi.Number(1,Pay29.MaxWage,1),years=ClubUi.Number(1,4,1),fee=ClubUi.Number(0,500,0);
        readonly Button offer=Look73.Button("Предложить контракт",true),rights=Look73.Button("Приобрести права"),
            quote=Look73.Button("Запросить условия"),accept=Look73.Button("Согласовать",true),
            cancel=Look73.Button("Отклонить / отозвать"),edit=Look73.Button("Пересмотреть условия");
        readonly FlowLayoutPanel terms;
        readonly MarketFilters422 ranges=new MarketFilters422{Dock=DockStyle.Fill,Height=36};
        bool drawing;
        bool Inbox=>tabs.SelectedIndex==1;
        SortableTable Table=>tables[Inbox?1:0];
        MarketRow85 Selected=>Table.SelectedItems.Count==1 ? Table.SelectedItems[0].Tag as MarketRow85 : null;
        string Key(MarketRow85 row)=>Inbox?row?.Ref:row?.Id;

        internal InternationalWindow85(int team,InternationalView85 initial,Func<string,string,Order> createOrder,
            Func<Order,Answer> submit,Func<InternationalView85> refresh,string focusId=null)
        {
            create=createOrder;send=submit;read=refresh;
            Text="Международный рынок";Name="InternationalWindow85";
            Font=new Font("Segoe UI",10);ForeColor=Look73.Ink;BackColor=Color.White;
            StartPosition=FormStartPosition.CenterParent;KeyPreview=true;
            // The search bar takes two lines at this width. Leave room for
            // players below both the filters and the table's column headers.
            ClientSize=new Size(1190,728);MinimumSize=new Size(750,640);
            var area=Screen.FromPoint(Cursor.Position).WorkingArea;
            Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
            var layout=Look73.Layout(new[]{48,48,42,0,90,44,48,48});
            Controls.Add(layout);
            var title=Look73.Title("Международный рынок    /    "+Hockey.Clubs[team],14,true);
            title.ForeColor=Color.White;title.BackColor=Look73.Ink;title.Padding=new Padding(12,0,5,0);
            layout.Controls.Add(title,0,0);
            var filters=ClubUi.Row(ClubUi.Label("Поиск"),search,league,position,available,ClubUi.Button("Сбросить",()=>ResetFilters()));
            search.AccessibleName="Имя, клуб или владелец прав";
            league.AccessibleName="Лига";position.AccessibleName="Амплуа";
            count.Dock=DockStyle.None;count.AutoSize=true;count.Margin=new Padding(8,10,3,3);
            filters.Controls.Add(count);
            layout.Controls.Add(filters,0,1);
            ranges.Reset(initial.Nhl);
            ranges.Changed+=()=>Fill();
            layout.Controls.Add(ranges,0,2);
            layout.Controls.Add(tabs,0,3);
            AddTable(0,"Хоккеисты");AddTable(1,"Заявки");
            details.Name="InternationalDetails85";details.AccessibleName="Статус и условия сделки";
            details.BackColor=Look73.Pale;details.BorderStyle=BorderStyle.None;
            var summary=new Panel{Dock=DockStyle.Fill};
            summary.Controls.AddRange(new Control[]{details,portrait});
            layout.Controls.Add(summary,0,4);
            years.Width=47;wage.Width=65;fee.Width=65;
            string unit=initial.Nhl?"Оклад, ×100 тыс. USD/год":"Оклад, млн ₽/год";
            wage.AccessibleName=unit;years.AccessibleName="Срок, лет";fee.AccessibleName="Компенсация, млн ₽";
            role.AccessibleName="Обещанная роль";
            terms=ClubUi.Row(ClubUi.Label(unit),wage,ClubUi.Label("Лет"),years,role,ClubUi.Label("Клубу, млн ₽"),fee);
            layout.Controls.Add(terms,0,5);
            var actions=ClubUi.Row(quote,offer,rights,accept,cancel,edit);
            layout.Controls.Add(actions,0,6);
            var messages=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
            notice.Dock=DockStyle.None;notice.AutoSize=true;notice.AutoEllipsis=false;
            messages.Controls.Add(notice);
            messages.SizeChanged+=(s,e)=>notice.MaximumSize=new Size(Math.Max(100,messages.Width-SystemInformation.VerticalScrollBarWidth-4),0);
            layout.Controls.Add(messages,0,7);
            foreach(var pair in new[]{new{Row=filters,Index=1},new{Row=terms,Index=5},new{Row=actions,Index=6}})
            {
                pair.Row.Margin=Padding.Empty;
                layout.RowStyles[pair.Index].SizeType=SizeType.AutoSize;
            }
            // Wrap the filters as well as the editors on narrow windows.
            layout.Resize+=(s,e)=>filters.MaximumSize=new Size(Math.Max(300,layout.ClientSize.Width-layout.Padding.Horizontal),0);
            search.TextChanged+=(s,e)=>Fill();
            position.SelectedIndexChanged+=(s,e)=>Fill();
            league.SelectedIndexChanged+=(s,e)=>Fill();
            available.CheckedChanged+=(s,e)=>Fill();
            tabs.SelectedIndexChanged+=(s,e)=>{
                ranges.Visible=!Inbox;
                layout.RowStyles[2].Height=Inbox?0:42;
                if(!drawing)ResetFilters();
            };
            quote.Click+=(s,e)=>RequestTerms();
            offer.Click+=(s,e)=>Decide("intl85");rights.Click+=(s,e)=>Decide("rights85");
            accept.Click+=(s,e)=>Decide("accept85");cancel.Click+=(s,e)=>Decide("cancel85");
            edit.Click+=(s,e)=>Revise();
            KeyDown+=(s,e)=>{
                if(e.Control && e.KeyCode==Keys.F){search.Focus();search.SelectAll();e.SuppressKeyPress=true;}
                if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;if(search.TextLength>0)search.Clear();else Close();}
            };
            Shown+=(s,e)=>{
                Message("Если договор действует, сначала нужно согласие клуба. Затем у игрока два дня на выбор предложения.");
                Present(initial,focusId);
            };
        }

        void AddTable(int index,string name)
        {
            var page=new TabPage(name){Padding=new Padding(3),BackColor=Color.White};
            var table=new SortableTable{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,
                HideSelection=false,MultiSelect=false,ShowItemToolTips=true,ForeColor=Look73.Ink,
                BorderStyle=BorderStyle.None,Name="InternationalTable85_"+index,AccessibleName=name};
            tables[index]=table;
            var widths=index==0?new[]{192,117,54,78,166,80,164,152,146}:new[]{197,116,53,88,160,169,244};
            var headers=index==0?new[]{"Хоккеист","Амплуа","Лет","Рейтинг",SortableTable.Pay14,"Лига","Клуб","Права","Статус"}:
                new[]{"Хоккеист","Амплуа","Лет","Лига","Клуб","Права","Статус"};
            foreach(string header in headers)
                table.Columns.Add(header,widths[table.Columns.Count]);
            table.Resize+=(s,e)=>{
                int surplus=Math.Max(0,table.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-6-widths.Sum());
                for(int i=0;i<widths.Length;i++)table.Columns[i].Width=widths[i]+surplus*widths[i]/widths.Sum();
                if(!drawing && table.SelectedItems.Count==1)table.SelectedItems[0].EnsureVisible();
            };
            table.SelectedIndexChanged+=(s,e)=>{if(!drawing && tabs.SelectedIndex==index)Describe();};
            page.Controls.Add(table);tabs.TabPages.Add(page);
        }

        void Message(string text,bool error=false)
        {
            ((Panel)notice.Parent).AutoScrollPosition=Point.Empty;
            notice.ForeColor=error?Color.Firebrick:Look73.Ink;
            notice.Text=text;
        }

        internal void Present(InternationalView85 next,string focusId=null)
        {
            if(IsDisposed || Disposing)return;
            if(next==null){Close();return;}
            if(ReferenceEquals(view,next))return;
            var prior=Selected;
            var edited=new[]{(int)wage.Value,(int)years.Value,role.SelectedIndex,(int)fee.Value};
            view=next;
            tabs.TabPages[0].Text="Хоккеисты   ·   "+view.Players.Length;
            tabs.TabPages[1].Text="Заявки   ·   "+view.Inbox.Length;
            drawing=true;
            string previous=league.Text;
            league.Items.Clear();league.Items.Add("Все лиги");
            league.Items.AddRange(view.Players.Concat(view.Inbox).Select(r=>r.League)
                .Where(s=>!string.IsNullOrEmpty(s)).Distinct().OrderBy(s=>s).Cast<object>().ToArray());
            league.SelectedIndex=Math.Max(0,league.Items.IndexOf(previous));
            drawing=false;
            Fill(focusId??Key(prior));
            var row=Selected;
            // Keep an unsent draft across unrelated manager actions. A different
            // offer or contract must be reviewed with its own defaults.
            if(!Inbox && prior!=null && row!=null && prior.Id==row.Id && prior.Wage==row.Wage &&
                prior.Years==row.Years && prior.Fee==row.Fee && prior.Role==row.Role &&
                prior.CanRights==row.CanRights && prior.CanOffer==row.CanOffer && prior.Entry==row.Entry)
                SetTerms(edited[0],edited[1],edited[2],edited[3]);
        }

        void ResetFilters(string focusId=null)
        {
            drawing=true;
            search.Clear();league.SelectedIndex=position.SelectedIndex=0;
            available.Checked=false;available.Text=Inbox?"Ждут ответа":"Доступные";
            ranges.Reset(view.Nhl);
            drawing=false;
            Fill(focusId);
        }

        static string Normalize(string s)=>(s??"").ToLowerInvariant().Replace('ё','е');
        void Fill(string focusId=null)
        {
            if(drawing || view==null || tabs.SelectedIndex<0)return;
            var table=Table;
            var source=Inbox?view.Inbox:view.Players;
            string key=focusId??Key(Selected);
            var query=Normalize(search.Text).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            drawing=true;
            ListViewItem selected=null;
            table.BeginUpdate();
            try
            {
                table.Items.Clear();
                var rows=new System.Collections.Generic.List<ListViewItem>();
                foreach(var r in source)
                {
                    if(league.SelectedIndex>0 && r.League!=league.Text || position.SelectedIndex>0 && r.Position!=position.Text)continue;
                    if(available.Checked && !(Inbox?r.CanAccept:r.CanOffer || r.CanRights))continue;
                    if(!Inbox && !ranges.Matches(r.Age,r.Rating422,r.Pay422))continue;
                    string age=r.Age>0?r.Age.ToString():null;
                    var fields=Inbox?new[]{r.Name,r.Position,age,r.League,r.Club,r.Rights,r.Status}:
                        new[]{r.Name,r.Position,age,r.Rating422,r.Pay422,r.League,r.Club,r.Rights,r.Status};
                    if(query.Length>0 && !query.All(Normalize(string.Join(" ",fields)).Contains))continue;
                    var item=new ListViewItem(fields.Select(s=>string.IsNullOrWhiteSpace(s)?"—":s).ToArray()){Tag=r,ToolTipText=r.Detail??""};
                    if(Inbox && r.CanAccept)item.BackColor=Color.FromArgb(215,244,234);
                    else if(rows.Count%2==1)item.BackColor=ClubUi.Paper;
                    if(key!=null && Key(r)==key)selected=item;
                    rows.Add(item);
                }
                table.Items.AddRange(rows.ToArray());
            }
            finally{table.EndUpdate();drawing=false;}
            if(selected==null && focusId!=null)Message("Игрок уже недоступен. Проверьте его клуб и права, затем выберите строку.",true);
            else if(table.Items.Count>0)
            {
                var item=selected??table.Items[0];
                item.Selected=true;item.Focused=true;
                if(table.IsHandleCreated)item.EnsureVisible();
            }
            count.Text="Показано "+table.Items.Count+" из "+source.Length;
            Describe();
        }

        void SetTerms(int salary,int duration,int promise,int price)
        {
            wage.Value=Math.Max(1,Math.Min(Pay29.MaxWage,salary));years.Value=Math.Max(1,Math.Min(4,duration));
            role.SelectedIndex=Math.Max(0,Math.Min(2,promise));fee.Value=Math.Max(0,Math.Min(500,price));
        }

        string Salary(int value)=>view.Nhl?NhlRules82.Usd(value*100000L):value+" млн ₽";

        void RequestTerms()
        {
            var row=Selected;
            if(row==null || Inbox)return;
            Describe();
            string termsText=row.CanOffer?Salary(row.Wage)+" за сезон на "+row.Years+" г.   ·   "+role.Text+
                (row.Fee>0?"   ·   клубу "+row.Fee+" млн ₽":"   ·   без компенсации"):
                "За права НХЛ — "+row.Fee+" млн ₽. Договор игрока сохранится.";
            Message(row.Name+"   /   "+termsText);
        }

        void Describe()
        {
            var row=Selected;
            notice.Text="";
            portrait.Present(row?.Id,row?.Name);
            portrait.Visible=row!=null;
            bool contract=row?.CanOffer==true,claim=row?.CanRights==true;
            details.ForeColor=!Inbox && row!=null && !contract && !claim?Color.Maroon:Look73.Ink;
            terms.Visible=!Inbox && (contract || claim);
            offer.Visible=rights.Visible=quote.Visible=!Inbox;
            accept.Visible=cancel.Visible=edit.Visible=Inbox;
            offer.Enabled=contract;rights.Enabled=claim;quote.Enabled=contract || claim;
            wage.Enabled=years.Enabled=contract && !row.Entry;role.Enabled=contract;
            fee.Enabled=claim || contract && row.Fee>0;
            accept.Enabled=row?.CanAccept==true;cancel.Enabled=row?.CanCancel==true;
            edit.Enabled=Inbox && row!=null && !row.CanAccept && view.Players.Any(p=>p.Id==row.Id && (row.Wage>0?p.CanOffer:p.CanRights));
            SetTerms(row?.Wage??1,row?.Years??1,row?.Role??0,row?.Fee??0);
            if(row==null)
            {
                details.Text=!Inbox && !ranges.Valid?MarketFilters422.Invalid:Table.Items.Count>0?"Выберите хоккеиста в таблице.":
                    Inbox && view.Inbox.Length==0?"Здесь появятся ваши предложения и запросы других клубов.":"Нет совпадений. Измените поиск или сбросьте фильтры.";
                return;
            }
            details.Text=row.Name+"   ·   "+row.Club+"   ·   "+row.Status+"\r\n"+row.Detail+
                (!Inbox && contract && row.Entry?"\r\nОклад и срок первого контракта фиксированы.":"");
        }

        void Revise()
        {
            var row=Selected;
            if(!Inbox || !edit.Enabled || row==null)return;
            drawing=true;tabs.SelectedIndex=0;drawing=false;
            ResetFilters(row.Id);
            var player=Selected;
            if(player?.Id!=row.Id)return;
            if(row.Wage>0 && player.CanOffer)
                SetTerms(player.Entry?player.Wage:row.Wage,player.Entry?player.Years:row.Years,row.Role,row.Fee);
            else if(player.CanRights)fee.Value=Math.Max(0,Math.Min(500,row.Fee));
        }

        internal Order ContractOrder36()
        {
            var row=Selected;
            if(Inbox || row?.CanOffer!=true)return null;
            var order=create("intl85",row.Id);
            order.Amount=(int)wage.Value;order.Years=(int)years.Value;
            order.Role=role.SelectedIndex;order.Fee=(int)fee.Value;
            return order;
        }

        void Decide(string kind)
        {
            var row=Selected;
            if(row==null || string.IsNullOrEmpty(Key(row)))return;
            var order=kind=="intl85"?ContractOrder36():create(kind,Key(row));
            if(order==null)return;
            string prompt=row.Name+"   ·   "+row.Club+"\r\n\r\n";
            switch(kind)
            {
                case "intl85":
                    prompt+=Hockey.Roles[order.Role]+"   ·   "+Salary(order.Amount)+
                        " за сезон на "+order.Years+" г.\r\nКомпенсация клубу "+order.Fee+" млн ₽."+
                        "\r\n\r\nЕсли договор действует, сначала нужно согласие клуба. У игрока два дня на выбор предложения.\r\nОтправить условия?";
                    break;
                case "rights85":
                    if(Inbox || !row.CanRights)return;
                    order.Fee=(int)fee.Value;
                    prompt+="Предложить "+order.Fee+" млн ₽ за права НХЛ?\r\nИгрок сохраняет клуб и действующий договор.";
                    break;
                case "accept85":
                    if(!Inbox || !row.CanAccept)return;
                    prompt+=row.Detail+"\r\n\r\nСогласовать условия?";
                    break;
                case "cancel85":
                    if(!Inbox || !row.CanCancel)return;
                    prompt+=row.Detail+"\r\n\r\nОтменить эту заявку?";
                    break;
                default:return;
            }
            bool wasInbox=Inbox;
            var terms14=new[]{(int)wage.Value,(int)years.Value,role.SelectedIndex,(int)fee.Value};
            Desk14.Ask(this,Text,prompt,()=>{
                var answer=send(order);
                if(Desk14.Host(this)==null)Present(read());
                if(!IsDisposed && Visible)Message(DeskCommands231.Notice(answer),!answer.Ok);
            },()=>Inbox==wasInbox && Selected!=null && Key(Selected)==Key(row) && Selected.Club==row.Club &&
                Selected.Status==row.Status && Selected.Detail==row.Detail && Selected.Wage==row.Wage &&
                Selected.Fee==row.Fee && Selected.Years==row.Years && Selected.Role==row.Role &&
                terms14.SequenceEqual(new[]{(int)wage.Value,(int)years.Value,role.SelectedIndex,(int)fee.Value}));
        }
    }
}
