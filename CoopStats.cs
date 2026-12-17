using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed class SeasonData
    {
        public int Year;
        public string[][] Coaches;
        public StatRow[] Players;
        public GameRow[] Calendar;
    }
    internal sealed class StatRow
    {
        public string Id, Name;
        public bool Cup;
        public int Club, Games, Goals, Assists, Shots, Ice, Saves, Against, Penalty;
    }
    internal static partial class Projection
    {
        internal static SeasonData Year(Career c,int year)
        {
            var games=c.SeasonMatches(year).Where(g=>g.Stage>0 && g.Period==3).ToArray();
            var players=from game in games
                        from p in game.Squad
                        where p.Played
                        group p by new { p.Id, Club=game.TeamAt(p.Side), Cup=game.Stage>1 } into lines
                        let goals=lines.Sum(p=>p.Goals)
                        let assists=lines.Sum(p=>p.Assists)
                        orderby goals+assists descending,goals descending
                        select new StatRow { Id=lines.Key.Id, Club=lines.Key.Club, Cup=lines.Key.Cup,
                            Name=lines.First().Name, Games=lines.Count(), Goals=goals, Assists=assists,
                            Shots=lines.Sum(p=>p.Shots), Ice=lines.Sum(p=>p.IceSeconds), Saves=lines.Sum(p=>p.Saves),
                            Against=lines.Sum(p=>p.Against), Penalty=lines.Sum(p=>p.Minutes) };
            return new SeasonData { Year=year, Players=players.ToArray(),
                Calendar=games.Select(Summary).Reverse().ToArray(),
                Coaches=CoachImpact.Rows(games,true).Select(x=>x.ToArray()).ToArray() };
        }
    }

    internal sealed partial class CoopDesk
    {
        readonly ComboBox season=Choice(new string[0],145);
        void ShowSeason()
        {
            Fetch(new Query { Kind="season", Year=2026+season.SelectedIndex });
        }
        internal void ShowTotals(SeasonData s)
        {
            var f=new Form();
            Style(f,"Статистика сезона",1000,595); f.MinimumSize=new Size(650,430);
            var tabs=new TabControl { Dock=DockStyle.Fill,Padding=new Point(16,6) };
            f.Controls.Add(tabs);
            f.Controls.Add(Banner(s.Year+" / "+(s.Year+1)+"    ·    Матчей КХЛ   "+s.Calendar.Length));
            foreach(bool cup in new[]{false,true})
            {
                var page=new TabPage(cup?"Плей-офф":"Регулярка");
                var list=Table("Хоккеист|195","Клуб|168","И|52","Г|50","П|50","О|50","Бр.|60","Штр.|63","Лёд|85","Сейвы|82","Проп.|70");
                var choices=Choice(new[]{"Все клубы"}.Concat(Hockey.OpeningClubs),220);
                Action update=()=>Fill(list,s.Players.Where(p=>p.Cup==cup && (choices.SelectedIndex==0 || p.Club==choices.SelectedIndex-1))
                    .Select(x=>Item(x,x.Name,Team(x.Club),x.Games,x.Goals,x.Assists,x.Goals+x.Assists,x.Shots,x.Penalty,
                        MatchPlayer.Clock(x.Ice),x.Saves,x.Against)),x=>((StatRow)x).Id+"@"+((StatRow)x).Club);
                choices.SelectedIndexChanged+=(a,b)=>update();update();
                page.Controls.Add(list);page.Controls.Add(Row(choices,Label("Показатели разделены по клубам игрока.")));
                tabs.TabPages.Add(page);
            }
            var coaches=new TabPage("Вклад тренера");
            var board=Table("Тренер|265","Минуты|132","Разница xG за 60 минут|250");
            foreach(var r in s.Coaches)board.Items.Add(new ListViewItem(r));
            coaches.Controls.Add(board);
            coaches.Controls.Add(Label("Расчёт по всей регулярке с учётом игровых ситуаций.").DockTop());
            tabs.TabPages.Add(coaches);
            var archive=new TabPage("Календарь");
            var matches=Table("Дата|110","Хозяева|178","Счёт|90","Гости|178","Этап|132","Протокол|143");
            Fill(matches,s.Calendar.Select(g=>Item(g,Date(g.Day),Team(g.Home),g.Goals+" : "+g.Against,Team(g.Away),
                g.Stage==1?"Регулярка":"Плей-офф",g.Forfeit?"Тех. результат":g.Replay?"Повтор":"Сводка")),x=>((GameRow)x).Key);
            Action watch=()=>{
                var g=Selected(matches) as GameRow;
                if(g!=null && !Busy){f.Close();Fetch(new Query { Kind="game",Target=g.Key });}
            };
            matches.DoubleClick+=(a,b)=>watch();
            archive.Controls.Add(matches);archive.Controls.Add(Row(Button("Протокол и повтор",watch,true)));
            tabs.TabPages.Add(archive);
            f.Show(this);
        }
    }
}
