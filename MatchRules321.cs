using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Geometry is in metres, normalized so the home attack always runs towards +X.
    // These are simulation settings, not measured KHL frequencies.
    internal static partial class Rules321
    {
        internal const double Edge = 37.5, Mid = 30, GoalLine = 57;
        internal const double OutRate = .010, NetRate = .001, HighRate = .003, HandRate = .002;
        internal const double FalseStart = .058, RepeatError = .019;
        internal const int NoDot = -1;
        internal static double X(int d) { return d==0 ? 30 : new[]{0,9,24,36,51}[(d+1)/2]; }
        internal static double Y(int d) { return d==0 ? 14 : (d%2==1 ? 7 : 21); }
        internal static int End(int defending, bool top) { return (defending==0 ? 1:7)+(top?0:1); }
        internal static int Neutral(int attacking, double y) { return (attacking==0 ? 5:3)+(y<14?0:1); }
        internal static int Nearest(double x, double y)
        {
            if(x<60-Edge || x>Edge) return End(x>30?1:0,y<14);
            return Neutral(x>=30?0:1,y);
        }
        internal static int Worse(int side,int a,int b)
        {
            return (side==0 ? X(a)<=X(b) : X(a)>=X(b)) ? a:b;
        }
        internal static int Illegal(int side,double x,double end,double y)
        {
            int dot=Worse(side,Nearest(x,y),Nearest(end,y));
            return Worse(side,dot,Neutral(side,y));
        }
        internal static bool HandPass(int side,double x,double end)
        {
            return side==0 ? x>=Mid || end>=Mid : x<=Mid || end<=Mid;
        }
        internal static string Dot(int d)
        {
            if(d<0) return "без вбрасывания";
            if(d==0) return "центр";
            return new[]{"зона хозяев","средняя у хозяев","средняя у гостей","зона гостей"}[(d-1)/2]+
                (d%2==1?" · верх":" · низ");
        }
    }

    // Only public observations. No private ratings, manager data, PRNG or simulation inputs.
    public sealed class Call321
    {
        [XmlAttribute] public int Time, Side, Dot, X, Y, Home, Away;
        [XmlAttribute] public string Kind, Actor, Other, Receiver, Text;
        // Position is in centimetres. Time in ms on the running clock, order by insertion on ties.
    }

    public sealed partial class State321
    {
        [XmlAttribute] public int Schema=1, Dot=-1, Locked=-1, At, Warning=-1;
        [XmlAttribute] public string Reason;
        public List<Call321> Calls=new List<Call321>();
    }

    public partial class MatchPlayer
    {
        [XmlAttribute] public string Grip321;
        [XmlAttribute] [System.ComponentModel.DefaultValue(0)] public int Battle321;
    }

    public partial class PeriodGame
    {
        private State321 rules;
        public State321 Rules
        {
            get { if(detailsParkedG1) RestoreDetailsG1(); return rules; }
            set { rules=value; }
        }
        internal int OfficialMs321 { get { return DrawPending && rules!=null && rules.At==ClockSeconds ?
            rules.SignalTime : ClockSeconds*1000; } }
        internal bool Running321 { get { return DetailedActions && LiveModel && Spatial && UnitMovement; } }

        internal Call321 Note321(string kind,int time,string text,int side=-1,string actor=null,
                                 string other=null,string receiver=null,int dot=-1)
        {
            var c=new Call321 { Time=time*1000, X=(int)Math.Round(PuckX*100),Y=(int)Math.Round(PuckY*100),
                Side=side,Kind=kind,Text=text,Actor=actor,Other=other,Receiver=receiver,Dot=dot };
            rules.Calls.Add(c);
            if(text!=null) Event(time,text);
            return c;
        }

        // All restarts are latched until the legal drop, including across serialization.
        internal bool Stop321(int time,string why,int dot,int side=-1,string id=null,int locked=-1)
        {
            if(DrawPending) return false;
            Cancel322();
            if(rules.Pending!=null)
            {
                var v=rules.Pending;
                bool goal=why=="гол";
                Settle321(time,goal);
                if(!goal)
                {
                    dot=End321(v.Side);
                    why+=" · отложенный штраф";
                    locked=-1;
                }
            }
            rules.Delayed=-1;
            rules.Reason=why;
            rules.Locked=locked;
            rules.Dot=dot;
            rules.At=time;
            rules.SignalTime=time*1000;
            var call=Note321("stop",time,"Свисток · "+why+" → "+Rules321.Dot(dot)+
                (locked>=0?" · без смены у "+Club(locked):""),side,id,null,null,dot);
            Strength321(call,time);
            if(dot>=0) FaceoffAt(Rules321.X(dot),Rules321.Y(dot));
            else Possession(-1);
            if(Set322 && clip322.Impact>0 && (why=="гол" || why.StartsWith("фиксация вратарём",StringComparison.Ordinal)))
                Stamp321(rules.Calls.Count-1,time322*1000+clip322.Impact);
            return true;
        }

        private void Strength321(Call321 c,int time)
        {
            int a=Serving(0,time).Length,b=Serving(1,time).Length;
            bool ot=time>=3600 && Stage<2;
            c.Home=ot?3+Math.Max(0,b-a):5-a;
            c.Away=ot?3+Math.Max(0,a-b):5-b;
        }

        private int End321(int defence)
        {
            // Coach may choose either end-zone dot. Prefer the side of the stronger draw.
            var centre=Squad.Where(p=>p.Side!=defence && !p.Goalie && !p.Dismissed)
                .OrderByDescending(p=>p.FaceoffRating).FirstOrDefault();
            return Rules321.End(defence,centre==null || string.IsNullOrEmpty(centre.Grip321)
                ? PuckY<14 : (centre.Grip321=="L")==(defence==1));
        }

        private void Horn321(int time)
        {
            Cancel322();
            if(!Running321) return;
            if(rules.Pending!=null) Settle321(time,false);
            rules.Delayed=-1;
            DrawPending=false;
            rules.Locked=-1;
            rules.Warning=-1;
            rules.Dot=-1;
            rules.At=time;
            rules.Reason="конец периода";
            Possession(-1);
            Note321("horn",time,"Сирена · конец периода");
        }

        private void Begin321(int t,PenaltyVisit[][] held)
        {
            if(!Running321) return;
            if(rules==null)
            {
                rules=new State321();
                if(DrawPending) // old unfinished match: honour the actual pending location
                {
                    rules.At=t;
                    rules.Dot=PuckX==30?0:Rules321.Nearest(PuckX,PuckY);
                    rules.Reason="возобновление";
                }
            }
            if(t%1200==0 && !DrawPending)
            {
                int a=held[0].Length,b=held[1].Length;
                Stop321(t,"начало периода",a==b?0:End321(a>b?0:1));
            }
        }

        private void Contact321(int t, Random rng,MatchPlayer[] eligible,int side,MatchPlayer[] opponents)
        {
            if(rules!=null && rules.Pending!=null)return;
            if(!Spatial && UnitMovement)
            {
                // This path has no delayed-penalty queue. Keep at least three
                // skaters and sample one contact location instead of using
                // the default (0,0) for every collision in the match.
                if(Serving(side,t).Length>=2)return;
                foreach(var p in eligible.Concat(opponents))
                {
                    p.X=1+58*rng.NextDouble();
                    p.Y=1+26*rng.NextDouble();
                }
            }
            int count=BoxVisits.Count;
            CheckContact(t,rng,eligible,side,opponents);
            if(!Running321 || count==BoxVisits.Count) return;
            var v=BoxVisits.Skip(count).FirstOrDefault(x=>!x.Coincidental);
            if(BoxVisits.Count==count+2 && BoxVisits[count].Minutes==2 && BoxVisits[count+1].Minutes==2)
                Stop321(t,"обоюдное удаление",Rules321.Nearest(PuckX,PuckY),side,BoxVisits[count].Player);
            else if(v==null) Stop321(t,"обоюдное удаление",Rules321.Nearest(PuckX,PuckY),side,BoxVisits[count].Player);
            else Stop321(t,"удаление · "+v.Reason,End321(v.Side),v.Side,v.Player);
        }

        private MatchPlayer[] Preserve321(int side,MatchPlayer[] line,MatchPlayer[] pool,int t)
        {
            if(!DrawPending || rules==null || rules.Locked!=side) return line;
            var ids=side==0?HomeIceIds:AwayIceIds;
            var still=pool.Where(p=>ids.Contains(p.Id) && !p.Dismissed && p.FightUntil<=t &&
                !BoxVisits.Any(v=>v.Player==p.Id && v.Released>t));
            return still.Concat(line).Distinct().Take(line.Length).ToArray();
        }

        internal void Warning321(int t,MatchPlayer p)
        {
            rules.Warning=p.Side;
            Note321("retry",t,"Повтор вбрасывания · предупреждение · "+p.Name,p.Side,p.Id,null,null,rules.Dot);
        }

        // Run before charging any ice time. Invalid drops never enter the shot or draw counters.
        private void PrepareDraw321(int t,Random rng,PenaltyVisit[][] held,MatchPlayer[][] skaters)
        {
            if(!Running321 || !DrawPending || rules.Warning>=0 || rng.NextDouble()>=Rules321.FalseStart) return;
            int side=rng.Next(2);
            var ids=side==0?HomeIceIds:AwayIceIds;
            var players=skaters[side].Where(p=>!p.Dismissed && p.FightUntil<=t && !BoxVisits.Any(v=>v.Player==p.Id && v.Released>t))
                .OrderByDescending(p=>ids.Contains(p.Id)).ThenBy(p=>p.Defender).ThenByDescending(p=>p.FaceoffRating).ToArray();
            if(players.Length<2) return;
            Warning321(t,players[0]);
            if(rng.NextDouble()>=Rules321.RepeatError || held[side].Length>=2) return;
            var offender=players[1];
            const string why="повторное нарушение на точке";
            BoxVisits.Add(new PenaltyVisit{Side=side,Player=offender.Id,Start=t,Released=t+120,Reason=why});
            offender.Minutes+=2;
            Penalties[side]++;
            DrawPending=false;
            rules.Warning=-1;
            Stop321(t,why+" · 2 мин · "+offender.Name,End321(side),side,offender.Id);
            held[side]=Serving(side,t);
        }

        internal static double DrawPower321(MatchPlayer p,bool top)
        {
            int hand=string.IsNullOrEmpty(p.Grip321)?0:((p.Grip321=="L")== (top==(p.Side==0))?1:-1);
            double core=.45*p.PuckControl+.30*p.Strength+.25*p.PassSkill;
            return (p.FaceoffRating>0 ? .7*p.FaceoffRating+.3*core : core)+hand*2.0-.08*p.Wear-.002*p.IceSeconds;
        }

        private double DrawStrength32(MatchPlayer p,bool top)
        {
            double old=DrawPower321(p,top);
            return Experiment32 ? Episodes32.DrawPower(p,PuckY,old) : old;
        }

        private MatchPlayer Centre321(MatchPlayer[] line,bool top,string excluded)
        {
            return line.OrderBy(p=>p.Id==excluded).ThenBy(p=>p.Defender)
                .ThenByDescending(p=>DrawStrength32(p,top)).First();
        }

        private void Place321(MatchPlayer[][] units,MatchPlayer[] keepers,int time)
        {
            for(int i=0;i<2;i++)
            {
                var centre=Centre321(units[i],PuckY<14,rules.Warning==i?rules.Calls.Last().Actor:null);
                int n=0;
                foreach(var p in units[i])
                {
                    bool main=p==centre;
                    double back=main?.6:(n<2?1.8:5.7);
                    double lane=main?0:n<2?(n==0?-5:5):n==2?-3:n==3?3:0;
                    p.X=p.StartX=Limit(PuckX+(i==0?-back:back),1,59);
                    p.Y=p.StartY=Limit(PuckY+lane,1,27);
                    p.LastSpatialStep=time;
                    p.Vx=p.Vy=0;
                    if(!main)n++;
                }
                keepers[i].X=Forward(i,Active322?3.55:3);
                keepers[i].Y=14;
                keepers[i].Vx=keepers[i].Vy=0;
                keepers[i].LastSpatialStep=time;
            }
        }

        internal void LegalDraw321(Random rng,MatchPlayer[][] units)
        {
            if(!DrawPending) return;
            bool top=PuckY<14;
            var c=units.Select((u,i)=>Centre321(u,top,rules.Warning==i?rules.Calls.Last().Actor:null)).ToArray();
            double margin=DrawStrength32(c[0],top)-DrawStrength32(c[1],top);
            int winner=rng.NextDouble()<1/(1+Math.Exp(-margin/21))?0:1;
            var win=c[winner];
            bool loose=rng.NextDouble()<Limit(.36-.003*Math.Abs(margin),.15,.36);
            var receiver=win;
            if(loose)
            {
                var candidates=units.SelectMany(u=>u).Where(p=>p!=c[0] && p!=c[1]).ToArray();
                if(candidates.Length>0) receiver=Pick(rng,candidates,p=>(int)Math.Max(1,Math.Exp(
                    ((p.Battle321==0?p.Strength:p.Battle321)-70)*.036)*
                    (Experiment32?Episodes32.Support(p,PuckY,true):Math.Max(1,p.Support))*(p.Side==winner?1.4:1)));
                receiver.Recoveries++;
            }
            else if(rng.NextDouble()<.55)
                receiver=units[winner].Where(p=>p!=win).OrderByDescending(p=>
                    Experiment32?Episodes32.Support(p,PuckY,false):p.Support).FirstOrDefault()??win;
            Episodes32?.DrawResult(win,receiver);
            c[0].DrawsTried++;
            c[1].DrawsTried++;
            win.DrawsWon++;
            string dir=receiver==win?"себе":receiver.Side!=winner?"перехват":receiver.Defender?"назад":"на фланг";
            var call=Note321(loose?"loose":"draw",rules.At,"Вбрасывание · "+win.Name+
                (loose?" · борьба и подбор":" · чисто")+" · "+dir+" · "+receiver.Name,
                winner,win.Id,c[1-winner].Id,receiver.Id,rules.Dot);
            call.Home=units[0].Length;
            call.Away=units[1].Length;
            rules.Warning=rules.Locked=-1;
            DrawPending=false;
            Hold(receiver);
        }

        private bool Incidental321(Random rng,int time,int side,string actor,double start)
        {
            if(side<0 || DrawPending) return false;
            double dice=rng.NextDouble();
            if((dice-=Rules321.OutRate)<0)
            {
                if(Forward(side,PuckX)<60-Rules321.Edge && actor!=null && rng.NextDouble()<.12)
                {
                    Assess321(new PenaltyVisit{Side=side,Player=actor,Reason="прямой выброс через стекло"},time);
                    return Stop321(time,"шайба за бортом · малый штраф",End321(side),side,actor);
                }
                return Stop321(time,"шайба за бортом",Rules321.Nearest(PuckX,PuckY),side,actor);
            }
            if((dice-=Rules321.NetRate)<0)
            {
                int d=PuckX>30?1:0;
                if(Forward(d,PuckX)<15) return Stop321(time,"сдвиг ворот защитой",End321(d),d,null,d);
                return false;
            }
            if(Owner!=side) return false;
            int dot=Rules321.Illegal(side,start,PuckX,PuckY);
            if((dice-=Rules321.HighRate)<0) return Stop321(time,"высокая клюшка",dot,side,actor);
            if(dice<Rules321.HandRate && Rules321.HandPass(side,start,PuckX))
                return Stop321(time,"передача рукой",dot,side,actor);
            return false;
        }

        // Shared by regulation and all extra periods. The draw ends the dead-ball phase.
        private int Play321(Random rng,MatchPlayer[][] units,int box,int t)
        {
            int previous=Owner;
            string actor=Carrier;
            double start=PuckX, sy=PuckY;
            bool draw=DrawPending;
            if(Running321 && !draw) Regroup321(units,previous,actor,start);
            int side;
            if(!Active322 || draw || previous>=0 || !Collect322(rng,units,box,out side))
                side=SpatialPossession(rng,units,box);
            if(passResult!=0 && passFrom!=null)
                Episodes32?.PassResult(passFrom.Side,fromX,fromY,aimX,aimY,passResult,bankWall!=0);
            if(Running321 && !draw)
            {
                if(rules.Pending!=null && Owner==rules.Pending.Side)
                {
                    Stop321(t+5,"контроль нарушителя",End321(Owner),Owner,Carrier);
                    return -1;
                }
                if(Lines321(t,previous,actor,start,sy,units,box,rng) || Incidental321(rng,t+5,previous,actor,start))return -1;
                if(rules.Pending!=null && (t+5)%1200==0 && t+5<3600 && Owner<0)
                    Settle321(t+5,false);
            }
            if(!draw) Guard322(units,side);
            return side;
        }
    }
}
