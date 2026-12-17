using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Drawing;
using System.Windows.Forms;
using HockeyOffice;

// No host, client, pipe, DNS or native routes. All network inputs are fixtures.
internal static class Lan211Checks
{
    static int checks;
    static void Check(bool success,string what)
    {
        if(!success)throw new Exception(what);
        checks++;
    }
    static void Reject(string code,Action test)
    {
        try {test();} catch(LanFault e){Check(e.Code==code,"expected "+code+" got "+e.Code);return;}
        throw new Exception("missing refusal "+code);
    }
    static IPAddress Ip(string value){return IPAddress.Parse(value);}
    static LanAdapter Device(int i,string description,string ip,bool up=true,string mask="255.0.0.0")
    {
        return new LanAdapter("nic"+i,i==7?"Hamachi":i==9?"Radmin VPN":"Ethernet",
            description,i,Ip(ip),Ip(mask),up,"Ethernet");
    }
    static readonly LanAdapter ham=Device(7,"LogMeIn Hamachi Virtual Ethernet Adapter","25.8.2.3"),
        rad=Device(9,"Famatech Radmin VPN Ethernet Adapter","26.10.1.4"),
        home=Device(12,"Realtek","192.168.1.18",true,"255.255.255.0");
    static readonly LanAdapter[] active={home,ham,rad};
    static readonly string pin=new string('a',43),secret=new string('b',32);
    static string Code(string address){return LanInvite.Encode(address+":41531",pin,secret);}
    static void Routes()
    {
        var devices=active;
        int index=7;
        var routes=new LanRoutes(()=>devices,p=>index);
        var code=new LanInvite(Code("25.91.3.8"));
        Check(code.Port==41531 && code.Pin==pin && code.Token==secret && code.Resolve(routes)==ham,"HO2 Hamachi");
        Check(!Frames.Local(code.Address) && !Frames.Local(rad.Ip),"no public range shortcut");
        Check(routes.To(code.Address,ham,ham.Ip)==ham,"Hamachi incoming");
        Reject("changed",()=>routes.To(code.Address,ham,home.Ip));
        Reject("route",()=>routes.To(code.Address,rad,rad.Ip));
        index=12;
        Reject("route",()=>code.Resolve(routes));
        Reject("route",()=>routes.To(code.Address,ham,ham.Ip));
        Check(routes.To(Ip("192.168.1.5"))==home,"normal LAN");
        index=9;
        Check(new LanInvite(Code("26.99.17.202")).Resolve(routes)==rad,"Radmin");
        Check(routes.To(Ip("26.99.17.202"),rad,rad.Ip)==rad,"Radmin incoming");
        Reject("vpn",()=>routes.To(Ip("8.8.8.8")));
        Reject("vpn",()=>routes.To(Ip("26.255.255.255")));
        Reject("vpn",()=>routes.To(Ip("26.0.0.0")));
        index=0;
        Reject("route",()=>code.Resolve(routes));
        devices=new[]{Device(7,"Physical Ethernet","25.8.2.3"),Device(9,"Physical Ethernet","26.1.2.3")};
        index=7;
        Reject("vpn",()=>code.Resolve(routes));
        Check(routes.List().All(x=>x.LocalPC),"renamed physical adapters");
        devices=new[]{Device(7,"Hamachi Network Interface","25.8.2.3",false)};
        Reject("down",()=>routes.Check(ham));
        devices=new[]{Device(7,"Hamachi Network Interface","25.8.2.4")};
        Reject("changed",()=>routes.Check(ham));
        Check(code.Resolve(routes)==devices[0],"new explicit guest selection");
        devices=new[]{Device(7,"Hamachi","25.8.2.3",true,"255.255.0.0")};
        Reject("vpn",()=>code.Resolve(routes));
        devices=active;
        Check(new LanInvite(Code("127.0.0.1")).Resolve(routes)==LanAdapter.Loop,"same PC");
        Check(new LanInvite(LanInvite.Encode("pc:"+Wire.NewId(),pin,secret)).Resolve(routes)==LanAdapter.Pipes,"pipe");
        foreach(var value in new[]{"","HO2|bad",Code("25.3"),Code("0.0.0.0"),Code("224.0.0.1"),
            Code("25.1.2.3").Replace("41531","65536"),Code("25.1.2.3").Replace('b','!')})
            Reject("format",()=>new LanInvite(value));
        Reject("version",()=>new LanInvite("HO21.1|invalid"));
        Check(LanFault.Map(new SocketException(10061)).Code=="refused","refused");
        Check(LanFault.Map(new SocketException(10048)).Code=="port","port");
        Check(LanFault.Map(new SocketException(10060)).Code=="timeout","timeout");
        Check(LanFault.Map(new System.Security.Authentication.AuthenticationException()).Code=="pin","pin");
        foreach(string key in new[]{"down","changed","vpn","route","port","timeout","refused","closed","format",
            "denied","version","full","lost","pin","busy","local"})
        {
            var diagnostic=new LanReport {Adapter=ham,Error=new LanFault(key)};
            var safe=diagnostic.SafeText();
            Check(safe.Contains(key+" · ") && !safe.Contains(ham.Ip.ToString()) && !safe.Contains(secret)
                && !safe.Contains(pin) && !safe.Contains(ham.Id) && diagnostic.Error.Message.Length>25,"safe "+key);
        }
        Check(!LanFault.Map(new IOException(secret)).Message.Contains(secret),"no raw errors");
        var picker=new LanPicker(routes,ham.Key);
        Check(picker.Selected==ham,"restore exact choice");
        devices=new[]{home,rad};picker.Reload();
        Check(picker.Selected==null,"no fallback");
        devices=active;picker.Reload();Check(picker.Selected==ham,"adapter back");
    }
    static void Seats(string folder)
    {
        string file=Path.Combine(folder,"fixture.hcoop");
        string key;
        Order ready;
        using(var room=Session.Create(file,2,true,CoopChecks.People(1),42191))
        {
            key=room.Codes().Single();
            Check(room.Identify(secret)==null && room.Identify("6100")==null,"reject invalid and host PIN");
            var first=room.Identify(key);
            var view=room.Handle(first,new Query {Kind="join",Name="Гость",Club=1}).View;
            Check(view.Club==1 && room.Roster().Length==2,"guest seat");
            var current=room.Identify(key);
            room.Left(first);
            Check(!room.Handle(first,new Query {Kind="sync"}).Result.Ok && room.LanPresent(1),"old connection revoked");
            Check(!room.Handle(current,new Query {Kind="join",Name="Другой",Club=2}).Result.Ok,"no duplicate");
            var bad=Order.Make(view,"skip");bad.Option=1;bad.Confirm=true;
            CoopChecks.Send(room,current,bad,false);
            var wrong=Order.Make(view,"ready");wrong.Club=0;
            CoopChecks.Send(room,current,wrong,false);
            ready=Order.Make(view,"ready");
            Check(!CoopChecks.Send(room,current,ready).Repeat && CoopChecks.Send(room,current,ready).Repeat,"receipt");
            room.Left(current);Check(!room.LanPresent(1),"disconnected");
        }
        using(var room=Session.Load(file))
        {
            var user=room.Identify(key);
            Check(CoopChecks.See(room,user).Club==1 && CoopChecks.Send(room,user,ready).Repeat &&
                room.Model.Room.Members.Single(x=>x.Slot==1).Receipts.Count==1,"same receipt after restart");
            Check(room.Model.Room.ClubOrder==Wire.Hash(string.Join("|",Hockey.OpeningClubs)),"fixed clubs");
        }
    }

