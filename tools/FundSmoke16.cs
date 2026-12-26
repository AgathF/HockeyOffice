// Compile against and run beside a clean extraction of the Windows package.
// No user slots, network session or input events outside these test windows.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;
using HockeyOffice;

static class FundSmoke16
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Field(object o,string name)=>o.GetType().GetField(name,Flags).GetValue(o);
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethods(Flags)
        .Single(m=>m.Name==name && m.GetParameters().Length==args.Length).Invoke(o,args);
    static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
    static Form[] Windows(Form f)=>((IEnumerable<Form>)Field(f,"Desks")).ToArray();
    static void Starts(string root)
    {
        foreach(int team in new[]{0,22,60})
        {
            var c=(Career)typeof(Career).GetMethod("NewOffice31",Flags|BindingFlags.Static)
                .Invoke(null,new object[]{team,42191,true,false});
            Check(c.Club==team && c.Date==new DateTime(2026,8,1) && c.World73 && c.Finance65.Length==84 &&
                c.Finance65.All(x=>x.Version==2) && c.Fund16.Version==1 && c.Fund16.Journal.Sum(e=>e.Amount)==500000000,"opening");
            string league=(string)Call(c,"LeagueName7",team,0);
            Check(league==(team==0?"КХЛ":team==22?"ВХЛ":"НХЛ"),"league "+league);
            string file=Path.Combine(root,"opening-"+team+".xml");
            Saves.Write(c,file);
            c=Saves.Read(file);c.Advance();
            Check(c.Day==1 && c.Format84==6 && c.Offices62.Any(x=>x.Team==team && x.Board17!=null && x.Board17.Version==2) && c.Club==team && c.Fund16.Journal.Count(x=>x.Source=="seed")==1,"reload");
            Audit(c);
            Console.WriteLine("PASS "+league+" 84 clubs / save / reload / next day");
        }
    }

    static void Gui()
    {
        Form office=null;
        Action<Exception> fail=e=>{Console.Error.WriteLine(e);Environment.Exit(1);};
        Application.ThreadException+=(s,e)=>fail(e.Exception);
        var timer=new Timer{Interval=200};
        timer.Tick+=(s,e)=>{
            office=Application.OpenForms.Cast<Form>().SingleOrDefault(x=>x.GetType().Name=="Office");
            if(office==null || !office.Visible)return;
            timer.Stop();
            try{
                var game=(Career)Field(office,"game");
                var f=game.Fund16;
                Check(f.Requests.Count==0 && f.Journal.Count==1,"opening");
                Call(office,"OpenClub232","budget");
                var budget=Windows(office).Single();
                var rows=((ListView)Field(Field(budget,"Panel232"),"Grid")).Items.Cast<ListViewItem>().ToArray();
                Check(!budget.Modal && rows.Any(x=>x.Text=="Можно потратить сегодня") &&
                    rows.Any(x=>x.Text=="Риск платежа") && rows.Any(x=>x.Text=="План сезона · поступления") &&
                    f.Requests.Count==0 && f.Journal.Count==1,"calendar and confirmed sources");
                foreach(string desk in new[]{"staff","market"})
                {
                    Call(office,"OpenClub232",desk);
                    var other=Windows(office).Single(w=>w!=budget);
                    var grid=(ListView)Field(Field(other,"Panel232"),"Grid");
                    Check(grid.Items.Count>0 && budget.Visible && budget.Enabled && other.Visible && !other.Modal,desk);
                    other.Close();
                }
                budget.Close();
                Console.WriteLine("PASS Windows budget, dated reserve, sources, staff, market");
                for(int i=0;i<2;i++)Call(office,"OpenClub232","fund");
                var list=Windows(office);
                Check(list.Length==2 && list.All(w=>w.Visible && !w.Modal),"two modeless windows");
                var panels=list.Select(w=>Field(w,"Panel232")).ToArray();
                var table=(ListView)Field(panels[0],"Grid");
                Check(table.Items.Cast<ListViewItem>().Any(item=>item.Text=="Чистая выплата"),"budget");
                list[0].WindowState=FormWindowState.Minimized;
                Check((bool)Call(office,"PreFilterMessage",Message.Create(list[1].Handle,256,(IntPtr)Keys.F6,IntPtr.Zero)),"F6");
                var menu=(ContextMenuStrip)Field(office,"windowMenu14");
                Check(menu.Visible && menu.Items.Count==3,"window list");
                menu.Items[1].PerformClick();menu.Close();
                Check(list[0].WindowState==FormWindowState.Normal,"restore");
                foreach(var panel in panels)
                {
                    var grid=(ListView)Field(panel,"Grid");
                    grid.SelectedItems.Clear();
                    grid.Items.Cast<ListViewItem>().Single(x=>x.Text=="Подать заявку").Selected=true;
                    Call(panel,"Edit");
                }
                var dialogs=Windows(office).Where(w=>w.GetType().Name=="ClubEdit23").ToArray();
                Check(dialogs.Length==2 && dialogs.All(d=>d.Visible && !d.Modal) && f.Requests.Count==0,"preview");
                dialogs[0].AcceptButton.PerformClick();
                Check(f.Requests.Count==1 && f.Journal.Count==1 && !((Button)dialogs[1].AcceptButton).Enabled,"stale editor");
                dialogs[1].AcceptButton.PerformClick();
                Check(f.Requests.Count==1 && f.Journal.Count==1,"repeat");
                Call(office,"OpenLicensing7",0);
                var license=Windows(office).Single(w=>w.GetType().Name=="LeagueDesk7");
                Check(license.Visible && !license.Modal && ((TextBox)Field(license,"detail")).Text.Contains("Фонд КХЛ"),"commission");
                ((Action)Field(license,"openFund"))();
                Check(Windows(office).Count(w=>w.GetType()==list[0].GetType())==3,"fund link");
                Console.WriteLine("PASS Windows UI, two windows, F6, two editors, stale confirmation");
                office.BeginInvoke(new Action(()=>Call(office,"Exit14")));
            }catch(Exception ex){fail(ex);}
        };
        EventHandler start=null;
        start=(s,e)=>{
            Application.Idle-=start;
            Application.OpenForms.Cast<Form>().Single(x=>x.GetType().Name=="ChooseLeague73").AcceptButton.PerformClick();
            timer.Start();
        };
        Application.Idle+=start;
        typeof(Career).Assembly.EntryPoint.Invoke(null,new object[]{new string[0]});
        Check(office!=null && office.IsDisposed,"exit");
    }
    static void Audit(Career c)
    {
        Call(c,"Validate65");
        var b=c.Fund16;
        long source(string kind)=>b.Journal.Where(e=>e.Source==kind).Sum(e=>e.Amount);
        long cash=b.Journal.Sum(e=>e.Amount),reserved=b.Requests.Sum(r=>r.Reserved);
        long debt=b.Requests.Sum(r=>r.Parts.Sum(p=>p.Amount-p.Paid));
        Check(source("seed")==500000000 && 500000000+source("league")+source("floor16")+source("return16")+
            source("issue16")==cash && debt==-source("issue16")-source("return16") && cash>=reserved,"fund reconciliation");
        Console.WriteLine("BALANCE {0:yyyy-MM-dd} seed={1} held={2} fine={3} repaid={4} issued={5} cash={6} reserved={7} debt={8}",
            c.Date,source("seed"),source("league"),source("floor16"),source("return16"),-source("issue16"),cash,reserved,debt);
    }
    static long Cash(Career c,int t)=>c.Cash[t]*1000000L+c.Accounts[t].Remainder;
    static void K3(string input,string root,bool apply)
    {
        var c=Saves.Read(input);
        Check(c.Club==6 && c.Day==1456 && c.BargainingSeed==99017 && c.Format84==5 &&
            c.Finance65.Length==84 && c.Finance65.All(x=>x.Version==2) && c.Fund16.Journal.Count==1,"K3 migration");
        var starts=c.Accounts.Select(a=>a.Journal.Count).ToArray();
        var wages=c.Accounts.Select(a=>a.Unpaid73).ToArray();
        var cash=c.Accounts.Select((a,i)=>Cash(c,i)).ToArray();
        Check(wages[6]==270072612 && cash[6]==-107736754,"K3 original");
        Audit(c);
        if(apply)
        {
            var actor=Call(c,"Local232");
            Call(c,"Economy16",actor,true);
            var result=Call(c,"ApplyFund16",actor,319000000,true);
            Check((bool)Field(result,"Applied"),"K3 consent");
        }
        void Reload(string name)
        {
            string path=Path.Combine(root,name+".xml");
            int d=c.Day,n=c.Fund16.Journal.Count;
            Saves.Write(c,path);
            c=Saves.Read(path);
            Check(c.Day==d && c.Format84==6 && c.Fund16.Journal.Count==n,"reload");
            Audit(c);
        }
        for(int j=1;j<=6;j++)
        {
            Call(c,"AdvanceToward",c.Day+1);
            if(c.PendingFixtures)c.Advance();
            Check(c.Day==1456+j && !c.PendingFixtures,"day");
            Audit(c);
            if(j==4)
            {
                foreach(int i in Enumerable.Range(0,84))
                {
                    var entries=c.Accounts[i].Journal.Skip(starts[i]).ToArray();
                    Check(cash[i]+entries.Sum(e=>e.Net)==Cash(c,i) &&
                        wages[i]+entries.Sum(e=>e.Due73-e.Salary)==c.Accounts[i].Unpaid73,"both ledgers "+i);
                    if(i<22)Check(entries.All(e=>e.Trace65.Source!="solidarity15"),"redistribution "+i);
                    else Check(entries.All(e=>e.FundFlow16==0 && e.Trace65.Held16==0),"cross-league "+i);
                    if(i<22 || new[]{44,50,56,81}.Contains(i))Console.WriteLine("CLUB {0} cash={1} start={2} due={3} paid={4} issued={5} end={6} debt={7}",
                        i,Cash(c,i),wages[i],entries.Sum(e=>e.Due73),entries.Sum(e=>e.Salary),entries.Sum(e=>Math.Max(0,e.FundFlow16)),
                        c.Accounts[i].Unpaid73,Call(c,"FundDebt16",i));
                }
                Check(c.Fund16.Requests.Any(x=>x.Team==6)==apply,"no auto application for human");
                foreach(var r in c.Fund16.Requests)Console.WriteLine("K3 request team={0} day={1} gap={2} issued={3} reason={4}",
                    r.Team,r.Day,r.Gap,r.Issued,r.Reason);
                if(apply)Check((long)Call(c,"FundDebt16",6)==250000000,"Admiral cap");
                Reload("july");
            }
            if(j==5)Reload("august");
        }
        Console.WriteLine("PASS K3 "+(apply?"explicit":"manual")+" old slot, July, August, next turn");
    }

    static void Legacy(string input,string root)
    {
        var c=Saves.Read(input);
        Check(c.Format84==5 && c.Fund16.Journal.Count==1 && c.Fund16.Requests.Count==0,"legacy input");
        string fingerprint(Career w)=>string.Join("|",w.Accounts.SelectMany(a=>a.Journal)
            .Where(x=>x.Trace65.Source=="solidarity15").Select(x=>x.Trace65.Id+" "+x.Net));
        var old=fingerprint(c);
        Check(old.Length>0 && c.Finance65.SelectMany(b=>b.Bills).Where(x=>x.Source=="league")
            .Sum(x=>x.Held16)==293587270,"RC15 old pair and pending distributions");
        Audit(c);
        var path=Path.Combine(root,"updated.xml");
        Saves.Write(c,path);c=Saves.Read(path);
        Call(c,"Recover15");
        Check(c.Format84==6 && old==fingerprint(c) && c.Fund16.Requests.Count==0,"pair changed");
        Audit(c);
        Console.WriteLine("PASS RC15 historical pairs, pending bills, no retroactive posting");
    }

    [STAThread] static int Main(string[] args)
    {
        try{
            string root=Path.GetFullPath(args[1]);
            if(Directory.Exists(root))throw new IOException("New profile required");
            Directory.CreateDirectory(root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            if(args[0]=="starts")Starts(root);
            else if(args[0]=="ui")Gui();
            else if(args[0]=="legacy")Legacy(args[2],root);
            else K3(args[2],root,args[0]=="apply");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
