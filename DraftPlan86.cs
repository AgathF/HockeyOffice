using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Ephemeral advice only. Neither player objects nor a second ledger enter
    // the guest projection. All money in this calculation is in whole USD.
    internal sealed class DraftPlan86
    {
        internal int Year,Picks,Capital,Expiring,Reserve,Closing;
        internal long Used,Limit;
        internal double Patience,Pressure;
        internal readonly Dictionary<string,double> Need=new Dictionary<string,double>();

        // Historical seven-year appearance buckets from this project's G8.4
        // snapshot. A relative planning index, never cash or a player rating.
        internal static int Value(int round,int number=0)
        {
            double Weight(int r)
            {
                var h=DraftWeights84.Quality[r-1];
                return (h[1]+4.0*h[2]+10.0*h[3])/h.Sum();
            }
            if(round<1 || round>7)return 0;
            double slot=number<=0?1:1+.08*(15.5-(number-1)%32)/15.5;
            return (int)Math.Round(100*Weight(round)/Weight(1)*slot);
        }

        internal string Text(string position)
        {
            string need=Need.TryGetValue(position,out var gap) && gap>=1?"Дефицит на позиции":
                gap<=-1?"Позиция укомплектована":"Есть конкуренция";
            return need+" · "+(Patience>=.55?"приоритет развития":"приоритет готовности")+
                ". Лимит "+Year+"/"+((Year+1)%100).ToString("00")+" по действующим условиям "+
                (Used/1e6).ToString("0.##")+" из "+(Limit/1e6).ToString("0.##")+" млн USD. "+
                "Истекает договоров основы "+Expiring+". В резерве "+Reserve+" игроков. До июня истекает прав "+Closing+".";
        }
    }

    public partial class Career
    {
        internal DraftPlan86 DraftPlanFor86(int team,Dictionary<string,Player> people)
        {
            int y=CapYear82+1;
            var b=Draft84;
            var squad=Main82(team).ToArray();
            var depth=Subs82(team).ToArray();
            var held=b.Register.Where(r=>r.Owner==team && r.Held && r.Basis!="qualifying_offer").ToArray();
            var plan=new DraftPlan86{Year=y,Used=Count82(team,y,squad,depth).Used,Limit=NhlRules82.Upper(y)-Carry88(team,y),
                Expiring=squad.Count(p=>p.ContractEnd41+p.NextTerm41<=y),Reserve=depth.Length,
                Closing=held.Count(r=>r.End<=y)};
            void Include(int round,int number)
            {
                plan.Picks++;
                plan.Capital+=DraftPlan86.Value(round,number);
            }
            if(b.Picks.Any(x=>x.Year==b.Year))
            {
                foreach(var pick in b.Picks.Where(x=>x.Year==b.Year && x.Owner==team && x.PlayerId==null))
                    Include(pick.Round,pick.Number);
            }
            else
            {
                for(int r=1;r<=7;r++)
                    foreach(int original in Nhl82.Teams)
                        if(PickOwners84.Owner(b.Year,r,original)==team)Include(r,0);
            }
            foreach(string role in CapPositions82)
            {
                int slots=RoleSlots(role);
                double retained=squad.Where(p=>p.Position==role).Sum(p=>
                    p.ContractEnd41+p.NextTerm41<=y?.3:p.AgeIn(y)>=33?.65:1);
                double reserve=depth.Where(p=>p.Position==role).Sum(p=>
                    p.ContractEnd41+p.NextTerm41<=y?.15:p.AgeIn(y)<=25?.65:.4);
                double rights=held.Where(r=>people.TryGetValue(r.Id,out var p) && !p.Retired && p.Position==role)
                    .Sum(r=>r.End<=y?.1:.3);
                // Count players likely to be under contract in the second season, too.
                double next=squad.Concat(depth).Where(p=>p.Position==role && p.ContractEnd41+p.NextTerm41>y+1)
                    .Sum(p=>p.AgeIn(y+1)>=(Keeper42(p)?35:33)?.55:p.ReturnDay>August(y+1)?.25:1);
                double insurance=role=="Вратарь"?1.5:1;
                double risk=Math.Min(1,Math.Max(0,slots-next-rights)/slots);
                plan.Need[role]=Measurements.Bound(5*(slots+insurance-retained-reserve-rights)/slots+risk,-2,3);
            }
            var aim=Plan419(team);
            // Minimum replacements are a planning cushion. They are never posted
            // as wages, and the legal cap test remains in the registration desk.
            int missing=CapPositions82.Sum(role=>Math.Max(0,RoleSlots(role)-
                squad.Count(p=>p.Position==role && p.ContractEnd41+p.NextTerm41>y)));
            plan.Pressure=Measurements.Bound(((plan.Used+missing*NhlRules82.Minimum(y))/(double)plan.Limit-.75)*5,0,1);
            plan.Patience=Measurements.Bound(.42+.40*(aim.Youth-aim.Win)+
                .001*Math.Min(180,plan.Capital)-.28*plan.Pressure,0,1);
            return plan;
        }
    }
}
