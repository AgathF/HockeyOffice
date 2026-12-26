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
        // Public and club observations share a single dated projection.
        internal ScoutSlice31 Observation62(Player p,int t) =>
            p?.Profile31==null ? null : IntelSlice9(t,p);

        double TrainingEstimate62(int t,Player p)
        {
            if(p.Team==t) return CoachDevelopment(t,p);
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
            if(Keeper42(p)) return Estimate9(t,p);
            if(p.Profile31==null) return Estimate9(t,p);
            var mid=IntelMarks9(t,p);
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
                        double ability=Estimate9(t,group[j])-55-OutOfRole419(maps[j],Math.Min(slot,5));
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
                    n.Gap[slot]+=Math.Min(7,penalty)+.48*Math.Max(0,target-Estimate9(t,p));
                    if(p.ContractEnd41+p.NextTerm41==s.Year+1)
                        n.Gap[slot]+=Refuses42(p)?4:.55;
                    if(p.AgeIn(s.Year)>=(slot>=5?34:32)) n.Gap[slot]+=.8;
                }
            }
            // A ready junior can cover only one succession need. Use today's age and ability,
            // not future ratings. Check veterans and unsigned roles for each subsequent year.
            foreach(var future in s.Horizon.Skip(1))
            {
                var ready=s.Reserve.Where(q=>q.AgeIn(future.Year)<=25 && Estimate9(t,q)>=70 &&
                    (q.JuniorRights || q.ContractEnd41+q.NextTerm41>future.Year)).ToList();
                foreach(var entry in n.Slot.OrderByDescending(x=>Estimate9(t,x.Key)))
                {
                    var p=entry.Key;
                    int slot=entry.Value;
                    bool leaves=p.ContractEnd41+p.NextTerm41<=future.Year;
                    bool declines=p.AgeIn(future.Year)>=(Keeper42(p)?34:32);
                    if(!leaves && !declines) continue;
                    var cover=ready.Where(q=>q.Position==p.Position && Estimate9(t,q)>=Estimate9(t,p)-7 &&
                        OutOfRole419(Map419(q,t),Math.Min(slot,5))<3).OrderByDescending(q=>Estimate9(t,q)).FirstOrDefault();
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
            n.Mismatch=skaters.Count(p=>EstimatedFit(p,t,ClubStyle(t))<=Estimate9(t,p)-4);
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
                    return m[slot]>='1' && m[slot]<='3' && Estimate9(s.Team,x)>=Estimate9(s.Team,p)-10;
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
