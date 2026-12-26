using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        readonly DeskState6 commerceState=new DeskState6();
        void RenderCommerce6()
        {
            if(game.Room!=null) {economyBody.Controls.Add(Line("В совместной карьере откройте «Мой клуб» → «Продажи», «Магазин» или «Партнёры»."));return;}
            economyBody.Controls.Add(new CommerceDesk6(game,commerceState,action=>Change(action)));
        }
        void CommerceLink6(FlowLayoutPanel parent,string title,int page)
        {
            var button=new Button {Text=title,AutoSize=true,FlatStyle=FlatStyle.Flat,
                ForeColor=Color.White,BackColor=Color.FromArgb(21,96,109)};
            button.Click+=delegate {commerceState.Page=page;section=9;RenderEconomy();};
            parent.Controls.Add(button);
        }
    }

    internal sealed class DeskState6
    {
        internal int Page,Period;
        internal string Item,Notice;
        internal Career Career;
        internal Func<string,int[],bool> Matches14;
        internal Action ClearOrder14;
    }

    internal sealed partial class CommerceDesk6 : UserControl
    {
        readonly Career c;
        readonly ClubActor232 actor;
        readonly int t;
        readonly ClubAccount a;
        readonly Commerce6 book;
        readonly DeskState6 state;
        readonly Action<Func<string>> save;
        readonly FlowLayoutPanel nav=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Top,Padding=new Padding(8,3,8,3)};
        readonly FlowLayoutPanel body=new FlowLayoutPanel {FlowDirection=FlowDirection.TopDown,WrapContents=false,
            AutoScroll=true,Dock=DockStyle.Fill,Padding=new Padding(12,5,12,16)};
        static readonly Color Ink=Color.FromArgb(22,51,74),Teal=Color.FromArgb(12,105,109),
            Soft=Color.FromArgb(231,241,245),Muted=Color.FromArgb(72,97,113),Red=Color.FromArgb(166,60,35);
        readonly string[] pages={"Обзор","Матч и цены","Магазин","Спонсоры","Переход игрока"};
        int Span => Math.Max(815,body.ClientSize.Width-56);
        static string Num(long n) => n.ToString("N0");
        string M(long n) => ClubMoney86.M(t,n);
        string Money(long n) => ClubMoney86.Cash(t,n);
        string Million => ClubMoney86.Million(t);
        string Unit => ClubMoney86.Unit(t);
        string EditorUnit => Nhl82.Is(t)?"×0,1 USD":"₽";
        static string Pct(double x) => x<0?"—":x.ToString("N1")+"%";
        static string On(bool on) => on?"вкл.":"выкл.";

        internal CommerceDesk6(Career career,DeskState6 view,Action<Func<string>> writer)
        {
            c=career;t=c.Club;a=c.Accounts[t];book=c.Shop6(t);state=view;save=writer;
            if(state.Career!=c) {state.Career=c;state.Item=null;state.Notice=null;}
            actor=c.Local232();
            Font=new Font("Segoe UI",10f);
            BackColor=Color.White;ForeColor=Ink;Dock=DockStyle.Fill;
            nav.BackColor=Soft;
            Controls.Add(body);Controls.Add(nav);
            for(int i=0;i<pages.Length;i++)
            {
                int page=i;
                nav.Controls.Add(Btn(pages[i],()=>{state.Notice=null;ShowPage6(page);}));
            }
            body.SizeChanged+=delegate {
                foreach(Control x in body.Controls)
                {
                    if(x is DataGridView) x.Width=Span;
                    if(x is Label || x is FlowLayoutPanel) x.MaximumSize=new Size(Span,0);
                }
            };
            ShowPage6(state.Page);
        }

        internal void ShowPage6(int page)
        {
            state.Page=page;
            body.SuspendLayout();
            try
            {
                while(body.Controls.Count>0) body.Controls[0].Dispose();
                body.AutoScrollPosition=Point.Empty;
                for(int i=0;i<nav.Controls.Count;i++)
                {
                    nav.Controls[i].BackColor=i==page?Ink:Soft;
                    nav.Controls[i].ForeColor=i==page?Color.White:Ink;
                }
                if(!String.IsNullOrEmpty(state.Notice)) TextLine(state.Notice,Teal,true);
                switch(page)
                {
                    case 0: Overview();break;
                    case 1: Tickets();break;
                    case 2: Store();break;
                    case 3: Deals();break;
                    case 4: Purchase();break;
                }
                if(page!=0)Office.Track14(body);
            }
            finally {body.ResumeLayout(true);}
        }

        void Commit(Func<string> change) {save(()=>state.Notice=change());}
        Label Caption(string text,Color color,bool bold=false) => new Label {Text=NhlMoney82.Caption(t,text),AutoSize=true,
            ForeColor=color,UseMnemonic=false,Font=bold?new Font(Font,FontStyle.Bold):Font,Margin=new Padding(4,6,6,5)};
        Label TextLine(string text,Color color,bool bold=false)
        {
            var l=Caption(text,color,bold);
            l.MaximumSize=new Size(Span,0);body.Controls.Add(l);return l;
        }
        void Title(string text)
        {
            var l=TextLine(text,Ink,true);l.Font=new Font(Font.FontFamily,12.5f,FontStyle.Bold);
        }
        FlowLayoutPanel Row(params Control[] fields)
        {
            var row=new FlowLayoutPanel {AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
                WrapContents=true,MaximumSize=new Size(Span,0),Margin=new Padding(0,2,0,2)};
            row.Controls.AddRange(fields);body.Controls.Add(row);return row;
        }
        Button Btn(string name,Action action,bool primary=false)
        {
            var b=new Button {Text=name,AutoSize=true,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,
                Padding=new Padding(7,2,7,2),Margin=new Padding(3),BackColor=primary?Teal:Soft,
                ForeColor=primary?Color.White:Ink};
            b.FlatAppearance.BorderSize=0;
            b.Click+=delegate{action();};return b;
        }
        NumericUpDown Number(string name,int value,int min,int max,int step=1) =>
            new NumericUpDown {AccessibleName=name,Minimum=min,Maximum=max,Value=Math.Max(min,Math.Min(max,value)),
                Increment=step,Width=Math.Max(88,Font.Height*5),ThousandsSeparator=true,Margin=new Padding(2,5,8,2)};
        ComboBox Pick(string name,string[] items,int selected=0,int width=210)
        {
            var box=new ComboBox {AccessibleName=name,DropDownStyle=ComboBoxStyle.DropDownList,Width=width,
                Margin=new Padding(3,5,8,2),DropDownWidth=Math.Max(270,width)};
            box.Items.AddRange(items);
            if(items.Length>0) box.SelectedIndex=Math.Max(0,Math.Min(items.Length-1,selected));
            return box;
        }
        CheckBox Switch(string name,bool value) => new CheckBox {AutoSize=true,AccessibleName=name,Checked=value,
            Text=name,Margin=new Padding(7,7,9,4),ForeColor=Ink};
        DataGridView Table(string headers,int height,int first=190,bool select=false)
        {
            var g=new DataGridView {Width=Span,Height=height,ReadOnly=true,AutoGenerateColumns=false,
                RowHeadersVisible=false,AllowUserToResizeRows=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
                MultiSelect=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,GridColor=Soft,
                CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,EnableHeadersVisualStyles=false,
                ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight=Font.Height+16,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
            g.RowTemplate.Height=Font.Height+11;
            g.ColumnHeadersDefaultCellStyle.BackColor=Ink;
            g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
            g.ColumnHeadersDefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            g.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            g.DefaultCellStyle.Padding=new Padding(4,0,5,0);
            g.DefaultCellStyle.SelectionBackColor=select?Color.FromArgb(201,232,231):Soft;
            g.DefaultCellStyle.SelectionForeColor=Ink;
            g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(245,248,250);
            foreach(string header in headers.Split('|'))
            {
                int i=g.Columns.Count;
                int width=i==0?first:Math.Max(75,TextRenderer.MeasureText(header,Font).Width+15);
                var column=new DataGridViewTextBoxColumn {HeaderText=header,Name="c"+i,
                    MinimumWidth=width,FillWeight=width,SortMode=DataGridViewColumnSortMode.NotSortable};
                g.Columns.Add(column);
            }
            g.Columns[0].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;
            g.Columns[0].HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleLeft;
            body.Controls.Add(g);return g;
        }
        void Fit(DataGridView grid)
        {
            grid.Height=grid.ColumnHeadersHeight+grid.RowTemplate.Height*grid.Rows.Count+22;
            grid.ClearSelection();
        }
        void Metric(string title,string value,FlowLayoutPanel panel,Color color)
        {
            var l=Caption(title+"\r\n"+value,color,true);
            l.BackColor=Soft;l.Padding=new Padding(12,8,12,8);l.MinimumSize=new Size(180,0);
            panel.Controls.Add(l);
        }
        void Overview()
        {
            int from=state.Period==0?Career.August(c.SeasonYear):Math.Max(0,c.Day-29);
            int before=state.Period==0?Career.August(c.SeasonYear-1):from-30;
            int until=state.Period==0?Math.Min(from,(c.Date.AddYears(-1)-Fixture.Start).Days+1):from;
            var now=c.SummaryAt6(t,from,c.Day+1);
            var prior=c.SummaryAt6(t,before,until);
            var projection=c.Remainder6(t);
            bool compare=before>=book.Since && until>before;
            var period=Pick("Период",new[]{"С начала сезона","Последние 30 дней"},state.Period);
            period.SelectedIndexChanged+=delegate {state.Period=period.SelectedIndex;ShowPage6(0);};
            Row(period,Caption("Коммерция с "+c.DateOf(Math.Max(from,a.Opened))+"   •   "+Million+"   •   "+Hockey.Clubs[t],Ink,true));
            var metrics=Row();
            Metric("Выручка",M(now.Sales),metrics,Ink);
            Metric("Прямые расходы",M(now.Costs),metrics,Ink);
            Metric("Прибыль",M(now.Margin),metrics,now.Margin<0?Red:Teal);
            Metric("Денежный поток",M(now.Cash),metrics,now.Cash<0?Red:Teal);
            var g=Table("Направление|Выручка|Расходы|Прибыль|Ранее¹|Поток|План²",340,189);
            for(int i=0;i<now.Rows.Length;i++)
            {
                var x=now.Rows[i];
                int row=g.Rows.Add(x.Name,M(x.Revenue),M(x.Cost),M(x.Profit),compare?M(prior.Rows[i].Profit):"—",
                    M(x.Cash),M(projection.Rows[i].Profit));
                g.Rows[row].Cells[3].Style.ForeColor=x.Profit<0?Red:Teal;
            }
            Fit(g);
            TextLine("¹ Прибыль за "+(state.Period==0?"тот же отрезок прошлого сезона":"предыдущие 30 дней")+
                ". Прочерк означает, что полной истории нет.   ² Прибыль с текущей даты до 31.07."+(c.SeasonYear+1)+".",Muted);
            TextLine("До конца июля   •   выручка "+M(projection.Sales)+"   •   прибыль "+M(projection.Margin)+
                "   •   поток "+M(projection.Cash)+" "+Million+"   •   домашних игр "+projection.Games+
                "   •   зрителей "+Num(projection.Crowd),Teal,true);
            TextLine("Текущая форма, опубликованные матчи и действующие договоры. Для автозаказа предполагается пополнение по спросу. Возможные штрафы, будущие концерты и ещё не назначенные серии не заложены.",Muted);
            TextLine("Закупки уменьшают бюджет сразу. В расходы попадает стоимость проданного товара. Аренда, доля оператора и организация матча отнесены к билетам. Прибыль здесь до общехозяйственных расходов.",Muted);
            Title("Все операции клуба за период");
            var plan=c.Forecast41(t);
            TextLine("Поступления "+M(now.In)+"   •   выплаты "+M(now.Out)+"   •   изменение бюджета "+M(now.ClubFlow)+
                "   •   остаток "+M(c.Money(t))+"   •   долг "+M(a.Debt)+" "+Million,Ink,true);
            TextLine("Бюджет на "+c.BudgetDate86(t)+"   •   остаток "+M(plan.End)+" "+Million+". Это отдельная оценка с зарплатами и обслуживанием долга по средней выручке от матчей. С коммерческим планом её складывать нельзя.",Muted);
            if(book.Since>from) TextLine("Себестоимость по статьям с "+c.DateOf(book.Since)+". В прежних матчах общие расходы показаны в строке билетов.",Red);
            TextLine("Отдел   •   цены "+On(book.DelegatePrices)+"   •   заказы "+On(book.AutoStock)+"   •   договоры "+On(book.DelegateDeals),Ink,true);
            foreach(var line in book.Log.Take(6)) TextLine(line,Muted);
        }
    }
}
