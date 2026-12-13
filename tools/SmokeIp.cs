// Exercise the real packaged UI without opening inbound connections.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;

internal static class SmokeIp
{
    static int step;
    static readonly Stopwatch clock=Stopwatch.StartNew();
    static object Get(object obj,string field)
    {
        return obj.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(obj);
    }
    static void Check(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
    static Form Window(string type)
    {
        return Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.Visible && f.Enabled && f.GetType().Name==type);
    }
    static IEnumerable<Control> Controls(Control c)
    {
        foreach(Control item in c.Controls){yield return item;foreach(var nested in Controls(item))yield return nested;}
    }
    static void Click(Form f,string name)
    {
        var b=f.Controls.Find(name,true).OfType<Button>().Single(x=>x.Visible);
        Check(b.Enabled,"disabled "+name);
        step++;
        f.BeginInvoke(new Action(()=>b.PerformClick()));
    }
    static void Work()
    {
        Check(clock.Elapsed.TotalSeconds<45,"timeout step "+step);
        var lobby=Window("CoopLobby");
        var form=Window("Form");
        var panel=Window("IpAccess");
        var desk=Window("CoopDesk");
        var pass=Window("PassScreen");
        if(step==0 && lobby!=null)
        {
            var tabs=(TabControl)Get(lobby,"Tabs");
            Check(tabs.SelectedIndex==0,"must opt in");
            tabs.SelectedTab=tabs.TabPages["IP"];
            Check(!((Button)Get(lobby,"back")).Enabled,"unexpected guest credentials");
            Click(lobby,"Создать партию");
        }
        else if(step==1 && form!=null)
        {
            Controls(form).OfType<TextBox>().Single(b=>b.UseSystemPasswordChar).Text="SampleOwner";
            Click(form,"Создать без подключения");
        }
        else if((step==2 || step==4 || step==8) && panel!=null)
        {
            Check(Get(panel,"server")==null,"opened port without host action");
            Check(!panel.Controls.Find("Пригласить",true).Single().Enabled,"invited while stopped");
            Click(panel,"В кабинет");
        }
        else if(desk!=null && !(bool)Get(desk,"Busy") && Get(desk,"State")!=null)
        {
            if(step==3)Click(desk,"Приглашения");
            else if(step==5 || step==9)Click(desk,"Выйти");
        }
        else if(step==6 && lobby!=null)
        {
            ((TabControl)Get(lobby,"Tabs")).SelectedIndex=3;
            Check(((ListBox)Get(lobby,"saves")).Items.Count==1,"private slot");
            Click(lobby,"Открыть партию");
        }
        else if(step==7 && pass!=null)
        {
            ((TextBox)Get(pass,"Code")).Text="SampleOwner";
            Click(pass,"Войти");
        }
        else if(step==10 && lobby!=null){step++;lobby.Close();}
    }
    [STAThread] public static void Main(string[] args)
    {
        string profile=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",profile);
        var asm=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        using(var timer=new Timer { Interval=125 })
        {
            timer.Tick+=(o,e)=>{try { Work(); }catch(Exception err){Console.WriteLine("FAIL "+err);Environment.Exit(1);} };
            Application.Idle+=(o,e)=>{if(!timer.Enabled)timer.Start();};
            asm.EntryPoint.Invoke(null,new object[]{new string[]{"--coop"}});
        }
        Check(step==11,"stopped early");
        Console.WriteLine("PASS clean G21 package: opt-in, create closed, manage, save, reopen closed and return to desk");
    }
}
