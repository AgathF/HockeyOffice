using System;
using System.Collections.Generic;
using System.ComponentModel;
using static HockeyOffice.GoalieClip322;
using static HockeyOffice.EpisodeSkills32;

namespace HockeyOffice
{
    public partial class MatchPlayer
    {
        [DefaultValue(0)] public int ShotBlocks322;
    }

    public partial class PeriodGame
    {
        // Lines chosen for skaters also have to clear the cage. Otherwise a
        // low cross could cut through the back of the net before the poke check.
        private bool OpenLine322(Spot322 a,Spot322 b,int wall)
        {
            if(!Active322 || (a.X>3.1 && a.X<56.9 && b.X>3.1 && b.X<56.9)) return true;
            for(int s=0;s<2;s++)
            {
                var ice=IceFor322(s);
                if(wall==0)
                {
                    if(ice.Hits(a,b,.055)) return false;
                }
                else
                {
                    int y=wall==1?0:28;
                    var hinge=new Spot322(BankPoint(a.X,a.Y,b.X,b.Y,y),y);
                    if(ice.Hits(a,hinge,.055) || ice.Hits(hinge,b,.055)) return false;
                }
            }
            return true;
        }

        private Spot322 Stance322(Ice322 ice,MatchPlayer k,Spot322 puck,MatchPlayer[][] units,out Move322 move)
        {
            double d=ice.D(puck), lane=ice.L(puck);
            var g=Episodes32[k];
            bool far=false,covered=false;
            if(d<17)
            {
                foreach(var p in units[1-k.Side])
                {
                    var q=new Spot322(p);
                    if(ice.L(q)*lane>=0 || ice.D(q)>8 || ice.D(q)<0 || Math.Abs(ice.L(q))>7) continue;
                    bool marked=false;
                    foreach(var def in units[k.Side])
                        if(ice.Distance(q,new Spot322(def))<2.1) { marked=true; break; }
                    if(!marked) { far=true; break; }
                }
                foreach(var p in units[k.Side])
                {
                    var def=new Spot322(p);
                    if(ice.D(def)>.5 && ice.D(def)<d && ice.Distance(def,puck)<2.6) { covered=true; break; }
                }
            }
            double style=k.IceRole42?.Key=="challenge"?.43:k.IceRole42?.Key=="deep"?-.31:0;
            double close=Clamp((ice.D(disk322)-d)/8,0,1);
            double precision=Clamp(1-.004*(94-g.Value("g_positioning")),.72,1.02);
            double depth=Clamp(1.42+style+.41*close-(far?.55:0)-(covered?.26:0)-
                .53*ice.Angle(puck),.38,2.18);
            if(d>22) depth=.64;
            bool post=d<=1.4 && Math.Abs(lane)>1.05;
            double x=post?.38:Math.Min(depth,Math.Max(.41,d*.55));
            double y=post?.80*Math.Sign(lane):Clamp(lane*x/Math.Max(d,.6),-1.11,1.11)*precision;
            if(d>22) y=Clamp(y,-.38,.38);
            move=post?Move322.Post:d<2.55?Move322.Low:
                x-ice.D(new Spot322(k))>.34?Move322.Challenge:
                x-ice.D(new Spot322(k))<-.34?Move322.Retreat:
                Math.Abs(y-ice.L(new Spot322(k)))>.43?Move322.Slide:Move322.Hold;
            return ice.At(x,y);
        }

