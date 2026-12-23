// Run only on a fresh unpacking and the verified copies supplied by Check-Nhl15.
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using HockeyOffice;

static class DeskNhl15
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static Form office;
    static string root;
    static object Get(string name)
    {
        var t=office.GetType();
        return t.GetField(name,Flags)?.GetValue(office)??t.GetProperty(name,Flags)?.GetValue(office);
    }
    static Career Game=>(Career)Get("game");
    static object Run(string action,params object[] args)=>office.GetType().GetMethods(Flags)
        .Single(m=>m.Name==action && m.GetParameters().Length==args.Length).Invoke(office,args);
    static Form[] Desks=>((IEnumerable<Form>)Get("Desks")).ToArray();
    static void Check(bool ok,string note)
    {
        if(!ok)throw new IOException(note);
        File.AppendAllText(Path.Combine(root,"ui.log"),"PASS "+note+Environment.NewLine);
    }
    static void Fail(Exception ex)
    {
        File.AppendAllText(Path.Combine(root,"ui.log"),"FAIL "+ex+Environment.NewLine);
        Environment.Exit(1);
    }
    static async Task WaitDay(int day)
    {
        for(int i=0;i<200 && (Game.Day!=day || (bool)Get("Running14"));i++)await Task.Delay(100);
        Check(Game.Day==day && !(bool)Get("Running14"),"completed day "+day);
    }
    static async Task RunCase(string label,int start,bool manual)
    {
        Run("ResumeSlot",Path.Combine(root,label,"input.xml"),false);
        int t=Game.Club;
        int Depth()=>Game.Players.Count(p=>p.Team==t && !p.Retired && p.ReturnDay<=Game.Day && p.Position=="Нападающий");
        Check(Game.Day==start && Game.DelegateDepth && Depth()==(manual?11:10),"old slot "+label);
        int moves=Game.Transactions41.Count;
        var current=(Func<bool>)Run("Current14",new object[]{null});
        Run("OpenCap82");
        var cap=Desks.Single(f=>f.Text.Contains("регистрация и ведомость"));
        Check(cap.Visible && !cap.Modal && cap.Owner==null && office.Enabled,"independent registration");
        var tabs=(TabControl)Get("pages");
        Check((bool)Run("PreFilterMessage",Message.Create(tabs.Handle,256,(IntPtr)Keys.F6,IntPtr.Zero)),"F6");
        var list=(ContextMenuStrip)Get("windowMenu14");
        Check(list!=null && list.Visible && moves==Game.Transactions41.Count && current(),"read only");
        list.Close();
        if(manual)
        {
            Run("ManualDay",office);
            await Task.Delay(250);
            var view=(Form)Get("busyDesk");
            Check(view!=null && Game.Day==start+1 && Depth()>=12 && cap.Visible,"live match");
            Run("ManualDay",office);
            Check(view==Get("busyDesk") && Game.Day==start+1,"repeat blocked");
            view.Close();
        }
        else Run("RunCalendar",office,(int?)(start+2));
        await WaitDay(start+(manual?1:2));
        Check(!current(),"old confirmation expired");
        foreach(var f in Desks)f.Close();
        var g=Game.Games.Single(m=>m.Day==start+1 && (m.Home==t || m.Visitors==t));
        var dressed=g.Squad.Where(p=>p.Side==(g.Home==t?0:1)).ToArray();
        Check(!g.Forfeit && g.Period==3 && dressed.Length==20 && dressed.Count(p=>p.Goalie)==2,"18+2");
        string saved=(string)Run("SaveSnapshot","RC15");
        int day=Game.Day;
        Run("ResumeSlot",saved,false);
        Check(Game.Day==day && Game.Club==t && Game.DelegateDepth,"reloaded "+label);
        Run("RunCalendar",office,(int?)(day+1));
        await WaitDay(day+1);
        foreach(var f in Desks)f.Close();
    }
    static async void Verify()
    {
        try
        {
            await Task.Delay(350);
            office=Application.OpenForms.Cast<Form>().Single(f=>f.GetType().Name=="Office");
            await RunCase("DALstop",255,true);
            await RunCase("WSHstop",621,false);
            Run("Exit14");
        }
        catch(Exception ex){Fail(ex);}
    }
    [STAThread] static int Main(string[] args)
    {
        root=Path.GetFullPath(args[0]);
        Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"profile"));
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
        Application.ThreadException+=(s,e)=>Fail(e.Exception);
        EventHandler start=null;
        start=(s,e)=>{
            var pick=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.GetType().Name=="ChooseLeague73");
            if(pick==null)return;
            Application.Idle-=start;
            pick.AcceptButton.PerformClick();
            Verify();
        };
        Application.Idle+=start;
        try{
            typeof(Career).Assembly.EntryPoint.Invoke(null,new object[]{new string[0]});
            Check(office!=null && office.IsDisposed,"exit");
            return 0;
        }catch(Exception e){Fail(e);return 1;}
    }
}
