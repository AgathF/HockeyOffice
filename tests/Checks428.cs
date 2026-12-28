using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HockeyOffice
{
    internal static class Checks428
    {
        static void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidDataException(label);
            Console.WriteLine("PASS "+label);
        }
        internal static Order Search(Career c,Criteria428 q,string source="manual")
        {
            var order=Order.Local(c,"search428",source).With(arg:q.Code);
            order.Ref23=c.SearchesPage428().Plan(q)?.Stamp;
            return order;
        }
        static void SearchAndSave(string dir,string old)
        {
            string path=Path.Combine(dir,"copy.xml");
            File.Copy(old,path);
            var c=Saves.Read(path);
            Check(c.Storage21<4 && c.OldSlot428==path && c.Trends428.Count>0,"0.42.7 migrates in memory · storage "+c.Storage21);
            var q=new Criteria428{Pos=2,League=2,Must=33};
            var p=c.SearchesPage428();
            Check(p.Slots.Length>0,"starter scout");
            var before=c.Money(0);
            var a=Search(c,q);
            var b=Search(c,q);
            Check(before==c.Money(0) && c.Searches428.Count==0,"preview has no financial effect");
            var result=Decision231.Local(c,a);
            Check(result.Ok,"manual search · "+result.Text);
            var first=c.Searches428.Single();
            Check(Decision231.Local(c,a).Repeat && !Decision231.Local(c,b).Ok && !Decision231.Local(c,Search(c,q)).Ok &&
                c.Searches428.Count==1 && c.Money(0)==before-first.Cost,"one debit for stale, renewed and repeated confirmation");
            var s=ScoutProfile.Market[first.Scout];
            Check(c.FireIssue36(s)!=null && c.PlanV2(c.Players.First(x=>x.Team==1),s,false).StartDay>=first.Due,
                "individual assignment, firing and search share availability");
            var wrong=Search(c,new Criteria428());wrong.Ref23="0";
            Check(!Decision231.Local(c,wrong).Ok && !Decision231.Local(c,Order.Local(c,"search428","manual").With(arg:"x")).Ok,
                "forged price and malformed criteria rejected");
            var impossible=new Criteria428{Pos=3,League=3,From=48,To=55,Must=49};
            Check(Decision231.Local(c,Search(c,impossible)).Ok && c.Searches428[1].Start>=first.Due,"second search queues");
            c.Advance();
            Check(c.Searches428[0].Progress(c.Day).Contains("%") && c.Searches428[1].Progress(c.Day).Contains("очереди"),
                "progress on a real office day");
            long paid=c.Money(0);
            Saves.Write(c,path);
            Check(File.ReadAllBytes(path+".pre-0428.bak").SequenceEqual(File.ReadAllBytes(old)),"0.42.7 rollback copy identical");
            c=Saves.Read(path);
            Check(c.Storage21==4 && c.Searches428.Count==2 && c.Searches428.First().Code==q.Code &&
                c.Searches428.First().Due==first.Due && c.Money(0)==paid,"resume with paid queue");
            for(int i=0;i<19 && c.Searches428.Any(j=>!j.Done);i++)c.Advance();
            first=c.Searches428.First();
            Check(first.Done && first.Hits.Count>0 && first.Hits.All(x=>x.Club.Contains("ВХЛ") && x.Details.Contains("Оклад") &&
                x.Details.Contains("Проверить") && c.ScoutTarget36(x.Id).Position=="Защитник"),"required filters and detailed ranked report");
            var empty=c.Searches428.Last();
            Check(empty.Done && empty.Hits.Count==0 && empty.Result.Contains("48–55") && empty.Code==impossible.Code,
                "empty report explains rejection without relaxing the request");
            var msg=c.Inbox.Single(m=>m.Subject==first.Title);
            Check(c.Linked428(msg)==first && msg.Body.Contains(first.Hits.First().Name),"inbox links to persisted report");
            int count=c.Inbox.Count;c.FinishSearches428();
            Check(count==c.Inbox.Count && c.Trends428.All(x=>x.Team==0),"no duplicate delivery or AI timelines");
            var candidate=c.ScoutTarget36(first.Hits.First().Id);
            var watch=Order.Local(c,"scout",candidate.Id).With(first.Scout);
            var assigned=Decision231.Local(c,watch);
            Check(assigned.Ok && c.PendingV2(candidate)!=null,"follow-up through ordinary scout command · "+assigned.Text);
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            Check(Directory.GetFiles(dir,"*.pre-0428.bak*").Length==1 &&
                copy.Searches428[0].Hits.Select(h=>h.Id).SequenceEqual(first.Hits.Select(h=>h.Id)) && copy.Searches428.All(x=>x.Done) &&
                copy.PendingV2(copy.ScoutTarget36(candidate.Id))!=null,"reload preserves order, results and follow-up");
            Console.WriteLine("REPORT bytes="+new FileInfo(path).Length+" day="+c.Day);
        }
        internal static ClubMessage Coach(Career c)
        {
            CoachFixture64.Prepare(c,"pk");
            c.CoachMail62();
            return c.Inbox.First(x=>x.Staff64?.Key=="kill");
        }
        static void CoachSearch()
        {
            var c=Career.NewOffice31(0,4206,true);
            var m=Coach(c);
            var request=c.SearchesPage428().Requests.Single(x=>x.Id==c.Source428(m));
            var q=Criteria428.Parse(request.Code);
            Check(q.Pos==5 && Criteria428.Roles[q.Role-1].Key=="PK" && Criteria428.Skills[q.One-1].Key=="faceoff","coach presets centre, PK and draws");
            q.To=32; q.Must|=16;
            var reverse=Criteria428.Parse(q.Code);
            reverse.One=q.Two;reverse.MinOne=q.MinTwo;reverse.Two=q.One;reverse.MinTwo=q.MinOne;
            Check(reverse.Identity(0)==q.Identity(0),"same request with reordered skills is a duplicate");
            int offers=c.AgentOffers.Count;
            var result=Decision231.Local(c,Search(c,q,request.Id));
            Check(result.Ok && c.Linked428(m)?.Code==q.Code && !c.SearchesPage428().Requests.Any(x=>x.Id==request.Id),
                "edited criteria linked to the active coach request · "+result.Text);
            c.Day=c.Linked428(m).Due;c.FinishSearches428();
            var job=c.Linked428(m);
            Check(job.Hits.Count>0 && c.Linked428(c.Inbox.Last())==job && c.AgentOffers.Count==offers &&
                string.IsNullOrEmpty(m.Resolution),"coach → job → report without negotiation or reply");
            var names=job.Hits.Select(x=>x.Id+x.Fit+x.Rating).ToArray();
            foreach(var x in job.Hits)
            {
                var other=c.ScoutTarget36(x.Id);
                other.Overall=1;
                for(int i=0;i<other.Profile31.Points.Length;i++)other.Profile31.Points[i]=1;
            }
            job.Result=null;c.FinishSearches428();
            Check(names.SequenceEqual(job.Hits.Select(x=>x.Id+x.Fit+x.Rating)),"hidden skill and overall changes cannot alter ranking");
            c.Resolve(m,"Закрыто");
            Check(!Decision231.Local(c,Search(c,q,request.Id)).Ok,"stale request rejected");
        }
        static void Development(string dir)
        {
            var c=Career.NewOffice31(0,42191,true);
            var p=c.Players.First(x=>x.Team==0 && !x.Relief && x.Position=="Нападающий");
            var keeper=c.Players.First(x=>x.Team==0 && x.Position=="Вратарь");
            var other=c.Players.First(x=>x.Team==1 && x.Position=="Защитник");
            var a=c.TrendView428(p).Seasons.First().Points.Single();
            Check(a.Low[0]==p.Overall && a.Price==c.Progress(p).Fee && a.Low.Skip(7).SequenceEqual(p.Profile31.Points),
                "opening values and exact skills use team data");
            c.Day=14;
            var steady=c.TrendView428(keeper);
            Check(steady.Keeper && steady.Seasons[0].Points.All(x=>x.Low.Length==Skills31.Goalies.Length+7 &&
                x.Low.Skip(7).SequenceEqual(keeper.Profile31.Points)),"unchanged goaltender skill set");
            c.LearnClub9(0,other,1);
            c.Day=31;c.LearnClub9(0,other,3);c.TrendsDay428();
            var samples=c.TrendView428(other).Seasons.First().Points;
            Check(samples.Count==2 && samples.First().Day==14 && samples.All(x=>x.Low[0]<x.High[0] &&
                x.Low.Skip(7).Select((v,i)=>v<x.High[i+7]).All(good=>good)),"midseason start and only ranges for other club");
            var path=Path.Combine(dir,"trend.xml");
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            Check(copy.TrendView428(copy.ScoutTarget36(other.Id)).Seasons.First().Points.Select(x=>x.Day).SequenceEqual(new[]{14,31}) &&
                copy.TrendView428(copy.ScoutTarget36(p.Id)).Seasons[0].Points.First().Low.SequenceEqual(a.Low),
                "observations and dates reload");
            c.Day++;
            p.Overall+=2;p.Attributes[1]++;p.Profile31.Points[0]++;p.Profile31.Points[1]--;
            var row=c.Progress(p);
            var b=c.TrendView428(p).Seasons.First().Points.Last();
            Check(row.RatingDelta==2 && row.Change(1)==1 && b.Low[7]-a.Low[7]==1 && b.Low[8]-a.Low[8]==-1 &&
                row.First428.Value==a.Value && row.Last428.Value==b.Value,"growth, decline and team values agree");
            Check(Point428.PriceChange(new Point428{Unit=1,Price=40},new Point428{Day=1,Price=50,Unit=1}).Contains("+25%") &&
                !Point428.PriceChange(a,new Point428{Unit=2,Price=50,Day=1}).Contains("%"),"percentage only for comparable prices");
            c.Trends428.RemoveAll(x=>x.Id==p.Id);
            var old=c.TrendView428(p).Seasons[0].Points.First();
            Check(old.Low[0]>0 && old.Low.Skip(7).All(x=>x==0),"no invented detailed skills on a legacy baseline");
            p.Opening=null;
            Check(c.TrendView428(p).Seasons[0].Points.Count==1,"missing baseline remains missing");
            var id=other.Id;c.MovePlayer(other,0);other.ClubEntryDay=c.Day;
            c.TrendsDay428(closing:true);c.Day++;
            var moved=c.TrendView428(other).Seasons[0];
            Check(moved.Points.First().Day==32 && !moved.Estimate && moved.Points.All(x=>x.High==null) &&
                c.Progress(other).First428.Day==32,"new club comparison starts at arrival");
            c.MovePlayer(other,1);
            Check(c.TrendView428(other).Seasons.All(x=>x.Estimate && x.Points.All(v=>v.High!=null)) &&
                c.ScoutTarget36(id)==other,"transfer retains ID and excludes private values from other clubs");
            var archive=copy.ScoutTarget36(other.Id);
            var view=copy.IntelSlice9(0,archive);
            copy.Reports.Add(new Report{PlayerId=archive.Id,ReadyDay=copy.Day,Scan31=view});
            copy.Trends428.RemoveAll(s=>s.Id==archive.Id);
            copy.SeasonYear++;
            copy.Day=Career.August(copy.SeasonYear)+3;
            var oldSeason=copy.TrendView428(archive).Seasons;
            Check(oldSeason.Length==2 && oldSeason.First().Year==copy.SeasonYear && oldSeason.Last().Points.Single().Day==31 &&
                oldSeason.Last().Points.Single().Low.Skip(7).SequenceEqual(view.Min) && oldSeason.Last().Points.Single().Unit==0 &&
                copy.TrendView428(copy.ScoutTarget36(keeper.Id)).Seasons.Last().Points.Count==2,
                "previous season and actual archived report bands, no invented price");
            view.Migrated=true;
            Check(copy.TrendView428(archive).Seasons.Length==1 && copy.Trends428.All(s=>s.Id!=archive.Id),
                "skip reconstructed reports, calendar view does not write history");
            var nhl=Career.NewOffice31(NhlRules82.Team("COL"),42191,true);
            var north=nhl.Players.First(x=>x.Team==nhl.Club && !x.Relief);
            var profile=nhl.TrendView428(north);
            Check(profile.Seasons[0].Points.First().Unit==2 && profile.Terms.Contains("USD") &&
                nhl.Progress(north).Last428.Value==profile.Seasons[0].Points.Last().Value,"NHL trade points and USD salary");
        }
        static void LocalRoom(string dir)
        {
            var people=new[]{0,1}.Select(t=>new Registration{Club=t,Name="GM"+t,Pin="TEST"+t}).ToArray();
            string path=Path.Combine(dir,"office.hcoop");
            using(var s=Session.Create(path,2,false,people,42191))
            {
                var home=s.Enter(0,people[0].Pin);var second=s.Enter(1,people[1].Pin);
                var view=s.Handle(home,new Query{Kind="sync"}).View;
                var c=s.Model;
                var criteria=new Criteria428{Pos=1,League=3,Must=33};
                var plan=view.Sport.Department9.Search.Plan(criteria);
                var order=Order.Make(view,"search428","manual").With(arg:criteria.Code);
                order.Ref23=plan.Stamp;
                var request=DeskCommands231.Request(order);
                Check(!s.Handle(second,request).Result.Ok && c.Searches428.Count==0,"a different local seat cannot pay or submit");
                long before=c.Money(0);
                Answer a=null,b=null;
                Parallel.Invoke(()=>a=s.Handle(home,request).Result,()=>b=s.Handle(home,request).Result);
                Check(a.Ok && b.Ok && a.Repeat!=b.Repeat && c.Searches428.Count==1 && c.Money(0)==before-plan.Cost,
                    "simultaneous local confirmations are idempotent");
                var other=s.Handle(second,new Query{Kind="sync"}).View;
                Check(other.Sport.Department9.Search.Jobs.Length==0,"private queue for each seat");
                var p=c.Youth41.First(x=>x.Team==0 && !x.Relief);
                var id=new Query{Kind="card",Target=p.Id};
                var own=s.Handle(home,id).Card.Trend;
                var foreign=s.Handle(second,id).Card.Trend;
                Check(!own.Estimate && foreign.Estimate && foreign.Seasons.SelectMany(x=>x.Points).All(x=>x.High!=null),
                    "local MHL role-based card projection");
                c.Day=c.Searches428.Single().Due;c.FinishSearches428();
                Check(s.Handle(home,new Query{Kind="sync"}).View.Mail.Any(x=>x.Subject==c.Searches428[0].Title) &&
                    !s.Handle(second,new Query{Kind="sync"}).View.Mail.Any(x=>x.Subject==c.Searches428[0].Title),"private inbox report");
            }
            using(var s=Session.Load(path))Check(s.Model.Searches428.Count==1,"persisted shared command");
        }
        static void FractionalSave(string dir,string source,int version)
        {
            string path=Path.Combine(dir,"storage-"+version+".xml");
            File.Copy(source,path);
            bool Accurate(Career c)=>version==2?c.AgentOffers.Any(o=>o.Rub29==12700000):
                c.StaffDeals.Any(d=>d.Club==0 && d.Role==5 && d.Salary==12.7m);
            var prior=Saves.Read(path);
            Check(prior.Storage21==version && prior.OldSlot428==path && Accurate(prior),"read HM46 v"+version+" fractional amount");
            long cash=prior.Money(0);
            Saves.Write(prior,path);
            var upgraded=Saves.Read(path);
            Check(upgraded.Storage21==4 && Accurate(upgraded) && upgraded.Money(0)==cash &&
                File.ReadAllBytes(path+".pre-0428.bak").SequenceEqual(File.ReadAllBytes(source)),
                "storage "+version+" → 4, original retained and exact amount preserved");
            Saves.Write(upgraded,path);
            Check(Accurate(Saves.Read(path)) && Directory.GetFiles(dir,Path.GetFileName(path)+".pre-0428.bak*").Length==1,
                "storage "+version+" → 4, repeated save and reload");
        }
        [STAThread] static int Main(string[] args)
        {
            try
            {
                var dir=Directory.CreateDirectory("artifacts/qa428/"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
                if(args.Length==3 && args[0]=="legacy")
                {
                    FractionalSave(dir,args[1],2);
                    FractionalSave(dir,args[2],3);
                    return 0;
                }
                if(args.Length>0)SearchAndSave(dir,args[0]);
                CoachSearch();Development(dir);LocalRoom(dir);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
