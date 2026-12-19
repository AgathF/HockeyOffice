using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using static HockeyOffice.GoalieClip322;
using static HockeyOffice.EpisodeSkills32;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        // Only new spatial matches opt in. Between calls to Step the authoritative
        // position is MatchPlayer.X/Y. No pending roll is serialized or rerolled.
        [DefaultValue(League322.Legacy)] public League322 IceRules322 { get; set; }
        [DefaultValue(-1)] public int Rim322 = -1;
        public string Returning322;
        public List<GoalieClip322> Plays322 { get; set; }
        internal bool Active322 => IceRules322!=League322.Legacy && Live418!=null && GoaliePlay42 && Running321 && Experiment32;

        // Old NHL slots scaled only the shot's distance and angle. Preserve
        // their original screen, rebound, zone and keeper calculations.
        internal Ice322 IceFor322(int end,bool shot=false) =>
            new Ice322(shot && IceRules322==League322.Legacy && Nhl82.Is(Home)
                ? League322.Nhl : IceRules322,end);
        private Spot322 disk322;
        private GoalieClip322 clip322;
        private MatchPlayer keeper322;
        private int time322;
        private double shotAt322;
        private bool counter322;
        internal bool Set322 => keeper322!=null && clip322!=null && Active322;
        private Spot322 Puck322 => new Spot322(PuckX,PuckY);

        internal GoalieClip322 PlayAt322(int frame)
        {
            if(Plays322==null) return null;
            int left=0,right=Plays322.Count-1;
            while(left<=right)
            {
                int middle=(left+right)/2;
                var entry=Plays322[middle];
                if(entry.Frame==frame) return entry;
                if(entry.Frame<frame) left=middle+1; else right=middle-1;
            }
            return null;
        }
        private void Cancel322()
        {
            Returning322=null;
            Rim322=-1;
        }
        private void Start322(int time,MatchPlayer[] keepers)
        {
            time322=time;
            disk322=Puck322;
            keeper322=null; clip322=null;
            shotAt322=4.47; counter322=false;
            if(DrawPending || !Active322) { Cancel322(); return; }
            for(int i=0;i<2;i++)
            {
                var k=keepers[i];
                if(EmptyNet[i] || k.LastSpatialStep!=time-5)
                {
                    if(Returning322==k.Id) Returning322=null;
                    if(Rim322==i) Rim322=-1;
                    if(EmptyNet[i]) continue;
                    k.X=Forward(i,3.55); k.Y=14; k.Vx=k.Vy=0;
                }
                k.StartX=k.X; k.StartY=k.Y;
                k.LastSpatialStep=time;
            }
            if(Returning322!=null && keepers[0].Id!=Returning322 && keepers[1].Id!=Returning322)
                Returning322=null;
        }

        private GoalieClip322 BeginMove322(MatchPlayer k,Move322 action)
        {
            keeper322=k;
            clip322=new GoalieClip322 { Frame=FrameCount,Keeper=SquadSlot(k),Move=action };
            Add(clip322.G,0,new Spot322(k));
            Add(clip322.P,0,disk322);
            return clip322;
        }

        private static void Put322(MatchPlayer p,Spot322 pos)
        {
            p.Vx=(pos.X-p.StartX)/5;
            p.Vy=(pos.Y-p.StartY)/5;
            p.X=pos.X; p.Y=pos.Y;
        }

        // Route time charges the delay, travel and pivots exactly once. The last
        // segment is clipped at the five-second boundary (also for the simulation).
        private double Run322(Ice322 ice,Spot322[] route,double start,double speed)
        {
            Add(clip322.G,start,route[0]);
            for(int i=1;i<route.Length;i++)
            {
                start+=ice.Distance(route[i-1],route[i])/speed;
                Add(clip322.G,start,route[i]);
                if(i<route.Length-1)
                {
                    start+=.085;
                    Add(clip322.G,start,route[i]);
                }
            }
            return start;
        }

        private void Back322(Ice322 ice,Spot322 from,double when)
        {
            var target=ice.At(.68,0);
            var route=ice.Around(from,target);
            if(route==null) { Returning322=null; return; }
            var skill=Episodes32[keeper322];
            double speed=3.12+.016*(skill.Value("g_recovery")-78);
            double back=Run322(ice,route,when,Math.Max(2.1,speed));
            clip322.Back=(int)Math.Round(back*1000);
            Returning322=back>5?keeper322.Id:null;
            Put322(keeper322,Sample(clip322.G,5000));
        }

        private sealed class Pass322
        {
            internal MatchPlayer Receiver,Cut;
            internal Spot322 Point;
            internal double Accuracy, Risk, CutFraction, Flight;
        }

        // Compare reachable points on the actual pass, not distances from
        // defenders' end-of-step positions. Never aim through the net.
        private Pass322 Target322(Ice322 ice,MatchPlayer[][] units,Spot322 puck,
            double release,double pressure,double stick)
        {
            int side=keeper322.Side;
            double best=double.NegativeInfinity;
            Pass322 choice=null;
            foreach(var p in units[side])
            {
                var aim=new Spot322(p);
                double len=ice.Distance(aim,puck),depth=ice.D(aim);
                double flight=len/Clamp(14+.105*(stick-78),9,18);
                if(depth<1 || depth>26 || len<2 || len>27 || release+flight>4.94 ||
                    ice.Hits(puck,aim,.06)) continue;
                // Meet a moving receiver where he can actually arrive. A
                // stronger pass need not wait for the full five-second route.
                double etaPlayer=ice.Approach(p,aim);
                if(etaPlayer>release+flight+.18)
                {
                    if(etaPlayer>release+flight+.85) continue;
                    aim=Spot322.Start(p).To(aim,Clamp((release+flight)/etaPlayer,0,1));
                    depth=ice.D(aim); len=ice.Distance(aim,puck);
                    flight=len/Clamp(14+.105*(stick-78),9,18);
                    if(depth<1 || depth>26 || len<2 || len>27 || release+flight>4.94 ||
                        ice.Hits(puck,aim,.06) || ice.Hits(Spot322.Start(p),aim)) continue;
                }
                double risk=0, fraction=0;
                MatchPlayer interceptor=null;
                foreach(var d in units[1-side])
                {
                    var a=Spot322.Start(d);
                    var pos=a.To(new Spot322(d),Math.Min(1,(release+.5*flight)/5));
                    double f=Clamp(((ice.D(pos)-ice.D(puck))*(ice.D(aim)-ice.D(puck))+
                        (ice.L(pos)-ice.L(puck))*(ice.L(aim)-ice.L(puck)))/(len*len),.08,.98);
                    var lane=puck.To(aim,f);
                    double eta=release+f*flight;
                    double gap=ice.Distance(lane,a.To(new Spot322(d),eta/5));
                    if(ice.Approach(d,lane)>eta+.22 || ice.Hits(a,lane)) continue;
                    double reach=2.65+.045*f*len+.011*(d.LaneReading-78);
                    double danger=Clamp(1-gap/reach,0,.98);
                    if(danger>risk) { interceptor=d; risk=danger; fraction=f; }
                }
                double accuracy=Clamp(.953+.0037*(stick-78)+.002*(p.PuckControl-78)-
                    .006*len-.39*risk-.14*pressure,.14,.985);
                double merit=accuracy+.003*depth+(p.Defender?.036:0)+
                    (keeper322.IceRole42?.Key=="stick"?.004*depth:0);
                if(merit<=best) continue;
                best=merit;
                choice=new Pass322 { Receiver=p,Cut=interceptor,Point=aim,Accuracy=accuracy,
                    Risk=risk,CutFraction=fraction,Flight=flight };
            }
            return choice;
        }

        private void Account322(int side,double contact,double arrival,int receiver)
        {
            // Possession still has one-second resolution. Round boundaries,
            // not spans, so the three charges always sum to five.
            int first=(int)Math.Round(contact),last=(int)Math.Round(arrival);
            LooseSeconds+=first;
            ControlSeconds[side]+=last-first;
            if(receiver<0) LooseSeconds+=5-last;
            else ControlSeconds[receiver]+=5-last;
        }

        private void Stay322(MatchPlayer k,Ice322 ice,double travel,Spot322 puck)
        {
            var c=BeginMove322(k,Move322.Stay);
            Add(c.P,travel,puck);
            Add(c.G,1.1,ice.At(.47,.71*Math.Sign(ice.L(puck))));
            Put322(k,Sample(c.G,5000));
        }

        private bool Collect322(Random rng,MatchPlayer[][] units,int box,out int attack)
        {
            attack=-1;
            int side=PuckX<30?0:1;
            bool rim=Rim322==side;
            Rim322=-1;
            if(Owner>=0 || DrawPending || keepers32==null || EmptyNet[side] ||
                rules?.Pending!=null || Returning322!=null || !Episodes32.Pickup418 ||
                !Episodes32.Delivery418 || !Episodes32[keepers32[side]].Available) return false;
            var ice=IceFor322(side);
            var k=keepers32[side];
            var a=new Spot322(k);
            var puck=Puck322;
            double travel=0;
            if(rim)
            {
                // A live rim is still travelling along the end boards. If a
                // skater reaches it sooner, stop the race at that earlier point.
                var end=ice.At(-1.91,Math.Sign(ice.L(puck))*1.94);
                double duration=ice.Distance(puck,end)/5.65;
                for(int n=1;n<=10;n++)
                {
                    travel=duration*n/10;
                    puck=disk322.To(end,n*.1);
                    bool reached=false;
                    foreach(var line in units)
                        foreach(var p in line) if(ice.Approach(p,puck)<=travel) reached=true;
                    if(reached) break;
                }
                Drop(puck.X,puck.Y);
            }
            else if(ice.D(puck)>4 || Math.Abs(ice.L(puck))>5.5) return false;
            if(!ice.Legal(puck) || ice.Hits(puck,puck,.31))
            {
                if(rim) Stay322(k,ice,travel,puck);
                return false;
            }
            var route=ice.Around(a,puck);
            if(route==null) return false;
            var g=Episodes32[k];
            double decision=Clamp(.36-.009*(g.Value("g_behind_net")-78),.16,.85);
            if(k.Vx*(puck.X-k.X)+k.Vy*(puck.Y-k.Y)<-.05) decision+=.17;
            const double speed=3.55;
            double reach=decision+ice.Metres(route)/speed+.085*(route.Length-2);
            double contact=Math.Max(travel,reach);
            double teammate=20, rival=20;
            MatchPlayer helper=null;
            for(int s=0;s<2;s++)
                foreach(var p in units[s])
                {
                    double eta=ice.Approach(p,puck);
                    if(s!=side) rival=Math.Min(rival,eta);
                    else if(eta<teammate) { teammate=eta; helper=p; }
                }
            double margin=rival-contact;
            double pressure=Clamp(1-margin/1.65,0,1);
            string role=k.IceRole42?.Key;
            double intent=(role=="stick"?.89:role=="safe"?.22:.60)-.27*pressure;
            double stick=g.Value("g_stick");
            double handling=Clamp(.40-.006*(stick-78)+.06*pressure,.23,.74);
            if(contact>3.32 || contact>teammate || margin<handling+.08 ||
                rng.NextDouble()>=intent)
            {
                if(rim || ice.D(puck)<0) Stay322(k,ice,travel,puck);
                return false;
            }
            var c=BeginMove322(k,Move322.Short);
            Run322(ice,route,decision,speed);
            double release=contact+handling;
            c.Contact=(int)Math.Round(contact*1000);
            c.Release=(int)Math.Round(release*1000);
            Add(c.P,travel,puck);
            Add(c.P,contact,puck);
            Add(c.P,release,puck);
            k.Recoveries++;
            PressuredRecovery=null;
            ReboundSide=-1;
            var choice=Target322(ice,units,puck,release,pressure,stick);
            Back322(ice,puck,release+.19);
            if(helper!=null && teammate<=Math.Min(4.9,rival-.24) &&
                (teammate<release+.46 || choice==null || choice.Accuracy<.55))
            {
                c.Move=Move322.Leave;
                c.Player=SquadSlot(helper);
                double receive=Math.Max(teammate,release+.12);
                c.Arrival=(int)Math.Round(receive*1000);
                Put322(helper,puck);
                Hold(helper); helper.Recoveries++;
                Account322(side,contact,receive,side);
                return true;
            }
            if(choice==null || choice.Accuracy<.41)
            {
                c.Move=Move322.Boards;
                Clear322(rng,units,box,ice,puck,release,stick);
                Account322(side,contact,release,-1);
                return true;
            }

            passChance=choice.Accuracy; passFrom=k; fromX=puck.X; fromY=puck.Y;
            passTo=choice.Receiver; aimX=choice.Point.X; aimY=choice.Point.Y;
            bankWall=0; passCut=null;
            k.PassesTried++; PassAttempts[side]++;
            c.Move=ice.Distance(puck,choice.Point)>13?Move322.Long:Move322.Short;
            double arrival=release+choice.Flight;
            if(rng.NextDouble()<passChance)
            {
                passResult=1; k.PassesMade++; CompletedPasses[side]++;
                Put322(passTo,choice.Point);
                Hold(passTo); LastPass=k.Id; SecondPass=null;
                c.Player=SquadSlot(passTo);
            }
            else if(choice.Cut!=null && rng.NextDouble()<choice.Risk)
            {
                passResult=2; passCut=choice.Cut; passCut.Takeaways++;
                arrival=release+choice.Flight*choice.CutFraction;
                var cut=puck.To(choice.Point,choice.CutFraction);
                Put322(passCut,cut);
                Possession(1-side); Hold(passCut);
                c.Player=SquadSlot(passCut); c.Lost=true;
                double windup=Clamp(.43-.004*(passCut.Release-78),.27,.68);
                if(ice.D(cut)>.55 && ice.D(cut)<15 && arrival+windup<=4.58)
                {
                    shotAt322=arrival+windup;
                    attack=1-side;
                    counter322=true;
                }
            }
            else
            {
                passResult=3;
                var miss=new Spot322(aimX+(rng.NextDouble()-.5)*3,aimY+(rng.NextDouble()-.5)*4);
                if(ice.Hits(puck,miss,.08)) miss=puck.To(choice.Point,.82);
                Drop(miss.X,miss.Y);
            }
            Add(c.P,arrival,Puck322);
            c.Arrival=(int)Math.Round(arrival*1000);
            Account322(side,contact,arrival,Owner);
            return true;
        }

        private void Clear322(Random rng,MatchPlayer[][] units,int box,Ice322 ice,Spot322 puck,double release,double stick)
        {
            int side=keeper322.Side;
            double y=puck.Y<14?1:27;
            var wall=new Spot322(puck.X,y);
            double speed=Clamp(19+.14*(stick-78),11,23);
            double turn=release+ice.Distance(puck,wall)/speed;
            double distance=Math.Min((5-turn)*speed*.85,22+46*rng.NextDouble());
            var end=new Spot322(Forward(side,Math.Min(58.5,Forward(side,wall.X)+distance/ice.LengthScale)),y);
            Add(clip322.P,turn,wall);
            Add(clip322.P,turn+ice.Distance(wall,end)/(.85*speed),end);
            Drop(end.X,end.Y);
            if(Forward(side,end.X)<=57 || rules==null) return;
            double defending=units[1-side].Min(p=>ice.Approach(p,end));
            double attacking=units[side].Min(p=>ice.Approach(p,end));
            if(!Rules321.Ice(Forward(side,puck.X),Forward(side,end.X),box==side,false,
                defending<5-turn,false,false,attacking,defending)) return;
            clip322.Icing=true;
            Stop321(time322+5,"проброс",End321(side),side,keeper322.Id,side);
        }
    }
}