        // A reachable low cross can be cut BEFORE the ordinary pass roll.
        // On failure we still have to change edges to defend the receiver.
        private bool TryStick322(Random rng,MatchPlayer[][] units)
        {
            if(!Active322 || bankWall!=0 || !Episodes32.Delivery418 || passFrom==null ||
                EmptyNet[1-passFrom.Side] || Returning322!=null || rules?.Pending!=null) return false;
            var k=keepers32[1-passFrom.Side];
            var ice=IceFor322(k.Side);
            var a=new Spot322(fromX,fromY); var b=new Spot322(aimX,aimY);
            if(ice.L(a)*ice.L(b)>=0 || Math.Abs(ice.L(a)-ice.L(b))<2 || ice.Hits(a,b)) return false;
            var set=Stance322(ice,k,a,units,out Move322 _);
            double f=Clamp((ice.L(set)-ice.L(a))/(ice.L(b)-ice.L(a)),.12,.88);
            var cut=a.To(b,f);
            double gap=ice.Distance(set,cut);
            if(ice.D(cut)<.12 || gap>1.45) return false;
            var g=Episodes32[k];
            double travel=ice.Distance(a,b)/17.5;
            double available=f*travel+.17;
            double read=Clamp(.235-.0035*(g.Value("g_pass_read")-78),.12,.4);
            if(available<read || rng.NextDouble()>=Clamp(.78-.33*gap+.006*(g.Value("g_stick")-78),.08,.88))
                return false;
            double release=4.02-travel;
            double touch=release+f*travel;
            var c=BeginMove322(k,Move322.Stick);
            c.Release=(int)Math.Round(release*1000);
            c.Contact=c.Arrival=(int)Math.Round(touch*1000);
            Add(c.G,release,set);
            var reach=set.To(cut,.18);
            Add(c.G,touch,reach);
            Add(c.G,touch+.54,set);
            Put322(k,set);
            Add(c.P,release,a); Add(c.P,touch,cut);
            var loose=ice.At(2.6,Math.Sign(ice.L(a))*4.3);
            Drop(loose.X,loose.Y);
            Add(c.P,touch+.56,loose);
            passResult=2; passCut=k; k.Takeaways++;
            ReboundSide=-1;
            int free=5-(int)Math.Round(touch);
            ControlSeconds[passFrom.Side]-=free; LooseSeconds+=free;
            return true;
        }

        private void Guard322(MatchPlayer[][] units,int attack)
        {
            if(!Active322 || DrawPending) return;
            for(int s=0;s<2;s++)
            {
                if(EmptyNet[s]) continue;
                var k=keepers32[s];
                var ice=IceFor322(s);
                if(k==keeper322) continue;
                if(Returning322==k.Id)
                {
                    BeginMove322(k,Move322.Return);
                    Back322(ice,new Spot322(k),0);
                    if(passResult!=0)
                    {
                        Add(clip322.P,2.4,new Spot322(fromX,fromY));
                        clip322.Release=2400;
                        if(bankWall!=0)
                        {
                            int wall=bankWall==1?0:28;
                            Add(clip322.P,3.2,new Spot322(BankPoint(fromX,fromY,aimX,aimY,wall),wall));
                        }
                    }
                    Add(clip322.P,4.02,Puck322);
                    continue;
                }
                var goal=Stance322(ice,k,Puck322,units,out Move322 action);
                bool defending=attack==1-s && ice.D(Puck322)<25 && clip322==null;
                if(!defending)
                {
                    Put322(k,goal);
                    continue;
                }
                var g=Episodes32[k];
                bool pass=passResult==1 && passFrom!=null && bankWall==0;
                var previous=pass?new Spot322(fromX,fromY):disk322;
                var ready=Stance322(ice,k,previous,units,out Move322 _);
                double speed=Clamp(3.55+.035*(g.Value("g_lateral")-78),2.1,4.6);
                double flight=ice.Distance(previous,Puck322)/17.5;
                bool cross=pass && ice.L(previous)*ice.L(Puck322)<0 && Math.Abs(ice.L(previous)-ice.L(Puck322))>3;
                double release=pass?Math.Max(1,4.02-flight):2.15;
                if(cross)
                {
                    action=Move322.Slide;
                    shotAt322=4.02+Clamp(.28-.004*(passTo.Release-78),.15,.42);
                }
                double change=ice.L(previous)*ice.L(Puck322)<0?.075:0;
                change+=.12*Math.Max(0,ice.D(ready)-ice.D(goal));
                double read=Clamp(.24-.0035*(g.Value(pass?"g_pass_read":"g_shot_read")-78),.13,.45);
                double start=release+read+change;
                double distance=ice.Distance(ready,goal);
                double duration=distance/speed;
                double fraction=duration<.001?1:Clamp((shotAt322-start)/duration,0,1);
                var actual=ready.To(goal,fraction);
                if(action==Move322.Hold && ice.D(Puck322)>13)
                {
                    Put322(k,actual);
                    continue;
                }
                var c=BeginMove322(k,action);
                Add(c.G,release,ready); Add(c.G,start,ready);
                Add(c.G,Math.Min(shotAt322,start+duration),actual);
                Put322(k,actual);
                if(pass)
                {
                    c.Release=(int)Math.Round(release*1000); c.Arrival=4020;
                    Add(c.P,release,previous);
                    Add(c.P,4.02,Puck322);
                    c.Player=SquadSlot(passTo);
                }
                else
                {
                    if(passResult!=0 && bankWall!=0)
                    {
                        int wall=bankWall==1?0:28;
                        Add(c.P,1.62,new Spot322(fromX,fromY));
                        Add(c.P,2.87,new Spot322(BankPoint(fromX,fromY,aimX,aimY,wall),wall));
                        c.Release=1620; c.Arrival=4020;
                    }
                    Add(c.P,4.02,Puck322);
                    c.Player=SquadSlot(units[attack].Length>0?Array.Find(units[attack],p=>p.Id==Carrier):null);
                }
            }
        }

