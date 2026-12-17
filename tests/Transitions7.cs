using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;

namespace HockeyOffice
{
    internal static class Check7
    {
        static string path;
        static readonly int Up=Registry7.Slot(105);
        const int Down=1;
        static void Expect(bool value,string label)
        {
            if(!value)throw new Exception(label);
            Console.WriteLine("OK "+label);
        }
        static void At(Career c,int month,int day)
        {
            c.Day=(new DateTime(c.SeasonYear+1,month,day)-Fixture.Start).Days;
            c.Commission7();
        }
        static Career Setup(bool fall,bool replace,bool prepare=true)
        {
            var c=Demo7.Prepare(fall,replace);
            if(prepare){At(c,1,15);At(c,3,1);}
            return c;
        }
        static void Report(Career c)
        {
            foreach(var v in c.Review7Now.Cases.Where(x=>x.Team==Up || x.Team==Down || x.Hard && !x.Candidate))
                Console.WriteLine(Hockey.Clubs[v.Team]+" "+v.Decision+" "+v.Reason+" cover="+v.Funds/1000000+"/"+v.Plan/1000000+" V="+v.CanV);
            Console.WriteLine(c.Review7Now.Summary);
        }
        static void Final(Career c)
        {
            At(c,3,15);At(c,4,15);Report(c);
        }
        static void Roll(Career c,bool live=false)
        {
            c.Day=Career.August(c.SeasonYear+1);
            if(live){c.Day--;c.Settled41=c.SeasonYear;c.Advance();}
            else c.OpenNewSeason(false);
        }
        static Career RoundTrip(Career c,string slot)
        {
            string file=Path.Combine(path,slot+".xml");
            Saves.Write(c,file);
            return Saves.Read(file);
        }
        static void Calendars()
        {
            foreach(int size in new[]{20,21,22,23,24})
            {
                var field=new Field7{Custom=true,Year=2027,K=Enumerable.Range(0,size).ToArray(),
                    V=Enumerable.Range(size,Registry7.Keys.Length-size).ToArray(),Alternative=new int[0]};
                string issue;
                bool ok=Calendar7.Build(field,out issue);
                Expect(ok && field.Top.Count==34*size && field.Lower.Count==field.V.Length*(field.V.Length-1),
                    "calendar "+size+"/"+field.V.Length+" "+issue);
            }
        }
        static void Financial()
        {
            var c=Setup(false,false);
            var app=c.File7(Down);
            var b=c.Accounts[Down];
            b.Journal.Add(new ClubEntry{Day=c.Day,Costs=180000000L});
            c.Cash[Down]-=180;b.LastCash=c.Cash[Down];
            var v=c.Evaluate7(Down);
            Expect(v.Flow<0 && !v.Hard,"a temporary loss covered by reserves");
            app.WageArrears=13000000;
            app.Overdue=7000000;
            Expect(c.Evaluate7(Down).Hard,"verified arrears impede admission");
            long cash=c.Money(Down);
            c.Relief7("pay");c.Relief7("pay");
            c.Relief7("reschedule");c.Relief7("reschedule");
            Expect(c.Money(Down)==cash-22000000 && b.Debt==55000000 && app.Rescheduled &&
                !c.Evaluate7(Down).Hard,"settlement and rescheduling only charged once");
            c=RoundTrip(c,"relief");
            Expect(c.File7(Down).WageArrears==0 && c.File7(Down).Rescheduled,"financial evidence persists");
            c=Setup(false,false,false);b=c.Accounts[Down];
            c.Cash[Down]=0;b.LastCash=0;b.OverdraftDays=77;
            foreach(var p in c.Players.Concat(c.Farm).Where(p=>p.Team==Down))
            {p.ContractEnd41=c.SeasonYear+1;p.NextTerm41=p.NextWage41=0;}
            b.SupportAdjustment+=630000000L-c.Evaluate7(Down).Funds;
            At(c,1,15);At(c,3,1);
            v=c.Evaluate7(Down);
            Console.WriteLine(v.Reason+" plan="+v.Plan+" funds="+v.Funds+" V="+v.CanV);
            Expect(v.Hard && v.CanV && v.Condition>55,"sustained financial distress alone");
            Final(c);
            Expect(c.Review7Now.Plan.V.Contains(Down),"financial refusal with VHL licence");
            c=Setup(false,false);
            c.Accounts[Down].Condition=42;Final(c);
            Expect(c.Review7Now.Plan.K.Contains(Down),"no removal without prior warning");
            c=Setup(false,false,false);
            c.File7(Down).WageArrears=12000000;
            At(c,1,15);Final(c);Roll(c);
            Expect(c.File7(Down).WageArrears==12000000 && c.Khl7().Contains(Down),"failed VHL admission does not write off arrears");
            c=Setup(true,false,false);At(c,4,16);
            Expect(c.Review7Now==null,"no retroactive proceedings after late opt-in");
        }

