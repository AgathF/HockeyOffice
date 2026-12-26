using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class YouthDesk9Test
    {
        [STAThread] static int Main()
        {
            string dir=Directory.CreateDirectory("artifacts/qa-youth9").FullName;
            string home=Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using(var owner=new Office(i=>Path.Combine(home,"career"+i+".xml")))
                owner.ProbeYouth9(dir);
            return 0;
        }
    }

    internal partial class Office
    {
        internal void ProbeYouth9(string dir)
        {
            game=Career.New(0,5126,true);
            using(var f=YouthMarketWindow9(null,out var reload))
            {
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-2800,0);
                f.Show();Application.DoEvents();
                var grid=(DataGridView)f.Controls.Find("YouthGrid9",true).Single();
                var box=(TextBox)f.Controls.Find("YouthSearch9",true).Single();
                var pos=(ComboBox)f.Controls.Find("YouthRole9",true).Single();
                int n=grid.Rows.Count;
                if(n<700)throw new Exception("Empty market");
                foreach(var size in new[]{new Size(1120,680),new Size(860,575)})
                {
                    f.ClientSize=size;
                    ScoutingV2Smoke.Capture(f,Path.Combine(dir,"market-"+size.Width+".png"));
                    if(grid.Height<115)throw new Exception("Insufficient roster height");
                }
                pos.SelectedIndex=3;
                if(grid.Rows.Count==0 || grid.Rows.Cast<DataGridViewRow>().Any(x=>x.Cells[2].Value.ToString()!="Вратарь"))throw new Exception("goalies");
                box.Text="Missing player___";
                if(grid.Rows.Count!=0)throw new Exception("search");
                var player=game.Youth41.First(p=>p.Team==game.Club);
                ((Action<string>)f.Tag)(player.Id);
                reload();
                if(grid.Rows.Count!=n || grid.CurrentRow.Cells[0].Value.ToString()!=player.Name)throw new Exception("focus");
                Console.WriteLine("PASS youth market · rows {0}, two sizes, role, empty, focus",n);
                f.Close();
            }
        }
    }
}
