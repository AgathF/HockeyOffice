using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Diagnostics;
namespace HockeyOffice
{
    // One binary per version. Measure only ordinary Advance calls, without UI, file IO or reporting.
    internal static class ClubControlV2
    {
        [STAThread] static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/control-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            if(args.Length==1 && args[0]=="cases")
            {
                Career.MarketTest17();
                Career.StaffTest17();
                Career.FlowTest17();
                Career.SeasonTest17();
                Career.MoneyTest17();
                Console.WriteLine("PASS 5 controls");
                return;
            }
            var c=args.Length==0?Career.NewOffice31(0,42191,true,false):Saves.Read(args[0]);
            int from=c.Day, first=c.Transactions41.Count, days=args.Length>1?int.Parse(args[1]):7;
            var process=Process.GetCurrentProcess();
            var cpu=process.TotalProcessorTime;
            var watch=Stopwatch.StartNew();
            for(int i=0;i<days;i++) c.Advance();
            watch.Stop();
            var used=process.TotalProcessorTime-cpu;
            if(c.Room!=null || c.Day!=from+days)throw new InvalidDataException("control range");
            c.Validate65();
            Console.WriteLine("Advance "+from+" -> "+c.Day+" ms/day "+(watch.Elapsed.TotalMilliseconds/days).ToString("F2")+
                " CPU ms/day "+(used.TotalMilliseconds/days).ToString("F2")+" offers "+c.AgentOffers.Count);
            foreach(var d in c.Transactions41.Skip(first).Where(d=>d.Buyer>=1 && d.Buyer<=21))
                Console.WriteLine("deal "+d.Day+" "+Hockey.Clubs[d.Buyer]+" "+d.Kind+" "+d.Player+" / "+d.Other+" fee "+d.Fee+" wage "+d.Wage);
            foreach(var a in c.Offices62.Where(a=>a.Team>=1 && a.Team<=21).OrderBy(a=>a.Team))
                Console.WriteLine("office "+a.Team+" "+a.Course+" "+c.Money(a.Team)+" "+a.Board17.Sequence+" "+a.Board17.Decision);
            Console.WriteLine("PASS "+days+" days");
        }
    }
}
