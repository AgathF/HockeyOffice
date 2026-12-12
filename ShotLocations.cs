using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public sealed class LocatedShot
    {
        public int Second,Side,Zone;
        public double X,Y;
        public string Shooter,Keeper;
        public bool Empty;
        public bool AfterPass,Frozen,Rebound,CrossIce;
        public double Chance;
        public bool Goal;
    }
    public partial class PeriodGame
    {
        public bool TrackLocations;
        public bool UseShotMatchups;
        public double[] FinishingReference={78,78};
        public List<LocatedShot> ShotLog=new List<LocatedShot>();
        static readonly string[] Zones={"синяя линия","фланг","слот","пятак"};
        static readonly double[] Danger={.48,.72,1.30,1.72};
        internal bool ResolveShot(Random rng,int time,int side,MatchPlayer shooter,MatchPlayer keeper,double baseChance,out string location,MatchPlayer[] opponents=null)
        {
            location="";
            if(!TrackLocations)return rng.NextDouble()<baseChance;
            // Distribution of shots on target. The neutral mean preserves the calibrated team forecast.
            int point=shooter.Defender?53:8,wing=shooter.Defender?27:34,slot=shooter.Defender?15:38;
            double neutral=(point*Danger[0]+wing*Danger[1]+slot*Danger[2]+(100-point-wing-slot)*Danger[3])/100;
            bool afterPass=UseShotMatchups && LastPass!=null && LastPass!=shooter.Id;
            if(UseShotMatchups && !Spatial){
                // Shift probability from perimeter shots to the slot/crease when the carrier gets inside.
                double pressure=opponents==null||opponents.Length==0?78:opponents.Average(p=>p.DefenceSkill);
                double entry=.45*shooter.Skating+.35*shooter.PuckControl+.20*shooter.Strength;
                int inside=(int)Math.Round(Math.Max(-8,Math.Min(8,(entry-pressure)*.4+(afterPass?3:-2))));
                int fromPoint=shooter.Defender?inside/2:0;
                point-=fromPoint;wing-=inside-fromPoint;slot+=inside-inside/3;
            }
            if(DetailedActions)afterPass=passResult==1;
            int roll=Spatial?0:rng.Next(100);
            int zone=Spatial?ShotArea(side):roll<point?0:roll<point+wing?1:roll<point+wing+slot?2:3;
            if(EmptyNet[1-side]){
                double target=Limit(.81-.013*Length(Forward(side,57)-PuckX,14-PuckY)+.003*(shooter.Release-78),.22,.92);
                location=" · "+Zones[zone];
                // A miss goes wide, never a save or a shot on target against a goalie.
                if(rng.NextDouble()>=target)return false;
                ShotLog.Add(new LocatedShot{Second=time,Side=side,Zone=zone,X=PuckX,Y=PuckY,Shooter=shooter.Id,Empty=true,Chance=target,Goal=true,AfterPass=afterPass});
                return true;
            }
            double skill=zone==0?.8*shooter.Release+.2*shooter.PuckControl:
                zone==1?.7*shooter.Release+.3*shooter.Skating:
                zone==2?.65*shooter.Release+.35*shooter.PuckControl:.4*shooter.Release+.35*shooter.Strength+.25*shooter.PuckControl;
            double adjustment=(skill-78)/100;
            if(UseShotMatchups){
                // The team forecast already includes the starter. Only add the matchup-specific difference.
                double keeperMean=(keeper.Release+keeper.PuckControl+keeper.Strength+keeper.Positioning)/4;
                double localKeeping=zone==0?keeper.Positioning:zone==1?keeper.Release:
                    zone==2?(keeper.Release+keeper.Positioning)/2:(keeper.PuckControl+keeper.Strength)/2;
                adjustment=(skill-FinishingReference[side]-(localKeeping-keeperMean))/65+(afterPass && zone>=2?.045:0);
            }
            if(Spatial){
                double distance=Length(Forward(side,57)-PuckX,14-PuckY);
                double angle=Math.Atan2(Math.Abs(PuckY-14),Math.Max(.5,57-Forward(side,PuckX)));
                double optimalY=14+.16*(PuckY-14);
                double offset=Length(keeper.X-Forward(side,56),keeper.Y-optimalY);
                adjustment+=.02+Limit((12-distance)*.015-.18*angle+.035*offset,-.55,.30);
            }
            bool rebound=DetailedActions && ReboundSide==side && time<=ReboundUntil && !afterPass;
            double lateral=DetailedActions && afterPass && zone>=2?LateralBonus(fromY,PuckY,keeper):0;
            if(DetailedActions)adjustment+=lateral+(rebound?Limit(.30-.006*(keeper.Release-78),.12,.50):0)-.035;
            double chance=Math.Max(.002,Math.Min(.85,baseChance*Danger[zone]/neutral*Math.Exp(adjustment)));
            bool goal=rng.NextDouble()<chance;
            ShotLog.Add(new LocatedShot{Second=time,Side=side,Zone=zone,X=Spatial?PuckX:0,Y=Spatial?PuckY:0,Shooter=shooter.Id,Keeper=keeper.Id,Chance=chance,Goal=goal,AfterPass=afterPass,Frozen=false,Rebound=rebound,CrossIce=lateral>0});
            location=" · "+Zones[zone]+" ("+chance.ToString("P0")+")";
            return goal;
        }
        internal IEnumerable<string> ShotDetails(){
            if(!TrackLocations){yield return "В этом протоколе зоны бросков не записывались.";yield break;}
            foreach(var line in LocationReport())yield return line;
            var names=Squad.ToDictionary(p=>p.Id,p=>p.Name);
            foreach(var shot in ShotLog)
                yield return MatchPlayer.Clock(shot.Second)+"  "+names[shot.Shooter]+" → "+(shot.Empty?"пустые ворота":names[shot.Keeper])+" · "+Zones[shot.Zone]+(Spatial?" ("+shot.X.ToString("F1")+"; "+shot.Y.ToString("F1")+" м)":"")+
                    (shot.CrossIce?" · после поперечной передачи":shot.AfterPass?" · после передачи":shot.Rebound?" · добивание":"")+" · "+shot.Chance.ToString("P1")+" · "+(shot.Goal?"гол":shot.Frozen?"сейв, шайба зафиксирована":"сейв");
        }
        internal IEnumerable<string> LocationReport()
        {
            if(!TrackLocations)yield break;
            yield return "Броски в створ по зонам · голы / броски · сумма вероятностей (xG)";
            for(int s=0;s<2;s++){
                yield return Hockey.Clubs[TeamAt(s)];
                for(int z=0;z<Zones.Length;z++){
                    var shots=ShotLog.Where(x=>x.Side==s && x.Zone==z).ToArray();
                    yield return Zones[z]+"   "+shots.Count(x=>x.Goal)+" / "+shots.Length+"   xG "+shots.Sum(x=>x.Chance).ToString("F2");
                }
            }
        }
    }
}
