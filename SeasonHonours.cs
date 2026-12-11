using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static class SeasonHonours
    {
        internal static readonly string[][] History={
            new[]{"Бомбардир","Сэм Энэс","89 очков (32 + 57)"},
            new[]{"Снайпер","Роман Канцеров","36 голов"},
            new[]{"Лидер по передачам","Владимир Ткачёв","58 передач"},
            new[]{"Результативный защитник","Дамир Шарипзянов","67 очков"},
            new[]{"Золотая клюшка","Дамир Шарипзянов","MVP регулярного чемпионата"},
            new[]{"Лучший вратарь","Никита Серебряков","Итоги сезона КХЛ"}
        };
        internal static IEnumerable<string[]> Rows(IEnumerable<PeriodGame> matches){
            var games=matches.Where(m=>m.Stage==1 && m.Period==3 && !m.Forfeit);
            var records=games.SelectMany(m=>m.Squad.Where(p=>p.Played)).GroupBy(p=>p.Id).Select(g=>new{
                P=g.First(),Games=g.Count(),Goals=g.Sum(p=>p.Goals),Assists=g.Sum(p=>p.Assists),
                Saves=g.Sum(p=>p.Saves),Against=g.Sum(p=>p.Against),Time=g.Sum(p=>p.IceSeconds)
            }).ToArray();
            if(records.Length==0)yield break;
            var skaters=records.Where(r=>!r.P.Goalie);
            foreach(string prize in new[]{"Бомбардир","Снайпер","Лидер по передачам","Результативный защитник"}){
                var rank=skaters.Where(r=>prize!="Результативный защитник"||r.P.Defender)
                    .Select(r=>new{Name=r.P.Name,Value=prize=="Снайпер"?r.Goals:prize=="Лидер по передачам"?r.Assists:r.Goals+r.Assists})
                    .OrderByDescending(r=>r.Value).ThenBy(r=>r.Name).ToArray();
                if(rank.Length==0||rank[0].Value==0)continue;
                yield return new[]{prize,string.Join(", ",rank.TakeWhile(r=>r.Value==rank[0].Value).Select(r=>r.Name)),rank[0].Value.ToString()};
            }
            var goalies=records.Where(r=>r.P.Goalie).ToArray();
            double rate=goalies.Sum(r=>r.Saves)/(double)Math.Max(1,goalies.Sum(r=>r.Saves+r.Against));
            var best=goalies.Where(r=>r.Time>=900*60 && r.Saves+r.Against>0)
                .OrderByDescending(r=>r.Saves-rate*(r.Saves+r.Against)).ThenBy(r=>r.P.Id).FirstOrDefault();
            if(best!=null)yield return new[]{"Лучший вратарь",best.P.Name,PositionStats.Keeper(best.Saves+best.Against,best.Saves,best.Against,best.Time)[3]+" %ОБ · "+(best.Saves-rate*(best.Saves+best.Against)).ToString("+0.0;-0.0;0")+" сейвов к среднему"};
        }
    }
}
