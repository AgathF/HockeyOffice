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
        void TacticDialog23(PlayerRow p)=>Inspect23(p,card=>{
            if(card.Suggestions==null || !State.Sport.Own.TryGetValue(p.Id,out var own))return;
            var phase=Choice(new[]{"Равные составы","Большинство","Меньшинство"},192);
            var choices=Tactic42.For(p.Position);
            var task=Choice(new[]{"Выбирает тренер"}.Concat(choices.Select(t=>t.Title)),265);
            var detail=TextArea();
            void Describe()
            {
                int i=phase.SelectedIndex;
                var r=task.SelectedIndex<=0?null:choices[task.SelectedIndex-1];
                var band=r==null?"":Visible31.Display(Visible31.RoleBand(card,r.Grade));
                detail.Text=card.Suggestions[i]+"\r\n\r\n"+(r==null?"Штаб подберёт задачу под сочетание.":
                    r.Name+"  ·  "+band+"  ·  нагрузка "+r.LoadText+"\r\n"+r.Task+"\r\n\r\n"+r.Cost+"\r\n"+r.Link)+
                    "\r\n\r\nРоль по контракту · "+(own.Role??"не согласована")+
                    ". Задание не гарантирует место в заявке и игровое время.";
            }
            void Switch()
            {
                task.SelectedIndex=Array.FindIndex(choices,x=>x.Key==own.Tasks[phase.SelectedIndex])+1;
                Describe();
            }
            task.SelectedIndexChanged+=(s,e)=>Describe();
            phase.SelectedIndexChanged+=(s,e)=>Switch();Switch();
            var panel=new Panel();panel.Controls.Add(detail);panel.Controls.Add(Row(phase,task));
            if(!Edit23("Тактика · "+p.Name,panel,"Сохранить для этой ситуации",710,422))return;
            var o=Order.Make(State,"tactic",p.Id);o.Option=phase.SelectedIndex;
            o.Arg=task.SelectedIndex>0?choices[task.SelectedIndex-1].Key:null; Send23(o);
        });

        void Line23(bool defence)
        {
            var v=State.Sport;
            var current=defence?v.Defenders:v.Forwards;
            int width=defence?2:3;
            var people=State.League.Players.Where(p=>p.Plays24(State.Club) && p.Back<=State.League.Day &&
                p.Position==(defence?"Защитник":"Нападающий")).OrderByDescending(p=>p.Rating).ToArray();
            var n=Choice(Enumerable.Range(1,defence?3:4).Select(k=>Career.CombinationName(defence,k)));
            var picks=Enumerable.Range(0,width).Select(i=>Choice(people.Select(p=>p.Name+"  ·  "+Rating82(p)),310)).ToArray();
            void SelectLine()
            {
                for(int i=0;i<width;i++)
                {
                    string id=current.ElementAtOrDefault(n.SelectedIndex*width+i);
                    picks[i].SelectedIndex=Array.FindIndex(people,p=>p.Id==id);
                }
            }
            n.SelectedIndexChanged+=(s,e)=>SelectLine();SelectLine();
            var rows=new List<Control>{Row(n,ClubUi.Label("Итоговое решение принимает тренер."))};
            for(int i=0;i<width;i++)rows.Add(Row(ClubUi.Label(Skills31.Slots[defence?i+3:i]),picks[i]));
            rows.Add(Row(ClubUi.Label(v.Agreements[defence?1:0])));
            if(!Edit23("Сочетание на семь дней",Stack23(rows.ToArray()),"Предложить тренеру",660,370,
                ()=>picks.All(box=>box.SelectedIndex>=0) && picks.Select(box=>box.SelectedIndex).Distinct().Count()==width))return;
            Send23(Order.Make(State,"line").Pair(defence,n.SelectedIndex+1,
                picks.Select(box=>people[box.SelectedIndex].Id).ToArray()));
        }

        void Reset23()
        {
            var which=Choice(new[]{"Согласованная тройка","Согласованная пара","Все спецбригады"},280);
            if(!Edit23("Вернуть подбор тренеру",Stack23(Row(which)),"Вернуть",475,160))return;
            if(which.SelectedIndex==2)Act("autoUnits");else Act("unline",null,which.SelectedIndex);
        }

        void Friendly23()
        {
            var playing=State.Sport.Friendly;
            if(playing==null){Info("На сегодня уже есть матч по календарю.",true);return;}
            var squad=State.League.Players.Where(p=>p.Team==State.Club && p.Back<=State.League.Day).OrderBy(p=>p.Name).ToArray();
            var players=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true};
            foreach(var p in squad)players.Items.Add(p.Name,playing.Contains(p.Id));
            var panel=new Panel();
            panel.Controls.Add(players);
            panel.Controls.Add(Row(ClubUi.Label("Отметьте выходивших на лёд. На одну дату доступен один протокол.")));
            var o=Order.Make(State,"friendly");o.Confirm=true;
            if(Edit23("Контрольный матч · "+Date(State.League.Day),panel,"Сохранить",665,460,()=>{
                o.Take=players.CheckedIndices.Count==0?null:players.CheckedIndices.Cast<int>().Select(i=>squad[i].Id).ToArray();
                return true;
            }))Send23(o);
        }

        void Units23()
        {
            var v=State.Sport;
            var tabs=new TabControl{Dock=DockStyle.Fill};
            var ids=v.Units.ToArray();
            var shapes=v.Shapes.ToCharArray();
            var pins=v.Pins.ToCharArray();
            for(int i=0;i<4;i++)
            {
                int group=i,start=i==0?0:i==1?5:i==2?10:14;
                bool power=group<2;
                var page=new TabPage(Brigade418.Title(i)){AutoScroll=true,BackColor=Paper};
                var scheme=Choice(power?new[]{"1–3–1 · 4+1","Перегруз · 4+1","1–3–1 · 3+2","Перегруз · 3+2"}:
                    new[]{"Квадрат","Ромб"},225);
                scheme.SelectedIndex=(shapes[group]-'0')&(power?3:1);
                var fields=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
                void FillGroup()
                {
                    while(fields.Controls.Count>0)fields.Controls[0].Dispose();
                    int flags=scheme.SelectedIndex;
                    shapes[group]=(char)('0'+flags);
                    var template=new Brigade418{Ids=new string[power?5:4],TwoBack=!power || (flags&2)!=0,Alternate=(flags&1)!=0};
                    var rows=new List<Control>();
                    for(int j=0;j<template.Ids.Length;j++)
                    {
                        int slot=start+j;
                        var pool=template.Back(j)?v.Defenders:v.Forwards;
                        var choose=Choice(pool.Select(id=>NameOf(id)+"   ·   "+(Tactic42.Find(Person23(id).Position,
                            v.Own[id].Tasks[power?1:2])?.Title??"тренер")),380);
                        choose.SelectedIndex=Array.IndexOf(pool,ids[slot]);
                        if(choose.SelectedIndex<0)ids[slot]=null;
                        choose.SelectedIndexChanged+=(s,e)=>ids[slot]=choose.SelectedIndex>=0?pool[choose.SelectedIndex]:null;
                        var label=ClubUi.Label(template.Role(j));label.MinimumSize=new Size(152,22);
                    var pin=new CheckBox{Text="Закрепить",Checked=pins[slot]=='1',AutoSize=true};
                    pin.CheckedChanged+=(s,e)=>pins[slot]=pin.Checked?'1':'0';
                    rows.Add(Row(label,choose,pin));
                    }
                    var body=Stack23(rows.ToArray());body.Dock=DockStyle.Fill;fields.Controls.Add(body);
                }
                scheme.SelectedIndexChanged+=(s,e)=>FillGroup();FillGroup();
                page.Controls.Add(fields);page.Controls.Add(Row(ClubUi.Label("Схема"),scheme));
                tabs.TabPages.Add(page);
            }
            if(!Edit23("Большинство и меньшинство",tabs,"Передать штабу четыре состава",710,475,
                ()=>ids.All(x=>!String.IsNullOrEmpty(x))))return;
            var o=Order.Make(State,"units");o.Arg=new string(shapes);o.Ref23=new string(pins);o.Take=ids;Send23(o);
        }
    }
}
