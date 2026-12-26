using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using HockeyOffice;

internal static class CoopScreens
{
    static string folder;
    static void Snap(Form f,string name)
    {
        Application.DoEvents();f.Refresh();
        using(var b=new Bitmap(f.Width,f.Height))
        {
            f.DrawToBitmap(b,new Rectangle(0,0,f.Width,f.Height));
            b.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
        }
        Console.WriteLine(name+" "+f.ClientSize+" "+f.DeviceDpi+" dpi");
    }
    static void WaitFor(Func<bool> condition, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        Console.WriteLine("Wait for line "+line);var clock=Stopwatch.StartNew();
        do {
            Application.DoEvents();Thread.Sleep(30);
            if(clock.ElapsedMilliseconds>18000){foreach(Form form in Application.OpenForms)Snap(form,"timeout-"+line);throw new Exception("window timeout at line "+line);}
        }while(!condition());
    }
    static Button Find(Control f,string caption) { return (Button)f.Controls.Find(caption,true).Single(); }
    [STAThread] public static void Main(string[] args)
    {
        folder=Directory.CreateDirectory(args[0]).FullName;
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Control.CheckForIllegalCrossThreadCalls=true;
        Exception failure=null;
        using(var kickoff=new System.Windows.Forms.Timer { Interval=1 })
        {
            kickoff.Tick+=(sender,e)=>{
                kickoff.Stop();
                try { Exercise(); } catch(Exception error) { failure=error; }
                finally { Application.ExitThread(); }
            };
            kickoff.Start();
            Application.Run();
        }
        if(failure!=null)throw new Exception("WinForms regression",failure);
    }
    static void Exercise()
    {
        using(var f=new CoopLobby())
        {
            f.Show();f.Count.SelectedIndex=2;Snap(f,"lobby");
            if(f.Tabs.TabCount>2)
            {
                f.Tabs.SelectedIndex=1;Snap(f,"lan");
                f.Tabs.SelectedIndex=2;Snap(f,"join");
            }
            f.Close();
        }
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");
        using(var s=Session.Create(path,4,false,CoopChecks.People(4),42191))
        {
            var a=s.Enter(0,"6100");
            using(var pass=new PassScreen(s,1))
            {
                pass.Show(); Snap(pass,"pass");pass.Code.Text="6101";Find(pass,"Войти").PerformClick();
                CoopChecks.Check(pass.User.Slot==1,"login");pass.Close();
            }
            using(var f=new CoopDesk(q=>s.Handle(a,q),true,true,null))
            {
                f.Show(); WaitFor(()=>!f.Busy && f.State!=null);
                Snap(f,"office");
                f.Tabs.SelectedIndex=1;Application.DoEvents();Snap(f,"my-team");
                Find(f,"Карточка").PerformClick();WaitFor(()=>!f.Busy && f.OwnedForms.Length==1);
                var card=f.OwnedForms[0];
                Snap(card,"card");
                card.Size=new Size(440,330);Snap(card,"card-small");
                Find(card,"Характеристики и сравнение").PerformClick();
                WaitFor(()=>!f.Busy && f.OwnedForms.OfType<SkillWindow31>().Any());
                var skills=f.OwnedForms.OfType<SkillWindow31>().Single();
                int count=skills.FocusChoice.Items.Count-1;
                CoopChecks.Check((count==20 || count==28) && skills.FocusChoice.Enabled &&
                    skills.Detail.Items.Count==count+Skills31.Roles.Count(r=>r.Goalie==(count==20)),"skills screen");
                Snap(skills,"skills"); skills.Close();card.Close();
                f.ClientSize=new Size(800,555);Snap(f,"small");
                Find(f,"Готов").PerformClick();WaitFor(()=>!f.Busy);
                CoopChecks.Check(f.State.League.Seats[0].Ready,"ready click");
                f.Tabs.SelectedIndex=5;Snap(f,"mail");
                f.Tabs.SelectedIndex=3;Snap(f,"bids");
                f.Tabs.SelectedIndex=4;Snap(f,"tactics");
                f.ClientSize=new Size(1060,730);
                f.Scale(new SizeF(1.25f,1.25f));
                f.ClientSize=new Size(1060,730);
                f.Tabs.SelectedIndex=0;
                Snap(f,"scale125");
                f.Scale(new SizeF(1.2f,1.2f));f.ClientSize=new Size(1260,810);
                Snap(f,"scale150");f.Close();
            }
            CoopChecks.Step(s,a,31);CoopChecks.Step(s,a,4);
            var view=CoopChecks.See(s,a);
            var b=s.Handle(a,new Query {Kind="game",Target=view.League.Games.First(x=>x.Home==0).Key}).Broadcast;
            using(var r=new CoopReplay(b))
            {
                r.Show();r.Seek.Value=340;Snap(r,"replay");
                r.ClientSize=new Size(800,540);Snap(r,"replay-small");r.Close();
            }
        }
        Console.WriteLine("PASS WinForms hotseat, password entry, ready action, view and replay");
        var profile=new Registration { Name="Owner",Club=2,Pin="TEST-G2" };
        using(var room=Session.Create(path+".lan",2,true,new[]{profile},42191))
        {
            var owner=room.Enter(0,"TEST-G2");
            var first=new LanHost(room,null,0);
            using(var peer=new LanPeer(first.Invites[0]))
            {
                var response=peer.Call(new Query { Kind="join",Name="Guest",Club=1 });
                CoopChecks.Check(response.Result.Ok,"join");
                using(var guest=new CoopDesk(peer.Call,false,false,null))
                {
                    guest.Show();WaitFor(()=>!guest.Busy && guest.State!=null);
                    Console.WriteLine("initial guest day "+guest.State.League.Day);
                    CoopChecks.Check(guest.Controls.Find("Пропустить…",true).Length==0,"client skip button");
                    Find(guest,"Готов").PerformClick();WaitFor(()=>!guest.Busy);
                    Console.WriteLine("guest ready="+guest.State.League.Seats[1].Ready);
                    CoopChecks.Send(room,owner,CoopChecks.Act(room,owner,"ready"));Console.WriteLine("host day "+room.Model.Day);
                    WaitFor(()=>!guest.Busy && guest.State.League.Day==1);
                    var iceRows=guest.State.Ice.Count;
                    Snap(guest,"guest");
                    Find(guest,"Карточка").PerformClick();WaitFor(()=>!guest.Busy && guest.OwnedForms.Length==1);
                    first.Dispose();
                    var retry=Find(guest,"Переподключиться");
                    WaitFor(()=>retry.Visible);
                    CoopChecks.Check(!guest.Tabs.Enabled && guest.OwnedForms.Length==0 && guest.State.Ice.Count==0 &&
                        guest.RosterIce31.AccessibleDescription==PositionMap.NoPlayer,"disconnected view retained");
                    Snap(guest,"offline");
                    using(var resumed=new LanHost(room,null,0))
                    {
                        retry.PerformClick();
                        WaitFor(()=>!guest.Busy && !retry.Visible && guest.State.League.Day==1);
                        CoopChecks.Check(guest.State.Ice.Count==iceRows && guest.RosterIce31.AccessibleDescription!=PositionMap.NoPlayer,"same-version reconnect");
                        CoopChecks.Step(room,owner,31);CoopChecks.Step(room,owner,8);
                        WaitFor(()=>!guest.Busy && !retry.Visible && guest.State.League.Day==40);
                        CoopChecks.Check(guest.Tabs.Enabled,"locked after reconnect");
                        guest.Tabs.SelectedIndex=6;Snap(guest,"rejoined");
                        guest.Tabs.SelectedIndex=7;
                        Find(guest,"Статистика и тренеры").PerformClick();
                        WaitFor(()=>!guest.Busy && guest.OwnedForms.Length>0);
                        var stats=guest.OwnedForms[0];Snap(stats,"totals");
                        stats.Controls.OfType<TabControl>().Single().SelectedIndex=2;Snap(stats,"coaches");
                        stats.Close();guest.Close();
                    }
                }
            }
        }
        Console.WriteLine("PASS Windows TLS guest, disabled during loss, reconnect, matches and season pages");
    }
}
