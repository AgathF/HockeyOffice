using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace HockeyOffice
{
    internal static class MotionChecks
    {
        private static readonly string[] speeds = { "×5", "×10", "×25", "×100" };
        private static readonly int[] intervals = { 1000, 500, 200, 50 };
        private static int count;
        private static string output;
        private static void Test(bool ok,string point)
        {
            count++;
            if (!ok) throw new InvalidDataException(point);
        }
        private static void Pump(int ms)
        {
            var elapsed=Stopwatch.StartNew();
            do { Application.DoEvents(); Thread.Sleep(1); } while(elapsed.ElapsedMilliseconds<ms);
        }
        private static void Capture(Control view,string name)
        {
            using(var bmp=new Bitmap(view.Width,view.Height))
            {
                view.DrawToBitmap(bmp,new Rectangle(Point.Empty,view.Size));
                bmp.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
            }
        }
        private static void OnIce(PointF p,float radius)
        {
            double x=p.X-Math.Min(578,Math.Max(68,p.X)), y=p.Y-Math.Min(321,Math.Max(102,p.Y));
            Test(x*x+y*y <= Math.Pow(32-radius+.01,2),"rounded ice "+p);
        }
        private static bool Equal(IceMotion a,IceMotion b)
        {
            return a.Puck==b.Puck && a.Players.SequenceEqual(b.Players);
        }

        private static int FindClip(PeriodGame m)
        {
            double top=double.NegativeInfinity;
            int pick=-1;
            for (int k=1;k+9<m.FrameCount;k++)
            {
                var prev=new IceMotion(m,k,1);
                if (prev.Players.Count(p=>p.Visibility>0)<12) continue;
                double score=0;
                int pass=0,steps=0;
                for (int n=1;n<=8;n++)
                {
                    if(!IceMotion.Continuous(m,k+n))break;
                    var pose=new IceMotion(m,k+n,1);
                    if (pose.Players.Count(p=>p.Visibility>0)<12) break;
                    double d=0;
                    for(int i=0;i<pose.Players.Length;i++)
                    {
                        var a=pose.Players[i];var b=prev.Players[i];
                        if(a.Visibility != b.Visibility) {score-=6;continue;}
                        if(a.Visibility==0)continue;
                        double travel=Math.Sqrt(Math.Pow(a.Point.X-b.Point.X,2)+Math.Pow(a.Point.Y-b.Point.Y,2));
                        d+=Math.Min(travel,90)-Math.Max(0,travel-140)*1.5;
                    }
                    if(m.PassOutcome(k+n)!=0)pass++;
                    score-=Math.Abs(d/10-49)*0.45;
                    score+=Math.Min(120,Math.Abs(pose.Puck.X-prev.Puck.X))*0.06;
                    if (Math.Abs(pose.Puck.X-prev.Puck.X)>210)score-=30;
                    prev=pose;steps++;
                }
                score+=Math.Min(pass,4)*2;
                if(steps==8 && score>top){top=score;pick=k;}
            }
            Test(pick>=0,"demo clip");
            return pick;
        }

        private static void PathChecks(PeriodGame m,int pick)
        {
            var bytes=m.PositionFrames;
            int moving=0, changes=0, cuts=0, banks=0, carry=0, interceptions=0;
            for (int k=1;k<m.FrameCount;k++)
            {
                var a=new IceMotion(m,k-1,1);
                var b=new IceMotion(m,k,1);
                if (!IceMotion.Continuous(m,k))
                {
                    Test(Equal(b,new IceMotion(m,k,.4f)),"cut");
                    cuts++; continue;
                }
                Test(Equal(a,new IceMotion(m,k,0)) && Equal(b,new IceMotion(m,k,1.1f)),"exact endpoints");
                if(m.PassOutcome(k)==2 && m.FrameValue(k,2)==m.FrameValue(k,6)) interceptions++;
                if(m.PassWall(k)>0 && m.PassOutcome(k)!=0)
                {
                    var bounce=new IceMotion(m,k,.47f);
                    Test(bounce.Puck.Y<106 || bounce.Puck.Y>316,"bank wall"); banks++;
                }
                for(int n=1;n<10;n++)
                {
                    var pose=new IceMotion(m,k,n/10f);
                    OnIce(pose.Puck,4);
                    for(int id=0;id<pose.Players.Length;id++)
                    {
                        var p=pose.Players[id];
                        if(p.Visibility==0) continue;
                        OnIce(p.Point,12);
                        var left=a.Players[id]; var right=b.Players[id];
                        Test(left.Visibility>0 || right.Visibility>0,"unknown player");
                        if (left.Visibility!=right.Visibility)
                        {
                            Test(p.Point==(left.Visibility>0?left.Point:right.Point),"slot morphed");
                            if(n==5) changes++;
                        }
                        if(n==5 && p.Point!=left.Point && p.Point!=right.Point) moving++;
                        if(m.FrameValue(k,2)==id && m.FrameValue(k-1,2)==id && m.PassOutcome(k)==0 &&
                           left.Visibility>0 && right.Visibility>0)
                        {
                            Test(Math.Abs(pose.Puck.X-p.Point.X)<=9.1 && Math.Abs(pose.Puck.Y-p.Point.Y)<=9.1,"possession");
                            carry++;
                        }
                    }
                }
            }
            Test(!IceMotion.Continuous(m,240) && !IceMotion.Continuous(m,480),"period boundary");
            Test(moving>100 && changes>0 && cuts>0 && carry>0 && banks>0 && interceptions>0,"coverage");
            Test(bytes.SequenceEqual(m.PositionFrames),"frames changed");
            // Compare display pixels at both ends. History has no animated layer.
            using(var bmp=new Bitmap(680,476))
            using(var gr=Graphics.FromImage(bmp))
            {
                Func<int,float,string> pixels=(mode,time)=>
                {
                    gr.Clear(Color.White);
                    RinkBoard.Draw(gr,new Rectangle(0,0,680,476),m,pick+1,mode,time);
                    using(var stream=new MemoryStream())
                    {
                        bmp.Save(stream,ImageFormat.Png);
                        return Convert.ToBase64String(stream.ToArray());
                    }
                };
                Test(pixels(2,.25f)==pixels(2,1),"pass history moved");
                foreach(int mode in new[]{0,1})
                    Test(pixels(mode,.25f)!=pixels(mode,.75f),"unchanged animated bitmap");
            }
            Console.WriteLine("Paths: moves={0}, fading IDs={1}, cuts={2}, possession={3}, banks={4}, interceptions={5}",moving,changes,cuts,carry,banks,interceptions);

            using(var file=new StreamWriter(Path.Combine(output,"coordinates.csv")))
            {
                file.WriteLine("frame;slot;t;playerX;playerY;puckX;puckY");
                bool found=false;
                for(int k=pick+1;k<=pick+8 && !found;k++)
                {
                    var poses=Enumerable.Range(0,5).Select(i=>new IceMotion(m,k,i/4f)).ToArray();
                    for(int id=0;id<m.Squad.Count;id++)
                    {
                        if(poses.Any(p=>p.Players[id].Visibility<1) || poses.Select(p=>p.Puck).Distinct().Count()!=5 ||
                           poses.Select(p=>p.Players[id].Point).Distinct().Count()!=5)continue;
                        for(int i=0;i<5;i++)
                        {
                            var p=poses[i].Players[id].Point;
                            file.WriteLine("{0};{1};{2};{3:F3};{4:F3};{5:F3};{6:F3}",k,id,i/4f,p.X,p.Y,poses[i].Puck.X,poses[i].Puck.Y);
                        }
                        found=true;
                        break;
                    }
                }
                Test(found,"three intermediate positions");
            }
        }

        private static void TurnAndChange(Career career)
        {
            // Isolate a change of direction and a substitution at the same
            // on-ice index, including a sixth skater replacing the goalie.
            var g=Series321.Match(career,0);
            int goalie=g.Squad.FindIndex(p=>p.Goalie), skater=g.Squad.FindIndex(p=>!p.Goalie);
            int extra=g.Squad.FindLastIndex(p=>!p.Goalie && p.Side==g.Squad[goalie].Side);
            var data=Enumerable.Repeat((byte)255,4*48).ToArray();
            for(int i=0;i<4;i++)
            {
                int k=i*48;
                data[k+2]=(byte)skater; data[k+3]=0; data[k+12]=(byte)skater;
                data[k+13]=new byte[]{60,100,140,100}[i]; data[k+14]=48;
                data[k+27]=(byte)(i<2?goalie:extra);
                data[k+28]=(byte)(i<2?12:205); data[k+29]=56;
            }
            g.PositionFrames=data;
            Func<float,float> x=t=>new IceMotion(g,2,t).Players[skater].Point.X;
            Test(x(1)-x(.9f)<x(.6f)-x(.5f) && x(.9f)<x(1) && new IceMotion(g,3,.1f).Players[skater].Point.X<x(1),"braking and turn");
            var mid=new IceMotion(g,2,.5f);
            Test(mid.Players[goalie].Point.X<90 && mid.Players[extra].Point.X>500 &&
                 mid.Players[extra].Visibility>0 && mid.Players[goalie].Visibility>0 &&
                 new IceMotion(g,2,1).Players[goalie].Visibility==0,"empty net");
        }

        private static void Stops(Career c)
        {
            var kinds=new HashSet<string>();
            int attempts=0,series=0;
            using(var bmp=new Bitmap(680,476))
            using(var canvas=Graphics.FromImage(bmp))
            foreach(int i in new[]{5,39,0,1,7})
            {
                var g=Series321.Match(c,i);
                while(g.NextPeriod()) {}
                foreach(var e in g.Rules.Calls)
                {
                    bool draw=e.Kind=="draw" || e.Kind=="loose" || e.Kind=="retry";
                    if(!draw && !new[]{"stop","horn","penalty","award"}.Contains(e.Kind))continue;
                    int k=draw?e.Time/5000:Math.Max(0,(e.Time-1)/5000);
                    if(k>=g.FrameCount)continue;
                    Test(!IceMotion.Continuous(g,k),"sliding through "+e.Kind+" "+e.Time);
                    kinds.Add(e.Kind);
                    if(e.Text!=null) foreach(string what in new[]{"проброс","вне игры","гол"})
                        if(e.Text.Contains(what))kinds.Add(what);
                }
                foreach(var shot in g.ShotLog.Where(s=>s.Goal || s.Frozen))
                    Test(!IceMotion.Continuous(g,shot.Second/5-1),"goal or frozen");
                foreach(var a in g.Rules.Attempts.Where(a=>!a.Series))
                {
                    int k=a.Time/5-1;
                    Test(!IceMotion.Continuous(g,k),"penalty attempt");
                    RinkBoard.Draw(canvas,new Rectangle(0,0,680,476),g,k,1,.5f);
                    attempts++;
                }
                for(int k=g.FrameCount;k<g.Playback321;k++)
                {
                    Test(!IceMotion.Continuous(g,k),"shootout slide");
                    RinkBoard.Draw(canvas,new Rectangle(0,0,680,476),g,k,0,.5f);
                    series++;
                }
            }
            Console.WriteLine("M3: "+string.Join(", ",kinds)+" penalties="+attempts+" series cards="+series);
            Test(attempts>0 && series>0 && new[]{"stop","horn","draw","проброс","вне игры","гол","penalty"}.All(kinds.Contains),"M3 scenes");
        }
        private static MotionReplay Replay(PeriodGame game,int first)
        {
            var f=new MotionReplay(game,speeds,intervals);
            f.Controls.OfType<TrackBar>().Single().Value=first;
            return f;
        }
        private static void ReplayControls(PeriodGame game,int first)
        {
            for(int run=0;run<2;run++)
            using(var f=Replay(game,first))
            {
                f.StartPosition=FormStartPosition.Manual;
                f.Location=new Point(-16000,-16000);
                f.ShowInTaskbar=false;
                f.Show(); Pump(30);
                var board=f.Controls.OfType<RinkBoard>().Single();
                var bar=f.Controls.OfType<FlowLayoutPanel>().Single();
                var play=bar.Controls.OfType<Button>().First();
                var view=bar.Controls.OfType<ComboBox>().First();
                var speed=bar.Controls.OfType<ComboBox>().Last();
                var smooth=bar.Controls.OfType<CheckBox>().Single();
                var seek=f.Controls.OfType<TrackBar>().Single();
                Test(board.Smooth && !board.InMotion && board.Frame==first,"reopen");
                foreach(int mode in new[]{1,0,2})
                {
                    seek.Value=first;
                    view.SelectedIndex=mode;
                    play.PerformClick(); Pump(65);
                    Test(board.InMotion==(mode!=2) && smooth.Enabled==(mode!=2),"replay mode "+mode);
                    play.PerformClick();
                    Test(!board.InMotion && board.Fraction==1,"pause");
                }
                view.SelectedIndex=1;
                seek.Value=first;
                play.PerformClick(); Pump(80);
                float t=board.Fraction;
                speed.SelectedIndex=1;
                Test(t>.02 && t<.7 && Math.Abs(board.Fraction-t)<.1,"rate change");
                seek.Value++;
                Test(board.Frame==first+2 && !board.InMotion,"single step seek");
                play.PerformClick();
                smooth.Checked=false;
                Test(!board.InMotion,"off");
                smooth.Checked=true;
                seek.Value=first;
                play.PerformClick();
                Test(board.InMotion,"restart");
                f.Hide(); Pump(40);
                Test(!board.InMotion,"hide");
                f.Show(); seek.Value=first;
                f.ClientSize=new Size(640,450); Pump(30);
                Test(bar.Controls.Cast<Control>().All(x=>bar.ClientRectangle.Contains(x.Bounds)),"narrow replay");
                speed.SelectedIndex=0;
                Capture(f,"replay");
                play.PerformClick();
                f.Close();
                Test(board.IsDisposed && !board.InMotion,"close");
            }
        }

        private static void Live(Career c, PeriodGame saved)
        {
            var live=c.CreateMatch(0,1,new[]{0,1},new Player[2],true,7741);
            using(var timer=new Timer())
            using(var form=new Form{StartPosition=FormStartPosition.Manual,Location=new Point(-16000,-16000),ShowInTaskbar=false})
            using(var ice=new MatchIceView(c){Dock=DockStyle.Fill})
            {
                c.HideTacticalBoard=false;
                c.BoardFirst=true;
                form.Controls.Add(ice);
                form.Show(); Pump(30);
                var board=ice.Controls.OfType<RinkBoard>().Single();
                var show=ice.Controls.OfType<CheckBox>().First(x=>x.Text!="Плавно");
                var smooth=ice.Controls.OfType<CheckBox>().Single(x=>x.Text=="Плавно");
                var pace=new IceClock(timer);
                ice.ShowShift(live);
                Test(!board.InMotion && board.Game.FrameCount==0,"no frames");
                Capture(board,"empty");
                timer.Start(); pace.Sync(1000);
                do { live.Step(5,true); ice.ShowShift(live,pace); } while(!board.InMotion && live.FrameCount<20);
                Test(board.InMotion,"live");
                // Even without another simulation tick the paint timer must end.
                board.ShowFrame(live,board.Frame,50);
                Pump(130);
                Test(!board.InMotion && board.Fraction==1,"timer stops at anchor");
                board.ShowFrame(live,board.Frame-1,0);
                board.ShowFrame(live,board.Frame+1,1000);
                Test(board.InMotion,"follow after seek");
                show.Checked=false;
                Test(!board.InMotion && !board.Visible,"hidden live");
                live.Step(5,true); ice.ShowShift(live,pace); show.Checked=true;
                Test(board.Frame==live.FrameCount-1 && !board.InMotion,"show current");
                timer.Stop(); ice.ShowShift(live);
                board.ShowFrame(saved,board.Frame+1,1000);
                Test(!board.InMotion,"new game");
                ice.ShowShift(live);
                foreach(int scale in new[]{100,125,150})
                {
                    using(var font=new Font("Segoe UI",scale/10f))
                    {
                        ice.Font=font;
                        foreach(int width in new[]{330,805})
                        {
                            form.ClientSize=new Size(width,720); ice.Arrange(); Pump(30);
                            Test(!show.Bounds.IntersectsWith(smooth.Bounds) && smooth.Right<=width && smooth.Bottom<=board.Top,"checkbox layout "+scale);
                            Capture(ice,"live-"+width+"-"+scale);
                        }
                    }
                }
                form.Close();
            }
        }

        private static void Performance(PeriodGame g,int first)
        {
            using(var results=new StreamWriter(Path.Combine(output,"timing.csv")))
            using(var bmp=new Bitmap(680,476))
            using(var canvas=Graphics.FromImage(bmp))
            using(var process=Process.GetCurrentProcess())
            {
                var bounds=new Rectangle(0,0,680,476);
                var costs=new List<double>();
                var sw=new Stopwatch();
                for(int n=-15;n<300;n++)
                {
                    sw.Restart();
                    RinkBoard.Draw(canvas,bounds,g,first+1+Math.Max(0,n)%8,1,(n+15)%60/60f);
                    if(n>=0)costs.Add(sw.Elapsed.TotalMilliseconds);
                }
                costs.Sort();
                Console.WriteLine("Offscreen Draw 680x476 n=300 median={0:F2}ms p95={1:F2}ms max={2:F2}ms",costs[149],costs[284],costs.Last());
                results.WriteLine("speed;busy;steps;expectedMs;actualMs;delayMs;maxLateMs;samples;cpuOneCorePct");
                for(int load=0;load<=1;load++)
                for(int i=0;i<4;i++)
                using(var f=Replay(g,first))
                {
                    f.StartPosition=FormStartPosition.Manual; f.Location=new Point(-16000,-16000);
                    f.ShowInTaskbar=false;
                    f.Show(); Pump(20);
                    var board=f.Controls.OfType<RinkBoard>().Single();
                    var bar=f.Controls.OfType<FlowLayoutPanel>().Single();
                    bar.Controls.OfType<ComboBox>().Last().SelectedIndex=i;
                    var play=bar.Controls.OfType<Button>().First();
                    var seek=f.Controls.OfType<TrackBar>().Single();
                    int steps=Math.Min(7,Math.Max(2,1200/intervals[i])), paints=0;
                    bool requested=false;
                    board.Invalidated+=delegate { requested=true; };
                    double maxLate=0, start=0, finish=0;
                    var watch=new Stopwatch();
                    seek.ValueChanged+=delegate
                    {
                        if(seek.Value==first+1) start=watch.Elapsed.TotalMilliseconds;
                        finish=watch.Elapsed.TotalMilliseconds;
                        maxLate=Math.Max(maxLate,finish-start-(seek.Value-first-1)*intervals[i]);
                    };
                    var cpu=process.TotalProcessorTime;
                    watch.Start();
                    play.PerformClick();
                    bool stalled=false;
                    while(seek.Value<first+steps+1 && watch.ElapsedMilliseconds<steps*intervals[i]+2000)
                    {
                        Application.DoEvents();
                        if(requested)
                        {
                            requested=false;
                            RinkBoard.Draw(canvas,bounds,g,board.Frame,1,board.Fraction);
                            paints++;
                        }
                        if(load==1 && !stalled && watch.ElapsedMilliseconds>=intervals[i]*.80)
                        {
                            sw.Restart();
                            while(sw.ElapsedMilliseconds<90)Thread.SpinWait(2000);
                            stalled=true;
                        }
                        Thread.Sleep(1);
                    }
                    watch.Stop();
                    double total=finish-start, expected=steps*intervals[i];
                    results.WriteLine("{0};{1};{2};{3};{4:F2};{5:F2};{6:F2};{7};{8:F1}",speeds[i],load,steps,expected,total,total-expected,maxLate,paints,
                        (process.TotalProcessorTime-cpu).TotalMilliseconds/watch.Elapsed.TotalMilliseconds*100);
                    results.Flush();
                    Test(paints>steps && Math.Abs(total-expected)<220 && seek.Value==first+steps+1,"step timing "+i);
                    play.PerformClick(); f.Close();
                }
            }
        }

        private static void Legacy(string path)
        {
            var career=Saves.Read(path);
            int day=career.Day;
            var old=career.Games.First(m=>!m.SummaryOnly && m.FrameCount>0);
            var original=old.PositionFrames;
            int k=Enumerable.Range(1,old.FrameCount-1).First(i=>IceMotion.Continuous(old,i));
            using(var bmp=new Bitmap(680,476))
            using(var canvas=Graphics.FromImage(bmp))
                RinkBoard.Draw(canvas,new Rectangle(0,0,680,476),old,k,0,.4f);
            Test(old.Rules==null && old.PositionFrames.SequenceEqual(original),"legacy");
            career.Advance();
            string slot=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            Saves.Write(career,slot);
            Test(Saves.Read(slot).Day==day+1,"next day");
            Console.WriteLine("Legacy game day "+day+" -> "+(day+1)+", no new calls");
        }

        [STAThread] public static void Main(string[] args)
        {
            try
            {
                var home=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Motion-"+Guid.NewGuid().ToString("N"))).FullName;
                foreach(string key in new[]{"TEMP","TMP","HOCKEY_HOME"}) Environment.SetEnvironmentVariable(key,home);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                var c=Career.New(0,42191);
                var g=c.CreateMatch(0,1,new[]{0,1},new Player[2],true,7741);
                while(g.Step(5,true)) {}
                int first=FindClip(g);
                Console.WriteLine("{0} - {1}, {2}:{3}, first={4}, {5} - {6}",Hockey.Clubs[g.Home],Hockey.Clubs[g.Visitors],
                    g.Score[0],g.Score[1],first,MatchPlayer.Clock((first+1)*5),MatchPlayer.Clock((first+9)*5));
                if(args.Length>0 && args[0]=="--demo")
                {
                    using(var demo=Replay(g,first))
                    {
                        demo.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<ComboBox>().First().SelectedIndex=0;
                        Application.Run(demo);
                    }
                    return;
                }
                output=Directory.CreateDirectory(args.Length==0?"motion":args[0]).FullName;
                PathChecks(g,first);
                TurnAndChange(c);
                Stops(c);
                ReplayControls(g,first);
                Live(c,g);
                if(args.Contains("--office"))
                {
                    using(var office=new Office(i=>Path.Combine(home,"club-"+i+".xml")))
                    {
                        office.Show(); Pump(60);
                        office.ExerciseMotion(output);
                        office.Close();
                    }
                }
                Performance(g,first);
                if(args.Length>1 && args[1]!="-")Legacy(args[1]);
                if(args.Contains("--gif"))MotionClip.Save(g,first,Path.Combine(output,"Motion-0.41.7.gif"));
                Console.WriteLine("PASS Motion checks="+count);
            }
            catch(Exception e) { Console.WriteLine(e); Environment.ExitCode=1; }
        }
    }

    internal partial class Office
    {
        internal void ExerciseMotion(string path)
        {
            game.HideTacticalBoard=false;
            game.BoardFirst=true;
            Action<Form,bool> watch=(f,official)=>
            {
                Application.DoEvents();
                var board=Descend(f).OfType<RinkBoard>().Single();
                var speed=Descend(f).OfType<ComboBox>().Single(x=>x.Items.Contains("×100"));
                var play=Descend(f).OfType<Button>().Single(x=>x.Text.StartsWith(official?"Смотреть период":"Сыграть период"));
                var toggle=Descend(f).OfType<CheckBox>().Single(x=>x.Text=="Плавно");
                if(!toggle.Checked || !board.Smooth)throw new Exception("live smooth default");
                speed.SelectedIndex=2;
                play.PerformClick();
                var watchTime=Stopwatch.StartNew();
                while((board.Frame<2 || !board.InMotion) && watchTime.ElapsedMilliseconds<4000)
                {
                    Application.DoEvents();
                    var resume=Descend(f).OfType<Button>().FirstOrDefault(b=>b.Visible && b.Text=="Продолжить");
                    if(resume!=null)resume.PerformClick();
                    Thread.Sleep(2);
                }
                if (!board.InMotion || play.Text!="Пауза")throw new Exception("missing live motion");
                speed.SelectedIndex=0;
                Application.DoEvents();
                if(!board.InMotion)throw new Exception("lost motion at speed change");
                foreach(int rate in new[]{0,1,2,3})
                {
                    speed.SelectedIndex=rate;
                    int start=board.Frame;
                    watchTime.Restart();
                    while(board.Frame<=start && watchTime.ElapsedMilliseconds<3000)
                    {
                        Application.DoEvents();
                        Thread.Sleep(2);
                    }
                    if(board.Frame<=start)throw new Exception("no advance at "+speed.Text);
                }
                speed.SelectedIndex=0;
                Console.WriteLine("PASS live "+(official?"official":"trial")+" default smooth, x5/x10/x25/x100");
                using(var bitmap=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new Rectangle(Point.Empty,f.Size));
                    bitmap.Save(Path.Combine(path,official?"official.png":"trial.png"));
                }
                play.PerformClick();
                int at=board.Frame;
                if (board.InMotion)throw new Exception("pause");
                Descend(f).OfType<Button>().Single(b=>b.Text=="Площадка · повтор").PerformClick();
                Application.DoEvents();
                var replay=Desks.OfType<MotionReplay>().Single();
                if (replay.Controls.OfType<RinkBoard>().Single().Frame!=at)throw new Exception("wrong seek from live");
                replay.Close();
                f.Close();
                Application.DoEvents();
            };
            var job=ViewOfficial(this,ignored=> {
                var m=game.CreateMatch(0,1,new[]{0,1},new Player[2],true,7741);
                m.Stage=1;
                return m;
            });
            watch(busyDesk,true);
            if(!job.IsCompleted || job.Result.Period!=3)throw new Exception("official finish");
            FinishBusyDesk();
            OpenMatch(true);
            watch(Desks.Last(),false);
            var summary=new PeriodGame { Home=0,Away=1,Day=0,Period=3,SummaryOnly=true,Score=new[]{2,1} };
            OpenRink(this,summary);
            var window=Desks.Last();
            if(window.Name!="SeasonMatchSummary" || Descend(window).OfType<RinkBoard>().Any())
                throw new Exception("summary unexpectedly draws a rink");
            window.Close();
            Console.WriteLine("PASS Office official, trial, rate, pause, replay and compact summary");
        }
    }
}
