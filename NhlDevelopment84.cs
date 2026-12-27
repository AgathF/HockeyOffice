using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Before v2 all NHL appearances used the senior Russian counter.
        // Cross-league moves were unavailable. Relabel only the NHL roster
        // and its own free agents, never Russian players with a historical ID.
        internal void MigrateMinutes84()
        {
            if(!HasNhl82 || Format84>=2) return;
            foreach(var p in Players.Concat(Reserve82))
            {
                if(!Nhl82.Is(p.Team) && !(p.Team<0 && NhlMarket82(p))) continue;
                var log=p.Progress33;
                if(log==null || log.SecondsK==0 || log.SecondsN84>0) continue;
                log.SecondsN84=log.SecondsK;
                log.PowerN84=log.Power418;
                log.KillN84=log.Kill418;
                log.SecondsK=log.Power418=log.Kill418=0;
            }
        }

        // Read actual usage in the current or most recent ten-game role window.
        // No extra minutes for a promise in a contract or for a change of club.
        static double RolePractice84(Player p)
        {
            var use=p.Usage42;
            if(use==null || use.Club!=p.Team || use.Farm427) return 1;
            var w=use.Current?.Played>=3 ? use.Current : use.Previous;
            if(w==null || w.Played<3) return 1;
            double responsibility=Keeper42(p)
                ? (double)w.Starts/w.Played
                : .6*w.Top/w.Played+.4*Math.Min(1,(w.Power+w.Kill)/(90.0*w.Played));
            return .97+.06*responsibility;
        }

        // Repeated drills have diminishing transfer to play. A recall and a new
        // assignment leave the practice counter and both fractional balances intact.
        static double ReserveScale84(int sessions)=>sessions<40?1:sessions<100?.65:.35;

        string ReserveNote84(Player p)
        {
            int n=p.Progress33?.Year==SeasonYear?p.Progress33.ReservePractices84:0;
            string state=p.ReturnDay>Day?"лечение":p.RehabDays>0?"восстановление":
                n>=100?"низкая отдача без матчей":n>=40?"отдача снизилась":"до 4 занятий в неделю";
            return "Тренировки в резерве за сезон · "+n+" · "+state+". Для игровой практики нужен выход на лёд в НХЛ.";
        }

        void PracticeReserve84()
        {
            foreach(var group in Reserve82.Where(p=>!p.Retired).GroupBy(p=>p.Team))
            {
                var staff=TeachingStaff41(group.Key);
                int load=PracticePlan[group.Key]<0?2:PracticePlan[group.Key];
                foreach(var p in group) ReserveDrill84(p,staff,load);
            }
        }

        void ReserveDrill84(Player p,Teaching41 staff,int plan)
        {
            if(p.Retired || p.Progress33?.LastRest==Day) return;
            var log=p.Log33(SeasonYear);
            bool played=log.LastGame==Day;
            var date=Date;
            bool slot=date.DayOfWeek==DayOfWeek.Tuesday || date.DayOfWeek==DayOfWeek.Friday ||
                (date.Month!=6 && date.Month!=7 &&
                (date.DayOfWeek==DayOfWeek.Monday || date.DayOfWeek==DayOfWeek.Thursday));
            // No second session after playing, sitting on the game roster, or
            // recovering with the first team on the same calendar date.
            // ReportRecoveries runs once for both NHL pools at the start of
            // the day. Do not decrement rehabilitation a second time here.
            int load=slot && !played && log.LastChance!=Day && p.ReturnDay<=Day
                ? SafeLoad63(p,Math.Min(2,Work418(p,plan))) : 0;
            if(p.RehabDays>0)load=Math.Min(load,1);
            p.Acclimate();
            p.ConditionBody(played,p.ReturnDay>Day,load);
            Recover63(p,load,0,played);
            if(load==0) return;
            double scale=ReserveScale84(log.ReservePractices84);
            log.Practices++;
            log.ReservePractices84++;
            double teaching=Development33.Teaching42(PracticeSpeed41(staff,p),facility:Practice63(p));
            Earn33(p,false,(load==1?.24:.48)*teaching*scale);
            if(Development33.Sample(p.Id,unchecked(BargainingSeed+Day*7919),"reserve-injury")<Development33.PracticeRisk(p,load))
            {
                var rnd=new Random(unchecked(BargainingSeed+Day*7919+StringSeed(p.Id)));
                var injury=Health.Diagnose(rnd,p.Id,Day);
                injury.Source="Тренировка в резерве НХЛ";
                RegisterInjury(p,injury,rnd);
                MailTo(p.Team,"Врач клуба","Травма в резерве",p.Name+" · "+injury.Description+
                    ". Ожидаемый допуск "+Return63(p)+".",Day);
            }
        }

        // Outside the simulated leagues only a modest off-site training block
        // is known. No invented teams, box scores, rights-owner staff or ice credit.
        internal void TrainingUnsigned84(Player p)
        {
            if(p==null || p.Signed || p.Retired || p.Team>=0 || p.Progress33?.LastAge==SeasonYear) return;
            bool alreadyTrained=p.Progress33?.Year==SeasonYear-1 &&
                (p.Progress33.Appearances>0 || p.Progress33.Practices>0);
            AgeSeason33(p);
            if(alreadyTrained || p.ReturnDay>Day || p.DevelopmentAge343(SeasonYear)>25) return;
            int first=Math.Max(August(SeasonYear-1),Math.Max(p.AssignedDay,p.ReturnDay));
            int days=August(SeasonYear)-first;
            if(days>0) Earn33(p,false,18.0*Math.Min(1,days/365.0));
        }
    }
}