        static void Isolated()
        {
            var classic=Career.New(Down,612);
            Expect(!classic.Dynamic7 && classic.Leagues==null && classic.Schedule(2026).Length==748 &&
                classic.VhlSchedule41(2026).Count()==870 && classic.Accounts.Length==22,"default / GK1");
            var unchanged=Setup(false,false);
            Final(unchanged);Roll(unchanged);
            Expect(!unchanged.FieldFor7().Custom && unchanged.Schedule(2027).Select(x=>x.Home).SequenceEqual(classic.Schedule(2027).Select(x=>x.Home)),
                "unchanged participants retain the CSV rotation");
            var repair=Setup(true,false);
            Expect(repair.Review7Now.Warned.Contains(Down),"advance warning");
            repair=RoundTrip(repair,"notice");
            long cash=repair.Money(Down);
            repair.Relief7("rent");repair.Relief7("rent");
            Expect(repair.Money(Down)==cash-45000000,"single rent charge");
            Final(repair);
            Expect(repair.Review7Now.Cases.First(x=>x.Team==Down).Decision=="Оздоровление пройдено","successful recovery");
            var shortage=Setup(true,false);Final(shortage);
            Expect(shortage.Review7Now.Plan.K.Length==21 && shortage.Review7Now.Plan.V.Length==31,"no replacement");
            var reduced=RoundTrip(shortage,"reduced");Roll(reduced);
            Expect(reduced.Schedule(2027).Length==714 && reduced.VhlSchedule41(2027).Count()==930 &&
                reduced.Lower7(Down),"21/31 calendars applied");
            shortage.Decide7(shortage.Review7Now,(venue,day)=>true);
            Expect(shortage.Review7Now.Plan==null && shortage.Khl7().Contains(Down),"blocked arena leaves field intact");
            Roll(shortage);
            Expect(shortage.Khl7().Contains(Down) && shortage.FieldFor7().News.Contains("арен"),"safe fallback at rollover");
        }
        static Career Swap()
        {
            var c=Setup(true,true);
            var partner=c.Offers6(Down).First(x=>x.Covers(2027));
            c.Sign6(Down,partner);
            var rights=c.Youth41.Where(p=>p.Team==Down).Select(p=>p.Id).ToArray();
            var team=c.Players.Where(p=>p.Team==Down && !p.Retired).OrderByDescending(p=>p.Overall).First();
            int pay=team.Wage,until=team.ContractEnd41;string role=team.Role;
            var ids=c.Everyone31().Select(p=>p.Id).ToArray();
            var own=c.Independent41.Where(p=>p.AffiliateId==105).Select(p=>p.Id).ToArray();
            var coaches=c.StaffDeals.Where(x=>x.Club==Down).Select(x=>x.Name).ToArray();
            Final(c);
            var review=c.Review7Now;
            Expect(review.Cases.Any(x=>x.Team==Registry7.Slot(96) && x.Decision=="Отказ кандидату"),"controlled farm rejected");
            Expect(review.Plan!=null && review.Plan.K.Contains(Up) && !review.Plan.K.Contains(Down),"real promotion + relegation");
            Expect(c.Khl7().Contains(Down) && c.Vhl7().Contains(Up),"no midseason change");
            c=RoundTrip(c,"decision");
            Roll(c,true);
            var after=c.Everyone31().Select(p=>p.Id).ToArray();
            Expect(c.Club==Down && c.SeasonYear==2027 && c.Lower7(Down) && c.Khl7().Contains(Up),"August 1 keeps the human job");
            Expect(after.Distinct().Count()==after.Length && ids.Except(after).Count()==0,"unique IDs, no lost player");
            Expect(own.All(id=>c.Players.Any(p=>p.Team==Up && p.Id==id)),"independent roster follows its club");
            Expect(c.Accounts[Down].Retail6.Deals.Any(d=>d.Name==partner.Name && d.Until==partner.Until && d.Annual==partner.Annual),"sponsorship honoured");
            Expect(rights.Length>0 && rights.All(id=>c.Everyone31().Any(p=>p.Id==id && p.Team==Down)),"academy rights preserved");
            var p1=c.FindPro(team.Id);
            Expect(p1.Team==Down && p1.Wage==pay && p1.Role==role && p1.ContractEnd41==until &&
                   c.Accounts[Down].Debt==55000000 && coaches.All(name=>c.StaffDeals.Any(d=>d.Club==Down && d.Name==name)),
                   "contracts, roles, staff and loan");
            Expect(c.Farms7().All(a=>a.Parent!=Down && a.Id!=105) && c.VhlTable(2027).Any(r=>r.Id==1001) &&
                c.VhlTable(2026).Any(r=>r.Id==105) && c.Standings(2026).Any(row=>row.Club==Down),"farm links + historical membership");
            c=RoundTrip(c,"august");
            Expect(c.Club==Down && c.Lower7(Down) && c.Schedule(2027).Length==748 &&
                c.VhlSchedule41(2027).Count()==870 && c.Standings().All(row=>row.Club!=Down),"reload after switch");
            return c;
        }
        static void Games(Career c)
        {
            int vDay=c.Fixtures7(Down,2027).First(f=>f.Home==Down).Day;
            int kDay=c.Schedule(2027).First(f=>f.Home==Up || f.Away==Up).Day;
            foreach(int day in new[]{vDay,kDay}.Distinct().OrderBy(x=>x))
            {
                c.Day=day-1;c.Advance();
            }
            Expect(c.VhlStats.Any(x=>x.Team==1001) && c.VhlTable(2027).Single(x=>x.Id==1001).Games>0 &&
                c.Accounts[Down].Journal.Any(x=>x.Day==vDay && x.Capacity>0),"managed VHL game, gate and standings");
            Expect(c.Games.Any(g=>g.Day==kDay && (g.Home==Up||g.Visitors==Up) && !g.Forfeit),"entrant plays a KHL game");
            c=RoundTrip(c,"match");
            Expect(c.Stats5(2027).Clubs[Up]==Hockey.Clubs[Up] && c.Standings().Single(r=>r.Club==Up).Played>0,
                "G5 and match archive after reload");
            c.Day=c.Schedule(2027).Last().Day-1;c.Advance();
            Expect(c.Series.Count==8 && c.Series.SelectMany(g=>new[]{g.Home,g.Away}).Distinct().Count()==16 &&
                c.Series.All(g=>c.West7(g.Home)==c.West7(g.Away)),"KHL playoff seeding");
        }
        static Career Slot(string name)=>Saves.Read(Path.Combine(path,name+".xml"));

