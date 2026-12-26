using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Security.Cryptography;

namespace HockeyOffice
{
    internal static class Integration16
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/qa16-integration-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                if(args.Length==2 && args[0]=="restore")Career.RestoreTest16(args[1]);
                else foreach(string s in args)
                {
                    if(s=="calendar")Career.CalendarTest16();
                    else if(s=="hearing")Career.HearingTest16();
                    else if(s=="income")Career.CashCheck16();
                    else if(s=="transition")Career.TransitionTest16();
                    else if(s=="desk")Career.DeskTest16();
                    else if(s.EndsWith(".xml"))Career.RematchTest16(s);
                    else throw new ArgumentException(s);
                }
                Console.WriteLine("PASS "+Rosters15.Root);return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal static void CalendarTest16()
        {
            for(int n=Calendar7.MinK;n<=Calendar7.MaxK;n++)
            {
                foreach(int m in new[]{Math.Min(30,Nhl82.First-n),Nhl82.First-n}.Distinct())
                {
                    var field=new Field7{Custom=true,Year=2027,K=Enumerable.Range(0,n).ToArray(),
                        V=Enumerable.Range(n,m).ToArray(),Paused16=Enumerable.Range(n+m,Nhl82.First-m-n).ToArray(),Alternative=Array.Empty<int>()};
                    Assert15(Calendar7.Build(field,out string why) && field.Top.Count==34*n && field.Lower.Count==m*(m-1),"field "+n+"/"+m+" "+why);
                    var saved=field.Paused16;
                    field.Paused16=new[]{field.K[0]};
                    Assert15(!Calendar7.Validate(field,out _),"duplicate member");
                    field.Paused16=saved;
                    field.Top[0].Day=0;
                    Assert15(!Calendar7.Validate(field,out _),"invalid day");
                }
            }
            foreach(int n in new[]{8,15,16,19,20,24})
            {
                var c=Fresh15(0);
                var field=c.FieldFor7();
                field.K=Enumerable.Range(0,n).ToArray();
                field.V=Enumerable.Range(n,Nhl82.First-n).ToArray();
                field.Custom=true;field.Links.Clear();
                Assert15(Calendar7.Build(field,out var error),"fixture "+error);
                c.Day=c.Schedule(c.SeasonYear).Last().Day+1;
                c.PlayLeagueDay(null).GetAwaiter().GetResult();
                int count=n<16?4:8;
                Assert15(c.Series.Count==count && c.Series.SelectMany(x=>new[]{x.Home,x.Away}).Distinct().Count()==count*2,"opening bracket "+n);
                while(count>0)
                {
                    foreach(var s in c.Series.Where(x=>x.Champion()<0))s.Winners.AddRange(Enumerable.Repeat(s.Home,4));
                    count/=2;
                    c.PlayLeagueDay(null).GetAwaiter().GetResult();
                    Assert15(c.Series.Count(x=>x.Champion()<0)==count,"next round "+n);
                }
                Assert15(c.Series.Single(s=>s.Stage==5).Champion()>=0,"champion "+n);
                Console.WriteLine("PASS K="+n+" rounds="+c.Series.Select(s=>s.Stage).Distinct().Count());
            }
        }

        internal static void CashCheck16()
        {
            var c=Fresh15(0);
            c.Day=c.Finance65[0].Bills.Single(x=>x.Source=="league").Due;
            foreach(int i in c.Offices7){c.Payments65(i);c.Payments65(i);}
            Assert15(c.Fund16.Free==793587270 && c.Fund16.Journal.Count==23 &&
                c.Accounts.Sum(a=>a.Journal.Where(e=>e.Trace65.Source=="league").Sum(e=>e.League))==1663661257,"15% net");
            c=Reload15(c,"receipt");c.InitFund16();
            c.Day=(new DateTime(2026,9,30)-Fixture.Start).Days;
            c.Recover15();c.Sweep14();c.Validate65();
            Assert15(c.Khl7().All(t=>c.Accounts[t].Journal.All(x=>x.Trace65.Source!="solidarity15")) &&
                c.Fund16.Free==793587270 && c.Finance65.SelectMany(b=>b.Bills).Any(x=>x.Source=="farm" && x.Paid!=0),"income scope");
            Console.WriteLine("PASS 22 net 1663661257 held 293587270 paired farm transfers");
        }

