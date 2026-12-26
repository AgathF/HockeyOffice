using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    // One process per sample. No personal profiles or network calls.
    internal static partial class PerfStudy1
    {
        static string home;
        static readonly Process Self = Process.GetCurrentProcess();
        static int trial;
        internal static void Metric(string key, double value, string unit="ms")
        {
            Console.WriteLine("{0},{1},{2:0.###},{3}",trial,key,value,unit);
        }

        static void Footprint(string key)
        {
            long managed=GC.GetTotalMemory(true);
            Self.Refresh();
            Metric(key+".live",managed,"bytes");
            Metric(key+".working",Self.WorkingSet64,"bytes");
            Metric(key+".private",Self.PrivateMemorySize64,"bytes");
            Metric(key+".peakWorking",Self.PeakWorkingSet64,"bytes");
        }

        internal static void Time(string key, Action action)
        {
            int g0=GC.CollectionCount(0), g1=GC.CollectionCount(1), g2=GC.CollectionCount(2);
            long allocated=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            action();
            double elapsed=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
            Metric(key,elapsed);
            Metric(key+".allocated",bytes,"bytes");
            Metric(key+".gen0",GC.CollectionCount(0)-g0,"count");
            Metric(key+".gen1",GC.CollectionCount(1)-g1,"count");
            Metric(key+".gen2",GC.CollectionCount(2)-g2,"count");
            Dump(key);
        }

        // Timers are inserted only into an optional diagnostic build. Single synchronous caller.
        sealed class Stat { public long Calls, Ticks, Own; }
        static readonly Dictionary<string,Stat> stats=new Dictionary<string,Stat>();
        static long nested;
        internal struct Span : IDisposable
        {
            readonly Stat stat;
            readonly long start, parent;
            public Span(string method)
            {
                if(!stats.TryGetValue(method,out stat)) stats[method]=stat=new Stat();
                parent=nested;
                nested=0;
                start=Stopwatch.GetTimestamp();
            }
            public void Dispose()
            {
                long t=Stopwatch.GetTimestamp()-start;
                stat.Calls++;
                stat.Ticks+=t;
                stat.Own+=t-nested;
                nested=parent+t;
            }
        }
        static void Dump(string prefix)
        {
            foreach(var pair in stats.OrderByDescending(x=>x.Value.Ticks))
            {
                string key=prefix+"/"+pair.Key;
                Metric(key,pair.Value.Ticks*1000.0/Stopwatch.Frequency);
                Metric(key+".own",pair.Value.Own*1000.0/Stopwatch.Frequency);
                Metric(key+".calls",pair.Value.Calls,"count");
            }
            stats.Clear();
            nested=0;
        }

        static void Count(Career c)
        {
            if(c.Room!=null) throw new InvalidDataException("solo fixtures only");
            Metric("day",c.Day,"day");
            Metric("players",c.Players.Count,"count");
            Metric("unsigned",c.Players.Count(p=>p.Team<0 && !p.Retired),"count");
            Metric("games",c.Games.Count,"count");
            Metric("sheets",c.OfficialSheets.Count,"count");
            Metric("entries",c.Offices7.Sum(t=>c.Accounts[t].Journal.Count),"count");
            Metric("sight",c.People84().Distinct().Sum(p=>p.Sights9?.Count??0),"count");
            Metric("reports",c.AiScouts36.Sum(d=>d.Reports.Count),"count");
            Metric("decisions",c.Transactions41.Count,"count");
        }

        static void Check(Career a, Career b, bool differentHistory=false)
        {
            if (a.Day!=b.Day || a.Club!=b.Club || a.Games.Count!=b.Games.Count ||
                a.OfficialSheets.Count!=b.OfficialSheets.Count || a.Players.Count!=b.Players.Count ||
                a.Offices7.Any(t=>a.Money(t)!=b.Money(t) ||
                    !differentHistory && a.Accounts[t].Journal.Count!=b.Accounts[t].Journal.Count))
                throw new InvalidDataException("round trip");
        }

        static void LoadCopy(string path, Career c)
        {
            Career next=null;
            Time("read",()=>next=Saves.Read(path));
            Check(c,next);
        }

        static void Run(string mode, string input, int n,string next)
        {
            string path=Path.Combine(home,"control.xml");
            if (mode=="prepare")
            {
                var game=input=="new"?Career.NewOffice31(0,5126,solo73:true):Saves.Read(input);
                if(game.Room!=null) throw new InvalidDataException("solo only");
                game.DelegateDepth=true;
                Saves.Write(game,path);
                Check(game,Saves.Read(path));
                Console.WriteLine(path);
                return;
            }
            if (mode=="layout") { Layout(input); return; }
            Console.WriteLine("trial,metric,value,unit");
            Footprint("base");
            if(mode=="ui")
            {
                System.Windows.Forms.Application.EnableVisualStyles();
                string other=Path.Combine(home,"other.xml");
                File.Copy(input,path);
                File.Copy(input,other);
                Office office=null;
                Time("startup",()=>office=new Office(t=>t==0?path:Path.Combine(home,t+".xml")));
                using(office)
                {
                    Footprint("office");
                    office.ProbeMarket1();
                    for(trial=1;trial<=n;trial++)
                    {
                        Time("resume",()=>office.ResumeSlot(trial%2==1?other:path,true));
                        Footprint("switched");
                    }
                    trial=0;
                    office.ProbeDay1();
                    Footprint("dayEnd");
                }
                return;
            }
            Career c=null;
#if PERF_INDEX1
            FullHistory21=mode=="pair21";
#endif
            Time("first",()=>c=Saves.Read(input));
            Count(c);
            Metric("slot",new FileInfo(input).Length,"bytes");
            Footprint("loaded");
#if PERF_CONTROL20
            if(mode=="control20") { Sanitation(c); return; }
#else
            if(mode=="month2") { MonthStudy2(c,path); return; }
            if(mode=="monthSize2") { MonthSize2(c); return; }
#endif
#if PERF_INDEX1
            if(mode=="pair21") { FullHistory21=false;ComparePasses(c,input,n,false,combined:true);return; }
            if(mode=="monthPair2") { ComparePasses(c,input,n,false,true,Compact2); return; }
            if(mode=="pair" || mode=="reverse") { ComparePasses(c,input,n,mode=="reverse"); return; }
            if(mode=="retainPair") { ComparePasses(c,input,n,false,true); return; }
#endif
            if(mode=="retention") { Retention(c,n); return; }
            if(mode=="kinds") { Kinds(c); return; }
            if(mode=="stockOnly") { StockOnly(c,path); return; }
            if(mode=="ledger") { Ledger(c,n); return; }
            if(mode=="control") { Controls(c,input,n); return; }
            if(mode=="sheets") { Sheets(c); return; }
            if(mode=="box") { Box(c); return; }
            if(mode=="blocks") { CompareBlocks(c,Saves.Read(next)); return; }
            if (mode=="io")
            {
                File.Copy(input,path);
                for(trial=1;trial<=n;trial++)
                {
                    Time("write",()=>Saves.Write(c,path));
                    Metric("written",new FileInfo(path).Length,"bytes");
                    LoadCopy(path,c);
                }
                Footprint("after");
            }
            else if (mode=="days")
            {
                c.DelegateDepth=true;
                int start=c.Day;
                for(trial=1;trial<=n;trial++)
                {
                    int before=c.Games.Count;
                    Time("advance",()=>c.Advance());
                    if (c.Day!=start+trial) throw new InvalidDataException("day did not advance");
                    Metric("gamesDelta",c.Games.Count-before,"count");
                }
                Footprint("after");
                Saves.Write(c,path);
                Check(c,Saves.Read(path));
                Console.Error.WriteLine(path);
            }
            else if (mode=="memory")
            {
                // In a disposable world only. No play, validation, or serialization after detaching a graph.
                foreach(int t in c.Offices7) c.Accounts[t].Journal=new List<ClubEntry>();
                Footprint("noJournals");
                foreach(var p in c.People84().Distinct()) p.Sights9=null;
                Footprint("noJournalsOrSight");
                c.AiScouts36.Clear();
                Footprint("minusDesks");
            }
            else throw new ArgumentException("unsupported mode");
            GC.KeepAlive(c);
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                home=Directory.CreateDirectory("artifacts/measure1-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
                Run(args[0],args[1],args.Length>2 && args[0]!="blocks"?int.Parse(args[2]):3,args.ElementAtOrDefault(2));
                return 0;
            }
            catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
