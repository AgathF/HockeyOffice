// Exercise the real, clean Windows program entry point, including its modal loop.
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;
class SmokeG2
{
    static int step;
    static string folder;
    static readonly Stopwatch clock=Stopwatch.StartNew();
    static object Get(object obj,string field)
    {
        return obj.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(obj);
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static Form Window(string type)
    {
        return Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.GetType().Name==type);
    }
    static void Click(Form f,string name)
    {
        var b=f.Controls.Find(name,true).OfType<Button>().Single(x=>x.Visible);
        Check(b.Enabled,"disabled "+name);
        step++; Console.WriteLine("Step "+step+"  "+name);
        f.BeginInvoke(new Action(()=>b.PerformClick()));
    }
    static void Snap(Form f,string name)
    {
        using(var b=new Bitmap(f.Width,f.Height))
        {
            f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));
            b.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        }
    }
    static void Work()
    {
        Check(clock.Elapsed.TotalSeconds<50,"timeout in step "+step);
        var lobby=Window("CoopLobby");
        var pass=Window("PassScreen");
        var desk=Window("CoopDesk");
        if(step==0 && lobby!=null)
        {
            var codes=(TextBox[])Get(lobby,"Pins");
            codes[0].Text="11101";
            codes[1].Text="11102";
            Snap(lobby,"release-lobby");
            Click(lobby,"Создать на одном ПК");
        }
        else if((step==1 || step==4 || step==8) && pass!=null && pass.Enabled)
        {
            int seat=step==4?1:0;
            Check(((ComboBox)Get(pass,"Person")).SelectedIndex==seat,"seat selection");
            Check(!Application.OpenForms.Cast<Form>().Any(x=>x.Visible && x.Text.Contains("Карточка игрока")),"private window at pass");
            Check(desk==null,"private desk at pass");
            ((TextBox)Get(pass,"Code")).Text=seat==0?"11101":"11102";
            Click(pass,"Войти");
        }
        else if(step==7 && lobby!=null && lobby.Enabled && desk==null)
        {
            ((TabControl)Get(lobby,"Tabs")).SelectedIndex=3;
            Check(((ListBox)Get(lobby,"saves")).Items.Count==1,"unexpected file count");
            Click(lobby,"Открыть партию");
        }
        else if(step==10 && lobby!=null && lobby.Enabled && desk==null)
        {
            step++;lobby.Close();
        }
        else if(desk!=null && desk.Enabled && !(bool)Get(desk,"Busy") && Get(desk,"State")!=null)
        {
            var view=Get(desk,"State");
            int day=(int)Get(Get(view,"League"),"Day");
            int team=(int)Get(view,"Club");
            if(step==2 || step==5)
            {
                Check(team==(step==2?0:1) && day==0,"desk identity");
                Click(desk,"Готов");
            }
            else if(step==3)
            {
                var people=(Array)Get(Get(view,"League"),"Seats");
                Check(day==0 && (bool)Get(people.GetValue(0),"Ready"),"first ready");
                Click(desk,"Передать управление");
            }
            else if(step==6 || step==9)
            {
                Check(day==1 && team==(step==6?1:0),"day not equal to one");
                var people=(Array)Get(Get(view,"League"),"Seats");
                Check(people.Cast<object>().All(person=>!(bool)Get(person,"Ready")),"ready flags");
                Snap(desk,step==6?"release-guest":"release-restored");
                Click(desk,"Выйти");
            }
        }
    }
    [STAThread] public static void Main(string[] args)
    {
        string profile=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"test-g2-"+Guid.NewGuid().ToString("N"))).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",profile);
        folder=Directory.CreateDirectory(args[1]).FullName;
        var asm=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        using(var timer=new Timer { Interval=125 })
        {
            timer.Tick+=(o,e)=>{try { Work(); }catch(Exception err){Console.WriteLine("FAIL "+err);Environment.Exit(1);} };
            Application.Idle+=(o,e)=>{if(!timer.Enabled)timer.Start();};
            asm.EntryPoint.Invoke(null,new object[]{new string[]{"--coop"}});
        }
        Check(step==11,"entry point stopped early");
        Console.WriteLine("PASS release --coop, create, host ready, pass, guest ready, single day, exit, continue and reload");
    }
}
