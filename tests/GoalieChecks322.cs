using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using static HockeyOffice.TacticalSmoke42;

namespace HockeyOffice
{
    internal static class GoalieChecks322
    {
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                string dir=Directory.CreateDirectory(Path.GetFullPath(args.Length>0?args[0]:"artifacts/g322")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N"))).FullName);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                PeriodGame.Check322(dir,args.Contains("--capture"));
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }

        internal static void Capture(string dir,PeriodGame game,string name)
        {
            var gif=new GifBitmapEncoder();
            using(var sheet=new Bitmap(1080,642))
            using(var grid=Graphics.FromImage(sheet))
            {
                grid.Clear(Color.White);
                int[] instants={500,1450,1900,2250,2670,3050,3420,3900};
                for(int n=0;n<=100;n++)
                using(var bitmap=new Bitmap(960,480,PixelFormat.Format24bppRgb))
                {
                    using(var g=Graphics.FromImage(bitmap))
                    {
                        g.Clear(Color.FromArgb(248,250,251));
                        GoalieDemo322.Render(g,new Rectangle(0,0,bitmap.Width,bitmap.Height),game,n*50);
                    }
                    int i=Array.IndexOf(instants.Select(x=>(int)Math.Round(x/50.0)).ToArray(),n);
                    if(i>=0)
                    {
                        grid.DrawImage(bitmap,new Rectangle(i%4*270,i/4*321,268,320),
                            new Rectangle(672,25,275,330),GraphicsUnit.Pixel);
                    }
                    using(var file=new MemoryStream())
                    {
                        bitmap.Save(file,ImageFormat.Png);
                        file.Position=0;
                        var image=BitmapFrame.Create(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                        gif.Frames.Add(BitmapFrame.Create(image,null,null,null));
                    }
                }
                sheet.Save(Path.Combine(dir,name+".png"),ImageFormat.Png);
            }
            // Framework WIC can silently omit frame delays when encoding PNG
            // frames. Write explicit timing and loop records around its LZW data.
            using(var raw=new MemoryStream())
            using(var file=File.Create(Path.Combine(dir,name+".gif")))
            {
                gif.Save(raw);
                var a=raw.ToArray();
                int start=13+((a[10]&128)==0?0:6<<(a[10]&7));
                file.Write(a,0,start);
                var loop=new byte[]{33,255,11,78,69,84,83,67,65,80,69,50,46,48,3,1,0,0,0};
                file.Write(loop,0,loop.Length);
                int count=0;
                while(a[start]!=59)
                {
                    bool frame=a[start]==44;
                    if(!frame && a[start]!=33) throw new InvalidDataException("GIF block");
                    int next=start+(frame?10:2);
                    if(frame)
                    {
                        byte flags=a[start+9];
                        if((flags&128)!=0) next+=6<<(flags&7);
                        next++;
                    }
                    while(a[next]!=0) next+=1+a[next];
                    next++;
                    if(frame)
                    {
                        var delay=new byte[]{33,249,4,4,(byte)(count==100?100:5),0,0,0};
                        file.Write(delay,0,delay.Length);
                        file.Write(a,start,next-start);
                        count++;
                    }
                    start=next;
                }
                file.WriteByte(59);
                Check(count==101,"101 timed frames "+name);
            }
        }

        internal static void Pause(PeriodGame game)
        {
            using(var f=new Form{Size=new Size(810,590)})
            using(var b=new RinkBoard { Mode=1,Dock=DockStyle.Fill })
            {
                f.Controls.Add(b); f.Show(); Application.DoEvents();
                b.ShowFrame(game,0,0); b.ShowFrame(game,1,1000,310);
                Thread.Sleep(20); Application.DoEvents();
                b.ShowFrame(game,1,0); float pause=b.Fraction;
                Thread.Sleep(30); Application.DoEvents();
                Check(pause>.30 && pause<.8 && b.Fraction==pause && !b.InMotion,"pause preserves play time");
                b.ShowFrame(game,1,500,0);
                Check(b.InMotion && Math.Abs(b.Fraction-pause)<.04,"resume and change rate");
                b.ShowFrame(game,1,200,0); b.ShowFrame(game,1,50,0);
                Check(b.Fraction>=pause && b.Fraction<.97,"accelerated playback x25/x100");
                b.ShowFrame(game,0,0);
                Check(!b.InMotion && b.Fraction==1,"seek cuts transition");
                f.Close();
            }
            using(var f=new GoalieDemo322())
            {
                f.Show(); Application.DoEvents();
                foreach(int w in new[]{795,1080})
                {
                    f.ClientSize=new Size(w,w/2+68); Application.DoEvents();
                    using(var image=new Bitmap(f.Width,f.Height)) f.DrawToBitmap(image,new Rectangle(0,0,f.Width,f.Height));
                }
                f.Close();
            }
        }
    }

