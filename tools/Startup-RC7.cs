// Offline Windows probes. --rc12 selects the three new solo starts.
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

    static System.Collections.Generic.IEnumerable<Control> Controls(Control node)
    {
        foreach(Control child in node.Controls)
        {
            yield return child;
            foreach(Control item in Controls(child))yield return item;
        }
    }

    // Exercise the shipped WinForms command and editor from the unpacked executable.
    static void CheckFinance(object world,string home)
    {
        Type career=world.GetType();
        var game=career.Assembly;
        var ui=game.GetType("HockeyOffice.ClubWindow232",true);
        if(Field(world,"Finance65")==null)throw new Exception("No ClubFinance calendar");
        int writes=0,club=(int)Field(world,"Club");
        Action<Func<string>> write=f=>{f();writes++;};
        using(var form=(Form)Activator.CreateInstance(ui,Flags,null,new object[]{world,"budget",write},null))
        using(var choose=new Timer{Interval=120})
        {
            form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
            var panel=Field(form,"Panel232");
            var list=(ListView)Field(panel,"Grid");
            var item=list.Items.Cast<ListViewItem>().Single(i=>(string)Field(i.Tag,"Key")=="budget/sponsors");
            item.Selected=true;item.Focused=true;Application.DoEvents();
            choose.Tick+=delegate {
                var dialog=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f.GetType().Name=="ClubEdit23");
                if(dialog==null)return;
                choose.Stop();
                Controls(dialog).OfType<ComboBox>().Single().SelectedIndex=1;
                Controls(dialog).OfType<Button>().Single(b=>b.Text=="Сохранить поручение").PerformClick();
            };
            choose.Start();
            ((Button)Field(panel,"submit")).PerformClick();
            form.Close();
        }
        if(writes!=1)throw new Exception("Budget order not applied");
        career.GetMethod("Advance",Flags).Invoke(world,null);
        var saves=game.GetType("HockeyOffice.Saves",true);
        string path=Path.Combine(home,"control-day1.xml");
        saves.GetMethod("Write",Flags,null,new Type[]{career,typeof(string)},null).Invoke(null,new object[]{world,path});
        var copy=saves.GetMethod("Read",Flags,null,new Type[]{typeof(string)},null).Invoke(null,new object[]{path});
        var account=((Array)Field(copy,"Accounts")).GetValue(club);
        var shop=Field(account,"Retail6");
        if(!(bool)Field(shop,"DelegateDeals") || (bool)Field(shop,"AutoStock") || (int)Field(copy,"Day")!=1 ||
            (int)Field(copy,"Format84")!=5 || ((System.Collections.ICollection)Field(shop,"Deals")).Count!=4)
            throw new Exception("Delegation / save round trip");
        Console.WriteLine("PASS RC12 cold Windows ZIP, WinForms sponsor order, day 1, 4 offers signed, slot v5 reloaded");
    }

    public void Open(string exe,string home,int team)
    {
        bool legacy=team<0;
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
                        if(!w.Text.Contains(legacy?"RC6 Staff":"0.42.0-rc12-integration"))throw new Exception("Wrong engine "+w.Text);
                        if(legacy)
                        {
                            timer.Stop();complete=true;
                            Console.WriteLine("PASS comparison entry point "+w.Text);
                            w.DialogResult=DialogResult.Cancel;
                            return;
                        }
                        if(team!=0)((Button)Field(w,team==35?"lower":"north")).PerformClick();
                        var grid=(DataGridView)Field(w,"table");
                        if(grid.Rows.Count!=(team==0?22:team==35?30:32))throw new Exception("Missing clubs");
                        grid.CurrentCell=grid.Rows.Cast<DataGridViewRow>().Single(r=>(int)r.Tag==team).Cells[0];
                        w.AcceptButton.PerformClick();
                    }
                    else if(w.GetType().Name=="Office" && picked)
                    {
                        timer.Stop();
                        string slot=(string)Field(w,"activeSave");
                        object c=Field(w,"game");
                        if(!slot.StartsWith(home+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) ||
                            !File.Exists(slot) || (int)Field(c,"Day")!=0 || (int)Field(c,"ProfileSchema31")!=3 ||
                            !w.Text.Contains("24/17") || !w.Text.Contains("ClubFinance v1") || !w.Text.Contains("01.08.2026") ||
                            !w.Text.Contains("v6.1 full") || !w.Text.Contains("RC8 + v2") || (int)Field(c,"Club")!=team)
                            throw new Exception("Wrong slot or profile");
                        complete=true;
                        var players=(System.Collections.IEnumerable)Field(c,"Players");
                        var player=players.Cast<object>().First(x=>(int)Field(x,"Team")==team);
                        w.GetType().GetMethod("OpenAttributes",Flags).Invoke(w,new[]{player});
                        Application.DoEvents();
                        var card=Application.OpenForms.Cast<Form>().Single(x=>x.GetType().Name=="SkillWindow31");
                        if((string)card.Tag!=(string)Field(player,"Id"))throw new Exception("Wrong player");
                        card.Close();
                        Console.WriteLine("PASS club "+team+" card "+Field(player,"Id"));
                        CheckFinance(c,home);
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
        bool three=args.Length>1 && args[1]=="--rc12";
        string previous=null;
        if(!three){
            var type=Assembly.LoadFile(host).GetType("HockeyOffice.Legacy344",true);
            previous=(string)type.GetMethod("VerifiedFile",Flags).Invoke(null,null);
        }
        using(var timeout=new System.Threading.Timer(x=>Environment.Exit(3),null,155000,-1))
        foreach(int team in three?new[]{0,35,64}:new[]{-1,35})
        {
            bool old=team<0;
            string root=Directory.CreateDirectory(Path.Combine(args[0],old?"old":"club-"+team)).FullName;
            var domain=AppDomain.CreateDomain("isolated",null,new AppDomainSetup {ApplicationBase=dir});
            try
            {
                var probe=(StartupRC7)domain.CreateInstanceFromAndUnwrap(typeof(StartupRC7).Assembly.Location,typeof(StartupRC7).FullName);
                probe.Open(old?previous:host,root,team);
            }
            finally {AppDomain.Unload(domain);}
        }
    }
}
