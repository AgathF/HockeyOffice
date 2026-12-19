
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One prepared instant before the next regular Step(5). This changes only
    // a disposable exhibition, never a roster, RNG implementation or result.
    public partial class PeriodGame
    {
        internal void PlaceDrill322(int scene)
        {
            Step(5);
            var units=new MatchPlayer[2][];
            var goalies=new MatchPlayer[2];
            for(int s=0;s<2;s++)
            {
                units[s]=Enumerable.Range(0,5).Select(i=>Squad[FrameValue(0,12+s*18+3*i)]).ToArray();
                var k=goalies[s]=Squad[FrameValue(0,27+18*s)];
                k.X=s==0?3.7:56.2; k.Y=14;
                k.Vx=k.Vy=0;
                foreach(var p in units[s]) p.Vx=p.Vy=0;
            }
            void Place(MatchPlayer p,double x,double y) { p.X=x;p.Y=y; }
            var home=units[0]; var away=units[1];
            Place(home[0],17,6); Place(home[1],22,11); Place(home[2],26,21);
            Place(home[3],15,17); Place(home[4],12,23);
            Place(away[0],scene==2?4:scene==1?11:21,scene==2?10:scene==1?18.5:8);
            Place(away[1],25,15); Place(away[2],28,6);
            Place(away[3],35,11); Place(away[4],34,22);
            passResult=0; bankWall=0;
            DrawPending=false;
            Drop(1.5,3);
            Rim322=0;
            if(scene>=3)
            {
                Place(away[0],scene==3?18:8,scene==3?14:7);
                Place(away[1],8,20);
                Place(away[2],16,22);
                if(scene==3) { Place(away[1],22,21); Place(home[0],23,8); }
                Rim322=-1; Hold(away[0]);
            }
            frames.Clear();
            RecordPositions(units,goalies);
        }
    }

    internal sealed class GoalieDemo322 : Form
    {
        private static readonly string[] Names={
            "Подбор и первый пас", "Потеря и бросок", "Прессинг", "Прорыв к воротам",
            "Перехват клюшкой", "Поперечная передача"
        };
        private static readonly int[] Seeds={1,15,1,13,47,11};
        private readonly PeriodGame[] games=new PeriodGame[Names.Length];
        private readonly Timer timer=new Timer { Interval=15 };
        private readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
        private readonly TrackBar slider=new TrackBar { Dock=DockStyle.Bottom,Minimum=0,Maximum=5000,TickFrequency=500,Height=34,AutoSize=false };
        private readonly Button play=new Button { Text="Пауза",AutoSize=true };
        private readonly ComboBox scenes=new ComboBox { Width=230,DropDownStyle=ComboBoxStyle.DropDownList };
        private readonly ComboBox speeds=new ComboBox { Width=86,DropDownStyle=ComboBoxStyle.DropDownList };
        private double start,rate=1;
        private bool updating;
        private readonly Panel canvas=new Canvas322 { Dock=DockStyle.Fill };
        private sealed class Canvas322:Panel
        {
            internal Canvas322() { DoubleBuffered=true; ResizeRedraw=true; }
        }

        internal static PeriodGame Setup(Career c,int scene)
        {
            var game=c.CreateMatch(c.Club,Hockey.DefaultOpponent(c.Club),new[]{c.Style,2},new Player[2],true,42191);
            game.PlaceDrill322(scene);
            game.Seed=Seeds[scene];
            return game;
        }

        internal GoalieDemo322()
        {
            Text="HockeyOffice  ·  Игра вратаря";
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(1070,590); MinimumSize=new Size(770,480);
            BackColor=Color.FromArgb(248,250,251);
            Font=new Font("Segoe UI",10);
            var career=Career.New(0,42191);
            for(int i=0;i<games.Length;i++) { games[i]=Setup(career,i); games[i].Step(5); }
            var bar=new FlowLayoutPanel { Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(8,7,5,4),BackColor=Color.White };
            scenes.Items.AddRange(Names); scenes.SelectedIndex=0;
            speeds.Items.AddRange(new[]{"×0,5","×1","×2","×5"}); speeds.SelectedIndex=1;
            var reset=new Button { Text="Сначала",AutoSize=true };
            var next=new Button { Text="Далее →",AutoSize=true };
            bar.Controls.AddRange(new Control[]{scenes,play,reset,next,speeds});
            Controls.AddRange(new Control[]{canvas,slider,bar});
            canvas.Paint+=(s,e)=>Render(e.Graphics,canvas.ClientRectangle,games[scenes.SelectedIndex],slider.Value);
            slider.ValueChanged+=(s,e)=>{
                if(!updating) { start=slider.Value; watch.Restart(); }
                canvas.Invalidate();
            };
            timer.Tick+=(s,e)=>{
                double ms=start+watch.Elapsed.TotalMilliseconds*rate;
                if(ms>=6100) { scenes.SelectedIndex=(scenes.SelectedIndex+1)%Names.Length; return; }
                updating=true;
                try { slider.Value=(int)Math.Min(5000,ms); } finally { updating=false; }
            };
            play.Click+=(s,e)=>Run(!timer.Enabled);
            reset.Click+=(s,e)=>Restart();
            next.Click+=(s,e)=>scenes.SelectedIndex=(scenes.SelectedIndex+1)%Names.Length;
            scenes.SelectedIndexChanged+=(s,e)=>Restart();
            speeds.SelectedIndexChanged+=(s,e)=>{
                start=slider.Value; watch.Restart();
                rate=new[]{.5,1,2,5}[speeds.SelectedIndex];
            };
            Shown+=(s,e)=>Restart();
        }

        private void Run(bool on)
        {
            if(on && slider.Value==5000) slider.Value=0;
            start=slider.Value; watch.Restart(); timer.Enabled=on;
            play.Text=on?"Пауза":"Пуск";
        }
        private void Restart() { slider.Value=0; canvas.Invalidate(); Run(true); }
        protected override void Dispose(bool disposing)
        {
            if(disposing)timer.Dispose();
            base.Dispose(disposing);
        }

        internal static void Render(Graphics g,Rectangle bounds,PeriodGame game,int ms)
        {
            float t=ms/5000f;
            int width=(int)Math.Min(bounds.Width*.69,bounds.Height*680.0/476);
            RinkBoard.Draw(g,new Rectangle(0,0,width,bounds.Height),game,1,1,t);
            var c=game.PlayAt322(1);
            if(c==null)return;
            int x=width+12, w=bounds.Width-x-14, y=Math.Max(12,(bounds.Height-w-125)/2);
            using(var h=new Font("Segoe UI",11,FontStyle.Bold))
            using(var body=new Font("Segoe UI",10))
            using(var ink=new SolidBrush(Color.FromArgb(24,46,61)))
            {
                int shown=c.Stopped?Math.Min(ms,c.Impact):ms;
                g.DrawString("У ворот  ·  "+((5000+shown)/1000.0).ToString("F2")+" с",h,ink,x,y);
                y+=31;
                // Draw the same board at higher scale, clipped to the near end.
                var state=g.Save();
                g.SetClip(new Rectangle(x,y,w,w));
                float scale=w/192f;
                g.TranslateTransform(x-27*scale,y-116*scale);
                g.ScaleTransform(scale,scale);
                RinkBoard.Draw(g,new Rectangle(0,0,680,476),game,1,1,t);
                g.Restore(state);
                g.DrawRectangle(Pens.LightSteelBlue,x,y,w,w);
                string phase=c.Caption322(game,ms,game.ShotLog.LastOrDefault());
                g.DrawString(phase,body,ink,new RectangleF(x,y+w+10,w,78));
            }
        }
    }
}
