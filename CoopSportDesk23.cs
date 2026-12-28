using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        partial void ClubPages23();
        partial void ClubRender23(Overview v);
        Action<CardInfo> cardCallback23;
        readonly ListView lines23=Table("Сочетание|120","Игрок|200","Задача|140","ББ|135","БМ|135","По договору|120","Интенсивность|140"),
            reserve23=Table("Раздел|215","Игрок|220","Амплуа|135","Возраст|85","Рейт.|70","Клуб|174","Условия|185"),
            scouts23=Table("Хоккеист|210","Клуб|168","Амплуа|130","Лет|58","Рейт.|64","Скаут|154","Готовность|175","Интервал|94");
        readonly ComboBox scope23=Choice(new[]{"Наблюдение","В работе","Отчёты","Все игроки","Свободные агенты","Очередь","Совет штаба","Рынок молодёжи","★ Избранные","Изменения"},172),
            position23=Choice(new[]{"Любое амплуа","Нападающий","Защитник","Вратарь"},154),
            pool23=Choice(new[]{"Все","Фарм","МХЛ","Отказы","Выбор новичка"},162);
        readonly TextBox find23=Field(190,65), scoutText23=TextArea();
        readonly NumericUpDown min23=Number(0,99,0), maxAge23=Number(16,99,99);
        readonly Label agreement23=ClubUi.Label("");
        readonly Label reserveNote82=ClubUi.Label("");
        readonly Label scoutSummary36=ClubUi.Label("",10,true);

        void SportPages23()
        {
            var lines=Page("Звенья");
            lines.Controls.Add(lines23);
            lines.Controls.Add(agreement23.DockTop());
            lines.Controls.Add(Row(Button("Задача игрока",()=>ForSelected23(lines23,TacticDialog23),true),
                Button("Предложить тройку",()=>Line23(false)),Button("Предложить пару",()=>Line23(true)),
                Button("Спецбригады",Units23),Button("Вернуть тренеру",Reset23),Button("Контрольный матч",()=>{
                    if(Nhl82.Is(State.Club))Info("Предсезонные матчи назначены. Расписание открывается в разделе «НХЛ».");
                    else Friendly23();
            })));
            var reserve=Page("Резерв");
            reserve.Controls.Add(reserve23);
            reserve.Controls.Add(Row(pool23,Button("Действия ▾",()=>OpenMenu23(reserve23),true),reserveNote82));
            pool23.SelectedIndexChanged+=(s,e)=>DrawReserve23();
            var hub=Page("Скаутинг");
            var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,Height=440,SplitterDistance=315};
            split.Panel1.Controls.Add(scouts23);split.Panel2.Controls.Add(scoutText23);
            hub.Controls.Add(split);
            hub.Controls.Add(Row(Button("Скаутский отдел",ShowDepartment9),Button("Штат и рынок",()=>Office36()),
                Button("Дать задание",()=>ForSelected23(scouts23,Scout23),true),
                Button("Отчёт",()=>ForSelected23(scouts23,Report23)),Button("Сравнить",()=>ForSelected23(scouts23,Compare23)),
                Button("Наблюдение ±",()=>ForSelected23(scouts23,Watch23)),scoutSummary36));
            hub.Controls.Add(Row(Button("Найти игроков",()=>Search428(),true),Button("★ Избранное ±",()=>ForSelected23(scouts23,ToggleStar26)),
                Button("Уведомления…",()=>ForSelected23(scouts23,Options26)),
                Button("Прочитано",()=>ForSelected23(scouts23,ReadStar26))));
            hub.Controls.Add(Row(scope23,find23,position23,ClubUi.Label("Рейтинг от"),min23,ClubUi.Label("Лет до"),maxAge23));
            foreach(var box in new[]{scope23,position23})box.SelectedIndexChanged+=(s,e)=>DrawScout23();
            find23.TextChanged+=(s,e)=>DrawScout23();
            min23.ValueChanged+=(s,e)=>DrawScout23();maxAge23.ValueChanged+=(s,e)=>DrawScout23();
            scouts23.SelectedIndexChanged+=(s,e)=>ScoutText23();
            scope23.SelectedIndex=3;
            bids.DoubleClick+=(s,e)=>BidDetails23();
            foreach(var list in new[]{roster,lines23,reserve23,scouts23})Bind23(list);
        }

        string Status23(PlayerRow p)
        {
            if(p.Back>State.League.Day)return "До "+Date(p.Back);
            if(p.Rights24)return "Спортивные права";
            if(p.LoanTo24>=0)return "Командирован · "+Team(p.LoanTo24);
            if(p.Listed)return Career.MarketTag19(p.ForSale87,State.League.Seats.Any(s=>s.Club==p.Team),Nhl82.Is(p.Team));
            if(p.Id==State.Goalie)return "Стартовый";
            if(State.Sport.Own.TryGetValue(p.Id,out var own) && own.Unhappy)return "Недоволен";
            return State.Sport.Watched.Contains(p.Id)?"Наблюдение":"";
        }

        void RenderSport23()
        {
            var v=State.Sport;
            var rows=new List<ListViewItem>();
            foreach(var p in State.League.Players.Where(x=>v.Own.ContainsKey(x.Id)))
            {
                var info=v.Own[p.Id];
                int f=Array.IndexOf(v.Forwards,p.Id),d=Array.IndexOf(v.Defenders,p.Id),g=Array.IndexOf(v.Keepers,p.Id);
                string unit=f>=0?"Тройка "+(f/3+1):d>=0?"Пара "+(d/2+1):g>=0?"Вратарь "+(g+1):"Вне заявки";
                string Task(int i)=>info.Tasks[i]==null ? info.Selection[i]??"—" : "• "+Tactic42.Find(p.Position,info.Tasks[i])?.Title;
                rows.Add(Item(p,unit,p.Name,Task(0),Task(1),Task(2),info.Role??"—",Career.Loads418[info.Intensity+1]));
            }
            Fill(lines23,rows.OrderBy(r=>{
                string id=((PlayerRow)r.Tag).Id;
                int index=Array.IndexOf(v.Forwards.Concat(v.Defenders).Concat(v.Keepers).ToArray(),id);
                return index<0?100:index;
            }),x=>((PlayerRow)x).Id);
            agreement23.MaximumSize=new Size(Math.Max(500,Width-110),0);
            agreement23.Text=String.Join("\r\n",v.Agreements.Where(x=>!String.IsNullOrEmpty(x))
                .DefaultIfEmpty("Тренер определяет состав. Точка отмечает вашу задачу. Прочерк означает, что игрок вне сочетания."));
            scoutSummary36.Text="Штат "+State.Staff36.Count(x=>x.Hired)+"/"+ScoutProfile.Limit36+"   ·   в работе "+
                v.Reports.Count(r=>r.Started<=State.League.Day && r.Due>State.League.Day)+
                "   ·   в очереди "+v.Reports.Count(r=>r.Started>State.League.Day);
            DrawReserve23();DrawScout23();
        }

        void DrawReserve23()
        {
            if(State==null)return;
            bool nhl=Nhl82.Is(State.Club);
            pool23.Visible=!nhl;
            reserveNote82.Text=nhl?"Вызов из резерва доступен в разделе «НХЛ» → «Заявка и ведомость».":
                "Отправка в фарм доступна по ПКМ на игроке основы.";
            int k=pool23.SelectedIndex;
            Fill(reserve23,State.Sport.Reserve.Where(r=>k<=0 || (k==1?!r.Youth && r.Until==0:
                k==2?r.Youth:k==3?r.Until>0:r.Prospect)).Select(r=>{
                var p=r.Person;
                return Item(p,r.Group,p.Name,p.Position,p.Age,Rating82(p),r.Prospect?"Школа":Team(p.Team),
                    r.Claimed?"Заявка подана":r.Rights?"Права клуба":
                    nhl?"Ведомость НХЛ":p.Wage>0?Pay29.Text(p.Wage,p.Cut29)+" млн ₽":"—");
            }),x=>((PlayerRow)x).Id);
        }

        void DrawScout23()
        {
            if(State==null)return;
            int k=scope23.SelectedIndex;
            var v=State.Sport;
            var rows=new List<ListViewItem>();
            var reports=v.Reports.GroupBy(r=>r.Player).ToDictionary(g=>g.Key,g=>g.OrderByDescending(r=>r.Due).ToArray());
            var advice=v.Advice86??Array.Empty<StaffLead86>();
            foreach(var p in People23().Where(p=>p.Rating>=min23.Value && p.Age<=maxAge23.Value &&
                (position23.SelectedIndex<1 || p.Position==position23.Text) &&
                (p.Name+" "+(p.Group36??Team(p.Team))).IndexOf(find23.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0))
            {
                reports.TryGetValue(p.Id,out var items);
                var r=items?.FirstOrDefault(x=>k==1?x.Started<=State.League.Day && x.Due>State.League.Day:
                    k==5?x.Started>State.League.Day:k!=2 || x.Due<=State.League.Day);
                if(k==7 && p.Age>23 || k==6 && !advice.Any(x=>x.Id==p.Id) || k==0 && !v.Watched.Contains(p.Id) || (k==1 || k==2 || k==5) && r==null ||
                    k==4 && (p.Team>=0 || !p.Actions.HasFlag(PlayerOptions231.Free)))continue;
                var star=Star26(p);
                if(k==8 && star==null || k==9 && star?.Unread!=true)continue;
                rows.Add(Item(p,(star==null?"":star.Unread?"★ ● ":"★ ")+p.Name,p.Group36??Team(p.Team),p.Position,p.Age,Rating82(p),r?.Author??"—",r==null?"Не изучен":
                    r.Started>State.League.Day?"Очередь · "+Date(r.Started):
                    r.Due>State.League.Day?"К "+Date(r.Due):Date(r.Due),r==null?"—":r.Width.ToString()));
            }
            Fill(scouts23,k==1 || k==5?rows.OrderBy(x=>reports[((PlayerRow)x.Tag).Id][0].Due):
                k==6?rows.OrderBy(x=>Array.FindIndex(advice,a=>a.Id==((PlayerRow)x.Tag).Id)):
                rows.OrderByDescending(x=>((PlayerRow)x.Tag).Rating),x=>((PlayerRow)x).Id);
            ScoutText23();
        }

        void ScoutText23()
        {
            var p=Selected(scouts23) as PlayerRow;
            if(scope23.SelectedIndex==7)
            {
                scoutText23.Text="До 23 лет · ПКМ → Рынок молодёжи. Условия перехода, договор и вызов проверит офис клуба.";
                return;
            }
            if(scope23.SelectedIndex==6)
            {
                var suggestion=State.Sport.Advice86?.FirstOrDefault(x=>x.Id==p?.Id);
                scoutText23.Text=suggestion==null?"Нет подходящих вариантов. Снимите фильтры или откройте «Все игроки».":
                    suggestion.Text+"\r\nПКМ — профиль, скаутинг и доступные действия.";
                return;
            }
            if(p==null){scoutText23.Text="Выберите «Все игроки» для поиска игроков. ПКМ открывает действия.";return;}
            var star=Star26(p);
            scoutText23.Text=(star==null?"":star.Info+"\r\n"+(star.Last==null?"":star.Last+"\r\n"))+
                String.Join("\r\n",State.Sport.Reports.Where(x=>x.Player==p.Id).OrderByDescending(x=>x.Due)
                .Select(x=>(x.Started>State.League.Day?"В очереди":x.Due>State.League.Day?"В работе":"Готов")+
                    (x.Deep?" · углублённый":" · обычный")+" · "+x.Author+" · "+Date(x.Started)+" — "+Date(x.Due)+" · "+x.Summary)
                .DefaultIfEmpty("Заданий пока нет. Нажмите «Дать задание», чтобы сравнить сроки и точность."));
        }

        IEnumerable<PlayerRow> People23() => State.League.Players.Concat(State.Sport.Additional36);
        PlayerRow Person23(string id) => People23().FirstOrDefault(p=>p.Id==id);
        void ForSelected23(ListView list,Action<PlayerRow> action)
        {
            if(Busy || offline || State==null)return;
            var p=Selected(list) as PlayerRow;
            if(p!=null)action(p);else Info("Выберите игрока.",true);
        }

        void Inspect23(PlayerRow p,Action<CardInfo> show=null)
        {
            if(Busy || offline)return;
            cardCallback23=show;
            Fetch(new Query{Kind="card",Target=p.Id});
        }
        void Compare23(PlayerRow p)=>Fetch(new Query{Kind="compare",Target=p.Id});
        void Watch23(PlayerRow p)
        {
            if(!p.Actions.HasFlag(PlayerOptions231.Scout) && !State.Sport.Watched.Contains(p.Id)){Info("Игрок недоступен для наблюдения.");return;}
            Act("watch",p.Id,0,!State.Sport.Watched.Contains(p.Id));
        }
        void Send23(Order o)=>Fetch(DeskCommands231.Request(o));
        void Quote23(Order o)=>Preview231(o);
        void ConfirmQuote23(Order o,Response r)
        {
            if(MessageBox.Show(this,r.Preview+"\r\n\r\nПодтвердить решение?","Условия сделки",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            if(o.Kind=="sell")o.Fee=r.Sale23;
            o.Confirm=true;
            BeginInvoke(new Action(()=>Send23(o)));
        }

        // Pin the reviewed state while a modal editor is open. The server checks its revision again.
        bool Edit23(string title,Control content,string accept="Применить",int w=620,int h=330,Func<bool> valid=null)
        {
            if(Busy || offline)return false;
            poll.Stop();
            try { return Editor24(this,title,content,accept,w,h,valid); }
            finally { if(!IsDisposed && !offline && !hotseat)poll.Start(); }
        }
        static bool Editor24(Form owner,string title,Control content,string accept,int w,int h,Func<bool> valid,Action<Form> local=null)
        {
            var f=new Editor14();
            Style(f,title,w,h);
            f.MinimumSize=new Size(435,235); f.Padding=new Padding(8);
            f.AutoScroll=true;
            f.Size=new Size(Math.Min(f.Width,Screen.FromControl(owner).WorkingArea.Width),
                Math.Min(f.Height,Screen.FromControl(owner).WorkingArea.Height));
            var ok=ClubUi.Button(accept,()=>{
                if(valid==null || valid())f.Accept14();
                else Desk14.Note(f,"Проверьте выбор игроков и заполните все места.","Состав");
            },true);
            var close=ClubUi.Button("Закрыть",f.Cancel14);
            var bar=Row(ok,close);bar.Dock=DockStyle.Bottom;
            content.Dock=DockStyle.Fill;
            f.Controls.Add(content);f.Controls.Add(bar);
            f.CancelButton=close;
            if(local!=null)
            {
                f.Accepted14=()=>local(f);
                Desk14.Open(owner,f);
                return false;
            }
            using(f)
            {
                var accepted=f.ShowDialog(owner)==DialogResult.OK;
                f.Controls.Remove(content);
                owner.BeginInvoke(new Action(content.Dispose));
                return accepted;
            }
        }
        static Panel Stack23(params Control[] rows)
        {
            var panel=new Panel{AutoScroll=true};
            foreach(var row in rows.Reverse()){row.Dock=DockStyle.Top;panel.Controls.Add(row);}
            return panel;
        }
        void Reply23()
        {
            var mail=Selected(inbox) as Letter;
            if(mail?.Choices==null || mail.Choices.Length==0){Info("Выберите действующее обращение игрока.",true);return;}
            if(mail.Staff64){Consult64(mail);return;}
            var options=Choice(mail.Choices,370);
            var text=TextArea();text.Text=mail.Body;
            var panel=new Panel();panel.Controls.Add(text);panel.Controls.Add(Row(options));
            if(Edit23(mail.Subject,panel,"Ответить") && (options.Text!="Отстранить главного тренера" ||
                MessageBox.Show(this,"Расторгнуть договор главного тренера?","Подтвердите",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes))
                Act("reply",mail.Key23,options.SelectedIndex);
        }
    }
}
