using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class MatchPlayer
    {
        public int PassesTried,PassesMade,BankTried,BankMade,Takeaways,Recoveries,DrawsTried,DrawsWon;
    }
    public partial class PeriodGame
    {
        public bool DetailedActions,DrawPending;
        public int ReboundSide=-1,ReboundUntil;
        int bankWall;
        // Ratio of forecast goals to on-target xG in an independent balanced style experiment.
        // Adjust shot volume once: the pregame forecast already prices tactical tempo.
        static readonly double[,] StyleVolume={
            {1.109,1.144,.928,1.250},{.903,.933,.812,1.028},
            {1.179,1.194,.965,1.341},{1.002,1.045,.807,1.092}};
        public double[] TravelLoad;
        public bool RouteModel;
        double VolumeFactor(int side){
            // New games already include physical fatigue and clock shift in frozen skills and projected goals.
            double travel=RouteModel||TravelLoad==null?0:TravelLoad[side]-TravelLoad[1-side];
            // New unit shapes spend longer regrouping after clears. Compensate in shot volume.
            return (UnitMovement?1.055:1)*StyleVolume[Systems[side],Systems[1-side]]*Math.Exp(.004*Limit(travel,-20,20));
        }
        internal static double BankPoint(double x,double y,double targetX,double targetY,int wall){
            double a=Math.Abs(y-wall),b=Math.Abs(targetY-wall);
            return x+(targetX-x)*a/Math.Max(.001,a+b);
        }
        // Compare both legs against the same defender, allowing time for the first leg.
        static double SegmentRisk(double x,double y,double endX,double endY,double elapsed,double speed,MatchPlayer d){
            double dx=endX-x,dy=endY-y,length=Length(dx,dy);
            double f=Limit(((d.X-x)*dx+(d.Y-y)*dy)/Math.Max(.01,length*length),.04,.99);
            double t=elapsed+f*length/speed;
            double gap=Length(d.X+.35*d.Vx*t-x-f*dx,d.Y+.35*d.Vy*t-y-f*dy);
            return Limit((1+.018*(d.LaneReading-75))/(1+Math.Exp(Limit((gap-.9-d.ReachBonus-t*(1.1+.024*d.Skating))/1.3,-20,20))),0,1.35);
        }
        static void ConsiderBank(MatchPlayer p,MatchPlayer target,double x,double y,MatchPlayer[] opponents,int strength,
            ref double chance,ref double risk,ref MatchPlayer cut,out int wallCode){
            wallCode=0;
            int wall=(p.Y+y)<28?0:28;
            double bounce=BankPoint(p.X,p.Y,x,y,wall);
            double leg1=Length(p.X-bounce,p.Y-wall),leg2=Length(x-bounce,y-wall);
            if(risk<.27 || leg1+leg2>38 || Math.Min(leg1,leg2)<1.5)return;
            double speed=13+.07*p.PassSkill,bankRisk=-1;MatchPlayer interceptor=null;
            foreach(var d in opponents){
                double r=Math.Max(SegmentRisk(p.X,p.Y,bounce,wall,0,speed,d),
                    SegmentRisk(bounce,wall,x,y,leg1/speed,.78*speed,d));
                if(r>bankRisk){bankRisk=r;interceptor=d;}
            }
            double alternative=DeliveryChance(p,target,leg1+leg2,bankRisk,strength)-.055+.001*(p.PassSkill-78);
            if(alternative<=chance+.015)return;
            chance=alternative;risk=bankRisk;cut=interceptor;wallCode=wall==0?1:2;
        }
        void FaceoffAt(double x,double y){
            Drop(x,y);DrawPending=true;ReboundSide=-1;
        }
        void ResolveDraw(Random rng,MatchPlayer[][] units){
            var centers=units.Select(group=>group.OrderBy(p=>p.Defender?1:0).ThenBy(p=>Length(p.X-PuckX,p.Y-PuckY)).First()).ToArray();
            Func<MatchPlayer,double> skill=p=>(.45*p.PuckControl+.30*p.Strength+.25*p.PassSkill)*(p.FaceoffRating>0?.45:1)+.55*p.FaceoffRating;
            double chance=1/(1+Math.Exp((skill(centers[1])-skill(centers[0]))/23));
            var winner=centers[rng.NextDouble()<chance?0:1];
            centers[0].DrawsTried++;centers[1].DrawsTried++;winner.DrawsWon++;
            winner.X=PuckX;winner.Y=PuckY;winner.Vx=winner.Vy=0;Hold(winner);DrawPending=false;
        }
        internal string[] ActionSummary(){
            if(!DetailedActions)return new[]{"Индивидуальные действия в этом матче не записывались."};
            var lines=new System.Collections.Generic.List<string>();
            for(int side=0;side<2;side++){
                lines.Add(Hockey.Clubs[TeamAt(side)]);
                foreach(var p in Squad.Where(p=>p.Side==side && p.Played).OrderByDescending(p=>p.IceSeconds)){
                    if(p.Goalie){lines.Add(p.Name+" · сейвы "+p.Saves+" · фиксации "+ShotLog.Count(s=>s.Frozen && s.Keeper==p.Id));continue;}
                    lines.Add(p.Name+" · пасы "+p.PassesMade+"/"+p.PassesTried+
                        (p.BankTried>0?" · через борт "+p.BankMade+"/"+p.BankTried:"")+
                        " · перехваты "+p.Takeaways+" · подборы "+p.Recoveries+" · силовые "+p.BodyChecks+" · штраф "+p.Minutes+" мин"+
                        (p.DrawsTried>0?" · вбрасывания "+p.DrawsWon+"/"+p.DrawsTried:""));
                }
                lines.Add("");
            }
            return lines.ToArray();
        }
        internal static double FreezeChance(MatchPlayer goalie,double distance){
            return Limit(.39+.009*(goalie.PuckControl-78)+.003*(goalie.Positioning-78)+.007*(distance-11),.12,.78);
        }
        internal static double LateralBonus(double startY,double finishY,MatchPlayer goalie){
            // A lateral pass across the goal mouth requires more goalie movement.
            if((startY-14)*(finishY-14)>=0)return 0;
            return Limit((Math.Abs(startY-finishY)-3)/16,0,1)*Limit(.35-.008*(goalie.Skating-78),.12,.50);
        }
        void ResolveSave(Random rng,int side,MatchPlayer goalie,int time){
            var shot=ShotLog[ShotLog.Count-1];
            double d=Length(57-Forward(side,shot.X),14-shot.Y);
            if(rng.NextDouble()<FreezeChance(goalie,d)){
                shot.Frozen=true;FaceoffAt(Forward(side,50),shot.Y<14?7:21);return;
            }
            // Good rebound control directs a larger share of loose pucks out toward the boards.
            bool wide=rng.NextDouble()<Limit(.48+.012*(goalie.PuckControl-78),.18,.85);
            Drop(Forward(side,wide?47+6*rng.NextDouble():52+4*rng.NextDouble()),
                wide?(rng.Next(2)==0?3:25):11+6*rng.NextDouble());
            ReboundSide=side;ReboundUntil=time+10;
        }
    }
}
