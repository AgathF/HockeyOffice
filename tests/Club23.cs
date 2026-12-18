using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using static CoopChecks;

namespace HockeyOffice
{
    // In-process host only. No listener, client, VPN or user saves.
    internal static class CheckClub23
    {
        internal static ClubPage23 Read(Session s,Authority who,string key,string text="")
        {
            var c=s.Model;
            var q=new Query{Kind="club23",Target=key+"/0",Year=c.SeasonYear,Club=c.Room.Members[who.Slot].Club,Name=string.IsNullOrEmpty(text)?null:text,
                Version=c.Room.Version,After=c.Room.Members[who.Slot].Feed.Count};
            var json=Wire.Json();
            var response=s.Handle(who,IpQuery.Parse(json,json.Serialize(q)));
            Check(response.Result.Ok && response.Club23!=null,key+" "+response.Result.Text);
            return json.Deserialize<Response>(json.Serialize(response)).Club23;
        }
        internal static Order Choose(Session s,Authority who,ClubRow23 row,params int[] values)
        {
            Check(row.Key!=null,"Missing action "+row.Cells[0]);
            var o=Act(s,who,"club23",row.Key);
            var v=row.Fields.Select(x=>x.Value).Concat(new int[6]).ToArray();
            Array.Copy(values,v,values.Length);
            o.Option=v[0];o.Amount=v[1];o.Years=v[2];o.Role=v[3];o.Fee=v[4];o.Seller=v[5];o.Confirm=true;
            var json=Wire.Json();
            return IpQuery.Parse(json,json.Serialize(new Query{Kind="act",Command=o})).Command;
        }

        static void Wait(CoopDesk form)
        {
            var timeout=DateTime.UtcNow.AddSeconds(35);
            do{Application.DoEvents();Thread.Sleep(10);}while(form.Busy && DateTime.UtcNow<timeout);
            Check(!form.Busy && form.State!=null,"WinForms timeout");
        }
        static void Screens(Session s,Authority guest,string dir,params string[] subset)
        {
            using(var form=new CoopDesk(q=>s.Handle(guest,q),false,true,null){Opacity=0,ShowInTaskbar=false})
            {
                form.Show();Wait(form);
                var panel=form.ClubPanel;
                form.Tabs.SelectedTab=form.Tabs.TabPages.Cast<TabPage>().First(x=>x.Text=="Мой клуб");
                Wait(form);
                int max=0;
                var sections=subset.Length>0?subset:ClubBoard23.Sections;
                foreach(string section in sections)
                {
                    panel.SelectSection(section);Wait(form);
                    var page=panel.Current;
                    Check(page!=null && page.Section==section && page.Team==21 && panel.Grid.Columns.Count>0,"screen "+section);
                    string data=Wire.Json().Serialize(page);
                    Check(!data.Contains("OWNER_ONLY") && !data.Contains("CONFIDENTIAL"),"unexpected disclosure "+section);
                    max=Math.Max(max,data.Length);
                    var action=page.Rows.FirstOrDefault(x=>x.Key!=null);
                    if(action!=null)
                    {
                        using(var edit=new ClubEdit23(action){Opacity=0,ShowInTaskbar=false})
                        {
                            edit.Show(form);Application.DoEvents();
                            Check(edit.Values().Take(action.Fields.Length).SequenceEqual(action.Fields.Select(x=>x.Value)),section+" fields");
                            edit.Close();
                        }
                    }
                    if(section=="works" || section=="staff")
                    {
                        if(section=="staff")form.Size=new Size(835,625);
                        Application.DoEvents();
                        Check(panel.Grid.ClientSize.Height>32 && panel.Grid.ClientSize.Width>300,"grid bounds");
                        using(var view=new Bitmap(panel.Width,panel.Height))
                        {
                            panel.DrawToBitmap(view,panel.ClientRectangle);
                            view.Save(Path.Combine(dir,section+".png"));
                        }
                    }
                }
                Console.WriteLine("OK "+sections.Length+" WinForms pages, editors, max chars "+max);
                form.Close();
            }
        }

