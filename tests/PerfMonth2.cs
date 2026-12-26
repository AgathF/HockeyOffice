using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // RC20 experiment only. Call the actual control rule for every possible start in
    // this season. Never serialize the substituted case or run the simulator with it.
    public partial class Career
    {
        internal IEnumerable<long> SpendProbe2()
        {
            foreach(int t in Offices7.Where(i=>i<Nhl82.First))
            {
                var old=Finance65[t].Control;
                try
                {
                    var probe=new Control20{Year=SeasonYear,Phase=Phase20.Workout};
                    Finance65[t].Control=probe;
                    for(int d=August(SeasonYear);d<=Day;d++)
                    {
                        probe.Since=d;
                        yield return Spent20(t);
                    }
                }
                finally { Finance65[t].Control=old; }
            }
        }
    }

    internal static partial class PerfStudy1
    {
        // Quantities in ClubEntry units. Missing plan and a confirmed zero are distinct.
        internal sealed class Budget2
        {
            internal long Paid, Out;
            internal long? Plan;
            internal long? Delta=>Plan.HasValue ? checked(Paid-Plan.Value) : (long?)null;
            internal decimal? Use=>Plan>0 ? 100m*Paid/Plan.Value : (decimal?)null;
            internal decimal? Share=>Out>0 ? 100m*Paid/Out : (decimal?)null;
        }

        static void BudgetChecks2()
        {
            var a=new Budget2{Paid=110,Out=440};
            if(a.Use!=null || a.Delta!=null || a.Share!=25m)throw new InvalidDataException("missing plan");
            a.Plan=0;
            if(a.Use!=null || a.Delta!=110)throw new InvalidDataException("zero plan");
            a.Plan=100;
            if(a.Use!=110m || a.Delta!=10)throw new InvalidDataException("overrun");
            a.Paid=0;a.Out=0;
            if(a.Use!=0 || a.Share!=null || a.Delta!=-100)throw new InvalidDataException("empty month");
            a.Plan=300;a.Paid=90;
            if(a.Use!=30m || 100m*(a.Paid+110)/(a.Plan+100)!=50m)throw new InvalidDataException("weighted");
        }

        static DateTime MonthStart2(Career c)=>new DateTime(c.Date.Year,c.Date.Month,1);
        static int Key2(DateTime date)=>100*date.Year+date.Month;
        static int Index2(DateTime date)=>12*date.Year+date.Month-1;
        static bool Stock2(ClubEntry e)=>e.Detail6?.StockPaid>0;
        static IEnumerable<Item6> Items2(Career c)=>c.Offices7.SelectMany(t=>c.Accounts[t].Retail6.Items);

        static Budget2[] Window2(Career c,int t)
        {
            // In legacy snapshots a fixed purchase budget is unknown. A month prior
            // to the start of accounting is absent, even if its numerical sum is zero.
            int first=Index2(c.Date)-11;
            int open=Index2(Fixture.Start.AddDays(Math.Max(c.Accounts[t].Opened,c.Accounts[t].Retail6.Since)));
            var months=new Summary6[12];
            for(int i=0;i<12;i++)if(first+i>=open)months[i]=new Summary6();
            foreach(var e in c.Accounts[t].Journal)
            {
                int i=Index2(Fixture.Start.AddDays(e.Day))-first;
                if(i>=0 && i<12)months[i]?.Add(e);
            }
            return months.Select(x=>x==null?null:new Budget2{Paid=x.Rows[7].Paid,Out=x.Out}).ToArray();
        }

        // Stable comparisons of financial columns, including cash, all Summary6 rows,
        // retail counters and this season's product statistics. No external output.
        static IEnumerable<long> Snapshot2(Career c)
        {
            int kept=Key2(MonthStart2(c).AddMonths(-11));
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                yield return t;
                yield return c.Money(t);
                yield return c.Finance65[t].Serial;
                foreach(var v in Totals(a.Journal,true))yield return v;
                foreach(var m in Window2(c,t))
                {
                    yield return m?.Paid??-1;
                    yield return m?.Out??-1;
                }
                foreach(var item in a.Retail6.Items)
                {
                    yield return item.Stock;
                    yield return item.Ordered;
                    yield return item.Sold;
                    foreach(var x in item.Months.Where(y=>y.Key>=kept))
                    {
                        yield return x.Key; yield return x.Bought;
                        yield return x.Arena; yield return x.Online;
                        yield return x.LostGate; yield return x.LostWeb;
                        yield return x.SalesGate; yield return x.SalesWeb;
                    }
                }
            }
        }

        static long[] Reports2(Career c)
        {
            var values=new List<long>();
            int prev=Career.August(c.SeasonYear-1);
            int end=Math.Min(Career.August(c.SeasonYear),(c.Date.AddYears(-1)-Fixture.Start).Days+1);
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                values.Add(a.Journal.Where(e=>e.Day>=Math.Max(0,c.Day-364) && e.Day<=c.Day)
                    .Sum(e=>e.Net-e.DebtFlow+e.Investment-e.Other));
                values.Add(c.SummaryAt6(t,Math.Max(0,c.Day-29),c.Day+1).Rows[7].Paid);
                values.Add(c.SummaryAt6(t,Math.Max(0,c.Day-29)-30,Math.Max(0,c.Day-29)).Rows[7].Paid);
                values.Add(c.SummaryAt6(t,prev,end).Rows[7].Paid);
            }
            return values.ToArray();
        }

        enum Rule2 { Month, RollingMonths, Exact }
        // Diagnostic materialization in the old XML schema. In the product the aggregate
        // belongs to a period, not to an individual supplier or a made-up payment date.
        static void Fold2(Career c,Rule2 rule)
        {
            var now=MonthStart2(c);
            int exactFrom=(now.AddYears(-1)-Fixture.Start).Days;
            int annualBefore=Career.August(c.SeasonYear-1);
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                var next=new List<ClubEntry>();
                var map=new Dictionary<string,ClubEntry>();
                foreach(var e in a.Journal)
                {
                    if(!Stock2(e)){next.Add(e);continue;}
                    var b=e.Trace65;
                    if(!e.Description.StartsWith("Склад · ",StringComparison.Ordinal) ||
                        e.Net!=-e.Costs || e.Detail6.StockPaid!=e.Costs || b.Source!=e.Description ||
                        b.To!=e.Description || b.Paid!=b.Value || b.Paid!=e.Net || b.Accrued!=e.Day ||
                        b.Due!=e.Day || b.LastPayment!=e.Day || b.From!=c.Finance65[t].Club)
                        throw new InvalidDataException("mixed or linked stock entry");
                    bool daily=rule==Rule2.Exact && e.Day>=exactFrom;
                    bool season=rule!=Rule2.Month && e.Day<annualBefore;
                    string key=daily?"d"+e.Day:season?"y"+b.Year:"m"+Market6.Key(e.Day);
                    if(!map.TryGetValue(key,out var line))
                    {
                        string id="study2-"+t+"-"+key;
                        string label="Склад · итог за "+(daily?"день":season?"сезон":"месяц");
                        line=new ClubEntry{Day=e.Day,Description=label,Detail6=new Receipt6(),
                            Trace65=new Bill65{Id=id,Contract=id,Source=label,From=b.From,To=label,Currency=b.Currency,
                                Year=b.Year,Accrued=e.Day,Due=e.Day,LastPayment=e.Day}};
                        map.Add(key,line);
                        next.Add(line);
                    }
                    if(line.Trace65.Currency!=b.Currency || line.Trace65.Year!=b.Year)
                        throw new InvalidDataException("mixed periods");
                    line.Detail6.StockPaid=line.Costs=checked(line.Costs+e.Costs);
                    line.Trace65.Paid=line.Trace65.Value=-line.Costs;
                }
                a.Journal=next;
            }
            c.Validate65();
        }

        static void RemoveOldMonths2(Career c)
        {
            int cutoff=Key2(MonthStart2(c).AddMonths(-11));
            if(cutoff>c.SeasonYear*100+8)throw new InvalidDataException("missing part of product season");
            foreach(var item in Items2(c))item.Months.RemoveAll(m=>m.Key<cutoff);
        }
        static void Compact2(Career c)
        {
            Fold2(c,Rule2.Exact);
            RemoveOldMonths2(c);
        }

        static int Differences2(long[] a,long[] b)
        {
            if(a.Length!=b.Length)throw new InvalidDataException("different sample");
            return a.Where((n,i)=>n!=b[i]).Count();
        }

        static void MonthStudy2(Career c,string path)
        {
            BudgetChecks2();
            var before=Snapshot2(c).ToArray();
            var spent=c.SpendProbe2().ToArray();
            var reports=Reports2(c);
            var original=c.Accounts.Select(a=>a.Journal).ToArray();
            var products=Items2(c).ToArray();
            var known=c.Offices7.SelectMany(t=>Window2(c,t)).Where(m=>m!=null).ToArray();
            Metric("windows",known.Length,"count");
            Metric("nonzero",known.Count(m=>m.Paid>0),"count");
            Metric("products",products.Length,"count");
            Metric("productMonths",products.Sum(x=>x.Months.Count),"count");
            Metric("stock.original",original.Sum(list=>list.Count(Stock2)),"count");
            Metric("spent.checks",spent.Length,"count");
            Metric("reports.checks",reports.Length,"count");
            foreach(Rule2 rule in Enum.GetValues(typeof(Rule2)))
            {
                foreach(int t in c.Offices7)c.Accounts[t].Journal=original[t];
                string name=rule.ToString();
                Fold2(c,rule);
                if(!before.SequenceEqual(Snapshot2(c)))throw new InvalidDataException("monthly totals");
                MeasureRetention(name,c);
                int errors=Differences2(spent,c.SpendProbe2().ToArray());
                var now=Reports2(c);
                int changed=Differences2(reports,now);
                Metric(name+".spentErrors",errors,"count");
                Metric(name+".reportErrors",changed,"count");
                for(int j=0;j<4;j++)Metric(name+".window"+j,reports.Where((v,i)=>i%4==j && v!=now[i]).Count(),"count");
                if(rule==Rule2.Exact && errors+changed!=0)throw new InvalidDataException("exact windows");
            }
            RemoveOldMonths2(c);
            Metric("productMonths.kept",products.Sum(x=>x.Months.Count),"count");
            Compact2(c); // Reapplying at the same date must be harmless.
            Saves.Write(c,path);
            Metric("final.size",new FileInfo(path).Length,"bytes");
            ReportRetention("final",c);
            var copy=Saves.Read(path);
            Check(c,copy);
            if(!before.SequenceEqual(Snapshot2(copy)) || !spent.SequenceEqual(copy.SpendProbe2()) ||
                !reports.SequenceEqual(Reports2(copy)))throw new InvalidDataException("monthly roundtrip");
            copy.Validate65();
            Metric("verified",1,"bool");
            Console.Error.WriteLine(path);
        }

        static void MonthSize2(Career c)
        {
            Compact2(c);
            long boxes=PackRows("vhl",c.VhlGames.Select(g=>g.Sheet24).ToArray())+
                PackRows("mhl",c.JuniorGames41.Select(g=>g.Sheet82).ToArray());
            foreach(var g in c.VhlGames)g.Sheet24=null;
            foreach(var g in c.JuniorGames41)g.Sheet82=null;
            using(var buf=new MemoryStream())
            using(var ledger=new MemoryStream())
            {
                Saves.WriteTrial1(c,buf,ledger,new List<byte[]>());
                var copy=Saves.ReadTrial1(buf,ledger);
                copy.Validate65();
                if(!Snapshot2(c).SequenceEqual(Snapshot2(copy)))throw new InvalidDataException("packed totals");
                Metric("boxLedger2",buf.Length+ledger.Length+boxes,"bytes");
                Metric("ledger2",ledger.Length,"bytes");
            }
        }
    }
}