    public partial class PeriodGame
    {
        private static void Skill322(PeriodGame game,string key,int value)
        {
            var k=game.Squad[game.FrameValue(0,27)];
            var f=game.Live418.Single(x=>x.Id==k.Id);
            int i=Skills31.Goalies.Single(x=>x.Key==key).Index;
            f.Prior&=~(1L<<i);
            f.Points[i]=(byte)value;
            new EpisodeModel32(game);
        }

        private static double Delta322(PointF a,PointF b)
        {
            return Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Y-b.Y)*(a.Y-b.Y))/10.1;
        }

        private static void VerifyClip322(Career career,PeriodGame g,GoalieClip322 clip)
        {
            var saved=Saves.ReadOfficial41(Saves.PackOfficial41(g));
            var before=g.PositionFrames;
            if(!before.SequenceEqual(saved.PositionFrames)) throw new Exception("48-byte replay");
            saved.Period=3; // mark the isolated two-anchor fixture available to the public replay endpoint
            career.Games.Add(saved);
            var view=Projection.Replay(career,Projection.GameId(saved));
            career.Games.Remove(saved);
            string json=Wire.Json().Serialize(view);
            if(json.Contains("Live418") || json.Contains("Points") || json.Contains("g_stick") ||
                json.Contains("Seed") || json.Contains("Returning322")) throw new Exception("private field");
            var remote=Wire.Json().Deserialize<BroadcastData>(json).ForBoard();
            var ice=g.IceFor322(g.Squad[clip.Keeper].Side);
            IceMotion prev=null;
            double top=0, fastest=0;
            for(int j=0;j<=250;j++)
            {
                float t=j/250f;
                var live=new IceMotion(g,1,t);
                var a=live.Players[clip.Keeper].Point;
                foreach(var copy in new[]{saved,remote})
                {
                    var r=new IceMotion(copy,1,t);
                    if(live.Puck!=r.Puck || a!=r.Players[clip.Keeper].Point)
                        throw new Exception("replay "+clip.Move+" "+j);
                }
                if(prev!=null)
                {
                    top=Math.Max(top,Delta322(prev.Players[clip.Keeper].Point,a));
                    fastest=Math.Max(fastest,Delta322(prev.Puck,live.Puck));
                    if(ice.Hits(GoalieClip322.Sample(clip.G,(j-1)*20),GoalieClip322.Sample(clip.G,j*20)))
                        throw new Exception("cage crossing");
                }
                prev=live;
            }
            if(top>.115 || fastest>1.10) throw new Exception("jump "+clip.Move+" "+top+" / "+fastest);
            if(!before.SequenceEqual(g.PositionFrames)) throw new Exception("render mutated replay");
            Console.WriteLine("  {0} seed {1} · max m/20ms {2:F3} goalie, {3:F3} puck · {4}/{5}/{6}/{7}/{8} ms",
                clip.Move,g.Seed,top,fastest,clip.Contact,clip.Release,clip.Arrival,clip.Shot,clip.Back);
        }

