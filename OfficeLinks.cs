using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        static string FoldName(string s){return s.ToLowerInvariant().Replace('ё','е');}
        void PlaceLinkedText(Control parent,LinkLabel label,int x,int y,int w,int h){
            var scroll=new Panel{AutoScroll=true};Place(parent,scroll,x,y,w,h);
            label.AutoSize=true;label.UseMnemonic=false;label.LinkColor=blue;
            label.MaximumSize=new Size(w-20,0);scroll.Controls.Add(label);
            scroll.SizeChanged+=(s,e)=>label.MaximumSize=new Size(Math.Max(80,scroll.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-3),0);
            label.LinkClicked+=(s,e)=>OpenEntity(label.FindForm(),e.Link.LinkData);
        }
        void SetLinkedText(LinkLabel label,string value,bool linkEntities=true,ClubMessage message=null){
            var participants=message==null?new Player[0]:new[]{message.PlayerId,message.OfferedId}
                .Where(id=>!string.IsNullOrEmpty(id)).Distinct().Select(id=>game.Players.Find(x=>x.Id==id)).Where(p=>p!=null).ToArray();
            foreach(var p in participants)if(!FoldName(value).Contains(FoldName(p.Name)))value+="\r\nУчастник · "+p.Name;
            label.Links.Clear();label.Text=value;
            if(game==null || !linkEntities)return;
            string text=FoldName(value);
            var hits=new List<Tuple<int,int,object>>();
            Action<string,object> add=(name,target)=>{
                if(string.IsNullOrWhiteSpace(name))return;string key=FoldName(name);
                for(int at=0;(at=text.IndexOf(key,at,StringComparison.Ordinal))>=0;at+=key.Length){
                    int end=at+key.Length;
                    if((at==0||!char.IsLetterOrDigit(text[at-1]))&&(end==text.Length||!char.IsLetterOrDigit(text[end])))
                        hits.Add(Tuple.Create(at,key.Length,target));
                }
            };
            foreach(var p in participants)add(p.Name,p);
            foreach(var coach in game.Graduates.Where(x=>x.ReadyYear<=game.SeasonYear))add(coach.Name,coach);
            foreach(var p in game.Players.Concat(game.Farm))add(p.Name,p);
            foreach(var coach in game.PeopleMarket)add(coach.Name,coach);
            foreach(int club in Hockey.Teams)add(Hockey.Clubs[club],club);
            if(message!=null){
                // Only use a short surname when the reference is unambiguous.
                var people=game.Players.Concat(game.Farm).Cast<object>().Concat(game.PeopleMarket.Where(c=>!c.Name.Contains(" · "))).ToArray();
                foreach(var group in people.GroupBy(p=>FoldName((p is Player?((Player)p).Name:((StaffCandidate)p).Name).Split(' ').Last()))){
                    if(group.Key.Length<4)continue;
                    bool declinable=group.Key.EndsWith("ов")||group.Key.EndsWith("ев")||group.Key.EndsWith("ин");
                    if(!text.Contains(group.Key))continue;
                    object target=participants.FirstOrDefault(p=>group.Contains(p));
                    if(target==null&&group.Count()==1)target=group.First();
                    if(target==null)continue;
                    add(group.Key,target);
                    if(declinable)foreach(var end in new[]{"а","у","ым","е"})add(group.Key+end,target);
                }
            }
            foreach(var aliases in new[]{"Северсталь|Северстали|Северсталью","Локомотив|Локомотива|Локомотивом|Локомотиву","Ак Барс|Ак Барса|Ак Барсом|Ак Барсу","Лада|Лады|Ладой|Ладе","Сибирь|Сибири|Сибирью","Салават Юлаев|Салавата Юлаева|Салаватом Юлаевым","Шанхайские Драконы|Шанхайских Драконов|Шанхайскими Драконами","Динамо Москва|Динамо Мск","Динамо Минск|Динамо Мн"}){
                var parts=aliases.Split('|');int clubId=Array.IndexOf(Hockey.Clubs,parts[0]);
                if(clubId>=0)foreach(var alias in parts.Skip(1))add(alias,clubId);
            }
            foreach(int club in Hockey.Teams.Where(i=>new[]{"Спартак","Авангард","Адмирал","Амур","Барыс","Металлург","Трактор","Нефтехимик","Автомобилист"}.Contains(Hockey.Clubs[i])))
                foreach(var suffix in new[]{"а","у","ом","е"})add(Hockey.Clubs[club]+suffix,club);
            int cursor=0;
            foreach(var hit in hits.OrderBy(h=>h.Item1).ThenByDescending(h=>h.Item2)){
                if(hit.Item1<cursor)continue;
                label.Links.Add(hit.Item1,hit.Item2,hit.Item3);cursor=hit.Item1+hit.Item2;
            }
        }
        void OpenEntity(Form owner,object target){
            var coach=target as StaffCandidate;
            if(coach!=null){
                var card=CoachCard.Find(coach.Name);
                if(card!=null)OpenCoachCard(card);
                else{
                    var f=new Form{Text=coach.Name,Font=Font,ClientSize=new Size(500,245),MinimumSize=new Size(410,240)};
                    var deal=game.StaffDeals.FirstOrDefault(d=>d.Name==coach.Name);
                    var summary=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,BackColor=Color.White,ScrollBars=ScrollBars.Vertical};
                    f.Padding=new Padding(12);f.Controls.Add(summary);
                    if(coach.FromId!=null){
                        var career=new Button{Dock=DockStyle.Bottom,Height=38,Text="Статистика игровой карьеры"};
                        career.Click+=(s,e)=>OpenPlayerHistory(game.FindPro(coach.FromId));f.Controls.Add(career);
                    }
                    summary.Text=coach.Name+"\r\n"+StaffCandidate.Roles[coach.Role]+" • "+game.Grade(coach)+"/100\r\n"+
                        (deal==null?(coach.ReadyYear>game.SeasonYear?"Стажировка до "+coach.ReadyYear:"Рынок штаба"):Hockey.Clubs[deal.Club]+" до "+game.DateOf(deal.Until))+
                        "\r\n\r\n"+game.Evaluation(coach);
                    ShowDesk(f);
                }
                return;
            }
            var p=target as Player;
            if(p!=null)OpenProfile(p,owner);else if(target is int && (int)target>=0)OpenClub((int)target,owner);
        }
        void OpenClub(int clubId,Form owner){
            {
                var f=new Form{Text=Hockey.Clubs[clubId]+" · клуб",ClientSize=new Size(680,460),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var rosterList=new SortableTable{Dock=DockStyle.Fill};SetupTable(rosterList);
                rosterList.Columns.Add("Хоккеист",215);rosterList.Columns.Add("Амплуа",130);rosterList.Columns.Add("Уровень",80);rosterList.Columns.Add("Оклад, млн ₽",115);

                var profile=new Button{Text="Карточка выбранного игрока",Dock=DockStyle.Bottom,Height=34};
                profile.Click+=(s,e)=>OpenProfile(SelectedFrom(rosterList),f);f.Controls.Add(profile);
                var header=new Label{Dock=DockStyle.Top,Height=78,Padding=new Padding(8)};
                Action update=()=>{
                var keep=SelectedFrom(rosterList);rosterList.BeginUpdate();rosterList.Items.Clear();
                foreach(var p in game.Players.Where(p=>p.Team==clubId).OrderByDescending(p=>p.Overall)){
                    var row=new ListViewItem(new[]{p.Name,PositionLabel(p),p.Overall.ToString(),p.Wage.ToString()}){Tag=p};
                    rosterList.Items.Add(row);row.Selected=p==keep;
                }
                rosterList.EndUpdate();
                var table=game.Standings();
                var record=table.Single(r=>r.Club==clubId);
                header.Text=
                    Hockey.Clubs[clubId]+"   ·   "+game.HeadName(clubId)+"   ·   "+Hockey.Styles[game.SystemFor(clubId)]+"\r\n"+
                    "Матчи "+record.Played+"   ·   очки "+record.Points+"   ·   шайбы "+record.For+"–"+record.Against+"\r\n"+
                    "Платёжная ведомость "+game.Payroll(clubId)+" млн ₽   ·   под потолком "+(game.SalaryCap-game.Payroll(clubId))+" млн ₽";};update();
                f.Controls.Add(rosterList);f.Controls.Add(header);ShowDesk(f,update);
            }
        }
    }
}
