using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Globalization;

namespace HockeyOffice
{
    // This witness also compiles in the unchanged Club AI v2 tree.
    internal static class ReplayFinance18
    {
        [STAThread] static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Directory.CreateDirectory("artifacts/finance-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            foreach(string item in args.Skip(1))
            {
                var parts=item.Split(':');
                var c=Saves.Read(Path.Combine(args[0],parts[0]+".xml"));
                if(c.Room!=null || c.Day!=int.Parse(parts[0].Split('-')[1]))throw new InvalidDataException("slot");
                int stop=c.Day+int.Parse(parts[1]);
                if(stop-c.Day>40)throw new InvalidDataException("short replay only");
                int[] clubs=parts.Skip(2).Select(int.Parse).ToArray();
                var watch=new Stopwatch();
                var cpu=TimeSpan.Zero;
                var proc=Process.GetCurrentProcess();
                int start=c.Day;
                Console.WriteLine("START "+item);
                if(parts[0]=="K1-0")Saves.Write(c,Path.Combine(root,"start.xml"));
                while(true)
                {
                    c.Validate65();
                    foreach(int t in clubs)
                    {
                        var a=c.Accounts[t];var b=c.Finance65[t];
                        var q=c.QuoteFund16(t,Career.FundMax16);
                        var v=c.Project65(t,35).Plan;
                        Console.WriteLine($"D {t} {c.Day} {c.Date:yyyy-MM-dd} money {c.Money(t)} late {a.Unpaid73} bank {a.Debt} body {c.FundDebt16(t)} farm {c.Reserved14(t)} payroll {c.AnnualWages(t)} near {v.Low-v.Bids} gap {q.Gap} costs {q.Costs} line {b.Left(a.Trust)} slots {q.Count} allowed {q.Amount} fund {c.Fund16.Free} course {c.Offices62.First(x=>x.Team==t).Course} {q.Denial}");
                        foreach(var e in a.Journal.Where(x=>x.Day==c.Day))
                            Console.WriteLine($"J {t} {c.Day} {e.Description} {e.Net} due {e.Due73} wage {e.Salary}");
                        foreach(var d in c.Transactions41.Where(x=>x.Day==c.Day && (x.Seller==t || x.Buyer==t)))
                            Console.WriteLine($"T {t} {c.Day} {d.Kind} {d.Player} {d.Wage} {d.End} fee {d.Fee}");
                        foreach(var r in c.Fund16.Requests.Where(x=>x.Team==t && (x.Day==c.Day || x.PayDay==c.Day)))
                            Console.WriteLine($"F {t} {c.Day} asked {r.Day} approved {r.Approved} reserved {r.Reserved} issued {r.Issued}");
                    }
                    if(c.Day>=stop)break;
                    var before=proc.TotalProcessorTime;
                    watch.Start();
                    c.Advance();
                    watch.Stop();
                    cpu+=proc.TotalProcessorTime-before;
                }
                if(c.Day!=stop)throw new InvalidDataException("day");
                if(start==0) { Saves.Write(c,Path.Combine(root,"plan.xml")); Console.WriteLine("COPY "+root); }
                Console.WriteLine($"END {start} {stop} wall {watch.ElapsedMilliseconds} cpu {cpu.TotalMilliseconds:F0}");
            }
        }
    }
}
