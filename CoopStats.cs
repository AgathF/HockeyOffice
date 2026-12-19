using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed class SeasonData
    {
        public int Year;
        public Division24[] Divisions;
        [ScriptIgnore] public StatRow[] Players=>Divisions[0].Players;
        [ScriptIgnore] public GameRow[] Calendar=>Divisions[0].Calendar.Where(g=>!g.Future24 && g.Stage>0).ToArray();
        [ScriptIgnore] public string[][] Coaches=>Divisions[0].Coaches;
    }
    internal sealed class StatRow
    {
        public string Id,Name;
        public bool Cup,Keeper;
        public int Club,Games,Goals,Assists,Shots,Ice,Saves,Against,Penalty;
    }

    internal sealed partial class CoopDesk
    {
        readonly ComboBox season=Choice(new string[0],145), division24=Choice(new[]{History5.K,History5.V},105);
        int previousYear24;
        void DrawTable24()
        {
            if(State==null)return;
            var rows=division24.SelectedIndex==1?State.League.Lower24:State.League.Table;
            if(rows!=null)Fill(table,rows.Select((t,i)=>Item(t,i+1,Team(t.Club),t.Played,t.Wins,t.Goals+"–"+t.Against,t.Points)),x=>((RankRow)x).Club.ToString());
        }
        void ShowSeason()=>Fetch(new Query{Kind="season",Year=2026+Math.Max(0,season.SelectedIndex)});
        internal void ShowTotals(SeasonData s)
        {
            var f=SeasonWindow24(s,division24.SelectedIndex,State.League.Players,
                key=>Fetch(new Query{Kind="game",Target=key}),(id,kind)=>{
                    var p=Person23(id);
                    if(p==null){Info("Игрок завершил карьеру или больше не доступен.",true);return;}
                    if(kind==0)Inspect23(p);
                    else if(kind==1)Scout23(p);
                    else if(kind==3)Fetch(new Query{Kind="seasons51",Target=id});
                    else if(p.Rights24 || p.LoanTo24>=0 || p.Team>=0 && p.Team!=State.Club &&
                       (State.Leagues24?.Lower.Contains(p.Team)==true || State.Leagues24?.Lower.Contains(State.Club)==true))LeagueDialog24(p);
                    else Negotiate23(p,false);
                });
            f.Show(this);
        }

        // All rows come from the same whitelisted projection in both modes.
        internal static Form SeasonWindow24(SeasonData data,int initial,PlayerRow[] pool,Action<string> replay,Action<string,int> use)
        {
            var f=new Form();
            Style(f,"Обзор лиг · "+Career.SeasonName(data.Year),1060,640);
            f.MinimumSize=new Size(705,465);
            var area=Screen.PrimaryScreen.WorkingArea;
            f.Size=new Size(Math.Min(area.Width,f.Width),Math.Min(area.Height,f.Height));
            var tabs=new TabControl{Dock=DockStyle.Fill,Padding=new Point(12,6),Multiline=true};
            var division=Choice(data.Divisions.Select(d=>d.League),116);
            var club=Choice(new[]{"Все клубы"},215);
            var search=Field(181,50);var status=Label("",10,true);
            var upper=Row(division,club,Label("Поиск игрока"),search,status);
            f.Controls.Add(tabs);f.Controls.Add(upper);
            f.Controls.Add(Banner("Обзор сезона   /   "+Career.SeasonName(data.Year)));
            var idList=new int[0];
            bool updating=false;
            Division24 current()=>data.Divisions[division.SelectedIndex];
            int team()=>club.SelectedIndex<=0?-1:idList[club.SelectedIndex-1];
            bool matches(int t)=>team()<0 || t==team();
            bool includes(string name)=>string.IsNullOrWhiteSpace(search.Text) || name.IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0;
            TabPage page(string title,ListView list)
            {
                var tab=new TabPage(title){BackColor=Color.White,Padding=new Padding(5)};
                tab.Controls.Add(list);tabs.TabPages.Add(tab);return tab;
            }
            void people(TabPage tab,ListView list)
            {
                void action(int k)
                {
                    if(!(Selected(list) is string id))return;
                    if(!pool.Any(p=>p.Id==id)){MessageBox.Show(f,"Карточка недоступна. Статистика сезона сохранена.");return;}
                    f.Close();use(id,k);
                }
                tab.Controls.Add(Row(Button("Карточка",()=>action(0),true),Button("Статистика по сезонам",()=>action(3)),
                    Button("Скаутинг",()=>action(1)),Button("Переговоры",()=>action(2))));
                list.DoubleClick+=(a,b)=>action(0);
            }
            var ladder=Table("№|50","Клуб|220","И|70","В|70","Шайбы|105","Очки|88");
            page("Таблица",ladder);
            var schedule=Table("Дата|110","Хозяева|174","Счёт|90","Гости|174","Этап|183","Протокол|120");
            var fixtures=page("Календарь",schedule);
            var stage=Choice(new[]{"Все этапы","Регулярка","Плей-офф","Товарищеские"},175);
            void watch()
            {
                if(!(Selected(schedule) is GameRow g) || g.Future24)return;
                f.Close();replay(g.Key);
            }
            fixtures.Controls.Add(Row(stage,Button("Открыть протокол",watch,true)));
            schedule.DoubleClick+=(a,b)=>watch();
            var roster=Table("Хоккеист|225","Клуб|186","Амплуа|135","Возраст|85","Рейтинг|83","Договор|205");
            people(page("Составы сейчас",roster),roster);
            var stats=Table("Хоккеист|193","Клуб|165","И|49","Г|48","П|48","О|48","Бр.|52","Лёд|88","Сейвы|68","Проп.|64","ОБ%|69");
            var statsPage=page("Игроки и лидеры",stats);people(statsPage,stats);
            var part=Choice(new[]{"Регулярный чемпионат","Плей-офф"},213);
            var metric=Choice(new[]{"Очки","Голы","Передачи","Вратари · сейвы","Время на льду"},188);
            statsPage.Controls.Add(Row(part,metric,Label("Отдельная строка за каждый клуб.")));
            var market=Table("Дата|110","Сделка|130","Получили|195","Отдали|178","Переход|248","Доплата|104");
            page("Переходы",market);
            var awards=Table("Показатель|335","Клуб или игрок|273","Результат|255");
            page("Награды и рекорды",awards);
            var coaches=Table("Тренер|265","Минуты|132","Разница xG за 60 минут|250");
            var staff=page("Вклад тренера",coaches);
            void redraw()
            {
                if(updating)return;
                var d=current();
                status.Text=d.Cup+"   ·   "+d.Table.Length+" клубов";
                Fill(ladder,d.Table.Select((t,i)=>Item(t,i+1,Team(t.Club),t.Played,t.Wins,t.Goals+"–"+t.Against,t.Points)),x=>((RankRow)x).Club.ToString());
                Fill(schedule,d.Calendar.Where(g=>(matches(g.Home)||matches(g.Away)) && (stage.SelectedIndex==0 ||
                    stage.SelectedIndex==1 && g.Stage==1 || stage.SelectedIndex==2 && g.Stage>1 || stage.SelectedIndex==3 && g.Stage==0))
                    .Select(g=>Item(g,Date(g.Day),Team(g.Home),g.Future24?"—":g.Goals+" : "+g.Against,Team(g.Away),
                        g.Stage==0?"Товарищеская":g.Stage==1?"Регулярка":d.Cup+" · "+(g.Stage-1),
                        g.Future24?"Ожидается":g.Forfeit?"Технический":g.Replay?"Повтор":"Сводка")),x=>((GameRow)x).Key??"future"+((GameRow)x).Day+"/"+((GameRow)x).Home);
                Fill(roster,pool.Where(p=>!p.Rights24 && idList.Any(t=>matches(t) && p.Plays24(t)) && includes(p.Name))
                    .OrderBy(x=>x.Name).Select(p=>Item(p.Id,p.Name,Team(p.LoanTo24>=0?p.LoanTo24:p.Team),p.Position,p.Age,p.Rating,
                        p.LoanTo24>=0?"Командирован · "+Team(p.Team):Team(p.Team))),x=>(string)x);
                int value(StatRow p)=>metric.SelectedIndex==1?p.Goals:metric.SelectedIndex==2?p.Assists:
                    metric.SelectedIndex==3?p.Saves:metric.SelectedIndex==4?p.Ice:p.Goals+p.Assists;
                Fill(stats,d.Players.Where(p=>matches(p.Club) && includes(p.Name) && p.Cup==(part.SelectedIndex==1) && (metric.SelectedIndex!=3 || p.Keeper))
                    .OrderByDescending(value).ThenByDescending(p=>p.Goals).Select(p=>Item(p.Id,p.Name,Team(p.Club),p.Games,p.Goals,p.Assists,
                    p.Goals+p.Assists,p.Keeper?"—":p.Shots.ToString(),MatchPlayer.Clock(p.Ice),p.Keeper?p.Saves.ToString():"—",
                    p.Keeper?p.Against.ToString():"—",p.Keeper && p.Saves+p.Against>0?(100.0*p.Saves/(p.Saves+p.Against)).ToString("F1"):"—")),x=>(string)x);
                void rows(ListView list,string[][] source)
                {
                    list.BeginUpdate();list.Items.Clear();
                    list.Items.AddRange(source.Select(r=>new ListViewItem(r)).ToArray());list.EndUpdate();
                }
                rows(market,d.Moves.Where(r=>team()<0 || r[4].Contains(Team(team()))).ToArray());
                rows(awards,d.Honours);
                if(d.Coaches==null)tabs.TabPages.Remove(staff);
                else {if(!tabs.TabPages.Contains(staff))tabs.TabPages.Add(staff);rows(coaches,d.Coaches);}
            }
            void reset()
            {
                updating=true;idList=current().Table.Select(x=>x.Club).ToArray();
                club.Items.Clear();club.Items.Add("Все клубы");club.Items.AddRange(idList.Select(Team).ToArray());club.SelectedIndex=0;
                updating=false;redraw();
            }
            ladder.DoubleClick+=(a,b)=>{if(Selected(ladder) is RankRow row){club.SelectedIndex=Array.IndexOf(idList,row.Club)+1;tabs.SelectedIndex=2;}};
            division.SelectedIndex=Math.Max(0,Math.Min(data.Divisions.Length-1,initial));
            division.SelectedIndexChanged+=(a,b)=>reset();
            foreach(var input in new[]{club,stage,part,metric})input.SelectedIndexChanged+=(a,b)=>redraw();
            search.TextChanged+=(a,b)=>redraw();reset();
            f.FormClosed+=(a,b)=>{if(!tabs.TabPages.Contains(staff))staff.Dispose();};
            return f;
        }
    }

    internal partial class Office
    {
        PlayerRow[] LocalPool24()=>game.PublicPool24().Select(p=>new PlayerRow{Id=p.Id,Name=p.Name,Team=p.Team,Position=p.Position,
                Rating=p.Overall,Age=p.AgeIn(game.SeasonYear),Rights24=game.Rights73(p),LoanTo24=p.AffiliateId>0?Registry7.VSlot(p.AffiliateId):-1}).ToArray();
        void Overview24()
        {
            var view=CoopDesk.SeasonWindow24(Projection.Year(game,game.SeasonYear),game.Lower7(game.Club)?1:0,LocalPool24(),
                id=>{var b=Projection.Replay(game,id);if(b!=null)new CoopReplay(b).Show(this);},
                (id,k)=>{
                    var p=Projection.Visible23(game,game.Club,id);
                    if(p==null)return;
                    if(k==0)OpenProfile(p,this);
                    else if(k==1)OpenScoutPickerV2(p);
                    else if(k==3)OpenPlayerHistory(p);
                    else if(p.Team<0 || p.Team==game.Club)ApproachPlayer(p);
                    else OfferDesk73(p);
                });
            view.Show(this);
        }
    }
}
