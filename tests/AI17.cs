using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class AI17
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/qa17-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            Console.WriteLine(Rosters15.Root);
            int errors=0;
            foreach(string test in args)
            {
                try
                {
                    if(test=="flow")Career.FlowTest17();
                    else if(test=="staff")Career.StaffTest17();
                    else if(test=="market")Career.MarketTest17();
                    else if(test=="money")Career.MoneyTest17();
                    else if(test=="season")Career.SeasonTest17();
                    else if(test=="loans")Career.LoanTest16();
                    else if(test=="transition")Career.TransitionTest16();
                    else if(test.EndsWith(".xml"))Career.LoadTest17(test);
                    else throw new ArgumentException(test);
                    Console.WriteLine("PASS "+test);
                }
                catch(Exception e){Console.Error.WriteLine("FAIL "+test+" "+e);errors++;}
            }
            return errors;
        }
    }

    public partial class Career
    {
        static void Check17(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
        }

        internal static void LoadTest17(string path)
        {
            var c=Saves.Read(path);
            int year=c.SeasonYear,day=c.Day;
            long fund=c.FundDebt16(0);
            var prior=c.Offices62.ToDictionary(o=>o.Team,o=>o.Manager);
            int deals=c.Transactions41.Count;
            Check17(c.Offices62.All(a=>a.Board17==null),"RC16 fixture expected");
            c.Advance();
            c.Validate65();
            Check17(prior.All(x=>c.Office62(x.Key).Manager==x.Value) && c.Transactions41.Count>=deals &&
                c.Playing16.All(t=>c.Office62(t).Board17.Year==c.SeasonYear),"office history");
            Check17(c.Offices62.All(a=>a.Board17==null || a.Board17.Additions.All(x=>x.Day>=day)),"no invented intent");
            if(year!=c.SeasonYear)
            {
                Check17(c.Date.Month==8 && c.Date.Day==1 && c.Lower7(0) && c.FundDebt16(0)==fund &&
                    c.Players.Concat(c.Farm).Where(x=>x.Team==0).GroupBy(p=>p.Id).All(g=>g.Count()==1) &&
                    c.Offices7.Count()==84 && !c.Standings().Any(x=>x.Club==0),"carried debt and active roster");
                Console.WriteLine("VHL "+c.Date+" fund "+fund+" active "+c.Players.Count(x=>x.Team==0));
            }
            else Check17(c.Playing16.All(t=>c.Office62(t).Board17.Late),"late opening");
            c=Reload15(c,"converted-"+day);
            c.Advance();c.Validate65();
            Check17(c.Day==day+2 && c.Fund16.Journal.Count(x=>x.Source=="seed")==1,"legacy continuation");
        }

        static string Products17(Career c)=>string.Join(";",c.Transactions41.Select(x=>
            x.Id+"/"+x.Kind+"/"+x.Buyer+"/"+x.Player+"/"+x.Other+"/"+x.Wage+"/"+x.Fee))+"#"+
            string.Join(";",c.Offices62.OrderBy(x=>x.Team).Select(x=>x.Team+"/"+x.Course+"/"+x.Board17.Sequence+"/"+c.Money(x.Team)));

        internal static void MarketTest17()
        {
            var c=Fresh15(0);int t=4;
            var a=c.Office62(t);
            Check17(a.Board17.Fixed==0 && a.Board17.Target==ProfileFor(t).Target && c.Offices62.Count==84,"goals");
            var roster=c.Players.Where(p=>p.Team==t && !Keeper42(p)).Take(2).ToArray();
            var m=new Move62{Kind="вызов",Add=roster[0],Value=8};
            var n=new Move62{Kind="вызов",Add=roster[1],Value=7.8};
            var stay=new Move62{Kind="состав",Value=4};
            var options=new[]{m,n,stay};
            var chosen=c.Pick17(t,options,false);
            Check17(chosen==c.Pick17(t,options.Reverse(),false) && chosen.Add!=null,"order and repeat");
            n.Value=12;
            Check17(c.Pick17(t,options,false)==n && c.Pick17(t,new[]{stay},false)==stay,"clear leader and no move");
            var goalie=new Move62{Add=c.Players.First(p=>Keeper42(p) && p.Team!=t),Value=-2,Kind="покупка"};
            Check17(c.Pick17(t,options.Concat(new[]{goalie}),true)==goalie,"one goalie");
            c.Declined17(t,m.Add.Id);
            Check17(!c.Eligible17(t,m.Add),"refusal");
            var copy=Reload15(c,"eve");
            for(int i=0;i<3;i++)
            {
                var page=ClubBoard23.Read232(copy.Local232(),"fund",copy.SeasonYear,null,0);
                Check17(page!=null,"view");
            }
            c.Advance();copy.Advance();
            Check17(Products17(c)==Products17(copy),"pre-decision save and repeated UI reads");
            Check17(c.Offices62.All(x=>x.History17.Count>=1) && c.Offices7.All(i=>c.Limits41(i).Cap>=0),"book");
            var need=c.SnapshotFor62(t).Needs;
            string initial=c.HeadName(t);
            int style=c.ClubStyle(t);
            c.Adjust14(t,3000000000);c.Changed62(t);
            var next=c.PeopleMarket.Where(p=>p.Role==0 && Preferred41(p)!=style &&
                c.StaffAvailability232(t,p,null)==null).OrderByDescending(c.Grade).First();
            var quote=c.Hire232(c.Computer232(t),next,null,c.Request23(next,null),c.Fee23(next,null,t),false);
            long money=c.Money(t);
            Check17(quote.Ok && c.Appoint62(c.SnapshotFor62(t),next) && money-c.Money(t)==quote.Cost,"coach cost");
            var after=c.SnapshotFor62(t).Needs;
            Check17(a.Board17.Coach==next.Name && a.Board17.Style!=style && !need.Gap.SequenceEqual(after.Gap) &&
                a.Warnings==0 && c.Protected17(t) && a.Urgent,"system change");
            Console.WriteLine(initial+" -> "+next.Name+" "+Hockey.Styles[style]+" -> "+Hockey.Styles[c.ClubStyle(t)]+
                " needs "+string.Join(",",need.Gap.Select(x=>x.ToString("F1")))+" -> "+string.Join(",",after.Gap.Select(x=>x.ToString("F1"))));
            Check17(!c.Hire232(c.Computer232(t),next,null,next.Price,0,true).Applied &&
                !c.Hire232(c.Computer232(0),next,null,next.Price,0,true).Applied && money-c.Money(t)==quote.Cost,"repeat and mandate");
            foreach(var p in c.Players.Where(x=>x.Team==t && Keeper42(x)))p.ReturnDay=c.Day+35;
            c.Changed62(t);
            var decision=c.Choose62(c.SnapshotFor62(t));
            Console.WriteLine("empty net "+decision);
            Check17(decision.Add!=null && Keeper42(decision.Add) && c.Execute62(t,decision) &&
                decision.Add.Team==t && c.Players.Contains(decision.Add),"execute emergency");
        }

        // Synthetic results only. Keep the fixture off the disk, persist the
        // actual office separately, then supply the same results to both copies.
        void FormTest17(int t,int lost,int won)
        {
            Games.Clear();
            for(int i=0;i<lost+won;i++)
            {
                bool win=i>=lost;
                Games.Add(new PeriodGame{Day=Day-lost-won+i+1,Period=3,Home=t,Away=11,Stage=1,
                    MatchPoints=win?new[]{2,0}:new[]{0,2},Score=win?new[]{3,1}:new[]{1,3}});
            }
        }

        internal static void FlowTest17()
        {
            var c=Fresh15(0);
            int t=4;
            c.Day=128;
            var office=c.Office62(t);var b=office.Board17;
            c.Adjust14(t,3000000000);
            var hire=c.Players.First(x=>x.Team==t && !Keeper42(x));
            b.Additions.Add(new Addition17{Day=80,Deal="test",Purpose="усиление",Player=hire.Id,Annual=100000000});
            for(int i=0;i<24;i++)
            {
                bool bad=i>=18;
                c.Games.Add(new PeriodGame{Day=c.Day-23+i,Home=t,Away=11,Stage=1,Period=3,
                    MatchPoints=bad?new[]{0,2}:new[]{2,0},Score=bad?new[]{0,2}:new[]{2,0}});
            }
            c.Games.Last().Squad.Add(new MatchPlayer{Id=hire.Id,Played=true,Side=0,IceSeconds=900});
            int lower=c.Vhl7().First(i=>!c.Managed(i));
            var skater=c.LowerRoster7(Registry7.VId(lower)).First(p=>!Keeper42(p));
            var addition=new Addition17{Day=80,Deal="test-vhl",Purpose="усиление",Player=skater.Id};
            c.Office62(lower).Board17.Additions.Add(addition);
            c.VhlGames.Add(new VhlGame{Year=c.SeasonYear,Day=c.Day,Home=Registry7.VId(lower),A=2,B=1,
                Away=Registry7.VId(c.Vhl7().First(i=>i!=lower)),
                Sheet24=Sheets24.Pack(new[]{new PublicSkater{Id=skater.Id,Name=skater.Name,Side=0,Ice=720}})});
            c.Evening17();
            Check17(addition.Starts==1 && addition.Minutes==12 && addition.Available==1,"VHL box score");
            Check17(office.History17.Any(x=>x.Trigger=="спад") && b.Additions[0].Starts==1 &&
                b.Additions[0].Minutes==15 && !b.Closed,"match completion and newcomer");
            c.Day=245;
            c.Series.Add(new CupSeries{Stage=2,Home=t,Away=11,FirstDay=c.Day-6,Winners=new List<int>{11,11,11,11}});
            c.Games.Add(new PeriodGame{Day=c.Day,Stage=2,Home=t,Away=11,Period=3,Score=new[]{1,3}});
            c.Evening17();c.Evening17();
            Check17(b.Closed && b.CutRentals && office.History17.Count(x=>x.Trigger=="итог сезона")==1 &&
                office.Course!=Direction62.Cup && b.Target==ProfileFor(t).Target && b.DueGames==0,"evening sweep");
            var eliminated=c.Standings();
            var row=eliminated.First(x=>x.Club==t);
            c.Series.Clear();
            c.Day=235;row.Played=68;row.Points=0;
            foreach(var x in eliminated.Where(x=>x.Club!=t))x.Points=140;
            Check17(c.Result17(t,eliminated,row,out _,out _)==0,"eliminated in conference");
            Console.WriteLine("event after result "+office.Course+" "+b.Outcome);
        }

        internal static void StaffTest17()
        {
            var c=Fresh15(0);int t=4;
            c.Day=100;c.Adjust14(t,3500000000);c.Changed62(t);
            var s=c.SnapshotFor62(t);var a=c.Office62(t);var b=a.Board17;
            string head=c.HeadName(t);
            s.Games=24;s.Points=32;s.Rank=2;s.Injured=s.Shallow=0;s.Strength=82;
            // Six points from the last ten even though two earlier wins lift the 12-game rate.
            c.FormTest17(t,12,0);
            foreach(int i in new[]{0,1,4,7,10})
            {
                c.Games[i].MatchPoints=new[]{2,0};
                c.Games[i].Score=new[]{3,1};
            }
            c.HeadReview62(s,true);
            Check17(a.History17.Last().Trigger=="спад","slow slide above target without a losing streak");
            b.LastGame=-1;b.LastDiscussion=-100;b.DueGames=b.Required=0;a.Warnings=0;
            c.FormTest17(t,5,0);
            b.Target=19;
            c.HeadReview62(s,true);
            Check17(b.Decision=="поддержка","context at low goal");
            Console.WriteLine("low goal "+a.History17.Last().Reason+" "+b.Decision);
            b.Target=4;b.LastGame=-1;b.LastDiscussion=-100;b.DueGames=0;a.Warnings=0;
            c.HeadReview62(s,true);
            Check17(a.Warnings==1 && b.DueGames>24 && head==c.HeadName(t),"slump above goal");
            int n=a.History17.Count;
            c.HeadReview62(s,true);
            Check17(a.History17.Count==n,"duplicate warning");
            c.Games.Clear();
            var saved=Reload15(c,"warning");
            Check17(saved.Office62(t).Board17.DueGames==b.DueGames && saved.Office62(t).Warnings==1,"warning reload");
            foreach(string variant in new[]{"recover","no cash","protected","dismiss"})
            {
                var z=Saves.Read(Path.Combine(Rosters15.Root,"warning.xml"));
                z.Day+=14;
                bool good=variant=="recover";
                if(variant=="no cash")z.Adjust14(t,0);
                var state=z.Office62(t);var plan=state.Board17;
                var after=z.SnapshotFor62(t);
                after.Games=plan.DueGames;after.Points=32+(good?12:0);after.Rank=good?1:18;
                after.Injured=after.Shallow=0;after.Strength=82;
                z.FormTest17(t,good?5:12,good?6:0);
                if(variant=="protected")z.Accounts[t].LastBoardReview=z.Day-80;
                var deal=z.Post23(t,0);
                long before=z.Money(t);decimal cost=z.Severance62(deal);
                bool replaced=z.HeadReview62(after,true);
                Console.WriteLine(variant+" "+head+" -> "+z.HeadName(t)+" decision "+plan.Decision+" cost "+(before-z.Money(t)));
                if(good)Check17(!replaced && state.Warnings==0 && plan.DueGames==0,"recovery");
                if(variant=="no cash")Check17(!replaced && state.Warnings>=2 && before==z.Money(t),"unaffordable");
                if(variant=="protected")Check17(!replaced && state.Warnings>=2 && before==z.Money(t),"discussion under protection");
                if(variant=="dismiss")Check17(replaced && z.HeadName(t)!=head && state.Warnings==0 &&
                    plan.DueGames==0 && before-z.Money(t)==(cost+z.Post23(t,0).Salary)*Million41 &&
                    !z.HeadReview62(after,true) && z.Protected17(t),"single paid replacement");
            }
            var own=c.SnapshotFor62(0);own.Games=28;own.Rank=20;
            c.FormTest17(0,12,0);
            int messages=c.Inbox.Count;string prior=c.HeadName(0);
            Check17(!c.HeadReview62(own,true) && c.Inbox.Count>messages && prior==c.HeadName(0),"human authority");
        }

        internal static void MoneyTest17()
        {
            var c=Fresh15(0);int t=4;
            c.Adjust14(t,3200000000);c.Changed62(t);
            var a=c.Office62(t);
            c.CommerceDay6(t);
            var s=c.SnapshotFor62(t);
            long stock=c.Accounts[t].Journal.Sum(e=>e.Detail6?.StockPaid??0);
            Check17(!s.Cash17.Danger && stock>0,"funded merchandise");
            Console.WriteLine("stock "+stock+" "+s.Cash17.Basis);
            // One day before a contractual sponsor instalment, tune only the
            // artificial starting balance to leave a 1m gap on the payroll day.
            int bridge=6;
            c.Day=26;c.Payments65(bridge);
            var ac=c.Accounts[bridge];
            ac.Accrued73+=190000000-ac.Accrued;ac.Accrued=190000000;
            c.Adjust14(bridge,500000000);
            var est=c.Project65(bridge,35).Plan;
            c.Adjust14(bridge,500000000-est.Low-1000000);
            long start=c.Money(bridge);
            var low=c.Project65(bridge,35).Plan.Low;
            c.CheckCash17(bridge);
            long after=c.Project65(bridge,35).Plan.Low;
            Check17(c.Money(bridge)==start && ac.Unpaid73==0 && low<0 && after>=0,"sponsor bridge "+low+" -> "+after);
            c.Day++;c.Payments65(bridge);
            long receipt=ac.Journal.Where(e=>e.Day==c.Day && e.Trace65?.Source=="ad").Sum(e=>e.Net);
            Check17(receipt>0 && c.Money(bridge)-start==receipt,"dated payment");
            Console.WriteLine("sponsor "+low+" -> "+after+" receipt "+receipt);
            int weak=16;
            c.Adjust14(weak,1000000);c.Finance65[weak].External=0;
            c.Accounts[weak].Debt=800000000;
            c.Changed62(weak);
            var q=c.SnapshotFor62(weak);
            Console.WriteLine("structural "+q.Cash17.Basis);
            Check17(q.Cash17.Gap>0 && q.Cash17.Gap==q.Cash17.Fixed+q.Cash17.Service+q.Cash17.Payroll-
                q.Cash17.Local-q.Cash17.Guaranteed,"structural funding gap");
            c.Day=28;
            c.Adjust14(t,1000000);c.Changed62(t);
            c.Accounts[t].Accrued73+=800000000-c.Accounts[t].Accrued;
            c.Accounts[t].Accrued=800000000;
            var free=c.Players.First(x=>x.Team<0 && !Keeper42(x) && !x.Retired);
            c.AgentOffers.Add(new AgentOffer{PlayerId=free.Id,Club=t,Due=c.Day+2,Wage=55,Years=2,Automatic41=true});
            c.CheckCash17(t);
            var risk=c.SnapshotFor62(t);
            Check17(a.Board17.Crisis && a.Course==Direction62.Recovery && !c.AgentOffers.Any(o=>o.Club==t) &&
                c.Accounts[t].Unpaid73==0 && !c.Room17(risk,free,55,20),"pre-arrears protection");
            Console.WriteLine("temporary "+risk.Cash17.Basis);
            long money=c.Money(t);
            c.Restock6(t,c.Profile6(t));
            Check17(money==c.Money(t),"protected cash");
            c.Adjust14(t,3000000000);c.CheckCash17(t);
            Check17(a.Board17.Crisis,"hysteresis");
            c.Day+=7;c.CheckCash17(t);
            Check17(!a.Board17.Crisis && a.Course!=Direction62.Recovery,"restored coverage");
            Console.WriteLine("after cover "+a.Course);
        }

        internal static void SeasonTest17()
        {
            var c=Fresh15(0);
            // Controlled case: compare the board's response after an affordable
            // acquisition. No assumption that the first seven days generate one
            // when the entire opening cash balance is protected.
            foreach(int team in c.Khl7().Where(i=>!c.Managed(i)))
            {
                var forecast=c.Calendar18(team);
                c.Adjust14(team,Math.Max(c.Money(team),forecast.Reserve+120000000));
                c.Changed62(team);
            }
            for(int i=0;i<7;i++)c.Advance();
            var a=c.Offices62.Where(x=>x.Team>0 && x.Team<22 && x.Board17.Cup>=2)
                .First(x=>x.Board17.Additions.Any(h=>h.Purpose=="усиление"));
            int t=a.Team;
            var hire=a.Board17.Additions.First(x=>x.Purpose=="усиление");
            Console.WriteLine("funded control "+Hockey.Clubs[t]+" "+hire.Player+" "+hire.Cost+" "+hire.Annual+" goal "+a.Board17.Cup);
            c=Reload15(c,"same");
            long failed=0;
            foreach(string variant in new[]{"loss","win","close","berth","repeat"})
            {
                var z=Saves.Read(Path.Combine(Rosters15.Root,"same.xml"));
                var office=z.Office62(t);var b=office.Board17;var old=office.Course;
                z.Day=240;
                z.Adjust14(t,3000000000);z.Changed62(t);
                var s=z.SnapshotFor62(t);
                s.Rank=2;s.Games=68;s.Injured=variant=="close" || variant=="repeat"?3:0;s.Shallow=0;
                if(variant=="berth")b.Cup=1;
                if(variant=="repeat"){b.PreviousBet=b.Bet;b.Failures=1;}
                bool lost=variant=="loss" || variant=="repeat";
                z.FinishSeason17(s,variant=="win"?5:1,4,variant=="close" || variant=="repeat"?3:variant=="win"?4:0);
                int count=office.History17.Count;
                z.FinishSeason17(s,1,4,0);
                Check17(office.History17.Count==count && b.Closed && b.CutRentals==lost &&
                    (lost?office.Course!=old:office.Course==old),"review once "+variant+" "+b.Outcome);
                Console.WriteLine(variant+" "+old+" -> "+office.Course+" "+b.Decision+" "+b.Outcome);
                if(variant!="loss" && variant!="win")continue;
                int first=z.Transactions41.Count;
                z.Day=(new DateTime(z.SeasonYear+1,6,1)-Fixture.Start).Days;
                z.ReviewDeals41();
                var deals=z.Transactions41.Skip(first).Where(d=>d.Buyer==t && d.Kind=="продление").ToArray();
                Console.WriteLine("June "+deals.Length+" payroll "+z.AnnualWages(t)+" "+string.Join(", ",deals.Select(x=>x.Player+" "+x.Wage)));
                if(lost)failed=z.AnnualWages(t);
                else Check17(z.AnnualWages(t)!=failed,"June payroll must change");
                Check17(deals.Length>0 && z.Players.Any(p=>p.Team==t),"June roster");
            }
        }
    }
}
