using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Side by side demo generated directly from a local game. This tool is
    // compiled only for the test runner. No footage or auxiliary images needed.
    internal static class MotionClip
    {
        // Bind to the actual game's internal renderer when this probe is compiled
        // next to a Windows EXE as well as when compiled into Study.
        private delegate void PaintIce(Graphics g,Rectangle bounds,PeriodGame match,int frame,int mode,float fraction);
        static readonly PaintIce Paint=(PaintIce)Delegate.CreateDelegate(typeof(PaintIce),
            typeof(PeriodGame).Assembly.GetType("HockeyOffice.RinkBoard",true)
                .GetMethod("Draw",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static));
        const int W=1240,H=406;
        static readonly Color Ink=Color.FromArgb(17,41,61), Mint=Color.FromArgb(73,219,189);
        private static void Caption(Graphics g, string s, int x, int y, int px, Color color, bool bold=false)
        {
            using(var f=new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(color)) g.DrawString(s,f,b,x,y);
        }
        private static void Scene(Graphics g, PeriodGame m,int frame,float t,int tick)
        {
            g.Clear(Ink);
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Caption(g,"Без сглаживания",24,12,22,Color.White,true);
            Caption(g,"Плавно",644,12,22,Mint,true);
            Caption(g,"Шаг 5 с   ·   "+MatchPlayer.Clock((frame+1)*5),394,17,16,Color.FromArgb(187,212,226));
            Caption(g,"Тот же матч   ·   ×5",1050,17,16,Color.FromArgb(187,212,226));
            using(var surface=new Bitmap(1360,952))
            using(var board=Graphics.FromImage(surface))
            {
                board.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                for(int side=0;side<2;side++)
                {
                    board.Clear(Color.White);
                    Paint(board,new Rectangle(0,0,1360,952),m,frame,0,side==0?1:t);
                    g.FillRectangle(Brushes.White,16+side*616,56,592,280);
                    g.DrawImage(surface,new Rectangle(16+side*616,56,592,273),new Rectangle(42,122,1276,588),GraphicsUnit.Pixel);
                }
            }
            Caption(g,Hockey.Clubs[m.Home],20,351,19,Color.FromArgb(122,202,238),true);
            Caption(g,Hockey.Clubs[m.Visitors],139,351,19,Color.FromArgb(255,154,144),true);
            Caption(g,"HockeyOffice   /   0.41.7   •   Motion",924,353,16,Color.FromArgb(187,212,226));
            int left=370;
            g.FillRectangle(Brushes.SlateGray,left,365,506,3);
            using(var brush=new SolidBrush(Mint))
                g.FillRectangle(brush,left,365,506f*(tick+1)/200,3);
        }

        // Encode all frames against the same palette to avoid colour shimmer.
        private static Color[] Palette()
        {
            var palette=new List<Color>();
            Color[] accents={Color.FromArgb(17,103,134),Color.FromArgb(179,64,55),
                Color.FromArgb(156,194,215),Color.FromArgb(221,162,165), Ink, Mint,
                Color.FromArgb(122,202,238),Color.FromArgb(255,154,144),
                Color.FromArgb(187,212,226),Color.Black, Color.SlateGray,Color.FromArgb(162,186,198)};
            foreach(Color c in accents)
            {
                for(int i=0;i<13;i++) palette.Add(Tint(c,Color.White,i/12.0));
                for(int i=1;i<8;i++) palette.Add(Tint(c,Ink,i/8.0));
            }
            for(int j=0;j<16;j++) palette.Add(Tint(Ink,Color.White,j/15.0));
            return palette.ToArray();
        }
        static Color Tint(Color a,Color b,double t)
        {
            return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
        }
        static readonly Color[] Colors=Palette();
        static readonly int[] Lookup=new int[32768];
        static byte Index(int pixel)
        {
            int r=(pixel>>16)&255, g=(pixel>>8)&255,b=pixel&255;
            int k=((r>>3)<<10)|((g>>3)<<5)|(b>>3);
            if(Lookup[k]!=0) return (byte)(Lookup[k]-1);
            int best=int.MaxValue, winner=0;
            for(int i=0;i<Colors.Length;i++)
            {
                var c=Colors[i]; int dr=r-c.R,dg=g-c.G,db=b-c.B;
                int diff=dr*dr+dg*dg+db*db;
                if(diff<best){best=diff;winner=i;}
            }
            Lookup[k]=winner+1;
            return (byte)winner;
        }

        internal static void Save(PeriodGame m,int first,string path)
        {
            using(var file=new BinaryWriter(File.Create(path)))
            using(var rgb=new Bitmap(W,H,PixelFormat.Format32bppRgb))
            using(var g=Graphics.FromImage(rgb))
            using(var frame=new Bitmap(W,H,PixelFormat.Format8bppIndexed))
            {
                file.Write(Encoding.ASCII.GetBytes("GIF89a"));
                file.Write((ushort)W);file.Write((ushort)H);file.Write((byte)247);file.Write((ushort)0);
                var pal=frame.Palette;
                for(int i=0;i<256;i++)
                {
                    var c=Colors[i]; pal.Entries[i]=c;
                    file.Write(c.R);file.Write(c.G);file.Write(c.B);
                }
                frame.Palette=pal;
                file.Write(new byte[]{0x21,0xff,11});
                file.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                file.Write(new byte[]{3,1,0,0,0});
                var data=new int[W*H]; var output=new byte[W*H];
                var rect=new Rectangle(0,0,W,H);
                for(int tick=-1;tick<200;tick++)
                {
                    if (tick<0) Scene(g,m,first,1,tick);
                    else Scene(g,m,first+1+tick/25,(tick%25+1)/25f,tick);
                    if(tick==12) rgb.Save(Path.ChangeExtension(path,"png"),ImageFormat.Png);
                    var a=rgb.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                    Marshal.Copy(a.Scan0,data,0,data.Length); rgb.UnlockBits(a);
                    for(int i=0;i<data.Length;i++)output[i]=Index(data[i]);
                    var b=frame.LockBits(rect,ImageLockMode.WriteOnly,PixelFormat.Format8bppIndexed);
                    Marshal.Copy(output,0,b.Scan0,output.Length);frame.UnlockBits(b);
                    using(var ms=new MemoryStream())
                    {
                        frame.Save(ms,ImageFormat.Gif);
                        byte[] bytes=ms.ToArray();
                        int at=13+(((bytes[10]&128)==0)?0:3*(2<<(bytes[10]&7)));
                        while(bytes[at]==0x21)
                        {
                            at+=2;
                            while(bytes[at]>0)at+=bytes[at]+1;
                            at++;
                        }
                        if(bytes[at]!=44)throw new IOException("GIF image");
                        byte delay=(byte)(tick<0?40:tick==199?44:4);
                        file.Write(new byte[]{33,249,4,4,delay,0,0,0});
                        file.Write(bytes,at,9); file.Write((byte)(bytes[at+9]&0x40));
                        int start=at+10+(((bytes[at+9]&128)==0)?0:3*(2<<(bytes[at+9]&7)));
                        file.Write(bytes,start,bytes.Length-1-start);
                    }
                }
                file.Write((byte)59);
            }
        }
    }
}
