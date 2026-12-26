using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class Browse63
    {
        internal Career Game;
        internal int Page, Pick=-1;
    }

    internal sealed class WorksDesk63 : UserControl
    {
        readonly Career c;
        readonly int t;
        readonly ClubAccount a;
        readonly Browse63 state;
        readonly Action<Func<string>> save;
        readonly Snapshot62 outlook;
        readonly Panel rail=new Panel(),sheet=new Panel();
        readonly Color ink=Color.FromArgb(25,49,71), muted=Color.FromArgb(69,96,116),
            teal=Color.FromArgb(9,105,109),wash=Color.FromArgb(232,242,245),
            line=Color.FromArgb(223,233,238),danger=Color.FromArgb(161,60,29);
        Font bold,title;
        int y,w,last,focus;
        double scale;
        int Px(int units) => (int)Math.Round(units*scale);
        string M(long n) => ClubMoney86.M(t,n);
        string Money(long n) => ClubMoney86.Amount(t,n);
        static string N(int n) => n.ToString("N0");
        static string Years(Estimate63 q) => double.IsInfinity(q.Payback)?"—":q.Payback.ToString("N1")+" г.";
        internal WorksDesk63(Career game,Browse63 view,Action<Func<string>> writer)
        {
            c=game; t=c.Club; a=c.Accounts[t]; state=view; save=writer;
            if(state.Game!=game) {state.Game=game; state.Page=0; state.Pick=-1;}
            outlook=c.SnapshotFor62(t,c.Standings());
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.White; Dock=DockStyle.Fill;
            rail.BackColor=Color.FromArgb(242,246,248); rail.AutoScroll=true;
            sheet.AutoScroll=true;
            Controls.Add(sheet); Controls.Add(rail);
            Resize+=delegate { LayoutDesk(); };
            FontChanged+=delegate { last=0; LayoutDesk(); };
            LayoutDesk();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing) {bold?.Dispose();title?.Dispose();}
            base.Dispose(disposing);
        }
        static void ClearPanel(Panel p)
        {
            p.AutoScrollPosition=Point.Empty;
            while(p.Controls.Count>0) p.Controls[p.Controls.Count-1].Dispose();
        }
        void LayoutDesk()
        {
            if(ClientSize.Width<300 || last==ClientSize.Width && rail.Height==Height) return;
            last=ClientSize.Width;
            scale=Font.Height/19.0;
            int side=Math.Min(Width/3,Px(212));
            rail.SetBounds(0,0,side,Height);
            sheet.SetBounds(side,0,Width-side,Height);
            w=Math.Max(Px(650),sheet.Width-Px(48)-SystemInformation.VerticalScrollBarWidth);
            Render();
        }
        Label LabelAt(Panel parent,string text,int x,int top,int width,int h,Font font,Color color,Color bg)
        {
            var l=new Label {Text=NhlMoney82.Caption(t,text),UseMnemonic=false,Font=font,ForeColor=color,BackColor=bg,AutoEllipsis=true,
                TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(x,top,width,h)};
            parent.Controls.Add(l);
            return l;
        }
        Button ButtonAt(Panel parent,string text,int x,int top,int width,int h,Action action,bool selected=false)
        {
            var b=new Button {Text=NhlMoney82.Caption(t,text),UseMnemonic=false,Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,
                Bounds=new Rectangle(x,top,width,h),Font=selected?bold:Font,BackColor=selected?teal:parent.BackColor,
                TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(Px(8),0,0,0),ForeColor=selected?Color.White:ink};
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor=selected?Color.FromArgb(8,83,89):line;
            b.Click+=delegate { action(); };
            parent.Controls.Add(b);
            return b;
        }
        void TextRow(string text,Color color,bool strong=false)
        {
            var font=strong?bold:Font;
            int h=TextRenderer.MeasureText(text,font,new Size(w-Px(6),0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+Px(7);
            LabelAt(sheet,text,Px(20),y,w,h,font,color,Color.White);
            y+=h;
        }
        void Heading(string text)
        {
            y+=Px(8);
            TextRow(text,ink,true);
        }
        void ActionRow(string label,string confirmation,Func<string> run,bool enabled=true,int after=-1,Func<bool> valid=null)
        {
            int width=TextRenderer.MeasureText(label,bold).Width+Px(40);
            var btn=ButtonAt(sheet,label,Px(20),y+Px(6),width,Px(36),delegate {
                Desk14.Ask(this,"Инфраструктура",NhlMoney82.Caption(t,confirmation),()=>{
                    if(after>=0)state.Page=after;
                    save(run);
                },valid);
            },true);
            btn.Enabled=enabled;
            y+=Px(48);
        }
        internal void SelectPage(int page,int selected=-1)
        {
            state.Page=page; state.Pick=selected; Render();
        }
        void Render()
        {
            if(w<=0) return;
            rail.SuspendLayout(); sheet.SuspendLayout();
            try
            {
                ClearPanel(rail); ClearPanel(sheet);
                bold?.Dispose(); title?.Dispose();
                bold=new Font(Font,FontStyle.Bold); title=new Font(Font.FontFamily,Font.Size*1.38f,FontStyle.Bold);
                int rw=rail.Width-SystemInformation.VerticalScrollBarWidth;
                LabelAt(rail,"ИНФРАСТРУКТУРА",Px(12),Px(8),rw,Px(35),bold,muted,rail.BackColor);
                for(int i=0;i<Plan63.Pages.Length;i++)
                {
                    int page=i;
                    string label=Plan63.Pages[i]+(i==5 && a.Work>=0?"  •":"");
                    ButtonAt(rail,label,0,Px(49+44*i),rw,Px(42),()=>SelectPage(page),page==state.Page);
                }
                LabelAt(rail,"В бюджете",Px(12),Px(375),rw,Px(24),Font,muted,rail.BackColor);
                LabelAt(rail,Money(c.Money(t)),Px(12),Px(399),rw,Px(30),bold,ink,rail.BackColor);
                LabelAt(rail,"Содержание / мес.",Px(12),Px(446),rw,Px(24),Font,muted,rail.BackColor);
                LabelAt(rail,Money(c.MonthlyUpkeep(t)),Px(12),Px(470),rw,Px(28),bold,ink,rail.BackColor);
                int pageId=state.Page;
                LabelAt(sheet,Plan63.Pages[pageId],Px(20),Px(7),w,Px(38),title,ink,Color.White);
                y=Px(47);
                if(pageId==5) Progress();
                else if(pageId==6) Financing();
                else Catalog(pageId);
                sheet.AutoScrollMinSize=new Size(w+Px(38),y+Px(20));
            }
            finally {rail.ResumeLayout(true);sheet.ResumeLayout(true);}
        }
        void Context63(int page)
        {
            var s=c.Infrastructure63(t);
            if(page<=1)
            {
                TextRow(s.Arena+"   ·   "+s.City+"   /   "+N(s.Capacity)+" из "+N(s.Seats)+" мест    ·    состояние "+s.Condition.ToString("N0")+"/100",teal,true);
                TextRow(s.Rights+"   ·   аренда "+Money(s.MatchRent)+" за матч   ·   доля оператора "+s.OperatorShare+"%"+
                    (s.LockedUntil>c.Day?"   ·   до "+c.DateOf(s.LockedUntil):""),muted);
                TextRow("Свободно участков "+(a.Plots-a.UsedPlots)+" из "+a.Plots+"   ·   ожидаемый спрос "+N((int)c.Crowd63(t))+
                    " зр.   ·   парковка "+N(a.Parking)+" мест",muted);
            }
            if(page==2)
            {
                TextRow("Освоено улучшений базы   "+s.Training.ToString("P0")+"   ·   выход на полную отдачу за 90 дней",teal,true);
                TextRow("Рост зависит от практики, индивидуальной нагрузки, тренеров и возможностей хоккеиста.",muted);
            }
            if(page==3)
            {
                TextRow("Медицинская служба   "+new[]{"штатная","расширенная","клиника"}[a.Medics]+"   ·   травмировано "+
                    c.Players.Concat(c.Reserve82).Count(p=>p.Team==t && p.ReturnDay>c.Day)+"   ·   набор формы "+c.Players.Concat(c.Reserve82).Count(p=>p.Team==t && p.RehabDays>0),teal,true);
                TextRow("Врачи дают диапазон дат. Допуск к матчу и возвращение к оптимальной форме происходят отдельно.",muted);
            }
            if(page==4)
            {
                TextRow(c.AcademyLabel86(t)+"   ·   наставники "+c.JuniorStaff63(t).ToString("N0")+
                    "/100   ·   конкуренты в регионе "+c.Rivals63(t),teal,true);
                TextRow("Эффект прошлых наборов "+a.Site63.Pipeline.ToString("P0")+ " от максимума   ·   финансирование "+Money(c.SchoolSpent41[t]*1000000L)+
                    "   ·   дополнительный лёд "+c.Stage63(t,Plan63.Ice)+"/2",muted);
            }
        }
        string Level(int k)
        {
            if(k==0) return c.Building(t).Condition.ToString("N0")+"/100";
            return c.Stage63(t,k)+"/"+Plan63.All[k].Limit;
        }
        void Catalog(int page)
        {
            Context63(page);
            var keys=Enumerable.Range(0,Plan63.All.Length).Where(k=>Plan63.All[k].Page==page).ToArray();
            if(!keys.Contains(state.Pick)) state.Pick=keys[0];
            var estimates=keys.Select(k=>c.EstimateWork63(t,k)).ToArray();
            y+=Px(9);
            int h=Px(32),count=Math.Min(6,keys.Length);
            int columns=w-SystemInformation.VerticalScrollBarWidth;
            var grid=new DataGridView {Bounds=new Rectangle(Px(20),y,w,h*(count+1)+2),ReadOnly=true,
                AllowUserToAddRows=false,AllowUserToResizeRows=false,AllowUserToDeleteRows=false,
                AllowUserToResizeColumns=false,MultiSelect=false,RowHeadersVisible=false,BackgroundColor=Color.White,
                BorderStyle=BorderStyle.None,GridColor=line,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,EnableHeadersVisualStyles=false,
                ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,ColumnHeadersHeight=h,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,ScrollBars=ScrollBars.Vertical};
            grid.RowTemplate.Height=h;
            grid.DefaultCellStyle=new DataGridViewCellStyle {Font=Font,BackColor=Color.White,ForeColor=ink,
                SelectionBackColor=Color.FromArgb(204,233,232),SelectionForeColor=Color.FromArgb(3,78,82),
                Padding=new Padding(Px(5),0,0,0)};
            grid.ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle {Font=bold,BackColor=wash,
                ForeColor=muted,SelectionBackColor=wash,SelectionForeColor=muted,Padding=new Padding(Px(4),0,0,0)};
            var labels=page==0?new[]{"Проект","Уровень",ClubMoney86.Million(t),"Дни","Мест","Окупаемость"}:
                new[]{"Проект","Уровень",ClubMoney86.Million(t),"Дни","Ввод",ClubMoney86.Unit(t)+"/мес."};
            int[] widths={columns-Px(408),Px(80),Px(91),Px(54),Px(74),Px(109)};
            for(int i=0;i<labels.Length;i++)
                grid.Columns.Add(new DataGridViewTextBoxColumn {HeaderText=labels[i],Width=widths[i],
                    SortMode=DataGridViewColumnSortMode.NotSortable});
            foreach(var q in estimates)
            {
                int k=q.Kind;
                int id=grid.Rows.Add(Career.Projects[k],Level(k),M(q.Cost),q.Days,page==0?N(q.Seats):c.Date.AddDays(q.Days).ToString("dd.MM"),page==0?Years(q):ClubMoney86.Value(t,q.Monthly));
                string issue=c.ProjectLimit(t,k);
                if(issue=="Предел улучшений" || issue=="Ремонт не нужен" || issue=="Собственная арена уже построена" ||
                    issue=="Действуют особые права" || issue=="Только мобильная торговля" || issue=="Нужен договор с оператором")
                {
                    grid.Rows[id].Cells[5].Value="—";
                    if(issue=="Предел улучшений" || issue=="Ремонт не нужен")
                        for(int col=2;col<5;col++) grid.Rows[id].Cells[col].Value="—";
                }
                if(issue!="")
                {
                    grid.Rows[id].DefaultCellStyle.ForeColor=muted;
                    foreach(DataGridViewCell cell in grid.Rows[id].Cells) cell.ToolTipText=issue;
                }
            }
            sheet.Controls.Add(grid);
            focus=Array.IndexOf(keys,state.Pick);
            grid.CurrentCell=grid.Rows[focus].Cells[0];
            if(focus>=count) grid.FirstDisplayedScrollingRowIndex=focus-count+1;
            y+=grid.Height;
            int detailY=y, fixedControls=sheet.Controls.Count;
            Action draw=delegate {
                y=detailY;
                sheet.SuspendLayout();
                try
                {
                    while(sheet.Controls.Count>fixedControls) sheet.Controls[sheet.Controls.Count-1].Dispose();
                    Detail(estimates[focus]);
                    sheet.AutoScrollMinSize=new Size(w+Px(38),y+Px(20));
                }
                finally {sheet.ResumeLayout(true);}
            };
            grid.CurrentCellChanged+=delegate {
                if(grid.CurrentCell==null || grid.IsDisposed || grid.Disposing || sheet.Disposing || IsDisposed) return;
                int ix=grid.CurrentCell.RowIndex;
                if(ix==focus || ix<0) return;
                focus=ix;state.Pick=keys[ix];
                sheet.AutoScrollPosition=Point.Empty;
                draw();
            };
            draw();
        }
        void Detail(Estimate63 q)
        {
            int k=q.Kind;
            var project=Plan63.All[k];
            string issue=c.ProjectLimit(t,k);
            bool full=issue=="Предел улучшений" || issue=="Ремонт не нужен";
            Heading(Career.Projects[k]+"    ·    "+(issue==""?"Можно начать":issue));
            TextRow(c.ProjectEffect86(t,k),ink);
            if(k>=Plan63.Base && k<Plan63.Operator && c.Level63(t,k)>0)
                TextRow("Освоение уровня "+Math.Min(100,(c.Day-a.Site63.Opened[k])*100/90)+"%   ·   "+(project.Page==4?
                    "Результат учитывается при следующем выпуске.":"Отдача повышается постепенно."),teal);
            if(!full && issue!="Собственная арена уже построена" && issue!="Действуют особые права" &&
                issue!="Только мобильная торговля" && issue!="Нужен договор с оператором")
            {
                TextRow("При заказе "+Money(q.Now)+"   ·   содержание "+(q.Monthly>=0?"+":"")+ClubMoney86.Cash(t,q.Monthly)+"/мес."+
                    (q.Closed==0?"":"   ·   закроется "+N(q.Closed)+" мест"),teal,true);
                TextRow("За год   /   прирост выручки "+Money(q.Revenue)+"   ·   чистый эффект "+Money(q.Contribution)+
                    "   ·   окупаемость "+(double.IsInfinity(q.Payback)?"не ожидается":Years(q)),ink);
                if(q.Closed>0) TextRow("При закрытии секторов под риском "+Money(q.Lost)+" маржи за время работ.",muted);
                if(k>=Plan63.Operator)
                {
                    TextRow("После ввода   /   "+N(q.Seats)+" мест   ·   "+(k==Plan63.Build?"без аренды, 4 следующих взноса по "+Money(q.Now)+" через каждые 150 дней":
                        "аренда "+Money(c.FutureRent63(t,k))+" за матч")+". Финансирование из бюджета или кредита клуба.",muted);
                    if(k>=Plan63.Lease && t==0 && c.Shared63(t)) TextRow("После переезда клуб перестанет получать плату от «Драконов».",danger);
                    if(k>=Plan63.Lease) TextRow("На старой площадке останутся участки, парковка, трибуны, ложи, реклама и инженерные системы.",danger);
                }
                long stress=c.Stress63(t,q,outlook);
                TextRow("Финдиректор   /   минимум за 3 года без новых доходов "+Money(stress)+". "+c.Advice63(t,q,outlook),stress<0?danger:muted);
                if(issue=="") ActionRow("Начать проект   ·   "+Money(q.Now),
                    project.Name+"   /   "+Money(q.Cost)+"\r\nВвод "+c.DateOf(c.Day+q.Days)+". Списать "+Money(q.Now)+" сейчас?"+
                    (q.Cost>q.Now?"\r\nОстаток по договору "+Money(q.Cost-q.Now)+" обязателен.":"")+
                    (k>=Plan63.Lease?"\r\nОбъекты старого участка будут утрачены.":"")+
                    (stress<0?"\r\nЕсть риск нехватки средств.":""),()=>Decision231.ClubLocal(c,"works/"+ClubBoard23.WorkKey231(k,q.Cost,q.Days)),true,5,()=>{
                        var fresh=c.EstimateWork63(t,k);
                        return fresh.Cost==q.Cost && fresh.Now==q.Now && fresh.Days==q.Days && c.Money(t)>=fresh.Now;
                    });
            }
            if(state.Page<=1) TextRow("Домашних матчей для расчёта при текущем спросе — "+c.HomeCount7(t)+". Срок учитывает стройку и потери мест, без процентов.",muted);
            if(state.Page==0 && c.Rights63(t)<=1)
                ActionRow("Организовать концерт","Провести концерт? Износ арены 0,95.",()=>Decision231.ClubLocal(c,"venue/concert"),c.EventAllowed(t),valid:()=>c.EventAllowed(t));
            if(state.Page==3)
            {
                Heading("Возвращение в состав");
                foreach(var p in c.Players.Concat(c.Reserve82).Where(x=>x.Team==t && (x.RehabDays>0 || x.ReturnDay>c.Day)))
                    TextRow(p.Name+"   ·   "+(p.ReturnDay>c.Day?"прогноз допуска "+c.Return63(p):"набор формы ещё "+p.RehabDays+" дн. Дополнительный риск при высокой нагрузке."),ink);
                TextRow("Финансирование врачей меняется в разделе «Болельщики и штаб».",muted);
            }
            if(state.Page==4)
            {
                Heading("Подготовка до 31 июля   ·   "+(Nhl82.Is(t)?"резерв НХЛ":c.Lower7(t)?"свои молодые игроки ВХЛ":"МХЛ и резерв до 23 лет"));
                foreach(int value in Career.SchoolLevels41.Where(x=>x>c.SchoolSpent41[t]))
                {
                    int diff=value-c.SchoolSpent41[t];
                    ActionRow("До "+Money(value*1000000L)+"   ·   доплата "+Money(diff*1000000L),"Направить "+Money(diff*1000000L)+" на подготовку?",()=>Decision231.ClubLocal(c,"health/school-"+value),c.Money(t)>=diff*1000000L,valid:()=>value-c.SchoolSpent41[t]==diff && c.Money(t)>=diff*1000000L);
                }
            }
        }
        void Progress()
        {
            if(a.Work>=0)
            {
                var f=a.Site63;
                int days=Math.Max(0,a.Completion-c.Day);
                int span=f.Price==0 ? c.ProjectDays(t,a.Work):Math.Max(1,a.Completion-f.Start);
                int progress=Math.Max(0,100-100*days/span);
                TextRow(Career.Projects[a.Work]+"    /    "+progress+"%    ·    осталось "+days+" дн.",teal,true);
                sheet.Controls.Add(new Panel {BackColor=wash,Bounds=new Rectangle(Px(20),y+Px(6),w,Px(10)),
                    Controls={new Panel {BackColor=teal,Width=w*progress/100,Dock=DockStyle.Left}}});
                y+=Px(26);
                TextRow("Ввод "+c.DateOf(a.Completion)+"   ·   "+(f.Price>0?"оплачено "+Money(f.Paid)+" из "+Money(f.Price):"оплачено до обновления")+
                    "   ·   временно закрыто "+f.Closed+" мест",ink);
                TextRow(c.ProjectEffect86(t,a.Work),muted);
                foreach(var bill in c.Payments63(t)) TextRow(c.DateOf(bill.Key)+"    /    обязательный взнос "+Money(bill.Value),ink);
            }
            else TextRow("Сейчас нет активной стройки. Выберите проект в одном из разделов слева.",muted);
            if(c.VenueOwner(t)!=t && c.Building(t).Site63.Closed>0)
                TextRow("На общей арене идут работы до "+c.DateOf(c.Building(t).Completion)+".",danger);
            Heading("Последние вложения клуба");
            var list=a.Journal.Where(e=>e.Investment>0).Reverse().Take(10).ToArray();
            if(list.Length==0) TextRow("Платежей пока нет.",muted);
            foreach(var e in list) TextRow(c.DateOf(e.Day)+"    /    "+e.Description+"    ·    "+Money(e.Investment),ink);
        }
        void Financing()
        {
            var forecast=c.Forecast41(t);
            TextRow("Деньги клуба   "+Money(c.Money(t))+"    ·    резерв "+Money(c.Reserve(t)*1000000L)+"    ·    долг "+Money(a.Debt),teal,true);
            TextRow("Содержание "+Money(c.MonthlyUpkeep(t))+" в месяц   ·   по стройке осталось "+Money(c.Outstanding63(t)),ink);
            TextRow("Минимальный остаток бюджета "+c.DateOf((forecast.LowDate-Fixture.Start).Days)+"   /   "+Money(forecast.Low-forecast.Bids)+
                " с учётом заявок"+(forecast.FirstShort.HasValue?"   ·   первый дефицит "+forecast.FirstShort.Value.ToString("dd.MM.yyyy"):""),forecast.Low<forecast.Bids?danger:teal,true);
            Heading("Финдиректор   /   прогноз остатка без плей-офф");
            foreach(var season in outlook.Horizon)
                TextRow(c.SeasonPlan86(t,season),season.FreeCash<0?danger:ink);
            TextRow((c.Active65?"Проценты начисляются только по кредиту.":"При дефиците начисляется 1,8% в месяц.")+" Каждые 14 дней в минусе падает мораль команды. Вложения не входят в потолок игроков.",muted);
            Heading("График платежей");
            foreach(var due in c.Payments63(t)) TextRow(c.DateOf(due.Key)+"   ·   строительство   "+Money(due.Value),ink);
            TextRow("Кредит "+Money(120000000)+" на 24 месяца. В конце месяца "+Money(5000000)+" основного долга и 1% остатка. Всего процентов "+Money(15000000)+".",muted);
            if(a.Debt==0)
                ActionRow("Оформить кредит "+Money(120000000),"Взять кредит на 24 месяца? Всего к возврату "+Money(135000000)+".",()=>Decision231.ClubLocal(c,"budget/loan"),valid:()=>c.Borrow232(c.Local232(),false).Ok);
            long debt=a.Debt;
            DateTime d=new DateTime(c.Date.Year,c.Date.Month,1).AddMonths(1).AddDays(-1);
            if(a.LastMonth==c.Day && c.Date==d) d=d.AddDays(1).AddMonths(1).AddDays(-1);
            for(;debt>0;d=d.AddDays(1).AddMonths(1).AddDays(-1))
            {
                long part=Math.Min(c.Principal7(t),debt);
                TextRow(d.ToString("dd.MM.yyyy")+"    /    долг "+M(part)+"    +    проценты "+M(debt/100)+"    =    "+Money(part+debt/100),ink);
                debt-=part;
            }
        }
    }
}
