using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Private summary. Both offices consume the same formatted values, and
    // neither the shared league table nor market rows receive this object.
    internal sealed class SquadLine28
    {
        public string Name,Position,Unit,Role,Ready,Form,Focus,Pay,End,Listing,Peak,Tip;
        public int Age,Rating,Fatigue,Games;
        public bool Available,Foreign;

        internal static SquadLine28 From(Career game,Player p,MatchSelection squad)
        {
            if(!game.OwnNow27(p))return null;
            bool available=p.ReturnDay<=game.Day;
            string injury=available?null:game.Injuries.LastOrDefault(x=>x.PlayerId==p.Id &&
                x.ReturnDay==p.ReturnDay)?.Description??"Повреждение";
            int slot=Array.IndexOf(squad.Forwards,p);
            string unit=slot>=0?"Тройка "+(1+slot/3):
                (slot=Array.IndexOf(squad.Defenders,p))>=0?"Пара "+(1+slot/2):
                (slot=Array.IndexOf(squad.Keepers,p))>=0?"Вратарь "+(1+slot):
                available?"Резерв":"Вне заявки";
            var v=p.Profile31;
            string end=game.ContractText41(p);
            var line=new SquadLine28 {
                Name=p.Name,Position=p.Position,Age=p.DisplayAge344(game.Date),Unit=unit,Rating=p.Overall,
                Available=available,Ready=available?"Готов":"≈ "+game.Return63(p),
                Form=Career.FormNames[p.FormTier()],Fatigue=(int)Math.Round(p.Fatigue),
                Foreign=game.CountsAt64(game.Club,p),
                Role=string.IsNullOrEmpty(p.Role)?"—":p.Role,
                Peak=game.PeakBand28(p),Games=game.Sample27(p),
                Focus=v?.Keys.FirstOrDefault(d=>d.Key==v.Focus)?.Name??"По плану штаба",
                Pay=game.RosterPay14(p),End=end,
                Listing=game.Listed42(p)?(game.Ad87(p)?.Sale==true?"На продаже":"На обмене"):"—"
            };
            line.Tip=(p.Jersey>0?"№"+p.Jersey+"  ":"")+p.Name+"  ·  "+p.AgeText344(game.Date)+"  ·  "+p.MeasurementsText()+
                (line.Foreign?"  ·  Легионер":"")+
                (available?"":"\r\n"+injury+"  ·  Допуск "+line.Ready)+
                "\r\n"+game.PackageText41(p)+"\r\nДвойной щелчок открывает профиль.";
            return line;
        }
    }

    // A view change only redraws the table. Tags keep the original Player or
    // PlayerRow so that existing permissions and command handlers still apply.
    internal sealed class Squad28 : Panel
    {
        internal readonly SortableTable Grid;
        internal readonly ComboBox Position;
        internal readonly CheckBox Healthy;
        internal readonly Button[] Modes;
        internal readonly Button Card,Actions,Club,Overview,Skills;
        readonly Label name=Label28(""),count=Label28(""),help=Label28("Оценка");
        readonly Label title=Label28("Мой состав"),empty=Label28("Нет игроков по этим фильтрам");
        readonly Label quota;
        readonly int[] sorted={-1,-1,-1};
        readonly bool[] descending=new bool[3];
        internal Action SelectionChanged;
        internal Action<int> ColumnsChanged;
        internal Action<double> FitColumns;
        internal Action<Rectangle> SideLayout;
        internal int Mode {get;private set;}
        internal bool Detailed {get;private set;}
        internal bool Filling {get;private set;}
        internal bool Locked;
        bool nhl,building;
        (object tag,SquadLine28 line)[] source=Array.Empty<(object,SquadLine28)>();
        internal string CurrentId=>Grid.SelectedItems.Count==0?null:Id(Grid.SelectedItems[0].Tag);
        static string Id(object tag)=>tag is Player p?p.Id:(tag as PlayerRow)?.Id;
        static readonly string[] views={"К матчу","Развитие","Контракты"};
        static readonly int[][] widths={
            new[]{207,81,120,93,120,131,105,114},
            new[]{211,119,92,98,123,93,207},
            new[]{202,85,96,158,138,157,126}
        };

        internal static Label Label28(string text)=>new Label {Text=text,ForeColor=ClubUi.Ink,
            AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};

        internal static Button Button28(string text,Action click,bool primary=false)
        {
            var b=ClubUi.Button(text,click,primary);
            b.AutoSize=false;b.Padding=Padding.Empty;b.Margin=Padding.Empty;
            return b;
        }

        internal Squad28(SortableTable grid,ComboBox position,CheckBox healthy,Label note,
            Action open,Action actions,Action club,Action skills=null)
        {
            Dock=DockStyle.Fill;
            BackColor=Color.White;
            Grid=grid;Position=position;Healthy=healthy;quota=note;
            Grid.View=View.Details;Grid.FullRowSelect=true;Grid.MultiSelect=false;Grid.HideSelection=false;
            Grid.BorderStyle=BorderStyle.FixedSingle;Grid.ShowItemToolTips=true;
            Grid.ForeColor=ClubUi.Ink;
            Grid.AccessibleName="Состав клуба";
            Position.AccessibleName="Амплуа";
            Healthy.Text="Без травм";Healthy.AutoSize=false;
            quota.AutoEllipsis=true;quota.ForeColor=Color.FromArgb(63,89,109);
            quota.TextAlign=ContentAlignment.MiddleLeft;
            Card=Button28("Карточка",open,true);
            Actions=Button28("Действия ▾",actions);
            Club=Button28("Разделы клуба ▾",club);
            Overview=Button28("Кратко",()=>{Detailed=!Detailed;Fit();});
            Skills=Button28("Характеристики",()=>skills?.Invoke());
            Modes=views.Select((t,i)=>Button28(t,()=>Change(i))).ToArray();
            Controls.AddRange(new Control[]{title,help,Position,Healthy,Grid,Card,Actions,Club,name,count,quota,empty});
            Controls.AddRange(Modes);
            if(skills!=null)Controls.AddRange(new Control[]{Overview,Skills});
            TermHelp21.Mark(help,TermHelp21.Rating);
            empty.TextAlign=ContentAlignment.MiddleCenter;
            empty.BringToFront();
            Position.SelectedIndexChanged+=(s,e)=>{if(!Locked)Draw();};
            Healthy.CheckedChanged+=(s,e)=>{if(!Locked)Draw();};
            Grid.SelectedIndexChanged+=(s,e)=>{if(!Filling)Selection();};
            Grid.VisibleChanged+=(s,e)=>{if(Grid.Visible && !Filling){Selection();Reveal();}};
            Grid.ItemActivate+=(s,e)=>{if(CurrentId!=null)open();};
            Grid.ColumnClick+=(s,e)=>Reveal();
            SizeChanged+=(s,e)=>Fit();
            SetColumns();
        }

        void SetColumns()
        {
            Grid.ClearSort();
            Grid.Items.Clear();
            Grid.Columns.Clear();
            string[] captions=Mode==0?new[]{"Хоккеист","Возраст","Амплуа","Рейтинг","Готовность","Форма","Усталость","Заявка"}:
                Mode==1?new[]{"Хоккеист","Амплуа","Возраст","Рейтинг","Потенциал","Матчи","Тренировки"}:
                new[]{"Хоккеист","Возраст","Рейтинг",nhl?"Потолок, млн $":"Оклад, млн ₽","Контракт до","Роль","На рынке"};
            for(int i=0;i<captions.Length;i++)Grid.Columns.Add(captions[i],widths[Mode][i]);
            for(int i=0;i<Modes.Length;i++)
            {
                Modes[i].BackColor=i==Mode?ClubUi.Mint:ClubUi.Paper;
                Modes[i].ForeColor=i==Mode?Color.White:ClubUi.Ink;
                Modes[i].AccessibleDescription=i==Mode?"Выбрано":null;
            }
            if(sorted[Mode]>=0)
            {
                Grid.SortColumn(sorted[Mode]);
                if(descending[Mode])Grid.SortColumn(sorted[Mode]);
            }
            ColumnsChanged?.Invoke(Mode);
        }

        void Change(int mode)
        {
            if(mode==Mode || Filling)return;
            sorted[Mode]=Grid.Sorted14;
            descending[Mode]=Grid.Descending14;
            Mode=mode;
            Draw(true);
        }

        internal void Populate(IEnumerable<(object tag,SquadLine28 line)> people,bool pro,bool reset=false)
        {
            source=people.Where(v=>v.line!=null).OrderByDescending(v=>v.line.Rating).ThenBy(v=>v.line.Name).ToArray();
            if(reset)
            {
                Locked=true;
                Position.SelectedIndex=0;Healthy.Checked=false;Mode=0;Detailed=false;
                for(int i=0;i<sorted.Length;i++)sorted[i]=-1;
                Locked=false;
            }
            bool rebuild=reset || pro!=nhl;
            nhl=pro;
            Draw(rebuild,reset);
        }

        internal void FocusPlayer(Player p)
        {
            Locked=true;
            if(Position.SelectedIndex>0 && Position.Text!=p.Position)Position.SelectedIndex=0;
            if(source.Any(v=>Id(v.tag)==p.Id && !v.line.Available))Healthy.Checked=false;
            Locked=false;
            Draw(false,false,p.Id);
        }

        void Draw(bool columns=false,bool reset=false,string select=null)
        {
            if(Filling)return;
            string keep=reset?null:select??CurrentId;
            Filling=true;
            Grid.BeginUpdate();
            try
            {
                if(columns)SetColumns();
                else Grid.Items.Clear();
                ListViewItem chosen=null;
                foreach(var entry in source)
                {
                    var x=entry.line;
                    if(Healthy.Checked && !x.Available || Position.SelectedIndex>0 && x.Position!=Position.Text)continue;
                    string age=x.Age.ToString(),rating=x.Rating.ToString();
                    var row=new ListViewItem(Mode==0?
                        new[]{x.Name,age,x.Position,rating,x.Ready,x.Form,x.Fatigue.ToString(),x.Unit}:
                        Mode==1?new[]{x.Name,x.Position,age,rating,x.Peak,x.Games.ToString(),x.Focus}:
                        new[]{x.Name,age,rating,x.Pay,x.End,x.Role,x.Listing})
                    {Tag=entry.tag,UseItemStyleForSubItems=false,ToolTipText=x.Tip};
                    if(!x.Available)row.ForeColor=Color.Firebrick;
                    if(x.Foreign)row.SubItems[0].BackColor=Color.FromArgb(218,240,246);
                    if(Mode==0)row.SubItems[4].ForeColor=x.Available?ClubUi.Mint:Color.Firebrick;
                    if(Mode==1)row.SubItems[4].ForeColor=ClubUi.Mint;
                    Grid.Items.Add(row);
                    if(Id(entry.tag)==keep)chosen=row;
                }
                if(chosen==null && Grid.Items.Count>0)chosen=Grid.Items[0];
                if(chosen!=null)chosen.Focused=chosen.Selected=true;
            }
            finally{Grid.EndUpdate();Filling=false;}
            Selection();Fit();Reveal();
        }

        internal void Reveal()
        {
            if(Grid.Visible && Grid.IsHandleCreated && Grid.SelectedItems.Count>0)
                Grid.SelectedItems[0].EnsureVisible();
        }
        void Selection()
        {
            bool has=CurrentId!=null;
            Card.Enabled=Actions.Enabled=Skills.Enabled=Overview.Enabled=has;
            if(Grid.Items.Count==0)Detailed=false;
            name.Text=has?Grid.SelectedItems[0].Text:"Выберите игрока";
            count.Text=Grid.Items.Count+" из "+source.Length;
            empty.Visible=Grid.Items.Count==0;
            if(Grid.Items.Count==0)Fit();
            SelectionChanged?.Invoke();
        }

        internal void Fit()
        {
            if(building || Width<350 || Height<150 || Modes==null)return;
            building=true;
            try
            {
                int w=ClientSize.Width,h=ClientSize.Height;
                double u=Math.Min(Font.Height/18.0,Math.Max(.77,w/916.0));
                int U(int n)=>(int)Math.Round(u*n);
                int pad=U(14),gap=U(7),bar=Math.Max(Font.Height+12,U(36));
                int right=w-pad;
                int x=pad;
                void Place(Control c,int width,int y)
                {
                    c.SetBounds(x,y,width,bar);x+=width+gap;
                }
                bool wrap=w<U(900);
                int top=pad;
                title.Visible=!wrap;
                if(!wrap)Place(title,U(116),top);
                foreach(var b in Modes)Place(b,U(103),top);
                help.Visible=w>=U(945);
                if(help.Visible)Place(help,U(72),top);
                Club.SetBounds(right-U(148),top,U(148),bar);
                if(wrap)top+=bar+gap;
                int edge=wrap?right:Club.Left-gap;
                Healthy.SetBounds(edge-U(105),top,U(105),bar);
                int left=wrap?pad:Math.Max(x,Healthy.Left-U(170)-gap);
                Position.SetBounds(left,top+(bar-Position.PreferredHeight)/2,Healthy.Left-left-gap,Position.PreferredHeight);
                top+=bar+U(11);
                int bottom=h-pad-bar;
                int leftActions=right;
                void FromRight(Button b,int width)
                {
                    leftActions-=U(width);
                    b.SetBounds(leftActions,bottom,U(width),bar);leftActions-=gap;
                }
                FromRight(Actions,116);
                if(Skills.Parent!=null)FromRight(Skills,141);
                FromRight(Card,111);
                if(Overview.Parent!=null)FromRight(Overview,103);
                count.SetBounds(pad,bottom,U(84),bar);
                name.SetBounds(count.Right,bottom,Math.Max(0,leftActions-count.Right),bar);
                int foot=Font.Height+U(8);
                quota.SetBounds(pad,bottom-gap-foot,right-pad,foot);
                int gridBottom=quota.Top-gap;
                int side=Detailed?Math.Min(w/2,Math.Max(314,U(362))):0;
                Overview.Text=Detailed?"Свернуть":"Кратко";
                Grid.SetBounds(pad,top,Math.Max(110,right-pad-side-(Detailed?gap:0)),Math.Max(65,gridBottom-top));
                SideLayout?.Invoke(new Rectangle(right-side,top,side,Grid.Height));
                empty.SetBounds(Grid.Left+4,Grid.Top+Font.Height+14,Grid.Width-8,Font.Height+8);
                // Keep the scale stable when filtering adds or removes the native scrollbar.
                double factor=Math.Max(.90,(Grid.Width-SystemInformation.VerticalScrollBarWidth-6)/(double)widths[Mode].Sum());
                if(FitColumns!=null)FitColumns(factor);
                else for(int i=0;i<Grid.Columns.Count;i++)
                    Grid.Columns[i].Width=(int)(widths[Mode][i]*factor);
            }
            finally{building=false;}
        }
    }
}
