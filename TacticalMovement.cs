using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        public bool UnitMovement,ReadPressure;
        internal double BlueLine {get{return ReadPressure?22.5:18;}}
        // Coordinates in metres viewed from the team's own goal. Each row is a stable on-ice role.
        static readonly double[,] Power131={{48,4},{50,14},{48,24},{55,14},{40.5,14}};
        static readonly double[,] PowerOverload={{53,4},{55,12},{48,7},{41,6},{42,20}};
        static readonly double[,] KillBox={{15,9},{15,19},{7,10},{7,18}};
        static readonly double[,] KillDiamond={{18,14},{11,7},{11,21},{6,14}};

        // Steer once per second inside a five-second decision. A reversal consumes acceleration.
        static void SkateTo(MatchPlayer p,double tx,double ty){
            double top=p.Goalie?3.5:4.7+.047*p.Skating;
            double acceleration=(p.Goalie?2.3:1.55+.016*p.Skating)*(1+p.AccelerationBonus);
            for(int second=0;second<5;second++){
                double dx=tx-p.X,dy=ty-p.Y,distance=Length(dx,dy);
                double speed=Math.Min(top,Math.Min(distance,Math.Sqrt(2*acceleration*distance)));
                double desiredX=dx*speed/Math.Max(.001,distance),desiredY=dy*speed/Math.Max(.001,distance);
                double dvx=desiredX-p.Vx,dvy=desiredY-p.Vy;
                double change=Math.Min(1,acceleration/Math.Max(.001,Length(dvx,dvy)));
                p.Vx+=change*dvx;p.Vy+=change*dvy;
                p.X=Limit(p.X+p.Vx,1,59);p.Y=Limit(p.Y+p.Vy,1,27);
                if(p.X==1 || p.X==59)p.Vx=0;
                if(p.Y==1 || p.Y==27)p.Vy=0;
            }
        }

        void TacticalTarget(MatchPlayer p,int slot,int count,int box,double px,double py,ref double x,ref double y)
        {
            int side=p.Side,style=Systems[side];
            double depth=Forward(side,px),wing=py<14?-1:1;
            bool possess=Owner==side,loose=Owner<0;
            if(PressureMovement && possess && PressuredRecovery==Carrier && box<0 && depth<BlueLine){
                // First touch under forecheck: turn toward the boards and offer a short outlet.
                if(p.Id==Carrier){x=depth+2+(p.PuckControl-65)*.065;y=py+wing*2;}
                else if(p.Defender){x=depth+1;y=14-wing*7;}
                else{x=Math.Min(x,depth+7+slot*2);y=.6*y+.4*py;}
                return;
            }
            if(ReadPressure && !possess && !loose && box<0 && count==5){
                if(PressuredRecovery==Carrier && depth>60-BlueLine){
                    // F1 angles the first touch toward the boards. F2 covers the short wall outlet.
                    if(slot==0){x=depth-1.6;y=py+wing*1.7;return;}
                    if(slot==1){x=depth-(style==2?4:6);y=py-wing*2.7;return;}
                }
                if(depth>=BlueLine && depth<=BlueLine+13 && p.Defender){
                    bool near=(py<14)==(slot%2==1);
                    if(near){
                        x=depth-9;y=.46*py+.54*14;
                        return;
                    }
                }
            }
            if(box>=0){
                bool power=box!=side;
                if(power && depth>=39 && (possess||loose)){
                    bool overload=style==2;
                    var shape=overload?PowerOverload:Power131;
                    if(count==4 && !overload){if(slot==1)slot=3;else if(slot==3)slot=4;}
                    x=shape[slot,0]+.13*(depth-48);
                    y=shape[slot,1];
                    if(overload && wing>0)y=28-y;
                    y+=.13*(py-14);
                    if(p.Id==Carrier){x+=.8;y+=.1*(py-y);}
                    return;
                }
                if(!power && depth<=23 && !possess){
                    var shape=style==2?KillDiamond:KillBox;
                    if(count==3){x=slot==0?16:7;y=slot==0?14:slot==1?9:19;}
                    else{x=shape[slot,0];y=shape[slot,1];}
                    // Only the nearest high defender pressures; partners keep the slot protected.
                    x+=.19*(depth-12);double slide=ReadPressure?(slot<2?.20:.13):PressureMovement?.40:.27;
                    y+=slide*(py-14);
                    if(slot<2 && Math.Abs(y-py)<5){x+=.27*(depth-x);y+=.27*(py-y);}
                    return;
                }
                if(!power && possess && depth<31){
                    x=p.Id==Carrier?depth+7:Math.Min(40,depth+(p.Defender?-3:13));
                    y=p.Id==Carrier?14+wing*10:slot%2==0?6:22;
                    return;
                }
            }
            if(box<0 && count<=4 && possess){
                if(p.Id!=Carrier){
                    y=slot%2==0?6:22;
                    x=p.Defender?Math.Min(42,depth-5):Math.Min(54,depth+(slot==0?13:7));
                    if(count==3 && p.Defender)y=14;
                }
                return;
            }
            if(possess && depth<38 && p.Id!=Carrier){
                if(style==0){x=depth+(p.Defender?-3:6+slot*2);y=.58*y+.42*py;}
                if(style==1){x=depth+(p.Defender?0:slot==1?20:14);y=p.Defender?y:slot==1?14:slot==0?4:24;}
            }
            if(!possess && !loose){
                if(style==2 && depth>34){
                    if(slot==0){x=depth;y=py;}
                    else if(slot==1){x=depth-4;y=py-wing*5;}
                    else if(slot==2){x=depth-9;y=14;}
                }
                if(style==3 && depth>=27){
                    x=slot==0?Math.Min(depth-2,39):p.Defender?23:30;
                    y=slot==0?py:p.Defender?slot%2==0?18:10:slot==1?6:22;
                }
            }
        }
        internal string DeploymentCaption(int frame){
            int home=0,away=0;
            for(int i=0;i<5;i++){
                if(FrameValue(frame,12+i*3)!=EmptySlot)home++;
                if(FrameValue(frame,30+i*3)!=EmptySlot)away++;
            }
            int h=FrameValue(frame,27),a=FrameValue(frame,45);
            bool extraHome=h!=EmptySlot&&!Squad[h].Goalie,extraAway=a!=EmptySlot&&!Squad[a].Goalie;
            if(extraHome||extraAway)return (home+(extraHome?1:0))+" на "+(away+(extraAway?1:0))+" · пустые ворота · "+Club(extraHome?0:1);
            if(home==away)return home+" на "+away+" · "+Hockey.Styles[Systems[0]]+" / "+Hockey.Styles[Systems[1]];
            int power=home>away?0:1,kill=1-power;
            double depth=Forward(power,FrameValue(frame,0)/4.0);
            string phase=depth>=39?(Systems[power]==2?"перегруз фланга":"1–3–1"):"переход";
            if(Math.Max(home,away)==4 && depth>=39)phase="два фланга и трафик";
            return home+" на "+away+" · план ББ "+Hockey.Clubs[TeamAt(power)]+" · "+phase+" / "+
                (Math.Min(home,away)==3?"треугольник":Systems[kill]==2?"ромб":"квадрат");
        }
        bool ClearZone(Random rng,MatchPlayer p,int box){
            if(!UnitMovement || p.Side!=box || Forward(p.Side,p.X)>25)return false;
            if(rng.NextDouble()>=Limit(.33+(p.LaneReading-75)*.003,.17,.50))return false;
            double target=Forward(p.Side,43+12*rng.NextDouble());
            Drop(target,PuckY<14?2+rng.NextDouble()*4:22+rng.NextDouble()*4);
            return true;
        }
    }
}
