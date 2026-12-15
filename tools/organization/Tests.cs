using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Text;
namespace HockeyOffice.Launcher
{
    internal static class Tests
    {
        static void Assert(bool ok,string label)
        {
            if (!ok) throw new Exception(label);
            Console.WriteLine("OK  "+label);
        }
        static void Reject(Action operation,string label)
        {
            try { operation(); }
            catch(InvalidDataException ex) {Console.WriteLine("OK  "+label+" / "+ex.Message);return;}
            throw new Exception("Accepted "+label);
        }
        static void Capture(Form f,string file)
        {
            f.Show();
            Application.DoEvents();
            using (var bmp=new Bitmap(f.Width,f.Height))
            {
                f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));
                bmp.Save(file);
            }
            f.Hide();
        }
        static void Isolated(Catalog c, Build b, string root)
        {
            string local=Path.Combine(root,"Isolated");
            Directory.CreateDirectory(local);
            string exe=Path.Combine(c.Folder(b),"HockeyOffice.exe");
            c.Start(b.id,local);
            Process game=null;
            try
            {
                for (int i=0;i<100;i++)
                {
                    Thread.Sleep(150);
                    if (game==null) game=Process.GetProcessesByName("HockeyOffice").FirstOrDefault(p=>
                        String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase));
                    if (game==null) continue;
                    game.Refresh();
                    if (game.MainWindowHandle!=IntPtr.Zero && game.MainWindowTitle.Contains("0.41.9") && game.Responding) break;
                }
                Assert(game!=null && !game.HasExited && game.MainWindowHandle!=IntPtr.Zero &&
                       game.MainWindowTitle.Contains("0.41.9") && game.Responding,
                       "isolated window "+(game==null?"not found":game.MainWindowTitle));
            }
            finally
            {
                if (game!=null && !game.HasExited)
                {
                    game.CloseMainWindow();
                    if (!game.WaitForExit(3500)) game.Kill();
                    game.Dispose();
                }
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                Console.OutputEncoding=Encoding.UTF8;
                Application.SetCompatibleTextRenderingDefault(false);
                string project=Path.GetFullPath(args[0]);
                string root=Path.Combine(Application.StartupPath,"check-"+Guid.NewGuid().ToString("N").Substring(0,8));
                Console.WriteLine(root);
                var c=new Catalog(Path.Combine(root,"Game"));
                string zip=Path.Combine(project,@"Work-0419\artifacts\HockeyOffice-Windows-0.41.9.zip");
                string pv=Path.Combine(project,@"Work-042-Preview\artifacts\HockeyOffice-Windows-0.41.9-G5-Preview.zip");
                var a=c.Install(zip,Package.ReadManifest(Path.Combine(Path.GetDirectoryName(zip),"SHA256-0.41.9.txt"),zip));
                string manifest=Path.Combine(root,"preview.json");
                File.WriteAllText(manifest,"{\"file\":\""+Path.GetFileName(pv)+"\",\"zipSha256\":\""+Catalog.Preview+"\"}");
                var b=c.Install(pv,Package.ReadManifest(manifest,pv));
                Assert(c.Read().current==a.id && c.Read().previous==null && c.Read().versions.Count==2,"install without switch");
                Assert(a.productVersion==b.productVersion && a.exeSha256!=b.exeSha256 &&
                    Catalog.Saves(a)!=Catalog.Saves(b) && a.entry=="Start-G41.cmd" && b.entry=="Start-Preview.cmd","identities / profiles");
                c.Verify(a);
                c.Verify(b);
                using (var f=new Manager(c))
                {
                    Assert(f.Selected.id==a.id && f.Versions.Items.Count==2,"accepted selection");
                    Capture(f,Path.Combine(root,"Launcher.png"));
                    f.Versions.SelectedIndex=1;
                    Assert(f.Selected.id==b.id && f.TitleLine.Text==b.version && f.ProfileLine.Text.Contains(b.profile)
                        && f.FolderLine.Text.Contains(b.id) && c.Read().current==a.id,"preview selection without switching");
                    Capture(f,Path.Combine(root,"Preview.png"));
                }
                using (var f=new ImportPrompt(new Manifest{file=Path.GetFileName(pv),zipSha256=Catalog.Preview,version=b.version},manifest))
                    Capture(f,Path.Combine(root,"Import.png"));
                string reg=Path.Combine(c.Game,"versions.json");
                string before=Package.Hash(reg);
                Reject(()=>c.Install(pv,new Manifest {file=Path.GetFileName(pv),zipSha256=Catalog.Stable}),"wrong SHA");
                string bad=Path.Combine(root,"bad.zip");
                using(var fs=File.Create(bad))
                using(var z=new ZipArchive(fs,ZipArchiveMode.Create))
                {
                    z.CreateEntry("HockeyOffice.exe");
                    z.CreateEntry("VERSION");
                    z.CreateEntry("../escape");
                }
                Reject(()=>c.Install(bad,new Manifest{file="bad.zip",zipSha256=Package.Hash(bad)}),"unsafe name");
                Assert(Package.Hash(reg)==before && !Directory.GetFileSystemEntries(Path.Combine(c.Game,"Staging")).Any(),"atomic failure");
                string update=Path.Combine(root,"HockeyOffice-Windows-test.zip");
                File.Copy(pv,update);
                using(var fs=File.Open(update,FileMode.Open,FileAccess.ReadWrite))
                using(var z=new ZipArchive(fs,ZipArchiveMode.Update)) z.CreateEntry("test-note.txt");
                var next=new Manifest {file=Path.GetFileName(update),version="test",zipSha256=Package.Hash(update)};
                var x=c.Install(update,next);
                Assert(x.status=="candidate" && x.entry=="HockeyOffice.exe" && x.profile!=b.profile &&
                    c.Read().current==a.id && c.Install(update,next).id==x.id && c.Read().versions.Count==3,"new ZIP / duplicate");
                c.Switch(x.id);
                Assert(c.Read().previous==a.id && c.Read().accepted==a.id && c.Read().current==x.id,"switch pointer");
                File.WriteAllText(Path.Combine(c.Folder(x),"Sound","goal.mp3"),"");
                Assert(c.Switch(null).id==a.id && c.Read().current==a.id && c.Read().previous==x.id,"rollback from damaged candidate");
                Reject(()=>c.Switch(x.id),"missing resource");
                Assert(c.Read().current==a.id && File.Exists(Path.Combine(c.Folder(b),b.entry)), "retained original builds");
                if (args.Contains("--launch")) Isolated(c,b,root);
                return 0;
            }
            catch(Exception e) {Console.Error.WriteLine(e);return 1;}
        }
    }
}
