using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using HockeyOffice;

internal static class IpScreens
{
    static void Snap(Form f,string file,int percent)
    {
        f.StartPosition=FormStartPosition.Manual;
        f.Location=new Point(-5000,0);
        f.Show();
        if(percent!=100)
        {
            float factor=percent/100f;
            f.Scale(new SizeF(factor,factor));
            Fonts(f,factor);
        }
        Application.DoEvents();f.Refresh();
        using(var b=new Bitmap(f.ClientSize.Width,f.ClientSize.Height))
        using(var all=new Bitmap(f.Width,f.Height))
        {
            f.DrawToBitmap(all,new Rectangle(Point.Empty,f.Size));
            var origin=f.PointToScreen(Point.Empty);
            using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(all,f.Left-origin.X,f.Top-origin.Y);
            b.Save(file,ImageFormat.Png);
        }
        Inspect(f);
        Console.WriteLine("PASS "+Path.GetFileName(file)+" "+f.ClientSize+" "+f.DeviceDpi+" dpi, scale "+percent);
        f.Hide();
    }
    static void Fonts(Control c,float factor)
    {
        foreach(Control item in c.Controls)Fonts(item,factor);
        c.Font=new Font(c.Font.FontFamily,c.Font.Size*factor,c.Font.Style);
    }
    static void Inspect(Control c)
    {
        foreach(Control item in c.Controls)
        {
            if(!item.Visible)continue;
            if(item is Button || item is Label || item is ComboBox || item is NumericUpDown || item is TextBox)
            {
                if(item.Left<0 || item.Right>c.ClientSize.Width+1 || item.Bottom>c.ClientSize.Height+1)
                    throw new Exception("control bounds "+item.GetType().Name+" "+item.Bounds+" vs "+c.ClientSize);
            }
            Inspect(item);
        }
    }
    [STAThread] public static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var folder=Directory.CreateDirectory(args[0]).FullName;
        using(var room=IpChecks.Create(Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop"),4))
        foreach(int percent in new[]{100,125,150})
        {
            using(var f=new CoopLobby())
            {
                f.Tabs.SelectedTab=f.Tabs.TabPages["IP"];
                Snap(f,Path.Combine(folder,"lobby-"+percent+".png"),percent);
            }
            using(var f=new IpAccess(room))
            {
                // A public capture must not contain a host address or invitation.
                var bind=f.Controls.OfType<FlowLayoutPanel>().SelectMany(r=>r.Controls.OfType<ComboBox>()).Single();
                bind.SelectedIndex=bind.Items.Count-1;
                Snap(f,Path.Combine(folder,"host-"+percent+".png"),percent);
            }
        }
    }
}
