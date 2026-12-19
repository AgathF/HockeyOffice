using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One transition on a single board. Slots refer to this game's Squad, not to
    // positions within a line. No screen sample is ever stored in the career.
    internal sealed class IceMotion
    {
        internal struct Marker
        {
            internal PointF Point;
            internal float Visibility;
        }

        // Coordinates in the same 680 x 476 drawing space as RinkBoard.
        internal readonly Marker[] Players;
        internal PointF Puck;

        private static PointF Read(PeriodGame m, int frame, int i)
        {
            return new PointF(36f + m.FrameValue(frame, i) * 2.525f,
                              70f + m.FrameValue(frame, i + 1) * 2.525f);
        }

        private static Marker[] Snapshot(PeriodGame m, int frame)
        {
            var a = new Marker[m.Squad.Count];
            for (int i = 12; i < PeriodGame.FrameSize; i += 3)
            {
                int id = m.FrameValue(frame, i);
                if (id == 255 || id >= a.Length) continue;
                a[id] = new Marker { Point = Read(m, frame, i+1), Visibility = 1 };
            }
            Separate(a);
            if(m.IceRules322!=League322.Legacy)
            {
                // Visual separation may nudge skaters but never move a goalie
                // through a post. The recorded anchor is authoritative.
                foreach(int i in new[]{27,45})
                {
                    int slot=m.FrameValue(frame,i);
                    if(slot<a.Length && m.Squad[slot].Goalie) a[slot].Point=Read(m,frame,i+1);
                }
                var play=m.PlayAt322(frame);
                if(play!=null && play.Keeper>=0 && play.Keeper<a.Length && play.G.Count>0)
                    a[play.Keeper].Point=GoalieClip322.Pixel(GoalieClip322.Sample(play.G,5000));
            }
            return a;
        }

        private static float Ease(float x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return x*x*(3-2*x);
        }

        private static PointF Mix(PointF a, PointF b, float t)
        {
            return new PointF(a.X + (b.X-a.X)*t, a.Y + (b.Y-a.Y)*t);
        }

        // Shape-preserving Hermite slopes. Zero at reversals, bounded on long
        // changes of pace. Live viewing never reads a future frame.
        private static float Speed(float a, float b)
        {
            return a*b <= 0 ? 0 : (2*a*b)/(a+b);
        }

        private static float Glide(float p, float a, float b, float n, float t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b;
            float d = b-a;
            float v0 = Speed(a-p,d), v1 = Speed(d,n-b);
            return a + d*t*t*(3-2*t) + t*(1-t)*((1-t)*v0-t*v1);
        }

        internal static bool Continuous(PeriodGame m, int frame)
        {
            if (m == null || frame < 1 || frame >= m.FrameCount || frame%240 == 0) return false;
            // A recorded save/goal is continuous up to contact. The restart
            // in the following frame still has the normal cut.
            if(m.PlayAt322(frame)!=null) return true;
            int begin = frame * 5000, end = begin + 5000;
            // Stops may be stamped *inside* the five-second step. A draw at
            // exactly the right edge belongs to the next step. Do not mix it
            // into this one when reading a completed game.
            if (m.Rules != null)
            {
                foreach (var call in m.Rules.Calls)
                {
                    if (call.Time < begin || call.Time > end) continue;
                    switch (call.Kind)
                    {
                        case "loose": case "draw": case "retry":
                            if (call.Time < end) return false;
                            break;
                        case "stop": case "horn": case "award": case "penaltyShot":
                        case "repeat": case "penalty":
                            return false;
                    }
                }
                foreach (var attempt in m.Rules.Attempts)
                    if (!attempt.Series && attempt.Time * 1000 >= begin && attempt.Time * 1000 <= end)
                        return false;
            }
            // Old slots have shots and box visits but no M3 decisions.
            else foreach (var visit in m.BoxVisits)
                if (visit.Start >= frame * 5 && visit.Start <= frame * 5 + 5) return false;
            int second = 5 * (frame + 1);
            for (int j=m.ShotLog.Count-1; j>=0; --j)
            {
                var shot=m.ShotLog[j];
                if (shot.Second < second-5) break;
                if (shot.Second <= second && (shot.Goal || shot.Frozen)) return false;
            }
            return true;
        }

        private static PointF Inside(PointF a, float pad)
        {
            // The four rounded corners have an outer radius of 32 px.
            float x = Math.Max(68,Math.Min(578,a.X)), y = Math.Max(102,Math.Min(321,a.Y));
            float dx=a.X-x, dy=a.Y-y;
            float len=(float)Math.Sqrt(dx*dx+dy*dy);
            if (len <= 32-pad || len == 0) return a;
            float scale=(32-pad)/len;
            return new PointF(x+dx*scale,y+dy*scale);
        }

        private static void Separate(Marker[] Players)
        {
            // Separate markers at the anchors only. Resolving collisions again
            // at every sample would flip two crossing paths in a single paint.
            int[] visible = new int[12];
            int count = 0;
            for (int i=0; i<Players.Length; i++)
                if (Players[i].Visibility > 0) visible[count++]=i;
            for (int pass=0; pass<7; pass++)
            {
                bool touched=false;
                for (int i=0; i<count; i++)
                {
                    int left=visible[i];
                    for (int j=i+1; j<count; j++)
                    {
                        int right=visible[j];
                        var a=Players[left]; var b=Players[right];
                        float dx=b.Point.X-a.Point.X, dy=b.Point.Y-a.Point.Y;
                        float dist2=dx*dx+dy*dy;
                        float gap=24.6f * Math.Min(a.Visibility,b.Visibility);
                        if (dist2>=gap*gap) continue;
                        if (dist2<0.0001f) {dx=0.01f; dy=0; dist2=0.0001f;}
                        float d=(float)Math.Sqrt(dist2);
                        float move=(gap-d)*0.5f/d;
                        Players[left].Point=new PointF(a.Point.X-move*dx,a.Point.Y-move*dy);
                        Players[right].Point=new PointF(b.Point.X+move*dx,b.Point.Y+move*dy);
                        touched=true;
                    }
                }
                for (int i=0;i<count;i++)
                {
                    int slot=visible[i];
                    Players[slot].Point=Inside(Players[slot].Point,12.4f);
                }
                if (!touched && pass>0) break;
            }
        }

        private PointF Stick(PeriodGame m,int frame, Marker[] anchor)
        {
            if(m.IceRules322!=League322.Legacy)
            {
                var clip=m.PlayAt322(frame);
                if(clip!=null && clip.P.Count>0)
                {
                    PointF tip=GoalieClip322.Pixel(GoalieClip322.Sample(clip.P,5000));
                    if(clip.Player>=0 && clip.Arrival>0 && clip.Shot==0 && clip.Move!=Move322.Block)
                    {
                        tip.X+=m.Squad[clip.Player].Side==0?8:-8;
                        tip.Y+=7;
                    }
                    return tip;
                }
                if(m.FrameValue(frame,2)==255) return Read(m,frame,0);
            }
            int id=m.FrameValue(frame,2);
            if (id==255 || id>=anchor.Length || anchor[id].Visibility<=0)
                return Inside(Read(m,frame,0),4);
            // A changing line can hide an outgoing marker before the pass
            // is complete. Its recorded point remains valid throughout.
            var p=Players[id].Point;
            return Inside(new PointF(p.X+9,p.Y+9),4);
        }

        private PointF PuckAt(PeriodGame m,int frame,float t,Marker[] from,Marker[] to)
        {
            PointF end=Stick(m,frame,to);
            if (t>=1) return end;
            PointF start=Stick(m,frame-1,from);
            if (t<=0) return start;
            int owner=m.FrameValue(frame,2);
            if (owner!=255 && owner==m.FrameValue(frame-1,2) && m.PassOutcome(frame)==0 &&
                owner<from.Length && from[owner].Visibility>0 && to[owner].Visibility>0)
                return m.IceRules322==League322.Legacy?end:Mix(start,end,Ease(t/.18f));
            // A completed or intercepted pass travels faster than its carrier.
            // End at the recorded carrier, never at the intended receiver on a turnover.
            if (m.PassOutcome(frame)==0) return Mix(start,end,Ease(t));
            // If possession changed within the step, the recorded passer
            // can differ from the previous anchor. Use the actual release
            // point instead of showing the old carrier making this pass.
            var origin=Read(m,frame,7);
            if (m.FrameValue(frame,4)!=m.FrameValue(frame-1,2))
                start=Mix(start,Inside(origin,4),Ease(t/.18f));
            float f=Ease((t-0.18f)/0.58f);
            int wall=m.PassWall(frame);
            if (wall==0) return Mix(start,end,f);
            var aim=Read(m,frame,9);
            int y=wall==1?0:28;
            double x=PeriodGame.BankPoint((origin.X-36)/10.1,(origin.Y-70)/10.1,
                                         (aim.X-36)/10.1,(aim.Y-70)/10.1,y);
            if (double.IsNaN(x)||double.IsInfinity(x)) return Mix(start,end,f);
            var bank=Inside(new PointF(36+(float)x*10.1f,70+y*10.1f),4);
            return f<0.5f ? Mix(start,bank,2*f) : Mix(bank,end,2*f-1);
        }

        internal IceMotion(PeriodGame m,int frame,float t)
        {
            if (t>=1 || !Continuous(m,frame))
            {
                Players=Snapshot(m,frame);
                Puck=Stick(m,frame,Players);
                m.PlayAt322(frame)?.Show(this,m,5000);
                return;
            }
            if (t<=0)
            {
                Players=Snapshot(m,frame-1);
                Puck=Stick(m,frame-1,Players);
                m.PlayAt322(frame)?.Show(this,m,0);
                return;
            }
            var start=Snapshot(m,frame-1);
            var end=Snapshot(m,frame);
            var prev=Continuous(m,frame-1)?Snapshot(m,frame-2):null;
            var next=m.IceRules322==League322.Legacy && Continuous(m,frame+1)?Snapshot(m,frame+1):null;
            Players=new Marker[start.Length];
            for (int i=0;i<Players.Length;i++)
            {
                if (start[i].Visibility==0 && end[i].Visibility==0) continue;
                if (start[i].Visibility==0 || end[i].Visibility==0)
                {
                    bool enter=start[i].Visibility==0;
                    Players[i]=enter?end[i]:start[i];
                    Players[i].Visibility=enter?Ease((t-0.37f)/0.56f):1-Ease((t-0.07f)/0.56f);
                    continue;
                }
                var a=start[i].Point; var b=end[i].Point;
                var p=prev!=null && prev[i].Visibility>0?prev[i].Point:a;
                var n=next!=null && next[i].Visibility>0?next[i].Point:
                    new PointF(b.X+0.65f*(b.X-a.X),b.Y+0.65f*(b.Y-a.Y));
                Players[i]=new Marker {Visibility=1, Point=Inside(new PointF(
                    Glide(p.X,a.X,b.X,n.X,t),Glide(p.Y,a.Y,b.Y,n.Y,t)),12.4f)};
            }
            Puck=PuckAt(m,frame,t,start,end);
            m.PlayAt322(frame)?.Show(this,m,t*5000);
        }
    }

    // WinForms timers only wake the UI. Keep deadlines in monotonic time:
    // a slow paint, save or GC must not add another delay to every step.
    internal sealed class IceClock
    {
        private readonly Timer timer;
        private readonly Stopwatch time = new Stopwatch();
        private double origin;
        internal int Interval { get; private set; }
        internal double Elapsed { get { return time.Elapsed.TotalMilliseconds - origin; } }

        internal IceClock(Timer timer) { this.timer = timer; }

        internal void Sync(int interval)
        {
            if (!timer.Enabled) time.Stop();
            else if (!time.IsRunning) time.Start();
            if (Interval>0 && Interval != interval)
            {
                double now = time.Elapsed.TotalMilliseconds;
                origin = now - (now-origin) * interval / Interval;
            }
            Interval = interval;
            Schedule();
        }

        internal void Seek()
        {
            time.Reset();
            origin=0;
        }

        private void Schedule()
        {
            timer.Interval = Math.Max(1, (int)Math.Ceiling(Interval-Elapsed));
        }

        internal void Pulse(Action step)
        {
            if (!timer.Enabled) return;
            // Only one simulation step per callback so pause/close still work.
            // Overdue steps skip their paints, never their hockey events.
            if (Elapsed >= Interval)
            {
                origin += Interval;
                step();
            }
            if (timer.Enabled) Schedule();
        }
    }

    internal sealed partial class RinkBoard
    {
        private readonly Timer paintClock = new Timer { Interval=15 };
        private readonly Stopwatch elapsed = new Stopwatch();
        private double offset;
        private int duration;
        private bool smooth = true;

        internal bool Smooth
        {
            get { return smooth; }
            set { smooth=value; if (!value) StopMotion(); }
        }

        internal bool InMotion { get { return paintClock.Enabled; } }
        private float held=-1;
        internal bool PausedMotion => held>=0;
        internal float Fraction
        {
            get { return held>=0 ? held : !InMotion ? 1 : Math.Min(1, (float)((offset+elapsed.Elapsed.TotalMilliseconds)/duration)); }
        }

        private void InitMotion()
        {
            paintClock.Tick += delegate
            {
                if (!Visible || Fraction>=1 || Mode==2 || !Smooth) StopMotion();
                else Invalidate();
            };
            VisibleChanged += delegate { if (!Visible) StopMotion(); };
        }

        internal void StopMotion()
        {
            held=-1;
            paintClock.Stop();
            elapsed.Reset();
            if (!IsDisposed && !Disposing) Invalidate();
        }

        internal void ShowFrame(PeriodGame game,int index,int ms,double elapsedMs=0)
        {
            bool follow = game!=null && game==Game && index==Frame+1;
            bool rescale = game==Game && Frame==index && (InMotion || PausedMotion);
            if(rescale && ms==0 && Smooth && Mode!=2)
            {
                held=Fraction;
                paintClock.Stop(); elapsed.Stop();
                Invalidate(); return;
            }
            float previous=rescale?Fraction:-1;
            held=-1;
            Game=game;
            Frame=index;
            if ((follow || rescale) && Smooth && ms>elapsedMs && ms>0 && Visible &&
                IsHandleCreated && Mode!=2 && IceMotion.Continuous(game,index))
            {
                duration=ms;
                offset=rescale ? ms*previous : Math.Max(0,elapsedMs);
                elapsed.Restart();
                paintClock.Start();
                Invalidate();
            }
            else StopMotion();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            StopMotion();
            base.OnHandleDestroyed(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { paintClock.Dispose(); elapsed.Stop(); }
            base.Dispose(disposing);
        }
    }
}
