using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Standalone read-only check, no socket or simulation. Fixtures are in a disposable career.
    internal static class SeasonChecks51
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
            Console.WriteLine("OK "+message);
        }

        static void Window(string dir,Player p,SeasonLine51[] rows,string file)
        {
            using(var font=new Font("Segoe UI",10))
            using(var f=new SeasonDesk51(p.Name,p.Position,font))
            {
                f.Opacity=0;f.Present(rows);f.Show();Application.DoEvents();
                var table=f.Controls.OfType<ListView>().Single();
                Check(table.Items.Count==rows.Length && table.Columns.Count==(p.Position=="Вратарь"?13:12),"table "+file);
                Check(table.Columns.Cast<ColumnHeader>().Sum(x=>x.Width)<table.Width,"width "+file);
                if(file=="Partial")
                {
                    var partial=table.Items.Cast<ListViewItem>().First(x=>x.SubItems[3].Text.EndsWith("*"));
                    partial.Selected=true;partial.EnsureVisible();Application.DoEvents();
                }
                ScoutingV2Smoke.Capture(f,Path.Combine(dir,"History51-"+file+".png"));
                f.Close();
            }
        }

        static void Stints(Career c,Player p,string folder)
        {
            // Different clubs and a return in one season. Live and archived
            // sheets must give the same numbers even without any replay frames.
            foreach(int team in new[]{0,2,0})
            {
                c.Day+=50;
                var m=new PeriodGame{Day=c.Day,Home=team,Away=4,Stage=1,Period=3,Seed=c.Day,
                    Score=new[]{1,0},Regulation=new[]{1,0},MatchPoints=new[]{2,0},MatchCoaches=new[]{c.HeadName(team),c.HeadName(4)}};
                m.Squad.Add(new MatchPlayer{Id=p.Id,Name=p.Name,Side=0,Played=true,IceSeconds=1050,Shots=2,Goals=1});
                m.ArchivedSheet=Saves.PackOfficial41(m);c.OfficialSheets.Add(m.ArchivedSheet);c.Games.Add(m);
                c.RecordGame5(m);c.TrackCompleted();
            }
            void Verify(Career career)
            {
                var history=Projection.Seasons51(career,career.FindPro(p.Id));
                var lines=history.Where(x=>x.Year==2026).ToArray();
                Check(lines.Length==4 && lines.Last().Total && lines.Last().Games==3 &&
                    lines.Last().Goals==3 && lines[0].Team==lines[2].Team && lines[1].Team!=lines[0].Team &&
                    history.Any(x=>x.Year==2025),"career return + archive");
            }
            Verify(c);
            var path=Path.Combine(folder,"history51-test.xml");
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            Verify(copy);
            foreach(var m in copy.Games)m.ParkDetailsG1();
            Check(copy.Games.Count(x=>x.DetailsParkedG1)==3,"parked G1 records");
            copy.PastSeasons.Add(new SeasonBook{Year=2026});
            copy.SeasonYear=2027;copy.Day=Career.August(2027);
            Verify(copy);
        }

        [STAThread] public static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                string dir=Directory.CreateDirectory(Path.GetFullPath(args.Length>0?args[0]:"artifacts/history51")).FullName;
                string home=Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                var c=Career.New(0,42191);
                var p=c.FindPro("sim100093");
                int rating=p.Overall,years=p.Years,wage=p.Wage,prizes=c.Seasons5.Count;
                var rows=Projection.Seasons51(c,p);
                var parts=rows.Where(x=>x.Year==2025 && x.League==History5.K && x.Stage=="Регулярка").ToArray();
                Check(parts.Length==3 && parts.Single(x=>x.Team=="ЦСКА").Games==29 &&
                    parts.Single(x=>x.Team=="Автомобилист").Games==23 && parts.Last().Total &&
                    parts.Last().Games==52 && parts.Last().Goals==30 && parts.Last().Assists==34 &&
                    parts.Last().Shots==179 && !parts[0].Shots.HasValue,"two clubs, one season, no invented shot split");
                Check(p.Overall==rating && p.Wage==wage && p.Years==years && c.Seasons5.Count==prizes,"no side effects");
                Window(dir,p,rows,"Transfer");
                var g=c.FindPro("ivanov");
                var keeper=Projection.Seasons51(c,g);
                var reg=keeper.Single(x=>x.Year==2025 && x.League==History5.K && x.Stage=="Регулярка");
                Check(reg.Games==29 && reg.Shots==971 && reg.Saves==901 && reg.Against==70 && reg.Seconds==100977 &&
                    Math.Abs(reg.Average.Value-3600.0*70/100977)<1e-8,"known goalie line");
                Window(dir,g,keeper,"Goalie");
                var previous=Projection.Seasons51(c,c.FindPro("khl41952"));
                Check(previous.Single(x=>x.Year==2025 && x.Stage=="Плей-офф").Games==20 &&
                    previous.Single(x=>x.Year==2025 && x.Total).Games==66,"complete stage replaces ten individual games");
                var partial=c.FindPro("sim100176");
                var sample=Projection.Seasons51(c,partial);
                Check(sample.Any(x=>x.Partial && x.Stage=="Плей-офф" && x.Year==2025 && x.Games==3 &&
                    x.Team=="Динамо М"),"incomplete playoffs marked, historical club preserved");
                Window(dir,partial,sample,"Partial");
                var keeperTotal=SeasonLine51.Sum(new[]{reg,
                    new SeasonLine51{Games=1,Shots=10,Saves=9,Against=1,Seconds=1200}});
                Check(keeperTotal.Starts==null && Math.Abs(keeperTotal.Percentage.Value-91000.0/981)<1e-8 &&
                    Math.Abs(keeperTotal.Average.Value-3600.0*71/102177)<1e-8,"denominators and nullable sums");
                var nhl=new Player{Id="nhl:8479547",Name="Мэттью Филлипс",BirthYear=1998,Position="Нападающий"};
                Check(NhlSkills341.TryApply(nhl,8479547),"NHL adapter");
                var north=Projection.Seasons51(c,nhl);
                Check(north.Count(x=>x.Year==2023 && x.Team=="WSH" && x.Stage=="Регулярка")==2 &&
                    north.Single(x=>x.Year==2023 && x.League=="НХЛ" && x.Total).Games==31,"NHL return to WSH");
                foreach(var k in new[]{"sim100041","sim100254","sim100386","vhl44424","nhl:8485673"})
                    Check(!Archive51.For(k,false).Any(),"quarantine "+k);
                string json=Wire.Json().Serialize(north);
                Check(!new[]{"Origin341","StageShots","8479547","http","Ceiling","Profile","Skills","Potential"}.Any(json.Contains) &&
                    Wire.Json().Deserialize<SeasonLine51[]>(json).Length==north.Length,"public DTO only");
                using(var office=new Office(i=>Path.Combine(home,"check-"+i+".xml")))
                {
                    office.Opacity=0;office.Show();Application.DoEvents();
                    office.CheckSeasonCards51(c);
                    office.Close();
                }
                Stints(c,p,home);
                Console.WriteLine("PASS G5.1");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void CheckSeasonCards51(Career c)
        {
            game=c;
            foreach(bool own in new[]{true,false})
            {
                var p=c.Players.First(x=>x.Team>=0 && (x.Team==c.Club)==own &&
                    !x.Retired && !x.JuniorRights && Archive51.For(x.Id,x.Position=="Вратарь").Any());
                OpenProfile(p);
                var card=Desks.Last();
                ((Button)card.Controls.Find("PlayerSeasons51",true).Single()).PerformClick();
                Application.DoEvents();
                var desk=Desks.OfType<SeasonDesk51>().Single();
                var table=desk.Controls.OfType<ListView>().Single();
                if(table.Items.Count==0 || table.Items.Count!=Projection.Seasons51(c,p).Length)
                    throw new InvalidDataException("Profile → seasons: "+p.Id);
                Console.WriteLine("OK "+(own?"own":"other")+" profile → seasons");
                desk.Close();card.Close();
            }
        }
    }
}
