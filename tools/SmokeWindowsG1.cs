// Exercise the actual Windows EXE via its WinForms entry form. The injected
// save delegate directs both the profile and every autosave to a test folder.
using System;
using System.IO;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;

internal class SmokeWindowsG1
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    static object Field(object obj, string name) { return obj.GetType().GetField(name, Flags).GetValue(obj); }
    static object Call(object obj, string name, params object[] args) {
        return obj.GetType().GetMethod(name, Flags).Invoke(obj, args);
    }
    static void Check(bool success, string issue) { if (!success) throw new Exception(issue); }
    static void Capture(Form f, string name) {
        Application.DoEvents();
        using (var bitmap = new Bitmap(f.Width, f.Height)) {
            f.DrawToBitmap(bitmap, new Rectangle(0,0,f.Width,f.Height));
            bitmap.Save(Path.Combine(output, name + ".png"), ImageFormat.Png);
        }
        Console.WriteLine("{0} {1} {2}x{3}", name, f.Text, f.Width, f.Height);
    }
    static string output;
    static Form Open(Type type, string folder) {
        Directory.CreateDirectory(folder);
        Func<int,string> slot = i => Path.Combine(folder, "club-" + i + ".xml");
        Console.WriteLine("Creating isolated Office"); var office = (Form)Activator.CreateInstance(type, Flags, null, new object[] {slot, null}, null);
        Console.WriteLine("Showing"); office.Show();
        Application.DoEvents();
        return office;
    }
    static Form Child(Form f) {
        Application.DoEvents();
        return Application.OpenForms.Cast<Form>().Last(x => x!=f && x.Visible);
    }
    [STAThread] static int Main(string[] args) {
        output = Path.GetFullPath(args[2]);
        Directory.CreateDirectory(output);
        string temporary = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        string career = Path.Combine(temporary,"career");
        Directory.CreateDirectory(career);
        File.Copy(args[1], Path.Combine(career, "club-0.xml"));
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try {
            using(var timer = new System.Threading.Timer(o=> {Console.WriteLine("Watchdog: test exceeded 90s"); Environment.Exit(4);},null,90000,-1)) { var executable = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            Console.WriteLine("EXE " + executable.FullName);
            Type type = executable.GetType("HockeyOffice.Office",true);
            using (var fresh = Open(type, Path.Combine(temporary,"new"))) {
                Check((int)Field(Field(fresh,"game"), "Day")==0, "fresh career");
                Console.WriteLine("Fresh advance"); Call(fresh,"ManualDay",fresh); Console.WriteLine("Advanced");
                Application.DoEvents();
                Check((int)Field(Field(fresh,"game"),"Day")==1,"fresh day");
                Console.WriteLine("Fresh close"); fresh.Close(); Console.WriteLine("Fresh closed");
            }
            int next;
            using (var f = Open(type,career)) {
                var game = Field(f,"game");
                int day = (int)Field(game,"Day");
                Check(day >= 365 && (int)Field(game,"Club")==0, "fixture should be SKA after rollover");
                var zoom = (ComboBox)Field(f, "zoom");
                f.ClientSize = new Size(1040,690); zoom.SelectedIndex=1;
                Capture(f, "office-100");
                f.ClientSize = new Size(1280,800); zoom.SelectedIndex=2;
                Capture(f, "office-125");
                var all = ((IEnumerable)Field(game,"Games")).Cast<object>().ToArray();
                var player = ((IEnumerable)Field(game,"Players")).Cast<object>().First(x => (int)Field(x,"Team")==0);
                var pages=(TabControl)Field(f,"pages");
                pages.SelectedIndex = 4;
                var panel=((LinkLabel)Field(f,"journal")).Parent;
                var pieces=panel.Controls.OfType<LinkLabel>().ToArray();
                var expected=((IEnumerable)Field(game,"News")).Cast<object>().Where(n=>(int)Field(n,"Day")==day).Reverse().Select(n=>"•  "+Field(n,"Text"));
                var daily=string.Join("\r\n\r\n",expected.ToArray());
                Check(!string.IsNullOrEmpty(daily) && string.Concat(pieces.Select(p=>p.Text))==daily,"lost daily news");
                Console.WriteLine("News {0} blocks {1} links",pieces.Length,pieces.Sum(p=>p.Links.Count));
                Check(pieces.All(p=>p.Links.Count<=30),"too many links per control");
                if(day==1826) Check(pieces.Length>1 && pieces.Sum(p=>p.Links.Count)>32,"missing links");
                Capture(f,"news-125");
                f.ClientSize=new Size(1040,690);zoom.SelectedIndex=1;Capture(f,"news-100");
                var news=(ComboBox)Field(f,"newsDay");
                news.SelectedIndex=1;Application.DoEvents();news.SelectedIndex=0;Application.DoEvents();
                Check(string.Concat(panel.Controls.OfType<LinkLabel>().Select(p=>p.Text))==daily,"switch news date");
                pages.SelectedIndex=0;
                Console.WriteLine("Deferred after main screen {0}/{1}",all.Count(g=>(bool)g.GetType().GetProperty("DetailsParkedG1",Flags).GetValue(g,null)),all.Length);
                // Lineup previews may access the previous three games per side.
                // Park those too before verifying that the history view opens none.
                foreach(var g in all) Call(g,"ParkDetailsG1");
                var sw = Stopwatch.StartNew();
                Call(f,"OpenPlayerHistory",player);
                Form child = Child(f);
                Console.WriteLine("History first open {0} ms", sw.ElapsedMilliseconds);
                Capture(child, "history");
                child.Close();
                int closed = all.Count(g=>(bool)g.GetType().GetProperty("DetailsParkedG1",Flags).GetValue(g,null));
                Console.WriteLine("Deferred after opening player history {0}/{1}", closed, all.Length);
                Check(closed == all.Length, "unexpected expansion");
                Call(f,"OpenLeague");
                child = Child(f);
                Capture(child, "league");
                child.Close();
                Call(f,"OpenStats41");
                child = Child(f);
                Capture(child,"stats");
                child.Close();
                foreach(int i in new [] { 0,all.Length/2,all.Length-1 }) {
                    Call(f,"OpenRink",f,all[i]);
                    child = Child(f);
                    var bar = child.Controls.OfType<TrackBar>().Single();
                    Check(bar.Maximum > 20, "replay timeline");
                    bar.Value=bar.Maximum/2;
                    Capture(child,"ice-"+(i+1));
                    bar.Value=bar.Maximum;
                    Application.DoEvents();
                    child.Close();
                }
                sw.Restart();
                Call(f,"ManualDay",f);
                Application.DoEvents();
                next = day + 1;
                Check((int)Field(game, "Day")==next, "advance after replay");
                Console.WriteLine("Actual day including autosave & refresh {0} ms", sw.ElapsedMilliseconds);
                f.Close();
            }
            using(var again = Open(type,career)) {
                Check((int)Field(Field(again,"game"),"Day")==next, "reload after manual day");
                again.Close();
            }
            Console.WriteLine("PASS new, day, history, league, stats, three rink windows, manual day and reload "+next);
            return 0; }
        } catch(Exception e) { Console.WriteLine(e); return 1; }
        finally { Directory.Delete(temporary,true); }
    }
}




