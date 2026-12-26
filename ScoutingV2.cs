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
            return Reports.Where(r=>LocalReportV2(r,p) && r.Scan31?.Migrated!=true &&
                    (!requireScan || r.Scan31?.Intel9==true))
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

        internal int PublicSpan36(Player p)
        {
            PublicBand36(p,out int lo,out int hi);
            return hi-lo+1;
        }

        string ScoutLeague36(Player p)
        {
            if((p.JuniorClub41!=0 || p.InSystem) && Youth41.Contains(p))return "МХЛ";
            if(Nhl82.Is(p.Team) || p.Team<0 && NhlMarket82(p))return "НХЛ";
            if(p.InSystem || Lower7(p.Team) || p.Team<0 && Independent41.Contains(p))return "ВХЛ";
            if(p.Team>=0)return "КХЛ";
            if(SeasonYear==2026 && ScoutPlanV2.Opening.TryGetValue(p.Id,out var row))return row[2];
            return "Без клуба";
        }

        int ScoutQuality9(Player p,ScoutProfile scout)
        {
            string league=ScoutLeague36(p);
            int team=league=="ВХЛ" && p.InSystem?Registry7.VSlot(p.AffiliateId):p.Team;
            string region=league=="НХЛ"?"Сев. Америка":team<0 || team>=Hockey.Clubs.Length?null:
                (Lower7(team)?Registry7.Lon(team)<55:West7(team))?"Запад":"Восток";
            return scout.Accuracy-83+(scout.Position==p.Position?5:Keeper42(p)?-6:0)+
                (scout.League==league?4:0)+(scout.Region==region?3:0)+Math.Min(5,scout.Experience/3)+
                (p.AgeIn(SeasonYear)<22?(scout.Youth-75)/3:0);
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
            int dept=Math.Max(0,Math.Min(3,Department9(Club)));
            int quality=skill+experience+sample+bonus+memory-(young?5:0)+4*dept;
            int forecast=(young?(scout.Potential+scout.Youth)/2:scout.Potential)+
                experience+sample/2+bonus+memory-(young?6:0)+(deep?12:0)+4*dept;
            // An expert second opinion or extra work can refine an initial report.
            int width=deep?(quality>=102?5:quality>=85?7:9):
                (quality>=110?7:quality>=92?9:quality>=78?11:13);
            int potential=forecast>=105?9:forecast>=84?13:17;
            int days=Math.Max(2,scout.Days+(deep?4:0)+(games<8?1:0)+(goalie && !role?1:0)
                +(local?0:1)-(level && role?1:0)-(memory>0?1:0)-dept);
            int start=Math.Max(AwayUntil9(Club,scout.Name),Reports.Where(r=>r.Author==scout.Name && r.ReadyDay>Day)
                .Select(r=>r.ReadyDay).DefaultIfEmpty(Day).Max());
            return new ScoutPlanV2 {
                Games=games,League=league,Width=width,FutureWidth=potential,Days=days,
                Deep36=deep,Cost=deep?1:0,StartDay=start,ReadyDay=start+days,Matches36=fit.Count,
                Score36=quality+forecast/3-4*width-2*(start+days-Day)-scout.Price,
                Reason36=(fit.Count>0?string.Join(", ",fit):"вне специализации")+" · игр в статистике "+games
            };
        }

        string RepeatIssueV2(Player p,ScoutProfile s,ScoutPlanV2 plan)
        {
            var best=LeadingV2(p,true);
            if(best==null)return null;
            if(Reports.Any(r=>LocalReportV2(r,p) && r.Author==s.Name && r.Deep36==plan.Deep36 &&
                AgePenaltyV2(r)==0 && r.Scan31?.Intel9==true && !r.Scan31.Migrated && plan.Games<r.Scan31.Sample+10))
                return "Свежий отчёт уже есть. Смените специалиста или глубину наблюдения.";
            return null;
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

        static string FutureTextV2(int low,int width)=>Range(Math.Min(95,Math.Max(1,low)),
            Math.Max(5,Math.Min(99,low+Math.Max(5,width)-1)));

        Report ForecastReport36(Player p) => Reports
            .Where(r=>LocalReportV2(r,p) && r.Scan31?.Intel9==true && !r.Scan31.Migrated && r.Scan31.FutureLow>0)
            .OrderBy(r=>r.Scan31.FutureWidth+AgePenaltyV2(r))
            .ThenByDescending(r=>r.ReadyDay).FirstOrDefault();

        internal string ForecastV2(Player p)
        {
            if(OwnNow27(p))return Potential27(p);
            var r=ForecastReport36(p);
            if(r!=null)
            {
                var s=r.Scan31;
                int pad=AgePenaltyV2(r)/2+(p.ReturnDay>Day?2:0);
                return Range(Math.Max(1,s.FutureLow-pad),Math.Min(99,s.FutureLow+s.FutureWidth-1+pad))+
                    " · прогноз на два сезона · "+r.Author+" от "+DateOf(r.ReadyDay);
            }
            var active=PendingV2(p);
            return active==null?"Для прогноза развития поручите наблюдение":"Отчёт к "+DateOf(active.ReadyDay);
        }
        void RecordScoutV2(Player p,Report report)
        {
            var scan=report.Scan31;
            if(scan==null || scan.Migrated)return;
            var author=ScoutProfile.Market.FirstOrDefault(s=>s.Name==report.Author);
            if(author==null)return;
            scan.Sample=PublicGames36(p);
            scan.League=ScoutLeague36(p);
            int center=ForwardIntel9(Club,p);
            int radius=Math.Max(4,(scan.RatingHigh36-scan.RatingLow36)/2+2);
            radius=Math.Max(radius,report.FutureWidth36/2);
            if(scan.Sample<8)radius++;
            Bounds9(center,radius,out int lo,out int hi);
            scan.FutureLow=lo;
            scan.FutureWidth=hi-lo+1;
            var obs=KnownTo9(Club,p);
            if(obs!=null)
            {
                obs.ForecastDay=Day;
                obs.F=(byte)lo;
                obs.W=(byte)scan.FutureWidth;
            }
        }
        void NotifyScoutV2(Player p,Report r)
        {
            // Favorites use the personal daily digest, including the manager's opt-out.
            if(Star26(p.Id)!=null)return;
            Inbox.Add(new ClubMessage { Day=Day,Sender=r.Author,Subject="Отчёт готов",PlayerId=p.Id,
                Body=p.Name+". "+(OwnNow27(p)?"":"Прогноз развития ")+Potential(p)+"\r\n"+r.FinalTerms+
                    "\r\n\r\nДвойной щелчок по письму откроет отчёт." });
        }
    }
}
