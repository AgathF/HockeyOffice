using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class SearchDesk428:Form
    {
        internal readonly TabControl Tabs=new TabControl{Dock=DockStyle.Fill};
        internal readonly DataGridView Hits=Look73.Table(new[]{"№","Хоккеист","Клуб и лига","Рейтинг","Уверенность","Почему подходит"},
            new[]{43,145,148,88,121,236});
        readonly ComboBox request=Choice(),jobs=Choice();
        readonly TextBox details=Note(),brief=Note(),offer=Note(),pending=Note();
        readonly ProgressBar progress=new ProgressBar{Dock=DockStyle.Fill,Height=9,Style=ProgressBarStyle.Continuous};
        readonly Button confirm=Look73.Button("Подтвердить поиск",true),card=Look73.Button("Карточка игрока",true),
            scout=Look73.Button("Назначить скаута"),again=Look73.Button("Изменить условия");
        readonly ComboBox[] choices=new ComboBox[6];
        readonly CheckBox[] required=new CheckBox[8];
        readonly NumericUpDown min1=Number(1,99),min2=Number(1,99),from=Number(14,55),to=Number(14,55),pay=Number(0,10000);
        SearchPage428 page;
        internal Action<string,string,string> Submit;
        internal Action<string,bool> Navigate;
        bool updating;
        static ComboBox Choice()=>new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=540,IntegralHeight=false,DropDownHeight=320};
        static NumericUpDown Number(int min,int max)=>new NumericUpDown{Minimum=min,Maximum=max,Dock=DockStyle.Fill,TextAlign=HorizontalAlignment.Center};
        static TextBox Note()=>new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
            BackColor=Look73.Pale,ForeColor=Look73.Ink,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None};
        static Label Label(string t)=>new Label{Text=t,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,ForeColor=Look73.Ink};
        static string Date(int day)=>Fixture.Start.AddDays(day).ToString("dd.MM.yyyy");
        internal SearchDesk428(SearchPage428 state,string source=null,int number=0,float size=10)
        {
            page=state;Name="SearchDesk428";Text="Скаутский отдел · подбор игроков";
            StartPosition=FormStartPosition.CenterParent;
            AutoScaleMode=AutoScaleMode.None;
            Font=new Font("Segoe UI",size);
            BackColor=Color.White;ForeColor=Look73.Ink;
            var area=Screen.PrimaryScreen.WorkingArea;
            int h=Font.Height;
            MinimumSize=new Size(Math.Min(755,area.Width),Math.Min(490,area.Height));
            ClientSize=new Size(Math.Min(area.Width-22,Math.Max(990,50*h)),Math.Min(area.Height-64,Math.Max(640,33*h)));
            Padding=new Padding(10);
            var head=Look73.Title("Подбор игроков     /     "+Hockey.Clubs[state.Team],13,true);
            head.Dock=DockStyle.Top;head.Height=h*2+14;
            head.BackColor=Look73.Ink;head.ForeColor=Color.White;head.Padding=new Padding(14,0,0,0);
            Controls.Add(Tabs);Controls.Add(head);
            Tabs.TabPages.Add(new TabPage("Найти игроков"){BackColor=Color.White,AutoScroll=true});
            Tabs.TabPages.Add(new TabPage("Задания и отчёты"){BackColor=Color.White,AutoScroll=true});
            BuildForm(h);BuildReport(h);
            RefreshPage(state,source,number);
            if(number>0)Tabs.SelectedIndex=1;
        }

        void BuildForm(int h)
        {
            var pane=Tabs.TabPages[0];
            int line=h+17;
            var grid=new TableLayoutPanel{Dock=DockStyle.Top,Height=10*line+6,Padding=new Padding(10,6,10,0),
                ColumnCount=4,RowCount=10,MinimumSize=new Size(34*h,0)};
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,h*10));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,h*6));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,h*8));
            for(int i=0;i<10;i++)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,line));
            grid.Controls.Add(Label("Инициатор"),0,0);grid.Controls.Add(request,1,0);grid.SetColumnSpan(request,3);
            grid.Controls.Add(Look73.Title("Критерий",10,true),0,1);
            grid.Controls.Add(Look73.Title("Условия подбора",10,true),1,1);
            grid.Controls.Add(Look73.Title("Минимум",10,true),2,1);
            grid.Controls.Add(Look73.Title("Обязательно",10,true),3,1);
            for(int i=0;i<8;i++)
            {
                grid.Controls.Add(Label(Criteria428.Fields[i]+(i==7?" до":"")),0,i+2);
                var check=required[i]=new CheckBox{Dock=DockStyle.Fill,CheckAlign=ContentAlignment.MiddleCenter};
                check.CheckedChanged+=(s,e)=>Preview();
                grid.Controls.Add(check,3,i+2);
            }
            void Menu(int i,int row,string[] values)
            {
                var b=choices[i]=Choice();
                b.Items.AddRange(values);b.SelectedIndexChanged+=(s,e)=>Preview();
                grid.Controls.Add(b,1,row+2);
                if(row!=2 && row!=3)grid.SetColumnSpan(b,2);
            }
            Menu(0,0,Criteria428.Positions);
            Menu(1,1,new[]{"Любая роль"}.Concat(Criteria428.Roles.Select(r=>r.Name+(r.Goalie?" · вратарь":"")+" (от 70)")).ToArray());
            string[] skills=new[]{"Без ограничения"}.Concat(Criteria428.Skills.Select(d=>d.Name+(d.Key.StartsWith("g_")?" · вратарь":""))).ToArray();
            Menu(2,2,skills);Menu(3,3,skills);Menu(4,5,Criteria428.Leagues);Menu(5,6,Criteria428.Access);
            grid.Controls.Add(min1,2,4);grid.Controls.Add(min2,2,5);
            var age=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=Padding.Empty};
            foreach(int n in new[]{13,36,13,38})age.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,n));
            age.Controls.Add(Label("от"));age.Controls.Add(from);age.Controls.Add(Label("до"));age.Controls.Add(to);
            grid.Controls.Add(age,1,6);grid.SetColumnSpan(age,2);
            pay.DecimalPlaces=1;pay.Increment=.5m;
            var salary=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};
            salary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,35));salary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,65));
            salary.Controls.Add(pay);salary.Controls.Add(Label(ClubMoney86.Million(page.Team)+"/год    ·    0 без лимита"));
            grid.Controls.Add(salary,1,9);grid.SetColumnSpan(salary,2);
            foreach(var n in new[]{min1,min2,from,to,pay})n.ValueChanged+=(s,e)=>Preview();
            request.SelectedIndexChanged+=(s,e)=>{if(!updating)Fill(Criteria428.Parse((request.SelectedItem as Request428)?.Code)??new Criteria428());};
            var help=Label("Без галочки — пожелание. Навыки и роли оцениваем по середине диапазона, зарплату — по верхней границе.");
            help.Dock=DockStyle.Top;help.Height=h*2+7;help.Padding=new Padding(14,0,6,0);
            var quote=new Panel{Dock=DockStyle.Top,Height=h*3+25,Padding=new Padding(15,9,10,7),BackColor=Look73.Pale};
            quote.Controls.Add(offer);
            var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(7,4,0,4)};
            var reset=Look73.Button("Сбросить");
            reset.Click+=(s,e)=>{request.SelectedIndex=0;Fill(new Criteria428());};
            bar.Controls.AddRange(new Control[]{confirm,reset});
            pane.Controls.Add(bar);pane.Controls.Add(quote);pane.Controls.Add(help);pane.Controls.Add(grid);
            confirm.Click+=(s,e)=>{
                var q=Read(); var plan=q==null?null:page.Plan(q);
                var key=(request.SelectedItem as Request428)?.Id??"manual";
                if(plan==null || !DeskCommands231.Confirm(this,"Поручить поиск скаутам",q.Summary(page.Team)+"\r\n\r\n"+offer.Text))return;
                confirm.Enabled=false;
                try{Submit?.Invoke(key,q.Code,plan.Stamp);}
                finally{if(!IsDisposed)Preview();}
            };
        }
        Criteria428 Read()=>Criteria428.Parse(string.Join(".",choices[0].SelectedIndex,choices[1].SelectedIndex,
            choices[2].SelectedIndex,(int)min1.Value,choices[3].SelectedIndex,(int)min2.Value,(int)from.Value,(int)to.Value,
            choices[4].SelectedIndex,choices[5].SelectedIndex,(int)(pay.Value*10),
            required.Select((c,i)=>c.Checked?1<<i:0).Sum()));

        void Fill(Criteria428 q)
        {
            updating=true;
            int[] values={q.Pos,q.Role,q.One,q.Two,q.League,q.Status};
            for(int i=0;i<choices.Length;i++)choices[i].SelectedIndex=values[i];
            min1.Value=q.MinOne;min2.Value=q.MinTwo;from.Value=q.From;to.Value=q.To;pay.Value=q.Pay/10m;
            for(int i=0;i<8;i++)required[i].Checked=q.Required(i);
            updating=false;Preview();
        }
        void Preview()
        {
            if(updating)return;
            min1.Enabled=choices[2].SelectedIndex>0;min2.Enabled=choices[3].SelectedIndex>0;
            var q=Read();
            var plan=q==null?null:page.Plan(q);
            confirm.Enabled=false;
            if(q==null){offer.Text="Проверьте границы возраста и выберите разные навыки.";return;}
            if(page.Duplicate(q)){offer.Text="Такой поиск уже идёт. Откройте «Задания и отчёты».";return;}
            if(plan==null){offer.Text="Нет свободного места в очереди до конца договора. Наймите скаута или продлите договор.";return;}
            var s=ScoutProfile.Market[plan.Scout];
            var slot=page.Slots.First(x=>x.Scout==plan.Scout);
            offer.Text=s.Name+"   /   "+s.Specialty36+"    ·    точность "+s.Accuracy+"    ·    молодёжь "+s.Youth+
                "\r\nЗагрузка "+slot.Load+"/"+ScoutProfile.QueueLimit36+"    ·    свободны "+page.Slots.Count(x=>x.Free<=page.Day)+
                " из "+page.Slots.Length+"    ·    "+(plan.Start>page.Day?"очередь до "+Date(plan.Start):"начало сегодня")+
                "\r\nОтчёт "+Date(plan.Due)+"    ·    до "+plan.Reach+" кандидатов    ·    разово "+ClubMoney86.Cash(page.Team,plan.Cost);
            confirm.Enabled=true;
        }
        internal SearchJob428 Selected=>jobs.SelectedIndex<0?null:page.Jobs[jobs.SelectedIndex];
        internal SearchHit428 Pick=>Hits.CurrentRow?.Tag as SearchHit428;
        void BuildReport(int h)
        {
            var pane=Tabs.TabPages[1];
            var layout=Look73.Layout(new[]{h+16,13,h*4+10,0,h*6+10,h*2+16});
            layout.MinimumSize=new Size(32*h,h*20+52);
            foreach(var o in new[]{brief,details})o.BackColor=Color.White;
            var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
            actions.Controls.AddRange(new Control[]{card,scout,again});
            layout.Controls.Add(jobs,0,0);layout.Controls.Add(progress,0,1);layout.Controls.Add(brief,0,2);
            var body=new Panel{Dock=DockStyle.Fill};
            body.Controls.Add(Hits);
            pending.Name="Queue428";pending.Font=new Font(Font,FontStyle.Bold);
            var queue=new Panel{Dock=DockStyle.Fill,Padding=new Padding(14,12,10,6),BackColor=Look73.Pale};
            queue.Controls.Add(pending);
            body.Controls.Add(queue);
            layout.Controls.Add(body,0,3);layout.Controls.Add(details,0,4);layout.Controls.Add(actions,0,5);
            pane.Controls.Add(layout);
            Hits.Name="SearchHits428";
            Hits.RowTemplate.Height=h*2;
            Hits.RowTemplate.MinimumHeight=h*2+10;
            Hits.ColumnHeadersHeight=h*2;
            Hits.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            Hits.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
            Hits.Columns[0].ValueType=typeof(int);
            foreach(DataGridViewColumn col in Hits.Columns)
            {
                col.FillWeight=col.Width;
                col.MinimumWidth=(int)(col.Width*Math.Max(.8,h/21f));
                col.AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
            }
            jobs.SelectedIndexChanged+=(s,e)=>{if(!updating)Report();};
            Hits.CurrentCellChanged+=(s,e)=>Explain();
            card.Click+=(s,e)=>{if(Pick!=null)Navigate?.Invoke(Pick.Id,false);};
            scout.Click+=(s,e)=>{if(Pick!=null)Navigate?.Invoke(Pick.Id,true);};
            again.Click+=(s,e)=>{
                var j=Selected;if(j==null)return;
                request.SelectedIndex=Array.FindIndex(page.Requests,x=>x.Id==j.Source)+1;
                Fill(Criteria428.Parse(j.Code));Tabs.SelectedIndex=0;
            };
        }
        void Report()
        {
            var j=Selected;
            Hits.Rows.Clear();
            bool hasResults=j?.Hits.Count>0;
            Hits.Visible=card.Visible=scout.Visible=hasResults;
            pending.Parent.Visible=!hasResults;
            again.Visible=j!=null;
            again.Text=j?.Done==true?"Изменить условия":"Новый поиск по образцу";
            if(!hasResults)
            {
                string queue=string.Join("\r\n\r\n",page.Jobs.Where(x=>!x.Done).OrderBy(x=>x.Start)
                    .Select(x=>"№ "+x.Number+"     /     "+ScoutProfile.Market[x.Scout].Name+"     ·     "+x.Progress(page.Day)+
                        "     ·     "+Date(x.Start)+" — "+Date(x.Due)+"\r\n"+x.Topic));
                pending.Text=j==null?"Здесь будет виден ход работы отдела.":j.Done?
                    "По заданию № "+j.Number+" подходящих игроков нет.\r\n\r\nПроверьте причины ниже. Условия можно изменить перед новым поиском.":
                    "Задания отдела на "+Date(page.Day)+"\r\n\r\n"+queue;
            }
            progress.Value=j==null?0:j.Done?100:Math.Max(0,Math.Min(99,100*(page.Day-j.Start)/(j.Due-j.Start)));
            if(j==null)brief.Text="Заданий пока нет. Откройте «Найти игроков».";
            else
            {
                brief.Text=ScoutProfile.Market[j.Scout].Name+"    ·    "+Date(j.Start)+" — "+Date(j.Due)+
                    "    ·    "+ClubMoney86.Cash(j.Team,j.Cost)+"\r\n"+j.Summary;
                int rank=0;
                foreach(var x in j.Hits)
                {
                    var concise=string.Join(" · ",x.Fit.Split(new[]{" · "},StringSplitOptions.None).Take(2));
                    int i=Hits.Rows.Add(++rank,x.Name,x.Club,x.Rating,x.Confidence,concise);
                    Hits.Rows[i].Cells[5].ToolTipText=x.Fit;
                    Hits.Rows[i].Tag=x;
                }
                if(rank>0)Hits.CurrentCell=Hits.Rows[0].Cells[1];
            }
            Explain();
        }
        void Explain()
        {
            card.Enabled=scout.Enabled=Pick!=null;
            var job=Selected;
            details.Text=Pick?.Details??job?.Result??(job==null?"":"До отчёта, дней · "+(job.Due-page.Day)+
                "    /    Максимум кандидатов · "+job.Reach+"\r\nОтчёт придёт во входящие. Здесь можно будет открыть карточку и назначить наблюдение.");
            details.Select(0,0);
        }
        internal void RefreshPage(SearchPage428 state,string source=null,int number=0)
        {
            var before=request.SelectedItem as Request428;
            var previous=Selected;
            var keep=number>0?number:previous?.Number??0;
            updating=true;page=state;
            request.Items.Clear();request.Items.Add("Задание менеджера");request.Items.AddRange(page.Requests);
            request.SelectedIndex=Array.FindIndex(page.Requests,x=>x.Id==(source??before?.Id))+1;
            jobs.Items.Clear();
            foreach(var j in page.Jobs)jobs.Items.Add("№ "+j.Number+"     /     "+j.Progress(page.Day)+"     /     "+j.Topic+"     ·     отчёт "+Date(j.Due));
            jobs.SelectedIndex=page.Jobs.Length==0?-1:Math.Max(0,Array.FindIndex(page.Jobs,j=>j.Number==keep));
            updating=false;
            if(source!=null || choices[0].SelectedIndex<0)Fill(Criteria428.Parse((request.SelectedItem as Request428)?.Code)??new Criteria428());
            else Preview();
            // A finished report is immutable. A club refresh (for example
            // after assigning an observer) must not reset its grid or scroll.
            if(previous?.Done!=true || previous.Number!=Selected?.Number)Report();
            if(number>0 || source!=null)Tabs.SelectedIndex=number>0?1:0;
        }
    }

    internal partial class Office
    {
        Button searchMail428;
        void OpenSearch428(ClubMessage mail=null,bool log=false)
        {
            var job=game.Linked428(mail);
            var state=game.SearchesPage428();
            string source=job==null?game.Request428(mail)?.Id:null;
            if(mail!=null && job==null && source==null){Desk14.Note(this,"Запрос закрыт или утратил актуальность.");return;}
            var existing=Desks.OfType<SearchDesk428>().FirstOrDefault();
            if(existing!=null)
            {
                existing.RefreshPage(state,source,job?.Number??0);
                existing.Tabs.SelectedIndex=job!=null || log?1:0;FocusDesk(existing.Text);return;
            }
            var f=new SearchDesk428(state,source,job?.Number??0,canvas.Font.Size);
            if(log)f.Tabs.SelectedIndex=1;
            void Update()
            {
                if(game.Club!=state.Team){f.Close();return;}
                f.RefreshPage(game.SearchesPage428());
            }
            f.Submit=(key,code,stamp)=>{
                if(!Writable14() || game.Club!=state.Team)return;
                int before=game.Searches428.Count;
                var order=Order.Local(game,"search428",key).With(arg:code);order.Ref23=stamp;
                string result=Decide231(order);
                if(f.IsDisposed)return;
                if(game.Searches428.Count==before){Desk14.Note(f,result);Update();return;}
                f.RefreshPage(game.SearchesPage428(),number:game.Searches428.Last().Number);
            };
            f.Navigate=(id,watch)=>{
                var p=Projection.Inspectable36(game,state.Team,id);
                if(p==null || game.Club!=state.Team){Desk14.Note(f,"Игрок больше недоступен.");return;}
                if(watch)OpenScoutPickerV2(p);else OpenProfile(p,f);
            };
            ShowDesk(f,Update);
        }

        string MailStatus428(ClubMessage m)
        {
            if(searchMail428==null)return "";
            var j=game.Linked428(m);
            searchMail428.Visible=j!=null || game.Request428(m)!=null;
            searchMail428.Text=SearchJob428.ActionText(j,game.Day);
            return j==null?"":"\r\n\r\n"+j.Title+" · "+j.Progress(game.Day)+" · "+game.DateOf(j.Due);
        }
    }

    internal sealed partial class CoopDesk
    {
        Action showLetter428;
        SearchDesk428 searches428;
        void Search428(Letter mail=null,bool log=false)
        {
            var page=State?.Sport?.Department9?.Search;
            if(page==null || offline || Busy)return;
            var job=page.Linked(mail);
            if(mail!=null && page.ActionText(mail)==null){Info("Обращение уже закрыто.",true);return;}
            string source=job==null?mail?.Search428:null;
            if(searches428!=null && !searches428.IsDisposed)
            {
                searches428.RefreshPage(page,source,job?.Number??0);
                searches428.Tabs.SelectedIndex=job!=null || log?1:0;
                searches428.Activate();return;
            }
            var f=searches428=new SearchDesk428(page,source,job?.Number??0);
            if(log)f.Tabs.SelectedIndex=1;
            f.Submit=(key,code,stamp)=>{
                if(Busy || offline || State?.Club!=page.Team)return;
                var order=Order.Make(State,"search428",key).With(arg:code);order.Ref23=stamp;
                Send23(order);
            };
            f.Navigate=(key,watch)=>{
                if(Busy || offline || State?.Club!=page.Team)return;
                var p=Person23(key);
                if(p==null){Info("Игрок уже недоступен.",true);return;}
                if(watch)Scout23(p);else Inspect23(p);
            };
            f.Hits.CellMouseDoubleClick+=(s,e)=>{
                if(e.Button==MouseButtons.Left && e.RowIndex>=0 && e.ColumnIndex>=0 && f.Hits.Rows[e.RowIndex].Tag is SearchHit428 x)
                    f.Navigate(x.Id,false);
            };
            f.FormClosed+=(s,e)=>searches428=null;
            f.Show(this);
        }
    }

    internal sealed partial class Letter { public string Search428; }
}
