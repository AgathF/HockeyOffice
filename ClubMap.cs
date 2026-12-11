using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class ClubMap : Control
    {
        static readonly PointF[][] Countries=LeagueData.ReadRows("ArenaMap.csv").Select(row=>row[1].Split(' ')
            .Select(point=>point.Split(',')).Select(p=>new PointF((float)LeagueData.Number(p[0]),(float)LeagueData.Number(p[1]))).ToArray()).ToArray();
        readonly RectangleF[] targets=new RectangleF[Hockey.Clubs.Length];
        readonly ToolTip hint=new ToolTip();
        int hover=-1;
        internal Action<int> SelectClub;
        internal int Selected;
        internal ClubMap(){
            Dock=DockStyle.Fill;DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(224,239,247);
            AccessibleName="Карта домашних арен КХЛ";
        }
        protected override void Dispose(bool disposing){if(disposing)hint.Dispose();base.Dispose(disposing);}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            Func<double,double,PointF> point=(lon,lat)=>new PointF((float)((lon-16)/127*Width),(float)((69-lat)/32*Height));
            using(var border=new Pen(Color.FromArgb(193,210,212)))
            using(var land=new SolidBrush(Color.FromArgb(249,249,241))){
                foreach(var ring in Countries){
                    var pts=ring.Select(p=>point(p.X,p.Y)).ToArray();
                    g.FillPolygon(land,pts);g.DrawPolygon(border,pts);
                }
            }
            float radius=Math.Max(8,Math.Min(Width/58f,Height/36f));
            var centers=new PointF[targets.Length];
            using(var line=new Pen(Color.FromArgb(100,122,140))){
                for(int i=0;i<targets.Length;i++){
                    var row=LeagueData.Teams[i];var anchor=point(LeagueData.Number(row[3]),LeagueData.Number(row[2]));
                    var pos=anchor;
                    // Place separate clickable markers even for co-tenants and neighbouring Moscow clubs.
                    for(int step=0;step<240;step++){
                        double angle=step*2.4,dist=radius*.78*Math.Sqrt(step);
                        pos=new PointF(anchor.X+(float)(dist*Math.Cos(angle)),anchor.Y+(float)(dist*Math.Sin(angle)));
                        if(pos.X<radius||pos.X>Width-radius||pos.Y<radius||pos.Y>Height-radius)continue;
                        if(centers.Take(i).All(p=>(p.X-pos.X)*(p.X-pos.X)+(p.Y-pos.Y)*(p.Y-pos.Y)>5.6*radius*radius))break;
                    }
                    centers[i]=pos;targets[i]=new RectangleF(pos.X-radius,pos.Y-radius,2*radius,2*radius);
                    g.DrawLine(line,anchor,pos);g.FillEllipse(Brushes.SlateGray,anchor.X-2,anchor.Y-2,4,4);
                }
            }
            using(var pen=new Pen(Color.White,1.3f))
            using(var marker=new SolidBrush(Color.FromArgb(25,92,128)))
            using(var active=new SolidBrush(Color.FromArgb(202,77,32)))
            using(var font=new Font("Segoe UI",radius*.96f,FontStyle.Bold,GraphicsUnit.Pixel)){
                for(int i=0;i<targets.Length;i++){
                    var rect=targets[i];
                    g.FillEllipse(i==Selected?active:marker,rect);g.DrawEllipse(pen,rect);
                    TextRenderer.DrawText(g,(i+1).ToString(),font,Rectangle.Round(rect),Color.White,
                        TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
                }
            }
        }
        int Hit(Point pt){return Array.FindIndex(targets,area=>area.Contains(pt));}
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);int club=Hit(e.Location);
            if(hover==club)return;
            hover=club;Cursor=club<0?Cursors.Default:Cursors.Hand;
            hint.SetToolTip(this,club<0?"":Hockey.Clubs[club]+" · "+Arena.All[club].City);
        }
        protected override void OnMouseClick(MouseEventArgs e){
            base.OnMouseClick(e);int club=Hit(e.Location);if(club>=0 && SelectClub!=null)SelectClub(club);
        }
    }
}
