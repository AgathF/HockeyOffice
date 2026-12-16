using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // Geometry is derived from the actual Windows font. Long rows grow vertically.
    internal sealed class ProfileSheetV2 : Panel
    {
        internal sealed class Section
        {
            internal string Title, Text;
            internal Color Accent;
            internal readonly List<Metric> Rows=new List<Metric>();
            internal Section(string title,string text=null,Color? accent=null)
            { Title=title;Text=text;Accent=accent??Blue; }
            internal void Add(string name,string a,string b,string hint,string extra=null)
            { Rows.Add(new Metric{Name=name,A=a,B=b,Hint=hint,Extra=extra}); }
        }
        internal sealed class Metric { internal string Name,A,B,Hint,Extra; }
        readonly List<KeyValuePair<Rectangle,string>> hints=new List<KeyValuePair<Rectangle,string>>();
        readonly ToolTip tip=new ToolTip{InitialDelay=220,ReshowDelay=50,AutoPopDelay=20000};
        readonly List<Section> sections=new List<Section>();
        static readonly Color Muted=Color.FromArgb(74,99,118), Rust=Color.FromArgb(164,76,23);
        const TextFormatFlags Wrap=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.NoPadding;
        string last;
        bool pair, arranging;
        internal ProfileSheetV2()
        {
            DoubleBuffered=true; ResizeRedraw=true; AutoScroll=true; Dock=DockStyle.Fill;
            BackColor=Paper;TabStop=true;AccessibleRole=AccessibleRole.Pane;
        }
        internal void Present(IEnumerable<Section> blocks,bool comparison=false,bool reset=false)
        {
            sections.Clear(); sections.AddRange(blocks);pair=comparison;
            AccessibleDescription=string.Join("\r\n",sections.Select(x=>x.Title+"  "+x.Text+"\r\n"+
                string.Join("\r\n",x.Rows.Select(r=>r.Name+"  "+r.A+"  "+r.B+"  "+r.Hint))));
            if(reset)AutoScrollPosition=Point.Empty;
            RefreshSize();
        }
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if(sections!=null)RefreshSize();
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e);RefreshSize(); }
        void RefreshSize()
        {
            if(arranging || sections.Count==0 || ClientSize.Width<80)return;
            arranging=true;
            try
            {
                AutoScrollMinSize=new Size(0,Render(null));
                Invalidate();
            }
            finally {arranging=false;}
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string hint=hints.FirstOrDefault(x=>x.Key.Contains(e.Location)).Value;
            if(hint==last)return;
            last=hint;tip.SetToolTip(this,hint??"");
        }
        protected override void OnScroll(ScrollEventArgs e)
        {
            tip.Hide(this);last=null;tip.SetToolTip(this,"");base.OnScroll(e);Invalidate();
        }
        protected override void Dispose(bool disposing) { if(disposing)tip.Dispose(); base.Dispose(disposing); }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e);hints.Clear();Render(e.Graphics); }
        static void Fill(Graphics g,Color c,int x,int y,int w,int h)
        {
            if(g==null || w<=0 || h<=0)return;
            using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
        }
        static int HeightOf(string s,Font f,int w)
        {
            return string.IsNullOrEmpty(s)?0:TextRenderer.MeasureText(s,f,new Size(Math.Max(10,w),32000),Wrap).Height;
        }
        static void Print(Graphics g,string s,Font f,Color c,int x,int y,int w,int h,bool right=false)
        {
            if(g!=null && !string.IsNullOrEmpty(s))
                TextRenderer.DrawText(g,s,f,new Rectangle(x,y,w,h),c,Wrap|(right?TextFormatFlags.Right:0));
        }
        void Gauge(Graphics g,int x,int y,int w,int h,string text,Font bold,bool ahead)
        {
            var a=SkillGuideV2.Band(text);
            int num=Font.Height*7/2, bar=w-num-Font.Height/2, t=Math.Max(4,Font.Height/3);
            int mid=y+h/2;
            var color=a==null?Muted:a[0]>=84?Mint:a[0]>=75?Blue:a[1]<68?Rust:Color.FromArgb(85,109,142);
            if(ahead)Fill(g,Color.FromArgb(216,246,236),x-4,y+1,w+8,h-2);
            if(bar>0)
            {
                Fill(g,Color.FromArgb(223,232,240),x,mid-t/2,bar,t);
                if(a!=null)
                {
                    int lo=a[0]*bar/99,hi=a[1]*bar/99;
                    Fill(g,color,x,mid-t/2,lo,t);
                    if(hi>lo)Fill(g,Color.FromArgb(133,180,185),x+lo,mid-t/2,hi-lo,t);
                }
            }
            Print(g,text,bold,ahead?Mint:color,x,mid-bold.Height/2,w,bold.Height+3,true);
        }
        int Render(Graphics g)
        {
            int u=Font.Height,pad=Math.Max(6,u/2),gap=pad;
            int width=Math.Max(18*u,Width-SystemInformation.VerticalScrollBarWidth-2*gap);
            bool two=width>=u*45;
            int col=(width-gap)/2;
            int y0=AutoScrollPosition.Y;
            int[] cursor={gap+y0,gap+y0};
            using(var bold=new Font(Font,FontStyle.Bold))
            foreach(var s in sections)
            {
                bool full=!two || (pair && s.Rows.Count>0);
                int i=full?0:cursor[0]<=cursor[1]?0:1;
                int x=gap+i*(col+gap), y=full?cursor.Max():cursor[i],w=full?width:col;
                int left=x+pad, inner=w-2*pad;
                int title=HeightOf(s.Title,bold,inner)+pad*2;
                Fill(g,Color.White,x,y,w,title);
                Fill(g,s.Accent,x,y+pad,Math.Max(3,u/5),title-pad*2);
                Print(g,s.Title,bold,s.Accent,left,y+pad,inner,title-pad);
                y+=title;
                if(!string.IsNullOrEmpty(s.Text))
                {
                    int h=HeightOf(s.Text,Font,inner)+pad;
                    Fill(g,Color.White,x,y,w,h);
                    Print(g,s.Text,Font,Ink,left,y,inner,h);
                    y+=h;
                }
                int row=0;
                foreach(var m in s.Rows)
                {
                    int nameW=pair?inner*31/100:inner*50/100;
                    int line=Math.Max(u,HeightOf(m.Name,Font,nameW-pad))+Math.Max(5,u/3);
                    int extra=m.Extra==null?0:HeightOf(m.Extra,Font,inner)+pad;
                    Fill(g,(row++%2==0)?Color.FromArgb(248,250,252):Color.White,x,y,w,line+extra);
                    Print(g,m.Name,Font,Ink,left,y+3,nameW-pad,line);
                    int zone=inner-nameW;
                    if(!pair) Gauge(g,left+nameW,y,zone,line,m.A,bold,false);
                    else
                    {
                        var a=SkillGuideV2.Band(m.A);
                        var b=SkillGuideV2.Band(m.B);
                        int d=SkillGuideV2.Advantage(a,b);
                        int delta=u*4,bar=(zone-delta-2*pad)/2;
                        Gauge(g,left+nameW,y,bar,line,m.A,bold,d>0);
                        Gauge(g,left+nameW+bar+pad,y,bar,line,m.B,bold,d<0);
                        string diff=a==null || b==null?"?":d==0?"≈":(d>0?"А +":"Б +")+Math.Abs(d);
                        Print(g,diff,bold,d==0?Muted:Mint,left+inner-delta,y+line/2-u/2,delta,line,true);
                    }
                    if(extra>0)Print(g,m.Extra,Font,Muted,left,y+line,inner,extra);
                    if(g!=null)hints.Add(new KeyValuePair<Rectangle,string>(new Rectangle(x,y,w,line+extra),m.Hint));
                    y+=line+extra;
                }
                cursor[i]=y+gap;
                if(full)cursor[1]=cursor[0];
            }
            return cursor.Max()-y0;
        }
    }
}
