using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

// Runs against the actual Windows binary of this experiment, from an isolated folder.
internal static class EpisodeScreens32
{
    [STAThread] static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var asm=Assembly.LoadFrom(Path.GetFullPath("HockeyOffice.exe"));
        var type=asm.GetType("HockeyOffice.EpisodeWindow32",true);
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var compare=type.GetMethod("Compare",flags);
        var shots=type.GetProperty("ShotCount",flags);
        using(var f=(Form)Activator.CreateInstance(type,true))
        {
            f.StartPosition=FormStartPosition.Manual;
            f.Location=new Point(-15000,-15000);
            f.ShowInTaskbar=false;
            f.Show(); Application.DoEvents();
            var tabs=(TabControl)type.GetField("Pages",flags).GetValue(f);
            int n=(int)shots.GetValue(f,null);
            if(n<1 || tabs.TabPages.Count!=3) throw new Exception("missing shots or pages");
            Directory.CreateDirectory(args[0]);
            foreach(int width in new[]{1090,820})
            {
                f.ClientSize=new Size(width,width==820?570:710);
                for(int i=0;i<3;i++)
                {
                    tabs.SelectedIndex=i; Application.DoEvents();
                    var grid=tabs.SelectedTab.Controls.OfType<DataGridView>().Single();
                    if(grid.Rows.Count==0 || (i==1 && grid.Rows.Count!=16)) throw new Exception("table");
                    using(var image=new Bitmap(f.Width,f.Height))
                    {
                        f.DrawToBitmap(image,new Rectangle(Point.Empty,f.Size));
                        image.Save(Path.Combine(args[0],"lab-"+width+"-"+i+".png"),ImageFormat.Png);
                    }
                }
            }
            compare.Invoke(f,new object[]{1,1,42191});
            if((int)shots.GetValue(f,null)!=0) throw new Exception("same club");
            compare.Invoke(f,new object[]{0,1,42191});
            if((int)shots.GetValue(f,null)!=n) throw new Exception("repeat");
            Console.WriteLine("PASS 3 pages x 2 widths, same club, repeat, shots="+n);
            f.Close();
        }
    }
}
