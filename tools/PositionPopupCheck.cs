using System;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using HockeyOffice;
using System.Runtime.InteropServices;
class PopupTest
{
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int m,IntPtr wp,IntPtr lp);
    [STAThread] static int Main()
    {
        Application.EnableVisualStyles();
        using (var f=new Form{ FormBorderStyle=FormBorderStyle.None, ShowInTaskbar=false, StartPosition=FormStartPosition.Manual,ClientSize=new Size(454,194)})
        using (var map=new PositionMap{ Dock=DockStyle.Fill })
        {
            f.Controls.Add(map);
            map.SetProfile(PositionFit.Natural,PositionFit.Unknown,PositionFit.Unknown,PositionFit.Unknown,PositionFit.Unknown,PositionFit.Unknown);
            var p=map.SpotCenter(0);
            f.Location=Point.Subtract(Cursor.Position,new Size(p));
            var tip=(ToolTip)typeof(PositionMap).GetField("hint",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(map);
            int popups=0;
            tip.Popup+=(s,e)=>{ popups++;Console.WriteLine("Popup: "+tip.GetToolTip(map)); };
            f.Show();
            Application.DoEvents();
            var pos=map.PointToClient(Cursor.Position);Console.WriteLine("local mouse "+pos+" vs "+p);
            for(int i=0;i<6;i++) {
                SendMessage(map.Handle,0x200,IntPtr.Zero,(IntPtr)((p.X+i)|(p.Y<<16)));
                Application.DoEvents();Thread.Sleep(10);
            }
            var sw=Stopwatch.StartNew();
            while(sw.ElapsedMilliseconds<650 && popups==0){Application.DoEvents();Thread.Sleep(5);}
            Console.WriteLine("Display popups="+popups+" text="+tip.GetToolTip(map));
            map.ClearProfile();Application.DoEvents();
            bool ok=popups>0 && string.IsNullOrEmpty(tip.GetToolTip(map));
            f.Close(); return ok?0:1;
        }
    }
}
