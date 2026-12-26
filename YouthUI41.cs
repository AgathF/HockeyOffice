using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        private SortableTable AcademyGrid41(TabControl tabs, string title, string key, string headings, params int[] widths)
        {
            var page = new TabPage(title) { BackColor = Color.White, Padding = new Padding(0) };
            tabs.TabPages.Add(page);
            var grid = new SortableTable { Dock = DockStyle.Fill, ForeColor = ink, BorderStyle = BorderStyle.None };
            SetupTable(grid);
            string[] cols=headings.Split('|');
            for(int i=0;i<cols.Length;i++) grid.Columns.Add(cols[i],widths[i]);
            page.Controls.Add(grid);
            TrackTable41(grid,"academy."+key);
            return grid;
        }

        private static ListViewItem AcademyRow41(ListView grid, object tag, params object[] values)
        {
            var row=new ListViewItem(values.Select(x=>x.ToString()).ToArray()) { Tag=tag };
            if(grid.Items.Count%2!=0) row.BackColor=Color.FromArgb(241,246,251);
            grid.Items.Add(row);
            return row;
        }

        private void OpenAcademy41(string focusId=null)
        {
            const string title="МХЛ и академия";
            if(FocusDesk(title)) {
                if(focusId!=null) (Desks.First(d=>d.Text==title).Tag as Action<string>)?.Invoke(focusId);
                return;
            }
            var f=new Form { Text=title, ClientSize=new Size(1070,660), MinimumSize=new Size(700,470), Font=Font, BackColor=Color.White };
            var banner=new Label { Dock=DockStyle.Top, AutoSize=false, Height=Math.Max(46,Font.Height+24),
                BackColor=ink, ForeColor=Color.White, TextAlign=ContentAlignment.MiddleLeft,
                AutoEllipsis=true, Padding=new Padding(12,4,8,4) };
            var filters=new FlowLayoutPanel { Dock=DockStyle.Top, AutoSize=true, Padding=new Padding(6), BackColor=Color.FromArgb(230,239,247) };
            var footer=new FlowLayoutPanel { Dock=DockStyle.Bottom, AutoSize=true, Padding=new Padding(6,4,6,6) };
            Func<string,Button> button=text=>ClubUi.ActiveColor(new Button { Text=text, AutoSize=true, BackColor=blue, ForeColor=Color.White,
                FlatStyle=FlatStyle.Flat, Padding=new Padding(7,3,7,3) },blue);
            var call=button("Вызвать в КХЛ");
            var actions=button("Перевести в фарм");
            var profile=button("Характеристики");
            var funding=button("Финансирование школы");
            var own=button("Мой клуб");
            var market=button("Рынок молодёжи");
            var mentors=button("Наставники");
            footer.Controls.AddRange(new Control[]{market,mentors,call,actions,profile,funding});
            var info=new TextBox { ReadOnly=true, Dock=DockStyle.Bottom, Multiline=true, ScrollBars=ScrollBars.Vertical,
                ForeColor=ink, BackColor=Color.FromArgb(238,245,251), BorderStyle=BorderStyle.FixedSingle, Height=Math.Max(96,Font.Height*5+10) };

            var clubs=Career.JuniorClubs41();
            var names=clubs.ToDictionary(c=>int.Parse(c[0]),c=>c[1]);
            var team=Choice(clubs.Select(c=>c[1]+(int.Parse(c[2])==game.Club ? "  ·  мой клуб" : "")).ToArray());
            team.Width=270;
            int first=Array.FindIndex(clubs,c=>int.Parse(c[2])==game.Club);
            if(first>=0) team.SelectedIndex=first;
            own.Enabled=first>=0;
            int season=game.SeasonYear;
            var year=Choice(Enumerable.Range(2026,season-2025).Reverse().Select(Career.SeasonName).ToArray());
            year.Width=115;
            var pos=Choice(new[]{"Все амплуа","Нападающий","Защитник","Вратарь"});
            pos.Width=156;
            var stage=Choice(new[]{"Регулярный сезон","Плей-ин","Плей-офф"});
            stage.Width=184;
            filters.Controls.AddRange(new Control[]{team,year,stage,pos,own});
            var tabs=new TabControl { Dock=DockStyle.Fill };
            var roster=AcademyGrid41(tabs,"Состав","team","Хоккеист|Амплуа|Возраст|Оценка|Рост, см|Вес, кг|И|Минуты|Форма|Готовность",
                193,128,81,81,79,73,48,82,72,172);
            var stats=AcademyGrid41(tabs,"Статистика","stat","Хоккеист|Амплуа|И|Г|П|О|Минуты|Мин/игра|Броски|Сейвы|ПШ|% ОБ|КН",
                194,128,48,45,45,45,82,89,80,74,50,73,62);
            var calendar=AcademyGrid41(tabs,"Матчи","games","Дата|Этап|Хозяева|Гости|Счёт|Результат",
                122,225,230,230,91,135);
            var tablePage=new TabPage("Таблица и Кубок Харламова");
            tabs.TabPages.Add(tablePage);
            var table=new TextBox { Dock=DockStyle.Fill, ReadOnly=true, Multiline=true, WordWrap=false, ScrollBars=ScrollBars.Both,
                BackColor=Color.White, ForeColor=ink, BorderStyle=BorderStyle.None, Font=new Font(FontFamily.GenericMonospace, Math.Max(9,Font.Size)) };
            tablePage.Controls.Add(table);
            var rowHeight=new ImageList { ImageSize=new Size(1,Math.Max(25,Font.Height+6)) };
            roster.SmallImageList=stats.SmallImageList=calendar.SmallImageList=rowHeight;
            f.FormClosed+=delegate { rowHeight.Dispose(); table.Font.Dispose(); };
            f.Controls.Add(tabs);
            f.Controls.Add(info);
            f.Controls.Add(footer);
            f.Controls.Add(filters);
            f.Controls.Add(banner);

            bool busy=false;
            Func<int> selectedTeam=()=>int.Parse(clubs[Math.Max(0,team.SelectedIndex)][0]);
            mentors.Click+=(s,e)=>OpenCoachDesk9(school:selectedTeam());
            Func<int> selectedYear=()=>tabs.SelectedIndex==0 ? season : season-Math.Max(0,year.SelectedIndex);
            Func<ListView,object> selected=g=>g.SelectedItems.Count==1 ? g.SelectedItems[0].Tag : null;
            Func<Player> pick=delegate {
                if(tabs.SelectedIndex==0) return selected(roster) as Player;
                var stat=tabs.SelectedIndex==1 ? selected(stats) as JuniorStat41 : null;
                return stat==null ? null : game.YouthMarket9().FirstOrDefault(p=>p.Id==stat.Id);
            };
            Func<Player,string> restriction=delegate(Player p) {
                if(p.Team!=game.Club) return "В фарм можно перевести только своего воспитанника.";
                if(p.AgeIn(game.SeasonYear)<18) return "Перевод в фарм доступен с 18 лет.";
                if(p.ReturnDay>game.Day) return "До выздоровления перевод недоступен.";
                if(p.LastFarmGame==game.Day) return "Сегодня уже играл. Перевод доступен со следующего дня.";
                return "";
            };
            Action describe=delegate {
                if(busy) return;
                int view=tabs.SelectedIndex;
                Player p=pick();
                bool up=p==null || !p.Called9;
                call.Text=up?"Вызвать в КХЛ":"Вернуть в МХЛ";
                call.Visible=view<2;
                call.Enabled=p!=null && game.Movement9(game.Club,p,up)==null;
                actions.Visible=view==0 && up;
                actions.Enabled=p!=null && view==0 && restriction(p)=="";
                profile.Visible=view<2;
                profile.Enabled=p!=null;
                if(view==3)
                    info.Text="И — игры, В — победы, О — очки. Победа приносит 2 очка, поражение в овертайме или по буллитам — 1. Внизу таблицы показаны серии и лучшие бомбардиры.";
                else if(view==2)
                    info.Text="Счёт указан в порядке хозяева — гости. Цвет и итог относятся к выбранному клубу. ОТ — овертайм, Б — буллиты. Для следующих сезонов используется календарь 2026/27.";
                else if(view==1)
                {
                    var r=selected(stats) as JuniorStat41;
                    info.Text=(r==null ? "На выбранном этапе пока нет игр по этому фильтру." :
                        r.Name+"  ·  "+Career.SeasonName(r.Year)+"  ·  "+names[r.Team]+"  ·  "+stage.Text+"\r\n"+
                        (r.Shots>0 ? "Броски — броски по воротам. ПШ — пропущено шайб. % ОБ — доля отражённых бросков. КН — среднее число пропущенных за 60 минут." :
                        "И — игры, Г — голы, П — передачи, О — очки. Мин/игра — среднее время на льду.")+
                        (p==null ? "\r\nИгрок уже покинул МХЛ. Сохранена статистика выбранного сезона." : ""));
                }
                else if(p==null) info.Text="В выбранной команде нет хоккеистов по этому фильтру.";
                else info.Text=(game.Movement9(game.Club,p,up)??(up?"Доступен вызов · ставка основы 1 млн ₽/год.":"Доступен возврат в МХЛ."))+
                    "  ·  "+(p.Registered9?"заявлен":"школа вне заявки")+"\r\n"+
                    p.Name+"  ·  "+p.AgeText344(game.Date)+"  ·  "+p.MeasurementsText()+"  ·  "+game.YouthTerms9(p)+
                    (p.Id.StartsWith("intake-") ? "  ·  Выпускник игровой школы" : "")+"\r\n"+
                    game.JuniorLine41(p,season)+"\r\n"+
                    game.YouthTip9(p)+"\r\n"+
                    (restriction(p)=="" ?
                    "Перевод в фарм освобождает место в МХЛ. Хоккеист продолжит развитие в резерве." : restriction(p));
            };

            Action render=delegate {
                if(busy || f.IsDisposed) return;
                busy=true;
                int view=tabs.SelectedIndex;
                ListView grid=view==0 ? roster : view==1 ? stats : calendar;
                object keep=selected(grid);
                ListViewItem focus=null;
                grid.BeginUpdate();
                try
                {
                    if(game.SeasonYear>season)
                    {
                        int old=year.SelectedIndex, last=season;
                        while(season<game.SeasonYear) year.Items.Insert(0,Career.SeasonName(++season));
                        year.SelectedIndex=old<=0 ? 0 : old+season-last;
                    }
                    year.Visible=view!=0;
                    stage.Visible=view==1;
                    pos.Visible=view<2;
                    team.Visible=own.Visible=view!=3;
                    int id=selectedTeam(), yr=selectedYear();
                    string[] club=clubs[team.SelectedIndex];
                    int parent=int.Parse(club[2]);
                    banner.Text=(view==3 ? "МХЛ    /    "+Career.SeasonName(yr) :
                        club[1]+"   ·   "+club[3]+"   /   "+club[4]+"   ·   "+(parent<0 ? "Нет прямой связи с КХЛ" : Hockey.Clubs[parent]))+
                        "     ·     "+game.DateOf(game.Day);
                    if(view==3)
                    {
                        string text=game.JuniorTable41(yr);
                        if(text!=table.Text) { table.Text=text; table.Select(0,0); table.ScrollToCaret(); }
                        return;
                    }
                    grid.Items.Clear();
                    IEnumerable<JuniorStat41> rows=game.JuniorStats41.Where(s=>s.Team==id && s.Year==yr);
                    if(view==0)
                    {
                        var totals=rows.ToLookup(s=>s.Id);
                        foreach(var p in game.Youth41.Concat(game.Players.Where(x=>x.Called9)).Where(p=>p.JuniorClub41==id && !p.Retired && (pos.SelectedIndex==0 || p.Position==pos.Text)).OrderByDescending(p=>game.Mid36(p)).ThenBy(p=>p.Name))
                        {
                            p.PreparePhysique();
                            string status=p.ReturnDay>game.Day ? "Допуск ≈ "+game.Return63(p) : p.LastFarmGame==game.Day ? "Сегодня играл" : "Готов";
                            var row=AcademyRow41(grid,p,p.Name,p.Position,p.DisplayAge344(game.Date),game.Rating36(p),p.HeightCm,p.WeightKg.ToString("0.#"),
                                totals[p.Id].Sum(s=>s.Games),totals[p.Id].Sum(s=>s.Minutes),p.Rhythm.ToString("F0"),status);
                            if(p.ReturnDay>game.Day) row.ForeColor=Color.Firebrick;
                            if(p==keep) focus=row;
                        }
                    }
                    if(view==1)
                    {
                        foreach(var s in rows.Where(s=>s.Stage==stage.SelectedIndex && (pos.SelectedIndex==0 || s.Position==pos.Text))
                            .OrderByDescending(s=>s.Goals+s.Assists).ThenByDescending(s=>s.Games))
                        {
                            bool g=s.Shots>0;
                            var row=AcademyRow41(grid,s,s.Name,s.Position,s.Games,g ? "—" : s.Goals.ToString(),
                                g ? "—" : s.Assists.ToString(),g ? "—" : (s.Goals+s.Assists).ToString(),s.Minutes,
                                (s.Minutes/(double)s.Games).ToString("F1"),g ? s.Shots.ToString() : "—",
                                g ? (s.Shots-s.Against).ToString() : "—",g ? s.Against.ToString() : "—",
                                g ? (100.0*(s.Shots-s.Against)/s.Shots).ToString("F1") : "—",g ? (60.0*s.Against/s.Minutes).ToString("F2") : "—");
                            if(s==keep) focus=row;
                        }
                    }
                    if(view==2)
                    {
                        foreach(var m in game.JuniorCalendar41(yr,id).OrderBy(g=>g.Day))
                        {
                            string extra=m.Extra==1 ? " ОТ" : m.Extra==2 ? " Б" : "";
                            var row=AcademyRow41(grid,m,game.DateOf(m.Day),Career.JuniorPhase41(m.Stage),names[m.Home],names[m.Away],
                                m.A<0 ? "—" : m.A+":"+m.B+extra,m.A<0 ? "Предстоит" : m.Winner==id ? "Победа" : "Поражение");
                            if(m.A>=0) row.ForeColor=m.Winner==id ? Color.FromArgb(20,115,74) : Color.Firebrick;
                            var last=keep as JuniorGame41;
                            if(last!=null && last.Day==m.Day || last==null && focus==null && m.A<0) focus=row;
                        }
                    }
                    if(focus==null && grid.Items.Count>0) focus=grid.Items[0];
                    if(focus!=null) focus.Selected=true;
                }
                finally
                {
                    grid.EndUpdate();
                    if(focus!=null) focus.EnsureVisible();
                    busy=false;
                    describe();
                }
            };
            foreach(var combo in new[]{team,year,pos,stage}) combo.SelectedIndexChanged+=delegate { render(); };
            tabs.SelectedIndexChanged+=delegate { render(); };
            foreach(var grid in new[]{roster,stats})
            {
                grid.SelectedIndexChanged+=delegate { describe(); };
            }
            own.Click+=delegate { if(first>=0) team.SelectedIndex=first; };
            market.Click+=delegate { OpenYouthMarket9(pick()?.Id); };
            profile.Click+=delegate { Player p=pick(); if(p!=null) OpenAttributes(p); };
            funding.Click+=delegate { OpenFunding41(); };
            call.Click+=delegate {var player=pick();if(player==null)return;string result=Decide231(NewOrder231(player.Called9?"returnMhl":"callMhl",player));render();info.Text=result+"\r\n"+info.Text;};
            actions.Click+=delegate {
                var p=pick();
                if(p==null || restriction(p)!="" || !game.Youth41.Contains(p)) return;
                string result=Decide231(NewOrder231("graduate",p));
                render();
                info.Text=result+"\r\n"+info.Text;
            };
            Action<string> reveal=id=>{
                var p=game.Youth41.Concat(game.Players.Where(x=>x.Called9)).FirstOrDefault(x=>x.Id==id);
                if(p==null) return;
                tabs.SelectedIndex=0;
                pos.SelectedIndex=0;
                team.SelectedIndex=Array.FindIndex(clubs,c=>int.Parse(c[0])==p.JuniorClub41);
                render(); FocusRow42(roster,id);
            };
            f.Tag=reveal;
            f.Shown+=delegate { if(focusId==null) render(); else reveal(focusId); };
            ShowDesk(f,render);
        }
    }
}
