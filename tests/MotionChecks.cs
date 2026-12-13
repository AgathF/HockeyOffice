using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Security.Cryptography;

namespace HockeyOffice
{
    internal static class MotionChecks
    {
        private static void Test(bool ok,string point)
        {
            if (!ok) throw new InvalidDataException(point);
        }
        private static void Pump(int ms)
        {
            var elapsed=Stopwatch.StartNew();
            do {Application.DoEvents(); Thread.Sleep(2);} while(elapsed.ElapsedMilliseconds<ms);
        }
        private static void CheckBoard(PeriodGame m,int k)
        {
            using (var form=new Form { ShowInTaskbar=false, StartPosition=FormStartPosition.Manual,
                                         Location=new Point(-16000,-16000),ClientSize=new Size(835,565) })
            using (var b=new RinkBoard { Dock=DockStyle.Fill, Mode=1 })
            {
                form.Controls.Add(b);form.Show();
                int draws=0,updates=0;
                b.Paint+=(s,e)=>draws++;
                b.Invalidated+=(s,e)=>updates++;
                foreach(int interval in new [] {1000,500,200,50})
                {
                    b.ShowFrame(m,k,0);
                    Pump(24);
                    draws=0; updates=0;
                    b.ShowFrame(m,k+1,interval);
                    Test(b.InMotion,"moving "+interval);
                    Pump(interval+100);
                    Console.WriteLine("Interval {0} ms, invalidations {1}, visible paints {2}, timer active {3}, frame {4}",interval,updates,draws,b.InMotion,b.Frame);
                    Test(!b.InMotion && b.Frame==k+1 && updates>1,"timing "+interval);
                    using(var sample=new Bitmap(b.Width,b.Height))
                        b.DrawToBitmap(sample,b.ClientRectangle);
                    Test(draws>0,"off-screen rendering "+interval);
                }
                b.ShowFrame(m,k+2,500); Pump(25);
                b.StopMotion(); Pump(50); Test(!b.InMotion,"pause");
                b.ShowFrame(m,k+3,500); b.ShowFrame(m,4,0); Test(!b.InMotion && b.Frame==4,"seek");
                b.ShowFrame(m,k,0); b.Smooth=false; b.ShowFrame(m,k+1,500); Test(!b.InMotion,"disabled");
                b.Mode=2; b.Smooth=true; b.ShowFrame(m,k+2,500); Test(!b.InMotion,"pass history");
                b.Mode=1; b.ShowFrame(m,k+3,500); b.Visible=false; Test(!b.InMotion,"hidden");
                b.ShowFrame(null,0,0);
                form.Close();
            }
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

        [STAThread] public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var career=Career.New(0,42191);
            Func<PeriodGame> game=()=>career.CreateMatch(0,1,new []{ 0,1 },new Player[2],true,7741);
            var m=game(); int intermediate=0;
            while(m.Period<3)
            {
                if(!m.Step(5,true))break;
                if(m.FrameCount>1)
                {
                    var partial=new IceMotion(m,m.FrameCount-1,0.5f);
                    Test(!float.IsNaN(partial.Puck.X),"live");
                }
            }
            var control=game();
            while(control.Period<3 && control.Step(5,true)){}
            Test(m.FrameCount>=720,"complete regulation");
            Test(m.PositionFrames.SequenceEqual(control.PositionFrames) && m.Score.SequenceEqual(control.Score)
                && m.Events.SequenceEqual(control.Events),"simulation drift");
            using(var sha=SHA256.Create())
                Console.WriteLine("Match {0} - {1}, score {2}:{3}, {4} frames, {5} events, SHA-256 {6}",
                    Hockey.Clubs[m.Home],Hockey.Clubs[m.Visitors],m.Score[0],m.Score[1],m.FrameCount,m.Events.Count,
                    BitConverter.ToString(sha.ComputeHash(m.PositionFrames)).Replace("-",""));
            int changes=0,cuts=0;
            for(int j=1;j<m.FrameCount;j++)
            {
                var prev=new IceMotion(m,j-1,1);
                var curr=new IceMotion(m,j,1);
                if(!IceMotion.Continuous(m,j)) {cuts++; continue;}
                for(int n=0;n<10;n++)
                {
                    var pose=new IceMotion(m,j,n/10f);
                    Test(pose.Puck.X>=36 && pose.Puck.X<=642 && pose.Puck.Y>=70 && pose.Puck.Y<=353,"puck bounds");
                    for(int id=0;id<pose.Players.Length;id++)
                    {
                        var item=pose.Players[id];
                        if(item.Visibility==0) continue;
                        if(n==0){Test(item.Point==prev.Players[id].Point,"endpoint");}
                        Test(item.Point.X>=47 && item.Point.X<=631 && item.Point.Y>=81 && item.Point.Y<=342,"rink bounds");
                        if(n==5 && prev.Players[id].Visibility!=curr.Players[id].Visibility)changes++;
                        if(n==5 && item.Point!=prev.Players[id].Point && item.Point!=curr.Players[id].Point)intermediate++;
                        Test(prev.Players[id].Visibility>0 || curr.Players[id].Visibility>0, "missing ID");
                    }
                }
            }
            Test(changes>0 && intermediate>50 && !IceMotion.Continuous(m,240),"coverage");
            int k=FindClip(m);
            Console.WriteLine("Replays: {0} changes, {1} non-static midpoint samples, {2} cuts. Clip {3}",changes,intermediate,cuts,k);
            CheckBoard(m,k);
            Test(control.PositionFrames.SequenceEqual(m.PositionFrames),"frames modified");
            if(args.Length>0) MotionClip.Save(m,k,args[0]);
            Console.WriteLine("PASS V1");
        }
    }
}
