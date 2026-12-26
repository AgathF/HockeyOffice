using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
#if PERF_CONTROL20
    // Cross-check only. Use the actual RC20 function on every possible start day
    // in the season, even if a club does not currently have an active restriction.
    public partial class Career
    {
        internal IEnumerable<long> SpentByDate1()
        {
            foreach(int t in Offices7.Where(i=>i<Nhl82.First))
            {
                var previous=Finance65[t].Control;
                try
                {
                    var test=new Control20{Year=SeasonYear,Phase=Phase20.Workout};
                    Finance65[t].Control=test;
                    for(int d=August(SeasonYear);d<=Day;d++)
                    {
                        test.Since=d;
                        yield return Spent20(t);
                    }
                }
                finally { Finance65[t].Control=previous; }
            }
        }
    }
#endif
    internal static partial class PerfStudy1
    {
#if PERF_CONTROL20
        static void Sanitation(Career c)
        {
            var before=c.SpentByDate1().ToArray();
            FoldStock(c);
            string path=Path.Combine(home,"control20.xml");
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            Check(c,copy);
            if(!before.SequenceEqual(copy.SpentByDate1()))throw new InvalidDataException("spent after roll-up");
            copy.Validate65();
            Metric("spentDates",before.Length,"count");
            Metric("spentNonzero",before.Count(x=>x!=0),"count");
            Metric("equalSpent",1,"bool");
        }
#endif
        static int RecentStart(Career c) =>
            (new DateTime(c.Date.Year,c.Date.Month,1).AddMonths(-1)-Fixture.Start).Days;

        // Disjoint diagnostic labels. A match can include many revenue and cost fields.
        static string Kind(ClubEntry e)
        {
            if(e.Detail6?.StockPaid>0)return "stock";
            if(e.Detail6?.Web==true)return "web";
            if(e.Capacity>0)return "gate";
            if(e.Trace65?.Source=="farm" || e.Trace65?.Source=="farmAid")return "affiliate";
            if(e.Salary!=0 || e.Due73!=0 || e.Trace65?.Source=="pay")return "pay";
            if(e.Insurance!=0 || e.Trace65?.Source=="charge")return "insurance";
            if(e.Signing!=0 || e.Bonus!=0)return "bonus";
            if(e.StaffCost!=0)return "staff";
            if(e.Travel!=0 || e.Lodging!=0 || e.Camp!=0)return "travel";
            if(e.Investment!=0)return "investment";
            if(e.FundFlow16!=0 || e.Interest!=0 || e.DebtFlow!=0)return "fundDebt";
            if(e.Rescue73!=0 || e.Founder!=0 || e.Region!=0 || e.League!=0)return "support";
            if(e.Operations!=0 || e.Rent!=0 || e.Settlement!=0)return "operations";
            if(e.Partners!=0 || e.Detail6?.Campaign==true)return "ad";
            if(e.Passes!=0 || e.Events!=0)return "eventsPasses";
            if(e.Other!=0)return "otherFlow";
            return "remaining";
        }

        static void Kinds(Career c)
        {
            var rows=c.Accounts.SelectMany(a=>a.Journal).ToArray();
            if(rows.Length!=c.Offices7.Sum(t=>c.Accounts[t].Journal.Count))throw new InvalidDataException();
            foreach(var group in rows.GroupBy(Kind).OrderByDescending(g=>g.Count()))
                Metric("kind."+group.Key,group.Count(),"count");
            Metric("stockRecent",rows.Count(e=>e.Detail6?.StockPaid>0 && e.Day>=RecentStart(c)),"count");
            Metric("stockClubs",c.Offices7.Count(t=>c.Accounts[t].Journal.Any(e=>e.Detail6?.StockPaid>0)),"count");
            Metric("vhlForfeit",c.VhlGames.Count(g=>g.Forfeit24),"count");
            Metric("vhlMissingNormal",c.VhlGames.Count(g=>!g.Forfeit24 && string.IsNullOrEmpty(g.Sheet24)),"count");
        }

        // Exact daily cash and the inputs of all Summary6 periods, regardless of the window.
        static IEnumerable<long> Totals(IEnumerable<ClubEntry> entries,bool years=false)
        {
            foreach(var day in entries.GroupBy(x=>years?x.Trace65.Year:x.Day).OrderBy(g=>g.Key))
            {
                var s=new Summary6();
                foreach(var e in day) s.Add(e);
                yield return day.Key;
                yield return s.ClubFlow;
                yield return s.In;
                yield return s.Out;
                yield return s.Games;
                yield return s.Crowd;
                foreach(var row in s.Rows)
                {
                    yield return row.Revenue;
                    yield return row.Cost;
                    yield return row.Paid;
                }
            }
        }

        // Synthetic roll-up, only for this known RC19 class of settled stock transactions.
        // Leave the serial and retail state alone. No aggregation of linked claims or bills.
        static void FoldStock(Career c)
        {
            int from=RecentStart(c);
            const string label="Склад · итог за день";
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                var before=a.Journal;
                var sums=new Dictionary<int,ClubEntry>();
                var after=new List<ClubEntry>();
                foreach(var e in before)
                {
                    if(e.Day>=from || !(e.Detail6?.StockPaid>0) || e.Description==label)
                    {
                        after.Add(e);
                        continue;
                    }
                    var b=e.Trace65;
                    if(!e.Description.StartsWith("Склад · ",StringComparison.Ordinal) ||
                        e.Net!=-e.Costs || e.Detail6.StockPaid!=e.Costs ||
                        b.Source!=e.Description || b.To!=e.Description || b.Paid!=b.Value ||
                        b.Due!=e.Day || b.LastPayment!=e.Day || b.Accrued!=e.Day ||
                        b.From!=c.Finance65[t].Club)
                        throw new InvalidDataException("unexpected purchase");
                    if(!sums.TryGetValue(e.Day,out var x))
                    {
                        string id="study-stock-"+t+"-"+e.Day;
                        x=new ClubEntry{Day=e.Day,Description=label,Detail6=new Receipt6(),
                            Trace65=new Bill65{Id=id,Contract=id,Source=label,From=b.From,To=label,
                                Currency=b.Currency,Year=b.Year,Accrued=e.Day,Due=e.Day,LastPayment=e.Day}};
                        after.Add(x);
                        sums.Add(e.Day,x);
                    }
                    x.Detail6.StockPaid=x.Costs=checked(x.Costs+e.Costs);
                    x.Trace65.Paid=x.Trace65.Value=-x.Costs;
                }
                if(!Totals(before).SequenceEqual(Totals(after)))
                    throw new InvalidDataException("daily accounting mismatch");
                a.Journal=after;
            }
            c.Validate65();
        }

        static void StockOnly(Career c,string path)
        {
            FoldStock(c);
            Saves.Write(c,path);
            var copy=Saves.Read(path);
            Check(c,copy);
            ReportRetention("daily",copy);
            Metric("daily.size",new FileInfo(path).Length,"bytes");
            // Bound for replacing daily summaries older than the preceding season by
            // one per year. Use the first date as a marker in this in-memory test only.
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                var sums=new Dictionary<int,ClubEntry>();
                var rows=new List<ClubEntry>();
                foreach(var e in a.Journal)
                {
                    if(e.Day>=Career.August(c.SeasonYear-1) || !(e.Detail6?.StockPaid>0))
                    {
                        rows.Add(e);
                        continue;
                    }
                    var b=e.Trace65;
                    if(!sums.TryGetValue(b.Year,out var x))
                    {
                        const string label="Склад · итог за сезон";
                        string id="study-year-"+t+"-"+b.Year;
                        x=new ClubEntry{Day=e.Day,Description=label,Detail6=new Receipt6(),
                            Trace65=new Bill65{Id=id,Contract=id,Source=label,From=b.From,To=label,
                                Currency=b.Currency,Year=b.Year,Accrued=e.Day,Due=e.Day,LastPayment=e.Day}};
                        rows.Add(x);
                        sums.Add(b.Year,x);
                    }
                    x.Detail6.StockPaid=x.Costs=checked(x.Costs+e.Costs);
                    x.Trace65.Paid=x.Trace65.Value=-x.Costs;
                }
                if(!Totals(a.Journal,true).SequenceEqual(Totals(rows,true)))
                    throw new InvalidDataException("annual accounting mismatch");
                a.Journal=rows;
            }
            c.Validate65();
            MeasureRetention("historicSeasons",c);
            Console.Error.WriteLine(path);
        }

        // Count actual results including technical outcomes. Always protect today's sheets
        // until the end-of-day consumers have finished. The history is append-only here.
        static void TrimSheets(Career c,bool season)
        {
            var counts=new Dictionary<int,int>();
            bool InLast(int team)
            {
                counts.TryGetValue(team,out int n);
                counts[team]=n+1;
                return n<Career.ReplayDepth;
            }
            for(int i=c.VhlGames.Count-1;i>=0;i--)
            {
                var g=c.VhlGames[i];
                if((InLast(g.Home) | InLast(g.Away)) || g.Day>=c.Day || season && g.Year==c.SeasonYear)continue;
                g.Sheet24=null;
            }
            counts.Clear();
            for(int i=c.JuniorGames41.Count-1;i>=0;i--)
            {
                var g=c.JuniorGames41[i];
                if((InLast(g.Home) | InLast(g.Away)) || g.Day>=c.Day || season && g.Year==c.SeasonYear)continue;
                g.Sheet82=null;
            }
        }

        static void Reduce(Career c)
        {
            FoldStock(c);
            TrimSheets(c,false);
        }

        static void ReportRetention(string key,Career c)
        {
            Metric(key+".rows",c.Offices7.Sum(t=>c.Accounts[t].Journal.Count),"count");
            Metric(key+".stock",c.Offices7.Sum(t=>c.Accounts[t].Journal.Count(e=>e.Detail6?.StockPaid>0)),"count");
            Metric(key+".vhl",c.VhlGames.Count(g=>!string.IsNullOrEmpty(g.Sheet24)),"count");
            Metric(key+".mhl",c.JuniorGames41.Count(g=>!string.IsNullOrEmpty(g.Sheet82)),"count");
            Metric(key+".vhlGames",c.VhlGames.Count,"count");
            Metric(key+".mhlGames",c.JuniorGames41.Count,"count");
        }

        static void MeasureRetention(string key,Career c)
        {
            ReportRetention(key,c);
            using(var buf=new MemoryStream())
            {
                Saves.WriteTrial1(c,buf,null,null);
                Metric(key+".size",buf.Length,"bytes");
            }
        }

        static void Retention(Career c,int n)
        {
            if(!c.Active65)throw new InvalidDataException("expected RC19 finance");
            var all=c.Accounts.Select(a=>a.Journal).ToArray();
            void Restore()
            {
                foreach(int t in c.Offices7)c.Accounts[t].Journal=all[t];
            }
            // Bounds only. Incomplete journals never leave this process.
            void Window(string key,int from)
            {
                foreach(int t in c.Offices7)c.Accounts[t].Journal=all[t].Where(x=>x.Day>=from).ToList();
                bool invalid=false;
                try { c.Validate65(); }
                catch(InvalidDataException) { invalid=true; }
                Metric(key+".invalid",invalid?1:0,"bool");
                MeasureRetention(key,c);
                Restore();
            }
            MeasureRetention("full",c);
            Window("months",RecentStart(c));
            Window("year",(new DateTime(c.Date.Year,1,1)-Fixture.Start).Days);
            Window("season",Career.August(c.SeasonYear));
            Window("trailing",c.Day-364);
            Window("twoSeasons",Career.August(c.SeasonYear-1));
            FoldStock(c);
            MeasureRetention("stock",c);
            Restore();
            TrimSheets(c,true);
            MeasureRetention("seasonPlusFive",c);
            TrimSheets(c,false);
            MeasureRetention("five",c);
            Time("fold",()=>FoldStock(c));
            MeasureRetention("both",c);
            for(trial=1;trial<=n;trial++)
            {
                string path=Path.Combine(home,"combined"+trial+".xml");
                Time("combinedWrite",()=>Saves.Write(c,path));
                Metric("combinedFile",new FileInfo(path).Length,"bytes");
                Career copy=null;
                Time("combinedRead",()=>copy=Saves.Read(path));
                Check(c,copy);
                foreach(int t in c.Offices7)
                    if(!Totals(all[t]).SequenceEqual(Totals(copy.Accounts[t].Journal)))
                        throw new InvalidDataException("reloaded totals mismatch");
                copy.Validate65();
            }
            Metric("roundtrip",1,"bool");
            if(n>0) Console.Error.WriteLine(Path.Combine(home,"combined1.xml"));
        }
    }
}
