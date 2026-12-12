using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        void OpenFarm(int initial=0){
            const string title="ВХЛ и резерв";
            if(FocusDesk(title)){
                if(initial!=0)Desks.First(d=>d.Text==title).Controls.OfType<FlowLayoutPanel>()
                    .SelectMany(p=>p.Controls.OfType<Button>()).First(b=>b.Text=="Отказы").PerformClick();
                return;
            }
            var f=new Form{Text=title,ClientSize=new Size(1040,650),MinimumSize=new Size(755,480),Font=Font,BackColor=Color.White};
            var banner=new Label{Dock=DockStyle.Top,BackColor=ink,ForeColor=Color.White,Padding=new Padding(12,9,5,4),Height=68};
            var tabs=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top,BackColor=Color.FromArgb(230,239,247),Padding=new Padding(6,3,6,3)};
            string[] captions={"Основной состав","Резерв","Отказы","Таблица ВХЛ","Игра в ВХЛ","Штаб","Драки"};
            var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(6,4,0,4)};
            var partners=Affiliate.All.Where(a=>a.Parent==game.Club).ToArray();
            var target=Choice(partners.Length==0?new[]{"Нет партнёра ВХЛ"}:partners.Select(a=>a.Name+(a.Limit==40?" · фарм":" · партнёр")).ToArray());
            target.Width=215;
            var pos=Choice(new[]{"Все амплуа","Вратарь","Защитник","Нападающий"});pos.Width=155;
            var years=Choice(Enumerable.Range(2026,game.SeasonYear-2025).Reverse().Select(Career.SeasonName).ToArray());years.Width=108;
            var team=Choice(new[]{"Все клубы ВХЛ"}.Concat(Affiliate.All.Select(x=>x.Name)).ToArray());team.Width=185;
            var stage=Choice(new[]{"Регулярный сезон","Плей-офф"});stage.Width=175;
            var only=new CheckBox{Text="Мой клуб",Checked=true,AutoSize=true,Margin=new Padding(7,7,5,3)};
            var delegateDepth=new CheckBox{Text="Помощь с составом летом",Checked=game.DelegateDepth,AutoSize=true,Margin=new Padding(8,7,5,3)};
            delegateDepth.CheckedChanged+=(s,e)=>{
                if(delegateDepth.Checked==game.DelegateDepth)return;
                if(delegateDepth.Checked&&MessageBox.Show(f,"Каждое лето штаб сможет продлевать на год договоры при дефиците позиции, вызывать резерв и пересматривать расчётные оклады до пола зарплат. Продажи и отказы останутся за вами.","Помощь штаба",MessageBoxButtons.YesNo)!=DialogResult.Yes){delegateDepth.Checked=false;return;}
                Change(()=>{game.DelegateDepth=delegateDepth.Checked;return "Настройки сохранены.";});
            };
            bar.Controls.AddRange(new Control[]{years,target,team,stage,pos,only,delegateDepth});
            var grid=new SortableTable{Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,ForeColor=ink};SetupTable(grid);
            var rowSize=new ImageList{ImageSize=new Size(1,26)};grid.SmallImageList=rowSize;f.FormClosed+=(s,e)=>rowSize.Dispose();
            var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(7,4,6,6)};
            var info=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.FromArgb(238,245,251),ForeColor=ink,Height=104,BorderStyle=BorderStyle.FixedSingle,Dock=DockStyle.Bottom};
            Func<string,Button> button=text=>new Button{Text=text,FlatStyle=FlatStyle.Flat,AutoSize=true,BackColor=blue,ForeColor=Color.White,Padding=new Padding(6,3,6,3)};
            var act=button("Отправить в ВХЛ");var brief=button("После травмы · 21 день");var profile=button("Карточка игрока");
            var history=button("История игрока");var school=button("Выпускники");var market=button("Рынок штаба");
            bottom.Controls.AddRange(new Control[]{act,brief,profile,history,school,market});
            int view=initial;bool busy=false;int maxYear=game.SeasonYear;
            var nav=captions.Select(button).ToArray();
            Func<Player> pick=()=>grid.SelectedItems.Count==1?grid.SelectedItems[0].Tag as Player:null;
            Func<int> destination=()=>partners.Length==0?-1:partners[Math.Max(0,target.SelectedIndex)].Id;
            Func<int> yr=()=>maxYear-Math.Max(0,years.SelectedIndex);
            Func<Player,bool> matches=p=>pos.SelectedIndex==0||pos.Text==p.Position;
            Action describe=()=>{
                if(busy)return;
                var p=pick();act.Visible=view<=2;brief.Visible=view==0;profile.Visible=view<=2||view==4;school.Visible=view<2;market.Visible=view==5;
                history.Visible=view==1||view==4;history.Enabled=profile.Enabled=p!=null;
                if(view==5){profile.Visible=true;profile.Enabled=grid.SelectedItems.Count>0;profile.Text="Досье специалиста";}
                else profile.Text="Карточка игрока";
                bool can=p!=null&&p.ReturnDay<=game.Day;
                act.Enabled=can;brief.Enabled=can&&game.RehabLoan(p)&&partners.Length>0&&game.OpenWaiverDate&&game.Date.AddDays(21)<=new DateTime(game.SeasonYear+1,1,23);
                if(view==0){
                    act.Text=p!=null&&!p.CanGoDirect?"На отказы · 48 ч":"Отправить в ВХЛ";
                    act.Enabled=can&&partners.Length>0&&game.FarmSlot(game.Club,destination())&&(p.CanGoDirect||game.OpenWaiverDate);
                    info.Text=partners.Length==0?"Для этого клуба нет подтверждённого партнёра ВХЛ. Доступен внутренний резерв.":p==null?"Выберите хоккеиста и команду назначения.":
                        p.Name+" · "+p.Kind+" · "+p.Wage+" млн ₽ в год. При переводе зарплата остаётся в бюджете. \r\n"+
                        (p.CanGoDirect?"Перевод без списка отказов. Вызовите обратно из раздела «Резерв».":"Другие клубы смогут получить игрока без компенсации. После травмы можно выбрать до 21 дня без отказов. Верните его до истечения срока, иначе он попадёт на отказы автоматически.")+
                        "\r\nСрок отказов в игре — до 23 января. Травмированных переводить нельзя.";
                }else if(view==1){
                    act.Text="Вызвать в КХЛ";act.Enabled=can&&p.WaiverUntil==0&&p.LastFarmGame!=game.Day;
                    info.Text=p==null?"Резерв по выбранному амплуа пуст.":p.Name+" · "+p.MeasurementsText()+" · "+p.Source+
                        "\r\n"+(p.JuniorRights?"Первый вызов оформляет договор на два сезона, 3 млн ₽ в год.":"Действующий договор · без повторной оплаты.")+
                        "  Штаб по развитию · "+game.CoachDevelopment(p.Team,p).ToString("F0")+"/100."+
                        (p.AgeIn(game.SeasonYear)<=26&&p.Overall<p.Ceiling?" До следующего улучшения · "+Math.Max(0,(int)Math.Ceiling(105-p.MinutesCredit))+" усл. мин.":" Дополнительный рост за минуты сейчас недоступен.")+
                        "\r\n"+(p.WaiverUntil>0?"Решение по отказам "+game.DateOf(p.WaiverUntil):p.LastFarmGame==game.Day?"Сегодня уже сыграл в ВХЛ. Вызов со следующего дня.":p.ShortUntil>0?"Вернуть до "+game.DateOf(p.ShortUntil):"Если в КХЛ нет здоровых вратарей, штаб вызовет доступного перед матчем.");
                }else if(view==2){
                    act.Text=p!=null&&p.Claims.Contains(game.Club)?"Отозвать заявку":"Подать заявку";
                    act.Enabled=p!=null&&game.MayClaim(p,game.Club);
                    info.Text=p==null?"Список отказов пуст. Заявки принимаются 48 часов, в этот период игрок не выходит на лёд.":
                        p.Name+" · "+Hockey.Clubs[p.Team]+" · "+p.Wage+" млн ₽ в год. Условия сохраняются, компенсации нет. Решение "+game.DateOf(p.WaiverUntil)+
                        ". Приоритет у клуба ниже в таблице. До 15 ноября учитывается прошлая регулярка, затем текущая. "+(p.Team==game.Club?"Ваш игрок.":act.Enabled?"":"Проверьте потолок, пол зарплат и легионеров.");
                }else if(view==3){
                    var line=grid.SelectedItems.Count==0?null:grid.SelectedItems[0].Tag as VhlLine;
                    info.Text="30 клубов · 58 матчей · первые 16 выходят в плей-офф. Серии до четырёх побед. Даты и результаты моделируются. Двойной щелчок открывает статистику клуба.";
                    if(line!=null)info.Text+="\r\n"+string.Join("    ",game.VhlGames.Where(g=>g.Year==yr()&&(g.Home==line.Id||g.Away==line.Id)).Reverse().Take(5)
                        .Select(g=>game.DateOf(g.Day)+"  "+Affiliate.NameOf(g.Home)+" "+g.A+":"+g.B+" "+Affiliate.NameOf(g.Away)));
                    var final=game.VhlGames.Where(g=>g.Year==yr()&&g.Stage==4).GroupBy(g=>g.Winner).FirstOrDefault(g=>g.Count()==4);
                    if(final!=null)info.Text+="\r\nКубок Петрова · "+Affiliate.NameOf(final.Key);
                }else if(view==4){
                    info.Text="Индивидуальные протоколы игроков системы и командированных хоккеистов. Остальные смены рассчитываются по силе команды. ОБ% — доля отражённых бросков. Время указано в минутах."+
                        "\r\nВ истории игрока ВХЛ и КХЛ разделены. Рейтинг указан по единой шкале КХЛ, при переходе он сохраняется.";
                }else if(view==5){
                    info.Text="Оценка меняется по итогам сезона. Учитываются место относительно плана, плей-офф, стаж и число матчей. Отдельно показаны бывшие игроки, которые проходят стажировку или уже доступны на рынке.";
                }else info.Text="Драки в официальных матчах КХЛ. Пять минут каждому при равных составах. Зачинщик может получить дополнительный штраф. Реакция партнёров зависит от ситуации. Подробности — в протоколе матча.";
            };
            Action render=()=>{
                if(busy)return;
                var keep=pick();busy=true;
                try{
                    if(maxYear!=game.SeasonYear){maxYear=game.SeasonYear;years.Items.Insert(0,Career.SeasonName(maxYear));years.SelectedIndex=0;}
                    foreach(var b in nav){b.BackColor=b==nav[view]?blue:Color.White;b.ForeColor=b==nav[view]?Color.White:ink;}
                    delegateDepth.Visible=view<2;target.Visible=view==0;years.Visible=view==3||view==4||view==6;team.Visible=view==4;
                    stage.Visible=view==4;pos.Visible=view<3||view==4;only.Visible=view>=5;
                    string aff=partners.Length==0?"Внутренний резерв":string.Join("   ·   ",partners.Select(a=>a.Name+"  "+game.Farm.Count(x=>x.AffiliateId==a.Id&&!x.JuniorRights)+"/"+a.Limit));
                    banner.Text=Hockey.Clubs[game.Club]+"   /   "+game.DateOf(game.Day)+"     ·     Под потолком "+(game.SalaryCap-game.Payroll(game.Club))+" млн ₽\r\n"+aff+"     ·     Список отказов   "+game.Farm.Count(p=>p.WaiverUntil>0);
                    grid.BeginUpdate();grid.ClearSort();grid.Items.Clear();grid.Columns.Clear();
                    Action<string,int[]> cols=(labels,widths)=>{var names=labels.Split('|');for(int i=0;i<names.Length;i++)grid.Columns.Add(names[i],widths[i]);};
                    Action<object,object[]> add=(item,cells)=>{
                        var row=new ListViewItem(cells.Select(x=>Convert.ToString(x)).ToArray()){Tag=item};
                        if(grid.Items.Count%2==1)row.BackColor=Color.FromArgb(241,246,251);
                        grid.Items.Add(row);if(item!=null&&item==keep)row.Selected=true;
                    };
                    if(view<=2){
                        cols("Хоккеист|Амплуа|Возраст|Ур. КХЛ|Команда|Договор|млн ₽|Готовность",new[]{183,125,75,79,148,150,65,161});
                        var list=view==0?game.Players.Where(p=>p.Team==game.Club):view==1?game.Farm.Where(p=>p.Team==game.Club):game.Farm.Where(p=>p.WaiverUntil>0);
                        foreach(var p in list.Where(matches).OrderByDescending(p=>p.Overall)){
                            string status=p.WaiverUntil>0?(p.Claims.Contains(game.Club)?"Заявка · ":"До ")+game.DateOf(p.WaiverUntil):p.ReturnDay>game.Day?"Травма до "+game.DateOf(p.ReturnDay):p.ShortUntil>0?"До "+game.DateOf(p.ShortUntil):p.LastFarmGame==game.Day?"Сыграл в ВХЛ":"Готов";
                            add(p,new object[]{p.Name,p.Position,p.AgeIn(game.SeasonYear),p.Overall,view==1?Affiliate.NameOf(p.AffiliateId):Hockey.Clubs[p.Team],p.Relief?"Подмена":p.JuniorRights?"Резерв":p.Kind,p.Wage,status});
                        }
                    }else if(view==3){
                        cols("№|Клуб ВХЛ|Связь с КХЛ|Тип|И|В|Шайбы|Очки",new[]{48,202,205,133,64,65,100,81});int n=0;
                        foreach(var row in game.VhlTable(yr())){
                            var a=Affiliate.All.Single(x=>x.Id==row.Id);
                            add(row,new object[]{++n,a.Name,a.Parent<0?"—":Hockey.Clubs[a.Parent],a.Limit==40?"Фарм":a.Limit==10?"Партнёр":"—",row.Games,row.Wins,row.For+" : "+row.Against,row.Points});
                            if(a.Parent==game.Club)grid.Items[n-1].BackColor=Color.FromArgb(205,240,226);
                        }
                    }else if(view==4){
                        cols("Игрок|Команда|Амплуа|И|Мин|Г|П|О|ОБ%|Проп.|Ур. КХЛ",new[]{191,165,128,50,68,45,45,45,75,65,84});
                        foreach(var r in game.VhlStats.Where(s=>s.Year==yr()&&s.Stage==stage.SelectedIndex&&(team.SelectedIndex==0||team.Text==Affiliate.NameOf(s.Team))&&
                            (pos.SelectedIndex==0||pos.Text==s.Position)).OrderByDescending(s=>s.Goals+s.Assists).ThenByDescending(s=>s.Minutes)){
                            var p=game.FindPro(r.Id);
                            add(p,new object[]{r.Name,Affiliate.NameOf(r.Team),r.Position,r.Games,r.Minutes,r.Goals,r.Assists,r.Goals+r.Assists,r.SaveRate,r.Position=="Вратарь"?r.Against.ToString():"—",p==null?"—":p.Overall.ToString()});
                        }
                    }else if(view==5){
                        cols("Специалист|Роль|Клуб|Ур.|Последний пересмотр",new[]{185,173,136,54,455});
                        foreach(var c in Career.Candidates.Concat(game.Graduates).Where(s=>s.Role<5&&!s.Name.Contains(" · "))){
                            var d=game.StaffDeals.FirstOrDefault(x=>x.Name==c.Name);
                            var r=game.StaffRecords.FirstOrDefault(x=>x.Name==c.Name);
                            if(only.Checked&&(d==null||d.Club!=game.Club)&&(r==null||r.Team!=game.Club))continue;
                            add(c,new object[]{c.Name,StaffCandidate.Roles[c.Role],d==null?(c.ReadyYear>game.SeasonYear?"Стажировка":game.MarketOrigin(c)??"Свободен"):Hockey.Clubs[d.Club],game.Grade(c),
                                c.ReadyYear>game.SeasonYear?"Доступен летом "+c.ReadyYear:r==null||r.LastYear==0?"Оценка после сезона":r.LastReview+" · "+ProgressRow.Signed(r.LastChange)});
                        }
                    }else{
                        cols("Дата|Матч|Драки|Участники|Реакция скамейки",new[]{108,244,72,355,190});
                        foreach(var m in game.SeasonMatches(yr()).Where(g=>g.Stage>0&&g.Fights>0&&(!only.Checked||g.Home==game.Club||g.Visitors==game.Club)).Reverse()){
                            var names=m.BoxVisits.Where(v=>v.Coincidental).Select(v=>m.Squad.Single(p=>p.Id==v.Player).Name);
                            add(m,new object[]{game.DateOf(m.Day),Hockey.Clubs[m.Home]+" — "+Hockey.Clubs[m.Visitors],m.Fights,string.Join(", ",names),ProgressRow.Signed(m.FightSpirit[0])+" / "+ProgressRow.Signed(m.FightSpirit[1])});
                        }
                    }
                    if(grid.Items.Count>0&&grid.SelectedItems.Count==0)grid.Items[0].Selected=true;
                }finally{grid.EndUpdate();busy=false;}
                describe();
            };
            for(int i=0;i<nav.Length;i++){int index=i;tabs.Controls.Add(nav[i]);nav[i].Click+=(s,e)=>{view=index;render();};}
            foreach(var combo in new[]{years,pos,target,team,stage})combo.SelectedIndexChanged+=(s,e)=>render();
            only.CheckedChanged+=(s,e)=>render();
            grid.SelectedIndexChanged+=(s,e)=>describe();history.Click+=(s,e)=>OpenPlayerHistory(pick());
            profile.Click+=(s,e)=>{
                if(view==5&&grid.SelectedItems.Count==1){OpenEntity(f,grid.SelectedItems[0].Tag);return;}
                var p=pick();if(p!=null)OpenProfile(p,f);
            };
            grid.DoubleClick+=(s,e)=>{
                if(view==3&&grid.SelectedItems.Count==1){var line=(VhlLine)grid.SelectedItems[0].Tag;view=4;team.SelectedItem=Affiliate.NameOf(line.Id);render();}
                else if(view==5||pick()!=null)profile.PerformClick();
            };
            school.Click+=(s,e)=>OpenDraft();market.Click+=(s,e)=>OpenStaffMarket();
            Action<bool> run=shortLoan=>{
                var p=pick();if(p==null)return;
                if(view==0&&!p.CanGoDirect&&MessageBox.Show(f,p.Name+" · "+(shortLoan?"Если через 21 день вы не вернёте игрока, он автоматически попадёт на отказы.":"Другие клубы смогут забрать хоккеиста без компенсации в течение 48 часов.")+" Продолжить?",
                    "Список отказов",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                int page=view;string result=Change(()=>page==0?game.SendDown(p,destination(),shortLoan):page==1?game.Recall(p):game.Claim(p));
                render();info.Text=result+"\r\n"+info.Text;
            };
            act.Click+=(s,e)=>run(false);brief.Click+=(s,e)=>run(true);
            f.Controls.Add(grid);f.Controls.Add(info);f.Controls.Add(bottom);f.Controls.Add(bar);f.Controls.Add(tabs);f.Controls.Add(banner);
            f.Shown+=(s,e)=>render();ShowDesk(f,render);
        }
    }
}
