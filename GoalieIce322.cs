using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // All stored positions use the existing 60 x 28 grid. D and L are physical
    // distances in metres from the goal line and from the middle of the net.
    public enum League322 { Legacy, Khl, Vhl, Nhl }

    internal struct Spot322
    {
        internal readonly double X, Y;
        internal Spot322(double x, double y) { X=x; Y=y; }
        internal Spot322(MatchPlayer p) : this(p.X,p.Y) {}
        internal static Spot322 Start(MatchPlayer p) => new Spot322(p.StartX,p.StartY);
        internal Spot322 To(Spot322 b,double f) => new Spot322(X+(b.X-X)*f,Y+(b.Y-Y)*f);
    }

    internal struct Ice322
    {
        internal readonly double LengthScale, WidthScale, AtLine, AtWall;
        readonly int side;
        readonly League322 league;

        internal Ice322(League322 rules,int end)
        {
            side=end;
            league=rules;
            bool north=rules==League322.Nhl;
            LengthScale=north?200*.3048/60:1;
            WidthScale=north?85*.3048/28:1;
            AtLine=north?11*.3048:3.40;
            AtWall=north?14*.3048:4.30;
        }

        internal double D(Spot322 p) => ((side==0?p.X:60-p.X)-3)*LengthScale;
        internal double L(Spot322 p) => (p.Y-14)*WidthScale;
        internal Spot322 At(double d,double l) => new Spot322(side==0?3+d/LengthScale:57-d/LengthScale,14+l/WidthScale);
        internal double Distance(Spot322 a,Spot322 b)
        {
            double x=(a.X-b.X)*LengthScale,y=(a.Y-b.Y)*WidthScale;
            return Math.Sqrt(x*x+y*y);
        }
        internal double Angle(Spot322 p) => Math.Atan2(Math.Abs(L(p)),Math.Max(.5,D(p)));
        internal bool Legal(Spot322 p)
        {
            if(D(p)>=0) return true;
            if(league==League322.Legacy) return false;
            return Math.Abs(L(p))<=AtLine+(AtWall-AtLine)*(-D(p)/(3*LengthScale));
        }

        // Clip the segment against the solid cage. A tangent at the front
        // plane is legal. Extra clearance is used only for the skater's body.
        internal bool Hits(Spot322 a,Spot322 b,double pad=0)
        {
            double d=D(a), delta=D(b)-d, lo=0, hi=1;
            if(Math.Abs(delta)<.00001)
            {
                if(d>=pad || d<=-1.12-pad) return false;
            }
            else
            {
                double first=(-1.12-pad-d)/delta, last=(pad-d)/delta;
                lo=Math.Max(0,Math.Min(first,last));
                hi=Math.Min(1,Math.Max(first,last));
                if(hi<=lo) return false;
            }
            double l=L(a), dl=L(b)-l;
            return Math.Min(l+lo*dl,l+hi*dl)<.94+pad && Math.Max(l+lo*dl,l+hi*dl)>-.94-pad;
        }

        internal Spot322[] Around(Spot322 a,Spot322 b)
        {
            if(!Hits(a,b,.30)) return new[]{a,b};
            // Each pair of outside shoulders clears both corners, including
            // when the puck has crossed from one side to the other.
            Spot322[] best=null;
            double shortest=double.MaxValue;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var front=At(.52,1.56*sign);
                var rear=At(-1.65,1.56*sign);
                bool outward=D(a)>D(b);
                var one=outward?front:rear;
                var two=outward?rear:front;
                Spot322[] route;
                if(!Hits(a,two,.30)) route=new[]{a,two,b};
                else if(!Hits(one,b,.30)) route=new[]{a,one,b};
                else route=new[]{a,one,two,b};
                double distance=0;
                for(int i=1;i<route.Length;i++)
                {
                    if(Hits(route[i-1],route[i],.30)) { distance=double.MaxValue; break; }
                    distance+=Distance(route[i-1],route[i]);
                }
                if(distance<shortest) { best=route; shortest=distance; }
            }
            return best;
        }
        internal double Metres(Spot322[] route)
        {
            double n=0;
            for(int i=1;i<route.Length;i++) n+=Distance(route[i-1],route[i]);
            return n;
        }
        internal double Approach(MatchPlayer p,Spot322 goal)
        {
            var a=Spot322.Start(p);
            double distance=Distance(a,goal);
            if(Hits(a,goal))
            {
                var route=Around(a,goal);
                if(route==null) return 20;
                distance=Metres(route);
            }
            double vx=(p.X-a.X)*LengthScale,vy=(p.Y-a.Y)*WidthScale;
            double direction=(vx*(goal.X-a.X)*LengthScale+vy*(goal.Y-a.Y)*WidthScale)/
                Math.Max(.01,distance*Math.Sqrt(vx*vx+vy*vy));
            return distance/(2+.035*p.Skating)+.19*(1-direction);
        }
    }

    // Public, sparse anchors only. No ratings, calculated probabilities, seed
    // or live object references in this type (also used by BroadcastData).
    public struct Key322
    {
        [XmlAttribute] public int Ms,X,Y;
        internal Key322(double t,Spot322 point)
        {
            Ms=(int)Math.Round(1000*t);
            X=(int)Math.Round(point.X*100);
            Y=(int)Math.Round(point.Y*100);
        }
        internal Spot322 Point => new Spot322(X*.01,Y*.01);
    }

    public enum Move322 { Hold, Challenge, Retreat, Slide, Post, Low, Stick, Short, Long, Leave, Boards, Stay, Return, Block }
    public sealed partial class GoalieClip322
    {
        [XmlAttribute] public int Frame, Keeper, Contact, Release, Arrival, Back, Shot, Impact;
        [XmlAttribute] public int Player=-1;
        [XmlAttribute] public Move322 Move;
        [XmlAttribute] public bool Lost, Icing, Stopped;
        [XmlElement("G")] public List<Key322> G=new List<Key322>();
        [XmlElement("P")] public List<Key322> P=new List<Key322>();
        internal static void Add(List<Key322> path,double t,Spot322 p)
        {
            if(t>5.0001)
            {
                if(path.Count==0 || path[path.Count-1].Ms>=5000) return;
                var last=path[path.Count-1];
                p=last.Point.To(p,(5000-last.Ms)/(1000*t-last.Ms));
                t=5;
            }
            var key=new Key322(t,p);
            if(path.Count>0 && key.Ms<=path[path.Count-1].Ms)
            {
                if(key.Ms==path[path.Count-1].Ms) path[path.Count-1]=key;
                return;
            }
            path.Add(key);
        }
        internal static Spot322 Sample(List<Key322> path,double ms)
        {
            if(ms<=path[0].Ms) return path[0].Point;
            for(int i=1;i<path.Count;i++)
            {
                var b=path[i];
                if(ms>b.Ms) continue;
                var a=path[i-1];
                return a.Point.To(b.Point,(ms-a.Ms)/(b.Ms-a.Ms));
            }
            return path[path.Count-1].Point;
        }
    }
}
