using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Bench18
    {
        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            Rosters15.Root=Directory.CreateDirectory("artifacts/bench18-"+Guid.NewGuid().ToString("N")).FullName;
            Console.WriteLine(Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                if(args.Length==0){Career.CheckPool18();Career.CheckGuests18();}
                else Career.CheckAdvance18(args[0]);
                Console.WriteLine("PASS Bench18");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal static void CheckPool18()
        {
            var c=Fresh15(0);
            var active=new HashSet<string>(c.Everyone31().Concat(c.Reserve82).Where(p=>!p.Retired).Select(p=>PersonKey18(p.Name)));
            var added=c.PeopleMarket.Where(p=>StaffPool18.Rows.ContainsKey(p.Name)).ToArray();
            var idle=added.Where(p=>p.Origin==StaffPool18.Break).ToArray();
            var heads=c.PeopleMarket.Where(p=>p.Role==0 && Named18(p.Name)).ToArray();
            Check17(added.Length==226 && idle.Length==7 && heads.Length==132 &&
                added.Count(p=>p.Origin=="МХЛ")==29 && added.Count(p=>p.Role==3)==46 &&
                added.Count(p=>p.Role==1 || p.Role==2)==145 &&
                added.Count(p=>StaffCandidate.Pool.Contains(p))==1,"new opening pool");
            Check17(added.All(p=>!active.Contains(PersonKey18(p.Name))) &&
                StaffPool18.Rows.Values.All(r=>r.Length==9 && r[8].Split('|').All(s=>s.StartsWith("https://"))),"sources or player collision");
            Check17(added.All(p=>c.PeopleMarket.Count(q=>PersonKey18(q.Name)==PersonKey18(p.Name))==1 &&
                (p.Origin!=null?!c.StaffDeals.Any(d=>d.Name==p.Name):
                    c.StaffDeals.Count(d=>d.Name==p.Name && d.Role==p.Role && StaffPool18.OpeningJob(p,d.Club))==1)),
                "one person and correct opening employer");
            var occupied=c.StaffDeals.Where(d=>d.Role==0);
            Check17(occupied.Count()==84 && idle.All(p=>c.Fee23(p,null)==0) &&
                added.Where(p=>p.Origin=="МХЛ").All(p=>c.Fee23(p,null)>0 && !c.FreeForTrial18(p)),"employer and buyout");
            int contacts=0,declines=0;
            foreach(var league in c.Playing16.GroupBy(t=>League18(c,t)))
            {
                var deals=c.StaffDeals.Where(d=>league.Contains(d.Club) && Named18(d.Name));
                int named=deals.Where(d=>d.Role==1 || d.Role==2).Select(d=>d.Club).Distinct().Count();
                Check17(named==league.Count(),"all teams have a named assistant "+league.Key);
                int[] target=league.Key=="KHL"?new[]{22,42,19}:league.Key=="VHL"?new[]{30,54,28}:new[]{32,64,31};
                Check17(deals.Count(d=>d.Role==0)==target[0] &&
                    deals.Count(d=>d.Role==1 || d.Role==2)==target[1] && deals.Count(d=>d.Role==3)==target[2],
                    "coverage by job "+league.Key);
                Console.WriteLine($"{league.Key} teams with named assistants {named}/{league.Count()}, roles="+string.Join(",",Enumerable.Range(0,4).Select(role=>deals.Count(d=>d.Role==role))));
                foreach(int t in league)
                foreach(var p in idle)
                {
                    bool ok=c.CanApproach(p,t);
                    Check17(ok==(c.StaffAvailability232(t,p,null)==null),"agreement check");
                    if(ok)contacts++;else declines++;
                }
            }
            Check17(contacts>0 && declines>0,"not all former coaches accept");
            Console.WriteLine($"226 entries, heads {heads.Length}, break yes/no {contacts}/{declines}");
            var reload=Reload15(c,"added");
            Check17(reload.PeopleMarket.Count(x=>x.Role==0)==132 && idle.All(p=>c.CanApproach(p,0)==
                reload.CanApproach(reload.NamedStaff41(p.Name),0)),"saved market and agreements");
            var page=ClubBoard23.Read232(c.Local232(),"market",2026,"Пауза",0);
            Check17(page.Rows.Count==7 && page.Rows.Any(r=>r.Info.Contains("без выкупа")),"searchable market");
        }

        static void Period18(Career c,int t,int earned)
        {
            var b=c.Office62(t).Board17;
            c.Day=b.ReviewDue;c.Changed62(t);
            var state=c.SnapshotFor62(t);
            state.Games=b.DueGames;state.Points=b.WarningPoints+earned;
            c.HeadReview62(state,true);
        }

        internal static void CheckGuests18()
        {
            var c=Setup18(0,3500000000);
            var board=c.Office62(0).Board17;
            var manager=c.Local232();
            var shortlist=c.TrialList18(c.SnapshotFor62(0)).ToArray();
            var idle=shortlist.First(x=>x.Origin==StaffPool18.Break && x.Role==0);
            string key=idle.Name;
            long before=c.Money(0);
            var bill=c.Invite18(manager,idle,false);
            var page=ClubBoard23.Read232(manager,"staff",2026,key,0);
            var row=page.Rows.Single(x=>x.Key?.StartsWith("staff/invite-")==true);
            Check17(bill.Ok && c.Money(0)==before && board.Interim==null && bill.Cost==TrialCost18(idle.Price)*Million41 &&
                !c.Invite18(c.Computer232(0),idle,true).Applied,"preview and authority");
            Check17(!c.Invite18(manager,c.PeopleMarket.First(q=>q.Origin=="МХЛ"),true).Applied &&
                !c.Invite18(manager,c.NamedStaff41(c.Post23(2,1).Name),true).Applied,"no taking an employed coach");
            var order=Order.ClubLocal231(c,row.Key,new int[6]);
            Check17(Decision231.Local(c,order).Ok && Decision231.Local(c,order).Repeat && board.Interim.Invited &&
                c.Post23(0,0).Name==key && c.Money(0)==before-bill.Cost && c.StaffNeed18(0)==idle.Price-TrialCost18(idle.Price) &&
                c.Post23(0,0).Until==c.Day+45 && !c.Promote18(manager,c.SnapshotFor62(0),key,true).Applied &&
                !c.Contract232(manager,c.Post23(0,0),true,true).Applied,"one guarantee, no instant approval or renewal");
            int until=c.Day+365;
            var fail=Reload15(c,"guarantee");
            Check17(Fingerprint18(c)==Fingerprint18(fail),"guest reload");
            Period18(fail,0,0);
            Check17(fail.Post23(0,0)==null && fail.Office62(0).Board17.Interim==null &&
                fail.Money(0)==before-bill.Cost && fail.FreeForTrial18(fail.NamedStaff41(key)) &&
                !fail.Invite18(fail.Local232(),fail.NamedStaff41(key),true).Applied,"failed guest returns to market without refund or restart");
            Period18(c,0,10);
            Check17(board.Interim.Passed && board.DueGames==12,"qualified or continue");
            var passed=Reload15(c,"passed");
            Period18(passed,0,10);
            var decision=passed.Office62(0).Board17.Interim;
            Check17(decision.DecideBy>passed.Day && decision.DecideBy<=decision.Until,"manager has time to approve");
            var wait=Reload15(passed,"deadline");
            wait.Day=decision.DecideBy;
            wait.ReviewBench();
            Check17(wait.Post23(0,0)==null && wait.Office62(0).Board17.Interim==null && wait.Money(0)==before-bill.Cost,"option expired");
            var accept=ClubBoard23.Read232(passed.Local232(),"staff",2026,"",0).Rows.Single(x=>x.Key?.StartsWith("staff/promote-")==true);
            var command=Order.ClubLocal231(passed,accept.Key,new int[6]);
            Check17(Decision231.Local(passed,command).Ok && Decision231.Local(passed,command).Repeat &&
                passed.Post23(0,0).Until==until && passed.HeadName(0)==key && passed.Office62(0).Board17.Interim==null &&
                passed.Money(0)==before-idle.Price*Million41 && passed.StaffNeed18(0)==0 && passed.Protected17(0),
                "approval credits advance, no second year");
            Console.WriteLine($"guest {key}: advance {bill.Cost}, total {before-passed.Money(0)}, paid until {until}");
            var a=Setup18(4,3500000000);
            Vacate18(a,5);a.Adjust14(5,3500000000);a.Changed62(5);
            var helper=a.TrialList18(a.SnapshotFor62(4)).First(p=>p.Role==1 || p.Role==2);
            decimal rate=a.TrialRate18(helper);
            long seller=a.Money(5),buyer=a.Money(4);
            Check17(a.Invite18(a.Computer232(5),helper,false).Ok &&
                a.Invite18(a.Computer232(4),helper,true).Applied && !a.Invite18(a.Computer232(5),helper,true).Applied &&
                a.Money(5)==seller && a.Post23(4,helper.Role)!=null,"competing clubs and outside assistant");
            var copy=Reload15(a,"compete");
            foreach(var z in new[]{a,copy})
            {
                Period18(z,4,10);Period18(z,4,10);
                Check17(z.Post23(4,0).Name==helper.Name && z.NamedStaff41(helper.Name).Role==0 &&
                    z.Office62(4).Board17.Interim==null && buyer-z.Money(4)==rate*Million41 &&
                    z.StaffDeals.Count(d=>d.Name==helper.Name)==1,"outside assistant becomes head");
            }
            Check17(Fingerprint18(a)==Fingerprint18(copy),"guest payment continuity");
            Console.WriteLine($"outside assistant {helper.Name}: rate {rate} total {buyer-a.Money(4)}");
            var poor=Setup18(0,0);
            Check17(!poor.Invite18(poor.Local232(),poor.NamedStaff41(key),true).Applied && poor.Money(0)==0,"cash blocked");
            var ai=Setup18(4,3500000000);
            foreach(var d in ai.StaffDeals.Where(d=>d.Club==4 && d.Role>0))d.Until=ai.Day+40;
            var quote=ai.SnapshotFor62(4);
            quote.Low=4;
            Check17(ai.SearchCoach18(quote,null,0,false).Affordable==0 && ai.HeadReview62(quote,true) &&
                ai.Office62(4).Board17.Interim?.Invited==true && ai.Money(4)>=3496000000,
                "limited forecast covers trial only");
            var without=Reload15(ai,"limited");
            Period18(without,4,10);
            without.Adjust14(4,0);without.Changed62(4);
            Period18(without,4,10);
            Check17(without.Post23(4,0)==null && without.Money(4)==0 && without.Office62(4).Board17.Vacancy18.Need>0,
                "success cannot bypass payroll");
        }

        internal static void CheckAdvance18(string file)
        {
            var actual=Saves.Read(Path.Combine(Path.GetDirectoryName(file),"K3-605.xml"));
            const int club=76;
            var forecast=actual.SnapshotFor62(club);
            long cash=actual.Money(club);
            var search=actual.SearchCoach18(forecast,null,0,false);
            actual.HeadReview62(forecast,true);
            var trial=actual.Office62(club).Board17.Interim;
            Check17(search.Affordable==0 && trial?.Invited==true && cash-actual.Money(club)==trial.Advance*Million41 &&
                actual.Office62(club).History17.Last(x=>x.Trigger=="назначение и. о.").Reason.Contains("USD") &&
                actual.StaffNeed18(club)==actual.Post23(club,0).Salary-trial.Advance,"K3 actual trial without artificial cash");
            Console.WriteLine($"K3 {Hockey.Clubs[club]} {trial.Name} {ClubMoney86.Cash(club,cash-actual.Money(club))} / annual min {search.Min}, review {actual.Office62(club).Board17.ReviewDue}");
            var run=Saves.Read(file);
            const int t=16;
            Check17(run.Post23(t,0)==null && !run.PeopleMarket.Any(x=>x.Origin==StaffPool18.Break),"legacy untouched");
            run.Adjust14(t,3500000000);run.Changed62(t);
            var p=run.TrialList18(run.SnapshotFor62(t)).First();
            Check17(run.Invite18(run.Computer232(t),p,true).Applied,"live trial");
            var b=run.Office62(t).Board17;
            int day=b.ReviewDue;
            var copy=Reload15(run,"advance");
            while(run.Day<day)
            {
                run.Advance();copy.Advance();
                Check17(Fingerprint18(run)==Fingerprint18(copy),"live decision and amounts after reload");
            }
            var records=run.Office62(t).History17.Where(e=>e.Day==day).ToArray();
            Check17(records.Any(x=>x.Trigger.Contains("и. о.")),"sixth game produced a decision");
            Console.WriteLine($"Control with artificial coverage, {p.Name}, day {day}: "+string.Join(" / ",records.Select(e=>e.Trigger+" "+e.Reason)));
        }
    }
}