        static Career ThreeYears16()
        {
            var c=Fresh15(0);c.Enable7(true);
            // Artificial sponsor, entered through the normal CF1 billing schedule.
            var deal=new Sponsor6{Name="Контрольный договор",Slot=2,Annual=480000000,From=2026,Until=2029,Start=c.Day};
            c.Accounts[0].Retail6.Deals.Add(deal);c.Signed65(0,deal);
            for(int i=0;i<3;i++)
            {
                int y=2026+i;
                if(i>0)
                {
                    c.Day=August(y)-1;
                    foreach(int t in c.Offices7)c.Payments65(t);
                    c.Adjust14(0,1200000000);c.Sweep14();c.Collect16(0);
                    c.Day++;c.OpenNewSeason(false);
                }
                c.Day=August(y)+65;
                c.Adjust14(0,1000000000);c.Collect16(0);
                c.Economy16(c.Local232(),true);
                int amount=new[]{170000000,220000000,300000000}[i];
                c.TestMaturity65(0,amount,-10000000);c.Day+=30;
                c.Adjust14(0,-10000000);
                Assert15(c.ApplyFund16(c.Local232(),amount,true).Applied,"record application");
                c.DecideFundDay16();c.DecideFundDay16();
                var r=c.Requests16(0).Last();
                Console.WriteLine("season="+y+" ask="+amount+" issued="+r.Issued+" total="+c.FundDebt16(0)+" "+r.Reason);
                Assert15(r.Issued==(i==2?0:amount) && c.FundApprovals16(0,y)==Math.Min(2,i+1),"award "+i+" "+r.Reason);
                c.Validate65();
            }
            Assert15(c.Accounts[0].Unpaid73==300000000 && c.Requests16(0).Last().Approved==0 &&
                c.FundApprovals16(0,2030)==1 && c.FundApprovals16(0,2031)==0,"window");
            return c;
        }

        void HearingDate16(int m,int day)
        {
            Day=(new DateTime(SeasonYear+1,m,day)-Fixture.Start).Days;
            Commission7(); Commission7();
        }