        internal static void Check322(string dir,bool capture)
        {
            var career=Career.New(0,42191);
            Func<int,PeriodGame> setup=i=>GoalieDemo322.Setup(career,i);
            var games=new List<PeriodGame>();
            for(int i=0;i<6;i++)
            {
                var g=setup(i);
                int before=g.ControlSeconds.Sum()+g.LooseSeconds;
                var restored=Saves.ReadOfficial41(Saves.PackOfficial41(g));
                var bytes=restored.PositionFrames;
                g.Step(5); restored.Step(5);
                var c=g.PlayAt322(1);
                Check(c!=null && g.Elapsed==10 && g.FrameCount==2 && before+5==g.ControlSeconds.Sum()+g.LooseSeconds &&
                    g.ShotLog.Count==g.Squad.Sum(x=>x.Shots) && g.ShotLog.Count==g.Squad.Where(x=>x.Goalie).Sum(x=>x.Saves+x.Against) &&
                    g.PositionFrames.SequenceEqual(restored.PositionFrames) && g.Carrier==restored.Carrier &&
                    Wire.Json().Serialize(g.Plays322)==Wire.Json().Serialize(restored.Plays322),"clock, stats, restore #"+i);
                VerifyClip322(career,g,c);
                games.Add(g);
            }
            var pass=games[0]; var pc=pass.PlayAt322(1);
            Check(pc.Move==Move322.Short && pc.Contact<pc.Release && pc.Release<pc.Arrival && pc.Arrival<pc.Back &&
                pass.Owner==0 && pass.Carrier==pass.passTo.Id && pass.LastPass==pass.passFrom.Id &&
                pass.passFrom.Goalie && pass.PassAttempts[0]==1 && pass.CompletedPasses[0]==1 && !pass.EmptyNet[0],"single first pass, owner, return");
            pass.CreditPasses(pass.Squad.Where(p=>p.Side==0 && !p.Goalie).ToArray(),pass.passTo);
            Check(pass.passFrom.Assists==1,"keeper assist");
            var lost=games[1]; var lc=lost.PlayAt322(1);
            Check(lc.Lost && lc.Arrival<lc.Shot && lc.Shot<lc.Back && lost.ShotLog.Count==1 &&
                lost.ShotLog[0].Keeper==lost.passFrom.Id && !lost.ShotLog[0].Empty && lost.passCut.Takeaways==1 &&
                lost.CompletedPasses[0]==0 && lost.LastPass==null && lost.passFrom.Saves+lost.passFrom.Against==1 &&
                lost.Rules.SignalTime==5000+lc.Impact && lost.ShotLog[0].Chance==lost.Episodes32.Forecasts[lost.ShotLog[0]].Adjusted,"interception and early shot, one attempt, one outcome");
            Check(games[2].PlayAt322(1).Move==Move322.Stay && games[2].PassAttempts[0]==0,"pressure refusal");
            Check(games[3].PlayAt322(1).Move==Move322.Challenge && games[3].ShotLog.Count==1,"breakaway");
            var cut=games[4];
            Check(cut.PlayAt322(1).Move==Move322.Stick && cut.passCut.Goalie && cut.passCut.Takeaways==1 &&
                cut.Owner<0 && cut.ShotLog.Count==0 && cut.Squad.Sum(p=>p.ShotBlocks322+p.Saves)==0,"stick interception excludes shot and block");
            Check(games[5].PlayAt322(1).Move==Move322.Slide && games[5].ShotLog.Single().CrossIce,"lateral attack");

            foreach(string key in new[]{"g_behind_net","g_stick"})
            {
                var lo=setup(0); var hi=setup(0);
                Skill322(lo,key,58); Skill322(hi,key,93);
                lo.Step(5); hi.Step(5);
                var l=lo.PlayAt322(1); var h=hi.PlayAt322(1);
                Console.WriteLine("{0} 58->93: contact {1}->{2} ms, handle {3}->{4} ms, chance {5:P2}->{6:P2}",
                    key,l.Contact,h.Contact,l.Release-l.Contact,h.Release-h.Contact,lo.passChance,hi.passChance);
                Check(key=="g_stick"?l.Contact==h.Contact && h.Release-h.Contact<l.Release-l.Contact && hi.passChance>lo.passChance :
                    l.Contact>h.Contact && Math.Abs(lo.passChance-hi.passChance)<.0001,"separate skills "+key);
            }
            More322(setup,career,dir);
            Full322(career);
            GoalieChecks322.Pause(pass);
            if(capture)
            {
                GoalieChecks322.Capture(dir,pass,"G322-Pass");
                GoalieChecks322.Capture(dir,lost,"G322-Turnover");
            }
        }
    }
}

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        private static void Full322(Career career)
        {
            Func<PeriodGame> create=()=>career.CreateMatch(career.Club,Hockey.DefaultOpponent(career.Club),
                new[]{career.Style,2},new Player[2],true,4331);
            var fast=create(); var live=create();
            var timer=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<3;i++) fast.Step(1200);
            timer.Stop();
            while(live.Period<3) live.Step(5,true);
            var tapeA=fast.PositionFrames; var tapeB=live.PositionFrames;
            int first=Enumerable.Range(0,Math.Min(tapeA.Length,tapeB.Length)).FirstOrDefault(n=>tapeA[n]!=tapeB[n]);
            Console.WriteLine("fast / live: {0}/{1} frames, {2}/{3} clips, first different byte {4}, time {5}s",
                fast.FrameCount,live.FrameCount,fast.Plays322.Count,live.Plays322.Count,first,first/48*5);
            Check(fast.Score.SequenceEqual(live.Score) && fast.PositionFrames.SequenceEqual(live.PositionFrames) &&
                Wire.Json().Serialize(fast.Plays322)==Wire.Json().Serialize(live.Plays322) &&
                fast.ShotLog.Select(p=>p.Chance).SequenceEqual(live.ShotLog.Select(p=>p.Chance)),
                "single seed fast vs five-second playback");
            Check(fast.ControlSeconds.Sum()+fast.LooseSeconds==fast.FrameCount*5 &&
                fast.ShotLog.Count==fast.Squad.Sum(p=>p.Shots) &&
                fast.Plays322.Select(x=>x.Frame).Distinct().Count()==fast.Plays322.Count &&
                fast.Plays322.All(c=>c.Frame<fast.FrameCount && c.G.Count<20 && c.P.Count<15),
                "one clock, shot ledger and sparse anchors");
            var log=fast.Plays322;
            Console.WriteLine("full seed 4331: {0} ms, frames {1}, plays {2}, outlets {3}, behind {4}, screen {5}, blocks {6}, sheet {7} bytes",
                timer.ElapsedMilliseconds,fast.FrameCount,log.Count,log.Count(c=>c.Contact>0 && c.Move!=Move322.Stick),
                log.Count(c=>c.G.Any(z=>fast.IceFor322(fast.Squad[c.Keeper].Side).D(z.Point)<0)),
                fast.ShotLog.Count(s=>s.ScreenBy42!=null),fast.Squad.Sum(p=>p.ShotBlocks322),Saves.PackOfficial41(fast).Length);
            foreach(var c in log)
            {
                var ice=fast.IceFor322(fast.Squad[c.Keeper].Side);
                for(int j=1;j<c.G.Count;j++)
                    if(ice.Hits(c.G[j-1].Point,c.G[j].Point)) throw new Exception("in-game keeper crosses net "+c.Frame);
                for(int j=1;j<c.P.Count;j++)
                    if(ice.Hits(c.P[j-1].Point,c.P[j].Point))
                    {
                        Console.WriteLine("crossing {0} {1} {2} {3} [{4}]",c.Frame,c.Move,fast.PassOutcome(c.Frame),fast.PassWall(c.Frame),string.Join(" / ",c.P.Select(p=>p.Ms+" "+p.X+","+p.Y)));
                        throw new Exception("in-game puck crosses net "+c.Frame+" "+c.Move+" "+
                        c.P[j-1].X+","+c.P[j-1].Y+" to "+c.P[j].X+","+c.P[j].Y);
                    }
            }
            Check(log.Any(c=>c.Contact>0 && c.Move!=Move322.Stick),"organic retrieval and legal paths");
            var compact=CompactYear.Summarize(fast);
            Check(compact.SummaryOnly && compact.FrameCount==0 && compact.Plays322==null,"summary discards anchors");
        }

        private static void More322(Func<int,PeriodGame> setup,Career career,string dir)
        {
            foreach(var league in new[]{League322.Khl,League322.Vhl,League322.Nhl})
            for(int s=0;s<2;s++)
            {
                var ice=new Ice322(league,s);
                var a=ice.At(.65,-.4);var target=ice.At(-1.9,1.8);
                var path=ice.Around(a,target);
                double half=league==League322.Nhl?11*.3048:3.40;
                Check(ice.Legal(ice.At(-.02,half-.01)) && !ice.Legal(ice.At(-.02,half+.02)) &&
                    ice.Legal(ice.At(-2.8,4.0)) && !ice.Legal(ice.At(-2.8,4.4)) &&
                    Math.Abs(ice.Angle(ice.At(6,6))-Math.PI/4)<.00001 && path.Length>2 &&
                    Enumerable.Range(1,path.Length-1).All(i=>!ice.Hits(path[i-1],path[i],.28)),
                    league+" end "+s+" geometry");
            }
            var boards=setup(0);
            var active=new MatchPlayer[2][];
            for(int i=0;i<2;i++) active[i]=Enumerable.Range(0,5).Select(n=>boards.Squad[boards.FrameValue(0,12+i*18+n*3)]).ToArray();
            var goalie=boards.Squad[boards.FrameValue(0,27)];
            var sideIce=boards.IceFor322(0);
            boards.Start322(5,new[]{goalie,boards.Squad[boards.FrameValue(0,45)]});
            boards.BeginMove322(goalie,Move322.Boards);
            foreach(var p in active.SelectMany(a=>a)) { p.StartX=p.Side==0?6:23; p.StartY=11; }
            boards.Clear322(new RollGK(.99),active,-1,sideIce,new Spot322(5,9),.61,93);
            Check(boards.DrawPending && boards.Rules.Reason=="проброс" && boards.Rules.Locked==0 && boards.clip322.Icing,
                "boards icing and lock");
            boards.DrawPending=false;
            boards.BeginMove322(goalie,Move322.Boards);
            boards.Clear322(new RollGK(.99),active,0,sideIce,new Spot322(5,9),.61,93);
            Check(!boards.DrawPending && !boards.clip322.Icing,"shorthanded clearance");
            var none=setup(0);
            none.IceRules322=League322.Legacy;
            none.Step(5);
            Check(none.PlayAt322(1)==null && new IceMotion(none,1,.5f).Players.Length>0,"legacy playback");

            var m=setup(0);
            var keeper=m.Squad[m.FrameValue(0,27)];
            keeper.X=5.4; keeper.Y=15.3; keeper.Vx=.5;
            Skill322(m,"g_behind_net",47); Skill322(m,"g_recovery",28); Skill322(m,"g_stick",45);
            foreach(var p in m.Squad.Where(p=>!p.Goalie)) p.X+=12;
            m.Step(5);
            var clip=m.PlayAt322(1);
            Console.WriteLine("long route {0} {1} {2}",clip?.Move,clip?.Back,m.Returning322!=null);
            Check(m.Returning322!=null && clip.Back>5000 && !m.EmptyNet[0],"return crosses tick");
            career.Games.Add(m);
            string file=Path.Combine(dir,"resume.xml");
            Saves.Write(career,file);
            var resumed=Saves.Read(file).Games.Last();
            career.Games.Remove(m);
            Check(resumed.Returning322==m.Returning322,"live save pending return");
            m.Step(5); resumed.Step(5);
            Check(m.Returning322==null && m.PositionFrames.SequenceEqual(resumed.PositionFrames) &&
                m.PlayAt322(2).Move==Move322.Return && m.PlayAt322(2).G[0].Point.X==clip.G.Last().Point.X &&
                m.PassAttempts[0]==resumed.PassAttempts[0] && m.Score.SequenceEqual(resumed.Score),"resume exactly once");
            foreach(string cause in new[]{"whistle","horn","sixth","change"})
            {
                var test=setup(0);
                var keepers=new[]{test.Squad[test.FrameValue(0,27)],test.Squad[test.FrameValue(0,45)]};
                test.Returning322=keepers[0].Id;
                if(cause=="whistle") test.Stop321(5,"тест",0);
                if(cause=="horn") test.Horn321(1200);
                if(cause=="sixth") { test.EmptyNet[0]=true; test.Start322(5,keepers); }
                if(cause=="change")
                {
                    keepers[0]=test.Squad.First(p=>p.Goalie && p.Side==0 && p.Id!=test.Returning322);
                    test.Start322(5,keepers);
                }
                Check(test.Returning322==null && test.Rim322==-1,"cancel "+cause);
            }
            var delayed=setup(1);
            delayed.Seed=27;
            delayed.Step(5);
            var incident=delayed.PlayAt322(1);
            var netminder=delayed.Squad[incident.Keeper];
            delayed.keeper322=netminder; delayed.clip322=incident;
            delayed.PuckX=delayed.ShotLog[0].X; delayed.PuckY=delayed.ShotLog[0].Y;
            delayed.shotAt322=incident.Shot*.001;
            double early=delayed.Position322(netminder,null);
            var cover=delayed.Squad[delayed.FrameValue(1,12)];
            cover.X=(3+delayed.PuckX)/2;cover.Y=(14+delayed.PuckY)/2;
            double insured=delayed.Position322(netminder,new[]{cover});
            delayed.shotAt322=4.8;
            double back=delayed.Position322(netminder,null);
            Check(early>insured && insured>back,"same shot, defender cover and time left on return");
            Console.WriteLine("position (log odds) {0:F3} > {1:F3} > {2:F3}",early,insured,back);
            var b=setup(3);
            var k=b.Squad[b.FrameValue(0,27)]; var d=b.Squad[b.FrameValue(0,12)];
            d.X=9; d.Y=14;
            b.Start322(5,new[]{k,b.Squad[b.FrameValue(0,45)]});
            b.BeginMove322(k,Move322.Challenge);
            Check(b.Block322(new RollGK(0),1,new[]{d}) && d.ShotBlocks322==1 &&
                b.ShotLog.Count==0 && k.Saves==0 && k.Takeaways==0,"defender block before shot log");
            var miss=setup(1); miss.Seed=11;miss.Step(5);
            Check(miss.passResult==3 && miss.Owner<0 && miss.Carrier==null && miss.LastPass==null,"loose puck");
            var direct=setup(1); direct.Seed=27;direct.Step(5);
            var danger=setup(1); danger.Seed=32;danger.Step(5);
            Check(direct.ShotLog.Single().Safe322 && direct.ReboundSide==-1 &&
                !danger.ShotLog.Single().Safe322 && danger.ReboundSide==1,"safe vs dangerous rebound");
            var fixedShot=setup(1); fixedShot.Seed=30; fixedShot.Step(5);
            Check(fixedShot.ShotLog.Single().Frozen && fixedShot.DrawPending && fixedShot.Returning322==null,"freeze terminates play");
        }
    }
}
