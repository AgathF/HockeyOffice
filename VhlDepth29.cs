using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // A fee paid by the other side is not recurring payroll income.
        // A sale, swap or waiver must not eat the funding of the next line.
        bool OverPlan29(int t,long payroll,string replacing=null)
        {
            if(!Active65 || !Lower7(t) || Managed(t) || payroll<=AnnualWages(t))return false;
            long waiting=AgentOffers.Where(o=>o.Club==t && o.PlayerId!=replacing && o.Due>=Day).Sum(o=>o.Rub29);
            return payroll+waiting>LowerBudget15(t);
        }

        // A club carrying previous contracts may already exceed the staff's
        // target. Only cover a bare line with a single cheap one-season deal
        // backed by cash, including employer charges. Never override Room20.
        bool CashCover29(int t,string pos)
        {
            if(Managed(t) || Suspended16(t) || Accounts[t].Unpaid73>0 ||
                Ready20(t).Count(p=>p.Position==pos)>MinimumSide15(pos) ||
                Roster18(t).Count(p=>p.Position==pos && !p.Relief && !p.JuniorRights)>=RoleSlots(pos)+1)return false;
            long full=Million41+Million41*Terms65.All[t].Bps/10000;
            if(Available14(t)<full)return false;
            var calendar=Calendar18(t);
            return calendar.Low35>=full+Math.Max(5*Million41,calendar.HeadPlan);
        }

        // A June plan can predate the return of a suspended team. Reassess
        // only a low-cost one-year opening against today's actual payroll.
        bool DepthBid29(AgentOffer bid,Player p)
        {
            int t=bid.Club;
            return Active65 && bid.Automatic41 && !bid.Cross85 && bid.Years==1 && bid.Role==0 &&
                bid.Wage<=3 && bid.Signing==0 && p!=null && p.Team<0 && !p.InSystem && !p.JuniorRights &&
                Lower7(t) && !Managed(t) && !Suspended16(t) && Accounts[t].Unpaid73==0 &&
                Available14(t)>=bid.Rub29/12 && Ready20(t).Count(q=>q.Position==p.Position)<RoleSlots(p.Position) &&
                (AnnualWages(t)+bid.Rub29+AgentOffers.Where(o=>o.Club==t && o!=bid).Sum(o=>o.Rub29)<=LowerBudget15(t) ||
                 bid.Wage==1 && !AgentOffers.Any(o=>o.Club==t && o!=bid) && CashCover29(t,p.Position));
        }

        // Propose one affordable backup at a time. The ordinary auction,
        // registration and financial controls still run on the signing day.
        bool Free29(int t,string pos,long room)
        {
            if(room<600000)return false;
            var options=Players.Where(p=>p.Team<0 && p.Position==pos && !p.JuniorRights && !p.InSystem &&
                Available15(p) && !p.Relief && Domestic82(t,p) && !Cooling41(p) && !Reserved85(p.Id) &&
                !AgentOffers.Any(o=>o.PlayerId==p.Id) && Eligible17(t,p))
                .OrderBy(p=>MarketWage(p)).ThenByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal)
                .Where(p=>CanRegister(t,p)).Take(32)
                .Select(p=>new{P=p,Wage=Quote(p,t,false,1,0,2).Accept})
                .Where(x=>x.Wage>=1 && x.Wage<=3)
                .Select(x=>new{x.P,x.Wage,Cut=EntryCut29(x.P,t,x.Wage,0)})
                .Where(x=>Pay29.Rub(x.Wage,x.Cut)<=room)
                .OrderBy(x=>Pay29.Rub(x.Wage,x.Cut)).ThenByDescending(x=>Estimate9(t,x.P));
            foreach(var x in options)
            {
                SubmitFreeAgentOffer(x.P,t,x.Wage,1,0,automatic:true,cut29:x.Cut);
                if(AgentOffers.Any(o=>o.Club==t && o.PlayerId==x.P.Id))return true;
            }
            return false;
        }

        // First pro terms for the VHL. The public estimate is available to
        // every office and does not change just because rights changed hands.
        internal int YouthTenths29(int t,Player p)
        {
            if(!World73 || !Lower7(t) || p.AgeIn(SeasonYear)<18 || !Youth41.Contains(p))return 30;
            int grade=Estimate9(-1,p);
            return grade<60?8:grade<67?15:30;
        }
        internal string FirstOffer29(int t,Player p)=>YouthYears9(p)+" г. · "+Amount41(YouthTenths29(t,p)*100000L)+" млн ₽ в год";
        bool FundYouth29(int t,Player p)
        {
            int rate=YouthTenths29(t,p),w=(rate+9)/10,cut=w*10-rate,term=YouthYears9(p);
            long cash=YouthCost9(p)*Million41+TutorPay9(p,w,term,cut)+Million41/4;
            return CanRegister(t,p) && YouthMoney9(t,cash)==null &&
                !OverPlan29(t,AnnualWages(t)+rate*100000L) &&
                Issue41(t,p,null,w,term,automated:true,cut29:cut)==null;
        }
        bool YouthCover29(int t,string pos,long room)
        {
            if(room<800000 || !WindowG41(Date.AddDays(2)) || YouthOffers9.Any(b=>b.Buyer==t && b.Until>=Day) ||
                Youth41.Any(p=>p.Holder9==t+1 && p.Position==pos))return false;
            var candidates=Youth41.Where(p=>p.Position==pos && p.Owner9<0 && p.Registered9 && !p.Signed &&
                p.JuniorRights && !p.Retired && p.AgeIn(SeasonYear)>=18 && !PendingYouth9(p.Id) && Available15(p) &&
                !Reserved85(p.Id) && YouthTenths29(t,p)*100000L<=room)
                .OrderBy(p=>YouthCost9(p)).ThenByDescending(p=>MarketRating36(t,p)+YouthTrust9(p))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).Where(YouthDepth9).Take(12);
            foreach(var p in candidates)
            {
                if(!FundYouth29(t,p))continue;
                if(YDecision9(t,p.Id,"youthBid").Ok)return true;
            }
            return false;
        }

        void StaffVhl29(int t)
        {
            if(!Active65 || !Lower7(t) || Managed(t) || Suspended16(t) ||
                !RegistrationWindow42(t,Date.AddDays(2)) || AgentOffers.Any(o=>o.Club==t))return;
            var ready=Ready20(t);
            if(!FarmRoles.Any(pos=>ready.Count(p=>p.Position==pos)<RoleSlots(pos)))return;
            var own=FillReserve15(t,DomesticPool15(t),true);
            if(Shortage15(own)=="")FillReserve15(t,own,false);
            ready=Ready20(t);
            long room=Math.Min(LowerBudget15(t)-AnnualWages(t),Available14(t)*12);
            if(Accounts[t].Unpaid73>0)room=0;
            var pending=YouthOffers9.Where(o=>o.Buyer==t && !o.Trial && o.Until>=Day).Select(o=>o.Id).ToArray();
            foreach(var slot in FarmRoles.Select(pos=>new{Pos=pos,N=ready.Count(p=>p.Position==pos)})
                .Where(x=>x.N<RoleSlots(x.Pos)).OrderBy(x=>x.N-MinimumSide15(x.Pos)))
            {
                string pos=slot.Pos;
                bool urgent=slot.N<MinimumSide15(pos);
                if(urgent && LoanCover15(t,pos))return;
                if(Youth41.Any(p=>p.Position==pos && (pending.Contains(p.Id) ||
                    p.Holder9==t+1 && (p.MoveDay9>=Day || YIssue9(t,p,"youthSign")==null))))continue;
                // Give a healthy school a route to the bench. For an immediate
                // shortage prefer an available professional on a short deal.
                long oneYear=room<Million41 && slot.N<=MinimumSide15(pos) && CashCover29(t,pos)?Million41:room;
                if((!urgent && YouthCover29(t,pos,room)) || Free29(t,pos,oneYear) ||
                    (urgent && YouthCover29(t,pos,room)))return;
                if(slot.N==MinimumSide15(pos) && LoanCover15(t,pos))return;
            }
        }
    }
}