        internal static void HearingTest16()
        {
            var c=Fresh15(0);c.Enable7(false);
            c.HearingDate16(1,15);c.HearingDate16(3,1);c.HearingDate16(3,15);
            Assert15(c.Review7Now.Stage==3 && !c.Dynamic7,"fixed review");
            c.HearingDate16(4,15);
            Assert15(c.Review7Now.Stage==4 && c.Review7Now.Plan==null && !c.Dynamic7,"fixed control");
            c=ThreeYears16();
            c.HearingDate16(1,14);Assert15(c.Review7Now==null,"premature");
            c.HearingDate16(1,15);var f=c.File7(0);
            Assert15(c.Review7Now.Stage==1 && f.Notice16==c.Day && c.Review7Now.Warned.Contains(0),"January notice");
            c.HearingDate16(2,28);c.HearingDate16(3,1);Assert15(c.Review7Now.Stage==2,"March 1");
            c.HearingDate16(3,14);c.HearingDate16(3,15);Assert15(c.Review7Now.Stage==3,"March 15");
            c.HearingDate16(4,14);
            var prior=c.FundDebt16(0);
            c=Reload15(c,"before");
            string file=Path.Combine(Rosters15.Root,"before.xml");
            c.HearingDate16(4,15);
            var r=c.Review7Now;
            var x=r.Cases.Single(v=>v.Team==0);
            Console.WriteLine(c.CaseText16(x));
            Assert15(r.Stage==4 && r.Plan!=null && r.Plan.K.Contains(0) && c.Case20(0)?.Phase==Phase20.Warning && c.Khl7().Contains(0) &&
                x.Finance16.Used==2 && x.Finance16.Opens==2030 && prior==c.FundDebt16(0),"workout before refusal "+r.Summary);
            c=Reload15(c,"after");c.HearingDate16(4,16);
            Assert15(c.Review7Now.Summary==r.Summary && c.Review7Now.Plan.K.Contains(0),"frozen decision");
            c=Saves.Read(file);c.Enable7(false);c.HearingDate16(4,15);
            Assert15(c.Review7Now.Stage==4 && c.Review7Now.Plan==null && c.FundDebt16(0)==prior &&
                c.Approved7().K.Contains(0) && !c.Dynamic7,"fixed field");
            c=Saves.Read(file);
            var order=c.LicenseOrder16("advance");var stale=c.LicenseOrder16("advance");
            long total=c.Finance65[0].Bills.Where(b=>b.Source=="owner").Sum(b=>b.Value);
            var reply=Decision231.Local(c,order);
            Assert15(reply.Ok && !Decision231.Local(c,stale).Ok && !Decision231.Local(c,order).Ok &&
                c.Finance65[0].Bills.Where(b=>b.Source=="owner").Sum(b=>b.Value)==total,"duplicate advance "+reply.Text);
            c=Reload15(c,"advance");
            // A dated signed advertising agreement is not today's cash. Receipt is booked separately.
            long cash=c.Money(0);
            var agreement=new Sponsor6{Name="Гарантия",Slot=3,Annual=240000000,From=2029,Until=2030,Start=August(2029)};
            c.Accounts[0].Retail6.Deals.Add(agreement);c.Signed65(0,agreement);
            Assert15(c.Money(0)==cash && c.Evaluate7(0).Finance16.Evidence.Contains(agreement.Name),"future source");
            c.Post(0,new ClubEntry{Day=c.Day,Founder=1800000000,Description="Взнос нового собственника · испытание"});
            c.Sweep14();c.Collect16(0);c.HearingDate16(4,15);
            x=c.Review7Now.Cases.Single(v=>v.Team==0);
            Assert15(c.Review7Now.Plan.K.Contains(0) && !x.Hard && x.Finance16.Late==0 && x.Finance16.Next>0 &&
                c.FundDebt16(0)>0 && c.FundPastDue16(0)==0 && x.Finance16.Used==2,"rescue "+c.CaseText16(x));
            Console.WriteLine("PASS fixed field, initial warning, owner rescue, stale window, future debt "+c.FundDebt16(0));
        }

