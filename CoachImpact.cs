using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class CoachImpact
    {
        sealed class Sample { public int Frames; public double Xg; public void Add(double x){Frames++;Xg+=x;} }
        static Sample At(Dictionary<int,Sample> samples,int key){
            Sample s;if(!samples.TryGetValue(key,out s))samples.Add(key,s=new Sample());return s;
        }
        // Five-second exposures, including shifts without shots. Only use information available at shift start.
        internal static IEnumerable<string[]> Rows(IEnumerable<PeriodGame> games){
            var league=new Dictionary<int,Sample>();
            var coaches=new Dictionary<string,Dictionary<int,Sample>>();
            foreach(var m in games.Where(g=>g.Stage==1 && !g.Forfeit && g.Period==3 && g.MatchCoaches!=null && g.FrameCount>=720)){
                bool parked=m.FramesParked;try{
                    var shots=m.ShotLog.Where(s=>s.Second>0 && s.Second<=3600).ToLookup(s=>(s.Second-1)/5);
                    int lead=0;
                    for(int i=0;i<720;i++){
                        if(i%240==0){lead+=shots[i].Where(s=>s.Goal).Sum(s=>s.Side==0?1:-1);continue;}
                        int[] count=new int[2];double[] rating=new double[2],quality=new double[2];
                        for(int side=0;side<2;side++)for(int slot=0;slot<5;slot++){
                            int index=m.FrameValue(i-1,12+18*side+slot*3);
                            if(index==255)continue;
                            var p=m.Squad[index];count[side]++;rating[side]+=(p.AttackSkill+p.DefenceSkill)*.5;
                        }
                        if(count.Min()==0)continue;
                        foreach(var shot in shots[i])quality[shot.Side]+=shot.Chance;
                        for(int side=0;side<2;side++){
                            string name=m.MatchCoaches[side];if(string.IsNullOrEmpty(name))continue;
                            int opp=1-side;double diff=rating[side]/count[side]-rating[opp]/count[opp];
                            double x=m.FrameValue(i-1,0)/4.0;if(side==1)x=60-x;
                            int key=side*3+(x<18?0:x>42?2:1);
                            key=key*3+Math.Sign(count[side]-count[opp])+1;
                            key=key*3+Math.Sign(side==0?lead:-lead)+1;
                            key=key*3+(diff< -3?0:diff>3?2:1);
                            double delta=quality[side]-quality[opp];At(league,key).Add(delta);
                            Dictionary<int,Sample> samples;
                            if(!coaches.TryGetValue(name,out samples))coaches.Add(name,samples=new Dictionary<int,Sample>());
                            At(samples,key).Add(delta);
                        }
                        lead+=shots[i].Where(s=>s.Goal).Sum(s=>s.Side==0?1:-1);
                    }
                }finally{if(parked)m.ParkReplay();}
            }
            var results=new List<Tuple<string,double,double>>();
            foreach(var coach in coaches){
                int n=0;double residual=0;
                foreach(var bin in coach.Value){
                    var own=bin.Value;var total=league[bin.Key];int others=total.Frames-own.Frames;
                    if(others==0)continue;
                    n+=own.Frames;residual+=own.Xg-own.Frames*(total.Xg-own.Xg)/others;
                }
                if(n>0)results.Add(Tuple.Create(coach.Key,n/12.0,720*residual/(n+2160)));
            }
            return results.OrderByDescending(r=>r.Item3).Select(r=>new[]{r.Item1,r.Item2.ToString("F0"),r.Item3.ToString("+0.00;-0.00;0.00")});
        }
    }
}
