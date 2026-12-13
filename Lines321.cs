using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static partial class Rules321
    {
        internal const double SkateOffset=.24, PuckRadius=.038, DumpRate=.135;
        // Fewer playable possessions after real whistles. Same exposure adjustment for all clubs.
        internal const double LiveRate=.146;
        internal const double EarlyRisk=.023, DeliberateRate=.045, ReviewRate=.036;
        internal const int TickMs=5000, PeriodMs=1200000;
        internal static double Cross(double a,double b,double line)
        {
            return a<=line && b>line ? (line-a)/(b-a) : double.NaN;
        }

        // Times refer to the same segment, not to rounded video frame numbers.
        internal static bool Early(double a,double b,double rearA,double rearB,double frontA,double frontB,
                                   bool possession,bool playedBack)
        {
            var f=Cross(a,b,Edge+PuckRadius);
            return !possession && !playedBack && !double.IsNaN(f) &&
                rearA+f*(rearB-rearA)>Edge && frontA+f*(frontB-frontA)>Edge;
        }

        internal static bool Ice(double release,double arrival,bool shortHanded,bool touched,bool playable,
                                  bool goalieMoves,bool fromDraw,double attackEta,double defenceEta)
        {
            return release<Mid && !double.IsNaN(Cross(release,arrival,GoalLine+PuckRadius)) &&
                !shortHanded && !touched && !playable && !goalieMoves && !fromDraw && attackEta>=defenceEta;
        }

        internal static string Review(int crossing,int horn,bool interference,bool kick,bool high,bool off)
        {
            if(crossing>=horn) return "после сирены";
            if(off) return "вне игры";
            if(high) return "высокая клюшка";
            if(kick) return "удар ногой";
            return interference?"помеха вратарю":null;
        }
    }

    public sealed partial class State321
    {
        [XmlAttribute] public int Delayed=-1,Origin,SignalTime;
        public PenaltyVisit Pending;
        [XmlAttribute] public int ExtraSide=-1;
    }

    public partial class PeriodGame
    {
        // Clamp the run of supporting forwards waiting for the carrier at the blue line.
        // On a mistimed entry use the actual interpolated position of both skates instead.
        private void TimeEntry321(MatchPlayer p,int time)
        {
            if(!Running321 || p.Id==Carrier) return;
            int side=p.Side;
            double edge=Rules321.Edge;
            if(rules.Delayed==side)
            {
                if(Forward(side,p.X)>edge) p.X=Forward(side,edge-.5);
                return;
            }
            if(Owner!=side || Forward(side,PuckX)>edge || Forward(side,p.X)<=edge) return;
            // Keep the puck carrier free to skate backwards with control.
            double odds=Rules321.EarlyRisk*(1+(75-p.Discipline)*.012);
            int roll=unchecked(Seed*31+time*377+side*137+(p.Order+1)*7919+(p.Defender?17:0));
            if((uint)(roll^(roll>>13))%1000 >= odds*1000)
            {
                p.X=Forward(side,edge-.1);
                p.Vx=(p.X-p.StartX)/5;
            }
        }

        private bool Regroup321(MatchPlayer[][] units,int side,string actor,double start)
        {
            if(side<0 || actor==null || Forward(side,start)>Rules321.Edge) return false;
            var carrier=units[side].FirstOrDefault(p=>p.Id==actor);
            if(carrier==null || Forward(side,carrier.X)<=Rules321.Edge) return false;
            if(!units[side].Any(p=>p!=carrier && Forward(side,p.StartX)>Rules321.Edge+Rules321.SkateOffset))return false;
            // Do not carry across a line with a partner still inside. Take one stride
            // outside it; opponents can still intercept a subsequent pass.
            carrier.X=Forward(side,Rules321.Edge-.4);
            carrier.Vx=0;
            return true;
        }

        internal bool DelayedLine321(int time,bool cleared,bool touched,bool pressure,bool shotEntered)
        {
            int side=rules.Delayed;
            if(side<0)return false;
            if(shotEntered || touched || pressure)
            {
                rules.Delayed=-1;
                return Stop321(time,shotEntered?"вне игры · гол отменён":"вне игры · касание или давление",
                    rules.Origin,side,Carrier);
            }
            if(cleared)
            {
                rules.Delayed=-1;
                Note321("clear",time,"Зона освобождена · игра продолжается",side);
            }
            return false;
        }

        private bool Lines321(int t,int side,string actor,double start,double sy,MatchPlayer[][] units,int box,Random rng)
        {
            if(rules.Delayed>=0)
            {
                int s=rules.Delayed;
                bool outOfZone=Forward(s,PuckX)<=Rules321.Edge;
                bool tagged=units[s].All(p=>Forward(s,p.StartX)<=Rules321.Edge+Rules321.SkateOffset);
                bool touching=Owner==s && !outOfZone && !tagged;
                bool pressure=!tagged && !outOfZone && Owner==1-s && units[s].Any(p=>Forward(s,p.StartX)>50 &&
                    Length(p.StartX-PuckX,p.StartY-PuckY)<2);
                bool clear=outOfZone || units[s].All(p=>Forward(s,p.X)<=Rules321.Edge+Rules321.SkateOffset);
                if(DelayedLine321(t+5,clear,touching,pressure,false))return true;
            }
            if(side<0 || actor==null || !units[side].Any(p=>p.Id==actor)) return false;
            double a=Forward(side,start), b=Forward(side,PuckX);
            if(a<30 && b>Rules321.GoalLine)
            {
                double rx=Forward(side,58), ry=PuckY;
                Func<MatchPlayer,double> eta=p=>Length(p.StartX-rx,p.StartY-ry)/(2+.035*p.Skating);
                var rivals=units[1-side];
                bool playable=rivals.Any(p=>{
                    double dx=Forward(side,p.StartX);
                    if(dx<=a || dx>b)return false;
                    double f=(dx-a)/(b-a);
                    return Math.Abs(sy+(ry-sy)*f-p.StartY)<1.1;
                });
                bool goalie=!EmptyNet[1-side] && (Math.Abs(ry-14)<4 || rng.NextDouble()<.11);
                bool ice=Rules321.Ice(a,b,box==side,Owner==1-side,playable,goalie,false,units[side].Min(eta),rivals.Min(eta));
                if(ice)
                {
                    Stop321(t+5,"проброс",End321(side),side,actor,side);
                    var call=rules.Calls.Last();
                    call.Time=t*1000+(int)Math.Round(Rules321.TickMs*Rules321.Cross(a,b,Rules321.GoalLine+Rules321.PuckRadius));
                    rules.SignalTime=call.Time;
                    return true;
                }
                Note321("wave",t+5,"Проброс отменён · "+(side==box?"меньшинство":goalie?"вратарь вышел":
                    playable?"можно сыграть":"касание или гонка"),side,actor);
            }
            double entry=Rules321.Cross(a,b,Rules321.Edge+Rules321.PuckRadius);
            if(double.IsNaN(entry))return false;
            const double boot=Rules321.SkateOffset;
            foreach(var p in units[side])
            {
                double from=Forward(side,p.StartX),to=Forward(side,p.X);
                if(!Rules321.Early(a,b,from-boot,to-boot,from+boot,to+boot,p.Id==actor,false)) continue;
                rules.Origin=passFrom!=null || Owner<0 ? Rules321.Worse(side,Rules321.Nearest(start,sy),
                    Rules321.Neutral(side,PuckY)):Rules321.Neutral(side,PuckY);
                bool deliberate=Owner==side && rng.NextDouble()<Rules321.DeliberateRate;
                if(Owner==side)
                    Stop321(t+5,deliberate?"умышленное положение вне игры":"вне игры",
                        deliberate?End321(side):rules.Origin,side,p.Id);
                else
                {
                    rules.Delayed=side;
                    Note321("flag",t+5,"Отложенное положение вне игры",side,p.Id,actor,null,rules.Origin);
                }
                var e=rules.Calls.Last();
                e.Time=t*1000+(int)Math.Round(entry*Rules321.TickMs);
                if(DrawPending) rules.SignalTime=e.Time;
                e.X=(int)Math.Round(Forward(side,Rules321.Edge+Rules321.PuckRadius)*100);
                e.Y=(int)Math.Round((sy+(e.Y*.01-sy)*entry)*100);
                return DrawPending;
            }
            return false;
        }

        // The provisional shot has no dependent statistics yet. Resolve once before
        // assists, PP, goalie totals and the goal text can be posted.
        internal bool Review321(int time,int crossing,int horn,MatchPlayer shooter,bool contact,bool kick,bool high,bool off)
        {
            var reason=Rules321.Review(crossing,horn,contact,kick,high,off);
            if(reason==null) return true;
            ShotLog.RemoveAt(ShotLog.Count-1);
            shooter.Shots--;
            int side=shooter.Side;
            int dot=crossing>=horn?-1:Rules321.Neutral(side,PuckY);
            Stop321(time,"гол отменён · "+reason,dot,side,shooter.Id);
            var e=rules.Calls.Last();
            e.Time=Math.Min(crossing,horn);
            rules.SignalTime=e.Time;
            e.Text+=" · "+MatchPlayer.Clock(e.Time/1000)+","+(e.Time%1000).ToString("000");
            Events[Events.Count-1]=e.Text.Insert(0,MatchPlayer.Clock(e.Time/1000)+"   ");
            return false;
        }

        private bool Confirm321(Random rng,int time,MatchPlayer shooter)
        {
            if(!Running321)return true;
            int end=time<=3600 || Stage>=2?((time-1)/1200+1)*1200:3900;
            int crossing=time*1000-rng.Next(1,900)+(time==end?rng.Next(0,200):0);
            int basis=rng.NextDouble()<Rules321.ReviewRate ? rng.Next(1,4):0;
            return Review321(time,crossing,end*1000,shooter,basis==1,basis==2,basis==3,rules.Delayed==shooter.Side);
        }
    }
}
