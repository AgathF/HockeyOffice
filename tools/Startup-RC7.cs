// Invoke only the two offline Windows entry points from a clean unpacked ZIP.
// Run as a separate .NET Framework executable. No guest or LAN calls.
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Windows.Forms;

public sealed class StartupRC7 : MarshalByRefObject
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static object Field(object obj,string key) { return obj.GetType().GetField(key,Flags).GetValue(obj); }

    public void Open(string exe,string home,bool legacy)
    {
        if(Directory.GetFileSystemEntries(home).Length!=0) throw new InvalidDataException("Empty profile required");
        Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
        bool picked=false,complete=false;
        using(var timer=new Timer{Interval=150})
        {
            timer.Tick+=delegate {
                try
                {
                    var w=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible);
                    if(w==null)return;
                    if(w.GetType().Name=="ChooseLeague73" && !picked)
                    {
                        picked=true;
                        if(!w.Text.Contains(legacy?"RC6 Staff":"RC10 Integration"))throw new Exception("Wrong engine "+w.Text);
                        if(legacy)
                        {
                            timer.Stop();complete=true;
                            Console.WriteLine("PASS comparison entry point "+w.Text);
                            w.DialogResult=DialogResult.Cancel;
                            return;
                        }
                        ((Button)Field(w,"lower")).PerformClick();
                        var grid=(DataGridView)Field(w,"table");
                        if(grid.Rows.Count!=30)throw new Exception("Missing clubs");
                        grid.CurrentCell=grid.Rows[3].Cells[0];
                        w.AcceptButton.PerformClick();
                    }
                    else if(w.GetType().Name=="Office" && picked)
                    {
                        timer.Stop();
                        string slot=(string)Field(w,"activeSave");
                        object c=Field(w,"game");
                        if(!slot.StartsWith(home+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) ||
                            !File.Exists(slot) || (int)Field(c,"Day")!=0 || (int)Field(c,"ProfileSchema31")!=3 ||
                            !w.Text.Contains("24/17") || (int)Field(c,"Club")<22 || (int)Field(c,"Club")>=52)
                            throw new Exception("Wrong slot or profile");
                        complete=true;
                        Console.WriteLine("PASS RC10 VHL solo office, day 0, schema 3, isolated save");
                        w.Close();
                    }
                }
                catch(Exception e){Console.Error.WriteLine(e);Environment.Exit(2);}
            };
            Application.Idle+=delegate {if(!complete && !timer.Enabled)timer.Start();};
            AppDomain.CurrentDomain.ExecuteAssembly(exe,new string[0]);
            if(!complete)throw new Exception("No verified start");
        }
    }

    [STAThread] public static void Main(string[] args)
    {
        var dir=AppDomain.CurrentDomain.BaseDirectory;
        string host=Path.Combine(dir,"HockeyOffice.exe");
        var type=Assembly.LoadFile(host).GetType("HockeyOffice.Legacy344",true);
        string previous=(string)type.GetMethod("VerifiedFile",Flags).Invoke(null,null);
        using(var timeout=new System.Threading.Timer(x=>Environment.Exit(3),null,90000,-1))
        foreach(bool old in new[]{true,false})
        {
            string root=Directory.CreateDirectory(Path.Combine(args[0],old?"old":"new")).FullName;
            var domain=AppDomain.CreateDomain("isolated",null,new AppDomainSetup {ApplicationBase=dir});
            try
            {
                var probe=(StartupRC7)domain.CreateInstanceFromAndUnwrap(typeof(StartupRC7).Assembly.Location,typeof(StartupRC7).FullName);
                probe.Open(old?previous:host,root,old);
            }
            finally {AppDomain.Unload(domain);}
        }
    }
}
