using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public class Injury
    {
        public string PlayerId,Description,Source="Матч";
        public int Day,ReturnDay,Reconditioning,PotentialLoss;
    }
    internal static class Health
    {
        public static int Risk(string id)
        {
            uint hash=2166136261;
            unchecked{foreach(char c in id)hash=(hash^c)*16777619;}
            return 15+(int)(hash%71);
        }
        public static double Probability(MatchPlayer p,int risk)
        {
            // Game tuning: time-loss cases only, for a typical shift load at neutral risk.
            double exposure=p.IceSeconds/(p.Goalie?3600.0:1000.0);
            return 1-Math.Pow(1-.0062,exposure*(.5+risk/100.0));
        }
        public static Injury Draw(Random random,MatchPlayer p,int risk,int day)
        {
            if(random.NextDouble()>=Probability(p,risk))return null;
            return Diagnose(random,p.Id,day);
        }
        public static Injury Diagnose(Random random,string id,int day)
        {
            double severity=random.NextDouble();
            int days=severity<.45?random.Next(1,5):severity<.75?random.Next(5,22):
                severity<.95?random.Next(22,43):random.Next(43,91);
            string diagnosis=days<=4?"Ушиб":days<=21?"Повреждение мышц":days<=42?"Повреждение связок":"Тяжёлая травма";
            string[] detail=days<=4?new[]{"бедра","предплечья","плеча"}:days<=21?new[]{"паха","бедра","спины"}:days<=42?new[]{"колена","голеностопа","плеча"}:new[]{"колена","плеча","голеностопа"};
            diagnosis+=" "+detail[Risk(id+day)%3];
            return new Injury{PlayerId=id,Day=day,ReturnDay=day+1+days,Description=diagnosis};
        }
    }
    public partial class Career
    {
        public List<Injury> Injuries=new List<Injury>();
        internal bool MissedWithInjury(Player p,int day)
        {return Injuries.Any(i=>i.PlayerId==p.Id && day>i.Day && day<i.ReturnDay);}
        public string HealthText(Player p)
        {
            string availability=p.ReturnDay>Day?"Вне заявки до "+DateOf(p.ReturnDay):"Допущен к игре";
            var injury=Injuries.LastOrDefault(x=>x.PlayerId==p.Id);
            if(p.ReturnDay>Day&&injury!=null)availability=injury.Description+" • "+(p.ReturnDay-Day)+" дн. до допуска • "+availability;
            return "Склонность к нарушениям "+p.FoulRisk+"/100 • "+availability+(p.RehabDays>0?" · набор формы ещё "+p.RehabDays+" дн.":"")+(p.RecoveryLoss>0?" · последствия тяжёлой травмы":"")+" · риск травмы "+p.InjuryRisk+"/100 (игровая оценка)";
        }
        void ReviewInjuries(PeriodGame match)
        {
            var random=new Random(unchecked(match.Seed^0x5e748af));
            foreach(var sk in match.Squad.Where(s=>s.IceSeconds>0)){
                var p=Players.Find(x=>x.Id==sk.Id);
                if(p==null)continue;
                var injury=Health.Draw(random,sk,p.InjuryRisk,match.Day);
                if(injury==null)continue;
                RegisterInjury(p,injury,random);
                string report=p.Name+" · "+injury.Description+". Пропускает "+(injury.ReturnDay-match.Day-1)+" дн. Допуск "+DateOf(p.ReturnDay)+".";
                match.Events.Add("После матча · "+report);Log(report);
                if(p.Team==Club)Receive("Врач клуба","Травма после матча",report,Day);
            }
        }
        void ReportRecoveries()
        {
            foreach(var p in Players.Where(p=>p.RehabDays>0))p.RehabDays--;
            foreach(var p in Players.Where(p=>p.ReturnDay==Day)){
                var injury=Injuries.LastOrDefault(i=>i.PlayerId==p.Id && i.ReturnDay==Day);
                p.RehabDays=injury==null?0:injury.Reconditioning;
                string message=p.Name+" допущен к играм."+(p.RehabDays>0?" На набор формы отведено "+p.RehabDays+" дн.":"")+(injury!=null && injury.PotentialLoss>0?" Штаб понизил прогноз развития после травмы.":"");
                Log(message);
                if(p.Team==Club)Receive("Врач клуба","Возвращение в состав",message,Day);
            }
        }
    }
}