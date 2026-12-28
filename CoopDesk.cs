using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk : Form
    {
        readonly Func<Query,Response> call;
        readonly bool host, hotseat;
        readonly Timer poll=new Timer { Interval=1500 };
        internal readonly TabControl Tabs=new TabControl { Dock=DockStyle.Fill, Padding=new Point(12,6) };
        readonly Panel body=new Panel { Dock=DockStyle.Fill };
        readonly Label header=Banner("Открываем клуб…"), money=Label("");
        readonly TextBox notice=TextArea();
        readonly RoomControls231 roomUi;
        internal LanAccess HostNetwork {get=>roomUi.HostNetwork;set=>roomUi.HostNetwork=value;}
        internal void GuestNetwork(Action inspect,Action<Exception> failure,Func<bool> change=null)=>
            roomUi.GuestNetwork(inspect,failure,change);
        readonly MarketFilters422 marketRanges=new MarketFilters422{Dock=DockStyle.Top,Height=39};
        internal readonly ListView roster=Table("Хоккеист|205","Амплуа|120","Клуб|163","Рейтинг|83","Лет|57",SortableTable.Pay14+"|172","Статус|148"),
            bids=Table("Игрок|200","Покупатель|153","Продавец|153","Зарплата|85","Лет|54","Выплата|98","До|112"),
            inbox=Table("Дата|110","Отправитель|178","Тема|345","Статус|96"),
            games=Table("Дата|110","Хозяева|175","Счёт|90","Гости|175","Этап|132","Протокол|143"),
            table=Table("№|55","Клуб|235","И|82","В|82","Шайбы|116","Очки|88");
        readonly ComboBox filter=Choice(new[]{"Мой состав","Свободные агенты","Другие клубы","Все игроки","Объявления","Наблюдение","Недовольные"},170),
            role=Choice(Hockey.Roles,156),
            style=Choice(Hockey.Styles,203), load=Choice(new[]{"Решает тренер"}.Concat(Career.Loads),164),
            price=Choice(Career.PricePlans,195);
        readonly TextBox search=Field(188,65), letter=TextArea(), history=TextArea();
        readonly NumericUpDown wage=Number(1,250,20), years=Number(1,4,2), fee=Number(0,10000,0);
        readonly CheckBox help=new CheckBox { Text="Доверить штабу летнюю комплектацию",AutoSize=true,Margin=new Padding(8,10,5,4) };
        readonly CheckBox mine=new CheckBox { Text="Только мой клуб",Checked=true,AutoSize=true,Margin=new Padding(8,10,5,4) };
        readonly List<string> feed=new List<string>();
        internal Overview State;
        internal bool Busy;
        Query pending;
        bool offline;
        internal bool CanSkip=>host && !Busy && !offline && State!=null && !IsDisposed && !Disposing;


        internal CoopDesk(Func<Query,Response> call, bool host, bool hotseat, Action codes)
        {
            this.call=call;this.host=host;this.hotseat=hotseat;
            Style(this,"Кабинет менеджера",1100,735);
            MinimumSize=new Size(780,570);
            var usable=Screen.PrimaryScreen.WorkingArea;
            Size=new Size(Math.Min(Width,usable.Width),Math.Min(Height,usable.Height));
            Controls.Add(body);
            var footer=new Panel { Height=64,Dock=DockStyle.Bottom,Padding=new Padding(7,4,7,5) };
            footer.Controls.Add(notice);
            Controls.Add(footer);
            body.Controls.Add(Tabs);
            roomUi=new RoomControls231(this,body,money,host,hotseat,codes,Reconnect);
            Controls.Add(header);
            BuildOffice28();
            var market=Page("Рынок");
            ledger82=Button("Заявка и ведомость НХЛ",()=>OpenNhl82(false),true);
            exchange82=Button("Обмены НХЛ",()=>OpenNhl82(true));
            draft84=Button("Драфт и права НХЛ",OpenDraft84);
            market.Controls.Add(roster);
            AttachIce31(market);
            market.Controls.Add(Row(Button("Предложить контракт",Offer,true),Button("Действия ▾",()=>OpenMenu23(roster)),Button("Выбрать вратаря",()=>PlayerAction("goalie")),
                Button("Вратарь по решению штаба",()=>Act("goalie"))));
            market.Controls.Add(Row(Label("Зарплата"),wage,Label("Лет"),years,role,Button("Обсудить роль",()=>Offer42(true)),Label("Клубу"),fee,terms82));
            worldMarket85=Button("Международный рынок",()=>OpenInternational85(),true);
            market.Controls.Add(Row(ledger82,exchange82,draft84,worldMarket85));
            market.Controls.Add(marketRanges);
            marketRanges.Changed+=DrawPlayers;
            market.Controls.Add(Row(filter,search,Button("Профиль",Card),
                Button("Назначить скаута",()=>ForSelected23(roster,Scout23)),Button("Штат и рынок скаутов",()=>Office36()),
                Button("Сбросить",()=>{
                    if(State==null)return;
                    marketRanges.Reset(Nhl82.Is(State.Club));search.Clear();filter.SelectedIndex=1;DrawPlayers();
                })));
            filter.SelectedIndex=1;
            role.SelectedIndex=1;
            roster.SelectedIndexChanged+=(a,b)=>{
                if(State==null || !(Selected(roster) is PlayerRow p))return;
                Pay29.Configure(wage,!Nhl82.Is(State.Club) && (p.Team<0 || p.Team==State.Club),
                    State.Leagues24?.Lower.Contains(State.Club)==true);
            };
            search.TextChanged+=(a,b)=>DrawPlayers();filter.SelectedIndexChanged+=(a,b)=>DrawPlayers();

            var proposals=Page("Заявки");
            proposals.Controls.Add(bids);
            proposals.Controls.Add(Row(Button("Принять",()=>Respond("accept"),true),Button("Отклонить",()=>Respond("reject")),
                Button("Отозвать",()=>Respond("recall")),Button("Встречные условия",CounterOffer23),Button("Состав сделки",BidDetails23)));
            proposals.Controls.Add(offers82.DockTop());
            var tactics=Page("Управление");
            tactics.Controls.Add(Row(help,Button("Сохранить выбор",()=>Act("help",null,0,help.Checked))));
            tactics.Controls.Add(Row(Label("Цены на билеты"),price,Button("Применить цены",()=>Act("price",null,price.SelectedIndex))));
            tactics.Controls.Add(Row(Label("Тренировки"),load,Button("Задать нагрузку",()=>Act("load",null,load.SelectedIndex-1))));
            tactics.Controls.Add(Row(Label("Система"),style,Button("Обсудить с тренером",()=>Act("style",null,style.SelectedIndex))));
            tactics.Controls.Add(Label("Штаб определяет звенья. Ваш выбор вратаря действует на один матч.",11,true).DockTop());
            var messages=Page("Входящие");
            var split=new SplitContainer { Orientation=Orientation.Horizontal,Dock=DockStyle.Fill,Height=400,SplitterDistance=176 };
            split.Panel1.Controls.Add(inbox);split.Panel2.Controls.Add(letter);
            messages.Controls.Add(split);
            messages.Controls.Add(Row(Button("Обсудить",Reply23,true),Button("Совет штаба",()=>Consult64(null)),Button("Почта клуба",ClubMail23),Button("Прочитано",ReadMail),Button("Прочитать все",()=>Act("readAll")),Button("Принять обмен",()=>Swap(true)),Button("Изменить обмен",MailCounter23),Button("Отказаться",()=>Swap(false))));
            var search428=Button("Поручить поиск скаутам",()=>Search428(Selected(inbox) as Letter),true);
            search428.Dock=DockStyle.Bottom;search428.Visible=false;
            split.Panel2.Controls.Add(search428);
            void DisplayMail()
            {
                var m=Selected(inbox) as Letter;
                var page=State?.Sport?.Department9?.Search;
                var j=page?.Linked(m);
                var caption=page?.ActionText(m);
                search428.Visible=caption!=null;
                search428.Text=caption??"";
                letter.Text=(m?.Body??"")+(j==null?"":"\r\n"+j.Title+" · "+j.Progress(page.Day));
            }
            showLetter428=DisplayMail;
            inbox.SelectedIndexChanged+=(a,b)=>DisplayMail();
            inbox.DoubleClick+=(a,b)=>{
                if(Selected(inbox) is Letter report428 && State?.Sport?.Department9?.Search?.Jobs.Any(x=>x.Title==report428.Subject)==true)
                    Search428(report428);
                if(Selected(inbox) is Letter digest && digest.Subject==Alerts26.Subject)ShowStars26();
                if(Selected(inbox) is Letter topic && topic.Staff64 && topic.Choices?.Length>0)Consult64(topic);
                if(Selected(inbox) is Letter mail && mail.Subject=="Отчёт готов" && Person23(mail.Player) is PlayerRow p)
                    Report23(p);
                if(Selected(inbox) is Letter notice && notice.Subject==Career.ListingSubject87 &&
                    Person23(notice.Player) is PlayerRow own && own.Team==State.Club)Listing87(own,own.ForSale87);
            };
            var matches=Page("Матчи");
            matches.Controls.Add(games);
            matches.Controls.Add(Row(mine,Button("Протокол и повтор",Watch,true),Label("Скорость просмотра у каждого своя.")));
            games.DoubleClick+=(a,b)=>Watch();mine.CheckedChanged+=(a,b)=>DrawGames();
            var standings=Page("Таблица");
            standings.Controls.Add(table);
            standings.Controls.Add(Row(division24,Label("Сезон"),season,Button("Обзор сезона",ShowSeason,true)));
            division24.SelectedIndexChanged+=(a,b)=>DrawTable24();
            table.DoubleClick+=(a,b)=>ShowSeason();
            Page("Журнал").Controls.Add(history);
            Pages24();
            SportPages23();
            ClubPages23();
            Tabs.Multiline=true;
            body.Enabled=false; // authentication first
            poll.Tick+=(a,b)=>{if(!Busy && !offline) Fetch(new Query { Kind="sync" });};
            Shown+=(a,b)=>Fetch(new Query { Kind="sync" });
            FormClosing+=(a,b)=>{if(Busy && pending!=null)b.Cancel=true;};
            FormClosed+=(a,b)=>{ poll.Dispose(); ClearViews31(); };
        }

        TabPage Page(string title)
        {
            var page=new TabPage(title) { BackColor=Color.White, Padding=new Padding(6), AutoScroll=true };
            Tabs.TabPages.Add(page);return page;
        }
        static ListView Table(params string[] columns)
        {
            var list=new SortableTable { View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,
                Dock=DockStyle.Fill,BorderStyle=BorderStyle.FixedSingle,ForeColor=Ink };
            foreach(string item in columns)
            {
                var pieces=item.Split('|');list.Columns.Add(pieces[0],int.Parse(pieces[1]));
            }
            return list;
        }
        static object Selected(ListView l) { return l.SelectedItems.Count==0 ? null : l.SelectedItems[0].Tag; }
        static void Fill(ListView l,IEnumerable<ListViewItem> rows,Func<object,string> key)
        {
            object current=Selected(l);
            string id=current==null?null:key(current);
            l.BeginUpdate();
            try
            {
                l.Items.Clear();var items=rows.ToArray();
                for(int i=1;i<items.Length;i+=2)items[i].BackColor=Paper;
                l.Items.AddRange(items);
                var select=items.FirstOrDefault(x=>key(x.Tag)==id)??items.FirstOrDefault();
                if(select!=null){select.Selected=true;select.Focused=true;select.EnsureVisible();}
            }
            finally{l.EndUpdate();}
        }
        static ListViewItem Item(object tag,params object[] values)
        {
            return new ListViewItem(values.Select(x=>Convert.ToString(x)).ToArray()) { Tag=tag };
        }
        string NameOf(string id)
        {
            return State.League.Players.FirstOrDefault(x=>x.Id==id)?.Name??id;
        }
        void DrawPlayers()
        {
            if(State==null)return;
            int k=filter.SelectedIndex;
            var pool=k==5?People23():State.League.Players.Concat(
                State.Sport.Additional36.Where(p=>p.International36));
            var list=pool.Where(p=> k==0 ? p.Plays24(State.Club) : k==1 ? p.Team<0 : k==2 ? p.Team>=0 && p.Team!=State.Club :
                k==4?p.Listed:k==5?State.Sport.Watched.Contains(p.Id):k==6?State.Sport.Own.TryGetValue(p.Id,out var own) && own.Unhappy:true)
                .Where(p=> (p.DisplayName9+" "+Team(p.Team)+" "+p.Position).IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0)
                .Where(p=>marketRanges.Matches(p.Age,Rating82(p),Salary82(p)))
                .OrderByDescending(p=>p.Rating).ThenBy(p=>p.Name);
            Fill(roster,list.Select(p=>Item(p,(p.Jersey>0?"№"+p.Jersey+"  ":"")+p.DisplayName9,p.Position,p.Group36??Team(p.Team),Rating82(p),p.Age,Salary82(p),
                Status23(p))),x=>((PlayerRow)x).Id);
            Selected31();
        }
        void DrawGames()
        {
            if(State==null)return;
            Fill(games,State.League.Games.Where(g=>!mine.Checked||g.Home==State.Club||g.Away==State.Club)
                .Select(g=>Item(g,Date(g.Day),Team(g.Home),g.Goals+" : "+g.Against,Team(g.Away),g.Stage==0?"Товарищеский":g.Stage==1?"Регулярка":"Плей-офф",
                    g.Forfeit?"Тех. результат":g.Replay?"▶  Повтор":"Сводка")),x=>((GameRow)x).Key);
        }
        void Render(Overview v)
        {
            long previousVersion=State?.League.Version??-1;
            int previousPrice=State?.Price??-1;
            bool first=State==null;
            bool next=first||State.League.Day!=v.League.Day;
            bool change=next || State.Next!=v.Next || State.Total!=v.Total;
            if(!first && (State.League.Room!=v.League.Room || State.Club!=v.Club))
            {
                searches428?.Close();
                ClearViews31();
                throw new InvalidOperationException("Сменился участник. Заново войдите в свой кабинет.");
            }
            if(!first && (change || previousVersion!=v.League.Version)) ClearViews31();
            State=v;
            if(first)marketRanges.Reset(Nhl82.Is(v.Club));
            if(first || change)Pay29.Configure(wage,!Nhl82.Is(v.Club),v.Leagues24?.Lower.Contains(v.Club)==true);
            if(v.After==0)feed.Clear();
            if(feed.Count!=v.After)throw new InvalidOperationException("Ошибка порядка событий. Подключитесь заново.");
            feed.AddRange(v.Feed);
            var me=v.League.Seats.First(x=>x.Club==v.Club);
            Text="Кабинет менеджера   ·   HockeyOffice";
            header.Text=(v.Leagues24?.League??"КХЛ")+"  ·  "+Team(v.Club)+"   /   "+me.Name+"     ·     "+Date(v.League.Day)+(host?"     ·     Хост":"");
            money.Text="Бюджет "+v.Cash+" млн ₽      Ведомость "+v.Payroll+" / "+v.Cap+" млн ₽      Пол "+v.Floor+"      Далее   "+v.NextGame;
            Money82(v);

            if(change || first || v.League.Version!=previousVersion)
            {
                if(v.Sport?.Department9?.Search!=null)searches428?.RefreshPage(v.Sport.Department9.Search);
                draftDesk84?.Present(v.Draft84);
                worldDesk85?.Present(v.International85);
                if(season.Items.Count!=v.League.Year-Archive22.First+1) {season.Items.Clear();for(int y=Archive22.First;y<=v.League.Year;y++)season.Items.Add(Career.SeasonName(y));season.SelectedIndex=season.Items.Count-1;}
                if(next) { style.SelectedIndex=v.Style;load.SelectedIndex=1+v.Load;help.Checked=v.Help; }
                if(next || v.Price!=previousPrice) price.SelectedIndex=v.Price;
                DrawPlayers();DrawGames();
                RenderSport23();
                RenderOffice28(v,first);
                ClubRender23(v);
                Render24(v);
                division24.Visible=v.Leagues24!=null;
                if(first || next && previousYear24!=v.League.Year)division24.SelectedIndex=Nhl82.Is(v.Club)?3:v.Leagues24?.Lower.Contains(v.Club)==true?1:0;
                previousYear24=v.League.Year;DrawTable24();
                Fill(inbox,v.Mail.Select(m=>Item(m,Date(m.Day),m.From,m.Subject,m.Read?"":"Новое")),x=>((Letter)x).Index.ToString());
                showLetter428();
                Fill(bids,v.Offers.Select(b=>Item(b,BidName23(b),Team(b.Buyer),Team(b.Seller),
                    b.Take==null && b.Buyer==v.Club?b.Salary.ToString():"—",b.Take==null && b.Buyer==v.Club?b.Term.ToString():"—",
                    b.Fee,Date(b.Until))),x=>((BidInfo)x).Id);
                bids.FindPage26().Text="Заявки ("+v.Offers.Length+")";
                inbox.FindPage26().Text="Входящие ("+v.Mail.Count(x=>!x.Read)+")";
            }
            history.Text=string.Join("\r\n",feed.Select((e,i)=>(i+1)+"   "+e).Reverse().Take(2500));
            if(next)Info("Проверьте дела клуба и письма. Когда закончите, нажмите «Готов».");
        }

        void Info(string text,bool error=false) { notice.ForeColor=error?Color.Firebrick:Ink;notice.Text=text; }
        internal void Fetch(Query q)=>Fetch28(q,false);
        async void Fetch28(Query q,bool calendar)
        {
            if(Busy || IsDisposed)return;
            Busy=true;poll.Stop();
            if(offline)roomUi.AllowRetry(false);
            if(q.Kind=="act")pending=q;
            bool interaction=q.Kind!="sync"||State==null;
            if(interaction) { body.Enabled=false;UseWaitCursor=true;if(q.Kind!="club23")Info("Хост обрабатывает запрос…"); }
            try
            {
                q.After=feed.Count;
                q.Version=State!=null && !offline ? State.League.Version : -1;
                Response r=await Task.Run(()=>call(q));
                if(IsDisposed || Disposing)return;
                if(r==null || r.Protocol!=Wire.Protocol || r.Result==null)throw new InvalidOperationException("Неверная версия ответа.");
                if(r.View!=null && !Wire.Compatible344(r.View.League))
                    throw new InvalidOperationException("Разные версии представления клуба.");
                if(r.Lobby!=null)throw new InvalidOperationException("Участник не зарегистрирован.");
                bool recovered=offline;
                offline=false;pending=null;
                if(r.View!=null)Render(r.View);
                if(q.Command?.Kind=="search428" && r.Result.Ok && searches428!=null)
                {
                    var jobs=State.Sport.Department9.Search;
                    searches428.RefreshPage(jobs,number:jobs.Jobs.FirstOrDefault()?.Number??0);
                }
                ResultClub23(q,r);
                if(recovered)Selected31();
                roomUi.Connected(r.Online);
                if(!r.Result.Ok || q.Kind=="act")
                {
                    Info(DeskCommands231.Notice(r.Result),!r.Result.Ok);
                    if(q.Kind=="quote" || q.Kind=="act" && (q.Command.Kind=="offer" || q.Command.Kind=="renew" ||
                        q.Command.Kind=="feedback" || q.Command.Kind=="package" || q.Command.Kind=="line"))
                        MessageBox.Show(this,r.Result.Text,"Ответ клуба",MessageBoxButtons.OK,
                            r.Result.Ok?MessageBoxIcon.Information:MessageBoxIcon.Warning);
                }
                else if(q.Kind=="quote" && q.Command.Kind=="brief64")
                    BeginInvoke(new Action(()=>Present64(q.Command,r)));
                else if(q.Kind=="quote")ConfirmQuote23(q.Command,r);
                else if(recovered)Info("Связь восстановлена. Журнал и клуб обновлены.");
                else if(q.Kind=="card")
                {
                    Info("Карточка клуба · только доступные вам сведения.");
                    if(r.Card==null || r.Card.Id!=q.Target)Info("Игрок уже недоступен.",true);
                    else if(q.Command!=null)ConfirmOffer42(q.Command,r.Card);
                    else if(cardCallback23!=null)
                    {
                        var show=cardCallback23; var card=r.Card;
                        BeginInvoke(new Action(()=>{if(!IsDisposed && !offline)show(card);}));
                    }
                    else ShowCard(r.Card);
                }
                else if(q.Kind=="seasons51")
                {
                    var player51=Person23(q.Target);
                    if(r.Seasons51!=null && player51!=null)
                    {
                        var history51=new SeasonDesk51(player51.Name,player51.Position,Font);
                        history51.Present(r.Seasons51);
                        history51.Show(this);
                    }
                }
                else if(q.Kind=="compare" || q.Kind=="compareList36")
                {
                    if(r.Comparison!=null) Compare31(q.Target,r.Comparison,r.WatchColumns36);
                }
                else if(q.Kind=="season")
                {
                    if(r.Year!=null) ShowTotals(r.Year,calendar);
                    Info("Статистика запрошенного сезона получена.");
                }
                else if(q.Kind=="game")
                {
                    Info("Повтор доступен независимо от других менеджеров.");
                    if(r.Broadcast!=null) { var viewer=new CoopReplay(r.Broadcast); viewer.Show(this); }
                    else Info("Матч не найден.",true);
                }
            }
            catch(Exception e)
            {
                if(IsDisposed)return;
                ClearViews31();
                offline=true;
                searches428?.Close();
                draftDesk84?.Close();
                worldDesk85?.Close();
                string problem=roomUi.Paused(e);
                Info("Пауза. "+problem+(pending==null?"":" При возврате сверим решение с хостом."),true);
            }
            finally
            {
                cardCallback23=null;
                Busy=false;
                if(!IsDisposed && !Disposing)
                {
                    UseWaitCursor=false;
                    roomUi.AllowRetry(true);
                    body.Enabled=!offline && State!=null;
                    if(!offline && State!=null && (!hotseat || feed.Count<State.Total))poll.Start();
                    PumpClub23();
                }
            }
        }
        void Reconnect()
        {
            if(!Busy)Fetch(pending??new Query { Kind="sync" });
        }
        void Act(string kind,string target=null,int k=0,bool confirm=false)
        {
            if(Busy || offline || State==null)return;
            Send23(Order.Make(State,kind,target).With(k,confirm));
        }

        void Offer() { Offer42(false); }
        void Offer42(bool discussion)
        {
            var p=Selected(roster) as PlayerRow;
            if(p==null || Busy || offline)return;
            if(Market82(p))return;
            if(p.Rights24 || p.LoanTo24>=0){LeagueDialog24(p);return;}
            if (discussion && p.Team!=State.Club) { Info("Выберите игрока своего клуба.",true); return; }
            var o=Order.Make(State,discussion?"role":p.Team==State.Club?"renew":"offer",p.Id)
                .Salary29(p.Team,discussion?1m:Pay29.Input(wage),(int)years.Value,role.SelectedIndex,(int)fee.Value);
            Preview231(o);
        }
        void ConfirmOffer42(Order o,CardInfo cardInfo)
        {
            var p=Person23(o.Target);
            if (p==null || string.IsNullOrEmpty(cardInfo.Request)) { Info("Условия недоступны.",true); return; }
            if(cardInfo.SigningIssue!=null)
            {
                MessageBox.Show(this,cardInfo.SigningIssue,p.Name+" · договор недоступен",
                    MessageBoxButtons.OK,MessageBoxIcon.Information);
                return;
            }
            string msg=o.Kind=="role"?Career.RoleTerms42(p.Position,o.Role)+"\r\n"+cardInfo.Request+"\r\nСогласовать роль?":
                DeskCommands231.OfferText(o,cardInfo.Request);
            if(DeskCommands231.Confirm(this,p.Name+" · переговоры",NhlMoney82.Caption(State.Club,msg)))
                BeginInvoke(new Action(()=>Send23(o.Confirmed())));
        }
        void PlayerAction(string action,int k=0)
        {
            var p=Selected(roster) as PlayerRow;
            if(p!=null)Act(action,p.Id,k);
        }
        void Respond(string kind)
        {
            var bid=Selected(bids) as BidInfo;
            if(bid==null)return;
            if(bid.Approved24 && kind!="recall"){Info("Заявка уже передана на регистрацию.");return;}
            if((kind=="recall")!=(bid.Sender23==State.Club)){Info("Проверьте, кому передано решение.",true);return;}
            if(kind=="accept" && MessageBox.Show(this,BidText23(bid)+"\r\nПринять условия?",
                "Подтвердите переход",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            if(kind=="recall" && bid.Seller<0)Act("withdraw",bid.Player);else Act(kind,bid.Id);
        }
        void Swap(bool accept)
        {
            var m=Selected(inbox) as Letter;
            if(m==null || !m.Exchange){Info("Выберите действующее предложение обмена от клуба ИИ.",true);return;}
            if(MessageBox.Show(this,m.Body,accept?"Подтвердите обмен":"Отказаться от обмена?",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes) Act("exchange",m.Key23,m.Index,accept);
        }
        void ReadMail()
        {
            var m=Selected(inbox) as Letter;
            if(m!=null && !m.Read) Act("read",m.Key23,m.Index);
        }
        void Watch()
        {
            var g=Selected(games) as GameRow;
            if(g!=null)Fetch(new Query { Kind="game",Target=g.Key });
        }
        void Card()
        {
            var p=Selected(roster) as PlayerRow;
            if(p!=null)Fetch(new Query { Kind="card",Target=p.Id });
        }
        void ShowCard(CardInfo x)
        {
            var p=Person23(x.Id);
            if(p==null)return;
            Display31(p,x);
        }
    }

    internal sealed class CoopReplay : Form
    {
        internal readonly RinkBoard Board=new RinkBoard { Dock=DockStyle.Fill };
        internal readonly TrackBar Seek=new TrackBar { Dock=DockStyle.Bottom,TickStyle=TickStyle.None,Height=32,AutoSize=false };
        internal CoopReplay(BroadcastData b)
        {
            Style(this,"Протокол матча",950,640);
            MinimumSize=new Size(660,470);
            var g=b.Game;
            bool junior=g.Key?.StartsWith("m/")==true;
            string Name82(int t)=>junior?History5.School(t):Team(t);
            string league=junior?"МХЛ · "+Career.JuniorPhase41(g.Stage-1)+"    ":
                Nhl82.Is(g.Home)?Nhl82.Stage(g.Stage)+"    ":"";
            var stats=TextArea();
            stats.Text=b.Squad.Length==0?"Для этой встречи сохранён только итоговый счёт.":string.Join("\r\n\r\n",new[]{0,1}.Select(i=>Name82(i==0?g.Home:g.Away)+"\r\n"+
                string.Join("\r\n",b.Squad.Where(x=>x.Side==i).OrderByDescending(x=>x.Goals+x.Assists)
                    .Select(x=>x.Name+"    "+(x.Goalie?x.Saves+" сейв.":x.Goals+" + "+x.Assists+
                        (x.Shots<0?"":"  ·  "+x.Shots+" бр."))+"    "+MatchPlayer.Clock(x.Ice)))));
            if(g.Replay)
            {
                stats.Dock=DockStyle.Right;stats.Width=280;
                Board.Game=b.ForBoard();
                Seek.Maximum=Board.Game.Playback321-1;
                var timer=new Timer { Interval=1000 };
                var clock=new IceClock(timer);
                var speed=Choice(new[]{"×5","×10","×25","×50"},76);
                var times=new[]{1000,500,200,100};
                bool auto=false;
                Action pace=()=>{
                    clock.Sync(Seek.Value>=Board.Game.FrameCount?2200:times[speed.SelectedIndex]);
                    Board.ShowFrame(Board.Game,Seek.Value,timer.Enabled?clock.Interval:0,clock.Elapsed);
                };
                timer.Tick+=(a,e)=>clock.Pulse(()=>{
                    if(Seek.Value==Seek.Maximum){timer.Stop();pace();return;}
                    auto=true; try { Seek.Value++; } finally { auto=false; }
                });
                speed.SelectedIndexChanged+=(a,e)=>pace();
                Seek.ValueChanged+=(a,e)=>{if(!auto){clock.Seek();Board.StopMotion();}pace();};
                var play=Button("Пуск / пауза",()=>{
                    if(!timer.Enabled && !Board.PausedMotion && Seek.Value==Seek.Maximum)Seek.Value=0;
                    timer.Enabled=!timer.Enabled; pace();
                },true);
                Controls.Add(Board);Controls.Add(stats);Controls.Add(Seek);
                var bar=Row(play,speed,Button("1-й период",()=>Seek.Value=0),
                    Button("2-й период",()=>Seek.Value=Math.Min(240,Seek.Maximum)),
                    Button("3-й период",()=>Seek.Value=Math.Min(480,Seek.Maximum)));
                if(Seek.Maximum>=Board.Game.FrameCount)
                    bar.Controls.Add(Button("Буллиты",()=>Seek.Value=Board.Game.FrameCount));
                Controls.Add(bar);
                Shown+=(a,e)=>{timer.Start();pace();};FormClosed+=(a,e)=>timer.Dispose();
            }
            else Controls.Add(stats);
            Controls.Add(Banner(league+Date(g.Day)+"    "+Name82(g.Home)+"    "+g.Goals+" : "+g.Against+"    "+Name82(g.Away)+
                (g.Forfeit?"  ·  Технический результат":g.Replay?"":"  ·  Сводка")));
        }
    }
}
