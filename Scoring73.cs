using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        public int LastRound73=-1;
        public bool ShouldSerializeLastRound73()=>LastRound73>=0;

        // Only a short roster scan is daily. No broad search for healthy clubs.
        // MarketDay62 runs after play; the first possible registration is tomorrow.
        internal void Round73()
        {
            if(!World73 || LastRound73==Day || !WindowG41(Date) || !WindowG41(Date.AddDays(1)) ||
                FinanceYear41!=KhlRules41.Year(Date.AddDays(1)) || Day+1==August(SeasonYear+1))return;
            LastRound73=Day;
            PlanRound18(Playing16,null);
        }

        void PlanRound18(IEnumerable<int> teams,Player[] pool)
        {
            foreach(int t in teams.Where(x=>!Managed(x) && !Nhl82.Is(x)).OrderBy(x=>x))
            {
                if(LeagueBids24.Any(x=>x.Buyer==t && x.Approved) || InternationalBids85.Any(x=>x.Buyer==t && !x.Rights))continue;
                var roster=Roster18(t).Where(x=>!x.Relief && !x.JuniorRights).ToArray();
                var own=OnDate18(t,roster,Day+1);
                int goalies=own.Count(Keeper42);
                bool barred=goalies<2 && Lower7(t) && !TemporaryGap18(t) && roster.Any(p=>Keeper42(p) && CountsAt64(t,p) && KeeperLimit64(t)==0);
                bool injury=roster.Any(p=>p.ReturnDay>Day && Injuries.Any(i=>i.PlayerId==p.Id && i.Day==Day));
                bool turn=Day%10==4 && ((Day/10+t)%4==0 || roster.Any(x=>x.ReturnDay>Day+12));
                bool urgent=FarmRoles.Any(pos=>own.Count(x=>x.Position==pos)<MinimumSide15(pos));
                bool review=Date.Month==8 && Date.Day==1 || Date.Month==1 && Date.Day==24 || Office62(t).Urgent ||
                    injury || turn || (Day+t)%7==0;
                if(!review && !urgent && (goalies>=3 || goalies==2 && Backups18(t,Day+1).Any()))continue;
                if(barred && Limits41(t).Cap>Cap73(t)*Million41)
                {
                    if(pool==null)pool=Players.Where(Open18).ToArray();
                    var offer=ReliefTrade18(t,pool);
                    if(offer!=null && Queue18(offer))continue;
                }
                var options=new List<Option18>();
                string need=null;
                foreach(string pos in FarmRoles.OrderByDescending(x=>x==Net88))
                {
                    int count=own.Count(p=>p.Position==pos);
                    bool shortage=count<MinimumSide15(pos);
                    if(urgent && !shortage)continue;
                    bool goalie=pos==Net88;
                    if(!shortage && count>=(goalie?3:RoleSlots(pos)+1))continue;
                    if(!shortage && !goalie && !turn && !(Deadline62 && count<RoleSlots(pos)+1))continue;
                    if(goalie && !barred){
                        var backup=Backups18(t,Day+1).Where(p=>!shortage || !p.JuniorRights || TemporaryGap18(t) ||
                            Issue41(t,p,p,p.Wage,p.Years,automated:true)==null).ToArray();
                        if(count+backup.Length>=(shortage?2:3) && (!turn || !shortage &&
                            (Lower7(t) || backup.Any(p=>!p.JuniorRights))))continue;
                    }
                    if(AgentOffers.Any(o=>o.Club==t && (!shortage || o.Due<=Day+1) &&
                        Players.Any(p=>p.Id==o.PlayerId && p.Position==pos)))continue;
                    bool reduce=goalie && barred && Limits41(t).Cap>Cap73(t)*Million41;
                    if(!reduce && (Accounts[t].Unpaid73>0 || Available14(t)<=0)){
                        if(shortage)Trace62(t,"Генменеджер · "+pos+" · нет покрытия обязательств. Пересмотр "+DateOf(Day+1));
                        continue;
                    }
                    if(need==null && (shortage || goalie))need=pos;
                    if(pool==null)pool=Players.Where(Open18).ToArray();
                    var candidates=Options18(t,pos,own,pool,shortage,reduce)
                        .OrderByDescending(x=>x.Score).ThenBy(x=>x.Bid.Fee).ThenBy(x=>x.Bid.Key42,StringComparer.Ordinal);
                    string reason="нет согласованного пакета";
                    foreach(var option in candidates)
                    {
                        var issue=ValidateLeague18(option.Bid,true);
                        if(issue!=null){reason=issue;continue;}
                        options.Add(option);break;
                    }
                    if(shortage && options.Count==0)
                        Trace62(t,"Генменеджер · "+pos+" · "+reason+" Пересмотр "+DateOf(Day+1));
                }
                var best=options.OrderByDescending(x=>x.Score).FirstOrDefault();
                if(need!=null && Free18(t,need,best?.Score??double.NegativeInfinity))continue;
                if(best!=null)Queue18(best.Bid);
            }
        }
    }
}
