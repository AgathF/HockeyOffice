using System;
using System.Linq;

namespace HockeyOffice
{
    // Metres on a tactical 60 x 28 rink. Home always attacks right in the normalized view.
    public partial class MatchPlayer
    {
        public double X,Y,Vx,Vy;
        internal double StartX,StartY;
        public int LastSpatialStep=-1;
    }
    public partial class PeriodGame
    {
        public bool Spatial,PressureMovement;
        public string PressuredRecovery;
        public double PuckX=30,PuckY=14;
        MatchPlayer passFrom,passTo,passCut;
        double fromX,fromY,aimX,aimY,passChance;
        byte passResult;
        static double Limit(double n,double lo,double hi){return Math.Max(lo,Math.Min(hi,n));}
        static double Length(double x,double y){return Math.Sqrt(x*x+y*y);}
        static double Forward(int side,double x){return side==0?x:60-x;}
        void Hold(MatchPlayer p){Owner=p.Side;Carrier=p.Id;PuckX=p.X;PuckY=p.Y;}
        void Drop(double x,double y){Possession(-1);PuckX=Limit(x,1,59);PuckY=Limit(y,1,27);}
        void MoveSkater(MatchPlayer p,double tx,double ty,int time){
            tx=Limit(tx,1,59);ty=Limit(ty,1,27);
            if(p.LastSpatialStep<0 || p.LastSpatialStep!=time-5){
                p.Vx=p.Vy=0;
                p.X=p.Goalie?Forward(p.Side,3):30;p.Y=p.Goalie?14:(time%1200==0?ty:26);
            }
            double dx=tx-p.X,dy=ty-p.Y;
            double distance=Length(dx,dy),reach=5*(1.9+.034*p.Skating);
            p.StartX=p.X;p.StartY=p.Y;
            if(UnitMovement){
                SkateTo(p,tx,ty);p.LastSpatialStep=time;return;
            }
            double fraction=distance==0?0:Math.Min(1,reach/distance);
            p.Vx=dx*fraction/5;p.Vy=dy*fraction/5;
            p.X+=5*p.Vx;p.Y+=5*p.Vy;p.LastSpatialStep=time;
        }
        void Arrange(MatchPlayer[][] units,MatchPlayer[] keepers,int time,Random rng,int box){
            passFrom=passTo=passCut=null;passResult=0;bankWall=0;
            if(time%1200==0 && (time<=3600 || Stage>=2)){if(DetailedActions)FaceoffAt(30,14);else Drop(30,14);}
            double px=PuckX,py=PuckY;
            for(int side=0;side<2;side++){
                int f=0,d=0,slot=0;
                foreach(var p in units[side]){
                    int lane=p.Defender?d++:f++;
                    double forward=Forward(side,px),tx,ty;
                    if(Owner==side){
                        // Carrier drives forward, the weak-side forward cuts inside, defenders trail.
                        double variation=(rng.NextDouble()-.5)*8;
                        bool strongWing=(py<14 && lane%3==0)||(py>=14 && lane%3==2);
                        double depth=lane%3==1?55:strongWing?50:53;
                        double stretch=Systems[side]==1?4:Systems[side]==0?-2:0;
                        tx=p.Defender?Limit(forward+2+variation,10,41+(lane%2)*2):
                            Limit(forward+10+stretch+variation+(lane==1?4:0),16,depth+variation*.45);
                        ty=p.Defender?(lane%2==0?7:21):lane%3==1?14:lane%3==0?(strongWing?4:9):(strongWing?24:19);
                        if(p.Id==Carrier){tx=p.Defender?Limit(forward+7,10,44):Limit(forward+12,12,57);ty=.68*p.Y+.32*14;}
                        ty+=.20*(py-14)+variation*.6;
                    }else{
                        double lowMark=p.Defender?5+4*(lane%2):12+3*(lane%3);
                        double press=Systems[side]==2?4:Systems[side]==3?-2:0;
                        tx=Limit(forward-(p.Defender?7:2)+press+(lane-1)*2,lowMark,54);
                        ty=p.Defender?(lane%2==0?10:18):(5+9*(lane%3));
                        ty=.55*ty+.45*py;
                        if(Owner<0 && lane==0){tx=forward;ty=py;}
                    }
                    if(slot==5 && EmptyNet[side]){tx=Owner==side?Limit(forward+6,32,53):Limit(forward-4,9,47);ty=py<14?18:10;}
                    else if(UnitMovement)TacticalTarget(p,slot,units[side].Length,box,px,py,ref tx,ref ty);
                    slot++;
                    MoveSkater(p,Forward(side,tx),ty,time);
                }
                if(!EmptyNet[side])MoveSkater(keepers[side],Forward(side,3+.035*Limit(30-Forward(side,px),0,30)),14+.16*(py-14),time);
            }
        }
        // A defender competes with the puck at the closest point on its flight segment.
        internal static double LaneRisk(MatchPlayer from,double x,double y,MatchPlayer defender){
            double dx=x-from.X,dy=y-from.Y,span=dx*dx+dy*dy;
            double projection=Limit(((defender.X-from.X)*dx+(defender.Y-from.Y)*dy)/Math.Max(.01,span),.04,.99);
            double arrival=projection*Math.Sqrt(span)/(13+.07*from.PassSkill);
            double gap=Length(defender.X+defender.Vx*arrival*.35-from.X-projection*dx,
                              defender.Y+defender.Vy*arrival*.35-from.Y-projection*dy);
            double reach=.9+defender.ReachBonus+arrival*(1.1+.024*defender.Skating);
            return Limit((1+.018*(defender.LaneReading-75)) / (1+Math.Exp(Limit((gap-reach)/1.3,-20,20))),0,1.35);
        }
        internal static double DeliveryChance(MatchPlayer from,MatchPlayer to,double distance,double risk,int strength){
            return Limit(.94+.0038*(from.PassSkill-78)+.0023*(to.PuckControl-78)-.006*distance-.29*risk+.025*strength,.12,.98);
        }
        int SpatialPossession(Random rng,MatchPlayer[][] units,int box){
            var group=Owner<0?null:units[Owner];
            var player=group==null?null:group.FirstOrDefault(p=>p.Id==Carrier);
            if(player==null){
                // Changing lines releases the puck at its last actual position.
                if(Owner>=0)Possession(-1);
                LooseSeconds+=5;
                if(DetailedActions && DrawPending){ResolveDraw(rng,units);return -1;}
                if(DetailedActions){
                    MatchPlayer winner=null;double sum=0;
                    foreach(var line in units)foreach(var p in line){
                        double distance=UnitMovement?Length(p.StartX-PuckX,p.StartY-PuckY):Length(p.X-5*p.Vx-PuckX,p.Y-5*p.Vy-PuckY);
                        double travel=distance/(2+.035*p.Skating);
                        if(travel>5)continue;
                        double weight=Math.Exp(-.77*travel+.017*(p.PuckControl-78)+.012*(p.Strength-78));
                        sum+=weight;if(rng.NextDouble()*sum<weight)winner=p;
                    }
                    if(winner!=null){
                        PressuredRecovery=PressureMovement && box<0 && Forward(winner.Side,PuckX)<BlueLine &&
                            units[1-winner.Side].Any(d=>Length(d.X-PuckX,d.Y-PuckY)<=4)?winner.Id:null;
                        winner.Recoveries++;winner.X=PuckX;winner.Y=PuckY;winner.Vx=winner.Vy=0;Hold(winner);if(winner.Side!=ReboundSide)ReboundSide=-1;}
                    return -1;
                }
                MatchPlayer best=null;double first=double.MaxValue;
                foreach(var side in units)foreach(var p in side){
                    double arrival=Length(p.X-PuckX,p.Y-PuckY)/(2+.035*p.Skating)
                        -.009*(p.PuckControl+p.Strength-150)+rng.NextDouble()*1.35;
                    if(arrival<first){best=p;first=arrival;}
                }
                Hold(best);return -1;
            }
            bool rushed=ReadPressure && PressuredRecovery==player.Id && box<0;
            int own=Owner;ControlSeconds[own]+=5;Hold(player);PressuredRecovery=null;
            var opponents=units[1-own];
            if(ClearZone(rng,player,box))return -1;
            if(group.Length>1 && rng.NextDouble()<(Systems[own]==0?.78:.66)){
                // Weighted sampling of named receivers. A better lane or a dangerous destination
                // gets a higher weight; a risky option can still be selected.
                double total=0,chosenRisk=0;
                foreach(var to in group.Where(p=>p!=player)){
                    double flight=Length(to.X-player.X,to.Y-player.Y)/(13+.07*player.PassSkill);
                    double x=Limit(to.X+flight*to.Vx*.5,1,59),y=Limit(to.Y+flight*to.Vy*.5,1,27);
                    MatchPlayer cut=null;double risk=-1;
                    foreach(var def in opponents){double r=LaneRisk(player,x,y,def);if(r>risk){risk=r;cut=def;}}
                    double chance=DeliveryChance(player,to,Length(x-player.X,y-player.Y),risk,box<0?0:box==own?-1:1);
                    int wall=0;
                    if(DetailedActions)ConsiderBank(player,to,x,y,opponents,box<0?0:box==own?-1:1,ref chance,ref risk,ref cut,out wall);
                    if(rushed){
                          double margin=player.PassSkill*.55+player.PuckControl*.45-cut.LaneReading;
                          double pressure=Limit(.12-.0025*margin+.055*risk,.025,.23);
                          chance-=pressure*(wall==0?1:.7);
                      }
                      chance=Limit(chance+player.PassAdjustment(to),.08,.98);
                    double weight=Math.Pow(chance,4)*(to.Defender?.78:1.2)*(.6+Forward(own,x)/55)*Math.Max(.45,to.Release/78);
                    total+=weight;if(rng.NextDouble()*total>=weight)continue;
                    bankWall=wall;passTo=to;passCut=cut;passChance=chance;chosenRisk=risk;aimX=x;aimY=y;
                }
                if(DetailedActions){player.PassesTried++;if(bankWall!=0)player.BankTried++;}
                passFrom=player;fromX=player.X;fromY=player.Y;PassAttempts[own]++;
                if(rng.NextDouble()<passChance){
                    if(DetailedActions){player.PassesMade++;if(bankWall!=0)player.BankMade++;}
                    passResult=1;passCut=null;CompletedPasses[own]++;SecondPass=LastPass;LastPass=player.Id;
                    passTo.X=aimX;passTo.Y=aimY;Hold(passTo);return own;
                }
                if(rng.NextDouble()<Limit(.94*chosenRisk,0,.95)){
                    if(DetailedActions)passCut.Takeaways++;
                    passResult=2;Possession(1-own);Hold(passCut);
                }else{passResult=3;passCut=null;Drop(aimX+(rng.NextDouble()-.5)*5,aimY+(rng.NextDouble()-.5)*5);}
                return -1;
            }
            var marker=opponents.OrderBy(p=>Length(p.X-player.X,p.Y-player.Y)).First();
            double gap=Length(marker.X-player.X,marker.Y-player.Y);
            double tackle=Limit((.43-.042*gap)*Math.Exp((marker.DefenceSkill-.6*player.PuckControl-.4*player.Strength)/40),.015,.7);
            if(gap<2.8 && rng.NextDouble()<marker.Contact/81.0){
                marker.BodyChecks++;tackle=Limit(tackle+.035+(marker.Strength-player.Strength)*.002,.015,.76);
            }
            if(rng.NextDouble()<tackle){Possession(1-own);Hold(marker);return -1;}
            return own;
        }
        double ShotOpportunity(int side){
            double x=Forward(side,PuckX);
            if(EmptyNet[1-side] && x<33)return x<12?.25:x<23?.80:1.28;
            return x<33?0:x<38?.58:x<44?1.40:1.92;
        }
        int ShotArea(int side){
            double x=Forward(side,PuckX),off=Math.Abs(PuckY-14);
            if(x<44)return 0;
            if(off>6.3)return 1;
            return x>=53 && off<=4.2?3:2;
        }
        void AfterSpatialShot(Random rng,int side,bool goal,MatchPlayer keeper,int time){
            if(goal){if(DetailedActions)FaceoffAt(30,14);else Drop(30,14);return;}
            if(DetailedActions){ResolveSave(rng,side,keeper,time);return;}
            Drop(Forward(side,55-rng.NextDouble()*9),Limit(PuckY+(rng.NextDouble()-.5)*15,1,27));
        }
    }
}
