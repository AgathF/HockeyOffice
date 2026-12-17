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
        readonly Label header=Banner("Открываем клуб…"), people=Label("",10,true), money=Label("");
        readonly TextBox notice=TextArea();
        readonly Button ready, retry;
        readonly Button diagnostics,changeNetwork;
        readonly FlowLayoutPanel recovery;
        internal LanAccess HostNetwork;
        Action<Exception> guestFailure;
        Action diagnose;
        Func<bool> rebind;
        internal void GuestNetwork(Action inspect,Action<Exception> failure,Func<bool> change=null)
        {
            diagnose=inspect;guestFailure=failure;rebind=change;
        }
        readonly NumericUpDown days=Number(1,31,1);
        internal readonly ListView roster=Table("Хоккеист|235","Амплуа|126","Клуб|174","Рейт.|70","Лет|65","Зарплата|80","Статус|148"),
            bids=Table("Игрок|200","Покупатель|153","Продавец|153","Зарплата|85","Лет|54","Выплата|98","До|112"),
            inbox=Table("Дата|110","Отправитель|178","Тема|345","Статус|96"),
            games=Table("Дата|110","Хозяева|175","Счёт|90","Гости|175","Этап|132","Протокол|143"),
            table=Table("№|55","Клуб|235","И|82","В|82","Шайбы|116","Очки|88");
        readonly ComboBox filter=Choice(new[]{"Мой состав","Свободные агенты","Другие клубы","Все игроки","На обмене","Наблюдение","Недовольные"},170),
            role=Choice(Hockey.Roles,156), scout=Choice(new string[]{"Скаут"},278),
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
        string[] online=new string[0];

        internal CoopDesk(Func<Query,Response> call, bool host, bool hotseat, Action codes)
        {
            this.call=call;this.host=host;this.hotseat=hotseat;
            Style(this,"Кабинет менеджера",1100,735);
            MinimumSize=new Size(780,570);
            var usable=Screen.PrimaryScreen.WorkingArea;
            Size=new Size(Math.Min(Width,usable.Width),Math.Min(Height,usable.Height));
            Controls.Add(body);
            var footer=new Panel { Height=64,Dock=DockStyle.Bottom,Padding=new Padding(7,4,7,5) };
            retry=Button("Переподключиться",Reconnect,true);
            diagnostics=Button("Диагностика",()=>{if(!Busy)diagnose?.Invoke();});
            changeNetwork=Button("Сменить сеть",()=>{
                if(offline && !Busy && rebind!=null && rebind())Reconnect();
            });
            recovery=Row(retry,changeNetwork,diagnostics);
            recovery.Dock=DockStyle.Bottom;recovery.Visible=false;
            footer.Controls.Add(notice);
            Controls.Add(footer);
            Controls.Add(recovery);
            Controls.Add(header);
            ready=Button("Готов",()=>Act(State.League.Seats.First(x=>x.Club==State.Club).Ready?"cancel":"ready"),true);
            var bar=Row(ready);
            if(hotseat)bar.Controls.Add(Button("Передать управление",()=>{ DialogResult=DialogResult.Retry;Close(); }));
            if(host)
            {
                bar.Controls.Add(Label("Дней"));
                bar.Controls.Add(days);
                bar.Controls.Add(Button("Пропустить…",Skip));
                if(codes!=null)bar.Controls.Add(Button("Приглашения",codes));
            }
            bar.Controls.Add(Button("Выйти",Close));
            body.Controls.Add(Tabs);
            body.Controls.Add(bar);
            body.Controls.Add(money.DockTop());body.Controls.Add(people.DockTop());
            people.ForeColor=Mint;
            body.Resize+=(a,b)=>{people.MaximumSize=money.MaximumSize=new Size(Math.Max(100,body.ClientSize.Width-10),0);};
            var market=Page("Состав и рынок");
            market.Controls.Add(roster);
            AttachIce31(market);
            market.Controls.Add(Row(Button("Предложить контракт",Offer,true),Button("Действия ▾",()=>OpenMenu23(roster)),Button("Выбрать вратаря",()=>PlayerAction("goalie")),
                Button("Вратарь по решению штаба",()=>Act("goalie"))));
            market.Controls.Add(Row(Label("Зарплата"),wage,Label("Лет"),years,role,Button("Обсудить роль",()=>Offer42(true)),Label("Клубу"),fee,Label("млн ₽")));
            market.Controls.Add(Row(filter,search,Button("Карточка",Card),scout,Button("Изучить",()=>PlayerAction("scout",scout.SelectedIndex)),
                Button("Нанять",()=>Act("hire",null,scout.SelectedIndex))));
            role.SelectedIndex=1;
            search.TextChanged+=(a,b)=>DrawPlayers();filter.SelectedIndexChanged+=(a,b)=>DrawPlayers();
            roster.DoubleClick+=(a,b)=>Card();
            var proposals=Page("Заявки");
            proposals.Controls.Add(bids);
            proposals.Controls.Add(Row(Button("Принять",()=>Respond("accept"),true),Button("Отклонить",()=>Respond("reject")),
                Button("Отозвать",()=>Respond("recall")),Button("Встречные условия",CounterOffer23),Button("Состав сделки",BidDetails23)));
            proposals.Controls.Add(Label("Мои переговоры и входящие предложения. Суммы в млн ₽.").DockTop());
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
            messages.Controls.Add(Row(Button("Ответить игроку",Reply23,true),Button("Ответить штабу",ClubMail23),Button("Отметить прочитанным",ReadMail),Button("Принять обмен",()=>Swap(true)),Button("Изменить обмен",MailCounter23),Button("Отказаться",()=>Swap(false))));
            inbox.SelectedIndexChanged+=(a,b)=>letter.Text=(Selected(inbox) as Letter)?.Body??"";
            var matches=Page("Матчи");
            matches.Controls.Add(games);
            matches.Controls.Add(Row(mine,Button("Протокол и повтор",Watch,true),Label("Скорость просмотра у каждого своя.")));
            games.DoubleClick+=(a,b)=>Watch();mine.CheckedChanged+=(a,b)=>DrawGames();
            var standings=Page("Таблица");
            standings.Controls.Add(table);
            standings.Controls.Add(Row(Label("Сезон"),season,Button("Статистика и тренеры",ShowSeason,true)));
            Page("Журнал").Controls.Add(history);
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
            var list=State.League.Players.Where(p=> k==0 ? p.Team==State.Club : k==1 ? p.Team<0 : k==2 ? p.Team>=0 && p.Team!=State.Club :
                k==4?p.Listed:k==5?State.Sport.Watched.Contains(p.Id):k==6?State.Sport.Own.TryGetValue(p.Id,out var own) && own.Unhappy:true)
                .Where(p=> (p.Name+" "+Team(p.Team)+" "+p.Position).IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0)
                .OrderByDescending(p=>p.Rating).ThenBy(p=>p.Name);
            Fill(roster,list.Select(p=>Item(p,(p.Jersey>0?"№"+p.Jersey+"  ":"")+p.Name,p.Position,Team(p.Team),p.Rating,p.Age,p.Team<0?"—":p.Wage==0?"н/д":p.Wage.ToString(),
                Status23(p))),x=>((PlayerRow)x).Id);
            Selected31();
        }
        void DrawGames()
        {
            if(State==null)return;
            Fill(games,State.League.Games.Where(g=>!mine.Checked||g.Home==State.Club||g.Away==State.Club)
                .Select(g=>Item(g,Date(g.Day),Team(g.Home),g.Goals+" : "+g.Against,Team(g.Away),g.Stage==1?"Регулярка":"Плей-офф",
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
                ClearViews31();
                throw new InvalidOperationException("Сменился участник. Заново войдите в свой кабинет.");
            }
            if(!first && (change || previousVersion!=v.League.Version)) ClearViews31();
            State=v;
            if(v.After==0)feed.Clear();
            if(feed.Count!=v.After)throw new InvalidOperationException("Ошибка порядка событий. Подключитесь заново.");
            feed.AddRange(v.Feed);
            var me=v.League.Seats.First(x=>x.Club==v.Club);
            header.Text=Team(v.Club)+"   /   "+me.Name+"     ·     "+Date(v.League.Day)+(host?"     ·     Хост":"");
            money.Text="Касса "+v.Cash+" млн ₽      Ведомость "+v.Payroll+" / "+v.Cap+" млн ₽      Пол "+v.Floor+"      Далее   "+v.NextGame;
            ready.Text=me.Ready ? "Отменить готовность":"Готов";
            if(change || first || v.League.Version!=previousVersion)
            {
                int chosen=scout.SelectedIndex;
                scout.Items.Clear();scout.Items.AddRange(v.Scouts);scout.SelectedIndex=Math.Max(0,chosen);
                if(season.Items.Count!=v.League.Year-2025) {season.Items.Clear();for(int y=2026;y<=v.League.Year;y++)season.Items.Add(y+" / "+(y+1));season.SelectedIndex=season.Items.Count-1;}
                if(next) { style.SelectedIndex=v.Style;load.SelectedIndex=1+v.Load;help.Checked=v.Help; }
                if(next || v.Price!=previousPrice) price.SelectedIndex=v.Price;
                DrawPlayers();DrawGames();
                RenderSport23();
                ClubRender23(v);
                Fill(table,v.League.Table.Select((t,i)=>Item(t,i+1,Team(t.Club),t.Played,t.Wins,t.Goals+"–"+t.Against,t.Points)),x=>((RankRow)x).Club.ToString());
                Fill(inbox,v.Mail.Select(m=>Item(m,Date(m.Day),m.From,m.Subject,m.Read?"":"Новое")),x=>((Letter)x).Index.ToString());
                letter.Text=(Selected(inbox) as Letter)?.Body??"";
                Fill(bids,v.Offers.Select(b=>Item(b,BidName23(b),Team(b.Buyer),Team(b.Seller),
                    b.Take==null && b.Buyer==v.Club?b.Salary.ToString():"—",b.Take==null && b.Buyer==v.Club?b.Term.ToString():"—",
                    b.Fee,Date(b.Until))),x=>((BidInfo)x).Id);
                Tabs.TabPages[1].Text="Заявки ("+v.Offers.Length+")";
                Tabs.TabPages[3].Text="Входящие ("+v.Mail.Count(x=>!x.Read)+")";
            }
            history.Text=string.Join("\r\n",feed.Select((e,i)=>(i+1)+"   "+e).Reverse().Take(2500));
            if(next)Info("Выберите игрока. В поле рядом с фильтром можно искать по имени, амплуа и клубу. После решений нажмите «Готов».");
        }
        void Presence()
        {
            if(State==null)return;
            people.Text=string.Join("      ",State.League.Seats.Select(x=>x.Name+"  ·  "+Team(x.Club)+
                (x.Ready?" ✓":" …")+(!hotseat&&!online.Contains(x.Name)?" (нет связи)":"")))+
                (State.League.Seats.Length<State.League.Capacity?"     Ждём ещё "+(State.League.Capacity-State.League.Seats.Length):"");
            if(HostNetwork!=null)people.Text+="\r\n"+HostNetwork.Summary;
        }
        void Info(string text,bool error=false) { notice.ForeColor=error?Color.Firebrick:Ink;notice.Text=text; }
        internal async void Fetch(Query q)
        {
            if(Busy || IsDisposed)return;
            Busy=true;poll.Stop();
            if(offline)retry.Enabled=diagnostics.Enabled=changeNetwork.Enabled=false;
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
                if(r.View!=null && (r.View.League.Schema!=Wire.Fields || r.View.League.Policy!=Wire.Visibility))
                    throw new InvalidOperationException("Разные версии представления клуба.");
                if(r.Lobby!=null)throw new InvalidOperationException("Участник не зарегистрирован.");
                bool recovered=offline;
                offline=false;recovery.Visible=false;pending=null;
                online=r.Online??new string[0];
                if(r.View!=null)Render(r.View);
                ResultClub23(q,r);
                if(recovered)Selected31();
                Presence();
                if(!r.Result.Ok || q.Kind=="act")
                {
                    Info((r.Result.Repeat?"Решение уже учтено. ":"")+r.Result.Text,!r.Result.Ok);
                    if(q.Kind=="quote" || q.Kind=="act" && (q.Command.Kind=="offer" || q.Command.Kind=="renew" ||
                        q.Command.Kind=="feedback" || q.Command.Kind=="package" || q.Command.Kind=="line"))
                        MessageBox.Show(this,r.Result.Text,"Ответ клуба",MessageBoxButtons.OK,
                            r.Result.Ok?MessageBoxIcon.Information:MessageBoxIcon.Warning);
                }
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
                else if(q.Kind=="compare")
                {
                    if(r.Comparison!=null) Compare31(q.Target,r.Comparison);
                }
                else if(q.Kind=="season")
                {
                    if(r.Year!=null) ShowTotals(r.Year);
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
                guestFailure?.Invoke(e);
                diagnostics.Visible=diagnose!=null;
                changeNetwork.Visible=rebind!=null;
                recovery.Visible=true;
                string problem=diagnose==null?e.Message:LanFault.Map(e).Message;
                Info("Пауза. "+problem+(pending==null?"":" При возврате сверим решение с хостом."),true);
            }
            finally
            {
                cardCallback23=null;
                Busy=false;
                if(!IsDisposed && !Disposing)
                {
                    UseWaitCursor=false;
                    retry.Enabled=diagnostics.Enabled=changeNetwork.Enabled=true;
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
            var o=Order.Make(State,kind,target);o.Option=k;o.Confirm=confirm;
            Fetch(new Query { Kind="act",Command=o });
        }
        void Skip()
        {
            if(Busy || offline)return;
            int n=(int)days.Value;
            var order=Order.Make(State,"skip");order.Option=n;order.Confirm=true;
            if(MessageBox.Show(this,"Хост переведёт дату на "+Date(State.League.Day+n)+
                ". Матчи будут рассчитаны, сроки заявок могут истечь. Готовность сбросится, пропуск попадёт в журнал. Продолжить?",
                "Принудительный переход",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                Fetch(new Query { Kind="act",Command=order });
        }
        void Offer() { Offer42(false); }
        void Offer42(bool discussion)
        {
            var p=Selected(roster) as PlayerRow;
            if(p==null || Busy || offline)return;
            if (discussion && p.Team!=State.Club) { Info("Выберите игрока своего клуба.",true); return; }
            var o=Order.Make(State,discussion?"role":p.Team==State.Club?"renew":"offer",p.Id);
            o.Seller=p.Team;o.Amount=(int)wage.Value;o.Years=(int)years.Value;o.Role=o.Option=role.SelectedIndex;
            o.Fee=p.Team<0 || p.Team==State.Club?0:(int)fee.Value;
            Fetch(new Query{Kind="card",Target=p.Id,Command=o});
        }
        void ConfirmOffer42(Order o,CardInfo cardInfo)
        {
            var p=Person23(o.Target);
            if (p==null || string.IsNullOrEmpty(cardInfo.Request)) { Info("Условия недоступны.",true); return; }
            string msg=p.Name+" · "+Hockey.Roles[o.Role]+"\r\n"+
                (o.Kind=="role" ? Career.RoleTerms42(p.Position,o.Role) : "Зарплата "+o.Amount+" млн ₽/сезон · "+o.Years+" г. · клубу "+o.Fee+" млн ₽")+
                "\r\n"+cardInfo.Request+"\r\nОтправить предложение?";
            if(MessageBox.Show(this,msg,"Переговоры",MessageBoxButtons.YesNo)==DialogResult.Yes)
            {
                o.Confirm=true;
                BeginInvoke(new Action(()=>Fetch(new Query { Kind="act",Command=o })));
            }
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
            Style(this,"Матч-центр",950,640);
            MinimumSize=new Size(660,470);
            var g=b.Game;
            var stats=TextArea();
            stats.Text=string.Join("\r\n\r\n",new[]{0,1}.Select(i=>Team(i==0?g.Home:g.Away)+"\r\n"+
                string.Join("\r\n",b.Squad.Where(x=>x.Side==i).OrderByDescending(x=>x.Goals+x.Assists)
                    .Select(x=>x.Name+"    "+(x.Goalie?x.Saves+" сейв.":x.Goals+" + "+x.Assists+"  ·  "+x.Shots+" бр.")+"    "+MatchPlayer.Clock(x.Ice)))));
            if(g.Replay)
            {
                stats.Dock=DockStyle.Right;stats.Width=280;
                Board.Game=b.ForBoard();
                Seek.Maximum=Board.Game.Playback321-1;
                Seek.ValueChanged+=(a,e)=>{ Board.Frame=Seek.Value;Board.Invalidate(); };
                var timer=new Timer { Interval=120 };
                var speed=Choice(new[]{"×1","×2","×4","×8"},76);
                timer.Tick+=(a,e)=>{ if(Seek.Value==Seek.Maximum)timer.Stop();else Seek.Value++; };
                Action pace=()=>timer.Interval=(Seek.Value>=Board.Game.FrameCount?2200:120)>>speed.SelectedIndex;
                speed.SelectedIndexChanged+=(a,e)=>pace();
                Seek.ValueChanged+=(a,e)=>pace();
                var play=Button("Пуск / пауза",()=>{if(Seek.Value==Seek.Maximum)Seek.Value=0;timer.Enabled=!timer.Enabled;},true);
                Controls.Add(Board);Controls.Add(stats);Controls.Add(Seek);
                var bar=Row(play,speed,Button("1-й период",()=>Seek.Value=0),
                    Button("2-й период",()=>Seek.Value=Math.Min(240,Seek.Maximum)),
                    Button("3-й период",()=>Seek.Value=Math.Min(480,Seek.Maximum)));
                if(Seek.Maximum>=Board.Game.FrameCount)
                    bar.Controls.Add(Button("Буллиты",()=>Seek.Value=Board.Game.FrameCount));
                Controls.Add(bar);
                Shown+=(a,e)=>timer.Start();FormClosed+=(a,e)=>timer.Dispose();
            }
            else Controls.Add(stats);
            Controls.Add(Banner(Date(g.Day)+"    "+Team(g.Home)+"    "+g.Goals+" : "+g.Against+"    "+Team(g.Away)+
                (g.Forfeit?"  ·  Технический результат":g.Replay?"":"  ·  Сводка")));
        }
    }
}
