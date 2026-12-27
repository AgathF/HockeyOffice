using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        void Bind23(ListView list)
        {
            list.MouseUp+=(s,e)=>{
                if(Busy || offline || State==null || e.Button!=MouseButtons.Right)return;
                var hit=list.HitTest(e.Location).Item;
                if(!(hit?.Tag is PlayerRow p))return;
                ShowMenu23(list,e.Location,p);
            };
            list.MouseDown+=(s,e)=>{
                if(e.Clicks!=2 || Busy || offline || State==null || e.Button!=MouseButtons.Left || list==team28.Grid)return;
                var hit=list.HitTest(e.Location);
                if(!(hit.Item?.Tag is PlayerRow p) ||
                    list.CheckBoxes && (hit.Location & ListViewHitTestLocations.StateImage)!=0)return;
                Inspect23(p);
            };
            list.KeyDown+=(s,e)=>{
                if(e.KeyCode==Keys.Apps || e.KeyData==(Keys.Shift|Keys.F10))
                { e.SuppressKeyPress=true; OpenMenu23(list); }
            };
        }
        void OpenMenu23(ListView list)
        {
            ForSelected23(list,p=>{
                var box=list.SelectedItems[0].Bounds;
                ShowMenu23(list,new Point(32,box.Bottom),p);
            });
        }
        void ShowMenu23(ListView list,Point at,PlayerRow p,Action before=null)
        {
            if(Busy || offline || State==null)return;
            var menu=Actions23(Person23(p.Id)??p,before);
            menu.Closed+=(s,e)=>{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));else menu.Dispose();};
            menu.Show(list,at);
        }

        internal ContextMenuStrip Actions23(PlayerRow p,Action before=null)
        {
            var state=State;
            var v=state.Sport;
            var menu=new ContextMenuStrip {ShowImageMargin=false,Font=Font};
            menu.Items.Add(new ToolStripLabel(p.Name+"   ·   "+p.Position){ForeColor=Mint,Padding=new Padding(8,5,8,5)});
            void Insert(ToolStripItemCollection items,string name,Action action)
            {
                items.Add(name,null,(s,e)=>{
                    if(Busy || offline || state.League.Version!=State.League.Version ||
                        state.Club!=State.Club || state.League.Room!=State.League.Room || state.Next!=State.Next)
                    {Info("Обновите меню игрока.",true);return;}
                    if(before==null)action();
                    else{before();BeginInvoke(action);}
                });
            }
            void Add(string name,Action action)=>Insert(menu.Items,name,action);
            Action<string,Action> Group(string label)
            {
                var item=new ToolStripMenuItem(label);
                return (caption,action)=>{
                    if(!item.HasDropDownItems)menu.Items.Add(item);
                    Insert(item.DropDownItems,caption,action);
                };
            }
            void Divider()=>menu.Items.Add(new ToolStripSeparator());
            var reserve=v.Reserve.FirstOrDefault(x=>x.Person.Id==p.Id);
            if(reserve?.Prospect==true)
            {
                Add("Выбрать новичка…",()=>ConfirmPlayer23(p,"Оформить выпуск в основу с выплатой наставникам? "+reserve.FirstOffer29,"draft"));
            }
            Add("Открыть профиль",()=>Inspect23(p));
            if(p.Actions.HasFlag(PlayerOptions231.Scout))
                Add(ManagerUi26.StarText(Star26(p)!=null),()=>ToggleStar26(p));
            if(!Nhl82.Is(state.Club) && (p.Age<=23 || p.Extra36))
                Add("Рынок молодёжи…",()=>Inspect23(p,card=>YouthDialog9(p,card)));
            Add("Статистика по сезонам",()=>Fetch(new Query{Kind="seasons51",Target=p.Id}));
            Add("Характеристики и сравнение",()=>Compare23(p));
            Divider();
            bool mine=p.Team==state.Club;
            bool nhl=Nhl82.Is(state.Club) && Nhl82.Is(p.Team);
            bool senior=state.League.Players.Any(x=>x.Id==p.Id);
            bool domestic=senior && !Nhl82.Is(state.Club) && !Nhl82.Is(p.Team) && state.Leagues24!=null &&
                !mine && p.Team>=0 && (p.Rights24 || state.Leagues24.Lower.Contains(p.Team) || state.Leagues24.Lower.Contains(state.Club));
            var growth=Group("Развитие и тренировки");
            var rosterActions=Group("Состав и трансферы");
            var talks=Group("Разговоры");
            if(mine && senior)
            {
                Add("Предложить продажу…",()=>Listing87(p,true));
                Add("Выставить на обмен…",()=>Listing87(p,false));
            }
            WaiverMenu87(p,Add);
            if(!mine && !string.IsNullOrEmpty(p.Block87))
                Add("Ограничения перехода",()=>Info(p.Block87));
            if(nhl)
            {
                if(mine)
                {
                    var row=state.Cap82?.Rows.FirstOrDefault(x=>x.Id==p.Id && (x.Active || x.Reserve));
                    if(row?.Active==true && !row.CanSend87)rosterActions("Почему недоступен перевод?",()=>Info(row.Waiver87));
                    else if(row!=null)rosterActions(row.Active?"В резерв НХЛ…":"В заявку НХЛ…",()=>{
                        if(DeskCommands231.Confirm(this,p.Name,row.Active?row.Waiver87:"Вызвать из резерва в заявку НХЛ?"))
                            Send23(Order.Make(state,"cap82",p.Id).With(arg:row.Active?"send":"recall"));
                    });
                    rosterActions("Заявка и ведомость НХЛ…",()=>OpenNhl82(false,p.Id));
                }
                if(senior && (mine || p.Block87==null))Add("Обмены НХЛ…",()=>OpenNhl82(true,p.Id));
                if(senior && !mine && p.Block87==null)Add("Почему только обмен?",()=>Info(
                    "Прямой денежный выкуп в НХЛ закрыт. В «Обменах НХЛ» выберите встречный договор."));
            }
            if(p.International36 && !mine)
            {
                var issue=InternationalIssue36(p);
                if(issue==null)Add(InternationalRow36(p).Caption36+"…",()=>Market82(p));
                else Add("Почему недоступны переговоры?",()=>MessageBox.Show(this,issue,p.Name));
            }
            if(domestic && p.Block87==null)Add(p.Rights24?"Приобрести права…":"Рынок лиг · покупка или пакет…",()=>LeagueDialog24(p));
            v.Own.TryGetValue(p.Id,out var own);
            void Open(string key)
            {
                switch(key)
                {
                    case "tactic": TacticDialog23(p);break;
                    case "number":
                        poll.Stop();
                        try
                        {
                            SportPresentation231.Number(this,p,state.League.Players.Where(x=>x.Team==state.Club &&
                                x.Id!=p.Id).Select(x=>x.Jersey),n=>Act("number",p.Id,n));
                        }
                        finally { if(!Busy && !IsDisposed && !offline && !hotseat)poll.Start(); }
                        break;
                    case "renew": case "offer": case "role": Negotiate23(p,key=="role");break;
                    case "praise": case "feedback": Feedback23(p,key=="praise"?0:2);break;
                    case "focus": Compare23(p);break;
                    case "mentor": Mentor23(p);break;
                    case "unmentor": ConfirmPlayer23(p,"Снять наставника · "+NameOf(own.Mentor)+"?","unmentor");break;
                    case "sell": Sell23(p);break;
                    case "release": Release23(p);break;
                    case "promote": ConfirmPlayer23(p,reserve?.Rights==true?
                        "Заключить первый договор при вызове? Зарплата "+p.Wage+" млн ₽ в год.":"Вернуть в основной состав?","promote");break;
                    case "package": PackageDialog23(p.Team,p.Id);break;
                    default:
                        DeskCommands231.PlayerAction(this,key,p.Name,p.Actions,(kind,flag)=>{
                            if(State==state)Act(kind,p.Id,0,flag);
                            else Info("Обновите меню игрока.",true);
                        });
                        break;
                }
            }
            void Market(string label,Action action)
            {
                if(!mine)Add(label,action);
                else if(!Nhl82.Is(state.Club) || !label.StartsWith("Расторгнуть"))rosterActions(label,action);
            }
            var options=domestic?p.Actions & ~(PlayerOptions231.Offer|PlayerOptions231.Swap):p.Actions;
            options&=~(PlayerOptions231.List|PlayerOptions231.Sell);
            SportPresentation231.Menu(options,Add,growth,Market,Open,talks);
            if(own!=null)
            {
                growth("Нагрузка на тренировках…",()=>{
                    var loadBox=Choice(Career.Loads418,245);loadBox.SelectedIndex=own.Intensity+1;
                    if(Edit23(p.Name,Stack23(Row(ClubUi.Label("Индивидуальная нагрузка"),loadBox)),"Назначить",560,190))
                        Act("intensity",p.Id,loadBox.SelectedIndex-1);
                });
                if(v.Farms.Length>0 && (p.Actions & PlayerOptions231.Farm)!=0)rosterActions("Перевести в фарм…",()=>Down23(p,own));
            }
            if(options.HasFlag(PlayerOptions231.Scout))
            {
                var last=v.Reports.Where(x=>x.Player==p.Id).OrderByDescending(x=>x.Due).FirstOrDefault();
                Add(last==null?"Назначить скаута…":last.Due>state.League.Day?"Задание до "+Date(last.Due):"Повторный анализ…",()=>Scout23(p));
                if(v.Reports.Any(x=>x.Player==p.Id && x.Due<=state.League.Day))Add("Отчёт и рекомендации",()=>Report23(p));
            }
            if(!mine)
            {
                if(p.International36)
                    Add("Запросить условия перехода",()=>MessageBox.Show(this,
                        InternationalIssue36(p)??InternationalRow36(p).Detail,p.Name));
                else Add("Запросить условия перехода",()=>Inspect23(p,card=>{
                    string reason=card.Request??(domestic?"Перейдите в раздел «Рынок лиг» для проверки условий.":
                        nhl && senior?"Условия действующего договора сохраняются при обмене.":
                        !senior?"У игрока нет доступного договора основной команды.":options.HasFlag(PlayerOptions231.Offer)?
                        "Предложение можно направить менеджеру клуба.":"Проверьте сроки регистрации, права на игрока и ограничения лиги.");
                    MessageBox.Show(this,string.Join(Environment.NewLine,new[]{card.CountryNote,card.Contract,reason,card.Talk}
                        .Where(x=>!String.IsNullOrEmpty(x))),p.Name);
                }));
                var existing=state.Offers.FirstOrDefault(b=>b.Buyer==state.Club && b.Player==p.Id && b.Take==null && b.Seller>=0);
                if(existing!=null && !existing.Counter)Add("Отозвать предложение",()=>Act("recall",existing.Id));
            }
            return menu;
        }

        void ConfirmPlayer23(PlayerRow p,string question,string kind,int k=0,bool flag=false)
        {
            var o=Order.Make(State,kind,p.Id);o.Option=k;o.Confirm=flag;
            if(MessageBox.Show(this,question,p.Name,MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)==DialogResult.Yes)Send23(o);
        }

        void Down23(PlayerRow p,PersonalPlayer23 own)
        {
            var v=State.Sport;
            var farms=Choice(v.Destinations,336);
            var rehab=new CheckBox{Text="На 21 день после травмы",Visible=own.Rehab,AutoSize=true};
            if(Edit23(p.Name,Stack23(Row(ClubUi.Label("Партнёр ВХЛ"),farms),Row(rehab),
                Row(ClubUi.Label(own.Direct?"Прямой перевод. Зарплата остаётся в бюджете.":
                "48 ч без отзыва. Договор перейдёт без компенсации. Если заявок нет, игрок уйдёт в фарм."))),
                "Перевести",660,240))
                Act(rehab.Checked?"rehab":"down",p.Id,v.Farms[farms.SelectedIndex]);
        }

        void Mentor23(PlayerRow pupil)
        {
            var reviewed=State;
            if(!reviewed.Sport.Own.TryGetValue(pupil.Id,out var own))return;
            var peers=own.MentorOptions344.Select(Person23).Where(p=>p!=null && p.Team==reviewed.Club).ToArray();
            if(peers.Length==0){Info("Нет доступного наставника старше минимум на восемь лет и без конфликта с игроком.",true);return;}
            var pick=Choice(peers.Select(p=>p.Name+" · "+p.Position+" · "+p.Age),430);
            if(Edit23("Наставник · "+pupil.Name,Stack23(Row(pick),Row(ClubUi.Label("До 23 лет включительно. Учитываются отношения в команде."))),
                "Связать пару",570,210))
            {
                var o=Order.Make(reviewed,"mentor",pupil.Id);o.Arg=peers[pick.SelectedIndex].Id;Send23(o);
            }
        }

        void Feedback23(PlayerRow p,int selected=0)=>Inspect23(p,card=>{
            var topic=Choice(DeskCommands231.Feedback,270);
            topic.SelectedIndex=selected;
            var text=TextArea();text.Text=card.Health23+"\r\n"+card.Form23+"\r\n\r\n"+card.Relations23;
            var panel=new Panel();panel.Controls.Add(text);panel.Controls.Add(Row(topic));
            if(Edit23("Разговор · "+p.Name,panel,"Поговорить",650,430))
                Act("feedback",p.Id,topic.SelectedIndex);
        });

        void Report23(PlayerRow p)=>Inspect23(p,card=>{
            var sheet=new ProfileSheetV2();
            var lines=card.Reports23??new[]{"Состояние",card.Scout??"Готового отчёта пока нет.","Мнение тренера",card.Opinion23};
            sheet.Present(Enumerable.Range(0,lines.Length/2).Select(i=>new ProfileSheetV2.Section(lines[2*i],lines[2*i+1])));
            bool foreign=p.Team!=State.Club;
            if(Edit23("Отчёт · "+p.Name,sheet,foreign?"Назначить скаута":"Сравнить",830,620))
            {if(foreign)Scout23(p);else Compare23(p);}
        });
    }
}
