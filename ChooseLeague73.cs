using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Look73
    {
        internal static readonly Color Ink=Color.FromArgb(21,46,71),Blue=Color.FromArgb(23,87,148),
            Mint=Color.FromArgb(0,116,94),Pale=Color.FromArgb(237,244,249),Light=Color.FromArgb(194,219,238);
        internal static Button Button(string title,bool primary=false)
        {
            var b=new Button{Text=title,FlatStyle=FlatStyle.Flat,AutoSize=true,Height=37,Padding=new Padding(8,3,8,3),
                BackColor=primary?Blue:Pale,ForeColor=primary?Color.White:Ink,Margin=new Padding(3),Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;return b;
        }
        internal static Label Title(string caption,float size=11,bool strong=false)
        {
            return new Label{Text=caption,AutoEllipsis=true,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                Font=new Font("Segoe UI",size,strong?FontStyle.Bold:FontStyle.Regular),ForeColor=Ink,Padding=new Padding(6,1,3,0)};
        }
        internal static TableLayoutPanel Layout(int[] heights)
        {
            var a=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=heights.Length,Padding=new Padding(12)};
            a.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in heights)a.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
            return a;
        }
        internal static DataGridView Table(string[] titles,int[] widths)
        {
            var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,RowHeadersVisible=false,AllowUserToAddRows=false,
                AllowUserToDeleteRows=false,AllowUserToResizeRows=false,AutoGenerateColumns=false,MultiSelect=false,BackgroundColor=Color.White,
                BorderStyle=BorderStyle.None,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,GridColor=Pale,
                EnableHeadersVisualStyles=false,ColumnHeadersHeight=37,SelectionMode=DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing};
            grid.RowTemplate.Height=34;
            grid.ColumnHeadersDefaultCellStyle.BackColor=Ink;grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Ink;
            grid.DefaultCellStyle.ForeColor=Ink;grid.DefaultCellStyle.Padding=new Padding(5,0,1,0);
            grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(197,236,227);grid.DefaultCellStyle.SelectionForeColor=Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(246,249,252);
            for(int i=0;i<titles.Length;i++)grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=titles[i],Width=widths[i],
                MinimumWidth=widths[i],AutoSizeMode=i==titles.Length-1?DataGridViewAutoSizeColumnMode.Fill:DataGridViewAutoSizeColumnMode.None,
                SortMode=DataGridViewColumnSortMode.Automatic});
            return grid;
        }
    }

    internal sealed partial class ChooseLeague73:Editor14
    {
        internal int Team=-1;
        internal bool Dynamic=>dynamicLeague.Checked;
        readonly CheckBox dynamicLeague=new CheckBox{Text="Динамический состав лиг",AutoSize=true,Margin=new Padding(13,11,20,4)};
        readonly Button top=Look73.Button("КХЛ    22"),lower=Look73.Button("ВХЛ    30");
        readonly Label detail=Look73.Title("",11),count=Look73.Title("",10);
        readonly DataGridView table=Look73.Table(new[]{"Клуб","Город","Мест","Состав","Бюджет¹","Статус","Сложность"},
            new[]{162,178,78,87,103,170,134});
        readonly string[][] seed=LeagueData.ReadRows("VhlReserve.csv").ToArray();
        internal ChooseLeague73(int initial=0,bool dynamic=false)
        {
            Text=Snapshots11.Title+"   /   Новая карьера";Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;
            var area=Screen.FromControl(this).WorkingArea;
            MinimumSize=new Size(Math.Min(770,area.Width),Math.Min(520,area.Height));
            ClientSize=new Size(Math.Min(1040,area.Width-24),Math.Min(686,area.Height-48));BackColor=Color.White;
            var panel=Look73.Layout(new[]{72,53,0,95,34,52});
            var title=new Panel{Dock=DockStyle.Fill};
            var headline=Look73.Title("Выберите лигу и клуб",16,true);
            headline.Dock=DockStyle.Top;headline.Height=39;
            var edition=Look73.Title(TermHelp21.Enabled?TermHelp21.Guide:"Начните с выбора клуба. Внизу показаны ожидания правления.",10);
            TermHelp21.Mark(edition,"В офисе откройте «Карьера» → «Настройки страницы». Здесь можно отключить пояснения.");
            title.Controls.Add(edition);title.Controls.Add(headline);
            var leagues=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};
            count.Width=480;count.Dock=DockStyle.None;count.Height=38;
            leagues.Controls.AddRange(new Control[]{top,lower,north,count});
            north.Click+=(o,x)=>Populate(Nhl82.First);
            north.Enabled=NhlData82.Available;
            var bottom=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,AutoScroll=true,WrapContents=false};
            var start=Look73.Button("Начать карьеру   →",true);var back=Look73.Button("Отмена");
            bottom.Controls.AddRange(new Control[]{start,back,preview82,dynamicLeague});
            preview82.Click+=(o,e)=>InspectCamp82();
            detail.BackColor=Look73.Pale;detail.Padding=new Padding(14,3,8,3);
            note=Look73.Title("",9);
            panel.Controls.Add(title,0,0);panel.Controls.Add(leagues,0,1);panel.Controls.Add(table,0,2);
            panel.Controls.Add(detail,0,3);panel.Controls.Add(note,0,4);panel.Controls.Add(bottom,0,5);Controls.Add(panel);
            dynamicLeague.AccessibleDescription="В КХЛ и ВХЛ клубы смогут менять лигу по итогам сезона.";
            dynamicLeague.Checked=dynamic;dynamicLeague.CheckedChanged+=(o,x)=>Describe();start.Click+=(o,x)=>{Describe();if(Team>=0)Accept14();};
            back.Click+=(o,x)=>Cancel14();AcceptButton=start;CancelButton=back;
            top.Click+=(o,x)=>Populate(0);lower.Click+=(o,x)=>Populate(Registry7.Slot(105));
            // SelectionChanged can fire while CurrentRow still points at the previous club.
            table.CurrentCellChanged+=(o,x)=>Describe();
            table.CellDoubleClick+=(o,x)=>{if(x.RowIndex>=0)start.PerformClick();};
            table.Resize+=(s,e)=>{
                if(!table.IsHandleCreated || table.CurrentRow==null || table.Height<=table.ColumnHeadersHeight)return;
                int at=table.CurrentRow.Index,visible=table.DisplayedRowCount(false);
                if(visible>0 && at>=table.FirstDisplayedScrollingRowIndex+visible)
                    table.FirstDisplayedScrollingRowIndex=Math.Max(0,at-visible+1);
            };
            Populate(initial);
        }
        string Link(int t)
        {
            if(t<Registry7.First)return string.Join(", ",Affiliate.All.Where(a=>a.Parent==t).Select(a=>a.Name).DefaultIfEmpty("нет партнёра"));
            int k=Affiliate.All.Single(x=>x.Id==Registry7.VId(t)).Parent;return k<0?"без головного клуба":Hockey.Clubs[k];
        }
        void Describe()
        {
            if(!(table.CurrentRow?.Tag is int t)){Team=-1;return;}
            Team=t;if(Nhl82.Is(t)){Describe82(t);return;}var a=Arena.All[t];var p=ClubProfile.All[t];
            detail.Text=Hockey.Clubs[t]+"    ·    "+a.Name+"    /    "+a.Seats.ToString("N0")+" мест    /    "+Link(t)+
                "\r\nЦель правления — место не ниже "+p.Target+". "+(t>=Registry7.First && Link(t)!="без головного клуба"?
                "Продавать можно только своих игроков. Для заявки в КХЛ потребуется самостоятельность.":
                t>=Registry7.First?(Dynamic?"Заявку в КХЛ можно подать по 1 марта в разделе «Лицензирование».":"Для вступления в КХЛ включите динамический состав лиг."):"Клуб управляет контрактами и командированием в ВХЛ.");
        }
        void Populate(int focus)
        {
            bool nh=Nhl82.Is(focus) && NhlData82.Available;
            if(Nhl82.Is(focus) && !nh)focus=0;
            north.BackColor=nh?Look73.Blue:Look73.Pale;north.ForeColor=nh?Color.White:Look73.Ink;
            preview82.Visible=nh;
            note.Text=nh?"¹ Прогноз нагрузки в млн USD при потолке 104 млн. Состав можно менять до подачи заявки. Динамика лиг относится к КХЛ и ВХЛ.":
                NhlData82.Available?"¹ Поддержка за сезон в млн ₽. Состав и финансы — стартовые оценки. ВХЛ использует модельные арены и связи.":
                "¹ Поддержка за сезон в млн ₽. Для старта НХЛ нужен локальный пакет Nhl82.dat в папке игры.";
            table.Columns[0].MinimumWidth=nh?252:162;table.Columns[0].Width=nh?252:162;
            table.Columns[1].MinimumWidth=nh?149:178;table.Columns[1].Width=nh?149:178;
            table.Columns[3].HeaderText=nh?"Сила":"Состав";
            table.Columns[4].HeaderText=nh?"Заявка¹":"Бюджет¹";
            table.Columns[5].HeaderText=nh?"Дивизион":"Статус";
            table.Columns[6].HeaderText=nh?"Цель":"Сложность";
            table.Columns[6].MinimumWidth=nh?90:134;
            if(nh){Populate82(focus);return;}
            bool v=focus>=Registry7.First;
            top.BackColor=v?Look73.Pale:Look73.Blue;top.ForeColor=v?Look73.Ink:Color.White;
            lower.BackColor=!v?Look73.Pale:Look73.Blue;lower.ForeColor=!v?Look73.Ink:Color.White;
            count.Text=v?"Всероссийская хоккейная лига   /   Кубок Петрова":"Континентальная хоккейная лига   /   Кубок Гагарина";
            table.Rows.Clear();int select=0;
            var imported=OpeningSkills341.Installed;
            foreach(int t in (v?Registry7.Lower:Registry7.Opening).OrderBy(i=>Hockey.Clubs[i]))
            {
                var a=Arena.All[t];var p=ClubProfile.All[t];decimal budget=Snapshots11.FinanceStart?Terms65.All[t].Core/1000000m:p.Owner+p.Public;
                var farm=Affiliate.All.SingleOrDefault(x=>x.Id==Registry7.VId(t));
                var rank=!imported?"—":(v
                    ?Opening8.Preview(seed,Registry7.Keys[t])
                    :OpeningSkills341.PreviewKhl(t)).OrderByDescending(x=>x).Take(20).DefaultIfEmpty().Average().ToString("0.0");
                string status=!v || farm.Parent<0?"Самостоятельный":farm.Limit==40?"Фарм-клуб":"Партнёр";
                string risk=budget<(v?410:910)?"Высокая":budget>(v?680:1320)?"Низкая":"Средняя";
                int i=table.Rows.Add(Hockey.Clubs[t],a.City,a.Seats.ToString("N0"),rank,budget.ToString("0.##"),status,risk);
                table.Rows[i].Tag=t;if(t==focus)select=i;
            }
            table.CurrentCell=table[0,select];Describe();
        }
    }
}
