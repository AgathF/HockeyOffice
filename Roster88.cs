using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        long RateFloor88(int year,Player[] bench,string role)=>bench.Where(p=>p.Position==role && p.ReturnDay<=Day)
            .Select(p=>Rate82(p,year).Net-Rate82(p,year).Charge(true)).DefaultIfEmpty().Max();

        // A club may exercise its own existing entry rights before calling a goalie.
        // Never generate an extra contract, cross an international agreement or sign
        // on behalf of a human manager who only requested lineup assistance.
        bool DevelopKeeper88(NhlOffice82 b,bool camp)
        {
            int t=b.Team,y=b.Year;
            if(Managed(t) || Draft84==null || Money(t)<10000000 || Accounts[t].Unpaid73>0 ||
                Date>NhlRules82.Deadline(y) || Freeze87)return false;
            var all=Main82(t).Concat(Subs82(t)).Where(Keeper42).ToList();
            int ready=all.Count(p=>Ready88(p));
            if(ready>=2 && (!camp || all.Count>=3) || all.Count>=5)return false;
            int span=ScoutSpan84(t);
            var prospect=Draft84.Unsigned.Where(p=>Keeper42(p) && p.ReturnDay<=Day && EntryIssue84(Draft84.Find(p.Id),p,t)==null)
                .Select(p=>new{P=p,Score=Estimate84(p,t,span)}).Where(x=>x.Score>=(ready<2?60:68))
                .OrderByDescending(x=>x.Score).ThenBy(x=>x.P.Id,StringComparer.Ordinal).FirstOrDefault();
            if(prospect==null)return false;
            Sign84(Draft84.Find(prospect.P.Id),prospect.P);
            Trace62(t,"Вратарь резерва · первый договор · "+prospect.P.Name);
            return true;
        }

        // Domestic leagues retain their own windows, quotas and economic checks.
        // Count affiliated goalies once. A manager's summer mandate ends in August.
        void DomesticDepth88()
        {
            if(!World73 || Date.Day%7!=2 || Date.Month==6 || Date.Month==7)return;
            foreach(int t in Playing16.Where(x=>!Nhl82.Is(x)))
            {
                if(Managed(t) && (!Assisted(t) || Date.Month!=8) || !RegistrationWindow42(t,Date.AddDays(2)) ||
                    AgentOffers.Any(o=>o.Club==t) || Money(t)<=0 || Accounts[t].Unpaid73>0)continue;
                var pool=Lower7(t)?Eligible73(t):Players.Where(p=>p.Team==t).Concat(Farm.Where(p=>p.Team==t && CanRegister(t,p)));
                var keepers=pool.Where(p=>Keeper42(p) && Ready88(p)).ToList();
                if(keepers.Count>=2)continue;
                var free=Players.Where(p=>p.Team<0 && Keeper42(p) && !p.InSystem && Ready88(p) &&
                        FitsRoster62(t,p) && !Cooling41(p))
                    .Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,0).Ask,Grade=MarketRating36(t,p)})
                    .Where(x=>x.Ask>0 && x.Ask*Million41<=Money(t) && x.Grade>=(Lower7(t)?58:64))
                    .OrderByDescending(x=>x.Grade-.28*x.Ask-.25*Math.Max(0,x.P.AgeIn(SeasonYear)-30))
                    .ThenBy(x=>x.P.Id,StringComparer.Ordinal);
                foreach(var x in free.Take(10))
                {
                    SubmitFreeAgentOffer(x.P,t,x.Ask,1,0,automatic:true);
                    if(AgentOffers.Any(o=>o.Club==t))break;
                }
            }
        }

        // Selection tie-break for an actual trial. It expires with minutes or time,
        // never exposes hidden ceilings to the coach and never overrides a chosen starter.
        double TrialScore88(Player p,int t)
        {
            if(!Nhl82.Is(t) || Managed(t) || p.AgeIn(SeasonYear)>24 || Day-p.AssignedDay>28 ||
                p.Progress33?.SecondsN84>10800)return 0;
            return p.Fatigue>35 || p.RehabDays>0?0:1.6;
        }
        internal bool Promote88(int t)
        {
            if(Managed(t) || !Nhl82.Is(t))return false;
            int y=CapYear82;
            var active=Main82(t).ToArray();
            if(active.Any(p=>p.WaiverUntil>0))return false;
            var bench=Subs82(t).ToArray();
            var v=Count82(t,y,active,bench);
            if(v.Active>23 || v.Floor<NhlRules82.Lower(y) || v.Exception>0)return false;
            foreach(var p in bench.Where(p=>Ready88(p) && p.AgeIn(y)<=(Keeper42(p)?26:24) &&
                Day-p.AssignedDay>=14 && p.RehabDays==0 && p.ListedUntil42<=Day)
                .OrderByDescending(p=>p.Overall).ThenBy(p=>p.Id,StringComparer.Ordinal))
            {
                var group=active.Where(q=>q.Position==p.Position && q.ReturnDay<=Day)
                    .OrderByDescending(q=>q.Overall).ToList();
                int need=RoleSlots(p.Position);
                if(group.Count<need)continue;
                var cutoff=group[need-1];
                int tolerance=cutoff.AgeIn(y)>=32 || cutoff.Fatigue>25?2:1;
                if(p.Overall<cutoff.Overall-tolerance || p.Overall<68)continue;
                Player down=null;
                if(v.Active==23 || group.Count>need)
                {
                    down=group.Where(q=>CanSend82(q) && !OnCall88(q) && q.ListedUntil42<=Day &&
                        q.Overall<=p.Overall && Day-q.AssignedDay>=28 && q.Role==Hockey.Roles[0])
                        .OrderBy(q=>q.Overall).ThenByDescending(q=>q.AgeIn(y))
                        .FirstOrDefault(q=>NorthWindow87(q)==null && Exempt87(q,out _));
                    if(down==null || down.Overall==p.Overall && down.AgeIn(y)<=p.AgeIn(y))continue;
                }
                var swap=bench.Where(x=>x!=p).ToList();
                if(down!=null)swap.Add(down);
                var after=Count82(t,y,active.Where(x=>x!=down).Concat(new[]{p}),swap);
                if(Valid82(after,y)!=null || Money(t)<Math.Max(0,after.Cash-v.Cash)*10/12)continue;
                if(down!=null)Change88(down,false);
                Change88(p,true);
                Trace62(t,"Тренировочный сбор и конкуренция за место · "+p.Name);
                return true;
            }
            return false;
        }

        // Releasing a weak extra slot and reaching the salary floor are separate
        // decisions. Avoid rolling both back because a free agent needs two days.
        bool Trim88(int t,bool forBid)
        {
            if(Managed(t))return false;
            var a=Main82(t).ToList();
            int y=CapYear82;
            if(a.Any(x=>x.WaiverUntil!=0))return false;
            var v=Count82(t,y);
            if(v.Active<23 || !forBid && v.Active<=23)return false;
            var p=a.Where(x=>CanSend82(x) && !OnCall88(x) && x.ListedUntil42<=Day &&
                    a.Count(q=>q.Position==x.Position && q.ReturnDay<=Day)>RoleSlots(x.Position) &&
                    (forBid || Date<NhlRules82.Filing(y) || v.Floor-Rate82(x,y).Net+Rate82(x,y).Charge(true)>=NhlRules82.Lower(y)))
                .OrderByDescending(x=>!forBid && Date>=NhlRules82.Filing(y) && Exempt87(x,out _))
                .ThenBy(x=>x.Overall+.35*Math.Max(0,25-x.AgeIn(y))).ThenBy(x=>x.Id,StringComparer.Ordinal)
                .FirstOrDefault(x=>NorthWindow87(x)==null && (!Managed(t) || Exempt87(x,out _)));
            if(p==null)return false;
            if(Exempt87(p,out _))Change88(p,false);else Start87(p);
            return true;
        }

        // Cross-position NHL swap only if both depth charts, both GMs and the
        // standard trade validator agree. No forced waivers or manager assets.
        bool TradeDepth88(int t,string role,Player[] active)
        {
            if(Managed(t) || Date>NhlRules82.Deadline(CapYear82) || Freeze87)return false;
            var spare=active.Where(p=>Ready88(p) && !OnCall88(p) && p.Position!=role &&
                p.ListedUntil42<=Day && Day-p.ClubEntryDay>=28 &&
                active.Count(q=>q.Position==p.Position && q.ReturnDay<=Day)>RoleSlots(p.Position))
                .OrderBy(p=>p.Overall).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            if(spare.Length==0)return false;
            var available=Players.Where(p=>Nhl82.Is(p.Team) && p.Team!=t && !Managed(p.Team) && p.Position==role &&
                Ready88(p) && !OnCall88(p) && p.ListedUntil42<=Day && Day-p.ClubEntryDay>=28)
                .GroupBy(p=>p.Team).Where(g=>g.Count()>RoleSlots(role))
                .SelectMany(g=>g.OrderBy(p=>p.Overall).Take(g.Count()-RoleSlots(role)));
            // A goalie can also be acquired from another organization's depth.
            // Check the whole exchange before moving him out of that reserve.
            var backups=SubsForTrade88(t,role);
            var other=available.Concat(backups)
                .OrderByDescending(p=>MarketRating36(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal);
            foreach(var b in other)
            foreach(var a in spare)
                if(SwapGain82(b,a)>=.35 && SwapGain82(a,b)>=-3 && CanSwap82(a,b,fromReserve:Reserve82.Contains(b))==null)
                {
                    if(Reserve82.Contains(b))Change88(b,true);
                    ExecuteSwap82(a,b);return true;
                }
            return false;
        }

        IEnumerable<Player> SubsForTrade88(int t,string role)
        {
            if(role!=Net88)yield break;
            foreach(var group in Reserve82.Where(p=>Keeper42(p) && p.Team!=t && !Managed(p.Team) &&
                Ready88(p) && p.ListedUntil42<=Day && Day-p.ClubEntryDay>=28).GroupBy(p=>p.Team))
            {
                var ready=Main82(group.Key).Where(Ready88).ToArray();
                // Retain a pair and an additional contracted reserve.
                if(ready.Count(Keeper42)<2 || group.Count()<2 || Count82(group.Key,CapYear82).Active>=23)continue;
                yield return group.OrderBy(p=>p.Overall).ThenBy(p=>p.Id,StringComparer.Ordinal).First();
            }
        }

        internal void PlanRoster88(NhlOffice82 b)
        {
            int t=b.Team,y=b.Year;
            int left=(NhlRules82.Filing(y)-Date).Days;
            if(!Help88(t) || Date>NhlRules82.Deadline(y) || Managed(t) && left<0)return;
            bool camp=left>=0;
            if(camp && left<=30 && !Managed(t))
            {
                if(left>1)PlanFloor15(b);
                else if(TradeLimit15(t,y))return;
            }
            if(camp && left<=10 || !camp && Day%7==t%7)
            {
                var current=Count82(t,y);
                if(current.Active>23 && current.Used<=current.Limit(y))Trim88(t,false);
                if(left==7 || left<0 && (Day/7)%3==t%3)Promote88(t);
            }
            if(b.Emergency88.NextBid>Day || left>61 || !RegistrationWindow42(t,Date.AddDays(2)))return;
            if(DevelopKeeper88(b,camp))Recall88(b,Net88,!camp,false);
            var active=Main82(t).ToArray();
            var bench=Subs82(t).ToArray();
            var depth=active.Concat(bench).ToArray();
            var pending=AgentOffers.Where(o=>o.Club==t).ToArray();
            if(pending.Any(o=>!o.Automatic41) || InternationalBids85.Any(o=>o.Buyer==t))return;
            var wants=new List<string>();
            foreach(string role in CapPositions82)
            {
                int need=RoleSlots(role);
                int ready=depth.Count(p=>p.Position==role && p.ReturnDay<=Day+2 && p.WaiverUntil==0);
                if(ready<need || role==Net88 && ready<3 && camp && !Managed(t))wants.Add(role);
            }
            var v=Count82(t,y,active,bench);
            long waiting=pending.Sum(o=>(long)o.Wage)*100000;
            long gap=NhlRules82.Lower(y)-v.Floor-waiting+Math.Max(0,v.Active-23)*NhlRules82.Buried(y);
            bool crisis=depth.Count(p=>Keeper42(p) && p.ReturnDay<=Day+2)<2;
            if(gap<=0 && (wants.Count==0 || pending.Length>0) || pending.Length>=3)return;
            if(!camp && !crisis && Day%7!=t%7)return;
            b.Emergency88.NextBid=Day+(gap>0 && camp && left<=14?1:2);
            int places=23-(camp?Math.Max(v.Active,active.Length):v.Active)-pending.Length;
            bool chronic=wants.Any(r=>depth.Count(p=>p.Position==r && p.ReturnDay<=Day+21)<RoleSlots(r));
            if(places<=0 && pending.Length==0 && (gap>0 || crisis) && left<=11 && Trim88(t,true))return;
            bool canPay=Available14(t)>0 && Accounts[t].Unpaid73==0 && depth.Length+pending.Length<50;
            places=Math.Min(places,50-depth.Length-pending.Length);
            if(places>0 && canPay)
            {
                int target=(int)Math.Ceiling(gap/(100000m*places));
                // Use the player's public ask and the actual role available.
                // Keep one minimum salary per unfilled position after this offer.
                var pool=Players.Where(p=>p.Team<0 && !p.InSystem && Ready88(p) && Domestic82(t,p) &&
                    (gap>0 || wants.Contains(p.Position)) && FitsRoster62(t,p) &&
                    !pending.Any(o=>o.PlayerId==p.Id))
                    .Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,0).Ask,Grade=MarketRating36(t,p)})
                    .Where(x=>x.Ask<=250 && v.Used+waiting+x.Ask*100000L<=v.Limit(y) &&
                        Available14(t)>=x.Ask*Million41/12)
                    .OrderByDescending(x=>crisis && Keeper42(x.P))
                    .ThenByDescending(x=>wants.Contains(x.P.Position) && depth.Count(q=>q.Position==x.P.Position && q.ReturnDay<=Day+2)<RoleSlots(x.P.Position))
                    .ThenByDescending(x=>x.Ask>=target)
                    .ThenByDescending(x=>gap>0 && x.Ask<target?x.Ask:0)
                    .ThenByDescending(x=>x.Grade-.28*Math.Max(0,x.P.AgeIn(y)-31)-.035*Math.Max(0,x.Ask-target))
                    .ThenBy(x=>x.P.Id,StringComparer.Ordinal);
                foreach(var x in pool.Take(28))
                {
                    var p=x.P;
                    if(pending.Length!=0 && (v.Used+waiting+x.Ask*100000L>v.Limit(y) ||
                        active.Count(q=>q.Position==p.Position)+pending.Count(o=>Players.Any(q=>q.Id==o.PlayerId && q.Position==p.Position))>=
                        (Keeper42(p)?3:p.Position=="Защитник"?9:16)))continue;
                    int missing=CapPositions82.Sum(role=>Math.Max(0,RoleSlots(role)-
                        depth.Count(q=>q.Position==role && q.ReturnDay<=Day+2)-(p.Position==role?1:0)));
                    if(v.Used+waiting+x.Ask*100000L+missing*NhlRules82.Minimum(y)>v.Limit(y))continue;
                    if(!crisis && gap<=0 && !chronic && x.Ask>19)continue;
                    if(gap<=0 && !wants.Contains(p.Position))continue;
                    SubmitFreeAgentOffer(p,t,x.Ask,1,0,automatic:true);
                    if(AgentOffers.Any(o=>o.Club==t && o.PlayerId==p.Id))return;
                }
            }
            if(chronic && wants.Count>0 && pending.Length==0)TradeDepth88(t,crisis?Net88:wants[0],active);
        }
    }
}