    static void Snap(Form f,string folder,string name)
    {
        Application.DoEvents();f.Refresh();
        using(var b=new Bitmap(f.Width,f.Height))
        {
            f.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            b.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void Screens(string folder,string profile)
    {
        var routes=new LanRoutes(()=>active,p=>p.GetAddressBytes()[0]==25?7:9);
        using(var lobby=new CoopLobby(routes))
        {
            lobby.Show();lobby.Tabs.SelectedIndex=1;
            var list=(ComboBox)lobby.Controls.Find("LAN adapters",true).Single();
            list.SelectedItem=ham;
            Check(list.Items.Count==5 && list.Text.Contains("25.8.2.3"),"active choices");
            Snap(lobby,folder,"Host");
            lobby.Tabs.SelectedIndex=2;
            var invite=(TextBox)lobby.Controls.Find("HO2",true).Single();
            invite.Text=Code("26.14.9.8");
            Check(invite.UseSystemPasswordChar && lobby.Controls.Find("Подключиться",true).Single().Enabled,"guest preview");
            Snap(lobby,folder,"Guest");
            lobby.ClientSize=new Size(680,465);
            lobby.Tabs.SelectedIndex=1;
            Snap(lobby,folder,"Compact");
            lobby.Scale(new SizeF(1.25f,1.25f));lobby.ClientSize=new Size(1080,745);
            Snap(lobby,folder,"Scale125");
            lobby.Close();
        }
        using(var f=new LanDiagnosticWindow(routes,rad,0,false,new LanInvite(Code("26.14.9.8")),new LanFault("timeout"),true))
        {f.Show();Snap(f,folder,"Diagnostics");f.Close();}
        using(var room=Session.Create(Path.Combine(profile,"preview.hcoop"),3,true,CoopChecks.People(1),42191))
        {
            var guest=room.Identify(room.Codes()[0]);
            room.Handle(guest,new Query{Kind="join",Name="Менеджер 2",Club=1});
            room.Left(guest);
            using(var f=new LanAccess(room,ham,41531,routes))
            {
                f.Show();
                Check(f.Controls.Find("Скопировать HO2",true).Length==2 &&
                    f.Controls.Find("Скопировать HO2",true).All(button=>!button.Enabled),"no invites when closed");
                Snap(f,folder,"Invitations");f.Close();
            }
        }
    }
    [STAThread] public static void Main(string[] args)
    {
        string folder=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
        string profile=Directory.CreateDirectory(Path.Combine(folder,Wire.NewId())).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",profile);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            if(args.Length==1){Routes();Seats(profile);}
            Screens(folder,profile);
            Console.WriteLine("PASS G2.1.1 "+checks+" checks, offline fixtures only");
        }
        catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
    }
}
