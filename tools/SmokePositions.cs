// Load both actual entry points from a freshly unpacked test ZIP.
// The Application.Idle callback is confined to this WinForms message loop.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

internal static class SmokePositions
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static object Field(object obj,string field) {return obj.GetType().GetField(field,Instance).GetValue(obj);}
    static void Check(bool ok,string detail) {if(!ok) throw new Exception(detail);}

    static IEnumerable<Control> Descend(Control parent)
    {
        foreach(Control item in parent.Controls)
        {
            yield return item;
            foreach(Control child in Descend(item))yield return child;
        }
    }

    static void Capture(Form f,string file)
    {
        using(var b=new Bitmap(f.Width,f.Height))
        {
            f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
            b.Save(file,ImageFormat.Png);
        }
    }

    [STAThread] static int Main(string[] args)
    {
        string mode=args[0], output=Path.GetFullPath(args[1]);
        bool examples=mode=="examples";
        string exe=Path.GetFullPath(examples?"PositionExamples.exe":"HockeyOffice.exe");
        var assembly=Assembly.LoadFrom(exe);
        string root=Path.GetFullPath("PositionTestSaves")+Path.DirectorySeparatorChar;
        if(!examples)
        {
            string file=(string)assembly.GetType("HockeyOffice.Saves").GetMethod("FileFor").Invoke(null,new object[]{0});
            Check(file.StartsWith(root,StringComparison.OrdinalIgnoreCase),"Not an isolated test build");
            Check(!assembly.GetManifestResourceNames().Any(n=>n.Contains("position-fit")),"raw resource");
            Check(assembly.GetType("HockeyOffice.PositionExamples")==null,"example class in game");
        }
        else Check(assembly.GetType("HockeyOffice.Career")==null,"preview must be independent");
        bool ran=false;
        Exception failure=null;
        using(var guard=new System.Threading.Timer(o=>Environment.Exit(6),null,60000,-1))
        {
            Application.Idle+=delegate
            {
                if(ran || Application.OpenForms.Count==0)return;
                ran=true;
                var f=Application.OpenForms[0];
                try
                {
                    if(examples)
                    {
                        var maps=Descend(f).Where(c=>c.GetType().Name=="PositionMap").ToList();
                        Check(maps.Count==6,"six examples");
                        Check(maps.First().AccessibleDescription.Contains("Левый нападающий — Природная позиция"),"forward");
                        Check(maps.Last().AccessibleDescription=="Хоккеист не выбран.","empty");
                        Capture(f,Path.Combine(output,"examples-exe.png"));
                    }
                    else
                    {
                        var game=Field(f,"game");
                        string slot=(string)Field(f,"activeSave");
                        Check(slot.StartsWith(root,StringComparison.OrdinalIgnoreCase) && File.Exists(slot),"autosave path");
                        int expected=mode=="first"?0:1;
                        Check((int)Field(game,"Day")==expected,"day on startup");
                        var tabs=(TabControl)Field(f,"pages");
                        tabs.SelectedIndex=0;
                        Application.DoEvents();
                        Control map=(Control)Field(f,"rosterMap");
                        Check(map.Visible && map.AccessibleDescription.Split(new[]{"Нет данных"},StringSplitOptions.None).Length==7,"missing CSV");
                        var table=(ListView)Field(f,"roster");
                        var player=table.SelectedItems[0].Tag;
                        f.GetType().GetMethod("OpenProfile",Instance).Invoke(f,new object[]{player,null});
                        Application.DoEvents();
                        var profile=Application.OpenForms.Cast<Form>().Last(x=>x!=f && x.Visible);
                        var detail=Descend(profile).Single(x=>x.GetType().Name=="PositionMap");
                        Check(detail.AccessibleDescription==map.AccessibleDescription,"card/profile privacy");
                        if(expected==0)
                        {
                            Capture(f,Path.Combine(output,"roster-exe.png"));
                            Capture(profile,Path.Combine(output,"profile-exe.png"));
                        }
                        profile.Close();
                        if(expected==0)
                        {
                            f.GetType().GetMethod("ManualDay",Instance).Invoke(f,new object[]{f});
                            Application.DoEvents();
                            Check((int)Field(game,"Day")==1,"advance failed");
                        }
                    }
                }
                catch(Exception ex){failure=ex;}
                finally{f.Close();}
            };
            assembly.EntryPoint.Invoke(null,null);
        }
        if(failure!=null)throw failure;
        Check(ran,"no WinForms startup");
        if(examples)Check(!Directory.Exists(root),"example wrote a save");
        Console.WriteLine("PASS clean ZIP: "+mode+" / "+assembly.FullName);
        return 0;
    }
}
