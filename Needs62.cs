using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Need62
    {
        internal readonly double[] Gap=new double[7];
        internal readonly int[] Filled=new int[7];
        internal readonly double[] Future=new double[7];
        internal readonly Dictionary<Player,int> Slot=new Dictionary<Player,int>();
        internal double Power, Kill, Mismatch;
        internal string RareHand;
        internal int Main => Enumerable.Range(0,7).OrderByDescending(i=>Gap[i]).First();
        internal static readonly string[] Names={"левый край","центр нападения","правый край","левая сторона защиты",
            "правая сторона защиты","основной вратарь","резервный вратарь"};
        internal static string Position(int i) => i<3 ? "Нападающий" : i<5 ? "Защитник" : "Вратарь";

    }

    public partial class Career
    {
        // Local v2 reports belong only to the manager viewing them.
        internal bool Observed62(Player p,int t)
        {
            if(t<0 || p.Profile31==null) return false;
            if(p.Team==t || p.Known) return true;
            if(t==Club) return LeadingV2(p,true)!=null;
            if(Managed(t)) return false;
            Production41 record;
            return p.Team<0 || ListedByAi62(p) || AiReport36(t,p)!=null || regular41.TryGetValue(p.Id,out record) && record.Games>=6;
        }
        internal int ObservationSpan62(Player p,int t)
        {
            if(t<0) return 10;
            if(t==p.Team) return 1;
            if(t==Club)
            {
                var r=LeadingV2(p,true);
                return r!=null ? r.Span+AgePenaltyV2(r) : p.Known?8:99;
            }
            return Math.Max(6,Math.Min(16,(p.Known?6:9)+(95-ScoutSkill(t,p.Position))/4));
        }

        internal ScoutSlice31 Observation62(Player p,int t)
        {
            if(!Observed62(p,t)) return null;
            var report=t==p.Team ? null : t==Club ? LeadingV2(p,true) : AiReport36(t,p);
            if(report!=null)
            {
                var v=report.Scan31;
                int pad=AgePenaltyV2(report)/2;
                return new ScoutSlice31 { Schema344=v.Schema344, Club=t, Id=p.Id, Day=v.Day, Kind=v.Kind, Map=v.Map, Hand=v.Hand,
                    FutureLow=v.FutureLow, FutureWidth=v.FutureWidth+2*pad,
                    Min=v.Min.Select(x=>(byte)Math.Max(1,x-pad)).ToArray(),
                    Max=v.Max.Select(x=>(byte)Math.Min(99,x+pad)).ToArray() };
            }
            var band=ScoutSlice31.Make(p,Day,t,ObservationSpan62(p,t));
            if(t!=p.Team) { band.Map="??????"; band.Hand=null; }
            return band;
        }

        double TrainingEstimate62(int t,Player p)
        {
            if(p.Team==t || Managed(t)) return CoachDevelopment(t,p);
            // Rival commitments and individual training instructions are not observable.
            var staff=TeachingStaff41(t);
            var r=staff.Ratings;
            double special=Keeper42(p) ? r.Goalkeeping : (r.PowerPlay+r.PenaltyKill)*.5;
            return .39*staff.Head+.41*special+.20*r.Psychology;
        }

        static readonly Role31 power62=Skills31.Roles.Single(x=>x.Key=="PP");
        static readonly Role31 kill62=Skills31.Roles.Single(x=>x.Key=="PK");
        double Special62(Player p,int t,bool power)
        {
            if(Keeper42(p)) return p.Overall;
            var view=Observation62(p,t);
            if(view==null) return p.Overall;
            var mid=view.Min.Select((n,i)=>(byte)((n+view.Max[i]+1)/2)).ToArray();
            return (power?power62:kill62).Score(mid)/100.0;
        }

        // Exactly one primary slot per healthy player. Grade special units separately.
        Need62 Needs62(Snapshot62 s)
        {
            var n=new Need62();
            int t=s.Team;
            var healthy=s.Roster.Where(p=>p.ReturnDay<=Day).ToArray();
            foreach(string pos in FarmRoles)
            {
                var group=healthy.Where(p=>p.Position==pos).ToArray();
                var slots=pos=="Вратарь" ? new[]{5,6} : pos=="Защитник" ? Blue419 : Attack419;
                int count=slots.Length;
                var scores=new double[count,group.Length+count];
                var maps=group.Select(p=>Map419(p,t)).ToArray();
                for(int j=0;j<group.Length;j++)
                    for(int i=0;i<count;i++)
                    {
                        int slot=slots[i];
                        double ability=group[j].Overall-55-OutOfRole419(maps[j],Math.Min(slot,5));
                        scores[i,j]=ability*(slot==5 ? 1.4 : 1);
                    }
                var assignment=new int[count];
                Assignment419.Best(scores,assignment);
                for(int i=0;i<count;i++)
                {
                    int slot=slots[i], j=assignment[i];
                    if(j>=group.Length) { n.Gap[slot]+=10; continue; }
                    var p=group[j];
                    n.Slot[p]=slot;
                    double penalty=OutOfRole419(maps[j],Math.Min(slot,5));
                    if(penalty<3) n.Filled[slot]++;
                    int target=slot==5 ? 81 : slot==6 ? 73 : s.Target<=6 ? 76 : 72;
                    n.Gap[slot]+=Math.Min(7,penalty)+.48*Math.Max(0,target-p.Overall);
                    if(p.ContractEnd41+p.NextTerm41==s.Year+1)
                        n.Gap[slot]+=Refuses42(p)?4:.55;
                    if(p.AgeIn(s.Year)>=(slot>=5?34:32)) n.Gap[slot]+=.8;
                }
            }
            // A ready junior can cover only one succession need. Use today's age and ability,
            // not future ratings. Check veterans and unsigned roles for each subsequent year.
            foreach(var future in s.Horizon.Skip(1))
            {
                var ready=s.Reserve.Where(q=>q.AgeIn(future.Year)<=25 && q.Overall>=70 &&
                    (q.JuniorRights || q.ContractEnd41+q.NextTerm41>future.Year)).ToList();
                foreach(var entry in n.Slot.OrderByDescending(x=>x.Key.Overall))
                {
                    var p=entry.Key;
                    int slot=entry.Value;
                    bool leaves=p.ContractEnd41+p.NextTerm41<=future.Year;
                    bool declines=p.AgeIn(future.Year)>=(Keeper42(p)?34:32);
                    if(!leaves && !declines) continue;
                    var cover=ready.Where(q=>q.Position==p.Position && q.Overall>=p.Overall-7 &&
                        OutOfRole419(Map419(q,t),Math.Min(slot,5))<3).OrderByDescending(q=>q.Overall).FirstOrDefault();
                    if(cover!=null) { ready.Remove(cover); continue; }
                    n.Future[slot]+=(leaves && (Refuses42(p) || declines) ? 2 : declines ? 1 : .4)/(future.Year-s.Year);
                }
            }
            for(int i=0;i<7;i++) n.Gap[i]+=Math.Min(3,n.Future[i]);
            var skaters=healthy.Where(p=>!Keeper42(p)).ToArray();
            var hands=skaters.Where(p=>p.Position=="Защитник").Select(p=>PublicPositions32.Hand(this,p)).ToArray();
            int left=hands.Count(x=>x=="L"), right=hands.Count(x=>x=="R");
            n.RareHand=left-right>=3 ? "R" : right-left>=3 ? "L" : null;
            Func<bool,double> unit=power=>skaters.Select(p=>Special62(p,t,power))
                .OrderByDescending(x=>x).Take(power?5:4).DefaultIfEmpty(60).Average();
            n.Power=Math.Max(0,(s.Target<=6?82:78)-unit(true));
            n.Kill=Math.Max(0,(s.Target<=6?80:76)-unit(false));
            n.Mismatch=skaters.Count(p=>EstimatedFit(p,t,ClubStyle(t))<=p.Overall-4);
            if(!Nhl82.Is(t))System17(n,ClubStyle(t));
            return n;
        }

        internal double NeedFit62(Snapshot62 s,Player p)
        {
            var n=s.Needs;
            if(Keeper42(p)) return Math.Max(n.Gap[6],n.Gap[5]-(MarketRating36(s.Team,p)<79?5:0));
            string map=Map419(p,s.Team);
            double best=0;
            for(int i=0;i<5;i++)
            {
                if(Need62.Position(i)!=p.Position) continue;
                double confidence=map[i]=='2' || map[i]=='3' ? 1 :
                    map[i]=='1' ? .83 : PublicPositions32.Rated(map) ? .10 : i==1 ? .35 : .5;
                best=Math.Max(best,confidence*Math.Min(12,n.Gap[i]));
            }
            double pp=Math.Min(n.Power,Math.Max(0,Special62(p,s.Team,true)-77));
            double pk=Math.Min(n.Kill,Math.Max(0,Special62(p,s.Team,false)-75));
            return best+.45*Math.Max(pp,pk)+.24*(ClubStyle(s.Team)<2?pp:pk)+(p.Position=="Защитник" &&
                n.RareHand!=null && PublicPositions32.Hand(this,p)==n.RareHand ? 1.25 : 0);
        }

        bool CanSpare62(Snapshot62 s,Player p,Player back=null)
        {
            if(!Available42(p,s.Team) || p.ReturnDay>Day || p.NextTerm41>0 ||
                Inbox.Any(m=>m.Subject=="Предложение обмена" && string.IsNullOrEmpty(m.Resolution) &&
                    (m.OfferedId==p.Id || m.Package42?.Ids.Contains(p.Id)==true))) return false;
            var healthy=s.Roster.Where(x=>x.Position==p.Position && x!=p && x.ReturnDay<=Day).ToList();
            if(back?.Position==p.Position && back.ReturnDay<=Day) healthy.Add(back);
            if(healthy.Count<RoleSlots(p.Position)) return false;
            int slot;
            if(s.Needs.Slot.TryGetValue(p,out slot) && slot<5)
            {
                string map=Map419(p,s.Team);
                if(map[slot]>='1' && map[slot]<='3' && !healthy.Any(x=>{
                    var m=Map419(x,s.Team);
                    return m[slot]>='1' && m[slot]<='3' && x.Overall>=p.Overall-10;
                })) return false;
            }
            return true;
        }

        bool FitsRoster62(int t,Player p,Player leaving=null)
        {
            if(p.ReturnDay>Day || p.Relief || p.Retired || !CanRegister(t,p,leaving)) return false;
            var active=Players.Where(x=>x.Team==t && !x.Retired && !x.Relief && x!=leaving && x!=p);
            // CanRegister handles VHL registration and the KHL keeper restriction.
            int max=Keeper42(p)?3:p.Position=="Защитник"?9:16;
            return active.Count(x=>x.Position==p.Position)<max ||
                (leaving?.Position==p.Position && p.Position!="Вратарь");
        }
    }
}
