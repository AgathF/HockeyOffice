using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    // One plan for the estimate, the eligibility check and the actual order.
    internal sealed class ScoutPlanV2
    {
        internal int Games, Days, Width, FutureWidth, Cost, StartDay, ReadyDay, Matches36, Score36;
        internal string League, Reason36;
        internal bool Deep36;
        internal static string Grade(ScoutProfile s)
        {
            return s.Span<=2?"Эксперт":s.Span<=4?"Опытный":"Базовый";
        }
        internal static readonly Dictionary<string,string[]> Opening = LeagueData.ReadRows("SeasonReview.csv")
            .ToDictionary(r=>r[0],StringComparer.Ordinal);
        internal static readonly bool History36=File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"History51.gz"));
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
                (r.Scan31.Schema344==3 && r.Scan31.Club==Club && r.Scan31.Id==p.Id && r.Scan31.Kind==(p.Position=="Вратарь"?"G":"S")));
        }
        internal Report LeadingV2(Player p,bool requireScan)
        {
            return Reports.Where(r=>LocalReportV2(r,p) && (!requireScan || r.Scan31!=null))
                .OrderBy(r=>r.Span+AgePenaltyV2(r)).ThenByDescending(r=>r.ReadyDay).FirstOrDefault();
        }

        // Cache public evidence only, never manager-specific reports. Compact
        // main-league sheets are consumed once; feeder totals change in place.
        readonly Dictionary<string,int> openingGames36=new Dictionary<string,int>();
        readonly Dictionary<string,int> seniorGames36=new Dictionary<string,int>();
        readonly Dictionary<string,int> feederGames36=new Dictionary<string,int>();
        int scoutYear36, gamesRead36, minorCount36=-1, juniorCount36=-1;

        int PublicGames36(Player p)
        {
            var id=p.Id;
            if(string.IsNullOrEmpty(id))return 0;
            int last=Math.Max(0,p.LastSeasonGames);
            if(SeasonYear==2026)
            {
                if(!openingGames36.TryGetValue(id,out var count))
                {
                    if(ScoutPlanV2.Opening.TryGetValue(id,out var row))int.TryParse(row[3],out count);
                    if(ScoutPlanV2.History36)
                        count=Math.Max(count,Archive51.For(id,p.Position=="Вратарь")
                            .Where(x=>x.Year==2025 && !x.Total).Sum(x=>x.Games));
                    openingGames36[id]=count;
                }
                last=Math.Max(last,count);
            }
            if(scoutYear36!=SeasonYear || gamesRead36>Games.Count)
            {
                scoutYear36=SeasonYear;
                seniorGames36.Clear();
                gamesRead36=0;
                minorCount36=juniorCount36=-1;
            }
            if(gamesRead36<Games.Count)
            {
                int from=August(SeasonYear);
                for(;gamesRead36<Games.Count;gamesRead36++)
                {
                    var game=Games[gamesRead36];
                    if(game.Day<from || game.Stage<=0 || game.Forfeit)continue;
                    if(game.Period!=3)break;
                    foreach(var line in game.SummaryOnly?game.SummaryRoster():game.Squad)
                        if(line.Played && !string.IsNullOrEmpty(line.Id))
                        {
                            seniorGames36.TryGetValue(line.Id,out var prior);
                            seniorGames36[line.Id]=prior+1;
                        }
                }
            }
            if(minorCount36!=VhlGames.Count || juniorCount36!=JuniorGames41.Count)
            {
                feederGames36.Clear();
                void Add(string key,int gp)
                {
                    if(string.IsNullOrEmpty(key))return;
                    feederGames36.TryGetValue(key,out var prior);
                    feederGames36[key]=prior+gp;
                }
                foreach(var line in VhlStats)if(line.Year==SeasonYear)Add(line.Id,line.Games);
                foreach(var line in JuniorStats41)if(line.Year==SeasonYear)Add(line.Id,line.Games);
                minorCount36=VhlGames.Count;
                juniorCount36=JuniorGames41.Count;
            }
            seniorGames36.TryGetValue(id,out var senior);
            feederGames36.TryGetValue(id,out var feeder);
            return last+senior+feeder;
        }

        // The same nested buckets are used before and after a report. A
        // repeated observation can never produce a second, shifted grid.
        internal int PublicSpan36(Player p) => p.Known || PublicGames36(p)>=(p.Position=="Вратарь"?20:32)?8:16;

        string ScoutLeague36(Player p)
        {
            if((p.JuniorClub41!=0 || p.InSystem) && Youth41.Contains(p))return "МХЛ";
            if(Nhl82.Is(p.Team) || p.Team<0 && NhlMarket82(p))return "НХЛ";
            if(p.InSystem || Lower7(p.Team) || p.Team<0 && Independent41.Contains(p))return "ВХЛ";
            if(p.Team>=0)return "КХЛ";
            if(SeasonYear==2026 && ScoutPlanV2.Opening.TryGetValue(p.Id,out var row))return row[2];
            return "Без клуба";
        }

        internal ScoutPlanV2 PlanV2(Player p,ScoutProfile scout) => PlanV2(p,scout,false);

        internal ScoutPlanV2 PlanV2(Player p,ScoutProfile scout,bool deep)
        {
            int age=p.AgeIn(SeasonYear),games=PublicGames36(p);
            bool young=age<22,goalie=p.Position=="Вратарь";
            string league=ScoutLeague36(p);
            int team=league=="ВХЛ" && p.InSystem?Registry7.VSlot(p.AffiliateId):p.Team;
            string region=league=="НХЛ"?"Сев. Америка":team<0 || team>=Hockey.Clubs.Length?null:
                (Lower7(team)?Registry7.Lon(team)<55:West7(team))?"Запад":"Восток";
            bool local=scout.Region==region,level=scout.League==league,role=scout.Position==p.Position;
            var fit=new List<string>();
            if(level)fit.Add("лига");
            if(local)fit.Add("регион");
            if(role)fit.Add("амплуа");
            if(young && scout.Youth>=80)fit.Add("молодёжь");
            var prior=LeadingV2(p,true);
            int elapsed=prior==null?int.MaxValue:Day-prior.ReadyDay;
            int memory=elapsed<60?6:elapsed<120?4:elapsed<180?2:0;
            int bonus=(level?5:0)+(local?3:0)+(role?(goalie?9:5):goalie?-6:0);
            // More appearances have diminishing marginal value. A small sample
            // and young age raise uncertainty even with an experienced scout.
            int sample=12*games/(games+18);
            int experience=Math.Min(5,scout.Experience/3);
            int skill=young?(2*scout.Accuracy+scout.Youth)/3:scout.Accuracy;
            int quality=skill+experience+sample+bonus+memory-(young?5:0);
            int forecast=(young?(scout.Potential+scout.Youth)/2:scout.Potential)+
                experience+sample/2+bonus+memory-(young?6:0)+(deep?12:0);
            // An expert second opinion or extra work can refine an initial report.
            int width=deep?(quality>=82?2:4):
                (quality>=105 && memory>0 && scout.Span<=2?2:quality>=78 || PublicSpan36(p)==8?4:8);
            int potential=forecast>=105?4:forecast>=84?8:16;
            int days=Math.Max(2,scout.Days+(deep?4:0)+(games<8?1:0)+(goalie && !role?1:0)
                +(local?0:1)-(level && role?1:0)-(memory>0?1:0));
            int start=Reports.Where(r=>r.Author==scout.Name && r.ReadyDay>Day)
                .Select(r=>r.ReadyDay).DefaultIfEmpty(Day).Max();
            return new ScoutPlanV2 {
                Games=games,League=league,Width=width,FutureWidth=potential,Days=days,
                Deep36=deep,Cost=deep?1:0,StartDay=start,ReadyDay=start+days,Matches36=fit.Count,
                Score36=quality+forecast/3-4*width-2*(start+days-Day)-scout.Price,
                Reason36=(fit.Count>0?string.Join(", ",fit):"вне специализации")+" · матчей "+games
            };
        }

        string RepeatIssueV2(Player p,ScoutProfile s,ScoutPlanV2 plan)
        {
            var best=LeadingV2(p,true);
            if(best==null)return null;
            int age=AgePenaltyV2(best);
            if(age>0)
                return plan.Width>best.Span+age?"Этот специалист не уточнит имеющуюся оценку.":null;
            if(Reports.Any(r=>LocalReportV2(r,p) && r.Author==s.Name && r.Deep36==plan.Deep36 &&
                AgePenaltyV2(r)==0 && r.Scan31!=null && plan.Games<r.Scan31.Sample+10))
                return "Свежий отчёт уже есть. Смените специалиста или глубину наблюдения.";
            var forecast=ForecastReport36(p);
            if(plan.Width<best.Span || plan.Width==best.Span &&
                (forecast==null || plan.FutureWidth<forecast.Scan31.FutureWidth+AgePenaltyV2(forecast)))
                return null;
            return "Свежий отчёт уже есть. Выберите более точное исследование.";
        }
        internal string ScoutCaptionV2(Player p)
        {
            var active=PendingV2(p);
            if(active!=null) return (active.StartedDay>Day?"В очереди до ":"Наблюдение до ")+
                DateOf(active.StartedDay>Day?active.StartedDay:active.ReadyDay);
            var r=Best(p);
            if(r==null) return "Назначить скаута";
            return AgePenaltyV2(r)>0?"Уточнить оценку":"Открыть отчёт";
        }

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
        // A sharper evaluation of current play must not erase a better, still
        // relevant estimate of development from a youth specialist.
        Report ForecastReport36(Player p) => Reports
            .Where(r=>LocalReportV2(r,p) && r.Scan31?.FutureLow>0)
            .OrderBy(r=>r.Scan31.FutureWidth+AgePenaltyV2(r))
            .ThenByDescending(r=>r.ReadyDay).FirstOrDefault();

        internal string ForecastV2(Player p)
        {
            // A transfer grants sight of current skills, never of the ceiling.
            // Retain a prior dated forecast, if the club has actually paid for one.
            var r=ForecastReport36(p);
            if(r!=null)
                return FutureTextV2(r.Scan31.FutureLow,r.Scan31.FutureWidth+AgePenaltyV2(r))+
                    " · отчёт скаута "+r.Author+" от "+DateOf(r.ReadyDay);
            if(LeadingV2(p,true)!=null)return "В отчёте нет прогноза развития";
            var active=PendingV2(p);
            return active==null?"Потенциал скрыт":"Отчёт к "+DateOf(active.ReadyDay);
        }
        void RecordScoutV2(Player p,Report report)
        {
            var scan=report.Scan31;
            if(scan==null || scan.Migrated)return;
            var author=ScoutProfile.Market.FirstOrDefault(s=>s.Name==report.Author);
            if(author==null)return;
            scan.Sample=PublicGames36(p);
            scan.League=ScoutLeague36(p);
            scan.FutureWidth=report.FutureWidth36>0?report.FutureWidth36:
                report.Span+(p.AgeIn(SeasonYear)<22?2:0)+(p.Position=="Вратарь"?2:0);
            if(p.Ceiling>0)scan.FutureLow=FutureBandV2(p,scan.FutureWidth);
        }
        void NotifyScoutV2(Player p,Report r)
        {
            Inbox.Add(new ClubMessage { Day=Day,Sender=r.Author,Subject="Отчёт готов",PlayerId=p.Id,
                Body=p.Name+". Прогноз развития "+Potential(p)+"\r\n"+r.FinalTerms+
                    "\r\n\r\nДвойной щелчок по письму откроет отчёт." });
        }
    }
}
