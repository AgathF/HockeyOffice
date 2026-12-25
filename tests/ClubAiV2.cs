using System;
using System.IO;
using System.Linq;
using System.Globalization;
namespace HockeyOffice
{
    internal static class ClubAiV2
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/club-ai-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            if(args.Length==3 && args[0]=="calendar")
            {
                Career.TestRealDatesV2(args[1],180,205);
                Career.TestRealDatesV2(args[2],207,234);
                return 0;
            }
            if(args.Length==2 && args[0]=="summer")
            {
                Career.TestSummerV2(args[1]);
                return 0;
            }
            int errors=0;
            foreach(string test in args.Length>0?args:new[]{"dates","staff","plan","evidence"})
            {
                try
                {
                    if(test=="dates")Career.TestDatesV2();
                    else if(test=="staff")StaffV2.Run();
                    else if(test=="plan")PlanV2.Run();
                    else if(test=="evidence")EvidenceV2.Run();
                    else if(test=="transition")Career.TestTransitionV2(args.Last());
                    else throw new ArgumentException(test);
                    Console.WriteLine("PASS "+test);
                    if(test=="transition")break;
                }
                catch(Exception e){Console.Error.WriteLine("FAIL "+test+" "+e);errors++;if(test=="transition")break;}
            }
            return errors;
        }
    }

    public partial class Career
    {
        internal static void TestSummerV2(string file)
        {
            // Simulated paperwork for an incumbent. No roster or ledger manipulation.
            var c=Saves.Read(file);
            Check17(c.Room==null && c.Date.Month==7 && c.Date.Day==31,"summer fixture");
            int t=c.Khl7().First(i=>!c.Managed(i) && c.Office62(i).Board17.Closed);
            var p=c.SnapshotFor62(t).Roster.OrderByDescending(x=>x.Overall).First();
            var b=c.Office62(t).Board17;
            int year=b.Year;
            string bet=b.Bet, outcome=b.Outcome;
            var intent=c.Purpose17(t,p,25,4,1,2);
            c.Deal17(new Decision41{Kind="обмен",Id="test-summer",Player=p.Id,Other="outgoing",Buyer=t,Seller=-1,
                Intent17=intent,Plan17="test-course",Role17=1,Wage=25,OtherWage=18,CashBefore=4000000,
                FutureAfter=7000000,PayrollAfter=7000000},p);
            Check17(b.Bet==bet && b.Outcome==outcome && b.Additions.Last().ForYearV2==year+1,"closed plan unchanged");
            var copy=Reload15(c,"summer-eve");
            foreach(var world in new[]{c,copy})
            {
                world.Advance();
                var next=world.Office62(t).Board17;
                var h=next.Additions.Single(x=>x.Deal=="test-summer");
                Check17(next.Year==year+1 && h.RequestV2?.Role==1 && h.Annual==7000000 && h.FutureV2==7000000 &&
                    h.Cost==4000000 && h.Sent=="outgoing" && h.SentWageV2==18 && h.Available==0,"carry actual terms only");
                world.Validate65();
            }
            Check17(Products17(c)==Products17(copy),"same season boundary");
            Console.WriteLine("PASS summer request, return asset and commitments survive new year");
        }

        internal static void TestTransitionV2(string file)
        {
            var c=Saves.Read(file);
            Check17(c.Room==null && c.Day==120,"regular season sample");
            Check17(c.Offices62.All(a=>a.Board17==null || a.Board17.ResultsV2.Count==0 &&
                a.Board17.Additions.All(h=>h.RequestV2==null)),"no invented past");
            var age=c.Offices62.Where(a=>a.Board17!=null).ToDictionary(a=>a.Team,a=>a.Board17.Fixed);
            for(int i=0;i<2;i++)c.Advance();
            var copy=Reload15(c,"regular-v2");
            c.Advance();copy.Advance();
            string stamp(Career world)=>string.Join("|",world.Offices62.OrderBy(a=>a.Team).Select(a=>
                a.Team+"/"+a.Board17?.IceV2+"/"+a.Board17?.DueGames+"/"+a.Board17?.AgeIceV2+"/"+a.History17.Count+
                "/"+world.Accounts[a.Team].Journal.Count+"/"+world.HeadName(a.Team)+"/"+a.Board17?.Decision));
            Check17(Products17(c)==Products17(copy) && stamp(c)==stamp(copy) &&
                age.All(x=>c.Office62(x.Key).Board17.Fixed==x.Value),"real continuation");
            int count(int[] teams)=>teams.Sum(t=>c.Office62(t).Board17?.ResultsV2.Count??0);
            Check17(count(c.Khl7())>0 && count(c.Vhl7())>0,"recorded official games");
            Console.WriteLine("K1 120-123 observed sides: KHL "+count(c.Khl7())+", VHL "+count(c.Vhl7()));
        }
    }
}
