using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Check63
    {
        internal static void Require(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException(message);
            Console.WriteLine("OK "+message);
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                string dir=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                string source=Path.Combine(dir,"previous.xml");
                File.Copy(args[1],source,true);
                var c=Saves.Read(source);
                if(args.Length<3 || args[2]=="core")
                {
                    Require(c.Offices62.Any() && c.Accounts.All(a=>a.Site63!=null),"G6.2 save, offices and default sites");
                    c.CheckMerge63();
                    c.Advance();
                    Require(c.Offices62.Select(o=>o.Team).Distinct().Count()==c.Offices62.Count,"one integrated day, unique managers");
                    c.CheckBuilding63(dir);
                    Saves.Read(source).CheckPlanning63();
                }
                if(args.Length>2 && args[2]=="ai") c.CheckPlanning63();
                if(args.Length<3 || args[2]=="ui")
                {
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    Application.EnableVisualStyles();
                    using(var office=new Office(i=>Path.Combine(dir,"test-"+i+".xml")))
                    {
                        office.Show(); Application.DoEvents();
                        office.CheckWorks63(dir); office.Close();
                    }
                }
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }

    public partial class Career
    {
        internal void CheckMerge63()
        {
            Action<bool,string> ok=Check63.Require;
            int t=Club;
            var m=CreateMatch(t,Hockey.DefaultOpponent(t),new[]{Style,2},new Player[2],true,42191);
            ok(!new PeriodGame().GoaliePlay42 && m.GoaliePlay42 && Tactic42.For("Нападающий").Length+
                Tactic42.For("Защитник").Length==14 && Tactic42.For("Вратарь").Length==5,"legacy flag + GK1 and 14/5 roles");
            ok(!ContractPolicy42.Bonuses && SnapshotFor62(t).Horizon.Length==3 && Accounts[t].Retail6!=null,
                "three-year budget, G6.1 and disabled bonuses");
            var p=Players.First(x=>x.Team==2 && x.Position=="Нападающий");
            var foreign=Observation62(p,3);
            var report=new Report {PlayerId=p.Id,ReadyDay=Day,Span=5,Author="Test"};
            report.Scan31=ScoutSlice31.Make(p,Day,t,5);
            report.Scan31.Min[0]=1; report.Scan31.Max[0]=4;
            report.Scan31.Map="030000";
            Reports.Add(report);
            var other=Observation62(p,3);
            ok(Observation62(p,t).Max[0]==4 && Map419(p,t)=="030000" &&
                (foreign==null ? other==null : foreign.Max.SequenceEqual(other.Max)),"snapshot belongs to observer");
            Reports.Remove(report);
        }

        internal void CheckBuilding63(string dir)
        {
            Action<bool,string> ok=Check63.Require;
            int t=Club;
            var a=Accounts[t];
            long cash=Money(t);
            var wage=Payroll(t);
            int k=Plan63.Lab;
            var estimate=EstimateWork63(t,k);
            int entries=a.Journal.Count(x=>x.Investment>0);
            long upkeep=MonthlyUpkeep(t);
            ok(ProjectLimit(t,k)=="","available diagnostics");
            Invest(k); Invest(k);
            ok(Money(t)==cash-estimate.Cost && a.Journal.Count(x=>x.Investment>0)==entries+1 &&
                MonthlyUpkeep(t)==upkeep && Payroll(t)==wage,"one invoice, no early maintenance or cap change");
            string save=Path.Combine(dir,"active.xml");
            Saves.Write(this,save);
            var back=Saves.Read(save);
            var b=back.Accounts[t];
            ok(b.Work==k && back.Money(t)==Money(t) && back.SiteData63(t).Paid==estimate.Cost,"G6.3 save and load during work");
            back.Day=b.Completion;
            back.CompleteWorks(t);back.CompleteWorks(t);
            ok(back.Level63(t,k)==1 && b.Work==-1 && back.Money(t)==cash-estimate.Cost &&
                back.MonthlyUpkeep(t)==upkeep+estimate.Monthly && back.Inbox.Any(x=>x.Subject=="Объект готов"),
                "completion once, service delta and notification");
            var skater=back.Players.First(x=>x.Team==t);
            skater.ReturnDay=back.Day+120;
            int width=back.Window63(skater);
            back.Day+=90;
            ok(back.Window63(skater)<width && back.Earliest63(skater)<=skater.ReturnDay &&
                back.Earliest63(skater)+back.Window63(skater)>skater.ReturnDay,"narrower medical window still covers clearance");
            int owner=0; var host=Accounts[owner];
            host.Plots=1;
            var cap=Capacity(owner);
            Cash[owner]+=1500;Reconcile(owner);
            Accounts[21].Orders.Add(new BoxOffice{Day=Day+1,Seats=new[]{0,0,cap/10}});
            ok(ProjectLimit(owner,3).Contains("проданные"),"shared presale veto");
            Accounts[21].Orders.RemoveAt(Accounts[21].Orders.Count-1);
            StartWork(owner,3);
            ok(host.Work==3 && Capacity(21)==Capacity(owner) && Capacity(owner)<cap,"shared construction closure");
            Day=host.Completion; CompleteWorks(owner);
            ok(Capacity(21)==cap+750 && host.UsedPlots==1 && EstimateWork63(owner,3).Contribution<0,
                "shared reopening, no automatic expansion profits");
            long paid=Money(owner);
            var build=EstimateWork63(owner,Plan63.Build);
            StartWork(owner,Plan63.Build);
            ok(host.Work==Plan63.Build && Infrastructure63(owner).Outstanding==build.Cost-build.Now,"new arena staged liabilities");
            ok(Payments63(owner).Count()==4 && AnnualSiteCost63(owner,Day,Day+365)==
                MonthlyUpkeep(owner)*12+build.Now*2,"first-year payment schedule");
            Day+=150;CompleteWorks(owner);CompleteWorks(owner);
            ok(paid-Money(owner)==2*build.Now,"milestone idempotence");
            Day=host.Completion;CompleteWorks(owner);CompleteWorks(owner);
            ok(paid-Money(owner)==build.Cost && !Shared63(21) && Capacity(21)==cap+750 &&
                MatchRent(owner)==0 && Capacity(owner)==build.Seats && Outstanding63(owner)==0,"all tranches, separate buildings, G7 data");
        }

        internal void CheckPlanning63()
        {
            int t=6; // G6.2 pre-season fixture, original budget and direction
            int k=Decide63(t);
            Check63.Require(k>=0 && Accounts[t].Work==k && Decide63(t)<0,"one funded AI decision: "+Decisions62.LastOrDefault());
        }
    }

    internal partial class Office
    {
        internal void CheckWorks63(string dir)
        {
            WindowState=FormWindowState.Normal;
            Size=new Size(1420,930);
            pages.SelectedTab=economyPage;
            section=2; RenderEconomy(); Application.DoEvents();
            var desk=economyBody.Controls.OfType<WorksDesk63>().Single();
            int[] picks={3,6,16,19,21,-1,-1};
            for(int i=0;i<7;i++)
            {
                desk.SelectPage(i,picks[i]);
                Application.DoEvents();
                if(i==0)
                {
                    var g=desk.Controls.OfType<Panel>().SelectMany(x=>x.Controls.OfType<DataGridView>()).Single();
                    g.CurrentCell=g.Rows[g.Rows.Count-1].Cells[0];
                    Application.DoEvents();
                    ScoutingV2Smoke.Capture(this,Path.Combine(dir,"G63-Venue.png"));
                    desk.SelectPage(0,3);
                }
                if(i!=5) ScoutingV2Smoke.Capture(this,Path.Combine(dir,"G63-"+i+".png"));
            }
            Change(()=>game.Invest(Plan63.Video));
            infrastructure.Page=5; RenderEconomy();
            ScoutingV2Smoke.Capture(this,Path.Combine(dir,"G63-5.png"));
            Size=new Size(1280,850);
            zoom.SelectedIndex=2;
            Application.DoEvents();
            desk=economyBody.Controls.OfType<WorksDesk63>().Single();
            desk.SelectPage(3,18);
            ScoutingV2Smoke.Capture(this,Path.Combine(dir,"G63-Scale.png"));
            Check63.Require(game.Accounts[game.Club].Work==Plan63.Video,"seven pages + scaled layout and project");
        }
    }
}
