using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Regulation rates. The fast model subsequently awards one deciding goal on every draw.
        internal const double LowerHome42=2.49, LowerAway42=2.25;

        internal double LowerStrength42(int id,Player[] squad)
        {
            // Use the squad that actually dresses, including loaned players. The staff
            // belong to the playing club. A permanent strength bonus by ID would survive
            // every rebuild. Energy affects performance once after the team is selected.
            double skill=squad.Sum(p=>(p.Overall*p.Efficiency()-69)*(Keeper42(p)?.14:.05));
            double vacancies=FarmRoles.Sum(pos=>Math.Max(0,(pos=="Вратарь"?1:RoleSlots(pos))-squad.Count(p=>p.Position==pos)));
            double bench=0;
            if(World73)
            {
                int t=Registry7.VSlot(id),style=SystemFor(t);
                var staff=Staff[t];
                double system=squad.Select(p=>(double)Hockey.Fit(p,style)-p.Overall).DefaultIfEmpty().Average();
                bench=.16*system+.05*(HeadStyle(t,style)-75)+.012*(staff.PowerPlay+staff.PenaltyKill-150)
                    +.018*(staff.Goalkeeping-75);
            }
            return 69+skill+bench-.75*vacancies;
        }
    }
}
