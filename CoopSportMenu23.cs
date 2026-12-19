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
                if(e.Button!=MouseButtons.Right)return;
                var hit=list.HitTest(e.Location).Item;
                if(hit?.Tag is PlayerRow p)ShowMenu23(list,e.Location,p);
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
        void ShowMenu23(ListView list,Point at,PlayerRow p)
        {
            if(Busy || offline || State==null)return;
            var menu=Actions23(p);
            menu.Closed+=(s,e)=>{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));else menu.Dispose();};
            menu.Show(list,at);
        }

        internal ContextMenuStrip Actions23(PlayerRow p)
        {
            var state=State;
            var v=state.Sport;
            var menu=new ContextMenuStrip {ShowImageMargin=false,Font=Font};
            menu.Items.Add(new ToolStripLabel(p.Name+"   ·   "+p.Position){ForeColor=Mint,Padding=new Padding(8,5,8,5)});
            void Add(string name,Action action)
            {
                menu.Items.Add(name,null,(s,e)=>{
                    if(Busy || offline || state!=State){Info("Обновите меню игрока.",true);return;}
                    action();
                });
            }
            void Divider()=>menu.Items.Add(new ToolStripSeparator());
            var reserve=v.Reserve.FirstOrDefault(x=>x.Person.Id==p.Id);
            if(reserve?.Prospect==true)
            {
                Add("Выбрать новичка…",()=>ConfirmPlayer23(p,"Подписать новичка на два сезона за 3 млн ₽ в год?","draft"));
                return menu;
            }
            if(reserve!=null && p.Team!=state.Club)
            {
                Add(reserve.Claimed?"Отозвать заявку":"Забрать с отказов…",()=>ConfirmPlayer23(p,
                    reserve.Claimed?"Отозвать заявку?":"Заявиться на действующий договор игрока?","claim",0,!reserve.Claimed));
                return menu;
            }
            Add("Открыть профиль",()=>Inspect23(p));
            Add("Статистика по сезонам",()=>Fetch(new Query{Kind="seasons51",Target=p.Id}));
            Add("Характеристики и сравнение",()=>Compare23(p));
            if(Nhl82.Is(state.Club) && Nhl82.Is(p.Team))
            {
                if(p.Team==state.Club)Add("Заявка и ведомость НХЛ…",()=>OpenNhl82(false));
                Add("Обмены НХЛ…",()=>OpenNhl82(true));
            }
            if(!Nhl82.Is(state.Club) && !Nhl82.Is(p.Team) && state.Leagues24!=null && p.Team!=state.Club && p.Team>=0 && (p.Rights24 || state.Leagues24.Lower.Contains(p.Team) || state.Leagues24.Lower.Contains(state.Club)))
                Add(p.Rights24?"Приобрести права…":"Рынок лиг · покупка или пакет…",()=>LeagueDialog24(p));
            Divider();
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
                    case "promote": ConfirmPlayer23(p,reserve.Rights?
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
                if(!Nhl82.Is(state.Club) || !label.StartsWith("Расторгнуть"))Add(label,action);
            }
            SportPresentation231.Menu(p.Actions,Add,Add,Market,Open);
            if(own!=null)
            {
                Add("Нагрузка на тренировках…",()=>{
                    var loadBox=Choice(Career.Loads418,245);loadBox.SelectedIndex=own.Intensity+1;
                    if(Edit23(p.Name,Stack23(Row(ClubUi.Label("Индивидуальная нагрузка"),loadBox)),"Назначить",560,190))
                        Act("intensity",p.Id,loadBox.SelectedIndex-1);
                });
                if(v.Farms.Length>0 && (p.Actions & PlayerOptions231.Farm)!=0)Add("Перевести в фарм…",()=>Down23(p,own));
            }
            else if(reserve==null)
            {
                Add("Назначить скаута…",()=>Scout23(p));
                Add("Отчёт и рекомендации",()=>Report23(p));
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
                "При обычном переводе другие клубы могут забрать игрока с отказов за 48 часов."))),
                "Перевести",660,240))
                Act(rehab.Checked?"rehab":"down",p.Id,v.Farms[farms.SelectedIndex]);
        }

        void Mentor23(PlayerRow pupil)
        {
            var peers=State.League.Players.Where(p=>p.Team==State.Club && p.Age>=pupil.Age+8 &&
                !State.Sport.Own.Values.Any(x=>x.Mentor==p.Id)).OrderByDescending(x=>x.Age).ToArray();
            if(peers.Length==0){Info("Нет свободного наставника старше на восемь лет.",true);return;}
            var pick=Choice(peers.Select(p=>p.Name+" · "+p.Position+" · "+p.Age),430);
            if(Edit23("Наставник · "+pupil.Name,Stack23(Row(pick),Row(ClubUi.Label("До 23 лет включительно. Учитываются отношения в команде."))),
                "Связать пару",570,210))
            {
                var o=Order.Make(State,"mentor",pupil.Id);o.Arg=peers[pick.SelectedIndex].Id;Send23(o);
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

        void Scout23(PlayerRow p)=>Inspect23(p,card=>{
            if(card.Plans==null)return;
            var pick=Choice(State.Scouts,370);
            pick.SelectedIndex=Math.Max(0,Tabs.SelectedTab==scouts23.Parent?.Parent?.Parent?
                scoutChoice23.SelectedIndex:scout.SelectedIndex);
            var info=TextArea();
            void ShowPlan()
            {
                info.Text=card.Plans[pick.SelectedIndex]+"\r\n\r\n"+String.Join("\r\n\r\n",card.Plans)+
                    "\r\n\r\n"+card.Scout+"\r\n"+card.Opinion23;
            }
            pick.SelectedIndexChanged+=(s,e)=>ShowPlan();ShowPlan();
            bool hire=false;
            var panel=new Panel();panel.Controls.Add(info);
            panel.Controls.Add(Row(pick,ClubUi.Button("Нанять",()=>{hire=true;panel.FindForm().DialogResult=DialogResult.OK;})));
            if(Edit23("Скаутинг · "+p.Name,panel,"Дать задание",710,435))
            {
                scoutChoice23.SelectedIndex=scout.SelectedIndex=pick.SelectedIndex;
                Act(hire?"hire":"scout",hire?null:p.Id,pick.SelectedIndex);
            }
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
