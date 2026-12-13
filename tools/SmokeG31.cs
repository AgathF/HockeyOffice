// Launch the release executable's single-player entry point in a new private home.
// Only .NET Framework assemblies are referenced, no game code is included here.
using System;
using System.IO;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;

internal class SmokeG31
{
    static object Field(object obj,string name)
    {
        return obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(obj);
    }
    static void Check(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
    static int Count(object game)
    {
        return ((IEnumerable)Field(game,"Players")).Cast<object>().Count(p=>
            (int)Field(p,"Team")>=0 && (string)Field(Field(p,"Profile31"),"Map")!="??????");
    }
    [STAThread] public static void Main(string[] args)
    {
        var path=Path.GetFullPath(args[0]);
        var mode=args[1];
        var folder=Directory.CreateDirectory(args[2]).FullName;
        var home=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
        int expected=mode=="archive"?373:mode=="strict"?97:0;
        var located=Path.Combine(Path.GetDirectoryName(path),"Host",mode,"opening.ho31");
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",expected>0?located:null);
        var asm=Assembly.LoadFrom(path);
        Check(asm.GetName().Version.ToString()=="0.41.5.0","build");
        Check(!asm.GetManifestResourceNames().Any(x=>x=="skills-start.csv"||x=="sources.csv"||x=="position-fit.csv"||x.EndsWith(".ho31")),"embedded research");
        string slot=null;
        using(var timer=new Timer {Interval=160})
        {
            timer.Tick+=(o,e)=>{
                var office=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Visible && f.GetType().Name=="Office");
                if(office==null)return;
                timer.Stop();
                try
                {
                    var game=Field(office,"game");
                    slot=(string)Field(office,"activeSave");
                    Check(Count(game)==expected && (int)Field(game,"ProfileSchema31")==1,"initial roles");
                    var roster=(ListView)Field(office,"roster");
                    Check(roster.Items.Count>0,"empty roster");
                    var people=roster.Items.Cast<ListViewItem>().Select(row=>row.Tag);
                    var p=people.FirstOrDefault(x=>(string)Field(Field(x,"Profile31"),"Map")!="??????")??people.First();
                    office.GetType().GetMethod("OpenProfile",BindingFlags.NonPublic|BindingFlags.Instance)
                        .Invoke(office,new object[]{p,null});
                    Application.DoEvents();
                    var card=Application.OpenForms.Cast<Form>().Last(x=>x!=office && x.Text.Contains((string)Field(p,"Name")));
                    using(var bmp=new Bitmap(card.Width,card.Height))
                    {
                        card.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                        bmp.Save(Path.Combine(folder,"release-"+mode+".png"),ImageFormat.Png);
                    }
                    card.Close();office.Close();
                }
                catch(Exception ex){Console.WriteLine("FAIL "+ex);Environment.Exit(1);}
            };
            Application.Idle+=(o,e)=>{if(!timer.Enabled && slot==null)timer.Start();};
            asm.EntryPoint.Invoke(null,new object[]{new string[0]});
        }
        Check(slot!=null && File.Exists(slot) && Path.GetFullPath(slot).StartsWith(home,StringComparison.OrdinalIgnoreCase),"private save");
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
        object read=asm.GetType("HockeyOffice.Saves").GetMethod("Read").Invoke(null,new object[]{slot});
        Check(Count(read)==expected,"reopen without external data");
        Console.WriteLine("PASS 0.41.5 "+mode+" entry point, roster, profile, save and independent reload. KHL roles "+expected);
    }
}