        static void Quotes(Session s,Authority guest)
        {
            var c=s.Model;
            long cash=c.Money(21);
            int journal=c.Accounts[21].Journal.Count;
            int n=c.Room.Members[1].Receipts.Count;
            foreach(string section in new[]{"impact","gate"})
            {
                var page=Read(s,guest,section);
                var row=page.Rows.First(x=>x.Key!=null && x.Key.StartsWith("quote/"));
                var q=new Query{Kind="club23",Year=c.SeasonYear,Club=21,Target=row.Key+"/"+
                    string.Join("/",row.Fields.Select(x=>x.Value).Concat(Enumerable.Repeat(0,6-row.Fields.Length)))};
                var json=Wire.Json();
                var result=s.Handle(guest,IpQuery.Parse(json,json.Serialize(q)));
                Check(result.Result.Ok && result.Club23.Section=="quote" && result.Club23.Caption.Length>45,section+" preview");
            }
            Check(c.Money(21)==cash && c.Accounts[21].Journal.Count==journal && c.Room.Members[1].Receipts.Count==n,"forecast changed ledger");
            Console.WriteLine("OK player and ticket forecasts without postings");
        }

        [STAThread] public static int Main(string[] args)
        {
            string dir=Path.GetFullPath("artifacts/club23-"+Wire.NewId());
            Directory.CreateDirectory(dir);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            Console.WriteLine(dir);
            try
            {
                Application.EnableVisualStyles();
                string path=Path.Combine(dir,"test.hcoop");
                Order project,order;
                long hostMoney,guestMoney;
                string person=StaffCandidate.Pool.First(x=>x.Role==1).Name;
                var users=People(2);users[1].Club=21;
                bool integrated=args.Length==1 && args[0]=="integration";
                if(args.Length==1 && !integrated)
                {
                    File.Copy(args[0],path);
                    using(var s=Session.Load(path))
                    {
                        var guest=s.Enter(1,users[1].Pin);
                        Quotes(s,guest);
                        Screens(s,guest,dir,"gate","impact","works","staff");
                    }
                    return 0;
                }
                using(var s=Session.Create(path,2,false,users,42191))
                {
                    var c=s.Model;var host=s.Enter(0,users[0].Pin);var guest=s.Enter(1,users[1].Pin);
                    Check(c.Shared63(0) && c.SchoolSpent41[21]==0 && !c.Shop6(21).AutoStock && !c.Shop6(0).DelegateDeals,"default control");
                    c.Accounts[0].Review="OWNER_ONLY";
                    c.Accounts[0].Journal.Add(new ClubEntry{Day=c.Day,Description="CONFIDENTIAL"});
                    c.Inbox.Add(new ClubMessage{Day=c.Day,Sender="Test",Subject="OWNER_ONLY",Body="CONFIDENTIAL"});
                    c.Log("CONFIDENTIAL");
                    Check(Wire.Json().Serialize(Read(s,host,"budget")).Contains("OWNER_ONLY"),"owner report");
                    Check(!Wire.Json().Serialize(See(s,guest)).Contains("CONFIDENTIAL") &&
                        See(s,guest).League.Players.Where(x=>x.Team==0).All(x=>x.Wage==0),"private overview");
                    Check(!s.Handle(guest,new Query{Kind="club23",Club=0,Year=2026,Target="budget/0"}).Result.Ok,"read other club");
                    if(integrated)
                    {
                        var forbidden=new Query{Kind="club23",Target="budget/0",Year=2026,Club=21,Command=Act(s,guest,"ready")};
                        Check(!Rules23.Valid(forbidden),"command in club read");
                        forbidden.Command=null;forbidden.Target="not-a-page/0";
                        Check(!Rules23.Valid(forbidden),"unknown page");
                        var player=See(s,host).Sport.Forwards.First();
                        int jersey=Enumerable.Range(1,99).First(k=>!c.Players.Any(x=>x.Team==0 && x.Jersey==k));
                        var stale=Choose(s,guest,Read(s,guest,"gate").Rows.First(x=>x.Key=="gate/rates"),1100);
                        Send(s,host,Act(s,host,"number",player,jersey));
                        Send(s,guest,stale,false);
                        var mark=Act(s,guest,"watch",player);mark.Confirm=true;Send(s,guest,mark);
                        Check(!See(s,host).Sport.Watched.Contains(player),"shared watch");
                        Console.WriteLine("OK cross-module revision, read whitelist, personal watch");
                    }
                    hostMoney=c.Money(0);
                    var item=Read(s,guest,"store").Rows.First(x=>x.Key!=null && x.Key.StartsWith("store/item-"));
                    int units=7,unit=int.Parse(item.Cells[2]);
                    order=Choose(s,guest,item,item.Fields[0].Value,0,units);
                    long before=c.Money(21);
                    Send(s,host,order,false);
                    Send(s,guest,order);
                    Check(Send(s,guest,order).Repeat && c.Money(21)==before-units*unit && c.Money(0)==hostMoney,"order paid once");
                    order.Years++;Send(s,guest,order,false);order.Years--;
                    Console.WriteLine("OK owner, privacy, stock, fingerprint and replay");
                    var prices=Read(s,guest,"gate").Rows.First(x=>x.Key=="gate/rates");
                    Send(s,guest,Choose(s,guest,prices,0),false);
                    Send(s,guest,Choose(s,guest,prices,1100,430,200,600,0,15));
                    var sponsor=Read(s,guest,"partners").Rows.First(x=>x.Key!=null && x.Key.Contains("deal-"));
                    Send(s,guest,Choose(s,guest,sponsor));
                    Check(c.Money(0)==hostMoney && c.Shop6(21).Deals.Count==1,"sponsor");
                    guestMoney=c.Money(21);
                    var work=Read(s,host,"works").Rows.First(x=>x.Key!=null && x.Key.StartsWith("works/work-5-"));
                    long payment=c.Advance63(0,5);
                    project=Choose(s,host,work);
                    Check(c.StartWork(0,5)!="" && c.Accounts[0].Work<0,"no host scope");
                    Send(s,host,project);
                    Check(Send(s,host,project).Repeat && c.Money(0)==hostMoney-payment && c.Money(21)==guestMoney &&
                        c.Capacity(21)<c.Physical63(21),"shared arena and single payment");
                    hostMoney=c.Money(0);
                    Send(s,host,Choose(s,host,Read(s,host,"market",person).Rows.Single(x=>x.Cells[0]==person),9));
                    Send(s,guest,Choose(s,guest,Read(s,guest,"market",person).Rows.Single(x=>x.Cells[0]==person),11));
                    Check(c.StaffBids23.Count==2 && c.Money(0)==hostMoney && c.Money(21)==guestMoney,"unpaid competition");
                    Console.WriteLine("OK prices, sponsor, shared sectors, investment, competing staff bids");
                }
                using(var s=Session.Load(path))
                {
                    var host=s.Enter(0,users[0].Pin);var guest=s.Enter(1,users[1].Pin);var c=s.Model;
                    Check(Send(s,host,project).Repeat && Send(s,guest,order).Repeat && c.Money(0)==hostMoney &&
                        c.Money(21)==guestMoney && c.StaffBids23.Count==2 && c.Accounts[0].Work==5,"load and replay");
                    Send(s,host,Act(s,host,"ready"));
                    Send(s,guest,Act(s,guest,"ready"));
                    Check(c.Day==1 && c.StaffDeals.Single(x=>x.Name==person).Club==21 && c.StaffBids23.Count==0,"unique staff winner");
                    Check(c.Accounts[21].Ticket==1100 && c.Office62(2).LastCheck==1 && c.Office62(21).LastCheck<0,"AI control");
                    Console.WriteLine("OK one day, G62 AI and staff competition");
                }
                using(var s=Session.Load(path))
                {
                    var c=s.Model;var guest=s.Enter(1,users[1].Pin);
                    Check(c.StaffDeals.Single(x=>x.Name==person).Salary==11 && c.Accounts[0].Work==5 &&
                        c.Shop6(21).Deals.Count==1 && Send(s,guest,order).Repeat,"staff and project persistence");
                    Quotes(s,guest);
                    if(integrated)
                    {
                        Check(See(s,guest).Sport.Watched.Length==1,"lost private selection after club decisions");
                        Screens(s,guest,dir,"gate","impact","works","staff","moves");
                    }
                    else Screens(s,guest,dir);
                    // Jump to an already funded construction deadline in the disposable fixture, no simulation.
                    c.Day=c.Accounts[0].Completion;
                    c.CompleteWorks(0);c.CompleteWorks(0);
                    Check(c.Stage63(0,5)==1 && c.Stage63(21,5)==1 && c.Accounts[0].Work<0 && c.Money(0)==hostMoney,"apply once");
                    Console.WriteLine("OK load and once-only shared completion");
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
