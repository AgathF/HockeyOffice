using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        public int LastRound73=-1;
        public bool ShouldSerializeLastRound73()=>LastRound73>=0;
        // A short competitive round uses the same checks as a human offer.
        // No opponent cash, private report, actual ceiling or future performance in the ranking.
        internal void Round73()
        {
            if(!World73 || LastRound73==Day || !WindowG41(Date) || Day%10!=4)return;
            LastRound73=Day;
            var offers=new List<Tuple<double,Proposal73>>();
            var pool=Players.Where(p=>p.Team>=0 && !Managed(p.Team) && p.ReturnDay<=Day && !p.Retired && !p.InSystem &&
                !p.Relief && p.NextWage41==0 && !Cooling41(p) && !Suspended16(p.Team)).ToArray();
            foreach(int t in Playing16.Where(x=>!Managed(x)))
            {
                var a=Office62(t);
                bool minor=Lower7(t);
                // A player unavailable for a transfer still occupies a roster slot.
                var own=Players.Where(p=>p.Team==t && !p.Retired && !p.InSystem && !p.Relief && p.ReturnDay<=Day).ToArray();
                var hurt=Players.Where(p=>p.Team==t && p.ReturnDay>Day+12).Select(p=>p.Position).ToArray();
                if((Day/10+t)%4!=0 && hurt.Length==0)continue;
                if(Transactions41.Count(d=>d.Buyer==t && d.Day>=August(SeasonYear) && d.Seller>=0 && d.Kind=="переход" && Cross73(t,d.Seller))>=2)continue;
                double best=1.5;Player choice=null;
                foreach(var pos in FarmRoles)
                {
                    int need=RoleSlots(pos);
                    var depth=own.Where(p=>p.Position==pos).OrderByDescending(p=>p.Overall).ToArray();
                    if(depth.Length>need+2 && !hurt.Contains(pos))continue;
                    double weak=depth.Take(need).Select(p=>p.Overall).DefaultIfEmpty(64).Last();
                    var options=pool.Where(p=>p.Position==pos && Lower7(p.Team)!=minor &&
                        (!minor || MarketRating36(t,p)<81 && (ListedByAi62(p) || p.AgeIn(SeasonYear)>=31 ||
                        p.AppearanceDays.Count(d=>d>Day-30)<5)) && (minor || MarketRating36(t,p)>=70))
                        .OrderByDescending(p=>MarketRating36(t,p)+(minor?0:.45*Math.Max(0,25-p.AgeIn(SeasonYear)))-
                            .14*ExpectedCost419(p,t,FinanceYear41)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(6);
                    foreach(var p in options)
                    {
                        if(!Eligible17(t,p) || Registration73(t,p)!=null || Thin73(p.Team,p,null))continue;
                        var age=p.AgeIn(SeasonYear);
                        double score=Ready73(p,t)-weak+(depth.Length<need?4:0)+(hurt.Contains(pos)?4:0)
                            +Math.Max(0,25-age)*(a.Course==Direction62.Youth?.95:.53)
                            +(minor && age>=31 && age<35?1.4:0)+(ListedByAi62(p)?2:0)
                            -(minor?.26:.12)*ExpectedCost419(p,t,FinanceYear41);
                        if(minor && File7(t).Wants && age<=26)score+=1.2;
                        if(score>best){best=score;choice=p;}
                    }
                }
                if(choice==null)continue;
                var bid=Draft73(choice,t);
                bid.Fee+=Math.Min(5,Math.Max(0,(int)best/3));
                if(!Room17(SnapshotFor62(t),choice,bid.Wage,bid.Fee) || bid.Fee>Money(t)/Million*.23 || bid.Wage+Payroll(t)>AiLimit41(t) ||
                    !Sustainable62(SnapshotFor62(t),choice,bid.Wage,bid.Years))continue;
                offers.Add(Tuple.Create(best,bid));
            }
            var completed=new HashSet<int>();
            foreach(var group in offers.GroupBy(x=>x.Item2.Take.Id).OrderByDescending(g=>g.Max(x=>x.Item1)))
            {
                foreach(var x in group.OrderByDescending(item=>item.Item2.Fee+item.Item2.Role*2+item.Item1*.25))
                {
                    var d=x.Item2;if(completed.Contains(d.Seller) || completed.Contains(d.Buyer))continue;
                    var result=CloseDeal73(d,true);
                    Trace62(d.Buyer,"рынок двух лиг · претендентов "+group.Count()+" · "+result);
                    if(d.Take.Team!=d.Buyer)continue;
                    completed.Add(d.Seller);completed.Add(d.Buyer);
                    break;
                }
                if(completed.Count>=4)break;
            }
        }
    }
}
