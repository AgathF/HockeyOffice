using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Diagnostics;
namespace HockeyOffice
{
    internal static class StopsV2
    {
        static void Require(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
        static string Stamp(Career c)
        {
            return c.Day+"|"+c.Transactions41.Count+"|"+string.Join(",",c.Playing16.Select(t=>c.Money(t)))+
                "|"+string.Join(",",c.Players.OrderBy(p=>p.Id,StringComparer.Ordinal).Select(p=>p.Id+"/"+p.Team+"/"+p.ListedUntil42+
                    "/"+p.ContractEnd41+"/"+p.Wage+"/"+p.NextTerm41))+
                "|"+string.Join(",",c.Offices62.OrderBy(a=>a.Team).Select(a=>a.Team+"/"+a.Board17?.DueGames+
                    "/"+a.Board17?.ReviewDue+"/"+a.Board17?.Decision+"/"+a.Board17?.Sequence+"/"+c.Accounts[a.Team].Journal.Count))+
                "|"+string.Join(",",c.StaffDeals.OrderBy(d=>d.Name,StringComparer.Ordinal).Select(d=>d.Club+"/"+d.Name+"/"+d.Role+"/"+d.Salary+"/"+d.Until));
        }
        static void Listing()
        {
            var c=Career.NewOffice31(0,42191,true,false);
            var field=c.FieldFor7();
            var p=c.Players.First(x=>x.Team==1 && !x.Retired && !x.InSystem && !x.Relief);
            var q=c.Players.First(x=>x.Team==2 && !x.Retired && !x.InSystem && !x.Relief);
            var s=c.SnapshotFor62(1);
            p.ListedBy42=1;p.ListedUntil42=c.Day+28;
            q.ListedBy42=2;q.ListedUntil42=c.Day+28;
            Require(c.ListedByAi62(p) && c.ListedByAi62(q),"active");
            long cash=c.Money(1);
            int end=p.ContractEnd41, count=c.Transactions41.Count;
            var old=field.K;
            field.K=old.Except(new[]{1}).ToArray();
            field.Paused16=new[]{1};
            var stale=new Move62{Add=p,Give=q};
            Require(!c.ListedByAi62(p) && !c.Execute62(2,stale) && !c.Execute62(1,new Move62{Add=q}) &&
                c.Choose62(s).Add==null && c.ListAsset62(s)==null,"stale seller/buyer");
            // The same source must also compile against the earlier RC17 for "before".
            var close=typeof(Career).GetMethod("ClosePausedAdsV2",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            Require(close!=null,"missing cleanup");
            close.Invoke(c,null);close.Invoke(c,null);
            Require(c.ListedByAi62(q) && p.ListedUntil42==0 && p.Team==1 && p.ContractEnd41==end &&
                cash==c.Money(1) && count==c.Transactions41.Count,"preserve");
            field.K=old;field.Paused16=new int[0];
            Require(!c.ListedByAi62(p),"no resurrection");
            p.ListedUntil42=c.Day+28;
            Require(c.ListedByAi62(p) && c.SnapshotFor62(1).Team==1,"reopened");
            Console.WriteLine("PASS active, suspension, stale exchange, no resurrection, fresh ad");
        }
        [STAThread] static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var dir=Directory.CreateDirectory("artifacts/stop-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            if(args.Length==0){Listing();return;}
            var c=Saves.Read(args[0]);
            int until=int.Parse(args[1]);
            bool baseline=args[2]=="before";
            Require(c.Day<until && until-c.Day<=4 && c.Room==null,"input");
            int start=c.Day;
            var timer=Stopwatch.StartNew();
            for(int i=start+1;i<=until+(baseline?0:3);i++)
            {
                try{c.Advance();}
                catch(InvalidOperationException ex) when(baseline && i==until && ex.StackTrace.Contains("SnapshotFor62") && ex.StackTrace.Contains("Choose62"))
                {
                    Console.WriteLine("BASE confirmed "+start+" -> "+i+" "+c.Date.ToShortDateString()+" SnapshotFor62 / Choose62");
                    return;
                }
                Require(c.Day==i,"day");
                c.Validate65();
                if(!baseline)
                    Require(!c.Players.Any(p=>p.Team>=0 && c.Suspended16(p.Team) && p.ListedUntil42>c.Day && p.ListedBy42==p.Team),"paused seller");
            }
            Require(!baseline,"missing baseline failure");
            var file=Path.Combine(dir,"after.xml");
            Saves.Write(c,file);
            var loaded=Saves.Read(file);
            Require(Stamp(c)==Stamp(loaded),"load");
            c.Advance();loaded.Advance();
            c.Validate65();loaded.Validate65();
            Require(Stamp(c)==Stamp(loaded),"continuation");
            Console.WriteLine("PASS "+args[2]+" "+start+" -> "+c.Day+" paused "+c.FieldFor7().Paused16.Length+" saved/repeated "+timer.ElapsedMilliseconds+"ms");
        }
    }
}
