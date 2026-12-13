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
using System.Security.Cryptography;

internal class SmokeG31
{
    static object Field(object obj,string name)
    {
        return obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(obj);
    }
    static void Check(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
    static void CheckPublic(Assembly asm, object game, string mode)
    {
        var src=asm.GetManifestResourceStream("PublicPositions32.csv");
        Check(src!=null,"missing P1 resource");
        using(src)
        using(var sha=SHA256.Create())
        {
            Check(BitConverter.ToString(sha.ComputeHash(src)).Replace("-","")==
                "27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA","P1 hash");
            src.Position=0;
            var rows=new StreamReader(src).ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                .Select(s=>s.Split('|')).ToDictionary(r=>r[0]);
            var grants=asm.GetManifestResourceStream("OpeningSides32.dat");
            var direct=new System.Collections.Generic.Dictionary<string,string>();
            Check(grants!=null,"missing OpeningSides32.dat");
            using(grants)
            {
                Check(BitConverter.ToString(sha.ComputeHash(grants)).Replace("-","")==
                    "D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443","grant hash");
                grants.Position=0;
                foreach(var line in new StreamReader(grants).ReadToEnd().Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries))
                {
                    var r=line.Split('|');
                    if(r[2]=="0") direct.Add(r[0],r[3]);
                }
                Check(direct.Count==10,"direct count");
            }
            int n=0,staff=0,grips=0,catches=0;
            var club=game.GetType().GetField("Club");
            var old=club.GetValue(game);
            var view=game.GetType().GetMethod("View31",BindingFlags.Instance|BindingFlags.NonPublic);
            try {
                foreach(object player in (IEnumerable)Field(game,"Players"))
                {
                    int team=(int)Field(player,"Team");
                    if(team<0)continue;
                    n++;
                    var row=rows[(string)Field(player,"Id")];
                    bool keeper=row[1]=="G";
                    var profile=Field(player,"Profile31");
                    var saved=(string)Field(profile,"Map");
                    var hand=(string)Field(profile,keeper?"Catches":"Shoots");
                    if(row[4]=="!")hand=mode=="none" && direct.ContainsKey(row[0])?direct[row[0]]:"?";
                    else if(hand!="L" && hand!="R")
                        hand=mode=="none"?row[4]:row[mode=="strict"?2:3].Substring(6,1);
                    club.SetValue(game,team);
                    var own=view.Invoke(game,new[]{player});
                    var text=(string)Field(own,"Observed");
                    if(text.Contains("Штаб рекомендует"))staff++;
                    Check(text.Contains("позици") || text.Contains("Штаб рекомендует"),"missing role label");
                    Check((string)Field(own,"Hand")==hand,"owner hand");
                    if(hand=="?"){if(keeper)catches++;else grips++;}
                    club.SetValue(game,(team+1)%22);
                    var other=view.Invoke(game,new[]{player});
                    Check((string)Field(other,"Hand")==hand && ((IDictionary)Field(other,"Positions")).Values.Cast<string>().All(x=>x=="?")
                        && Field(other,"Focus")==null && (string)Field(profile,"Map")==saved,"private projection");
                }
            } finally {club.SetValue(game,old);}
            Check(n==554 && (mode!="none" || (staff==152 && grips==3 && catches==1)),"control population");
            Console.WriteLine("PASS embedded P1 {0} cards={1} staff={2} missing={3}/{4}",mode,n,staff,grips,catches);
        }
    }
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
        var located=Path.Combine(args.Length>3?args[3]:Path.Combine(Path.GetDirectoryName(path),"Host"),mode,"opening.ho31");
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",expected>0?located:null);
        var asm=Assembly.LoadFrom(path);
        Check(asm.GetName().Version.ToString()=="0.41.7.0","build");
        foreach(var name in new[]{"IceMotion","MotionReplay","RinkBoard","MatchIceView"})
            Check(asm.GetType("HockeyOffice."+name)!=null,"missing "+name);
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
        CheckPublic(asm,read,mode);
        Console.WriteLine("PASS 0.41.7 "+mode+" entry point, roster, profile, save and independent reload. KHL roles "+expected);
    }
}
