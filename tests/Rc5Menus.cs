using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Rc5Menus
    {
        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            try
            {
                if(string.IsNullOrEmpty(root) || !Directory.Exists(root))throw new InvalidDataException("Temporary profile required");
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using(var f=new Office(i=>Path.Combine(root,"ui-"+i+".xml")){Opacity=0,ShowInTaskbar=false})
                {
                    f.Show();
                    Application.DoEvents();
                    f.CheckMenus87();
                    f.Close();
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void CheckMenus87()
        {
            void Check(bool ok,string s)
            {
                if(!ok)throw new InvalidDataException(s);
                Console.WriteLine("PASS "+s);
            }
            var p=game.Players.First(x=>x.Team==game.Club && !x.Relief && !x.Retired && game.ListingView87(x).Issue==null);
            FocusRoster42(p);
            Application.DoEvents();
            tradeButton82.PerformClick();
            var menu=currentActions42;
            Check(menu!=null && (string)menu.Tag==p.Id,"roster button · "+p.Name);
            var captions=menu.Items.Cast<ToolStripItem>().Select(x=>x.Text).ToArray();
            foreach(string prefix in new[]{"Предложить продажу","Выставить на обмен","Выставить в список отказов"})
                Check(captions.Any(t=>t.StartsWith(prefix,StringComparison.Ordinal)),prefix);
            menu.Close();
            var v=game.ListingView87(p);
            Order Make(string kind)=>Order.Local(game,kind,p.Id);
            Order Dialog(bool post)
            {
                bool inspected=false;
                using(var timer=new Timer{Interval=80})
                {
                    timer.Tick+=(s,e)=>{
                        var dlg=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f!=this && f.Text.StartsWith("Предложить продажу"));
                        if(dlg==null)return;
                        timer.Stop();
                        var panel=dlg.Controls.OfType<TableLayoutPanel>().Single();
                        if(post)
                        {
                            var button=panel.Controls.OfType<FlowLayoutPanel>().SelectMany(r=>r.Controls.OfType<Button>()).Single(b=>b.Text.StartsWith("Разместить"));
                            inspected=true;
                            button.PerformClick();
                        }
                        else
                        {
                            inspected=panel.Controls.OfType<DataGridView>().Single().Rows.Count==v.Rows.Length;
                            dlg.Close();
                        }
                    };
                    timer.Start();
                    var result=ListingDesk87.Show(this,v,true,Make,()=>{});
                    Check(inspected,post?"post dialog":"comparison grid · "+v.Rows.Length);
                    return result;
                }
            }
            var cmd=Dialog(true);
            Check(cmd?.Kind=="post87" && cmd.Years==28 && Decision231.Local(game,cmd).Ok,"dialog to shared decision");
            v=game.ListingView87(p);
            Check(Dialog(false)==null && p.Team==game.Club,"closing comparison keeps player");
        }
    }
}
