using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class PlayerRow { public bool Reserve86; }

    internal sealed class SeasonData
    {
        public int Year,CurrentYear,Through;
        public int[] Years;
        public Division24[] Divisions;
        [ScriptIgnore] public StatRow[] Players=>Divisions[0].Players;
        [ScriptIgnore] public GameRow[] Calendar=>Divisions[0].Calendar.Where(g=>!g.Future24 && g.Stage>0).ToArray();
        [ScriptIgnore] public string[][] Coaches=>Divisions[0].Coaches;
    }

    internal sealed class StatRow
    {
        public string Id,Name;
        public bool Cup,Keeper,Defender,Rookie;
        public int Club,Games,Goals,Assists,Shots,Ice,Saves,Against,Penalty;
        public int Starts,Wins,Shutouts,Decisions,Ppg,Shg,Power,Kill;

        // A leader is a player, even if traded at the deadline. Ratios use the
        // combined numerators and denominators, never averages of percentages.
        internal static StatRow Total(IEnumerable<StatRow> group)
        {
            var a=group.First();
            if(!group.Skip(1).Any())return a;
            var row=new StatRow{Id=a.Id,Name=a.Name,Club=-1,Cup=a.Cup,Keeper=a.Keeper,Defender=a.Defender,Rookie=a.Rookie};
            foreach(var x in group)
            {
                row.Games+=x.Games;row.Goals+=x.Goals;row.Assists+=x.Assists;row.Shots+=x.Shots;row.Ice+=x.Ice;
                row.Saves+=x.Saves;row.Against+=x.Against;row.Penalty+=x.Penalty;row.Starts+=x.Starts;
                row.Wins+=x.Wins;row.Shutouts+=x.Shutouts;row.Decisions+=x.Decisions;
                row.Ppg+=x.Ppg;row.Shg+=x.Shg;row.Power+=x.Power;row.Kill+=x.Kill;
            }
            return row;
        }
    }

    internal sealed partial class CoopDesk
    {
        readonly ComboBox season=Choice(new string[0],145), division24=Choice(new[]{History5.K,History5.V,History5.M,History5.N},105);
        int previousYear24;
        void DrawTable24()
        {
            if(State==null)return;
            var d=State.League;
            if(d.North82==null && division24.Items.Count==4)division24.Items.RemoveAt(3);
            int i=division24.SelectedIndex;
            var rows=i==1?d.Lower24:i==2?d.Junior82:i==3?d.North82:d.Table;
            Fill(table,(rows??Array.Empty<RankRow>()).Select((t,n)=>Item(t,n+1,i==2?History5.School(t.Club):Team(t.Club),
                t.Played,t.Wins,t.Goals+"–"+t.Against,t.Points)),x=>((RankRow)x).Club.ToString());
        }
        void ShowSeason()=>Fetch(new Query{Kind="season",Year=2026+Math.Max(0,season.SelectedIndex)});
        internal void ShowTotals(SeasonData s)
        {
            var f=SeasonWindow24(s,division24.SelectedIndex,People23().ToArray(),
                key=>Fetch(new Query{Kind="game",Target=key}),(id,kind)=>{
                    var p=Person23(id);
                    if(p==null){Info("Игрок завершил карьеру или больше не доступен.",true);return;}
                    if(kind==0)Inspect23(p);
                    else if(kind==1)Scout23(p);
                    else if(kind==3)Fetch(new Query{Kind="seasons51",Target=id});
                    else if(Market82(p))return;
                    else if(p.Rights24 || p.LoanTo24>=0 || p.Team>=0 && p.Team!=State.Club &&
                       (State.Leagues24?.Lower.Contains(p.Team)==true || State.Leagues24?.Lower.Contains(State.Club)==true))LeagueDialog24(p);
                    else if((p.Actions & (p.Team==State.Club?PlayerOptions231.Renew:PlayerOptions231.Offer))!=0)Negotiate23(p,false);
                    else Info("Для этого игрока сейчас недоступны переговоры. Условия можно посмотреть в профиле.",true);
                },(year,index)=>{
                    division24.SelectedIndex=index;season.SelectedIndex=year-2026;ShowSeason();
                },(list,point,id)=>{
                    var row=Person23(id);
                    if(row!=null)ShowMenu23(list,point,row);
                    else Info("Хоккеист больше не участвует в текущей карьере.",true);
                });
            f.Show(this);
        }

        static string Phase82(Division24 d,int stage)
        {
            if(stage==0)return "Предсезонная";
            if(stage==1)return "Регулярка";
            if(d.League==History5.M)return Career.JuniorPhase41(stage-1);
            if(d.League!=History5.N)return Career.StageName(stage);
            return stage==2?"Первый раунд":stage==3?"Второй раунд":stage==4?"Финал конференции":"Финал Кубка Стэнли";
        }

        static string[] SeriesLine82(Division24 d,IEnumerable<GameRow> games,Func<int,string> name)
        {
            var first=games.First();
            var scores=games.Where(g=>!g.Future24 && g.Goals!=g.Against).ToArray();
            int h=scores.Count(g=>g.Goals>g.Against?g.Home==first.Home:g.Away==first.Home);
            int a=scores.Length-h;
            int wins=d.League!=History5.M?4:first.Stage==2?2:first.Stage<=4?3:4;
            var next=games.FirstOrDefault(g=>g.Future24);
            string state=h>=wins?name(first.Home):a>=wins?name(first.Away):next!=null?Date(next.Day):"Идёт серия";
            return new[]{Phase82(d,first.Stage),name(first.Home),h+" : "+a,name(first.Away),state};
        }

        // All rows come from the same whitelisted projection in both modes.
        internal static Form SeasonWindow24(SeasonData data,int initial,PlayerRow[] pool,Action<string> replay,
            Action<string,int> use,Action<int,int> changeYear=null,Action<ListView,Point,string> menu36=null)
        {
            var f=new Form{Name="LeagueOverview82"};
            Style(f,"Обзор лиг · "+Career.SeasonName(data.Year),1150,695);
            f.MinimumSize=new Size(745,490);
            var area=Screen.PrimaryScreen.WorkingArea;
            f.Size=new Size(Math.Min(area.Width,f.Width),Math.Min(area.Height,f.Height));
            var tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(11,6),Multiline=true};
            var division=Choice(data.Divisions.Select(d=>d.League),95);
            division.Name="League82";
            var years=data.Years??new[]{data.Year};
            var yearPick=Choice(years.Select(Career.SeasonName),130);
            yearPick.SelectedIndex=Array.IndexOf(years,data.Year);yearPick.Enabled=changeYear!=null && years.Length>1;
            var club=Choice(new[]{"Все клубы"},221);
            var search=Field(166,60);var status=Label("",10,true);
            var upper=Row(division,yearPick,club,Label("Игрок"),search,status);
            f.Controls.Add(tabs);f.Controls.Add(upper);
            var heading=Banner("Обзор лиг   /   "+Career.SeasonName(data.Year)+"      ·      На "+Date(data.Through));
            f.Controls.Add(heading);
            var idList=new int[0];
            bool updating=false;
            Division24 current()=>data.Divisions[division.SelectedIndex];
            int team()=>club.SelectedIndex<=0?-1:idList[club.SelectedIndex-1];
            string name(int t)=>t<0?"Итого":current().League==History5.M?History5.School(t):Team(t);
            bool matches(int t)=>team()<0 || t==team();
            bool includes(string text)=>string.IsNullOrWhiteSpace(search.Text) || History5.Contains(text,search.Text);
            TabPage page(string title,ListView list)
            {
                var tab=new TabPage(title){BackColor=Color.White,Padding=new Padding(5)};
                tab.Controls.Add(list);tabs.TabPages.Add(tab);return tab;
            }
            var index36=pool.ToDictionary(p=>p.Id,StringComparer.Ordinal);
            void people(TabPage tab,ListView list)
            {
                void action(int k)
                {
                    if(!(Selected(list) is string id))return;
                    if(!index36.TryGetValue(id,out var person))
                    {
                        var d=current();
                        var junior=d.Youth?.FirstOrDefault(p=>p.Id==id);
                        var lines=d.Players.Where(p=>p.Id==id).ToArray();
                        var caption=junior?.Name??lines.FirstOrDefault()?.Name??"Архив";
                        var summary=lines.Select(p=>name(p.Club)+"   ·   "+(p.Cup?"Плей-офф":"Регулярка")+"   ·   "+p.Games+" игр   ·   "+
                            (p.Keeper?p.Saves+" сейвов, пропущено "+p.Against:p.Goals+" + "+p.Assists+" = "+(p.Goals+p.Assists)+" очк."));
                        string about=junior==null?"Игрок вне текущей заявки.":junior.Position+"   ·   "+name(junior.Club)+"   ·   "+junior.Age+" лет";
                        Desk14.Note(f,about+"\r\n"+string.Join("\r\n",summary)+"\r\nСкаутинг и переговоры из этой заявки недоступны.",caption);
                        return;
                    }
                    if(k==1 && !person.Actions.HasFlag(PlayerOptions231.Scout))
                    {
                        Desk14.Note(f,"Для этого игрока сейчас недоступно задание скауту.");return;
                    }
                    use(id,k);
                }
                tab.Controls.Add(Row(Button("Карточка",()=>action(0),true),Button("Статистика по сезонам",()=>action(3)),
                    Button("Скаутинг",()=>action(1)),Button("Переговоры",()=>action(2))));
                void menuAt(ListViewItem item,Point at)
                {
                    if(item?.Tag is string id && menu36!=null && index36.ContainsKey(id))menu36(list,at,id);
                    else action(0);
                }
                list.MouseUp+=(sender,e)=>{
                    var item=list.HitTest(e.Location).Item;
                    if(item==null || e.Clicks>1)return;
                    item.Selected=true;item.Focused=true;
                    if(e.Button==MouseButtons.Left)action(0);
                    else if(e.Button==MouseButtons.Right)menuAt(item,e.Location);
                };
                list.KeyDown+=(sender,e)=>{
                    if(list.SelectedItems.Count==0)return;
                    if(e.KeyCode==Keys.Enter){action(0);e.SuppressKeyPress=true;}
                    if(e.KeyCode==Keys.Apps || e.KeyData==(Keys.Shift|Keys.F10))
                    {
                        var item=list.SelectedItems[0];
                        menuAt(item,new Point(28,item.Bounds.Bottom));e.SuppressKeyPress=true;
                    }
                };
            }
            var ladder=Table("№|48","Клуб|220","Конференция|128","Дивизион|165","И|54","В|54","П|54","Шайбы|94","О|59","Зона плей-офф|157");
            var standing=page("Таблица",ladder);
            var region=Choice(new[]{"Вся лига"},217);
            var zone=Label("");
            standing.Controls.Add(Row(region,zone));
            var schedule=Table("Дата|110","Хозяева|197","Счёт|90","Гости|197","Этап|230","Протокол|139");
            var fixtures=page("Календарь",schedule);
            var stage=Choice(new[]{"Все этапы","Регулярка","Плей-офф","Предсезонка"},175);
            void watch()
            {
                if(!(Selected(schedule) is GameRow g) || g.Future24)return;
                f.Close();replay(g.Key);
            }
            fixtures.Controls.Add(Row(stage,Button("Открыть протокол",watch,true)));
            schedule.DoubleClick+=(a,b)=>watch();
            var roster=Table("Хоккеист|217","Клуб|185","Амплуа|132","Лет|58","Рейтинг|83","Договор|196","Доступность|150");
            people(page("Составы сейчас",roster),roster);
            roster.Name="LeagueRoster86";
            var stats=Table("Хоккеист|196","Клуб|173","И|45","Г|43","П|43","О|44","Бр.|49","Лёд|85","ГБ|45","ГМ|45","Лёд Б|76","Лёд М|76",
                "Старт|64","В|46","Броски|76","Сейвы|68","Проп.|64","ОБ%|69","КН|62","Сух.|53","Штр.|55");
            var statsPage=page("Игроки и лидеры",stats);people(statsPage,stats);
            var part=Choice(new[]{"Регулярный чемпионат","Плей-офф"},213);
            var metric=Choice(new[]{"Бомбардиры","Снайперы","Ассистенты","Защитники · очки","Вратари · сейвы","Вратари · победы","Новички · оценка","Ледовое время"},205);
            var split=new CheckBox{Text="По клубам",AutoSize=true,Margin=new Padding(8,10,5,4)};
            var note=Label("");
            statsPage.Controls.Add(Row(part,metric,split,note));
            var playoffs=Table("Раунд|216","Клуб|201","Серия|81","Соперник|201","Победитель или следующая игра|308");
            var cupPage=page("Плей-офф",playoffs);
            var cupText=Label("");
            cupPage.Controls.Add(Row(cupText));
            var market=Table("Дата|110","Сделка|130","Получили|195","Отдали|178","Переход|248","Доплата|104");
            page("Переходы",market);
            var awards=Table("Показатель|355","Клуб или игрок|379","Результат|255");
            page("Награды и рекорды",awards);
            var champions=Table("Сезон|148","Чемпион|278","Финал|104","Финалист|278");
            champions.Name="Champions86";
            var winners=page("Чемпионы",champions);
            var outcome=Label("");
            winners.Controls.Add(Row(outcome));
            var coaches=Table("Тренер|265","Минуты|132","Разница xG за 60 минут|250");
            var staff=page("Вклад тренера",coaches);

            void rows(ListView list,IEnumerable<string[]> source)
            {
                list.BeginUpdate();list.Items.Clear();
                list.Items.AddRange(source.Select(r=>new ListViewItem(r)).ToArray());list.EndUpdate();
            }
            void redraw()
            {
                if(updating)return;
                var d=current();
                bool junior=d.League==History5.M,nhl=d.League==History5.N,major=nhl || d.League==History5.K;
                var history=d.Champions86??Array.Empty<string[]>();
                var champ=history.FirstOrDefault(x=>x[0]==Career.SeasonName(data.Year));
                string phase=champ!=null?"Чемпион · "+champ[1]:d.Stage86<0?"Пауза":Phase82(d,d.Stage86);
                status.Text=phase;
                rows(champions,history);
                outcome.Text=d.Cup+"   ·   "+(history.Length==0?"Завершённых финалов пока нет.":"Итоги карьеры по выбранный сезон включительно.");
                var groups=d.Groups.ToDictionary(x=>x.Club);
                var filtered=d.Table.Where(x=>region.SelectedIndex<=0 || groups[x.Club].Conference==region.Text || groups[x.Club].Division==region.Text);
                Fill(ladder,filtered.Select((t,i)=>{
                    var r=groups[t.Club];
                    return Item(t,i+1,name(t.Club),r.Conference??"—",r.Division??"—",t.Played,t.Wins,t.Played-t.Wins,t.Goals+"–"+t.Against,t.Points,r.Seed??"—");
                }),x=>((RankRow)x).Club.ToString());
                ladder.Columns[9].Width=nhl?157:0;
                zone.Text=data.Year!=data.CurrentYear?"Дважды нажмите на клуб, чтобы открыть его статистику за выбранный сезон.":nhl?"Три места в дивизионе и две уайлд-кард на конференцию. Поражения включают ОТ и Б.":"Дважды нажмите на клуб, чтобы открыть его состав.";
                Fill(schedule,d.Calendar.Where(g=>(matches(g.Home)||matches(g.Away)) && (stage.SelectedIndex==0 ||
                    stage.SelectedIndex==1 && g.Stage==1 || stage.SelectedIndex==2 && g.Stage>1 || stage.SelectedIndex==3 && g.Stage==0))
                    .Select(g=>Item(g,Date(g.Day),name(g.Home),g.Future24?"—":g.Goals+" : "+g.Against,name(g.Away),
                        Phase82(d,g.Stage),g.Future24?"Ожидается":g.Forfeit?"Технический":g.Replay?"Повтор":"Сводка")),
                    x=>((GameRow)x).Key??"future"+((GameRow)x).Day+"/"+((GameRow)x).Home);
                var pairs=d.Bracket!=null?d.Bracket.Where(s=>matches(s.Home)||matches(s.Away))
                    .Select(s=>new[]{Phase82(d,s.Stage),name(s.Home),s.A+" : "+s.B,name(s.Away),
                        s.Winner>=0?name(s.Winner):s.Next>=0?Date(s.Next):"—"}).ToArray():
                    d.Calendar.Where(g=>g.Stage>1 && (matches(g.Home)||matches(g.Away)))
                    .GroupBy(g=>new{g.Stage,A=Math.Min(g.Home,g.Away),B=Math.Max(g.Home,g.Away)})
                    .OrderBy(g=>g.Key.Stage).ThenBy(g=>g.First().Day).Select(g=>SeriesLine82(d,g,name)).ToArray();
                rows(playoffs,pairs);
                cupText.Text=d.Cup+"   ·   "+(pairs.Length==0?"Пары ещё не определены для выбранных клубов.":"Счёт по победам в каждой серии.");
                var squad=junior?d.Youth.Where(p=>matches(p.Club) && includes(p.Name)).OrderBy(p=>p.Name)
                    .Select(p=>Item(p.Id,p.Name,name(p.Club),p.Position,p.Age,index36.TryGetValue(p.Id,out var jr)?Rating82(jr):"—","Школа","—")):
                    pool.Where(p=>(!p.Extra36 || nhl && p.Reserve86) && !p.Rights24 && (d.CurrentTeams86??idList).Any(t=>matches(t) && p.Plays24(t)) && includes(p.Name))
                    .OrderBy(x=>x.Reserve86).ThenBy(x=>x.Name).Select(p=>Item(p.Id,p.Name,name(p.LoanTo24>=0?p.LoanTo24:p.Team),p.Position,p.Age,Rating82(p),
                        p.LoanTo24>=0?"Командирован · "+Team(p.Team):Team(p.Team),p.Back>data.Through?"Вне игры до "+Date(p.Back):p.Reserve86?"Резерв НХЛ":"В заявке"));
                Fill(roster,squad,x=>(string)x);
                int mode=metric.SelectedIndex;
                int value(StatRow p)=>mode==1?p.Goals:mode==2?p.Assists:mode==4?p.Saves:mode==5?p.Wins:mode==7?p.Ice:p.Goals+p.Assists;
                bool keepers=mode==4 || mode==5;
                bool eligible(StatRow p)=>keepers?p.Keeper:mode==6?p.Rookie:mode==3?p.Defender:mode==7 || !p.Keeper;
                var entries=d.Players.Where(p=>matches(p.Club) && includes(p.Name) && p.Cup==(part.SelectedIndex==1) && eligible(p));
                if(!split.Checked)entries=entries.GroupBy(p=>p.Id).Select(StatRow.Total);
                // Keep the most relevant columns visible without horizontal scrolling.
                for(int i=3;i<stats.Columns.Count;i++)
                {
                    var column=stats.Columns[i];
                    bool goalie=i>=12 && i<=19;
                    bool hidden=keepers?!goalie && i!=7:goalie && mode!=6 && mode!=7;
                    if(!major && (i==6 || i>=8 && i<=11 || i==20))hidden=true;
                    if(column.Tag==null)column.Tag=column.Width;
                    column.Width=hidden?0:(int)column.Tag;
                }
                string role(StatRow p)=>p.Keeper?"ВР":p.Defender?"ЗАЩ":"НАП";
                Fill(stats,entries.OrderByDescending(value).ThenByDescending(p=>p.Goals).ThenBy(p=>p.Games).ThenBy(p=>p.Name).Select(p=>{
                    bool g=p.Keeper,dec=g && p.Decisions==p.Games;
                    int faced=p.Saves+p.Against;
                    return Item(p.Id,p.Name+" · "+role(p),name(p.Club),p.Games,p.Goals,p.Assists,p.Goals+p.Assists,
                        !g && major?p.Shots.ToString():"—",MatchPlayer.Clock(p.Ice),major&&!g?p.Ppg.ToString():"—",major&&!g?p.Shg.ToString():"—",
                        major&&!g?MatchPlayer.Clock(p.Power):"—",major&&!g?MatchPlayer.Clock(p.Kill):"—",
                        dec?p.Starts.ToString():"—",dec?p.Wins.ToString():"—",g?faced.ToString():"—",g?p.Saves.ToString():"—",
                        g?p.Against.ToString():"—",g && faced>0?(100.0*p.Saves/faced).ToString("F2"):"—",
                        g && p.Ice>0?(3600.0*p.Against/p.Ice).ToString("F2"):"—",dec?p.Shutouts.ToString():"—",major?p.Penalty.ToString():"—");
                }),x=>(string)x);
                note.Text=mode==6?"По возрасту и известным предыдущим сезонам.":keepers?"КН — пропущено за 60 минут.":"ГБ / ГМ — голы в большинстве и меньшинстве.";
                rows(market,d.Moves.Where(r=>(team()<0 || r[4].Contains(name(team()))) && includes(r[2]+" "+r[3])));
                rows(awards,d.Honours.Where(r=>includes(r[1])));
                if(d.Coaches==null){if(tabs.TabPages.Contains(staff))tabs.TabPages.Remove(staff);}
                else {if(!tabs.TabPages.Contains(staff))tabs.TabPages.Add(staff);rows(coaches,d.Coaches);}
            }
            void reset()
            {
                updating=true;var d=current();idList=d.Table.Select(x=>x.Club).ToArray();
                club.Items.Clear();club.Items.Add("Все клубы");club.Items.AddRange(idList.Select(name).ToArray());club.SelectedIndex=0;
                region.Items.Clear();region.Items.Add("Вся лига");
                region.Items.AddRange(d.Groups.Select(x=>x.Conference).Concat(d.Groups.Select(x=>x.Division))
                    .Where(x=>!String.IsNullOrEmpty(x)).Distinct().ToArray());
                region.SelectedIndex=0;region.Visible=region.Items.Count>1;
                updating=false;redraw();
            }
            ladder.DoubleClick+=(a,b)=>{if(Selected(ladder) is RankRow row){club.SelectedIndex=Array.IndexOf(idList,row.Club)+1;tabs.SelectedIndex=data.Year!=data.CurrentYear?3:2;if(data.Year!=data.CurrentYear)split.Checked=true;}};
            division.SelectedIndex=Math.Max(0,Math.Min(data.Divisions.Length-1,initial));
            division.SelectedIndexChanged+=(a,b)=>reset();
            yearPick.SelectedIndexChanged+=(a,b)=>{
                if(yearPick.SelectedIndex<0 || changeYear==null)return;
                int index=division.SelectedIndex,y=years[yearPick.SelectedIndex];
                f.Close();changeYear(y,index);
            };
            foreach(var input in new[]{club,stage,part,metric,region})input.SelectedIndexChanged+=(a,b)=>redraw();
            search.TextChanged+=(a,b)=>redraw();split.CheckedChanged+=(a,b)=>redraw();reset();
            f.Tag=new Action<SeasonData,PlayerRow[]>((next,players14)=>{
                if(next==null || division.SelectedIndex<0 || division.SelectedIndex>=next.Divisions.Length)return;
                int t=team();string r=region.Text;
                data=next;pool=players14;index36=pool.ToDictionary(p=>p.Id,StringComparer.Ordinal);
                heading.Text="Обзор лиг   /   "+Career.SeasonName(data.Year)+"      ·      На "+Date(data.Through);
                if(!idList.SequenceEqual(current().Table.Select(x=>x.Club)))
                {
                    reset();
                    club.SelectedIndex=Array.IndexOf(idList,t)+1;
                    region.SelectedIndex=Math.Max(0,region.Items.IndexOf(r));
                }
                redraw();
            });
            f.FormClosed+=(a,b)=>{if(!tabs.TabPages.Contains(staff))staff.Dispose();};
            return f;
        }
    }

    internal partial class Office
    {
        PlayerRow[] LocalPool24()=>game.PublicPool24().Select(p=>new PlayerRow{Id=p.Id,Name=p.Name,Team=p.Team,Position=p.Position,
                Rating=game.Mid36(p),RatingText36=game.Rating36(p),Age=p.DisplayAge344(game.Date),Back=p.ReturnDay,
                Actions=game.Club!=p.Team?PlayerOptions231.Scout:PlayerOptions231.None,
                Rights24=game.Rights73(p),LoanTo24=p.AffiliateId>0?Registry7.VSlot(p.AffiliateId):-1}).ToArray();
        void Overview24()=>OpenSeason82(game.SeasonYear,Nhl82.Is(game.Club)?3:game.Lower7(game.Club)?1:0);
        void OpenSeason82(int year,int initial)
        {
            var listed=LocalPool24();
            var pool=listed.Concat(Projection.Additional36(game,listed.Select(x=>x.Id))).ToArray();
            var view=CoopDesk.SeasonWindow24(Projection.Year(game,year),initial,pool,
                id=>{var b=Projection.Replay(game,id);if(b!=null)ShowDesk(new CoopReplay(b));},
                (id,k)=>{
                    var p=Projection.Inspectable36(game,game.Club,id);
                    if(p==null)return;
                    if(k==0)OpenProfile(p,this);
                    else if(k==1)OpenScoutPickerV2(p);
                    else if(k==3)OpenPlayerHistory(p);
                    else if(p.Team==game.Club && Projection.Actions82(game,p).HasFlag(PlayerOptions231.Renew))OpenRenewal41(p);
                    else if(OfferIssue36(p) is string issue)Desk14.Note(this,issue,p.Name);
                    else OpenNegotiation36(p);
                },OpenSeason82,(list,point,id)=>ShowActions42(list,point,id));
            ShowDesk(view,()=>{
                var updated=LocalPool24();
                ((Action<SeasonData,PlayerRow[]>)view.Tag)(Projection.Year(game,year),
                    updated.Concat(Projection.Additional36(game,updated.Select(x=>x.Id))).ToArray());
            });
        }
    }
}