        // A quick shot takes the same opportunity gate, shooter, review,
        // goalie, goal and assist bookkeeping as any other shot.
        private double Window322(int side)
        {
            if(!counter322 || !Set322 || side==keeper322.Side) return 1;
            double gap=Limit(clip322.Back*.001-shotAt322,0,1.35);
            return 1+1.6*gap;
        }
        private bool Block322(Random rng,int side,MatchPlayer[] defence)
        {
            if(!Set322 || keeper322.Side==side || EmptyNet[1-side] || !Episodes32.Shot418) return false;
            var ice=IceFor322(1-side);
            var goal=ice.At(0,0);
            var puck=Puck322;
            double distance=ice.Distance(puck,goal);
            if(distance<1 || ice.D(puck)<=0) return false;
            double best=0;
            MatchPlayer blocker=null;
            Spot322 contact=default(Spot322);
            foreach(var p in defence)
            {
                var a=new Spot322(p);
                double f=(ice.D(a)*ice.D(puck)+ice.L(a)*ice.L(puck))/(distance*distance);
                if(f<=.08 || f>=.94) continue;
                var q=goal.To(puck,f);
                double gap=ice.Distance(a,q);
                double chance=Clamp(1-gap/.40,0,1)*Clamp(.36+.005*(p.DefenceSkill-78),.14,.55);
                if(chance>best) { best=chance; blocker=p; contact=q; }
            }
            if(blocker==null || rng.NextDouble()>=best) return false;
            blocker.ShotBlocks322++;
            clip322.Move=Move322.Block;
            clip322.Player=SquadSlot(blocker);
            clip322.Shot=(int)Math.Round(shotAt322*1000);
            clip322.Impact=(int)Math.Round(1000*(shotAt322+Math.Min(.38,ice.Distance(contact,puck)/31)));
            Add(clip322.P,shotAt322,puck);
            Add(clip322.P,clip322.Impact*.001,contact);
            Drop(contact.X,contact.Y);
            ReboundSide=-1;
            return true;
        }

