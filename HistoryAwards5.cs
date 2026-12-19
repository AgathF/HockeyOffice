using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class Prize5
    {
        [XmlAttribute] public string Code,Title,Name,Id,Result;
        [XmlAttribute] public int Team,Stage;
        [XmlAttribute] public bool Additional;
        [XmlAttribute] public int Games, Seconds;
        internal bool Medal {get{return Code=="cup-player" || Code=="cup-coach";}}
        internal bool Player {get{return Id!=null && Code!="coach" && Code!="cup-coach";}}
        internal string Source {get{return Additional?"Игра":"КХЛ · модель";}}
    }

    internal static class Awards5
    {
        internal const string Criteria=
            "КХЛ · модель — названия призов лиги, победителей определяет игра. Игра — дополнительные номинации.\r\n"+
            "Суммы голов, передач и очков без порога. Равенство решают голы, меньшее число игр и ID. "+
            "Для оценок в регулярке нужно 20 игр и 240 минут, в плей-офф 4 игры и 40 минут. "+
            "Вратари — от 900 минут и 400 бросков, в плей-офф от 180 минут и 80 бросков.\r\n"+
            "У полевых учитываются очки за 60 минут, общий вклад, нагрузка и доля побед. У защитников выше вес отборов, меньшинства и полезности. "+
            "Вратари — спасения сверх среднего по лиге, КН и практика. MVP сравнивает отклонение от среднего своего амплуа. "+
            "Новичок — первый сезон в КХЛ в карьере игры, до 22 лет, без известных предыдущих матчей КХЛ. "+
            "Тренер — от 30 игр, процент побед и победы в плей-офф.";
        internal static bool Qualified(Line5 r)
        {
            bool cup=r.Stage==2;
            if(r.Goalie)return r.Seconds>=(cup?180:900)*60 && r.Faced>=(cup?80:400);
            return r.Games>=(cup?4:20) && r.Seconds>=(cup?40:240)*60;
        }
        internal static double Score(Line5 r,double league)
        {
            double wins=(double)r.ClubWins/Math.Max(1,r.Games);
            double load=Math.Sqrt(r.Seconds/3600.0);
            if(r.Goalie)
                return (r.Saves-league*r.Faced)/Math.Sqrt(r.Faced+200.0)*22 + 1.8*load-2*r.Per60(r.Against)+2*wins;
            double defence=(r.Tracked==r.Games?Math.Max(-3,Math.Min(3,r.Per60(r.Plus))):0)
                +.18*r.Per60(r.Steals)+.05*r.Per60(r.Hits)+8.0*r.Kill/Math.Max(1,r.Seconds);
            return (r.Defence?2:3)*r.Per60(r.Points)+.065*r.Points+load+2*wins+
                (r.Defence?1.8:.35)*defence-.09*r.Per60(r.Pim);
        }
        static readonly HashSet<string> Known=new HashSet<string>(
            LeagueData.ReadRows("PlayerHistory.csv").Where(x=>x[3]=="КХЛ" && x[5]!="" && x[5]!="0").Select(x=>x[0])
            .Concat(LeagueData.ReadRows("PlayerRates.csv").Where(x=>x[2]!="" && x[2]!="0").Select(x=>x[0]))
            .Concat(Career.PreviousRegular.Keys).Concat(PositionStats.History.Select(x=>x.Key)));

        internal static bool KnownKhl82(string id)=>Known.Contains(id);

        internal static void Grant(Career c,YearStats5 stats,Season5 season)
        {
            var list=season.Prizes;
            int champion=stats.Final.Champion();
            list.Add(new Prize5{Code="gagarin",Title="Кубок Гагарина",Name=stats.Clubs[champion],Team=champion,Result=season.Score,Stage=2});
            var top=stats.Table.FirstOrDefault(x=>x.Played>0);
            if(top!=null)list.Add(new Prize5{Code="continent",Title="Кубок Континента",Name=stats.Clubs[top.Club],Team=top.Club,Result=top.Points+" очк.",Stage=1});
            foreach(var r in stats.Rows.Where(r=>r.Stage==2 && r.League==History5.K && r.Team==champion && r.Games>0))
                list.Add(new Prize5{Code="cup-player",Title="Кубок Гагарина",Team=champion,Id=r.Id,Name=r.Name,Games=r.Games,Seconds=r.Seconds,Stage=2,Result=r.Games+" игр в плей-офф"});
            var cupCoach=stats.Coaches.Where(x=>x.Team==champion && x.FinalWins>0).OrderByDescending(x=>x.FinalWins).ThenByDescending(x=>x.CupWins).FirstOrDefault();
            if(cupCoach!=null)list.Add(new Prize5{Code="cup-coach",Title="Кубок Гагарина",Team=champion,Id=cupCoach.Name,Name=cupCoach.Name,Stage=2});
            var coach=stats.Coaches.Where(x=>x.Games>=30).OrderByDescending(x=>x.Merit).ThenBy(x=>x.Name,StringComparer.Ordinal).FirstOrDefault();
            if(coach!=null)list.Add(new Prize5{Code="coach",Title="Лучший тренер",Name=coach.Name,Team=coach.Team,Id=coach.Name,
                Result=coach.Wins+" побед в "+coach.Games+" играх"});
            var played=new HashSet<string>(c.Years5().Where(y=>y<stats.Year)
                .SelectMany(y=>c.Stats5(y).Totals).Where(x=>x.League==History5.K && x.Games>0).Select(x=>x.Id));
            foreach(int stage in new[]{1,2})
            {
                var rows=stats.Totals.Where(x=>x.Stage==stage && x.League==History5.K).ToList();
                var goalies=rows.Where(x=>x.Goalie);
                double baseline=(double)goalies.Sum(x=>x.Saves)/Math.Max(1,goalies.Sum(x=>x.Faced));
                var ranks=rows.Where(Qualified).ToDictionary(x=>x,x=>Score(x,baseline));
                var z=new Dictionary<Line5,double>();
                foreach(var group in ranks.Keys.GroupBy(x=>x.Role))
                {
                    double mean=group.Average(x=>ranks[x]);
                    double sd=Math.Sqrt(group.Average(x=>Math.Pow(ranks[x]-mean,2)));
                    foreach(var x in group)z[x]=(ranks[x]-mean)/Math.Max(1,sd);
                }
                var byScore=ranks.Keys.OrderByDescending(x=>ranks[x]).ThenByDescending(x=>x.Seconds).ThenBy(x=>x.Id,StringComparer.Ordinal).ToList();
                var mvp=byScore.OrderByDescending(x=>z[x]).ToList();
                void Give(string code,string title,Line5 r,bool extra=false,string result=null)
                {
                    if(r==null)return;
                    list.Add(new Prize5{Code=code,Title=title,Id=r.Id,Name=r.Name,Games=r.Games,Seconds=r.Seconds,Result=result??r.Result+" · "+r.Games+" игр",
                        Team=r.Team,Stage=stage,Additional=extra});
                }
                Line5 Leader(Func<Line5,int> value,bool defendersOnly=false)
                {
                    return rows.Where(x=>!x.Goalie && (!defendersOnly || x.Defence) && value(x)>0).OrderByDescending(value)
                        .ThenByDescending(x=>x.Goals).ThenBy(x=>x.Games).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault();
                }
                if(stage==2)
                {
                    Give("playoff","MVP плей-офф",mvp.FirstOrDefault());
                    Give("cup-points","Бомбардир плей-офф",Leader(x=>x.Points),true);
                    continue;
                }
                Give("points","Лучший бомбардир",Leader(x=>x.Points));
                Give("goals","Лучший снайпер",Leader(x=>x.Goals));
                Give("assists","Лучший ассистент",Leader(x=>x.Assists),true);
                Give("d-points","Результативный защитник",Leader(x=>x.Points,true));
                Give("mvp","Золотая клюшка · MVP",mvp.FirstOrDefault());
                Give("rookie","Приз Алексея Черепанова",mvp.FirstOrDefault(x=>x.Age>0 && x.Age<=21 && !played.Contains(x.Id) && !Known.Contains(x.Id)));
                var keeper=byScore.FirstOrDefault(x=>x.Goalie);
                var defence=byScore.Where(x=>x.Defence).Take(2).ToArray();
                var forwards=byScore.Where(x=>!x.Defence && !x.Goalie).Take(3).ToArray();
                Give("goalie","Лучший вратарь",keeper);
                Give("defence","Лучший защитник",defence.FirstOrDefault(),true);
                Give("forward","Лучший нападающий",forwards.FirstOrDefault(),true);
                foreach(var r in new[]{keeper}.Concat(defence).Concat(forwards).Where(x=>x!=null))
                    Give("star","Золотой шлем · "+r.Role.ToLowerInvariant(),r);
            }
        }
    }
}
