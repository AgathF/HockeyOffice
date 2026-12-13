// HockeyOffice · G3.2. Drop this control into a WinForms project, .NET Framework 4.8.
// Populate only with the viewing manager's permitted values, in LW,C,RW,LD,RD,G order.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal enum PositionFit
    {
        Unknown = -1, Unavailable = 0, Good = 1, Confident = 2, Natural = 3
    }

    internal sealed class PositionMap : Control
    {
        private const float W = 250f, H = 194f, Wide = 454f;
        private static readonly string[] Names = { "Левый нападающий", "Центральный нападающий",
            "Правый нападающий", "Левый защитник", "Правый защитник", "Вратарь" };
        private static readonly string[] Codes = { "ЛН", "ЦН", "ПН", "ЛЗ", "ПЗ", "ВР" };
        private static readonly PointF[] Spots = {new PointF(47,45),new PointF(125,45),new PointF(203,45),
            new PointF(75,115),new PointF(175,115),new PointF(125,157)};
        private static readonly string[] Captions = { "Нет данных", "Не играет", "Хорошо", "Уверенно", "Природная позиция" };
        private static readonly Color Ink=Color.FromArgb(22,53,78), Slate=Color.FromArgb(72,95,115);
        private static readonly Color[] Fills={Color.White, Color.FromArgb(230,236,241),Color.FromArgb(208,242,216),
            Color.FromArgb(91,197,135),Color.FromArgb(28,244,99)};
        private static readonly Color[] Edges={Color.FromArgb(112,137,156), Color.FromArgb(176,193,206),
            Color.FromArgb(126,182,148), Color.FromArgb(35,153,95),Color.FromArgb(0,158,76)};
        private readonly ToolTip hint = new ToolTip { InitialDelay=200, ReshowDelay=50, AutoPopDelay=10000 };
        private readonly PositionFit[] values=new PositionFit[6];
        private int hover=-1;
        private bool hasPlayer;
        private string line;

        internal void SetVisible(CardInfo card,string position)
        {
            var fit=ManagerPositions31.From(card);
            if(Array.TrueForAll(fit,v=>v==PositionFit.Unknown)) SetLine(position);
            else SetProfile(fit);
        }

        // A broad position is public. Do not assign ratings to every possible wing.
        internal void SetLine(string position)
        {
            ClearProfile();
            if(position!="Вратарь" && position!="Нападающий" && position!="Защитник") return;
            line=position;
            AccessibleDescription=position+" · амплуа. Оценки по позициям пока нет.";
        }
        // A compact host can supply a vertical legend under the ice.
        private bool stacked;
        internal bool Stacked
        {
            get { return stacked; }
            set
            {
                if (stacked==value) return;
                stacked=value;
                ResetHover();
                Invalidate();
            }
        }
        internal const string NoPlayer = "Хоккеист не выбран.";

        internal PositionMap()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|
                     ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw, true);
            Size=new Size((int)W,(int)H);
            BackColor=Color.White;
            AccessibleRole=AccessibleRole.Graphic;
            AccessibleName="Позиции на льду";
            TabStop=false;
            ClearProfile();
        }
        internal void ClearProfile()
        {
            ResetHover();
            line=null;hasPlayer=false;
            for(int i=0;i<values.Length;i++) values[i]=PositionFit.Unknown;
            AccessibleDescription=NoPlayer;
            Invalidate();
        }

        internal void SetProfile(params PositionFit[] profile)
        {
            if(profile==null||profile.Length!=6) throw new ArgumentException("Ожидаются шесть позиций.");
            for(int i=0;i<6;i++) if((int)profile[i]<-1 || (int)profile[i]>3)
                throw new ArgumentOutOfRangeException("profile");
            ResetHover();
            line=null;hasPlayer=true;
            Array.Copy(profile,values,6);
            string[] lines=new string[6];
            for(int i=0;i<6;i++) lines[i]=Description(i);
            AccessibleDescription=String.Join(". ",lines)+".";
            Invalidate();
        }

        private string Description(int i) { return Names[i]+" — "+Captions[1+(int)values[i]]; }

        // Paint and hit testing use exactly the same transform, including padding.
        private bool ShortKey { get { return Stacked && Height < Width*1.31f; } }
        private float LayoutScale(out PointF origin,out bool wide)
        {
            wide=!Stacked;
            float w=wide?Wide:W, h=Stacked?(ShortKey?H+81:H+163):H;
            float s=Math.Min(Width/w,Height/h);
            origin=new PointF((Width-w*s)/2,(Height-h*s)/2);
            return s;
        }

        internal Point SpotCenter(int index)
        {
            PointF start; bool wide;
            float s=LayoutScale(out start,out wide);
            return Point.Round(new PointF(start.X+Spots[index].X*s,start.Y+Spots[index].Y*s));
        }

        private void ResetHover()
        {
            if(hover<0) return;
            hover=-1;
            if(IsHandleCreated) hint.Hide(this);
            hint.SetToolTip(this,null);
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            if(!Visible) ResetHover();
            base.OnVisibleChanged(e);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            ResetHover();
            base.OnSizeChanged(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool wide; PointF origin;
            float s=LayoutScale(out origin,out wide);
            int next=-1;
            if(hasPlayer && s>0) for(int i=0;i<6;i++)
            {
                float dx=(e.X-origin.X)/s-Spots[i].X, dy=(e.Y-origin.Y)/s-Spots[i].Y;
                if(dx*dx+dy*dy<=22*22){next=i;break;}
            }
            if(next==hover) return;
            ResetHover();
            if(next<0) return;
            hover=next;
            hint.SetToolTip(this,Description(next));
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            ResetHover();
            base.OnMouseLeave(e);
        }
        private static void Rink(Graphics g)
        {
            using(var rink=new GraphicsPath())
            using(var boards=new Pen(Color.FromArgb(141,171,193),1.6f))
            using(var ice=new LinearGradientBrush(new RectangleF(0,0,W,H),Color.FromArgb(244,251,255),
                      Color.FromArgb(233,244,253),90f))
            using(var red=new Pen(Color.FromArgb(229,161,162),1f))
            using(var blue=new Pen(Color.FromArgb(146,191,222),2.6f))
            using(var dot=new SolidBrush(Color.FromArgb(222,143,147)))
            using(var zone=new SolidBrush(Color.FromArgb(184,216,237)))
            {
                rink.AddArc(4,4,58,58,180,90); rink.AddArc(188,4,58,58,270,90);
                rink.AddArc(188,132,58,58,0,90);rink.AddArc(4,132,58,58,90,90);
                rink.CloseFigure(); g.FillPath(ice,rink);
                var state=g.Save();
                g.SetClip(rink,CombineMode.Intersect);
                foreach(int y in new[]{18,176})
                {
                    g.FillPie(zone,110,y-14,30,28,y==18?0:180,180);
                    g.DrawLine(red,4,y,246,y);
                    g.DrawRectangle(red,115,y==18?12:176,20,6);
                }
                foreach(int y in new[]{68,126}) g.DrawLine(blue,4,y,246,y);
                g.DrawLine(red,4,97,246,97);
                using(var circle=new Pen(Color.FromArgb(158,194,221),1.2f))
                    g.DrawEllipse(circle,107,79,36,36);
                g.FillEllipse(zone,122,94,6,6);
                foreach(int x in new[]{47,203}) foreach(int y in new[]{44,150})
                {
                    g.DrawEllipse(red,x-15,y-15,30,30);g.FillEllipse(dot,x-2,y-2,4,4);
                }
                g.Restore(state);g.DrawPath(boards,rink);
            }
        }
        private static void Label(Graphics g,string text,RectangleF r,Color color,float px,
            bool bold,bool center=false)
        {
            using(var f=new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(color))
            using(var format=new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment=center?StringAlignment.Center:StringAlignment.Near;
                format.LineAlignment=StringAlignment.Center;
                format.FormatFlags|=StringFormatFlags.NoWrap;
                g.DrawString(text,f,b,r,format);
            }
        }
        // Use the same non-colour symbols on the ice and in the legend.
        private static void Badge(Graphics g,float x,float y,float radius,int level,string name)
        {
            using(var fill=new SolidBrush(Fills[level+1]))
            using(var edge=new Pen(Edges[level+1],name==null?1.5f:1.9f))
            {
                if(level==-1)edge.DashStyle=DashStyle.Dash;
                g.FillEllipse(fill,x-radius,y-radius,2*radius,2*radius);
                g.DrawEllipse(edge,x-radius,y-radius,2*radius,2*radius);
            }
            Color fg=level>0?Color.FromArgb(6,54,39):Slate;
            if(name!=null)
            {
                Label(g,name,new RectangleF(x-21,y-17,42,24),fg,16.3f,true,true);
                y+=9;
            }
            if(level<=0)
                Label(g,level==0?"–":"·",new RectangleF(x-11,y-11,22,21),fg,15,true,true);
            else using(var mark=new SolidBrush(fg))
                for(int k=0;k<level;k++)g.FillEllipse(mark,x-(level-1)*3.2f+k*6.4f-2,y-2,4,4);
        }

        private void Legend(Graphics g,bool wide)
        {
            if(ShortKey)
            {
                for(int level=3;level>=-1;level--)
                {
                    float lx=level==3?62:level==2||level==0?13:137;
                    float cy=H+(level==3?13:level>0?39:65);
                    Badge(g,lx,cy,11,level,null);
                    Label(g,level==3?"Природная":Captions[level+1],
                          new RectangleF(lx+17,cy-12,102,24),Ink,16,level==3);
                }
                return;
            }
            float x=wide?266:27;
            if(wide) Label(g,"Позиции на льду",new RectangleF(x,5,188,28),Ink,19,true);
            for(int i=0;i<5;i++)
            {
                int level=3-i;
                float cy=(wide?53:H+19)+i*31;
                Badge(g,x+11,cy,11.5f,level,null);
                string caption=level==3?"Природная":Captions[level+1];
                Label(g,caption,new RectangleF(x+34,cy-14,153,28),level>0?Ink:Slate,17,level==3);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            PointF start;bool wide;
            float s=LayoutScale(out start,out wide);
            if(s<=0) return;
            Graphics g=e.Graphics;
            var state=g.Save();
            try
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.TranslateTransform(start.X,start.Y);g.ScaleTransform(s,s);
                Rink(g);
                if(line!=null)
                {
                    int y=line=="Нападающий"?45:line=="Защитник"?115:157;
                    using(var band=new SolidBrush(Color.FromArgb(22,96,145)))
                        g.FillRectangle(band,25,y-15,200,30);
                    Label(g,line,new RectangleF(25,y-15,200,30),Color.White,18,true,true);
                    float left=wide?264:0, top=wide?53:H+5, width=wide?185:250;
                    Label(g,"Амплуа известно",new RectangleF(left,top,width,27),Ink,18,true,true);
                    Label(g,"Точные позиции",new RectangleF(left,top+29,width,22),Slate,16,false,true);
                    Label(g,"не уточнены",new RectangleF(left,top+50,width,22),Slate,16,false,true);
                    return;
                }
                if(!hasPlayer)
                {
                    if(wide) Label(g,"Нет выбора",new RectangleF(266,75,180,44),Slate,18,true);
                    return;
                }
                for(int i=0;i<6;i++)
                {
                    var p=Spots[i];
                    if(i==hover) using(var ring=new Pen(Ink,2))
                        g.DrawEllipse(ring,p.X-25,p.Y-25,50,50);
                    Badge(g,p.X,p.Y,21,(int)values[i],Codes[i]);
                }
                Legend(g,wide);
            }
            finally{g.Restore(state);}
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)hint.Dispose();
            base.Dispose(disposing);
        }
    }
}
