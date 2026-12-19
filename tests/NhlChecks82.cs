using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class NhlChecks82
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException(detail);
            Console.WriteLine("OK "+detail);
        }
        static readonly string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","g82");
        static string File82(string name)=>Path.Combine(Root,name);

        [STAThread] static int Main(string[] args)
        {
            try
            {
                Directory.CreateDirectory(Root);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",File82("test-"+Guid.NewGuid().ToString("N")));
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                foreach(var action in args)
                {
                    if(action=="solo")Solo();
                    else if(action=="camp")Camp();
                    else if(action=="trade")NhlCoopTradeChecks82.Run();
                    else if(action=="calendar")NhlCalendar82Checks.Run();
                    else if(action=="pay")NhlFinance82Checks.Run();
                    else if(action=="coop")NhlCoopChecks82.Run();
                    else if(action=="screens")Screens();
                    else if(action=="summer")Summer();
                    else throw new ArgumentException(action);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
        static void Solo()
        {
            int club=NhlRules82.Team("DAL");
            var c=Career.NewOffice31(club,8293,true);
            Check(c.Date==new DateTime(2026,8,1) && c.Club==club && c.HasNhl82 &&
                c.August82.Count(x=>x.ExistingId!=null)==173 && c.Reserve82.Count==269,"August opening, 173 links, 269 reserves");
            c.ValidateNhl82();
            Check(Nhl82.Teams.All(t=>!string.IsNullOrEmpty(c.HeadName(t)) && c.Players.Count(p=>p.Team==t)>=20 && c.ClubRow7(t,2026).Played==0)
                 && c.Players.Count(p=>Nhl82.Is(p.Team))==727,"32 clubs, starters and bench, no duplicate person");
            Check(c.LocalCap82("register",null)==null,"initial DAL roster submission");
            var first=c.NhlSchedule82(2026).First(f=>(f.Home==club||f.Away==club) &&
                c.NhlSchedule82(2026).Count(g=>g.Day==f.Day)>=2 && c.Schedule(2026).Any(g=>g.Day==f.Day));
            c.Day=first.Day-1;
            c.Advance();
            Check(c.Day==first.Day,"one shared match day "+c.Date);
            NhlSimulation82Checks.Run(c);
            var view=Projection.Year(c,2026);
            Check(view.Divisions.Length==4 && view.Divisions.All(v=>v.Table.Length>0) &&
                view.Divisions.Single(v=>v.League==History5.K).Players.Length>0 &&
                view.Divisions.Single(v=>v.League==History5.N).Players.Length>0,"other league standings and individual lines");
            var origin=c.Players.Concat(c.Reserve82).Where(p=>p.NhlModel82!=null).ToDictionary(p=>p.Id,p=>Convert.ToBase64String(p.Profile31.Points));
            var save=File82("test.xml");
            Saves.Write(c,save);
            var read=Saves.Read(save);
            Check(read.Day==c.Day && read.Club==club && read.Offices7.Count()==84 &&
                read.NhlStandings82().Single(r=>r.Club==club).Played==1 &&
                read.CapView82(club).Used==c.CapView82(club).Used &&
                read.Players.Concat(read.Reserve82).Count(p=>p.NhlModel82!=null && origin[p.Id]==Convert.ToBase64String(p.Profile31.Points))==origin.Count && origin.Count>=996,
                "save and restore, all NHL skill profiles, NHL standings and cap");
            var ska=Career.NewOffice31(Hockey.Clubs.ToList().FindIndex(n=>n=="СКА"),8294,true);
            ska.Day=first.Day-1;ska.Advance();
            var other=Projection.Year(ska,2026).Divisions.Single(v=>v.League==History5.N);
            Check(other.Calendar.Any(g=>!g.Future24) && other.Players.Any(p=>p.Games>0) &&
                ska.MatchesOn(first.Day).Where(g=>Nhl82.Is(g.Home)).All(g=>g.FrameCount==0),"SKA views background NHL results and stats");
        }

        static void Camp()
        {
            int club=NhlRules82.Team("SJS");
            var c=Career.NewOffice31(club,82673,true);
            var ufa=c.Players.Where(p=>p.Team<0 && c.Domestic82(club,p)).OrderBy(p=>p.Wage).ToList();
            Check(ufa.Count==14 && !c.Domestic82(0,ufa[0]),"14 NHL free agents on August 1, no international bypass");
            string why="";
            foreach(var p in ufa)
            {
                why=c.SubmitFreeAgentOffer(p,club,Math.Max(25,p.Wage*2),1,0);
                if(c.AgentOffers.Count>0)break;
            }
            Check(c.AgentOffers.Count>0,"NHL two-day auction opened. "+why);
            var offered=ufa.Single(p=>p.Id==c.AgentOffers.First(o=>o.Club==club).PlayerId);
            c.Advance();
            c.Advance();
            Check(Nhl82.Is(offered.Team) && offered.TermsG41?.Currency=="USD","NHL auction settled in USD");
            var opening=c.NhlPreseason82(2026).First(g=>g.Home==club || g.Away==club);
            c.Day=opening.Day;
            c.PlayNhl82().GetAwaiter().GetResult();
            var g1=c.MatchesOn(c.Day).Single(g=>g.Home==club || g.Visitors==club);
            Check(g1.Stage==0 && g1.Period==3 && !g1.Forfeit && c.NhlStandings82().All(r=>r.Played==0),"preseason match excluded from standings");
            var path=File82("camp.xml");
            Saves.Write(c,path);c=Saves.Read(path);
            Check(c.MatchesOn(c.Day).Count(g=>g.Home==club || g.Visitors==club)==1,"one preseason report after loading");
        }

        static void Summer()
        {
            var c=Career.NewOffice31(NhlRules82.Team("DAL"),8215,true);
            c.Day=(new DateTime(2027,6,30)-Fixture.Start).Days;
            c.Advance();
            Check(c.Date==new DateTime(2027,7,1) && c.NhlPayroll82.All(b=>b.Year==2027),"July contract year");
            c.Day=Career.August(2027)-1;c.Advance();
            Check(c.SeasonYear==2027 && c.NhlSchedule82(2027).Length==1344 && c.Offices7.Count()==84,"August prepared season transition");
            c.ValidateNhl82();
        }
        static void Capture(Form f,string name)
        {
            f.Update();Application.DoEvents();
            using(var bmp=new Bitmap(f.Width,f.Height))
            {
                f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));bmp.Save(File82(name+".png"),ImageFormat.Png);
            }
        }
        static void Screens()
        {
            int team=NhlRules82.Team("DAL");
            using(var pick=new ChooseLeague73(team))
            {
                pick.Show();Application.DoEvents();Check(pick.Team==team,"NHL team picker");
                Capture(pick,"NHL-Choice");pick.Close();
            }
            var c=Career.NewOffice31(team,8230,true);
            var cap=c.CapView82(team);
            File.WriteAllLines(File82("DAL-Opening.csv"),new[]{"Игрок;Статус;Амплуа;Сумма под потолком USD;Cap hit USD;AAV USD;Оклад USD;Выплата USD;Удержано USD;Примечание"}
                .Concat(cap.Rows.Select(r=>string.Join(";",new[]{r.Name,r.Status,r.Position,""+r.Charge,""+r.Cap,""+r.Aav,""+r.Base,""+r.Cash,""+r.Kept,r.Notes}
                .Select(s=>"\""+(s??"").Replace("\"","\"\"")+"\"")))),new UTF8Encoding(true));
            Saves.Write(c,Saves.FileFor(team));
            using(var office=new Office(Saves.FileFor))
            {
                office.Show();Application.DoEvents();
                Capture(office,"NHL-Office");
                var tabs=office.Controls.OfType<Panel>().SelectMany(a=>a.Controls.OfType<Panel>()).SelectMany(a=>a.Controls.OfType<TabControl>()).FirstOrDefault();
                if(tabs!=null){foreach(TabPage tab in tabs.TabPages){tabs.SelectedTab=tab;Application.DoEvents();}tabs.SelectedIndex=0;Console.WriteLine("OK tabs "+tabs.TabCount);}
                using(var timer=new System.Windows.Forms.Timer{Interval=450})
                {
                    timer.Tick+=(s,e)=>{var f=Application.OpenForms.Cast<Form>().FirstOrDefault(w=>w.Text.StartsWith("НХЛ · регистрация"));
                        if(f!=null){timer.Stop();Capture(f,"NHL-Cap");f.Close();}};
                    timer.Start();
                    NhlCapDesk82.Show(office,()=>c.CapView82(team),c.LocalCap82);
                }
                office.Close();
            }
            Check(File.Exists(File82("NHL-Cap.png")),"captured selection, office and payroll");
        }
    }
}
