using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        internal EpisodeModel32 Episodes32;
        private MatchPlayer[] keepers32;
        private bool Experiment32 { get { return Episodes32!=null && Episodes32.Apply; } }

        internal static double DangerAt32(double forward,double lane)
        {
            return Danger[Zone32(forward,Math.Abs(lane))];
        }

        // Only a full even-strength shift has the editor's five conventional places.
        private int Slot32(MatchPlayer[] line,MatchPlayer p)
        {
            if(Episodes32.State(p.Side)!=0 || line.Length!=5) return -1;
            int n=0, rank=-1;
            foreach(var x in line)
            {
                if(x.Defender!=p.Defender) continue;
                if(x==p) rank=n;
                n++;
            }
            return rank<0 ? -1 : EpisodeModel32.Place(p,rank,n);
        }

        private void PrepareUnits32(MatchPlayer[][] units,MatchPlayer[] keepers,int box)
        {
            keepers32=keepers;
            Episodes32.Begin(units);
            if(Experiment32 && Units418!=null)RolesForShift42(units,keepers,box);
            if(Units418!=null || !Experiment32 || Episodes32.Extra || box<0 || units[0].Length==units[1].Length) return;
            for(int side=0;side<2;side++)
            {
                var old=units[side];
                var next=SpecialPlan32.Best(Episodes32,old,side!=box,Systems[side]==2);
                if(next!=old) Episodes32.PlanChanges++;
                units[side]=next;
            }
        }
    }

    // Keep the coach's eligible unit, PP/PK alternation and forward/defence split. Only change
    // assignments within that unit. The ordering is the slot argument of TacticalTarget.
    internal static class SpecialPlan32
    {
        internal static double Job(EpisodeSkills32 p,int slot,int count,bool power,bool overload,int side)
        {
            if(!power)
            {
                bool chase=count==3 ? slot==0 : overload ? slot==0 : slot<2;
                return chase ? .50*p.Pressure()+.30*p.Outlet()+.20*p.Value("anticipation") :
                    .42*p.Value("shot_block")+.30*p.Value("positioning")+.28*p.Value("strength");
            }
            if(overload)
            {
                // In overload the Y axis can flip with possession. Do not prescribe a permanent wing.
                if(slot==0) return .62*p.Distribution()+.38*p.Protection();
                if(slot==1) return .60*p.Value("net_front")+.40*p.Finish(3,false);
                if(slot==2) return .6*p.Receive()+.4*p.Finish(2,true);
                return .6*p.Distribution()+.4*p.Value("long_shot");
            }
            if(count==4) slot=slot==1?3:slot==3?4:slot;
            if(slot==4) return .55*p.Distribution()+.45*p.Value("long_shot");
            if(slot==3) return .55*p.Value("net_front")+.45*p.Value("puck_battle");
            if(slot==1) return .55*p.Receive()+.45*p.Distribution();
            double y=slot==0?4:24;
            int place=EpisodeSkills32.Lane(side,y)<0?0:2;
            return .40*p.Receive()+.40*p.Finish(2,true)+.20*p.Distribution()
                +p.Familiarity(place)-.55*p.Wall(side,y);
        }

        internal static MatchPlayer[] Best(EpisodeModel32 m,MatchPlayer[] line,bool pp,bool overload)
        {
            int n=line.Length;
            if(pp ? (n!=4 && n!=5) : (n!=3 && n!=4)) return line;
            if(line.Any(p=>!m[p].Available)) return line;
            // Precompute the cost matrix. With 4F+1D at most 24 legal permutations remain.
            double[,] scores=new double[n,n];
            for(int j=0;j<n;j++)
                for(int i=0;i<n;i++)
                    if(line[i].Defender==line[j].Defender)
                        scores[i,j]=Job(m[line[i]],j,n,pp,overload,line[i].Side);
            double best=0;
            for(int i=0;i<n;i++) best+=scores[i,i];
            var order=new int[n];
            MatchPlayer[] result=line;
            void Choose(int j,int used,double score)
            {
                if(j==n)
                {
                    if(score>best+1e-8)
                    {
                        best=score;
                        result=order.Select(i=>line[i]).ToArray();
                    }
                    return;
                }
                for(int i=0;i<n;i++)
                {
                    if((used&(1<<i))!=0 || line[i].Defender!=line[j].Defender) continue;
                    order[j]=i;
                    Choose(j+1,used|(1<<i),score+scores[i,j]);
                }
            }
            Choose(0,0,0);
            return result;
        }
    }
}
