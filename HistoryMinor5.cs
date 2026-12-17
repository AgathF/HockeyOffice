using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Feeder5
    {
        internal string Name,League,Division,Playoff,Trophy;
        internal int Id,Games,For,Against,Wins,Points,Rank;
        internal string Label {get{return League+" · "+Name;}}
        internal void Round(int stage,int wins,int games)
        {
            if(stage==0){Playoff="—";return;}
            Playoff=(League==History5.M?Career.JuniorPhase41(stage):Career.StageName(stage+1))+" "+wins+":"+(games-wins);
            if(wins==4 && stage==(League==History5.M?5:4))Trophy=League==History5.M?"Кубок Харламова":"Кубок Петрова";
        }
    }

    public partial class Career
    {
        internal Feeder5 MinorClub5(string league,int id,int year)
        {
            if(league==History5.V)
            {
                var table=VhlTable(year);
                int place=Array.FindIndex(table,x=>x.Id==id);
                if(place<0)return null;
                var t=table[place];
                var row=new Feeder5{League=league,Id=id,Name=Affiliate.NameOf(id),Games=t.Games,For=t.For,Against=t.Against,
                    Wins=t.Wins,Points=t.Points,Rank=place+1,Division="—"};
                var games=VhlGames.Where(g=>g.Year==year && (g.Home==id || g.Away==id) && g.Stage>0);
                int round=games.Select(g=>g.Stage).DefaultIfEmpty().Max();
                row.Round(round,games.Count(g=>g.Stage==round && g.Winner==id),games.Count(g=>g.Stage==round));
                return row;
            }
            var matches=JuniorGames41.Where(g=>g.Year==year).ToArray();
            var standings=JuniorStandings41(year,matches);
            var team=standings.First(x=>x.Id==id);
            int rank=standings.TakeWhile(x=>x.Id!=id).Count(x=>x.East==team.East && x.Gold==team.Gold)+1;
            var junior=new Feeder5{League=league,Id=id,Name=History5.School(id),Games=team.Played,For=team.For,Against=team.Against,
                Wins=team.RW+team.OTW+team.SOW,Points=team.Points,Rank=rank,Division=(team.East?"Восток":"Запад")+(team.Gold?" · Зол.":" · Сер.")};
            var cup=matches.Where(g=>(g.Home==id || g.Away==id) && g.Stage>0);
            int stage=cup.Select(g=>g.Stage).DefaultIfEmpty().Max();
            junior.Round(stage,cup.Count(g=>g.Stage==stage && g.Winner==id),cup.Count(g=>g.Stage==stage));
            return junior;
        }
    }

    internal sealed partial class HistoryDesk5
    {
        readonly Feeder5[] minors=Affiliate.All.Select(t=>new Feeder5{Id=t.Id,League=History5.V,Name=t.Name})
            .Concat(History5.Junior.Select(t=>new Feeder5{Id=t.Key,League=History5.M,Name=t.Value}))
            .OrderBy(x=>x.League).ThenBy(x=>x.Name).ToArray();
        void OpenMinor(Feeder5 t)
        {
            if(t==null)return;
            updating=true;clubPick.SelectedIndex=c.OfficeNames7().Length+Array.IndexOf(minors,t);updating=false;
            Navigate(3,0);
        }
        void FeederRow(SortableTable grid,int y,Feeder5 club)
        {
            var t=c.MinorClub5(club.League,club.Id,y);
            if(t==null)return;
            var deals=moves.Where(x=>x.Year==y && x.Has(t)).ToList();
            var players=c.Stats5(y).Rows.Where(x=>x.League==t.League && x.Team==t.Id && x.Games>0);
            var details=new List<string>{t.Label+"   /   "+Career.SeasonName(y)+(t.League==History5.M?"   /   Место в дивизионе":""),
                "Лидеры   ·   "+string.Join("    /    ",players.Where(p=>!p.Goalie && p.Points>0).OrderByDescending(p=>p.Points)
                    .Take(3).Select(x=>x.StageName+" · "+x.Label).DefaultIfEmpty("—")),
                "Вратари   ·   "+string.Join("    /    ",players.Where(p=>p.Goalie).OrderByDescending(p=>p.Games).Take(3).Select(x=>x.Label).DefaultIfEmpty("—")),
                "Отдельные данные о тренерах и ведомости не ведутся."};
            details.AddRange(deals.Take(5).Select(x=>History5.Date(x.Day)+"   ·   "+x.Side(false)+"   ·   "+x.Route));
            Row(grid,new Result5{Year=y,Team=-1,Minor=t,Text=string.Join("\r\n",details)},Career.SeasonName(y),t.Name,t.Games>0?t.Rank.ToString():"—",
                t.Division,t.Games,t.Wins,t.Games-t.Wins,t.For+":"+t.Against,t.Points,t.Playoff,deals.Count,"—",t.Trophy??"—");
        }
        void ClubMoves(Result5 row)
        {
            if(row==null)return;
            Navigate(0,row.Year,row.Team);
            if(row.Minor!=null)
            {
                updating=true;
                leagues.SelectedItem=row.Minor.League;
                if(!clubs.Items.Contains(row.Minor.Name))clubs.Items.Add(row.Minor.Name);
                clubs.SelectedItem=row.Minor.Name;
                updating=false;Render();
            }
        }
    }
}
