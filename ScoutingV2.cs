using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One plan for the estimate, the eligibility check and the actual order.
    internal sealed class ScoutPlanV2
    {
        internal int Games, Days, Width;
        internal string League;
        internal static string Grade(ScoutProfile s)
        {
            return s.Span<=2?"Эксперт":s.Span<=4?"Опытный":"Базовый";
        }
        internal static readonly Dictionary<string,string[]> Opening = LeagueData.ReadRows("SeasonReview.csv")
            .ToDictionary(r=>r[0],StringComparer.Ordinal);
    }

    public partial class Career
    {
        internal const int ScoutExpiryV2=60;
        internal Report PendingV2(Player p)
        {
            return Reports.FirstOrDefault(r=>r.PlayerId==p.Id && r.ReadyDay>Day);
        }
        internal int AgePenaltyV2(Report r)
        {
            return Math.Min(8,Math.Max(0,Day-r.ReadyDay)/ScoutExpiryV2*2);
        }
        internal bool LocalReportV2(Report r,Player p)
        {
            return r.PlayerId==p.Id && r.ReadyDay<=Day && (r.Scan31==null ||
                (r.Scan31.Club==Club && r.Scan31.Id==p.Id && r.Scan31.Kind==(p.Position=="Вратарь"?"G":"S")));
        }
        internal Report LeadingV2(Player p,bool requireScan)
        {
            return Reports.Where(r=>LocalReportV2(r,p) && (!requireScan || r.Scan31!=null))
                .OrderBy(r=>r.Span+AgePenaltyV2(r)).ThenByDescending(r=>r.ReadyDay).FirstOrDefault();
        }
        internal ScoutPlanV2 PlanV2(Player p,ScoutProfile scout)
        {
            int age=p.AgeIn(SeasonYear);
            bool goalie=p.Position=="Вратарь";
            int last=Math.Max(0,p.LastSeasonGames);
            string league=Youth41.Contains(p)?"МХЛ":p.InSystem || Independent41.Contains(p)?"ВХЛ":
                p.Team>=0?"КХЛ":"Без клуба";
            string[] history;
            if(SeasonYear==2026 && ScoutPlanV2.Opening.TryGetValue(p.Id,out history))
            {
                last=Math.Max(last,int.Parse(history[3]));
                if(last>0 && (p.Team<0 || (Day<30 && !p.InSystem))) league=history[2];
            }
            int games=last+SeasonMatches(SeasonYear).Count(m=>m.Stage==1 && m.Period==3 && !m.Forfeit &&
                    m.Squad.Any(x=>x.Id==p.Id && x.Played))+
                VhlStats.Where(v=>v.Id==p.Id && v.Year==SeasonYear).Sum(v=>v.Games)+
                JuniorStats41.Where(v=>v.Id==p.Id && v.Year==SeasonYear && v.Stage==0).Sum(v=>v.Games);
            int risk=(age<22?1:0)+(goalie?1:0)+(games<8?2:games<24?1:0)+
                (league=="МХЛ"?2:league=="ВХЛ"?1:league=="КХЛ" || league=="НХЛ"?0:1);
            var prior=LeadingV2(p,true);
            bool recent=prior!=null && Day-prior.ReadyDay<120;
            int extra=Math.Max(0,risk-(recent?2:0)-(scout.Span<=2?1:0));
            int width=scout.Span+extra;
            if(p.Known) width=Math.Min(8,width);
            if(recent) width=Math.Min(width,Math.Max(scout.Span,prior.Span-1));
            return new ScoutPlanV2 {Games=games,League=league,Width=width,
                Days=Math.Max(2,scout.Days+extra/2-(recent?1:0))};
        }

        string RepeatIssueV2(Player p,ScoutProfile s,ScoutPlanV2 plan)
        {
            var best=Best(p);
            if(best==null || best.FinalTerms==null) return null;
            var old=ScoutProfile.Market.FirstOrDefault(x=>x.Name==best.Author);
            if(AgePenaltyV2(best)==0 && (best.Span<=plan.Width || (old!=null && old.Span<=s.Span)))
                return "Свежий отчёт уже есть. Нужен более точный специалист.";
            if(AgePenaltyV2(best)>0 && plan.Width>best.Span+AgePenaltyV2(best))
                return "Этот специалист не уточнит имеющуюся оценку.";
            return null;
        }
        internal string ScoutCaptionV2(Player p)
        {
            var active=PendingV2(p);
            if(active!=null) return "Наблюдение до "+DateOf(active.ReadyDay);
            var r=Best(p);
            if(r==null) return "Назначить скаута";
            return AgePenaltyV2(r)>0?"Уточнить оценку":"Открыть отчёт";
        }

        // Aligned partitions, including the final interval. Repeated looks cannot
        // intersect independent estimates to reveal the exact ceiling.
        static int FutureBandV2(Player p,int width)
        {
            int size=width<=4?4:width<=8?8:16;
            return 1+(Math.Max(1,Math.Min(99,p.Ceiling))-1)/size*size;
        }
        static string FutureTextV2(int low,int width)
        {
            int size=width<=4?4:width<=8?8:16;
            int first=1+(low-1)/size*size;
            return Range(first,Math.Min(99,first+size-1));
        }
        internal string ForecastV2(Player p)
        {
            if(p.Team==Club)
            {
                int w=Math.Max(4,StaffPotentialSpan(p));
                return FutureTextV2(FutureBandV2(p,w),w)+" · оценка штаба";
            }
            var r=LeadingV2(p,true);
            if(r!=null && r.Scan31.FutureLow>0)
                return FutureTextV2(r.Scan31.FutureLow,r.Scan31.FutureWidth+AgePenaltyV2(r))+
                    " · отчёт скаута "+r.Author+" от "+DateOf(r.ReadyDay);
            if(r!=null)
                return "Нет прогноза в старом отчёте скаута";
            if(p.Known)return FutureTextV2(FutureBandV2(p,16),16)+" · публичная оценка";
            var active=PendingV2(p);
            return active==null?"Неизвестен":"Отчёт к "+DateOf(active.ReadyDay);
        }
        void RecordScoutV2(Player p,Report report)
        {
            var scan=report.Scan31;
            if(scan==null || scan.Migrated)return;
            var author=ScoutProfile.Market.FirstOrDefault(s=>s.Name==report.Author);
            if(author==null)return;
            var sample=PlanV2(p,author);
            scan.Sample=sample.Games;
            scan.League=sample.League;
            scan.FutureWidth=report.Span+(p.AgeIn(SeasonYear)<22?2:0)+(p.Position=="Вратарь"?2:0);
            scan.FutureLow=FutureBandV2(p,scan.FutureWidth);
        }
        void NotifyScoutV2(Player p,Report r)
        {
            Inbox.Add(new ClubMessage { Day=Day,Sender=r.Author,Subject="Отчёт готов",PlayerId=p.Id,
                Body=p.Name+". Прогноз развития "+Potential(p)+"\r\n"+r.FinalTerms+
                    "\r\n\r\nДвойной щелчок по письму откроет отчёт." });
        }
    }
}
