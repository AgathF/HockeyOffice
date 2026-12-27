using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        static readonly string[] Pools73={"Все лиги","КХЛ","ВХЛ","Свободные агенты","Независимые клубы","Фарм-клубы","Клубы-партнёры","НХЛ"};
        readonly ComboBox pool73=Choice(Pools73);
        static void SearchDelay21(TextBox box,Action apply,Func<bool> busy)
        {
            var timer=new Timer { Interval=120 };
            box.Disposed+=(s,e)=>timer.Dispose();
            timer.Tick+=(s,e)=>{timer.Stop();if(!busy())apply();};
            box.TextChanged+=(s,e)=>{
                timer.Stop();
                if(busy())return;
                if(box.Focused && box.Visible && box.TextLength!=0)timer.Start();
                else apply();
            };
        }
        Button worldMarket85;
        internal void OpenInternational85(string focusId=null)
        {
            var initial=Projection.International85(game,game.Club);
            if(initial==null){Desk14.Note(this,"Для международного рынка нужна карьера с НХЛ.");return;}
            var window=new InternationalWindow85(game.Club,initial,(kind,id)=>Order.Local(game,kind,id),
                Submit14,()=>Projection.International85(game,game.Club),focusId);
            ShowDesk(window,()=>window.Present(Projection.International85(game,game.Club)));
        }
        readonly ComboBox filterClub73=Choice(new[]{"Все клубы"}.Concat(Hockey.Clubs).ToArray());
        internal bool Show73(Player p,int pool,int club)
        {
            if(p.Retired || p.Team==game.Club || club>=0 && p.Team!=club)return false;
            if(pool==0)return true;
            if(p.Team<0)return pool==3;
            if(Nhl82.Is(p.Team))return pool==7;
            var a=game.LinkFor73(p.Team);
            return pool==1?!game.Lower7(p.Team):pool==2?game.Lower7(p.Team):pool==4?game.Lower7(p.Team) && a==null:
                pool==5?a?.Dependent==true:pool==6?a!=null && !a.Dependent:false;
        }

        internal Form MarketWindow73(int initial=0,int focus=-1)
        {
            var f=new Form{Text="Рынок лиг",Font=new Font("Segoe UI",10),BackColor=Color.White,
                ClientSize=new Size(1110,685),MinimumSize=new Size(835,565),StartPosition=FormStartPosition.CenterParent};
            var layout=Look73.Layout(new[]{58,50,42,0,119,55});
            var ranges=new MarketFilters422{Dock=DockStyle.Fill};
            ranges.Reset(Nhl82.Is(game.Club));
            var title=Look73.Title("",15,true);
            var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(0,5,0,0)};
            const int rightsScope=8, juniorScope=9, reserveScope=10;
            var scope=Choice(Pools73.Concat(new[]{"Доступные права","МХЛ","Резерв НХЛ"}).ToArray());
            var clubs=Choice(new[]{"Все клубы"}.Concat(Hockey.Clubs).ToArray());
            var pos=Choice(new[]{"Все амплуа"}.Concat(Career.FarmRoles).ToArray());
            var search=new TextBox{Width=175};var guest=new CheckBox{Text="Командированные",AutoSize=true,Margin=new Padding(8,5,2,2)};
            var clear=Look73.Button("Сброс");
            scope.Width=203;clubs.Width=172;pos.Width=148;scope.SelectedIndex=initial;clubs.SelectedIndex=focus+1;pos.SelectedIndex=0;
            toolbar.Controls.AddRange(new Control[]{scope,clubs,pos,Look73.Title("Имя",10),search,guest,clear});
            toolbar.Controls[3].Width=55;toolbar.Controls[3].Height=28;
            var grid=Look73.Table(new[]{"Хоккеист","Лига","Клуб","Амплуа","Лет","Рейтинг",SortableTable.Pay14,"Владелец","Переход"},
                new[]{200,70,148,127,61,80,220,136,113});
            grid.SortCompare+=(s,e)=>{
                if(e.Column.Index!=6)return;
                e.SortResult=SortableTable.ComparePay14(e.CellValue1 as string,e.CellValue2 as string);
                e.Handled=true;
            };
            var details=Look73.Title("",10);details.BackColor=Look73.Pale;details.Padding=new Padding(12,2,3,2);
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true};
            var offer=Look73.Button("Начать переговоры",true);var open=Look73.Button("Профиль");
            var rosterButton=Look73.Button("Состав клуба");var scout=Look73.Button("Назначить скаута");var compare=Look73.Button("Характеристики и сравнение");
            var youth=Look73.Button("Рынок молодёжи");
            buttons.Controls.AddRange(new Control[]{offer,youth,open,rosterButton,scout,compare});
            youth.Click+=(o,x)=>{var p=selected(); OpenYouthMarket9(p!=null && game.YouthMarket9().Contains(p)?p.Id:null);};
            layout.Controls.Add(title,0,0);layout.Controls.Add(toolbar,0,1);layout.Controls.Add(ranges,0,2);
            layout.Controls.Add(grid,0,3);layout.Controls.Add(details,0,4);layout.Controls.Add(buttons,0,5);f.Controls.Add(layout);
            Player selected()=>grid.CurrentRow?.Tag as Player;
            bool junior(Player p)=>p.JuniorClub41>0 && p.AffiliateId==1000+p.JuniorClub41;
            int at(Player p)=>p.AffiliateId>0 && !junior(p)?Registry7.VSlot(p.AffiliateId):p.Team;
            bool filling=false;
            void detail()
            {
                if(filling)return;
                var p=selected();bool rights=game.Rights73(p);
                open.Enabled=compare.Enabled=p!=null;
                scout.Enabled=p!=null && (Projection.Actions82(game,p)&PlayerOptions231.Scout)!=0;
                rosterButton.Enabled=p!=null && (junior(p)||at(p)>=0);
                string issue=OfferIssue36(p);
                offer.Enabled=issue==null;
                offer.Text=p==null?"Начать переговоры":DealCaption36(p);
                if(p!=null && YouthRoute9(p)){details.Text=p.Name+"    /    "+game.YouthTerms9(p)+"\r\n"+game.YouthTip9(p);return;}
                details.Text=!ranges.Valid?MarketFilters422.Invalid:p==null?"Игроков с такими условиями нет.":p.Name+"    /    "+(junior(p)?game.ClubNameV2(p):game.Card73(p))+
                    (p.Team>=0 && !rights && !p.InSystem?"    ·    "+game.ContractText41(p):"")+
                    "\r\nДля вашего клуба · "+game.MarketCountry64(p,game.Club)+"\r\nНХЛ — нагрузка под потолком, другие лиги — оклад. "+(issue??game.Block87(p,game.Club)??(game.OnInternationalMarket85(p,game.Club)?"На международном рынке проверьте договор и права. Покупка прав не меняет клуб.":rights?"Переход прав не означает подписания контракта.":game.Cross73(p.Team,game.Club)?"Между лигами нужны согласие игрока и новый контракт. Срок переходов — 25 января.":"Двойной щелчок открывает профиль. Правая кнопка открывает меню игрока."));
            }
            void load()
            {
                if(f.IsDisposed || filling)return;
                filling=true;
                var old=selected();
                grid.SuspendLayout();
                try
                {
                    grid.Rows.Clear();int index=0;
                    int filter=scope.SelectedIndex;
                    var source=filter==rightsScope?game.Farm.Where(game.Rights73):
                        filter==juniorScope?game.Youth41.AsEnumerable():
                        filter==reserveScope?game.Reserve82.AsEnumerable():game.Players.AsEnumerable();
                    if(filter==0)source=source.Concat(game.Youth41).Concat(game.Reserve82);
                    if(guest.Checked && filter<rightsScope)source=source.Concat(game.Farm.Where(p=>p.AffiliateId>0 && !p.JuniorRights));
                    var batch=new System.Collections.Generic.List<DataGridViewRow>();
                    bool match(Player p)
                    {
                        int t=at(p);
                        if(clubs.SelectedIndex>0 && clubs.SelectedIndex!=t+1 || pos.SelectedIndex>0 && pos.Text!=p.Position)return false;
                        if(filter>=rightsScope)return true;
                        if(p.AffiliateId<=0)return Show73(p,filter,-1);
                        return filter==0 || filter==2 || filter==5 && game.LinkFor73(t)?.Dependent==true ||
                            filter==6 && game.LinkFor73(t)?.Dependent==false;
                    }
                    foreach(var p in MarketSearch.Filter(source.Where(x=>!x.Retired && !x.Relief && x.Team!=game.Club),search.Text)
                        .Where(match).OrderByDescending(x=>game.Mid36(x)).ThenBy(x=>x.Name))
                    {
                        int t=at(p);
                        bool rights=game.Rights73(p);
                        bool school=junior(p),reserve=Nhl82.Is(p.Team)&&game.Reserve82.Contains(p);
                        int age=p.DisplayAge344(game.Date);
                        string rating=game.PublicRating82(p),pay=school||rights?"—":game.MarketPay14(p);
                        if(!ranges.Matches(age,rating,pay))continue;
                        var row=new DataGridViewRow { Tag=p };
                        row.CreateCells(grid,p.Name,school?"МХЛ":t<0?"—":game.LeagueName7(t),school?History5.School(p.JuniorClub41):t<0?"Свободен":Hockey.Clubs[t],p.Position,
                            age,rating,pay,p.Owner9<0?"—":Hockey.Clubs[p.Owner9],
                            school?"Академия":reserve?"Резерв":rights?"Права":p.AffiliateId>0?"Командир.":!game.Domestic82(game.Club,p)?"Международный":p.Team<0?"Контракт":game.Block73(p,p.Team)==null?"Переговоры":"Ограничен");
                        if(old==p)index=batch.Count;
                        batch.Add(row);
                    }
                    if(batch.Count!=0)grid.Rows.AddRange(batch.ToArray());
                    if(grid.Rows.Count>0)grid.CurrentCell=grid[0,index];
                    title.Text="Рынок лиг    /    "+Hockey.Clubs[game.Club]+"     ·     "+game.Date.ToString("dd.MM.yyyy")+
                        "     ·     "+grid.Rows.Count+" игроков     ·     "+(Nhl82.Is(game.Club)?NhlRules82.Usd(game.Money(game.Club)/10):Rubles(game.Money(game.Club)))+" в бюджете";
                }
                finally{grid.ResumeLayout();filling=false;}
                detail();
            }
            clear.Click+=(o,x)=>{
                filling=true;
                try { scope.SelectedIndex=0;clubs.SelectedIndex=0;search.Clear();pos.SelectedIndex=0;guest.Checked=false;ranges.Reset(Nhl82.Is(game.Club)); }
                finally { filling=false; }
                load();
            };
            foreach(var cb in new[]{scope,clubs,pos})cb.SelectedIndexChanged+=(o,x)=>load();
            SearchDelay21(search,load,()=>filling);guest.CheckedChanged+=(o,x)=>load();
            ranges.Changed+=load;
            grid.SelectionChanged+=(o,x)=>detail();
            open.Click+=(o,x)=>OpenProfile(selected(),f);compare.Click+=(o,x)=>OpenCompare36(selected());
            rosterButton.Click+=(o,x)=>{var p=selected();if(p==null)return;if(junior(p))OpenAcademy41(p.Id);else OpenClub(at(p),f);};
            scout.Click+=(o,x)=>OpenScoutPickerV2(selected());
            offer.Click+=(o,x)=>OpenNegotiation36(selected());
            f.Shown+=(o,x)=>load();f.Tag=(Action)load;return f;
        }
        void MarketDesk73()
        {
            if(!game.World73){Desk14.Note(this,"Рынок двух лиг доступен в новой одиночной карьере.");return;}
            if(FocusDesk("Рынок лиг"))return;
            var f=MarketWindow73(pool73.SelectedIndex,filterClub73.SelectedIndex-1);ShowDesk(f,(Action)f.Tag);
        }

        void OfferDesk73(Player p)
        {
            if(p==null || p.Team<0 || p.Team==game.Club)return;
            if(!game.Domestic82(game.Club,p)){OpenInternational85(p.Id);return;}
            if(Nhl82.Is(p.Team)){OpenTrade82(p.Id);return;}
            string block=game.Block73(p,p.Team);
            if(block!=null){Desk14.Note(this,block);return;}
            bool rights=game.Rights73(p);int owner=p.Team,buyer=game.Club;
            var choices=game.Players.Where(x=>x.Team==buyer && game.Block73(x,buyer)==null)
                .Select(x=>new {Player=x,Value=Math.Round(game.PriceG41(x,buyer).Club,1),Pay=game.VisibleWage41(x),
                    Rating=game.Mid36(x),Age=x.DisplayAge344(game.Date)}).OrderBy(x=>x.Player.Name).ToArray();
            var f=new Form{Text="Согласование перехода",StartPosition=FormStartPosition.CenterParent,BackColor=Color.White,
                Font=new Font("Segoe UI",10),ClientSize=new Size(850,540),MinimumSize=new Size(760,525)};
            {
                var layout=Look73.Layout(new[]{50,60,55,61,61,0,54});f.Controls.Add(layout);
                layout.Controls.Add(Look73.Title(p.Name+"     /     "+Hockey.Clubs[owner]+"   →   "+Hockey.Clubs[buyer],15,true),0,0);
                layout.Controls.Add(Look73.Title(rights?"Только права. Игрок останется в резерве без нового контракта.":
                    "Сначала согласуйте цену с клубом, затем условия с игроками. Регистрация при переходе дня. Суммы в млн ₽.",10),0,1);
                var swap=Choice(new[]{"Без обмена"});
                swap.Width=310;swap.DropDownWidth=575;swap.SelectedIndex=0;swap.Enabled=!rights;
                var sort=Choice(new[]{"По имени","Ценность ↓","Ценность ↑","Зарплата ↓","Зарплата ↑","Рейтинг ↓","Возраст ↑","Амплуа"});
                sort.Width=144;sort.SelectedIndex=0;sort.Enabled=!rights;
                bool sorting=false;
                void Fill()
                {
                    var selected=outgoing();
                    var pay=System.Collections.Generic.Comparer<string>.Create(SortableTable.ComparePay14);
                    var ordered=choices.OrderBy(x=>x.Player.Name);
                    switch(sort.SelectedIndex)
                    {
                        case 1:ordered=choices.OrderByDescending(x=>x.Value);break;
                        case 2:ordered=choices.OrderBy(x=>x.Value);break;
                        case 3:ordered=choices.OrderByDescending(x=>x.Pay,pay);break;
                        case 4:ordered=choices.OrderBy(x=>x.Pay,pay);break;
                        case 5:ordered=choices.OrderByDescending(x=>x.Rating);break;
                        case 6:ordered=choices.OrderBy(x=>x.Age);break;
                        case 7:ordered=choices.OrderBy(x=>x.Player.Position);break;
                    }
                    choices=ordered.ThenBy(x=>x.Player.Name).ToArray();
                    sorting=true;
                    swap.BeginUpdate();
                    try
                    {
                        swap.Items.Clear();
                        swap.Items.Add("Без обмена");
                        foreach(var x in choices)swap.Items.Add(x.Player.Name+" · "+x.Player.Position+
                            " · цена ≈ "+x.Value.ToString("0.0")+" · оклад "+x.Pay+" · "+x.Rating+"/100 · "+x.Age+" лет");
                        swap.SelectedIndex=1+Array.FindIndex(choices,x=>x.Player==selected);
                    }
                    finally{swap.EndUpdate();sorting=false;}
                }
                Fill();
                sort.SelectedIndexChanged+=(s,e)=>Fill();
                NumericUpDown number(int max,int min=0)=>new NumericUpDown{Width=72,Maximum=max,Minimum=min};
                var fee=number(10000);var wage=number(250,1);var back=number(250,1);
                var term=number(4,1);var years=number(4,1);
                var role=Choice(Hockey.Roles);var other=Choice(Hockey.Roles);
                role.Width=180;other.Width=180;
                Label label(string text,int w)=>new Label{Text=text,Width=w,Height=26,TextAlign=ContentAlignment.MiddleLeft};
                FlowLayoutPanel line(params Control[] controls)
                {
                    var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
                    panel.Controls.AddRange(controls);return panel;
                }
                layout.Controls.Add(line(label("Клубу",60),fee,label("Игрок взамен",110),swap,sort),0,2);
                var first=line(label("В наш клуб",119),label("Оклад",61),wage,label("Срок",50),term,role);
                var second=line(label("В другой клуб",119),label("Оклад",61),back,label("Срок",50),years,other);
                first.Enabled=!rights;layout.Controls.Add(first,0,3);layout.Controls.Add(second,0,4);
                var response=Look73.Title("",11);response.BackColor=Look73.Pale;layout.Controls.Add(response,0,5);
                var send=Look73.Button("Запросить ответ",true);var agree=Look73.Button("Подать заявку",true);var cancel=Look73.Button("Отмена");
                cancel.Click+=(a,b)=>f.Close();f.CancelButton=cancel;
                var package=Look73.Button("Обмен пакетом");
                package.Visible=!rights && game.Desk73(buyer,owner);
                package.Click+=(o,x)=>{
                    var order=NewOrder231("leagueTrade",p);order.Seller=owner;
                    CoopDesk.Package24(f,LocalPool24(owner),order,ClubUi.Number(0,10000,(int)fee.Value),editor=>{
                        var preview=Decision231.Estimate(game,order);
                        if(!preview.Result.Ok){Desk14.Note(editor,preview.Result.Text,"Согласование пакета");return;}
                        // Every review captures a new payload. A later edit may not rewrite a pending order.
                        var reviewed=NewOrder231("leagueTrade",p);
                        reviewed.Seller=order.Seller;reviewed.Amount=order.Amount;reviewed.Role=order.Role;
                        reviewed.Years=order.Years;reviewed.Target=order.Target;reviewed.Take=order.Take;
                        reviewed.Give=order.Give;reviewed.Fee=order.Fee;
                        Desk14.Ask(editor,"Регистрация при смене дня",preview.Preview,()=>{
                            string result=Decide231(reviewed.Confirmed());
                            editor.Close();
                            Desk14.Note(this,result,"Центр регистрации");
                        },()=>{
                            var fresh=Decision231.Estimate(game,reviewed);
                            return fresh.Result.Ok && fresh.Preview==preview.Preview;
                        });
                    });
                };
                layout.Controls.Add(line(send,agree,package,cancel),0,6);
                Player outgoing()=>swap.SelectedIndex<=0?null:choices[swap.SelectedIndex-1].Player;
                long reviewedBalance=0;
                int reviewedDay=-1;
                void reset()
                {
                    agree.Enabled=false;response.ForeColor=Look73.Ink;
                    response.Text="Бюджет "+Career.Amount41(game.Money(buyer))+" млн ₽. "+game.BudgetLabel73(buyer)+" — "+game.Cap73(buyer)+" млн ₽. Проверьте предложение.";
                }
                void initial()
                {
                    var draft=game.Draft73(p,buyer,outgoing());fee.Value=draft.Fee;
                    second.Enabled=outgoing()!=null;
                    if(!rights)
                    {
                        wage.Value=Math.Max(1,Math.Min(250,(int)Math.Round(game.ExpectedCost419(p,buyer,game.FinanceYear41))));term.Value=Math.Max(1,Math.Min(4,draft.Years));role.SelectedIndex=draft.Role;
                        back.Value=Math.Max(1,Math.Min(250,draft.ReturnWage));years.Value=Math.Max(1,Math.Min(4,draft.ReturnYears));other.SelectedIndex=draft.ReturnRole;
                    }
                    reset();
                }
                Proposal73 current()=>new Proposal73{Take=p,Buyer=buyer,Seller=owner,Give=outgoing(),Rights=rights,
                    Fee=(int)fee.Value,Wage=(int)wage.Value,Years=(int)term.Value,Role=role.SelectedIndex,
                    ReturnWage=(int)back.Value,ReturnYears=(int)years.Value,ReturnRole=other.SelectedIndex};
                swap.SelectedIndexChanged+=(o,x)=>{if(!sorting)initial();};
                foreach(var n in new[]{fee,wage,term,back,years})n.ValueChanged+=(o,x)=>reset();
                role.SelectedIndexChanged+=(o,x)=>reset();other.SelectedIndexChanged+=(o,x)=>reset();
                send.Click+=(o,x)=>{
                    var a=game.Check73(current());agree.Enabled=a.Accepted;
                    reviewedDay=game.Day;reviewedBalance=game.Money(buyer);
                    response.ForeColor=a.Accepted?Look73.Mint:Color.Maroon;
                    string risk=a.Accepted && !rights && game.Active65 && game.Lower7(buyer)?game.BudgetRisk14(buyer,
                        game.Limits41(buyer,p,outgoing(),(int)wage.Value).Payroll,(int)fee.Value):"";
                    if(risk.Length>0)response.ForeColor=Color.Maroon;
                    response.Text=a.Reason??(risk+"Условия согласованы. После регистрации в бюджете останется "+
                        Career.Amount41(game.Money(buyer)-(long)fee.Value*1000000)+" млн ₽. "+(rights?"Контракт не заключается.":"Оклад гарантирован. Премий нет."));
                };
                void Review()
                {
                    if(f.IsDisposed)return;
                    bool available=Resolve42(p.Id)==p && p.Team==owner && game.Rights73(p)==rights &&
                        !game.LeagueBids24.Any(b=>b.Buyer==buyer && b.Take.Any(l=>l.Id==p.Id));
                    send.Enabled=package.Enabled=available;
                    if(!available || agree.Enabled && (reviewedDay!=game.Day || reviewedBalance!=game.Money(buyer) ||
                        !game.Check73(current()).Accepted))
                    {
                        agree.Enabled=false;
                        response.ForeColor=Color.Maroon;
                        response.Text=Stale14+(available?" Снова запросите ответ. Бюджет "+Career.Amount41(game.Money(buyer))+
                            " млн ₽. "+(game.Check73(current()).Reason??""):" Переход недоступен либо заявка уже подана.");
                    }
                }
                initial();
                agree.Click+=(o,x)=>{
                    Review();
                    if(!agree.Enabled || !Writable14())return;
                    agree.Enabled=false;
                    string result=Decide231(NewOrder231("leagueTrade",confirm:true),new Reviewed231{League=current()});
                    if(p.Team==buyer || game.LeagueBids24.Any(b=>b.Buyer==buyer && b.Take.Any(l=>l.Id==p.Id)))
                    {f.Close();Desk14.Note(this,result,"Центр регистрации");}
                    else response.Text=result;
                };
                ShowDesk(f,Review);
            }
        }
    }
}
