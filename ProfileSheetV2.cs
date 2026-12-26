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
            internal void Add(string name,string a,string b,string hint,string extra=null,bool key=false,bool summary=false)
            { Rows.Add(new Metric{Name=name,A=a,B=b,Hint=hint,Extra=extra,Key=key,Summary=summary}); }
        }
        internal sealed class Metric { internal string Name,A,B,Hint,Extra; internal bool Key,Summary; }
        readonly List<KeyValuePair<Rectangle,string>> hints=new List<KeyValuePair<Rectangle,string>>();
        readonly List<Section> sections=new List<Section>();
        static readonly Color Muted=Color.FromArgb(74,99,118), Rust=Color.FromArgb(164,76,23);
        const TextFormatFlags Wrap=TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.NoPadding;
        string traits;
        Rectangle last;
        bool pair, arranging;
        internal ProfileSheetV2()
        {
            DoubleBuffered=true; ResizeRedraw=true; AutoScroll=true; Dock=DockStyle.Fill;
            BackColor=Paper;TabStop=true;AccessibleRole=AccessibleRole.Pane;
        }
        // The first three sections are the skill columns only when a trait
        // strip is supplied. Reports and specializations retain their own layout.
        internal void Present(IEnumerable<Section> blocks,bool comparison=false,bool reset=false,string traitStrip=null)
        {
            sections.Clear(); sections.AddRange(blocks);pair=comparison;traits=traitStrip;
            AccessibleDescription=string.Join("\r\n",sections.Select(x=>x.Title+"  "+x.Text+"\r\n"+
                string.Join("\r\n",x.Rows.Select(r=>(r.Key?"Ключевой навык · ":"")+r.Name+"  "+r.A+"  "+r.B+"  "+r.Hint))))+
                (traits==null?"":"\r\n"+traits);
            if(reset)AutoScrollPosition=Point.Empty;
            ClearHint();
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
                AutoScrollMinSize=new Size(traits==null?0:MinColumnsWidth,Render(null));
                Invalidate();
            }
            finally {arranging=false;}
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var hint=hints.FirstOrDefault(x=>x.Key.Contains(e.Location));
            if(hint.Key==last)return;
            last=hint.Key;
            TermHelp21.Request(this,last,hint.Value);
        }
        protected override void OnScroll(ScrollEventArgs e)
        {
            ClearHint();base.OnScroll(e);Invalidate();
        }
        void ClearHint() { TermHelp21.Cancel(this);last=Rectangle.Empty; }
        protected override void OnMouseLeave(EventArgs e) { ClearHint();base.OnMouseLeave(e); }
        protected override void OnVisibleChanged(EventArgs e) { ClearHint();base.OnVisibleChanged(e); }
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
        int MinColumnsWidth => Font.Height*(pair?60:43);
        int Description(Graphics g,Section s,int x,int y,int w,int pad,Font bold)
        {
            int left=x+pad, inner=w-2*pad;
            int title=HeightOf(s.Title,bold,inner)+pad*2;
            Fill(g,Color.White,x,y,w,title);
            Fill(g,s.Accent,x,y+pad,Math.Max(3,Font.Height/5),title-pad*2);
            Print(g,s.Title,bold,s.Accent,left,y+pad,inner,title-pad);
            y+=title;
            if(string.IsNullOrEmpty(s.Text))return y;
            int h=HeightOf(s.Text,Font,inner)+pad;
            Fill(g,Color.White,x,y,w,h);
            Print(g,s.Text,Font,s.Accent==Mint?Mint:Ink,left,y,inner,h);
            return y+h;
        }
        int SkillColumns(Graphics g,int x0,int y,int width,int pad,Font bold)
        {
            int u=Font.Height, col=(width-2*pad)/3, inner=col-2*pad;

            int valueWidth=Math.Max(3*u+pad/2,TextRenderer.MeasureText("99–99",bold,Size.Empty,Wrap).Width+pad);
            int deltaWidth=Math.Max(3*u+pad/2,TextRenderer.MeasureText("Б +99",bold,Size.Empty,Wrap).Width+pad);
            int labelWidth=pair?inner-2*valueWidth-deltaWidth:inner*58/100;
            int titleWidth=pair?labelWidth:inner;
            int titleH=sections.Take(3).Max(section=>HeightOf(section.Title,bold,titleWidth))+2*pad;
            for(int i=0;i<3;i++)
            {
                int x=x0+i*(col+pad), left=x+pad;
                Fill(g,Ink,x,y,col,titleH);
                Print(g,sections[i].Title,bold,Color.White,left,y+pad,titleWidth,titleH-pad);
                if(pair)
                {
                    int mid=y+(titleH-bold.Height)/2, v=left+labelWidth;
                    Print(g,"А",bold,Color.White,v,mid,valueWidth,bold.Height+3,true);
                    Print(g,"Б",bold,Color.White,v+valueWidth,mid,valueWidth,bold.Height+3,true);
                    Print(g,"Δ",bold,Color.White,v+2*valueWidth,mid,deltaWidth,bold.Height+3,true);
                }
            }
            y+=titleH;
            int rightRows=Math.Max(sections[1].Rows.Count,sections[2].Rows.Count), rightBottom=y;
            using(var underline=new Font(Font,FontStyle.Underline))
            {
                int n=sections.Take(3).Max(section=>section.Rows.Count);
                for(int row=0;row<n;row++)
                {
                    int height=u+pad;
                    for(int i=0;i<3;i++)
                    {
                        if(row>=sections[i].Rows.Count)continue;
                        var m=sections[i].Rows[row];
                        height=Math.Max(height,HeightOf(m.Name,m.Summary?bold:Font,labelWidth-pad)+pad);
                    }
                    for(int i=0;i<3;i++)
                    {
                        if(row>=sections[i].Rows.Count)continue;
                        var m=sections[i].Rows[row];
                        int x=x0+i*(col+pad), left=x+pad, v=left+labelWidth;
                        Fill(g,m.Summary?Color.FromArgb(224,237,248):row%2==0?Color.White:Color.FromArgb(248,250,252),x,y,col,height);
                        var font=m.Key?underline:m.Summary?bold:Font;
                        int labelHeight=HeightOf(m.Name,font,labelWidth-pad);
                        Print(g,m.Name,font,m.Key?Color.FromArgb(0,87,185):Ink,left,y+(height-labelHeight)/2,labelWidth-pad,labelHeight+2);
                        if(!pair)Gauge(g,v,y,inner-labelWidth,height,m.A,bold,false);
                        else
                        {
                            var a=SkillGuideV2.Band(m.A);
                            var b=SkillGuideV2.Band(m.B);
                            int diff=SkillGuideV2.Advantage(a,b), mid=y+(height-bold.Height)/2;
                            string delta=a==null || b==null?"—":diff==0?(a[0]==a[1] && b[0]==b[1]?"=":"≈"):(diff>0?"А +":"Б +")+Math.Abs(diff);
                            Print(g,m.A,bold,diff>0?Mint:Ink,v,mid,valueWidth,bold.Height+3,true);
                            Print(g,m.B,bold,diff<0?Mint:Ink,v+valueWidth,mid,valueWidth,bold.Height+3,true);
                            Print(g,delta,bold,diff==0?Muted:Mint,v+2*valueWidth,mid,deltaWidth,bold.Height+3,true);
                        }
                        if(g!=null)hints.Add(new KeyValuePair<Rectangle,string>(new Rectangle(x,y,col,height),m.Hint));
                    }
                    y+=height;
                    if(row<rightRows)rightBottom=y;
                }
            }
            // Goalies have just four mental and five physical skills. Use the
            // two free spaces beside the lower technical rows for the summaries.
            bool beside=sections[0].Rows.Count-rightRows>=4;
            int w=beside?col:(width-pad)/2, top=(beside?rightBottom:y)+pad;
            for(int i=3;i<sections.Count;i++)
                y=Math.Max(y,Description(g,sections[i],x0+(i-3+(beside?1:0))*(w+pad),top,w,pad,bold));
            y+=pad;
            int h=HeightOf(traits,bold,width-2*pad)+2*pad;
            Fill(g,Color.FromArgb(224,246,236),x0,y,width,h);
            Print(g,traits,bold,Mint,x0+pad,y+pad,width-2*pad,h-pad);
            return y+h+pad;
        }
        int Render(Graphics g)
        {
            int u=Font.Height,pad=Math.Max(6,u/2),gap=pad;
            int width=Math.Max(18*u,Width-SystemInformation.VerticalScrollBarWidth-2*gap);
            if(traits!=null)width=Math.Max(width,MinColumnsWidth-2*gap);
            int y0=AutoScrollPosition.Y,x0=gap+AutoScrollPosition.X;
            using(var bold=new Font(Font,FontStyle.Bold))
                return (traits==null?Report(g,x0,gap+y0,width,pad,bold):SkillColumns(g,x0,gap+y0,width,pad,bold))-y0;
        }
        int Report(Graphics g,int x0,int top,int width,int pad,Font bold)
        {
            int gap=pad, u=Font.Height, col=(width-gap)/2;
            bool two=width>=u*45;
            int[] cursor={top,top};
            foreach(var s in sections)
            {
                bool full=!two || (pair && s.Rows.Count>0);
                int i=full?0:cursor[0]<=cursor[1]?0:1;
                int x=x0+i*(col+gap), y=full?cursor.Max():cursor[i],w=full?width:col;
                int left=x+pad, inner=w-2*pad;
                y=Description(g,s,x,y,w,pad,bold);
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
            return cursor.Max();
        }
    }
}