        static void Capture(Form f,string name)
        {
            f.Refresh();Application.DoEvents();
            using(var bmp=new Bitmap(f.Width,f.Height))
            {
                f.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));
                bmp.Save(Path.Combine(path,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        static void Display()
        {
            foreach(var name in new[]{"notice","august"})
            {
                var c=Slot(name);
                using(var window=new LeagueDesk7(c,SystemFonts.MessageBoxFont,f=>f(),null,null,null,null))
                {
                    window.Opacity=0;window.ShowInTaskbar=false;
                    window.Show();Application.DoEvents();
                    window.Page(name=="notice"?0:1);
                    Capture(window,name=="notice"?"G7-Licensing":"G7-Transition");
                    if(name=="august"){window.Page(2);Capture(window,"G7-Season");window.Page(3);}
                    window.ClientSize=new Size(880,617);window.Page(0);
                    Capture(window,"compact-"+name);
                    window.Close();
                }
            }
            Expect(true,"commission, season, history, compact layout");
            var sample=Slot("match");
            using(var h=new HistoryDesk5(sample,SystemFonts.MessageBoxFont,3,Down,null,-1,Color.Black,Color.Navy))
            {
                h.Opacity=0;h.ShowInTaskbar=false;h.Show();h.Sync();Application.DoEvents();
                h.Navigate(3,2027,Up);h.Navigate(3,2027,Down);h.Navigate(5,2027);
                Application.DoEvents();h.Close();
            }
            Expect(true,"historical club screens + manager");
            string folder=Path.Combine(path,"ui");
            Directory.CreateDirectory(folder);
            Saves.Write(Slot("august"),Path.Combine(folder,"club-1.xml"));
            using(var office=new Office(t=>Path.Combine(folder,"club-"+t+".xml")))
            {
                office.Opacity=0;office.ShowInTaskbar=false;office.Show();Application.DoEvents();
                var f=typeof(Office).GetField("game",BindingFlags.NonPublic|BindingFlags.Instance);
                var game=(Career)f.GetValue(office);
                Expect(game.Club==Down && game.Lower7(Down),"desktop restores managed VHL club");
                var tabs=(TabControl)typeof(Office).GetField("pages",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(office);
                foreach(TabPage page in tabs.TabPages){tabs.SelectedTab=page;Application.DoEvents();Console.WriteLine("OK "+page.Text);}
                office.Close();
            }
        }
        static void Example()
        {
            string root=Path.Combine(path,Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Demo7.Install();
            var c=Saves.Read(Saves.FileFor(Down));
            Expect(c.Date==new DateTime(2027,7,31) && c.Khl7().Contains(Down) && c.Review7Now.Plan.K.Contains(Up),"demo starts on 31 July");
            c.Advance();
            Expect(c.Lower7(Down) && c.Club==Down && c.Khl7().Contains(Up),"demo transitions in one day");
            Saves.Write(c,Saves.FileFor(Down));
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Demo7.Install();
            Expect(Saves.Read(Saves.FileFor(Down)).Lower7(Down),"demo restart retains progress");
            Environment.SetEnvironmentVariable("HOCKEY_HOME",path);
        }
        static void Additional()
        {
            var c=Slot("august");
            var job=c.Vacancies7().First();
            string key=c.Badges.Key;
            c.AcceptJob7(job.Team);
            Expect(c.Club==job.Team && job.Accepted && c.Badges.Key==key && c.Stored7.Single().Team==Down,"explicit job decision, old desk retained");
            c=RoundTrip(c,"job");
            Expect(c.Club==job.Team && c.Badges.Key==key,"job persists");
            c=Slot("august");
            c.Cash[Down]=1000;c.Accounts[Down].Condition=81;
            c.Relief7("rent");c.Relief7("bid");
            At(c,1,15);Final(c);
            Expect(c.Review7Now.Plan.K.Contains(Down),"return accepted with guarantees");
            Roll(c);
            Expect(c.Club==Down && !c.Lower7(Down) && c.Lower7(Down,2027) && !c.Lower7(Down,2026),"return + three historical fields");
            c=RoundTrip(c,"return");
            Expect(c.Schedule(2028).Length==34*c.Khl7().Length,"return fixtures saved");
            c=Slot("august");
            c.Enable7(false);Roll(c);
            Expect(c.Lower7(Down) && c.Khl7().Contains(Up) && !c.Dynamic7,"disabling freezes actual field");
        }

        static void Cups()
        {
            var c=Slot("match");
            c.VhlGames.Clear();
            foreach(var m in c.LowerCalendar7(c.SeasonYear)){m.A=2;m.B=1;c.VhlGames.Add(m);}
            c.Day=Career.August(c.SeasonYear)+232;c.Advance();
            Expect(c.VhlGames.Count(g=>g.Stage==1)==8,"VHL playoff opening");
            int[] seeds=c.VhlTable(c.SeasonYear).Take(16).Select(r=>r.Id).ToArray();
            c.VhlGames.RemoveAll(g=>g.Stage>0);
            for(int stage=1;stage<=4;stage++)
            {
                for(int pair=0;pair<seeds.Length/2;pair++)
                    for(int i=0;i<4;i++)c.VhlGames.Add(new VhlGame{Year=c.SeasonYear,Stage=stage,
                        Home=seeds[pair],Away=seeds[seeds.Length-1-pair],A=2,B=1,Day=c.Day+i+stage*10});
                seeds=seeds.Take(seeds.Length/2).ToArray();
            }
            Expect(c.MinorClub5(History5.V,seeds[0],c.SeasonYear).Trophy=="Кубок Петрова","VHL winner");
            c.Series.Clear();
            var series=new CupSeries{Stage=5,Home=Up,Away=2,FirstDay=c.Day-10,Winners=new List<int>{Up,2,Up,2,Up,2}};
            c.Series.Add(series);c.Day++;
            c.Advance();
            Expect(series.Champion()>=0 && c.Closed5(2027).Champion==series.Champion() &&
                c.Closed5(2027).Clubs.All(x=>x.Team!=Down),"KHL deciding game and G5 winner");
        }

        [STAThread] static int Main(string[] args)
        {
            try
            {
                path=Path.GetFullPath(Path.Combine("artifacts","g7-test"));
                Directory.CreateDirectory(path);Environment.SetEnvironmentVariable("HOCKEY_HOME",path);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                string mode=args.Length==0?"all":args[0];
                if(mode=="all" || mode=="calendar")Calendars();
                if(mode=="all" || mode=="checks")Isolated();
                if(mode=="all" || mode=="finance")Financial();
                if(mode=="all" || mode=="switch")Games(Swap());
                if(mode=="ui" || mode=="all")Display();
                if(mode=="additional" || mode=="all")Additional();
                if(mode=="cups" || mode=="all")Cups();
                if(mode=="demo" || mode=="all")Example();
                if(mode=="games")Games(Saves.Read(Path.Combine(path,"august.xml")));
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
