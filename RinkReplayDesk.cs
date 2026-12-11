using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class RinkBoard : Control
    {
        internal static readonly string[] Views={"Трансляция","Тактическая доска","История передач"};
        internal PeriodGame Game;
        internal int Frame,Mode;
        static readonly Color Ink=Color.FromArgb(24,46,61),HomeColor=Color.FromArgb(17,103,134),AwayColor=Color.FromArgb(179,64,55);
        internal RinkBoard(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.White;}
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);if(Game!=null && Game.FrameCount>0)Draw(e.Graphics,ClientRectangle,Game,Frame,Mode);
            else if(Game!=null)TextRenderer.DrawText(e.Graphics,"Доска начнёт показывать движение после вбрасывания",Font,ClientRectangle,Color.SlateGray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
        }
        static void Label(Graphics g,string value,float size,float x,float y,Color color,FontStyle style){
            using(var font=new Font("Segoe UI",size,style,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(color))g.DrawString(value,font,b,x,y);
        }
        internal static void Draw(Graphics g,Rectangle bounds,PeriodGame m,int frame,int mode){
            var state=g.Save();
            g.TranslateTransform(bounds.Left,bounds.Top);
            float scale=Math.Min(bounds.Width/680f,bounds.Height/450f);
            g.TranslateTransform((bounds.Width-680*scale)/2,(bounds.Height-450*scale)/2);
            g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var bg=new SolidBrush(Color.FromArgb(248,250,251)))g.FillRectangle(bg,0,0,680,450);
            int second=5*(frame+1);
            var shot=m.ShotLog.LastOrDefault(s=>s.Second==second);
            Label(g,Views[mode],21,16,6,Ink,FontStyle.Bold);
            int homeGoals=0,awayGoals=0;
            foreach(var attempt in m.ShotLog){if(attempt.Second>second)break;if(attempt.Goal){if(attempt.Side==0)homeGoals++;else awayGoals++;}}
            Label(g,homeGoals+" : "+awayGoals,21,310,6,Ink,FontStyle.Bold);
            Label(g,MatchPlayer.Clock((frame+1)*5),21,597,6,Ink,FontStyle.Bold);
            Label(g,Hockey.Clubs[m.Home]+"  →",15,17,36,HomeColor,FontStyle.Bold);
            Label(g,"←  "+Hockey.Clubs[m.Visitors],15,350,36,AwayColor,FontStyle.Bold);
            Func<double,double,PointF> xy=(x,y)=>new PointF(36+(float)x*10.1f,70+(float)y*10.1f);
            using(var line=new Pen(Color.FromArgb(162,186,198),1.5f))
            using(var blue=new Pen(Color.FromArgb(156,194,215),3))
            using(var red=new Pen(Color.FromArgb(221,162,165),2)){
                using(var boards=new GraphicsPath()){
                    boards.AddArc(36,70,64,64,180,90);boards.AddArc(578,70,64,64,270,90);
                    boards.AddArc(578,289,64,64,0,90);boards.AddArc(36,289,64,64,90,90);
                    boards.CloseFigure();g.FillPath(Brushes.White,boards);g.DrawPath(line,boards);
                }
                foreach(double x in new[]{m.BlueLine,60-m.BlueLine})g.DrawLine(blue,xy(x,0),xy(x,28));
                g.DrawLine(red,xy(30,0),xy(30,28));g.DrawEllipse(line,300,171,80,80);
                foreach(int x in new[]{9,51})foreach(int y in new[]{7,21}){
                    var c=xy(x,y);g.DrawEllipse(line,c.X-30,c.Y-30,60,60);
                }
                foreach(int x in new[]{3,57}){var c=xy(x,14);g.DrawRectangle(red,c.X-3,c.Y-10,6,20);}
            }
            if(mode==2){
                int first=Math.Max(0,frame-5);
                for(int i=first;i<=frame;i++)DrawPass(g,m,i,xy,i==frame?255:125,true);
                Label(g,"Последние 30 секунд · у стрелки — время передачи",13,18,376,Ink,FontStyle.Regular);
            }
            for(int j=0;j<12;j++){
                int k=12+j*3,id=m.FrameValue(frame,k);if(id==PeriodGame.EmptySlot)continue;
                var p=m.Squad[id];var c=xy(m.FrameValue(frame,k+1)/4.0,m.FrameValue(frame,k+2)/4.0);
                float r=mode==2?5:12;var color=p.Side==0?HomeColor:AwayColor;
                using(var brush=new SolidBrush(mode==2?Color.FromArgb(115,color):color))
                    g.FillEllipse(brush,c.X-r,c.Y-r,r*2,r*2);
                if(mode!=2){
                    using(var f=new Font("Segoe UI",10,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                        g.DrawString(p.Jersey.ToString(),f,Brushes.White,new RectangleF(c.X-r,c.Y-r,2*r,2*r),format);
                }
            }
            if(mode==1){
                DrawPass(g,m,frame,xy,255,false);
                int cut=m.FrameValue(frame,6);
                if(cut!=PeriodGame.EmptySlot)for(int j=0;j<12;j++){int k=12+3*j;if(m.FrameValue(frame,k)!=cut)continue;
                    var c=xy(m.FrameValue(frame,k+1)/4.0,m.FrameValue(frame,k+2)/4.0);
                    using(var ring=new Pen(Color.DarkOrange,3))g.DrawEllipse(ring,c.X-15,c.Y-15,30,30);}
                Label(g,"Стрелка — цель паса · оранжевое кольцо — автор перехвата",13,18,376,Ink,FontStyle.Regular);
            }
            if(mode==1 && shot!=null){
                var origin=xy(shot.X,shot.Y);var net=xy(shot.Side==0?57:3,14);
                using(var pen=new Pen(shot.Goal?Color.ForestGreen:Color.SteelBlue,3)){
                    pen.EndCap=LineCap.ArrowAnchor;g.DrawLine(pen,origin,net);
                }
            }
            var puck=xy(m.FrameValue(frame,0)/4.0,m.FrameValue(frame,1)/4.0);
            // Mark possession at the edge of the jersey so the number stays readable.
            if(m.FrameValue(frame,2)!=PeriodGame.EmptySlot && mode!=2){puck.X+=8;puck.Y+=8;}
            g.FillEllipse(Brushes.White,puck.X-5,puck.Y-5,10,10);g.FillEllipse(Brushes.Black,puck.X-3,puck.Y-3,6,6);
            Label(g,shot==null?m.PassCaption(frame):m.Squad.First(p=>p.Id==shot.Shooter).Name+" · "+(shot.Goal?"ГОЛ":shot.Frozen?"Вратарь зафиксировал шайбу":"Сейв")+" · шанс гола "+shot.Chance.ToString("P0"),15,17,354,Ink,FontStyle.Regular);
            if(m.UnitMovement)Label(g,m.DeploymentCaption(frame),13,18,376,Ink,FontStyle.Regular);
            else if(mode==0)Label(g,"Номер — игрок на льду · чёрная точка — шайба",13,18,376,Ink,FontStyle.Regular);
            for(int side=0;side<2;side++){
                int x=side==0?16:345;
                g.FillRectangle(Brushes.AliceBlue,x,401,318,40);g.DrawRectangle(Pens.LightSlateGray,x,401,318,40);
                var visits=m.UnitMovement?m.BoxVisits.Where(v=>v.Side==side && v.Start<second && second<v.Released).ToArray():
                    new[]{m.BoxAt(side,second)}.Where(v=>v!=null).ToArray();
                Label(g,"Штрафной бокс · "+Hockey.Clubs[m.TeamAt(side)],12,x+6,403,Ink,FontStyle.Regular);
                if(visits.Length==0)Label(g,"Свободно",14,x+6,419,Ink,FontStyle.Regular);
                for(int seat=0;seat<visits.Length;seat++){
                    var visit=visits[seat];
                    var player=m.Squad.First(p=>p.Id==visit.Player);
                    float bx=x+(visits.Length==1?292:seat*156+143),by=421;
                    if(second-visit.Start<=5 && visit.Start>=5){
                        int slot=m.Squad.IndexOf(player),previous=visit.Start/5-1;
                        for(int j=0;j<12;j++){int k=12+3*j;if(m.FrameValue(previous,k)!=slot)continue;
                            var pos=xy(m.FrameValue(previous,k+1)/4.0,m.FrameValue(previous,k+2)/4.0);
                            using(var pen=new Pen(Color.DarkOrange,1.8f)){pen.EndCap=LineCap.ArrowAnchor;g.DrawLine(pen,pos,new PointF(bx,by));}break;}
                    }
                    using(var brush=new SolidBrush(side==0?HomeColor:AwayColor))g.FillEllipse(brush,bx-13,by-13,26,26);
                    using(var f=new Font("Segoe UI",11,FontStyle.Bold,GraphicsUnit.Pixel))
                    using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                        g.DrawString(player.Jersey.ToString(),f,Brushes.White,new RectangleF(bx-13,by-13,26,26),fmt);
                    string name=player.Name.Split(' ').Last();
                    if(visits.Length>1 && name.Length>10)name=name.Substring(0,9)+"…";
                    Label(g,name+" "+MatchPlayer.Clock(visit.Start+120-second),visits.Length>1?12:15,x+6+seat*156,419,side==0?HomeColor:AwayColor,FontStyle.Bold);
                }
            }
            g.Restore(state);
        }
        static void DrawPass(Graphics g,PeriodGame m,int frame,Func<double,double,PointF> xy,int opacity,bool stamp){
            int result=m.PassOutcome(frame);if(result==0)return;
            var a=xy(m.FrameValue(frame,7)/4.0,m.FrameValue(frame,8)/4.0);
            var b=xy(m.FrameValue(frame,9)/4.0,m.FrameValue(frame,10)/4.0);
            var color=Color.FromArgb(opacity,result==1?Color.SeaGreen:Color.DarkOrange);
            using(var pen=new Pen(color,3)){
                if(result!=1)pen.DashStyle=DashStyle.Dash;
                int wall=m.PassWall(frame);
                if(wall>0){
                    double x=m.FrameValue(frame,7)/4.0,y=m.FrameValue(frame,8)/4.0;
                    double wallY=wall==1?0:28;
                    var bounce=xy(PeriodGame.BankPoint(x,y,m.FrameValue(frame,9)/4.0,m.FrameValue(frame,10)/4.0,(int)wallY),wallY);
                    g.DrawLine(pen,a,bounce);a=bounce;
                }
                pen.EndCap=LineCap.ArrowAnchor;g.DrawLine(pen,a,b);
            }
            if(stamp)Label(g,MatchPlayer.Clock((frame+1)*5),11,b.X+2,b.Y-14,Ink,FontStyle.Bold);
        }
    }

    internal sealed class MatchIceView : UserControl
    {
        readonly IcePanel cards=new IcePanel();
        readonly RinkBoard board=new RinkBoard{Mode=1};
        readonly CheckBox show=new CheckBox{Height=25,Text="Тактическая доска",AutoSize=true};
        readonly Career career;
        PeriodGame current;
        internal MatchIceView(Career game){
            career=game;show.Checked=!game.HideTacticalBoard;
            Controls.AddRange(new Control[]{cards,board,show});
            show.CheckedChanged+=(s,e)=>{game.HideTacticalBoard=!show.Checked;Arrange();};
            Resize+=(s,e)=>Arrange();
        }
        internal void Arrange(){
            if(career==null)return;
            bool available=current!=null&&current.Spatial;
            show.Enabled=available;show.Checked=!career.HideTacticalBoard;
            board.Visible=available&&show.Checked;
            cards.Visible=!career.HideIceCards||!board.Visible;
            int y=26,h=Math.Max(0,ClientSize.Height-y),w=ClientSize.Width;
            int card=cards.Visible?(board.Visible?h*Math.Max(20,Math.Min(80,career.CardsPercent))/100:h):0;
            if(career.BoardFirst&&board.Visible){
                board.SetBounds(0,y,w,h-card);cards.SetBounds(0,y+h-card,w,card);
            }else{cards.SetBounds(0,y,w,card);board.SetBounds(0,y+card,w,h-card);}
        }
        internal void ShowShift(PeriodGame game){
            current=game;cards.ShowShift(game);board.Game=game;
            board.Frame=game==null?0:Math.Max(0,game.FrameCount-1);board.Invalidate();Arrange();
        }
    }

    partial class Office
    {
        static void OpenRink(IWin32Window owner,PeriodGame m){
            if(m==null || m.FrameCount==0){
                MessageBox.Show(owner,"Для повтора нужны записанные координаты. В новом матче сыграйте хотя бы пять секунд.");return;
            }
            using(var f=new Form{Text="Площадка · "+Hockey.Clubs[m.Home]+" — "+Hockey.Clubs[m.Visitors],
                ClientSize=new Size(835,565),MinimumSize=new Size(640,450),StartPosition=FormStartPosition.CenterParent})
            using(var timer=new Timer{Interval=300}){
                var board=new RinkBoard{Game=m,Dock=DockStyle.Fill};
                var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=45,Padding=new Padding(5)};
                var view=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=185};
                view.Items.AddRange(RinkBoard.Views);view.SelectedIndex=board.Mode=1;
                var play=new Button{Text="Воспроизвести",AutoSize=true};
                var timeline=new TrackBar{Dock=DockStyle.Bottom,Minimum=0,Maximum=m.FrameCount-1,LargeChange=12,TickStyle=TickStyle.None};
                timeline.Value=board.Frame=m.Period==3?0:m.FrameCount-1;
                view.SelectedIndexChanged+=(s,e)=>{board.Mode=view.SelectedIndex;board.Invalidate();};
                timeline.ValueChanged+=(s,e)=>{board.Frame=timeline.Value;board.Invalidate();};
                timer.Tick+=(s,e)=>{if(timeline.Value<timeline.Maximum)timeline.Value++;
                    else{timer.Stop();play.Text="Воспроизвести";}};
                play.Click+=(s,e)=>{if(timer.Enabled){timer.Stop();play.Text="Воспроизвести";}
                    else{if(timeline.Value==timeline.Maximum)timeline.Value=0;timer.Start();play.Text="Пауза";}};
                bar.Controls.Add(view);bar.Controls.Add(play);
                f.Controls.Add(board);f.Controls.Add(timeline);f.Controls.Add(bar);f.ShowDialog(owner);
            }
        }
        static Button RinkButton(Form owner,Func<PeriodGame> match){
            var button=new Button{Text="Площадка · повтор",AutoSize=true};
            button.Click+=(s,e)=>{OpenRink(owner,match());};return button;
        }
    }
}




