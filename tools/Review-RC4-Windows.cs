// Compile as a sidecar to the unpacked Windows game. Only WinForms events and local study slots.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using HockeyOffice;

static class ReviewWindows
{
    const string Id="nhl:8482177";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    static readonly string Root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
    static readonly Assembly Game=typeof(Career).Assembly;
    static object Call(object o,string method,params object[] args)
    {
        var t=o as Type ?? o.GetType();
        return t.InvokeMember(method,Flags|BindingFlags.InvokeMethod,null,o is Type?null:o,args);
    }
    static T Field<T>(object o,string field){return (T)o.GetType().GetField(field,Flags).GetValue(o);}
    static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s); Console.WriteLine("PASS "+s);}
    static IEnumerable<Control> Children(Control c)
    {
        foreach(Control d in c.Controls){yield return d;foreach(var n in Children(d))yield return n;}
    }
    static void Shot(Form f,string name)
    {
        using(var b=new Bitmap(f.Width,f.Height)){
            f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));
            b.Save(Path.Combine(Root,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void Click(Button b)
    {
        Check(b.Enabled && b.Visible,"click "+b.Text);
        b.PerformClick();Application.DoEvents();
    }
    static void ToMarket(Button button,Player p,string label)
    {
        Exception error=null;
        bool seen=false;
        using(var timer=new Timer{Interval=120})
        {
            timer.Tick+=delegate{
                var f=Application.OpenForms.Cast<Form>().SingleOrDefault(x=>x.GetType().Name=="InternationalWindow85");
                if(f==null || !f.Visible)return;
                timer.Stop();
                try{
                    Click(Field<Button>(f,"quote"));
                    var order=Call(f,"ContractOrder36");
                    string notice=Field<Label>(f,"notice").Text;
                    Check(order!=null && Field<string>(order,"Target")==p.Id && notice.Contains(p.Name),label+" "+p.Id+" "+notice);
                    if(label=="discussion")Shot(f,"Market");
                    seen=true;
                }catch(Exception e){error=e;}finally{f.Close();}
            };
            timer.Start();Click(button);
        }
        if(error!=null)throw error;
        Check(seen,label+" reached correct editor");
    }
    static void Choose(ListView list,ListViewItem row)
    {
        foreach(ListViewItem item in list.Items)item.Selected=false;
        row.Selected=row.Focused=true;row.EnsureVisible();Application.DoEvents();
    }
    static void Report(string route,Player p)
    {
        Application.DoEvents();
        var report=Application.OpenForms.Cast<Form>().Single(f=>f.Name=="ScoutReportV2");
        Check((string)report.Tag==p.Id,route+" report "+p.Id);
        if(route=="mail")ToMarket((Button)report.Controls.Find("ReportNegotiation36",true).Single(),p,route);
        report.Close();Application.DoEvents();
    }
    static void Run()
    {
        Check(!string.IsNullOrEmpty(Root) && Directory.Exists(Root) && !Directory.EnumerateFileSystemEntries(Root).Any() &&
            Saves.FileFor(0).StartsWith(Root+Path.DirectorySeparatorChar) &&
            Path.GetTempPath().StartsWith(Path.GetDirectoryName(Root)+Path.DirectorySeparatorChar),"isolated roots");
        Check(Game.Location==Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"HockeyOffice.exe"),"local packaged EXE");
        var c=(Career)Call(typeof(Career),"NewOffice31",0,4204,true,false);
        c.Day=3;
        foreach(var x in c.Players.Where(x=>x.Team==0 && x.Position=="Нападающий"))
            if("123".Contains(((string)Call(c,"Map419",x,0))[1]))x.ReturnDay=35;
        Call(c,"CoachMail62");
        string path=Path.Combine(Path.GetDirectoryName(Saves.FileFor(0)),"club-0-careers","auto-"+Guid.NewGuid().ToString("N")+".xml");
        Saves.Write(c,path);
        using(var office=(Form)Activator.CreateInstance(Game.GetType("HockeyOffice.Office"),Flags,null,new object[]{(Func<int,string>)Saves.FileFor,null},null))
        {
            office.ShowInTaskbar=false;office.Show();Application.DoEvents();
            c=Field<Career>(office,"game");
            var p=c.Players.Single(x=>x.Id==Id);
            var tabs=Field<TabControl>(office,"pages");
            var letters=Field<ListView>(office,"letters");
            tabs.SelectedTab=Field<TabPage>(office,"inbox");Application.DoEvents();
            Choose(letters,letters.Items.Cast<ListViewItem>().First(x=>((ClubMessage)x.Tag).Subject=="Запрос на усиление"));
            var response=Field<ComboBox>(office,"response");
            Check(response.Visible && response.Items.Count==3,"three coach replies");
            response.SelectedIndex=0;
            Click(Field<Button>(office,"answer"));
            Check(Field<string>(office,"activeSave")==path && Saves.Read(path).Inbox.Any(m=>m.Subject=="Запрос на усиление" &&
                m.Resolution!=null && m.Resolution.Contains("52/100")) && c.InternationalBids85.Count==0,"response persisted in "+path);
            tabs.SelectedTab=tabs.TabPages.Cast<TabPage>().Single(x=>x.Text=="Тренерский штаб");Application.DoEvents();
            Click(Children(office).OfType<Button>().Single(x=>x.Text=="Обсудить кандидата"));
            var discuss=Application.OpenForms.Cast<Form>().Single(f=>f.Text=="Обсудить кандидата со штабом");
            var pick=Children(discuss).OfType<ComboBox>().Single();
            pick.SelectedIndex=pick.FindStringExact(p.Name+" · "+p.Position);
            Application.DoEvents();
            var text=Children(discuss).OfType<LinkLabel>().Single().Text;
            Check(text.Contains(p.Name) && text.Contains(c.CoachOpinion(p)),"discussion "+text);
            bool corrected=File.ReadAllText("VERSION").Trim()=="0.42.0-rc4-review";
            Check(corrected ? text.Contains("международном рынке") && text.Contains("совместимость") && !text.Contains("вратарь-легионер")
                : text.Contains("вратарь-легионер"),"version-specific advice");
            Shot(discuss,"Coach");
            ToMarket(Children(discuss).OfType<Button>().Single(x=>x.Text=="К переговорам"),p,"discussion");
            // Prepare two genuine reports so that retaining the first selected row cannot pass.
            var scout=ScoutProfile.Market.First(s=>c.EmployedThrough(s)>c.Day);
            foreach(var who in new[]{c.Players.Single(x=>x.Id=="sko"),p})
            {
                Console.WriteLine(c.Assign(who,scout,false));
                c.Day=c.Reports.Last(x=>x.PlayerId==who.Id).ReadyDay;
                Call(c,"ScoutMorning36");
            }
            Call(office,"RefreshAll",(object)null);
            tabs.SelectedTab=Field<TabPage>(office,"recruiting");
            Field<ComboBox>(office,"shortlistMode").SelectedIndex=1;Application.DoEvents();
            var list=Field<ListView>(office,"shortlist");
            var row=list.Items.Cast<ListViewItem>().Single(x=>((Player)x.Tag).Id==p.Id);
            Check(row.Index>0,"non-first report "+c.Date.ToString("yyyy-MM-dd"));
            Choose(list,row);
            Click(Children(tabs.SelectedTab).OfType<Button>().Single(x=>x.Text=="Отчёт или наблюдение"));
            Report("table",p);
            Choose(list,list.Items[0]);
            var rect=row.Bounds;
            typeof(Control).GetMethod("OnMouseUp",Flags).Invoke(list,new object[]{
                new MouseEventArgs(MouseButtons.Right,1,rect.Left+25,rect.Top+rect.Height/2,0)});
            Application.DoEvents();
            var menu=Field<ContextMenuStrip>(office,"currentActions42");
            Check(menu!=null && menu.Visible && menu.Items.Cast<ToolStripItem>().Any(x=>x.Text=="Совет тренера"),"context opinion action");
            menu.Items.Cast<ToolStripItem>().Single(x=>x.Text=="Отчёт скаута").PerformClick();
            if(!menu.IsDisposed)menu.Close();
            Report("right click over another row",p);
            tabs.SelectedTab=Field<TabPage>(office,"inbox");Application.DoEvents();
            Choose(letters,letters.Items.Cast<ListViewItem>().First(x=>((ClubMessage)x.Tag).Subject=="Отчёт готов" && ((ClubMessage)x.Tag).PlayerId==p.Id));
            typeof(Control).GetMethod("OnDoubleClick",Flags).Invoke(letters,new object[]{EventArgs.Empty});
            Report("mail",p);
            Check(!c.InternationalBids85.Any(),"closed editor without submitting");
            office.Close();
        }
    }
    [STAThread] static int Main()
    {
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        using(var watch=new System.Threading.Timer(x=>{Console.Error.WriteLine("Timeout");Environment.Exit(3);},null,90000,-1))
        {
            try{Run();return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
