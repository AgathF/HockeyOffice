using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class Staff18
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Encoding.UTF8;
            Rosters15.Root=Directory.CreateDirectory("artifacts/staff18-"+Guid.NewGuid().ToString("N")).FullName;
            Console.WriteLine(Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                switch(args[0])
                {
                    case "unit":Career.TestStaff18();break;
                    case "audit":Career.AuditStaff18(args[1]);break;
                    case "matrix":Career.MatrixStaff18(args[1]);break;
                    case "resume":Career.ResumeStaff18(args[1],args[2]);break;
                    case "ui":Career.WindowStaff18();break;
                    default:throw new ArgumentException("unit | audit dir | matrix dir | resume RC17 v2 | ui");
                }
                Console.WriteLine("PASS Staff18 "+args[0]);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        static void Vacate18(Career c,int t)
        {
            var d=c.Post23(t,0);
            if(d!=null)c.RemoveStaff232(d);
            c.ChangeCoach17(t);
            c.Office62(t).Board17.LastGame=-1;
        }

        static Career Setup18(int t,long money)
        {
            var c=Fresh15(0);c.Day=75;
            Vacate18(c,t);c.Adjust14(t,money);c.Changed62(t);
            return c;
        }

        internal static void TestStaff18()
        {
            const int t=2;
            var c=Setup18(t,0);
            var b=c.Office62(t).Board17;
            int target=b.Target;
            long money=c.Money(t);
            var s=c.SnapshotFor62(t);
            var q=c.SearchCoach18(s,null,0,false);
            Check17(q.Consent>0 && q.Affordable==0,"a willing coach but no cash");
            Check17(c.HeadReview62(s,true) && b.Interim!=null && b.Interim.Vacancy,"paid assistant");
            var d=c.Post23(t,0);var trial=b.Interim;
            int previous=d.Previous,until=d.Until,role=trial.Role;
            decimal salary=d.Salary;
            int count=c.Accounts[t].Journal.Count;
            Check17(c.ValidInterimV2(t,b) && c.Money(t)==money && c.Post23(t,role)==null &&
                c.StaffDeals.Count(x=>x.Name==d.Name)==1 && c.ClubStyle(t)==b.Style && c.StaffNeed18(t)>0,"single appointment at zero marginal cost");
            var candidate=c.PeopleMarket.First(p=>p.Role==role && c.StaffAvailability232(t,p,null)==null);
            Check17(!c.Hire232(c.Computer232(t),candidate,null,candidate.Price,0,true).Applied &&
                !c.Contract232(c.Computer232(t),d,true,true).Applied && !c.HeadReview62(s,true),"reserved former post");
            var saved=Reload15(c,"temp18");
            foreach(var z in new[]{c,saved})
            {
                var a=z.Office62(t);var plan=a.Board17;
                z.Day=plan.ReviewDue;
                var state=z.SnapshotFor62(t);
                state.Games=plan.DueGames;state.Points=0;
                z.HeadReview62(state,true);
                var back=z.Post23(t,role);
                Check17(plan.Interim==null && back.Name==trial.Name && back.Previous==previous && back.Salary==salary &&
                    back.Until==until && z.StaffValue(role,t)==trial.Value && z.Money(t)==money &&
                    z.Accounts[t].Journal.Count==count && !z.VacancyTrial232(z.Computer232(t),back,true).Applied &&
                    plan.Target==target && plan.Vacancy18.Need>0,"return, no repeat, vacancy funding request");
                Console.WriteLine($"return {back.Name} value={trial.Value} salary={salary} end={until} next={plan.Vacancy18.Next}");
            }
            var promote=Saves.Read(Path.Combine(Rosters15.Root,"temp18.xml"));
            var pboard=promote.Office62(t).Board17;
            for(int i=1;i<=2;i++)
            {
                promote.Day=pboard.ReviewDue;
                promote.Adjust14(t,3500000000);promote.Changed62(t);
                var state=promote.SnapshotFor62(t);
                state.Games=pboard.DueGames;state.Points=i*10;
                long before=promote.Money(t);
                promote.HeadReview62(state,true);
                if(i==1)Check17(pboard.Interim!=null && pboard.DueGames==12 && before==promote.Money(t),"single extension");
                else
                {
                    var appointed=promote.Post23(t,0);
                    var diff=before-promote.Money(t);
                    var cost=Math.Ceiling((appointed.Salary-c.BaseStaff30(d))*(until-promote.Day)*10/365m)/10;
                    Check17(pboard.Interim==null && appointed.Name==trial.Name && appointed.Until==until &&
                        diff==cost*Million41 && cost>0 && promote.Post23(t,role)==null && promote.Protected17(t) &&
                        !promote.Promote18(promote.Computer232(t),state,trial.Name,true).Applied,"one pro-rated promotion");
                    var copy=Reload15(promote,"promote18");
                    Check17(copy.HeadName(t)==trial.Name,"promotion on reload");
                    copy.RemoveStaff232(copy.Post23(t,0));
                    Check17(copy.PeopleMarket.Single(q1=>q1.Name==trial.Name).Role==0 &&
                        c.NamedStaff41(trial.Name).Role==role,"career-local promotion survives release");
                    Console.WriteLine("promotion "+appointed.Name+" paid="+diff);
                }
            }

            var empty=Setup18(4,0);
            foreach(var x in empty.StaffDeals.Where(x=>x.Club==4 && x.Role>0))x.Until=empty.Day+40;
            empty.FormTest17(4,10,0);
            var view=empty.SnapshotFor62(4);
            var office=empty.Office62(4);var board=office.Board17;
            empty.HeadReview62(view,true);
            var need=board.Vacancy18;int history=office.History17.Count;
            Check17(need.Need>0 && empty.StaffNeed18(4)==need.Need && need.Offers==0 && need.Next>empty.Day &&
                board.DueGames>view.Games && board.ReviewDue==empty.ReviewDatesV2(4,view.Games)[4] &&
                office.History17.Any(x=>x.Trigger=="спад") && !empty.HeadReview62(view,true) &&
                history==office.History17.Count,"sport and finance, one record per trigger");
            empty.Games.Clear();
            var later=Reload15(empty,"vacant18");
            foreach(var z in new[]{empty,later})
            {
                z.Day++;
                z.Adjust14(4,3500000000);z.Changed62(4);
                long cash=z.Money(4);
                Check17(z.SearchDue18(4,z.Office62(4).Board17) && z.HeadReview62(z.SnapshotFor62(4),true) &&
                    z.Head(4)!=null && z.StaffNeed18(4)==0 && z.Money(4)<cash,"coverage before weekly date");
                Console.WriteLine("coverage "+z.HeadName(4)+" paid="+(cash-z.Money(4)));
            }
            Check17(empty.HeadName(4)==later.HeadName(4) && empty.Money(4)==later.Money(4),"restored appointment");

            var last=Setup18(4,0);
            last.Day=last.RegularDatesV2(4).Last();
            last.FormTest17(4,10,0);
            var final=last.SnapshotFor62(4);final.Games=last.RegularDatesV2(4).Length;
            last.HeadReview62(final,true);
            var end=last.Office62(4).Board17;
            Check17(end.DueGames==0 && end.Required==0 && end.Vacancy18.Next>last.Day &&
                last.Office62(4).History17.Any(x=>x.Trigger=="спад"),"last game, no fictitious match");
            var expired=Fresh15(0);expired.Day=75;expired.Adjust14(t,0);expired.Changed62(t);
            var old=expired.Post23(t,0);old.Until=expired.Day-1;
            foreach(var x in expired.StaffDeals.Where(x=>x.Club==t && x.Role>0))x.Until=expired.Day+40;
            expired.ReviewBench();
            Check17(expired.Post23(t,0)==null && !expired.StaffDeals.Contains(old) &&
                expired.Office62(t).Board17.Vacancy18!=null && expired.Money(t)==0,"past due and short assistants");

            var human=Setup18(0,3500000000);
            var page=PrepareManager18(human);
            var row=page.Rows.First(x=>x.Key?.StartsWith("staff/trial-")==true);
            var order=Order.ClubLocal231(human,row.Key,new int[6]);
            long start=human.Money(0);
            Check17(Decision231.Local(human,order).Ok && Decision231.Local(human,order).Repeat &&
                human.Office62(0).Board17.Interim.ByManager && human.Money(0)==start,"owner signs only once");
            int due=human.Office62(0).Board17.ReviewDue;
            human.Style=(human.Style+1)%4;
            human.Day++;human.ReviewBench();
            Check17(human.Office62(0).Board17.Interim!=null && human.Office62(0).Board17.ReviewDue==due &&
                human.ValidInterimV2(0,human.Office62(0).Board17),"owner tactical change preserves the trial");
            Check17(!ClubBoard23.Read232(human.Local232(),"staff",2026,"",0).Rows.Any(x=>x.Key?.StartsWith("staff/promote-")==true),
                "owner cannot approve before the first six games");
            human.Day=due;
            var measure=human.SnapshotFor62(0);
            measure.Games=human.Office62(0).Board17.DueGames;measure.Points=10;
            human.HeadReview62(measure,true);
            var command=ClubBoard23.Read232(human.Local232(),"staff",2026,"",0).Rows.First(x=>x.Key?.StartsWith("staff/promote-")==true);
            Check17(Decision231.Local(human,Order.ClubLocal231(human,command.Key,new int[6])).Ok &&
                human.Office62(0).Board17.Interim==null && human.Money(0)<start,"owner permanent appointment");
            MarketTest18();
        }

        static ClubPage23 PrepareManager18(Career c)
        {
            c.DelegateDepth=true;
            var s=c.SnapshotFor62(0);
            c.HeadReview62(s,true);
            int messages=c.Inbox.Count;
            var view=ClubBoard23.Read232(c.Local232(),"staff",c.SeasonYear,null,0);
            Check17(c.Post23(0,0)==null && c.Inbox.Any(x=>x.Subject=="Вакансия главного тренера") &&
                !c.VacancyTrial232(c.Computer232(0),c.Post23(0,1),true).Applied &&
                !c.HeadReview62(s,true) && c.Inbox.Count==messages &&
                ClubBoard23.Public232(c,"staff",2026,null,0)==null,"no automatic staff delegation or public page");
            return view;
        }

        static void MarketTest18()
        {
            var c=Fresh15(0);
            var heads=c.StaffDeals.Where(x=>x.Role==0).ToArray();
            var people=c.PeopleMarket.Where(x=>x.Role==0).ToArray();
            Console.WriteLine($"new world staff heads={heads.Length} named={heads.Count(x=>Named18(x.Name))}, candidates={people.Length}");
            Check17(heads.Length==84 && heads.All(x=>Named18(x.Name)) && heads.Select(x=>PersonKey18(x.Name)).Distinct().Count()==84 &&
                people.GroupBy(x=>PersonKey18(x.Name)).All(g=>g.Count()==1) &&
                c.Graduates.Count(x=>new[]{"Павел Десятков","Игорь Горбенко","Алексей Ковалёв","Дмитрий Михайлов"}.Contains(x.Name))==4,
                "deduplicated opening, four verified names");
            var other=Fresh15(0);
            Check17(people.Select(x=>x.Name).SequenceEqual(other.PeopleMarket.Where(x=>x.Role==0).Select(x=>x.Name)) &&
                c.Graduates.Select(x=>x.Name+"/"+x.Role+"/"+x.Price).SequenceEqual(other.Graduates.Select(x=>x.Name+"/"+x.Role+"/"+x.Price)),
                "repeatable data");
            var source=heads.First(x=>Nhl82.Is(x.Club));
            var p=c.NamedStaff41(source.Name);
            Check17(c.StaffAvailability232(4,p,null)!=null,"occupied");
            c.RemoveStaff232(source);
            Check17(c.ReleasedOutside.Contains(p.Name) && c.MarketOrigin(p)=="Свободен" && c.Fee23(p,null)==0,"released, no fictional employer");
            var external=people.First(x=>x.Origin=="МХЛ");
            var fee=c.Fee23(external,null);
            c.Adjust14(4,3500000000);c.Adjust14(5,3500000000);
            c.Changed62(4);c.Changed62(5);
            Check17(fee>0 && !c.Hire232(c.Computer232(4),external,null,external.Price,0,true).Applied,"no free outside transfer");
            long before=c.Money(5);
            Check17(c.Hire232(c.Computer232(4),external,null,external.Price,fee,true).Applied &&
                !c.Hire232(c.Computer232(5),external,null,external.Price,fee,true).Applied &&
                c.Money(5)==before && c.StaffDeals.Count(x=>x.Name==external.Name)==1,"one coach, two bidders");
            var alias=new StaffCandidate(external.Name.ToUpperInvariant().Replace(" ","-"),0,80,11,0);
            c.Graduates.Add(alias);
            Check17(c.StaffAvailability232(5,alias,null)!=null,"alternate spelling");
            var transfer=heads.First(x=>c.Lower7(x.Club));
            var from=c.NamedStaff41(transfer.Name);
            int price=c.Fee23(from,transfer,5);
            long start=c.Money(transfer.Club);
            Check17(!c.Hire232(c.Computer232(5),from,transfer,from.Price,0,true).Applied &&
                c.Hire232(c.Computer232(5),from,transfer,from.Price,price,true).Applied &&
                c.Money(transfer.Club)-start==StaffCredit86(5,transfer.Club,price) && c.Post23(transfer.Club,0)==null,"transfer and seller credit");
            var none=Setup18(4,3500000000);
            foreach(var x in none.StaffDeals.Where(x=>x.Club==4 && x.Role>0))x.Until=none.Day+40;
            var quoted=none.SnapshotFor62(4);
            double minimum=(double)none.SearchCoach18(quoted,null,0,false).Min;
            double initial=quoted.Low;
            quoted.Low=minimum-1;
            Check17(none.CanPayStaff62(quoted,1) && none.SearchCoach18(quoted,null,0,false).Affordable==0,"price, not a freeze");
            quoted.Low=initial;
            foreach(var person in none.PeopleMarket.Where(x=>x.Role<=2 && !none.StaffDeals.Any(d=>d.Name==x.Name)))
                none.StaffBids23.Add(new StaffBid23{Team=5,Role=person.Role,Name=person.Name});
            var rookie=new StaffCandidate("Test graduate",0,76,12,1){ReadyYear=none.SeasonYear+1};
            none.Graduates.Add(rookie);
            var view=none.SnapshotFor62(4);
            Check17(none.CanPayStaff62(view,20) && !none.HeadReview62(view,true) &&
                none.Office62(4).Board17.Vacancy18.Contact==0 && !none.PeopleMarket.Contains(rookie),"no candidate despite funds");
            none.Day++;rookie.ReadyYear=none.SeasonYear;none.Changed62(4);
            Check17(none.HeadReview62(none.SnapshotFor62(4),true) && none.HeadName(4)==rookie.Name,"new graduate reopens contact");
        }
    }
}