        private double Position322(MatchPlayer keeper,MatchPlayer[] defence)
        {
            if(!Set322 || keeper!=keeper322) return 0;
            var ice=IceFor322(keeper.Side);
            var actual=Sample(clip322.G,shotAt322*1000);
            // Screen42 also measures the keeper at this instant. Put him back
            // on the continuing path after resolving the one shot.
            keeper.X=actual.X; keeper.Y=actual.Y;
            double depth=ice.D(actual), d=Math.Max(.45,ice.D(Puck322));
            double centre=ice.L(Puck322)*Math.Max(0,depth)/d;
            double miss=Math.Abs(ice.L(actual)-Clamp(centre,-1.12,1.12));
            double aperture=Clamp(depth/d,0,.68);
            double offAxis=Clamp(miss-.12,0,1.6);
            double remaining=Math.Max(0,clip322.Back*.001-shotAt322);
            double cover=0;
            if(defence!=null && remaining>0)
                foreach(var p in defence)
                {
                    var q=new Spot322(p);
                    if(ice.D(q)<=0 || ice.D(q)>=d) continue;
                    double gap=Math.Abs(ice.L(q)-ice.L(Puck322)*ice.D(q)/d);
                    cover=Math.Max(cover,Clamp(1-gap/2.5,0,1));
                }
            double tilt=.48*offAxis-.46*aperture+(clip322.Move==Move322.Low?-.09:0);
            if(remaining>0)
            {
                double path=ice.Distance(actual,ice.At(.68,0));
                tilt+=Clamp(.72*remaining+.37*path+.45*Math.Max(0,-depth),0,2.9)*
                    (1-.42*cover)*(1-.32*ice.Angle(Puck322));
            }
            return tilt;
        }

        private void ShotTime322(bool goal, MatchPlayer keeper)
        {
            if(!Set322 || keeper!=keeper322) return;
            var ice=IceFor322(keeper.Side);
            var end=goal?ice.At(0,0):new Spot322(keeper);
            if(ice.D(end)<0) end=ice.At(0,Clamp(ice.L(end),-.87,.87));
            clip322.Shot=(int)Math.Round(shotAt322*1000);
            clip322.Impact=clip322.Shot+(int)Math.Round(1000*Math.Min(.40,ice.Distance(Puck322,end)/32));
        }

        private void FinishMove322(MatchPlayer[] keepers)
        {
            var c=clip322;
            if(c==null || !Spatial) return;
            var k=keeper322;
            var ice=IceFor322(k.Side);
            var shot=ShotLog.Count==0?null:ShotLog[ShotLog.Count-1];
            if(shot!=null && shot.Second==time322+5 && shot.Keeper==k.Id && !shot.Empty)
            {
                var origin=new Spot322(shot.X,shot.Y);
                var endpoint=shot.Goal?ice.At(0,0):Sample(c.G,shotAt322*1000);
                if(!shot.Goal && ice.D(endpoint)<0) endpoint=ice.At(0,Clamp(ice.L(endpoint),-.87,.87));
                double hit=c.Impact*.001;
                Add(c.P,shotAt322,origin);
                Add(c.P,hit,endpoint);
                if(shot.Goal || shot.Frozen)
                {
                    var at=Sample(c.G,c.Impact);
                    c.G.RemoveAll(z=>z.Ms>c.Impact);
                    Add(c.G,hit,at);
                    c.Stopped=true;
                }
                else Add(c.P,5,Puck322);
            }
            if(k==keepers[k.Side] && !EmptyNet[k.Side]) Put322(k,Sample(c.G,5000));
            if(c.Move==Move322.Stay && !DrawPending) Add(c.P,5,Puck322);
            if(c.Move==Move322.Return && c.P.Count==1) Add(c.P,5,Puck322);
            if(DrawPending || k!=keepers[k.Side] || EmptyNet[k.Side]) Cancel322();
            if(!SummaryOnly && c.Frame>0 && c.Frame%240!=0 && (c.Move!=Move322.Hold || c.Shot!=0))
            {
                if(Plays322==null) Plays322=new List<GoalieClip322>();
                Plays322.Add(c);
            }
            clip322=null;
            keeper322=null;
        }
    }
}
