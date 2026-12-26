using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class ReviewRc4
    {
        static void Position()
        {
            var c=Start();
            var p=c.FindPro(Target);
            var team=p.Team;
            var a=c.View31(p);
            Require(p.Position=="Нападающий" && !p.Profile31.Goalie && a.Skills.Count==Skills31.For(false).Length && !c.IsForeign(p),
                $"{p.Id} {p.Name}, forward, 28, domestic quota exempt");
            var scout=ScoutProfile.Market.First(s=>c.EmployedThrough(s)>c.Day);
            Console.WriteLine($"public {c.Rating36(p)} fit {c.VisibleFit(p)} "+SkillGuideV2.Leaders(a,false));
            c.Assign(p,scout,false);
            c.Day=c.PendingV2(p).ReadyDay;
            c.ScoutMorning36();
            var b=c.View31(p);
            Require(b.Skills.Count==Skills31.For(false).Length && Scouting36Checks.Spread(b)<Scouting36Checks.Spread(a) && c.CoachOpinion(p).Contains(c.VisibleFit(p)),
                $"{c.Date:yyyy-MM-dd} report {c.Rating36(p)} fit {c.VisibleFit(p)} "+SkillGuideV2.Leaders(b,false));
            Console.WriteLine($"faceoff {a.Skills["faceoff"]} -> {b.Skills["faceoff"]} / "+c.CoachOpinion(p));
            var away=NhlRules82.Team("CHI");
            var fixture=c.CreateMatch(team,away,new[]{c.SystemFor(team),c.SystemFor(away)},new Player[2],true,4204);
            var onIce=fixture.Squad.Single(x=>x.Id==Target);
            Require(!onIce.Goalie && !onIce.Defender && onIce.FaceoffRating==p.Profile31.Mark("faceoff"),
                "engine squad forward, faceoff from v5.1, no game simulated");
        }

        static void Limits()
        {
            var c=Start(4);
            var p=c.FindPro("nhl:8484255");
            var t=c.Club;
            var row=c.InternationalRow85(p,t);
            var issue=c.CanClose85(p,t,row.Fee,row.Wage,row.Years,row.Role,false,c.Date.AddDays(2));
            Console.WriteLine($"{Hockey.Clubs[t]} {p.Name} {p.Id} {row.Detail} / {issue} / {c.CoachOpinion(p)}");
            Require(c.Players.Count(x=>x.Team==t && c.IsForeign(x))==5 && row.CanOffer && issue.Contains("легионер"),"sixth skater rejected at close");
            long cash=c.Money(t);
            Require(!Decision231.Local(c,Terms(c,row)).Ok && c.Money(t)==cash && !c.InternationalBids85.Any(),"no invalid bid");
            int v=Registry7.Slot(105);
            var guard=c.InternationalRow85(c.Reserve82.Concat(c.Players).First(x=>Nhl82.Is(x.Team) && x.Position=="Вратарь" &&
                c.IsForeign(x) && c.InternationalRow85(x,v).Detail.Contains("легионер")),v);
            Require(!guard.CanOffer && guard.Wage==0 && guard.Fee==0,Hockey.Clubs[v]+" "+guard.Id+" "+guard.Detail);
            c.Day=(new DateTime(2027,1,23)-Fixture.Start).Days;
            var q=c.FindPro(Reserve);
            var a=c.InternationalRow85(q,t);
            string At(int d)=>c.CanClose85(q,t,a.Fee,a.Wage,a.Years,a.Role,false,new DateTime(2027,1,d));
            Console.WriteLine("25 Jan "+At(25)+" / 26 Jan "+At(26));
            Require(At(25)==null && At(26).Contains("окно"),"registration date controls the deadline");
            c.Day++;
            var closed=c.InternationalRow85(q,t);
            Require(!closed.CanOffer && closed.Fee==0 && closed.Wage==0,"24 Jan quote locked for 26 Jan");
        }

        static void Rights()
        {
            var t=NhlRules82.Team("CHI");
            var c=Start(t);
            var desk=c.InternationalDesk85().Players;
            var blocked=desk.First(r=>r.Block36!=null && r.Block36.Contains("23 игрока") && c.Players.Contains(c.FindPro(r.Id)));
            var target=c.FindPro(blocked.Id);
            Require(c.Players.Count(x=>x.Team==t)==23 && !blocked.CanOffer && blocked.Fee==0 && blocked.Wage==0 && c.CoachOpinion(target)==blocked.Block36,
                Hockey.Clubs[t]+" "+target.Name+" "+target.Id+" "+blocked.Block36+" / "+c.CoachOpinion(target));
            var rights=desk.Where(r=>r.CanRights && !r.CanOffer && c.Players.Contains(c.FindPro(r.Id)))
                .Where(r=>c.FindPro(r.Id).AgeIn(2026)>=18 && c.FindPro(r.Id).AgeIn(2026)<=24 &&
                    c.CanNegotiate85(c.FindPro(r.Id),t).StartsWith("Права НХЛ"))
                .OrderBy(x=>x.Fee).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            // Use an existing estimated claim in the opening data, not a fictional holder.
            var r0=rights.Single(r=>r.Id=="vhl37799");
            Require(c.Draft84.Find(r0.Id).Review && r0.Rights.Contains("≈") && c.CoachOpinion(c.FindPro(r0.Id)).Contains(r0.Rights),"estimated rights labelled");
            var p=c.FindPro(r0.Id);
            int seller=c.Draft84.Find(p.Id).Owner,employer=p.Team;
            long cash=c.Money(t),other=c.Money(seller);
            Console.WriteLine(p.Name+" "+p.Id+" "+r0.Detail+" / "+c.CoachOpinion(p));
            var bad=Order.Local(c,"intl85",p.Id);
            bad.Amount=10;bad.Years=2;bad.Role=0;
            var no=Decision231.Local(c,bad);
            Require(!no.Ok && no.Text.Contains("Права") && c.Money(t)==cash && c.InternationalBids85.Count==0,no.Text);
            var buy=Order.Local(c,"rights85",p.Id);buy.Fee=r0.Fee;
            var status=Decision231.Local(c,buy);
            Require(status.Ok && Decision231.Local(c,buy).Repeat && c.Draft84.Find(p.Id).Owner==seller && c.Money(t)==cash,status.Text);
            c.Day+=2;c.ResolveInternational85();c.ResolveInternational85();
            Saves.Write(c,Slot("rights")); c=Saves.Read(Slot("rights")); p=c.FindPro(r0.Id);
            Require(c.Draft84.Find(p.Id).Owner==t && p.Team==employer && c.Money(t)==cash-Career.Cost85(t,r0.Fee) &&
                c.Money(seller)==other+Career.Cost85(seller,r0.Fee) && c.Transactions41.Count(d=>d.Player==p.Id)==1 &&
                c.People84().Count(x=>x.Id==p.Id)==1 && !c.CapView82(t).Rows.Any(x=>x.Id==p.Id),
                $"rights only {Hockey.Clubs[seller]} -> CHI fee {r0.Fee}, still {Hockey.Clubs[employer]}");
            var row=c.InternationalRow85(p,t);
            Console.WriteLine(row.Detail);
            Require(row.CanOffer && row.Entry && row.Wage==10 && row.Role==0,"entry offer separate, role 0 reserve");
            var proposal=Terms(c,row);
            proposal.Role=1;
            var active=Decision231.Local(c,proposal);
            Require(!active.Ok && active.Text.Contains("23") && c.Draft84.Find(p.Id).Owner==t && !c.InternationalBids85.Any(),"no active slot "+active.Text);
            var entry=Decision231.Local(c,Terms(c,row));
            Require(entry.Ok,"reserve: "+entry.Text);
            long before=c.Money(t);
            c.Day+=2;c.ResolveInternational85();c.ResolveInternational85();
            Saves.Write(c,Slot("entry"));c=Saves.Read(Slot("entry"));p=c.FindPro(r0.Id);
            var line=c.CapView82(t).Rows.Single(x=>x.Id==p.Id);
            Require(c.People84().Count(x=>x.Id==p.Id)==1 && c.Reserve82.Contains(p) && !c.Players.Contains(p) &&
                line.Reserve && !line.Active && line.Aav==1000000 && line.Charge==0 && line.Cash==85000 &&
                c.Money(t)==before-Career.Cost85(t,row.Fee) && c.Transactions41.Count(d=>d.Player==p.Id)==2,
                $"one reserve registration, AAV {line.Aav} charge {line.Charge} salary {line.Cash} separate fee {row.Fee}");
        }

        static void Move()
        {
            var people=CoopChecks.People(3);
            people[0].Club=0;people[1].Club=2;people[2].Club=1;
            string file=Path.Combine(Home,"competition.hcoop");
            int ready,from;
            long cash,first,second,original;
            using(var s=Session.Create(file,3,false,people,4204))
            {
                var c=s.Model;
                var observer=s.Enter(2,people[2].Pin);
                var p=c.FindPro(Reserve);from=p.Team;
                var initial=s.Handle(observer,new Query{Kind="card",Target=p.Id}).Card;
                var plan=initial.Options36.First(x=>x.Deep && x.Issue==null);
                ready=plan.Due;
                Require(!s.Lan && ready>2 && c.Reserve82.Contains(p),"scout before move, due day "+ready);
                var scout=Order.Make(CoopChecks.See(s,observer),"scoutDeep",p.Id).With(plan.Index);
                cash=c.Money(1); first=c.Money(0); second=c.Money(2); original=c.Money(from);
                CoopChecks.Send(s,observer,scout);
                Require(CoopChecks.Send(s,observer,scout).Repeat && c.Money(1)==cash-1000000L,"one assignment charge");
                for(int i=0;i<2;i++)
                {
                    var auth=s.Enter(i,people[i].Pin);
                    var view=CoopChecks.See(s,auth);
                    var row=view.International85.Players.Single(x=>x.Id==p.Id);
                    var o=Order.Make(view,"intl85",p.Id);
                    o.Fee=row.Fee;o.Years=row.Years;o.Role=row.Role;o.Amount=row.Wage+5*i;
                    CoopChecks.Send(s,auth,o);
                    Console.WriteLine($"{view.Club} {p.Id} wage {o.Amount} fee {o.Fee}");
                }
                Require(c.InternationalBids85.Count==2 && c.InternationalBids85.All(x=>x.Approved && x.Due==2) &&
                    c.Money(0)==first && c.Money(2)==second && !CoopChecks.See(s,observer).International85.Inbox.Any(),"two approved bids kept private");
            }
            using(var s=Session.Load(file))
            {
                var c=s.Model;
                var p=c.FindPro(Reserve);
                Require(c.InternationalBids85.Count==2 && p.Team==from,"pending bids survive reload");
                c.Day=2;c.ResolveInternational85();c.ResolveInternational85();
                int winner=p.Team,loser=winner==0?2:0;
                long winning=winner==0?first:second,losing=winner==0?second:first;
                var tx=c.Transactions41.Single(x=>x.Player==p.Id);
                Require((winner==0 || winner==2) && c.Money(winner)==winning-Career.Cost85(winner,tx.Fee) &&
                    c.Money(loser)==losing && c.Money(from)==original+Career.Cost85(from,tx.Fee) && !c.InternationalBids85.Any() &&
                    c.People84().Single(x=>x.Id==p.Id)==p && c.Players.Contains(p) && !c.Reserve82.Contains(p),
                    $"{Hockey.Clubs[from]} -> {Hockey.Clubs[winner]} one fee {tx.Fee}, loser unchanged");
                c.Day=ready;
                c.AsManager(1,()=>{c.ScoutMorning36();c.ScoutMorning36();});
                var observer=s.Enter(2,people[2].Pin);
                var card=s.Handle(observer,new Query{Kind="card",Target=p.Id}).Card;
                var own=s.Handle(s.Enter(winner==0?0:1,people[winner==0?0:1].Pin),new Query{Kind="card",Target=p.Id}).Card;
                var other=s.Handle(s.Enter(loser==0?0:1,people[loser==0?0:1].Pin),new Query{Kind="card",Target=p.Id}).Card;
                Require(card.Reports23!=null && card.Reports23.Any(x=>x.Contains(Hockey.Clubs[winner])) &&
                    Scouting36Checks.Spread(card)>0 && PrivacyDesk9Test.Intervals(own) &&
                    own.Reports23==null && other.Reports23==null && Scouting36Checks.Spread(other)>0,"current club in report, one owner, private scan");
                c.AsManager(1,()=>{
                    var scan=c.LeadingV2(p,true);
                    Console.WriteLine($"{c.Date:yyyy-MM-dd} {c.ClubNameV2(p)} {c.Rating36(p)} {scan.Scan31.League} {scan.FinalTerms}");
                    Require(c.Money(1)==cash-1000000L && c.Inbox.Count(x=>x.PlayerId==p.Id && x.Subject=="Отчёт готов")==1 &&
                        scan.Scan31.Club==1 && scan.Scan31.League=="КХЛ" && c.PendingV2(p)==null,"no duplicate report or payment");
                });
                Saves.Write(c,file);
            }
            var restored=Saves.Read(file);
            Require(restored.Players.Count(x=>x.Id==Reserve)==1 && restored.Transactions41.Count(x=>x.Player==Reserve)==1 &&
                restored.InternationalBids85.Count==0 && restored.Money(1)==cash-1000000L,"one transfer survives reload");
        }
    }
}
