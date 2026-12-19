using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Two manual choices and two prepared date boundaries. Session is a local
    // hot seat. No transport, game results or synthetic playoff series.
    internal static class Draft84Checks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("G84: "+detail);
        }

        static Order Command(Overview v,string action,string id,int option)
        {
            var o=Order.Make(v,action,id).With(option);
            o.Years=v.Draft84.Year;
            return o;
        }

        static Answer Send(Session s,Authority a,Order o)=>s.Handle(a,DeskCommands231.Request(o)).Result;

        static void Window(Overview v)
        {
            var d=v.Draft84;
            using(var f=new DraftWindow84(v.Club,d,(k,id)=>Order.Make(v,k,id),
                o=>throw new InvalidOperationException("Unexpected order during preview"),()=>d))
            {
                f.Opacity=0;f.ShowInTaskbar=false;
                f.Show();Application.DoEvents();
                var table=(ListView)f.Controls.Find("DraftTable84_0",true).Single();
                var tabs=(TabControl)table.Parent.Parent;
                int[] counts={d.Pool.Length,d.Picks.Length,d.Rights.Length,d.History.Length};
                Check(tabs.TabCount==4 && counts.All(n=>n>0),"draft tabs");
                for(int i=0;i<4;i++)
                {
                    tabs.SelectedIndex=i;
                    var grid=(ListView)f.Controls.Find("DraftTable84_"+i,true).Single();
                    Check(grid.Items.Count==counts[i],"draft list "+i);
                }
                f.Close();
            }
        }

        static void Local(int team)
        {
            var c=Career.NewOffice31(team,8411,true);
            var d=Projection.Draft84(c,team);
            Check(d!=null && d.Year==2027 && !d.CanPick && c.Draft84.Archive.Count(x=>x.Year==2026)==223 &&
                c.Draft84.Archive.Count==896 && c.Draft84.Picks.Count==0,"opening history");
            Check(d.Picks.Length==224 && d.Picks.All(x=>x.Number==0) &&
                d.Picks.Any(x=>x.Round==2 && x.Origin==Hockey.Clubs[NhlRules82.Team("DAL")] &&
                    x.Owner==Hockey.Clubs[NhlRules82.Team("VAN")]),"pre-lottery ownership");
            Check(c.Draft84.Pool.Count>=224 && c.Draft84.Pool.All(id=>c.Draft84.Find(id).Eligible(2027)) &&
                c.Draft84.Pool.Distinct().Count()==c.Draft84.Pool.Count,"unique eligible pool");
            var gate=new Claim84{Born=20090915};
            Check(gate.Eligible(2027),"birthday on cutoff");
            gate.Born++;
            Check(!gate.Eligible(2027),"birthday after cutoff");
            gate.Born=20070910;gate.Attempts=1;gate.Year=2025;
            Check(gate.Eligible(2027),"eligible re-entry");
            gate.Attempts=2;
            Check(!gate.Eligible(2027),"no third selection");
            var early=Order.Local(c,"pick84",d.Pool.First().Id).With(1);
            early.Years=d.Year;
            Check(!Decision231.Local(c,early).Ok,"no early selection");
            var auto=Order.Local(c,"auto84").With(1);
            auto.Years=d.Year;
            Check(Decision231.Local(c,auto).Ok && Projection.Draft84(c,team).Auto &&
                Decision231.Local(c,auto).Repeat,"single-player delegation");
            Console.WriteLine("PASS 2026 archive, birthday, re-entry and local rules. Opening class {0}, generated {1}.",
                c.Draft84.Pool.Count,c.Draft84.Pool.Count(id=>id.StartsWith("rook84-")));
            Development84Checks.Run(c);
        }

        static string Contract(Player p)=>string.Join("|",p.Id,p.Team,p.Signed,p.ContractStartSeason,
            p.ContractEnd41,p.Years,p.Wage,p.AffiliateId,p.JuniorRights);

        static void Mixed(string path,int team)
        {
            var people=CoopChecks.People(2);
            people[1].Club=team;
            string russian,terms,rookie;
            int expiry,number;
            Order submitted;
            using(var s=Session.Create(path,2,false,people,8411))
            {
                var c=s.Model;
                var host=s.Enter(0,people[0].Pin);
                var guest=s.Enter(1,people[1].Pin);
                var due=c.Draft84.Register.First(x=>x.Held && x.End==2027 && x.Review &&
                    c.Draft84.Unsigned.Any(p=>p.Id==x.Id));
                c.Day=(new DateTime(2027,6,1)-Fixture.Start).Days;
                c.DraftDay84();
                Check(due.Held,"expiry is inclusive");
                c.Day++;
                c.DraftDay84();
                Check(!due.Held,"expired rights");
                c.Day=(new DateTime(2027,6,27)-Fixture.Start).Days;
                c.DraftDay84();
                var v=CoopChecks.See(s,guest);
                var d=v.Draft84;
                var home=CoopChecks.See(s,host);
                Check(!s.Lan && home.Draft84==null && d!=null && d.CanPick &&
                    d.Owner==team && d.Number==c.Draft84.Turn.Number,"private draft desk and order");
                Check(!Send(s,host,Order.Make(home,"skip").With(1,true)).Ok &&
                    c.Day==home.League.Day && c.Draft84.Turn.Owner==team,"host cannot skip guest choice");
                string json=Wire.Json().Serialize(v);
                Check(Encoding.UTF8.GetByteCount(json)<Wire.Limit &&
                    !new[]{"Profile31","Origin341","Ceiling","Room343","Adjusted1000","NhlPayBook82",
                        "Draft84.dat","RatingId","August82","BargainingSeed"}.Any(json.Contains),"private state in projection");
                var b=c.Draft84;
                Check(b.Picks.Count==224 && b.Picks.Select(x=>x.Number).SequenceEqual(Enumerable.Range(1,224)) &&
                    b.Picks.GroupBy(x=>x.Round).Count(g=>g.Select(x=>x.Original).Distinct().Count()==32)==7 &&
                    b.Picks.Any(x=>x.Round==2 && x.Original==NhlRules82.Team("DAL") && x.Owner==NhlRules82.Team("VAN")),
                    "seven rounds and transferred picks");
                var lottery=c.LotteryResults84.Single(x=>x.Year==2027);
                Check(lottery.Drawn.Distinct().Count()==2 && lottery.FirstRound.Distinct().Count()==32 &&
                    Enumerable.Range(0,2).All(i=>lottery.From(i)-lottery.To(i)<=10),"lottery constraints");
                Window(v);
                var candidates=d.Pool.ToDictionary(x=>x.Id);
                var player=c.Everyone31().Where(p=>p.Team>=0 && !Nhl82.Is(p.Team) && candidates.ContainsKey(p.Id))
                    .OrderByDescending(p=>p.Signed && !p.JuniorRights).ThenByDescending(p=>p.ContractEnd41)
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).First();
                russian=player.Id;terms=Contract(player);number=d.Number;
                expiry=2027+(b.Find(russian).Age(2027)==18?4:3);
                submitted=Command(v,"pick84",russian,number);
                var stale=Command(v,"pick84",russian,number);
                stale.Revision++;
                Check(!Send(s,host,submitted).Ok && !Send(s,guest,stale).Ok &&
                    !Send(s,guest,Command(v,"pick84",russian,number+1)).Ok &&
                    b.Turn.Number==number && !b.Find(russian).Held,"wrong seat, stale revision, wrong pick");
                var result=Send(s,guest,submitted);
                Check(result.Ok && b.Find(russian).Owner==team && b.Find(russian).End==expiry &&
                    c.People84().Single(x=>x.Id==russian)==player && Contract(player)==terms &&
                    b.Picks.Single(x=>x.Number==number).PlayerId==russian,"rights without movement: "+result.Text);
                Console.WriteLine("PASS UI, permissions and queue. {0}. Pick {1}: {2}, club {3}, signed {4}, rights through 01.06.{5}.",
                    c.LotterySummary84(2027),number,player.Name,Hockey.Clubs[player.Team],player.Signed,expiry);
            }
            using(var s=Session.Load(path))
            {
                var c=s.Model;
                var guest=s.Enter(1,people[1].Pin);
                var b=c.Draft84;
                var v=CoopChecks.See(s,guest);
                Check(Send(s,guest,submitted).Repeat && v.Draft84.CanPick && v.Draft84.Number>number &&
                    b.Find(russian).End==expiry && Contract(c.People84().Single(p=>p.Id==russian))==terms &&
                    !v.Draft84.Pool.Any(x=>x.Id==russian) && !Send(s,guest,Command(v,"elc84",russian,1)).Ok &&
                    !Send(s,guest,Command(v,"pick84",russian,v.Draft84.Number)).Ok,"resume without double choice");
                rookie=v.Draft84.Pool.First(x=>x.Id.StartsWith("rook84-")).Id;
                var second=Send(s,guest,Command(v,"pick84",rookie,v.Draft84.Number));
                Check(second.Ok && b.Find(rookie).Owner==team && b.Unsigned.Any(p=>p.Id==rookie),"pick rookie: "+second.Text);
                var auto=Send(s,guest,Command(CoopChecks.See(s,guest),"auto84",null,1));
                Check(auto.Ok && b.Turn==null && b.Picks.All(x=>x.PlayerId!=null) &&
                    b.Picks.Select(x=>x.PlayerId).Distinct().Count()==224 && b.Picks.All(x=>b.Find(x.PlayerId).Owner==x.Owner),
                    "complete delegated draft: "+auto.Text);
                c.Day=(new DateTime(2027,6,30)-Fixture.Start).Days;
                c.Advance();
                v=CoopChecks.See(s,guest);
                Check(c.Date==new DateTime(2027,7,1) && c.NhlPayroll82.All(x=>x.Year==2027) &&
                    v.Draft84.Rights.Any(x=>x.Id==rookie && x.CanSign),"contract-year rollover");
                var row=b.Unsigned.Single(p=>p.Id==rookie);
                var wait=Send(s,guest,Command(v,"elc84",rookie,0));
                Check(wait.Ok && b.Find(rookie).Owner==team && b.Find(rookie).Held &&
                    !row.Signed && row.Team<0,"decline preserves rights and location");
                var signed=Send(s,guest,Command(CoopChecks.See(s,guest),"elc84",rookie,1));
                Check(signed.Ok && row.Team==team && row.Signed && row.TwoWay && row.TermsG41?.Currency=="USD" &&
                    row.ContractStartSeason==2027 && row.ContractEnd41>2027 && c.Reserve82.Contains(row) &&
                    !b.Unsigned.Contains(row) && c.People84().Single(p=>p.Id==rookie)==row &&
                    !Send(s,guest,Command(CoopChecks.See(s,guest),"elc84",rookie,1)).Ok,"entry contract: "+signed.Text);
                var rate=c.CapView82(team).Rows.Single(x=>x.Id==rookie);
                Check(rate.Reserve && !rate.Active && rate.Charge==0 && rate.Aav==1000000 &&
                    rate.Cash==87500 && !b.Find(rookie).Held,"ELC cash, cap and reserve");
                Console.WriteLine("PASS resume, 224 unique picks. {0}: {1} USD, {2} years, reserve {3} USD, zero cap charge.",
                    row.Name,rate.Aav,row.Years,rate.Cash);
                c.Day=Career.August(2027)-1;c.Advance();
                Saves.Write(c,path);
            }
            using(var s=Session.Load(path))
            {
                var c=s.Model;
                var b=c.Draft84;
                Check(c.SeasonYear==2027 && c.NhlSchedule82(2027).Length==1344 && b.Year==2028 &&
                    b.Picks.Count(x=>x.Year==2027)==224 && c.LotteryResults84.Count(x=>x.Year==2027)==1 &&
                    b.Find(russian).Owner==team && b.Find(russian).End==expiry && !b.Pool.Contains(russian) &&
                    !b.Pool.Contains(rookie) && b.Pool.Count>=224 && b.Pool.All(id=>b.Find(id).Eligible(2028)) &&
                    c.Reserve82.Any(p=>p.Id==rookie && p.Team==team && p.Signed) &&
                    c.People84().GroupBy(p=>p.Id).All(g=>g.Count()==1),"August save, eligibility, contracts and unique people");
                Console.WriteLine("PASS 01.08.2027 reload. Draft {0}, {1} candidates. 1344 games scheduled.",b.Year,b.Pool.Count);
            }
        }

        static void Preview(string root,string screenshot)
        {
            var c=DraftDemo84.Prepare();
            using(var f=DraftDemo84.Window(c))
            {
                f.ShowInTaskbar=false;f.Opacity=0;f.Show();Application.DoEvents();
                if(!string.IsNullOrEmpty(screenshot))
                using(var bitmap=new System.Drawing.Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,f.Width,f.Height));
                    bitmap.Save(screenshot,System.Drawing.Imaging.ImageFormat.Png);
                }
                f.Close();
            }
            var b=c.Draft84;
            var id=b.Pool.First(x=>x.StartsWith("rook84-"));
            var choice=Order.Local(c,"pick84",id).With(b.Turn.Number);
            choice.Years=b.Year;
            Check(DraftDemo84.Submit(c,choice).Ok,"demo selection");
            var auto=Order.Local(c,"auto84").With(1);
            auto.Years=b.Year;
            Check(DraftDemo84.Submit(c,auto).Ok && b.Turn==null && c.Date.Month==7,"demo delegate");
            var sign=Order.Local(c,"elc84",id).With(1);
            sign.Years=b.Year;
            Check(DraftDemo84.Submit(c,sign).Ok && c.Reserve82.Any(x=>x.Id==id),"demo first contract");
            Console.WriteLine("PASS demo. Generated picks {0}/224. Live Russian leagues {1}/224. Entry {2}.",
                b.Picks.Count(x=>x.PlayerId.StartsWith("rook84-")),b.Picks.Count(x=>c.Everyone31().Any(p=>p.Id==x.PlayerId && p.Team>=0&&!Nhl82.Is(p.Team))),b.Find(id).Entry);
        }

        static void Migrate(string root,string old)
        {
            var path=Path.Combine(root,"legacy.xml");
            File.Copy(old,path);
            var c=Saves.Read(path);
            Check(File.ReadAllBytes(path+".pre-g85-"+Career.CurrentFormat84+".bak").SequenceEqual(File.ReadAllBytes(old)),"backup before conversion");
            Check(c.HasNhl82==(c.Draft84!=null),"no retroactive introduction");
            Saves.Write(c,path);
            var test=Saves.Read(path);
            Check(test.HasNhl82==c.HasNhl82 && test.Day==c.Day && test.Players.Count==c.Players.Count,"legacy save roundtrip");
            Console.WriteLine("PASS migrated copy, NHL="+c.HasNhl82+", "+c.Day+" days");
        }

        [STAThread] static int Main(string[] args)
        {
            string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ho84-"+Guid.NewGuid().ToString("N"))).FullName;
            string path=Path.Combine(root,"draft.hcoop");
            try
            {
                Console.OutputEncoding=Encoding.UTF8;
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if(args.Contains("demo")){Preview(root,args.Length>=2?args[1]:null);return 0;}
                if(args.Contains("legacy")){Migrate(root,args[1]);return 0;}
                int team=NhlRules82.Team("WSH");
                if(!args.Contains("mixed"))Local(team);
                if(!args.Contains("local"))Mixed(path,team);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
            finally
            {
                File.Delete(path);File.Delete(path+".bak");
                foreach(var f in Directory.EnumerateFiles(root,"legacy.xml*"))File.Delete(f);
                if(!Directory.EnumerateFileSystemEntries(root).Any())Directory.Delete(root);
            }
        }
    }
}
