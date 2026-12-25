using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Host-only. An AI club uses the same staff profiles as templates for local
    // appointments. No synthetic room member, guest projection or inbox is saved.
    public sealed class AiDesk36
    {
        [XmlAttribute] public int Club, NextReview, LastDeep=-180;
        public List<ScoutContract> Scouts=new List<ScoutContract>();
        public List<Report> Reports=new List<Report>();
    }

    public partial class Career
    {
        static readonly Dictionary<string,ScoutProfile> ScoutDirectory36=
            ScoutProfile.Market.ToDictionary(s=>s.Name,StringComparer.Ordinal);
        public List<AiDesk36> AiScouts36=new List<AiDesk36>();
        public bool ShouldSerializeAiScouts36()=>AiScouts36.Count!=0;

        readonly Dictionary<int,AiDesk36> aiIndex36=new Dictionary<int,AiDesk36>();
        AiDesk36 AiDeskFor36(int team)
        {
            if(team<0 || Managed(team))return null;
            if(aiIndex36.Count!=AiScouts36.Count)
            {
                aiIndex36.Clear();
                foreach(var entry in AiScouts36)aiIndex36.Add(entry.Club,entry);
            }
            aiIndex36.TryGetValue(team,out var desk);
            return desk;
        }

        internal Report AiReport36(int team,Player p)
        {
            if(p.Team==team)return null;
            var desk=AiDeskFor36(team);
            if(desk==null)return null;
            // Dispatch excludes recently studied players. At most one retained
            // snapshot per target, and pending work never improves a bid.
            foreach(var r in desk.Reports)
                if(r.PlayerId==p.Id && r.ReadyDay<=Day && r.Scan31?.Schema344==3 && r.Scan31.Club==team &&
                    r.Scan31.Id==p.Id && r.Scan31.Kind==(Keeper42(p)?"G":"S"))return r;
            return null;
        }

        internal double MarketRating36(int team,Player p)
        {
            if(p.Team==team)return p.Overall;
            if(team==Club)return Mid36(p);
            PublicBand36(p,out int lo,out int hi);
            var report=AiReport36(team,p);
            if(report!=null && report.Scan31.RatingLow36>0)
            {
                int pad=AgePenaltyV2(report)/2;
                int lower=Math.Max(1,report.Scan31.RatingLow36-pad);
                int upper=Math.Min(99,report.Scan31.RatingHigh36+pad);
                if(upper-lower<=hi-lo)return (lower+upper)*.5;
            }
            return (lo+hi)*.5;
        }

        // The global board samples only a few free agents per position.
        // Keep personally observed free agents in this office's candidate pool
        // even when a crowded position would leave them outside that sample.
        IEnumerable<Player> ScoutBoard36(int team)
        {
            var common=Board62();
            var desk=AiDeskFor36(team);
            if(desk==null || desk.Reports.Count==0)return common;
            var studied=new HashSet<string>(desk.Reports.Where(r=>r.Scan31?.Schema344==3 && r.Scan31.Club==team && r.ReadyDay<=Day)
                .Select(r=>r.PlayerId));
            if(studied.Count==0)return common;
            return common.Concat(Players.Where(p=>p.Team<0 && studied.Contains(p.Id) && !p.Relief &&
                !p.Retired && !p.InSystem && !p.JuniorRights && Domestic82(team,p))).Distinct();
        }

        // A synchronous, narrow counterpart of AsManager: only the scout
        // ledger is switched. Never run the world, a negotiation or an await here.
        void AtScoutDesk36(AiDesk36 desk,Action action)
        {
            int prior=Club;
            var staff=Scouts;
            var reports=Reports;
            var mail=Inbox;
            try
            {
                Club=desk.Club; Scouts=desk.Scouts; Reports=desk.Reports;
                Inbox=new List<ClubMessage>();
                action();
            }
            finally { Club=prior; Scouts=staff; Reports=reports; Inbox=mail; }
        }

        internal void ScoutAiDay36()
        {
            Player[] pool=null;
            HashSet<Player> membership=null;
            foreach(int team in Playing16.Where(t=>!Managed(t)))
            {
                var desk=AiDeskFor36(team);
                if(desk==null)
                {
                    if((team+Day)%7!=0)continue;
                    desk=new AiDesk36{Club=team};
                    AiScouts36.Add(desk);
                    aiIndex36.Add(team,desk);
                }
                if(desk.Reports.Any(r=>r.ReadyDay<=Day && r.FinalTerms==null))
                    AtScoutDesk36(desk,()=>{
                        foreach(var r in Reports.Where(x=>x.ReadyDay<=Day && x.FinalTerms==null))
                        {
                            var p=ScoutTarget36(r.PlayerId);
                            if(p!=null && !p.Retired && p.Team!=Club)Observe31(p,r);
                            r.FinalTerms="Внутренняя оценка клуба";
                        }
                    });
                if(desk.NextReview>Day)continue;
                var gm=Office62(team).Manager;
                desk.NextReview=Day+16-gm.Activity/15;
                desk.Reports.RemoveAll(r=>Day-r.ReadyDay>=120 || r.ReadyDay<=Day && r.Scan31==null);
                if(pool==null)pool=Players.Where(p=>!p.Relief && !p.InSystem && !p.JuniorRights &&
                    !p.Retired && p.ReturnDay<=Day && p.Profile31!=null).ToArray();
                if(membership==null)membership=new HashSet<Player>(pool);
                // Choose targets from published information and roster gaps,
                // before changing observer. No rival reports or ceiling access.
                var own=pool.Where(p=>p.Team==team).ToLookup(p=>p.Position);
                string need=FarmRoles.OrderBy(pos=>own[pos].Count()-RoleSlots(pos))
                    .ThenBy(pos=>own[pos].Select(p=>p.Overall).DefaultIfEmpty().Average()).First();
                bool nhl=Nhl82.Is(team);
                var seen=new HashSet<string>(desk.Reports.Select(r=>r.PlayerId));
                var targets=pool.Where(p=>p.Team!=team && !seen.Contains(p.Id) &&
                        (Domestic82(team,p) ? p.Team<0 || nhl || ListedByAi62(p) || Cross73(team,p.Team) :
                            HasNhl82 && Outside85(p,team) && (p.Team<0 || p.Years<=1 || p.ListedUntil42>Day) &&
                            CheckNegotiation85(p,team,false,membership)==null))
                    .OrderByDescending(p=>{
                        PublicBand36(p,out int lo,out int hi);
                        return .5*(lo+hi)+(need==p.Position?8:0)+(p.Team<0?5:ListedByAi62(p)?3:0)+
                            gm.Youth*.01*Math.Max(0,25-p.AgeIn(SeasonYear));
                    })
                    .ThenByDescending(p=>p.LastSeasonGames).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(4).ToArray();
                int reserve=Reserve(team);
                AtScoutDesk36(desk,()=>DispatchScouts36(desk,gm,need,reserve,targets));
            }
        }

        void DispatchScouts36(AiDesk36 desk,Manager62 gm,string need,int reserve,Player[] targets)
        {
            bool lower=Lower7(Club);
            string league=Nhl82.Is(Club)?"НХЛ":lower?"ВХЛ":"КХЛ";
            // At most two annual salaries, paid only out of cash above the
            // operating reserve. Do not incur new costs during wage arrears.
            int budget=Math.Max(1,Math.Min(6,(int)(AnnualSupport(Club)/100000000L)));
            int targetCount=!lower && gm.Activity>=55 && Cash[Club]-reserve>=50 ? 2 : 1;
            bool Affordable(int cost)=>Accounts[Club].Unpaid73==0 && Cash[Club]-reserve>=cost;
            var staff=ScoutProfile.Market.Where(s=>EmployedThrough(s)>Day).ToList();
            foreach(var scout in staff)
            {
                if(EmployedThrough(scout)<=Day+18 && Affordable(scout.Price) && budget>=scout.Price &&
                    RenewIssue36(scout)==null)Renew36(scout);
                budget-=scout.Price;
            }
            while(staff.Count<targetCount && budget>0)
            {
                var hire=ScoutProfile.Market.Where(s=>s.Price<=budget && Affordable(s.Price) && HireIssue36(s)==null)
                    .OrderByDescending(s=>s.Accuracy+(s.League==league?9:0)+(s.Position==need?6:0)+
                        .001*gm.Youth*(s.Youth+s.Potential)-s.Price*(1+.04*gm.Thrift)-
                        (staff.Any(a=>a.Position==s.Position)?8:0)).FirstOrDefault();
                if(hire==null)break;
                Hire(hire);
                if(EmployedThrough(hire)<=Day)break;
                staff.Add(hire);
                budget-=hire.Price;
            }
            var idle=staff.Where(s=>Working(s)==null).ToList();
            foreach(var p in targets)
            {
                if(idle.Count==0)break;
                bool deep=!lower && gm.Youth>=65 && p.AgeIn(SeasonYear)<=23 && Day-desk.LastDeep>=180 &&
                    Affordable(50);
                var scout=idle.Select(s=>new { Scout=s,Plan=PlanV2(p,s,deep) })
                    .Where(x=>AssignmentIssue36(p,x.Scout,x.Plan)==null)
                    .OrderByDescending(x=>x.Plan.Score36).Select(x=>x.Scout).FirstOrDefault();
                if(scout==null)continue;
                Assign(p,scout,deep);
                if(PendingV2(p)==null)continue;
                if(deep)desk.LastDeep=Day;
                idle.Remove(scout);
            }
        }
    }
}
