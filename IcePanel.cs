using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class IcePanel : Panel
    {
        readonly Dictionary<string,Image> portraits=new Dictionary<string,Image>();
        readonly ToolTip tip=new ToolTip();
        readonly List<KeyValuePair<Rectangle,string>> labels=new List<KeyValuePair<Rectangle,string>>();
        PeriodGame match;
        public IcePanel()
        {
            AutoScroll=false;DoubleBuffered=true;BackColor=Color.FromArgb(239,244,248);
            ResizeRedraw=true;Resize+=(s,e)=>Fit();FontChanged+=(s,e)=>Fit();
        }
        int ColumnsFor(int width){
            int minWidth=Math.Max(174,Font.Height*10);
            return width>=3*minWidth+10?3:width>=2*minWidth+10?2:1;
        }
        int Columns{get{return ColumnsFor(ClientSize.Width);}}
        int Band{get{return Font.Height+7;}}
        internal int MinimumFor(int width){return 8+3*Band+(12/ColumnsFor(width))*(2*Font.Height+12);}
        int RowSize{get{return Math.Max(2*Font.Height+12,Math.Min(98,(ClientSize.Height-3*Band-8)/(12/Columns)));}}
        void Fit(){Invalidate();}
        internal Rectangle[] Cells{get{return labels.Select(x=>x.Key).ToArray();}}
        public void ShowShift(PeriodGame game){match=game;Invalidate();}
        internal static MatchPlayer[] OnIce(PeriodGame g,int side)
        {
            var squad=g.Squad.Where(p=>p.Side==side).ToArray();
            var ids=side==0?g.HomeIceIds:g.AwayIceIds;
            if(ids!=null && ids.Length>0)return ids.Select(id=>squad.FirstOrDefault(p=>p.Id==id)).Where(p=>p!=null).ToArray();
            var names=side==0?g.HomeIce:g.AwayIce;
            if(names!=null && names.Length>0)
                return names.Select(n=>squad.FirstOrDefault(p=>n==p.Name || n==p.Name+" (вр.)")).Where(p=>p!=null).ToArray();
            if(!g.LiveModel || g.Elapsed>0)return new MatchPlayer[0];
            var bench=new ShiftRotation(squad.Where(p=>!p.Goalie).ToArray(),g.BenchProfile[side]);
            return bench.OnIce(0,0,0,null).Concat(squad.Where(p=>p.Goalie&&p.Played).Take(1)).ToArray();
        }
        Image Portrait(string id)
        {
            Image img;
            if(!portraits.TryGetValue(id,out img)){
                if(id==Path.GetFileName(id)){
                    string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits",id+".jpg");
                    if(File.Exists(file)){
                        try{using(var input=Image.FromFile(file))img=new Bitmap(input);}
                        catch(ArgumentException){}catch(IOException){}catch(OutOfMemoryException){}
                    }
                }
                portraits[id]=img;
            }
            return img;
        }
        void TextAt(Graphics g,string value,Rectangle bounds,Color color,TextFormatFlags alignment)
        {
            TextRenderer.DrawText(g,value,Font,bounds,color,alignment|TextFormatFlags.EndEllipsis|
                TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
        }
        void Card(Graphics g,MatchPlayer p,int x,int y,int width)
        {
            var bounds=new Rectangle(x,y,width-3,RowSize-3);
            bool puck=match.Period<3 && p.Id==match.Carrier;
            g.FillRectangle(puck?Brushes.LightGoldenrodYellow:Brushes.White,bounds);
            var img=Portrait(p.Id);
            var surname=p.Name.Split(' ').Last();
            int needed=TextRenderer.MeasureText(g,surname,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
            int face=Math.Min(Math.Max(28,width-18-needed),Math.Min(66,Math.Min(width/3,RowSize-9)));
            var slot=new Rectangle(x+4,y+(bounds.Height-face)/2,face,face);
            if(img!=null){
                float scale=Math.Min(slot.Width/(float)img.Width,slot.Height/(float)img.Height);
                int w=(int)(img.Width*scale),h=(int)(img.Height*scale);
                g.DrawImage(img,slot.X+(slot.Width-w)/2,slot.Y+(slot.Height-h)/2,w,h);
            }else TextAt(g,string.Concat(p.Name.Split(' ').Where(s=>s.Length>0).Select(s=>s[0]).Take(2)),slot,Color.SlateGray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            string role=p.Goalie?"ВР":p.Defender?"З":"Н";
            string number=p.Jersey>0?"№"+p.Jersey:"№ —";
            int tx=slot.Right+6,tw=Math.Max(1,bounds.Right-tx-3),mid=y+bounds.Height/2;
            TextAt(g,role+"  "+number,new Rectangle(tx,mid-Font.Height-1,tw,Font.Height+1),Color.FromArgb(24,78,109),TextFormatFlags.Left);
            TextAt(g,surname,new Rectangle(tx,mid,tw,Font.Height+2),Color.Black,TextFormatFlags.Left);
            labels.Add(new KeyValuePair<Rectangle,string>(bounds,p.Name+" · "+role+" · "+number));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);labels.Clear();if(match==null)return;
            Graphics g=e.Graphics;
            int width=ClientSize.Width,y=4+AutoScrollPosition.Y,cols=Columns,cell=(width-10)/cols;
            if(cell<28)return;
            for(int side=0;side<2;side++){
                var ice=OnIce(match,side);
                string title=Hockey.Clubs[match.TeamAt(side)]+" · "+(match.Period==3?"последняя смена":match.ClockSeconds==0?"стартовая смена":"на льду");
                TextAt(g,title,new Rectangle(5,y,width-10,Band),Color.MidnightBlue,TextFormatFlags.Left);
                y+=Band;
                var forwards=ice.Where(p=>!p.Goalie&&!p.Defender).ToArray();
                var backs=ice.Where(p=>p.Defender).ToArray();
                // Extra skaters can cover another position on a short roster.
                var ordered=forwards.Take(3).Concat(Enumerable.Repeat<MatchPlayer>(null,Math.Max(0,3-forwards.Length)))
                    .Concat(backs.Take(2)).Concat(Enumerable.Repeat<MatchPlayer>(null,Math.Max(0,2-backs.Length))).ToList();
                var cover=forwards.Skip(3).Concat(backs.Skip(2));
                foreach(var p in cover){int index=ordered.IndexOf(null);if(index>=0)ordered[index]=p;}
                ordered.Add(ice.FirstOrDefault(p=>p.Goalie)??ice.FirstOrDefault(p=>!ordered.Contains(p)));
                for(int i=0;i<ordered.Count;i++)
                    if(ordered[i]!=null)Card(g,ordered[i],5+(i%cols)*cell,y+(i/cols)*RowSize,cell);
                if(ice.Length==0)TextAt(g,"Смена в протоколе не записана",new Rectangle(6,y,width-12,30),Color.DimGray,TextFormatFlags.Left);
                y+=(6/cols)*RowSize;
            }
            var owner=match.Squad.FirstOrDefault(p=>p.Id==match.Carrier);
            string possession=match.Owner<0?"Шайба свободна":"Шайба у "+Hockey.Clubs[match.TeamAt(match.Owner)]+(owner==null?"":" · "+owner.Name);
            if(match.LiveModel && match.Elapsed>0 && match.Period<3)TextAt(g,possession,new Rectangle(5,y,width-10,Band),Color.MidnightBlue,TextFormatFlags.Left);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var pos=e.Location;
            string value=labels.FirstOrDefault(pair=>pair.Key.Contains(pos)).Value??"";
            if(tip.GetToolTip(this)!=value)tip.SetToolTip(this,value);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){tip.Dispose();foreach(var img in portraits.Values)if(img!=null)img.Dispose();}
            base.Dispose(disposing);
        }
    }
}