        internal static void TransitionTest16()
        {
            string path=Path.Combine(Rosters15.Root,"before.xml");
            if(!File.Exists(path))HearingTest16();
            foreach(bool lower in new[]{true,false})
            {
                var c=Saves.Read(path);
                if(lower)
                {
                    // Cure mature claims. A reduced owner commitment is sufficient only in the lower league.
                    c.Adjust14(0,1200000000);c.Sweep14();c.Collect16(0);
                    c.Adjust14(0,240000000);
                    c.Finance65[0].External=200000000;
                    var terms=c.Evaluate7(0);
                    Assert15(terms.CanV && terms.Hard && terms.Finance16.Late==0,"separate V decision "+c.CaseText16(terms));
                }
                c.HearingDate16(4,15);
                // RC20: the current commission can no longer skip the recovery steps.
                // Recreate an already approved pre-RC20 plan to check compatibility at the boundary.
                Assert15(c.Review7Now.Plan.K.Contains(0),"premature sanction");
                c.Finance65[0].Control=null;
                var field=c.Review7Now.Plan=c.BuildField7(new[]{0},Array.Empty<int>(),out string problem,
                    paused:lower?Array.Empty<int>():new[]{0});
                Assert15(field!=null,"legacy calendar "+problem);
                field.News=c.FieldNews16(field);
                Console.WriteLine(field.News);
                Assert15(field.V.Contains(0)==lower && field.Paused16.Contains(0)!=lower && !field.K.Contains(0),"July decision");
                // Freeze independent inputs after April to isolate the season barrier.
                c.Day=August(c.SeasonYear+1)-1;
                foreach(int i in c.Offices7)c.Payments65(i);
                c.Sweep14();c.Collect16(0);
                long debt=c.FundDebt16(0);
                int year=c.SeasonYear;
                c=Reload15(c,"july"+lower);
                Assert15(c.SeasonYear==year && c.Khl7().Contains(0),"July 31");
                c.Advance();
                Assert15(c.SeasonYear==year+1 && c.Date.Month==8 && c.Date.Day==1 && c.Club==0 &&
                    c.Lower7(0)==lower && c.Suspended16(0)!=lower && !c.Member16(0) && c.FundDebt16(0)==debt &&
                    !c.ApplyFund16(c.Local232(),100,true).Applied && c.FundApprovals16(0,c.SeasonYear)==2 &&
                    c.Standings().All(r=>r.Club!=0) && c.VhlTable(c.SeasonYear).Any(v=>v.Id==Registry7.VId(0))==lower,"August 1");
                var active=c.FieldFor7();
                int count=c.Leagues.Seasons.Count;
                c.ApplyField7(active);
                c=Reload15(c,"august"+lower);c.Advance();
                Assert15(c.Leagues.Seasons.Count==count && c.Club==0 && c.FundDebt16(0)==debt &&
                    c.Offices7.Count()==84 && !c.Finance65[0].Bills.Any(x=>x.Year==year+1 && x.Source=="league") &&
                    c.Players.Concat(c.Farm).Where(p=>p.Team==0).GroupBy(p=>p.Id).All(g=>g.Count()==1),"carry");
                Console.WriteLine("PASS boundary "+c.LeagueName7(0)+" debt="+debt);
                if(!lower)
                {
                    Assert15(!c.CanPlay(0,1) && c.Fixtures7(0,c.SeasonYear).Length==0 && c.NextClubGame()==null &&
                        !c.Borrow232(c.Local232(),true).Applied && !c.Support232(c.Local232(),true).Applied &&
                        !c.Finance65[0].Bills.Any(x=>x.Year==year+1 && x.Value>0 && x.Source!="owner" && x.Source!="region"),"pause");
                    Assert15(Decision231.Local(c,c.LicenseOrder16("bid")).Ok && c.File7(0).Wants,"return application");
                    int next=c.Vacancies7().First().Team;
                    var job=Order.Local(c,"vacancy16").With(next,true);
                    Assert15(Decision231.Local(c,job).Ok && !Decision231.Local(c,job).Ok && c.Club==next && c.Suspended16(0) &&
                        c.FundDebt16(0)==debt && c.Stored7.Any(x=>x.Team==0),"consented vacancy");
                    c=Reload15(c,"vacancy");c.Advance();
                    Console.WriteLine("PASS vacancy "+next+" history preserved");
                }
                var firstV=active.Lower.First(x=>!c.Managed(x.Home) && !c.Managed(x.Away));
                c.Day=August(c.SeasonYear)+firstV.Day;
                c.StaffDomestic15();
                c.Game15(firstV.Home,firstV.Away,false);
                var firstK=active.Top.First();
                c.Day=August(c.SeasonYear)+firstK.Day;
                c.StaffDomestic15();
                var result=c.OfficialMatch(1,firstK.Home,firstK.Away,null).GetAwaiter().GetResult();
                Assert15(!result.Forfeit && c.Standings().Sum(x=>x.Played)==2 && c.VhlTable(c.SeasonYear).Sum(x=>x.Games)==2,"opening games");
                c.Validate65();
                Console.WriteLine("PASS opening games "+firstK.Home+"/"+firstK.Away+" & "+firstV.Home+"/"+firstV.Away);
            }
        }

