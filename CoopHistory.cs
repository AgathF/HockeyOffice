using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        void History(string section)
        {
            string label=Career.SeasonName(year);
            switch(section)
            {
                case "moves":
                    Title(label+"   ·   подтверждённые операции. Поиск по клубу, лиге, игроку или типу.",
                        "Дата|Операция|Игроки / права|Маршрут|Доплата");
                    foreach(var d in History5.Moves(c,year).OrderByDescending(x=>x.Day))
                    {
                        // Do not forward free-form settlement terms, which can include severance.
                        Row(Join("№ "+d.Id+" · "+d.Actor+" · "+d.FromLeague+" → "+d.ToLeague,
                            d.To+" получает "+d.Side(false),d.Side(true)==""?"":d.From+" получает "+d.Side(true),
                            d.Fee==0?"":(d.Fee>0?d.To:d.From)+" платит "+d.Amount),
                            Date(d.Day),d.Kind,d.Side(false),d.Route,d.Amount);
                    }
                    break;
                case "clubs":
                    Clubs(label);
                    break;
                case "awards":
                    var s=c.Closed5(year);
                    var north=c.Closed5(year,History5.N);
                    Title(c.HasNhl82?label+" · КХЛ и НХЛ":s==null?label+" · чемпион ещё не определён":label+" · "+s.Headline,
                        "Награда|Победитель|Клуб / финалист|Результат|Источник");
                    if(north!=null)
                        foreach(var p in north.Prizes.Where(x=>x.Code!="cup-player"))
                            Row(north.Headline,p.Title,p.Name,north.Name(p.Team),p.Result,"НХЛ");
                    else if(c.HasNhl82)
                        foreach(var p in c.Stats5(year).Totals.Where(x=>x.League==History5.N && !x.Goalie)
                            .OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).Take(5))
                            Row("Текущая статистика. Награда ещё не присуждена.",p.StageName,p.Name,p.TeamName,p.Result,"НХЛ · лидеры");
                    if(s!=null)
                    {
                        Row(History5.Summary(c,c.Stats5(year),s,t),"Кубок Гагарина",s.Name(s.Champion),s.Name(s.Runner),s.Score,"Финал");
                        Row("Первое место по итогам регулярного чемпионата.","Кубок Континента",s.Name(s.First));
                        foreach(var p in s.Prizes)
                            Row(Join(p.Title+" · "+p.Name+" · "+p.Result,Awards5.Criteria),p.Title,p.Name,s.Name(p.Team),p.Result,p.Source);
                    }
                    else
                    {
                        Row(Awards5.Criteria,"Критерии наград","После финала");
                        foreach(int stage in new[]{1,2})foreach(var p in c.Stats5(year).Leaders(stage).Take(5))
                            Row("Текущая статистика. Награда ещё не присуждена.",p.StageName,p.Name,p.TeamName,p.Result,"Лидеры");
                    }
                    break;
                case "records":
                case "allrecords":
                    Title(section=="records"?label+" · лучшие показатели":"За всю карьеру · рекорды лиги",
                        "Рекорд|Обладатель|Значение|Категория|Этап");
                    foreach(var league in c.HasNhl82?new[]{History5.K,History5.N}:new[]{History5.K})
                        foreach(var r in Records5.Book(c,section=="records"?year:0,league))
                            Row(Join(r.Info,r.Year>0?Career.SeasonName(r.Year):"",r.Title+" · "+r.Name+" · "+r.Result),
                                league+" · "+r.Title,r.Name,r.Result,r.Category,r.Stage==1?"Регулярка":r.Stage==2?"Плей-офф":"—");
                    break;
                case "players":
                    Title(label+" · все лиги · поиск по фамилии, клубу или лиге",
                        "Хоккеист|Лига|Команда|Этап|И|Г|П|Очки / ОБ|+/−");
                    foreach(var p in c.Stats5(year).Rows.OrderBy(x=>x.League==History5.K?0:1).ThenByDescending(x=>x.Points).ThenByDescending(x=>x.Games))
                        Row(Join(p.Role+" · "+p.Result+" · "+p.Seconds/60+" мин.",
                            p.Goalie?"Спасения "+p.Saves+" · пропущено "+p.Against+" · победы "+p.Wins+" · на ноль "+p.Shutouts:
                            "Броски "+p.Shots+" · штраф "+p.Pim+" · большинство "+p.PPG+" · меньшинство "+p.SHG+" · силовые "+p.Hits+" · отборы "+p.Steals),
                            p.Name,p.League,p.TeamName,p.StageName,p.Games,p.Goals,p.Assists,p.Goalie?p.Rate:p.Points.ToString(),p.PM);
                    break;
                case "career":
                    Title((actor.Member?.Name??"Моя карьера")+"   ·   "+Hockey.Clubs[t]+"   ·   достижений "+c.Badges.Earned.Count,
                        "Сезон|Достижение / итог|Клуб");
                    foreach(int y in c.Years5())
                    {
                        var own=c.Closed5(y,Nhl82.Is(t)?History5.N:History5.K)?.Clubs.FirstOrDefault(b=>b.Team==t && b.Owner==c.Badges.Key);
                        if(Nhl82.Is(t))
                        {
                            if(own==null && y!=c.SeasonYear)continue;
                            string record=NorthResult82(t,y);
                            Row(record,Career.SeasonName(y),record,Hockey.Clubs[t]);
                            continue;
                        }
                        if(own!=null || y==c.SeasonYear)
                            Row(Join(own?.Limits,"Бюджет "+Rub(own?.Cash??c.Money(t))+" · долг "+Rub(own?.Debt??a.Debt)),
                                Career.SeasonName(y),History5.Results(c.Stats5(y),t),Hockey.Clubs[t]);
                    }
                    if(!c.Badges.Earned.Contains(Mammoth9.Award))
                    {
                        var hidden=Career.AwardText9(Mammoth9.Award,false);
                        Row(hidden[2],"—",hidden[1],Hockey.Clubs[t]);
                    }
                    foreach(int n in c.Badges.Earned.Where(i=>i>0 && i<=Career.Awards.Length))
                    {
                        var b=c.DatedBadges5.FirstOrDefault(x=>x.Owner==c.Badges.Key && x.Number==n && x.Team==t);
                        Row(string.Join(" · ",Career.Awards[n-1]),b==null?"—":Career.SeasonName(b.Year),Career.Awards[n-1][1],Hockey.Clubs[t]);
                    }
                    break;
                case "news":
                    // Career.News mixes private and public events in legacy saves. Use only scoped sources.
                    Title("Новости моего клуба   ·   личные решения, результаты лиги и сообщения служб",
                        "Источник|Событие");
                    foreach(var m in c.Inbox.AsEnumerable().Reverse().Take(40))
                        Row(Join(m.Body,m.Resolution),Date(m.Day)+" · "+m.Sender,m.Subject);
                    if(actor.Member!=null)foreach(var text in actor.Member.Feed.AsEnumerable().Reverse())Row(text,"Журнал",text);
                    foreach(int season in c.Years5().OrderByDescending(x=>x).Take(5))
                    {
                        var closed=c.Closed5(season);
                        if(closed!=null)Row(History5.Summary(c,c.Stats5(season),closed,-1),Career.SeasonName(season),closed.Headline);
                        var stanley=c.Closed5(season,History5.N);
                        if(stanley!=null)Row(stanley.Headline,Career.SeasonName(season),"Кубок Стэнли · "+stanley.Headline);
                    }
                    break;
            }
        }

        string NorthResult82(int team,int season)
        {
            var cup=c.NhlBracket82(season).Where(x=>x.Home==team || x.Away==team).OrderByDescending(x=>x.Stage).FirstOrDefault();
            if(cup==null)return "НХЛ · "+Nhl82.Division(team);
            if(cup.Stage==5 && cup.Champion()==team)return "Кубок Стэнли";
            return (cup.Stage==5?"Финал":cup.Stage==4?"Финал конференции":"Раунд "+(cup.Stage-1))+
                "   "+cup.Wins(team)+":"+cup.Wins(cup.Home==team?cup.Away:cup.Home);
        }

        void Clubs(string label)
        {
            var s=c.Stats5(year);
            Title(label+"   ·   все лиги   ·   места МХЛ указаны внутри дивизиона",
                "Клуб|Лига|Место|Игры|Победы|Шайбы|Очки|Плей-офф");
            foreach(var x in s.Table)
            {
                var leaders=s.Rows.Where(p=>p.League==History5.K && p.Team==x.Club && p.Stage==1 && !p.Goalie)
                    .OrderByDescending(p=>p.Points).Take(3).Select(p=>p.Label);
                var staff=s.Coaches.Where(p=>p.Team==x.Club).Select(p=>p.Name+" · "+p.Games+" игр");
                Row(Join(History5.Results(s,x.Club),"Тренеры · "+string.Join(", ",staff),"Лидеры · "+string.Join(", ",leaders)),
                    s.Clubs[x.Club],History5.K,x.Played==0?"—":History5.Rank(s,x.Club).ToString(),x.Played,
                    x.Wins+x.Overtime+x.Shootouts,x.For+":"+x.Against,x.Points,History5.Round(s,x.Club));
            }
            if(c.HasNhl82)
            {
                var standings=c.NhlStandings82(year);
                foreach(var team in standings)
                {
                    var leaders=s.Rows.Where(p=>p.League==History5.N && p.Team==team.Club && p.Stage==1 && !p.Goalie)
                        .OrderByDescending(p=>p.Points).Take(3).Select(p=>p.Label);
                    var coaches=s.NorthCoaches82.Where(p=>p.Team==team.Club).Select(p=>p.Name+" · "+p.Games+" игр");
                    Row(Join(Nhl82.Division(team.Club),"Тренеры · "+string.Join(", ",coaches),"Лидеры · "+string.Join(", ",leaders)),
                        Hockey.Clubs[team.Club],History5.N,team.Played==0?"—":(Array.IndexOf(standings,team)+1).ToString(),
                        team.Played,team.Wins+team.Overtime+team.Shootouts,team.For+":"+team.Against,team.Points,
                        NorthResult82(team.Club,year));
                }
            }
            foreach(var club in c.VhlTable(year).Select(x=>c.MinorClub5(History5.V,x.Id,year))
                .Concat(History5.Junior.Keys.Select(id=>c.MinorClub5(History5.M,id,year))).Where(x=>x!=null))
                Row(Join(club.Label,club.Division,club.Trophy,club.Playoff),club.Name,club.League,
                    club.Games==0?"—":club.Rank.ToString(),club.Games,club.Wins,club.For+":"+club.Against,club.Points,club.Playoff);
        }
    }
}
