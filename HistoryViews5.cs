using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class HistoryDesk5
    {
        void SeasonPage()
        {
            var heading=Ribbon(60);
            heading.Font=large;
            var grid=Grid("HistoryHonours","Номинация|Лауреат|Итог|Категория",226,182,203,119);
            var report=Note(0);report.Name="HistoryLetter";report.Dock=DockStyle.Fill;
            var split=new SplitContainer{Dock=DockStyle.Fill,Width=1140,SplitterDistance=745,SplitterWidth=10,BackColor=wash};
            split.Panel1.Controls.Add(grid);split.Panel2.Controls.Add(report);
            var help=Note(73);help.Text="КХЛ · модель — призы по образцу лиги. Игра — дополнительные номинации. Победителей определяет игровая модель.\r\nДля оценок в регулярке нужны 20 игр и 240 минут, в плей-офф — 4 игры и 40 минут. Пороги для вратарей указаны в критериях.\r\nЕсли практики недостаточно, номинация остаётся без победителя.";
            var buttons=Bar(DockStyle.Bottom);
            var awardsLeague=Pick(95);
            Fill(awardsLeague,c.HasNhl82?new[]{History5.K,History5.N}:new[]{History5.K});
            awardsLeague.SelectedIndex=Nhl82.Is(c.Club) && c.HasNhl82?1:0;
            string khlHelp=help.Text;
            const string nhlHelp="Игра определяет победителей по статистике НХЛ. Арт Росс и Морис Ришар зависят от очков и голов в регулярке. Для остальных индивидуальных призов применяется оценка игрового вклада по амплуа и нагрузке. Статус новичка приблизительный, учитываются год рождения и известные предыдущие сезоны НХЛ.";
            buttons.Controls.AddRange(new Control[]{awardsLeague,Button5("Критерии наград",()=>Desk14.Note(this,awardsLeague.Text==History5.N?nhlHelp:Awards5.Criteria,"Как определяются победители")),
                Button5("Переходы сезона",()=>Navigate(0,Single)),Button5("Мой клуб",()=>Navigate(3,Single,c.Club)),Button5("Бюджет",()=>Budget(),true)});
            var page=Page("Итоги и награды",()=>{
                int y=Single;
                var stats=c.Stats5(y);
                bool nhl=awardsLeague.Text==History5.N;
                var s=c.Closed5(y,awardsLeague.Text);
                help.Text=nhl?nhlHelp:khlHelp;
                var owner=s?.Clubs.FirstOrDefault(x=>x.Owner==c.Badges.Key);
                heading.Text=Career.SeasonName(y)+"     /     "+(s!=null?(nhl?"Кубок Стэнли     ":"Кубок Гагарина     ")+s.Headline:
                    !nhl && stats.Final!=null?"Чемпион    "+stats.Clubs[stats.Final.Champion()]:awardsLeague.Text+" · сезон продолжается");
                if(nhl)
                {
                    var north=c.NhlStandings82(y);
                    report.Text=(s!=null?"Кубок Стэнли   ·   "+s.Headline:"Итоги появятся после финала Кубка Стэнли.")+
                        "\r\n\r\nРегулярный чемпионат\r\n"+string.Join("\r\n",north.Where(x=>x.Played>0)
                            .Select((t,i)=>(i+1)+". "+History5.Club(t.Club)+"   ·   "+t.Points+" очк. в "+t.Played+" играх"));
                }
                else if(s!=null)
                    report.Text=History5.Summary(c,stats,s,owner?.Team??-1);
                else
                    report.Text="Сводка и награды фиксируются после финала.\r\n\r\n"+History5.Results(stats,c.Club)+
                        (stats.Final!=null?"\r\n\r\nВ этом сохранении нет сведений о наградах. Лидеры рассчитаны по доступным играм.":"")+
                        (!Nhl82.Is(c.Club) && y==c.SeasonYear && c.FinanceYear41==y?"\r\n\r\n"+c.LimitReport5(c.Club,y):"");
                Populate(grid,()=>{
                    if(s!=null)foreach(var a in s.Prizes.Where(x=>!x.Medal))
                        Row(grid,a,a.Title,a.Name,a.Result,nhl?"НХЛ · модель":a.Source);
                    else if(nhl)foreach(var r in stats.Totals.Where(x=>x.League==History5.N && x.Stage==1 && !x.Goalie)
                        .OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).Take(20))Row(grid,r,"Лидеры регулярки",r.Name,r.Result,"Текущие");
                    else foreach(var r in stats.Leaders(1).Take(20))Row(grid,r,"Лидеры регулярки",r.Name,r.Result,"Текущие");
                });
                status.Text="Выбран сезон "+Career.SeasonName(y)+"   ·   Справа — сезонное сообщение. Двойной щелчок по игроку открывает его карьеру.";
            });
            grid.ItemActivate+=(a,b)=>{
                var p=Selected<Prize5>(grid);
                if(p!=null && !p.Player)Navigate(3,Single,p.Team);
                else if(p!=null || Selected<Line5>(grid)!=null)Navigate(2,0,id:p?.Id??Selected<Line5>(grid).Id);
            };
            Listen(awardsLeague);
            page.Controls.Add(split);page.Controls.Add(buttons);page.Controls.Add(help);page.Controls.Add(heading);
        }

        readonly TextBox search=new TextBox{Width=205,Name="PersonSearch"};
        readonly ComboBox scope=Pick(195),players=Pick(286);
        void PlayerPage()
        {
            var top=Bar();var tools=Bar(DockStyle.Bottom);
            var header=Ribbon(48);var note=Note(120);
            var grid=Grid("HistoryPlayer","Сезон",100);
            bool? keeper=null;
            string[] personIds=new string[0];
            Fill(scope,new[]{"Все игроки","Завершили карьеру","Мой клуб","Вратари","Защитники","Нападающие"});
            top.Controls.AddRange(new Control[]{Caption("Поиск"),search,scope,players});
            var page=Page("Карьера игрока",()=>{
                var names=people.ToDictionary(k=>k.Key,k=>k.Value.Name);
                foreach(var d in moves)foreach(var a in d.Assets)
                    if(a.Player!=null && !names.ContainsKey(a.Player))names.Add(a.Player,a.Name);
                var stats=SelectedYears.Select(c.Stats5).ToList();
                foreach(var x in stats.SelectMany(y=>y.Rows))if(!names.ContainsKey(x.Id))names.Add(x.Id,x.Name);
                var filtered=names.Where(k=>{
                    if(!History5.Contains(k.Value,search.Text) && !History5.Contains(k.Key,search.Text))return false;
                    Player p;
                    people.TryGetValue(k.Key,out p);
                    switch(scope.SelectedIndex)
                    {
                        case 1:return p?.Retired==true || p==null && moves.Any(m=>m.Kind=="завершение карьеры" && m.HasPlayer(k.Key));
                        case 2:return p?.Team==c.Club;
                        case 3:return p?.Position=="Вратарь";
                        case 4:return p?.Position=="Защитник";
                        case 5:return p?.Position=="Нападающий";
                        default:return true;
                    }
                }).OrderBy(x=>x.Value).ThenBy(x=>x.Key,StringComparer.Ordinal).ToList();
                personIds=filtered.Select(k=>k.Key).ToArray();
                var shared=new HashSet<string>(filtered.GroupBy(k=>k.Value).Where(g=>g.Count()>1).Select(g=>g.Key));
                Fill(players,filtered.Select(k=>k.Value+(shared.Contains(k.Value)?" · "+k.Key:"")));
                int at=Array.IndexOf(personIds,selectedId);
                if(at<0 && personIds.Length>0)at=0;
                players.SelectedIndex=at;
                selectedId=at<0?null:personIds[at];
                grid.Items.Clear();Empty(tools);
                if(selectedId==null){note.Text="";header.Text="Нет игроков с такими параметрами";status.Text="Проверьте имя и фильтр.";return;}
                Player person;
                people.TryGetValue(selectedId,out person);
                var rows=stats.SelectMany(x=>x.Rows).Where(r=>r.Id==selectedId).ToList();
                var history=moves.Where(m=>m.HasPlayer(selectedId) && (Year==0 || m.Year==Year)).ToList();
                bool goalie=(person?.Position??rows.FirstOrDefault()?.Role)=="Вратарь";
                header.Text=names[selectedId]+"    /    "+(person?.Position??rows.FirstOrDefault()?.Role??"Архив")+
                    (person?.Retired==true?"    /    Завершил карьеру":"")+"    /    "+rows.Sum(x=>x.Games)+" игр в выбранных сезонах";
                if(keeper!=goalie)
                {
                    if(goalie)Headers(grid,"Сезон|Лига|Этап|Клуб|Возраст|И|Старты|В|ПШ|ОБ|% ОБ|КН|Сухие|Время",88,58,98,173,73,48,74,48,54,60,78,62,70,94);
                    else Headers(grid,"Сезон|Лига|Этап|Клуб|Лет|И|Г|П|О|+/−|Бр|Штр|Время|ГБ|ГМ|Время Б|Время М|О/60",84,54,94,152,45,43,41,41,42,49,47,51,82,43,44,80,80,60);
                    keeper=goalie;
                }
                void Print(Line5 r,bool sum)
                {
                    bool full=r.League==History5.K || r.League==History5.N;
                    var a=new List<object>{Career.SeasonName(r.Year),r.League,r.StageName,r.TeamName,r.Age>0?r.Age.ToString():"—",r.Games};
                    bool decisions=r.GoalieGames==r.Games && r.Games>0;
                    if(goalie)a.AddRange(new object[]{decisions?r.Starts.ToString():"—",decisions?r.Wins.ToString():"—",r.Against,r.Saves,r.Rate,r.Gaa,
                        decisions?r.Shutouts.ToString():"—",MatchPlayer.Clock(r.Seconds)});
                    else a.AddRange(new object[]{r.Goals,r.Assists,r.Points,r.PM,full?r.Shots.ToString():"—",full?r.Pim.ToString():"—",
                        MatchPlayer.Clock(r.Seconds),full?r.PPG.ToString():"—",full?r.SHG.ToString():"—",full?MatchPlayer.Clock(r.Power):"—",
                        full?MatchPlayer.Clock(r.Kill):"—",r.Seconds>0?r.Per60(r.Points).ToString("F2"):"—"});
                    Row(grid,sum?null:r,a.ToArray());
                    if(sum){var last=grid.Items[grid.Items.Count-1];last.Font=bold;last.BackColor=wash;}
                }
                Populate(grid,()=>{
                    foreach(var g in rows.OrderByDescending(x=>x.Year).ThenBy(x=>x.League).ThenBy(x=>x.Stage).GroupBy(x=>new{x.Year,x.League,x.Stage}))
                    {
                        foreach(var group in g.GroupBy(x=>x.Team))
                        {
                            var r=Line5.Combine(group);r.TeamName=group.First().TeamName;Print(r,false);
                        }
                        if(g.Select(x=>x.Team).Distinct().Count()>1)Print(Line5.Combine(g),true);
                    }
                });
                var facts=new List<string>();
                foreach(var s in c.Seasons5.Where(y=>Year==0 || y.Year==Year).OrderByDescending(y=>y.Year))
                {
                    var prizes=s.Prizes.Where(x=>x.Player && x.Id==selectedId).Select(x=>x.Title);
                    if(prizes.Any())facts.Add(Career.SeasonName(s.Year)+"   ·   "+string.Join(", ",prizes));
                    var growth=s.Development.FirstOrDefault(x=>x.Owner==c.Badges.Key && x.Id==selectedId && x.Observer9==c.Club+1 && x.Observer9>0);
                    if(growth!=null)facts.Add(Career.SeasonName(s.Year)+"   ·   оценка штаба до финала   "+growth.From+" → "+growth.To);
                }
                if(person!=null && person.Team==c.Club && person.Opening?.Team==c.Club && person.Opening.Year==c.SeasonYear && c.Closed5(c.SeasonYear)==null && (Year==0 || Year==c.SeasonYear))
                    facts.Add("Оценка штаба   "+(c.PriorBand9(c.Club,person,out int since,out int lo,out int hi) && lo<hi?
                        c.DateOf(since)+" · "+lo+"–"+hi+" → ":"")+c.Rating36(person));
                facts.AddRange(history.Select(d=>History5.Date(d.Day)+"   ·   "+d.Kind+"   ·   "+d.Route));
                note.Text=facts.Count==0?"Переходов, наград и оценок штаба за выбранный период нет.":string.Join("\r\n",facts);
                if(person!=null && !person.Retired && !c.Youth41.Contains(person))tools.Controls.Add(Button5("Карточка",()=>OpenPlayer(person),true));
                if(person!=null)tools.Controls.Add(Button5("Статистика по сезонам",()=>Legacy(person)));
                tools.Controls.Add(Button5("Все переходы игрока",()=>Navigate(0,0,id:selectedId)));
                status.Text=goalie?"Победа — у последнего игравшего вратаря победителя. Сухой матч — один вратарь без пропущенных шайб. Прочерк — нет данных.":
                    "ГБ и ГМ — голы в большинстве и меньшинстве. О/60 — очки за 60 минут. Прочерк — нет данных. Двойной щелчок открывает историю клуба.";
            });
            grid.ItemActivate+=(a,b)=>{var r=Selected<Line5>(grid);if(r==null)return;if(r.League==History5.K || r.League==History5.N)Navigate(3,0,r.Team);else OpenMinor(minors.FirstOrDefault(t=>t.League==r.League && t.Id==r.Team));};
            players.SelectedIndexChanged+=(a,b)=>{
                if(updating || players.SelectedIndex<0)return;
                selectedId=personIds[players.SelectedIndex];Render();
            };
            Listen(search,scope);
            page.Controls.Add(grid);page.Controls.Add(note);page.Controls.Add(tools);page.Controls.Add(header);page.Controls.Add(top);
        }
    }
}
