using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        private void Budget5()
        {
            section=8;
            pages.SelectedTab=economyPage;
            RenderEconomy();
            Activate();
        }
        internal HistoryDesk5 HistoryWindow5(int index=0,int team=-1,string id=null,int year=-1)
        {
            var f=new HistoryDesk5(game,Font,index,team,id,year,ink,blue);
            f.OpenClub=t=>OpenClub(t,f);
            f.OpenPlayer=p=>OpenProfile(p,f);
            f.Legacy=OpenPlayerHistory;
            f.Budget=Budget5;
            f.Archive=()=>OpenSeason82(Archive22.Start-1,Nhl82.Is(game.Club)?3:game.Lower7(game.Club)?1:0);
            ShowDesk(f,f.Sync);
            f.Sync();
            return f;
        }
    }

    internal sealed partial class HistoryDesk5 : Form
    {
        internal Action<int> OpenClub;
        internal Action<Player> OpenPlayer,Legacy;
        internal Action Budget,Archive;
        readonly Career c;
        readonly Color ink,blue;
        readonly Color wash=Color.FromArgb(238,245,251);
        readonly TabControl tabs=new TabControl{Dock=DockStyle.Fill,Name="HistoryTabs"};
        readonly ComboBox season=Pick(132);
        readonly List<Action> refresh=new List<Action>();
        readonly Label status=new Label {Dock=DockStyle.Bottom,Height=33,Padding=new Padding(8,6,0,0)};
        readonly Label day=new Label {AutoSize=true,Margin=new Padding(12,9,10,0)};
        readonly Font bold,large;
        readonly int firstTeam;
        string selectedId;
        int initialYear,stamp=-1;
        Dictionary<string,Player> people;
        List<Move5> moves;
        int[] years;
        bool updating;
        int Year {get{return season.SelectedIndex<=0?0:years[season.SelectedIndex-1];}}
        int Single {get{return Year==0?c.SeasonYear:Year;}}
        IEnumerable<int> SelectedYears {get{return years.Where(y=>Year==0 || y==Year);}}
        internal HistoryDesk5(Career career,Font font,int index,int team,string id,int year,Color ink,Color blue)
        {
            c=career;this.ink=ink;this.blue=blue;
            firstTeam=team;selectedId=id;initialYear=year<0?(index==0 || index==1?c.SeasonYear:0):year;
            Name="HistoryG5";Text="HockeyOffice   ·   История и статистика";
            Font=font;BackColor=Color.White;ForeColor=ink;
            MinimumSize=new Size(850,580);ClientSize=new Size(1190,720);
            bold=new Font(font,FontStyle.Bold);large=new Font(font.FontFamily,15,FontStyle.Bold);
            Disposed+=(s,e)=>{bold.Dispose();large.Dispose();};
            var banner=Bar();
            banner.BackColor=ink;banner.Padding=new Padding(12,9,0,9);
            banner.Controls.Add(new Label{Text="История лиги",Font=large,ForeColor=Color.White,AutoSize=true,Margin=new Padding(0,1,26,0)});
            season.Name="HistoryYear";banner.Controls.Add(season);
            banner.Controls.Add(Button5("Результаты 2023–2026",()=>Archive?.Invoke()));
            day.ForeColor=Color.White;banner.Controls.Add(day);
            status.BackColor=wash;status.ForeColor=ink;
            Controls.Add(tabs);Controls.Add(status);Controls.Add(banner);
            updating=true;
            TransferPage();SeasonPage();PlayerPage();ClubPage();RecordPage();ManagerPage();
            tabs.SelectedIndex=index;
            tabs.SelectedIndexChanged+=(s,e)=>Render();
            season.SelectedIndexChanged+=(s,e)=>Render();
            updating=false;
        }
        internal void Sync()
        {
            if(IsDisposed || updating)return;
            int k=c.Day+c.Transactions41.Count+c.Games.Count+c.Seasons5.Count+c.VhlMoves41.Count+c.Badges.Earned.Count;
            if(stamp==k)return;
            stamp=k;updating=true;
            try
            {
                int y=years==null?initialYear:Year;
                if(years!=null && years[0]==y)y=c.SeasonYear;
                years=c.Years5().ToArray();
                Fill(season,new[]{"Все сезоны"}.Concat(years.Select(Career.SeasonName)));
                season.SelectedIndex=Array.IndexOf(years,y)+1;
                day.Text=History5.Date(c.Day)+"   /   "+History5.Club(c.Club)+"   /   "+(c.HistoryStart5<0?"Для ранних сезонов есть только часть данных":"События этой карьеры");
                people=History5.People(c);
                moves=History5.Moves(c).Reverse().OrderByDescending(x=>x.Day).ToList();
                Fill(clubs,new[]{"Все клубы"}.Concat(c.Offices7.Select(t=>Hockey.Clubs[t])).Concat(moves.SelectMany(x=>new[]{x.FromLeague!=null?x.From:null,x.ToLeague!=null?x.To:null})
                    .Where(x=>x!=null && x!="—" && !c.Offices7.Any(t=>Hockey.Clubs[t]==x)).Distinct().OrderBy(x=>x)),true);
                if(firstTeam>=0 && !initialized)clubs.SelectedItem=History5.Club(firstTeam);
                Fill(actors,new[]{"Все менеджеры"}.Concat(moves.Select(x=>x.Actor).Distinct().OrderBy(x=>x)),true);
                Fill(kinds,new[]{"Все операции","Покупка","Продажа","Между лигами","обмен","пакетный обмен","расторжение","продление","свободный агент","фарм","вызов","отказы","список отказов"}.Concat(moves.Select(x=>x.Kind).OrderBy(x=>x)).Distinct(),true);
                Fill(leagues,new[]{"Все лиги",History5.K,History5.V,History5.M}.Concat(c.HasNhl82?new[]{History5.N}:Array.Empty<string>()).Concat(moves.SelectMany(x=>new[]{x.FromLeague,x.ToLeague})
                    .Where(x=>x!=null)).Distinct(),true);
                initialized=true;
            }
            finally{updating=false;}
            Render();
        }
        bool initialized;
        void Render()
        {
            if(updating || !initialized || tabs.SelectedIndex<0)return;
            updating=true;
            try {refresh[tabs.SelectedIndex]();}
            finally {updating=false;}
        }
        TabPage Page(string title,Action draw)
        {
            var page=new TabPage(title){BackColor=Color.White,Padding=new Padding(10)};
            tabs.TabPages.Add(page);refresh.Add(draw);return page;
        }
        internal void Navigate(int index,int year=-1,int team=-1,string id=null)
        {
            updating=true;
            try
            {
                if(year>=0)season.SelectedIndex=Array.IndexOf(years,year)+1;
                if(index==0)
                {
                    ClearTransfers();
                    if(team>=0)clubs.SelectedItem=History5.Club(team);
                    find.Text=id??"";
                }
                if(index==2 && id!=null){selectedId=id;search.Text="";scope.SelectedIndex=0;}
                if(index==3 && team>=0)clubPick.SelectedItem=History5.Club(team);
                tabs.SelectedIndex=index;
            }
            finally {updating=false;}
            Render();
        }
        static ComboBox Pick(int width){return new ComboBox{Width=width,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=Math.Max(width,215)};}
        static void Fill(ComboBox b,IEnumerable<string> options,bool keep=false)
        {
            var old=keep?b.SelectedItem:null;
            b.BeginUpdate();b.Items.Clear();b.Items.AddRange(options.Cast<object>().ToArray());
            b.SelectedIndex=old!=null && b.Items.Contains(old)?b.Items.IndexOf(old):b.Items.Count>0?0:-1;
            b.EndUpdate();
        }
        static string Value(ComboBox b){return b.SelectedIndex<=0?null:b.Text;}
        static FlowLayoutPanel Bar(DockStyle dock=DockStyle.Top)
        {
            return new FlowLayoutPanel{Dock=dock,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Padding=new Padding(0,3,0,4)};
        }
        Label Caption(string text)
        {
            return new Label{Text=text,AutoSize=true,ForeColor=ink,Margin=new Padding(5,7,3,4),UseMnemonic=false};
        }
        Button Button5(string text,Action action,bool strong=false)
        {
            var b=new Button{Text=text,AutoSize=true,FlatStyle=FlatStyle.Flat,Padding=new Padding(7,2,7,2),Cursor=Cursors.Hand,
                ForeColor=strong?Color.White:blue,BackColor=strong?blue:wash,UseMnemonic=false};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(s,e)=>action();
            return b;
        }
        static TextBox Note(int height)
        {
            return new TextBox{ReadOnly=true,Multiline=true,BackColor=Color.White,ForeColor=Color.FromArgb(25,49,71),Dock=DockStyle.Bottom,
                ScrollBars=ScrollBars.Vertical,Height=height,BorderStyle=BorderStyle.None,TabStop=false};
        }
        Label Ribbon(int height)
        {
            return new Label{Height=height,Dock=DockStyle.Top,Font=bold,BackColor=wash,ForeColor=ink,
                TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,5,0),UseMnemonic=false};
        }
        SortableTable Grid(string name,string labels,params int[] widths)
        {
            var grid=new SortableTable{Name=name,Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,
                ShowItemToolTips=true,ForeColor=ink,BorderStyle=BorderStyle.FixedSingle};
            Headers(grid,labels,widths);
            return grid;
        }
        void Headers(SortableTable grid,string labels,params int[] widths)
        {
            grid.ClearSort();grid.Columns.Clear();
            int i=0;
            foreach(string label in labels.Split('|'))grid.Columns.Add(label,widths[i++]);
        }
        void Row(SortableTable grid,object data,params object[] values)
        {
            string[] cells=values.Select(x=>x?.ToString()??"—").ToArray();
            var row=new ListViewItem(cells) {Tag=data,ToolTipText=string.Join("  ·  ",cells)};
            if(grid.Items.Count%2!=0)row.BackColor=Color.FromArgb(245,249,252);
            grid.Items.Add(row);
        }
        static T Selected<T>(ListView grid) where T:class
        {
            return grid.SelectedItems.Count==1?grid.SelectedItems[0].Tag as T:null;
        }
        void Populate(SortableTable grid,Action draw,int select=0)
        {
            grid.BeginUpdate();
            try {grid.Items.Clear();draw();}
            finally {grid.EndUpdate();}
            if(grid.Items.Count>0 && select>=0)
            {
                var item=grid.Items[Math.Min(select,grid.Items.Count-1)];
                item.Selected=true;item.Focused=true;item.EnsureVisible();
            }
        }
        void Listen(params Control[] controls)
        {
            foreach(var x in controls)
            {
                if(x is ComboBox b)b.SelectedIndexChanged+=(s,e)=>Render();
                else if(x is DateTimePicker d)d.ValueChanged+=(s,e)=>Render();
                else if(x is NumericUpDown n)n.ValueChanged+=(s,e)=>Render();
                else x.TextChanged+=(s,e)=>Render();
            }
        }
        void Empty(FlowLayoutPanel bar)
        {
            while(bar.Controls.Count>0)bar.Controls[0].Dispose();
        }
        void OpenPerson(string id)
        {
            Player p;
            if(id!=null && people.TryGetValue(id,out p) && !p.Retired && !c.Youth41.Contains(p))OpenPlayer(p);
            else if(id!=null)Navigate(2,0,id:id);
        }
        readonly ComboBox leagues=Pick(112),clubs=Pick(190),actors=Pick(180),kinds=Pick(174);
        readonly TextBox find=new TextBox{Width=195,Name="HistorySearch"};
        readonly DateTimePicker from=Picker(),to=Picker();
        readonly NumericUpDown min=CashBox(),max=CashBox();
        static DateTimePicker Picker()
        {
            return new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",Width=139,ShowCheckBox=true,Checked=false};
        }
        static NumericUpDown CashBox(){return new NumericUpDown{Width=80,Minimum=0,Maximum=999999};}
        static int? FilterDate(DateTimePicker d){return d.Checked?(int?)(d.Value.Date-Fixture.Start).Days:null;}
        void ClearTransfers()
        {
            foreach(var b in new[]{leagues,clubs,kinds,actors})b.SelectedIndex=0;
            find.Text="";min.Value=0;max.Value=0;from.Checked=to.Checked=false;
        }
        void TransferPage()
        {
            var grid=Grid("HistoryMoves","Дата|Операция|Откуда|Куда|Участники|Млн ₽|Решение",102,143,128,128,368,70,181);
            var info=Note(88);info.BackColor=wash;
            var links=Bar(DockStyle.Bottom);
            var top=Bar();var period=Bar();
            var page=Page("Трансферы и обмены",()=>{
                Populate(grid,()=>{
                    foreach(var d in moves.Where(x=>(Year==0 || x.Year==Year) &&
                        x.IsMatch(Value(leagues),Value(clubs),find.Text,Value(kinds),Value(actors),(int)min.Value,
                            max.Value==0?int.MaxValue:(int)max.Value,FilterDate(from),FilterDate(to))))
                        Row(grid,d,History5.Date(d.Day),d.Kind,d.From,d.To,d.Side(false)+(d.Side(true)==""?"":" ⇄ "+d.Side(true)),d.Fee==0?"—":Math.Abs((long)d.Fee).ToString(),d.Actor);
                });
                status.Text=grid.Items.Count+" операций   ·   Сумма — компенсация между клубами. Верхняя граница 0 снимает ограничение. Двойной щелчок открывает карточку.";
                if(grid.Items.Count==0){Empty(links);info.Text="Совпадений нет. Измените период или фильтры. В журнал входят только завершённые операции.";}
            });
            // Setting Checked before handle creation can reset the native value
            // to Windows' current date. Initialise at first display.
            foreach(var picker in new[]{from,to})
            {
                picker.HandleCreated+=(sender,args)=>{
                    bool busy=updating;updating=true;
                    try{picker.Value=picker==from?Fixture.Start:c.Date;picker.Checked=false;picker.CustomFormat=" ";}
                    finally{updating=busy;}
                };
                picker.ValueChanged+=(sender,args)=>picker.CustomFormat=picker.Checked?"dd.MM.yyyy":" ";
            }
            top.Controls.AddRange(new Control[]{leagues,clubs,kinds,actors,Caption("Игрок / ID"),find,
                Button5("Сбросить",()=>{updating=true;ClearTransfers();updating=false;Render();})});
            period.Controls.AddRange(new Control[]{Caption("С"),from,Caption("по"),to,Caption("Компенсация, млн ₽    от"),min,Caption("до"),max});
            page.Controls.Add(grid);page.Controls.Add(info);page.Controls.Add(links);page.Controls.Add(period);page.Controls.Add(top);
            Listen(leagues,clubs,kinds,actors,find,from,to,min,max);
            grid.SelectedIndexChanged+=(s,e)=>{
                var d=Selected<Move5>(grid);
                if(d==null)return;
                info.Text=d.Detail;Empty(links);
                foreach(var a in d.Assets.Where(x=>x.Player!=null))
                {
                    var name=Caption(a.Name);
                    name.ForeColor=blue;
                    name.Cursor=Cursors.Hand;
                    name.MouseDoubleClick+=(sender,click)=>{if(click.Button==MouseButtons.Left)OpenPerson(a.Player);};
                    links.Controls.Add(name);
                }
                foreach(int t in new[]{d.Seller,d.Buyer}.Where(t=>t>=0).Distinct())
                    links.Controls.Add(Button5(History5.Club(t),()=>OpenClub(t)));
                foreach(var t in minors.Where(d.Has))
                    links.Controls.Add(Button5(t.Label,()=>OpenMinor(t)));
                links.Controls.Add(Button5("Карьера игрока",()=>Navigate(2,0,id:d.Assets[0].Player)));
            };
            grid.ItemActivate+=(s,e)=>OpenPerson(Selected<Move5>(grid)?.Assets[0].Player);
        }
    }
}