        internal static void RestoreTest16(string slot)
        {
            var c=Saves.Read(slot);
            int t=c.Club;
            Assert15(c.Suspended16(t) && c.Date.Month==8 && c.Date.Day==1 && t==0,"use augustFalse.xml from transition");
            var application=c.LicenseOrder16("bid");
            Assert15(Decision231.Local(c,application).Ok && c.File7(t).Wants,"return application");
            // Another independent fork. Book external recovery and settle overdue claims first.
            c.Post(t,new ClubEntry{Day=c.Day,Founder=1800000000,Description="Восстановление · проверка"});
            c.Sweep14();c.Collect16(t);
            c.HearingDate16(1,15);c.HearingDate16(3,1);c.HearingDate16(3,15);
            c.Sweep14();c.Collect16(t);c.HearingDate16(4,15);
            var review=c.Review7Now;
            var decision=review.Cases.Single(x=>x.Team==t);
            Console.WriteLine(decision.Decision+" · "+decision.Reason+" · "+decision.Goalies+"/"+decision.Skaters);
            Assert15(review.Plan!=null && review.Plan.V.Contains(t) && !review.Plan.Paused16.Contains(t) &&
                !review.Plan.K.Contains(t) && decision.CanV && c.Suspended16(t),"return to V "+c.CaseText16(decision));
            c=Reload15(c,"admitted");
            c.Day=August(c.SeasonYear+1)-1;
            foreach(int i in c.Offices7)c.Payments65(i);
            c.Sweep14();c.Collect16(t);
            long prior=c.FundDebt16(t);
            c.Advance();
            Assert15(c.Lower7(t) && !c.Suspended16(t) && c.Club==t && c.FundDebt16(t)==prior && !c.Member16(t) &&
                c.VhlSchedule41(c.SeasonYear).Any(g=>g.Home==Registry7.VId(t) || g.Away==Registry7.VId(t)),"back in V");
            c=Reload15(c,"returned");c.Advance();
            Console.WriteLine("PASS VHL readmission, carried debt "+c.FundDebt16(t));
        }

        internal static void DeskTest16()
        {
            var c=Fresh15(0);c.Enable7(true);
            c.HearingDate16(1,15);
            using(var form=new LeagueDesk7(c,SystemFonts.MessageBoxFont,f=>f(),i=>{},()=>{},()=>{},()=>{},()=>{}))
            {
                form.Show();form.Page(0);form.Refresh();
                var detail=form.Controls.OfType<TabControl>().Single().TabPages[0].Controls.OfType<TextBox>().Single();
                Assert15(!form.Modal && detail.Text.Contains("Фонд КХЛ") && detail.Text.Contains("15 апреля") &&
                    detail.Text.Contains(Rub16(c.FundDebt16(0))),"desk");
                form.Page(1);form.Page(2);form.Page(3);form.Page(0);
                form.Close();
            }
            Console.WriteLine("PASS licensing window");
        }

        internal static void RematchTest16(string slot)
        {
            using(var sha=SHA256.Create())using(var fs=File.OpenRead(slot))
                Assert15(BitConverter.ToString(sha.ComputeHash(fs)).Replace("-","")==
                    "3E464EF7679216230BBF44707D4D674BB2B4E35D30565EF23C3B3D3205ABD1F1","DALstop input");
            var c=Saves.Read(slot);
            c.AdvanceToward(c.Day+1);
            Assert15(c.PendingFixtures,"pending");
            var f=c.NhlToday82().First(s=>!c.Managed(s.Home) && !c.Managed(s.Away));
            int h=f.Home,a=f.Away;
            int better=c.NhlStandings82().First(x=>x.Club==h || x.Club==a).Club;
            foreach(int i in new[]{h,a})
            {
                var b=c.Book82(i);b.ChargeTotal=(NhlRules82.Upper(b.Year)+1)*b.ChargeDays;
            }
            int today=c.Day;long fund=c.Fund16.Cash;
            c.Advance();
            var series=c.NhlBracket82(c.SeasonYear).Single(s=>s.Home==h || s.Away==h);
            Assert15(c.Day==today && c.Fund16.Cash==fund && series.NextDay()==today+1 && series.Retried16 && series.Winners.Count==0,"one retry");
            c=Reload15(c,"retry");
            c.Advance();
            series=c.NhlBracket82(c.SeasonYear).Single(s=>s.Home==h || s.Away==h);
            var match=c.MatchesOn(c.Day).Single(g=>g.Home==h && g.Visitors==a);
            var stored=Saves.ReadOfficial41(match.ArchivedSheet);
            Assert15(stored.Forfeit && stored.Score.Sum()==5 && stored.Squad.Count==0 && stored.MatchPoints.Sum()==2 &&
                !series.Retried16 && series.Winners.Single()==better && series.NextDay()==c.Day+2,"bracket advancement");
            Console.WriteLine("PASS 2 denials, one replay, higher seed "+better+" next="+series.NextDay());
        }
    }
}
