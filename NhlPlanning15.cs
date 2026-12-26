using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // At renewal leave space for a market contract when a further minimum
        // entry in reserve cannot get the club to the floor. Keep scarce roles.
        bool ReserveContract15(int team,int contracts)
        {
            if(contracts<48)return false;
            int y=CapYear82;
            long gap=NhlRules82.Lower(y)-Count82(team,y).Floor;
            return gap>(50-contracts)*NhlRules82.Minimum(y);
        }

        // A club with no prospect of reaching the floor internally needs time
        // for several independent offers. Wait for small gaps and normal camp
        // decisions. The last two mornings still have the ordinary RC14 path.
        void PlanFloor15(NhlOffice82 b)
        {
            int t=b.Team,y=b.Year;
            var a=Main82(t).ToArray();
            int room=50-a.Length-Subs82(t).Count();
            if(room>2 || a.Any(p=>p.WaiverUntil>0))return;
            var v=Count82(t,y,a);
            long gap=NhlRules82.Lower(y)-v.Floor;
            if(gap<=(room+2)*NhlRules82.Buried(y))return;
            if(v.Goalies<2 || v.Defenders<6 || v.Forwards<12)
                Cover88(b,false,false);
            TradeLimit15(t,y);
        }

        // Reject a partner's offer if a known return or a closing call would
        // push them out of compliance. Do not spend a forecast waiver award.
        bool SafePartner15(int t,Player give,Player take)
        {
            var b=Book82(t);
            foreach(int day in ReturnDays15(b))
            {
                var old=ReturnTotals14(b,day,out var a,out var r,out _,out _);
                if(!a.Remove(give))return false;
                a.Add(take);
                var next=Count82(t,b.Year,a,r,asOf:day);
                if(next.Floor<Math.Min(old.Floor,NhlRules82.Lower(b.Year)) ||
                    next.Used-next.Limit(b.Year)>Math.Max(0,old.Used-old.Limit(b.Year)) ||
                    next.Exception>old.Exception)return false;
            }
            return true;
        }

        IEnumerable<int> ReturnDays15(NhlOffice82 b)
        {
            int last=(new DateTime(b.Year+1,4,10)-Fixture.Start).Days;
            return Main82(b.Team).Where(p=>p.ReturnDay>Day && p.ReturnDay<=last)
                .Select(p=>p.ReturnDay).Distinct().OrderBy(day=>day);
        }

        // The last waiver day precedes a closed transfer window by 24 hours.
        // Price the roster on each actual recovery date, not just tomorrow.
        void PlanWindow15(NhlOffice82 b)
        {
            int t=b.Team,y=b.Year;
            if(Managed(t) || Freeze87 || Date>NhlRules82.Deadline(y) ||
                b.Emergency88.Ir.Count==0 && b.Exempt.Count==0)return;
            int until=Day+3;
            if(Date.Month==12 && (Date.Day==18 || Date.Day==19))until=Day+27-Date.Day;
            if(Date>=NhlRules82.Deadline(y).AddDays(-1))until=(new DateTime(y+1,4,10)-Fixture.Start).Days;
            foreach(int day in ReturnDays15(b).Where(d=>d<=until).ToArray())
            {
                for(int step=0;step<6;step++)
                {
                    var v=ReturnTotals14(b,day,out var projected,out var bench,out int pending,out _);
                    int max=MaxActive82(y,day);
                    if(v.Floor<NhlRules82.Lower(y) && pending==0 && day>Day && v.Used<=v.Limit(y))
                    {
                        long loss=Count82(t,y).Floor-v.Floor;
                        if(loss>0 && TradeLimit15(t,y,loss))continue;
                    }
                    if(v.Active<=max && v.Used<=v.Limit(y))
                    {
                        // If relief expires after the market shuts, leave room
                        // for one minimum recall at a position with no spare.
                        long need=NhlRules82.Minimum(y)-(v.Limit(y)-v.Used);
                        if(need>0 && Date==NhlRules82.Deadline(y) && day>Day && b.Emergency88.Calls.Count>0 &&
                            v.Relief<Count82(t,y).Relief && CapPositions82.Any(role=>
                                projected.Count(p=>p.Position==role && p.ReturnDay<=day)<=RoleSlots(role)))
                            TradeLimit15(t,y,saving:need);
                        break;
                    }
                    var relief=new List<string>();
                    v=PlanRelief14(t,y,day,projected,bench,relief);
                    if(v.Active<=max && v.Used<=v.Limit(y))break;
                    var a=Main82(t).ToList();
                    var available=Down14(t,a,day).Where(projected.Contains)
                        .Where(p=>v.Active>max || Rate82(p,y).Net>Rate82(p,y).Charge(true))
                        .Select(p=>new{P=p,Direct=Exempt87(p,out _),Loss=Rate82(p,y).Net-Rate82(p,y).Charge(true)})
                        .OrderByDescending(x=>v.Floor-x.Loss>=NhlRules82.Lower(y))
                        .ThenByDescending(x=>x.Direct).ThenBy(x=>Estimate9(t,x.P)).ThenBy(x=>x.Loss)
                        .ThenBy(x=>x.P.Id,StringComparer.Ordinal).ToArray();
                    var best=available.FirstOrDefault();
                    if(best==null)
                    {
                        if(v.Used>v.Limit(y) && pending==0 && TradeLimit15(t,y,saving:v.Used-v.Limit(y)))continue;
                        break;
                    }
                    if(v.Floor-best.Loss<NhlRules82.Lower(y))
                    {
                        if(pending!=0 || !TradeLimit15(t,y,Count82(t,y).Floor-v.Floor+available.Min(x=>x.Loss)))break;
                        continue;
                    }
                    // Ordinary exempt moves can wait for tomorrow unless a
                    // freeze or deadline would then prohibit them.
                    if((best.Direct || day>Day+1) && Date<NhlRules82.Deadline(y) && !TransferFreeze87(Date.AddDays(1)))break;
                    if(Valid82(Count82(t,y,a.Where(p=>p!=best.P),Subs82(t).Concat(new[]{best.P})),y)!=null)break;
                    if(best.Direct)Change88(best.P,false);
                    else Start87(best.P);
                    Trace62(t,"НХЛ · подготовка к возврату "+DateOf(day)+(best.Direct?" · резерв":" · отказы"));
                }
            }
        }

        // An ordinary medical call must not depend on relief expiring before
        // the injury. Do not turn it into a retroactive 50.10(e) exception.
        bool FeasibleCall15(NhlOffice82 b,Player p)
        {
            if(Managed(b.Team) || Date<NhlRules82.Deadline(b.Year) && !Freeze87)return true;
            foreach(int day in ReturnDays15(b))
            {
                if(Freeze87 && day>Day+27-Date.Day)break;
                var v=ReturnTotals14(b,day,out var a,out var r,out _,out _);
                if(a.Count(q=>q.Position==p.Position && q.ReturnDay<=day)>=RoleSlots(p.Position))break;
                if(!r.Remove(p))return false;
                a.Add(p);
                var next=Count82(b.Team,b.Year,a,r,asOf:day);
                if(next.Used>next.Limit(b.Year) || next.Exception>v.Exception || next.Active>MaxActive82(b.Year,day))
                    return false;
            }
            return true;
        }

        string RepairRegistration15(NhlOffice82 b,bool game)
        {
            int t=b.Team,y=b.Year;
            string issue=Balance82(t,true);
            if(Managed(t) || issue==null)return issue;
            if(Freeze87 || Date>NhlRules82.Deadline(y))
            {
                if(!game)Trace62(t,"НХЛ · заявка не принята · "+issue);
                return issue;
            }
            // Do not wait for the next weekly market pass after a loss of floor.
            for(int step=0;step<4;step++)
            {
                var v=Count82(t,y);
                int extra=Math.Max(0,v.Active-MaxActive82(y));
                long loss=Down14(t,Main82(t).ToList(),Day).Select(p=>Rate82(p,y).Net-Rate82(p,y).Charge(true))
                    .OrderBy(n=>n).Take(extra).Sum();
                if(v.Used>v.Limit(y))
                {
                    if(!TradeLimit15(t,y,urgent:true,saving:v.Used-v.Limit(y)))break;
                }
                else if(v.Floor-loss>=NhlRules82.Lower(y) || !TradeLimit15(t,y,loss,true))break;
                issue=Balance82(t,true);
                if(issue==null)break;
            }
            if(issue!=null && !game)Trace62(t,"НХЛ · заявка не принята · "+issue);
            return issue;
        }
    }
}
