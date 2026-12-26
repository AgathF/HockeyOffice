#if PERF_INDEX1
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace HockeyOffice
{
    // Only in the paired study. No transport, UI or concurrent readers.
    public partial class Career
    {
        ILookup<string,Decision41> transfers1;
        ILookup<int,Player> rosters1;

        IEnumerable<Decision41> ByPlayer1(Player p) => transfers1==null ? Transactions41 : transfers1[p.Id];
        IEnumerable<Player> Roster1(int team) => rosters1==null ? Players : rosters1[team];

        // Both passes submit offers but do not complete transfers. Never cache offers or decisions.
        void Pass1(Action pass,bool international)
        {
            if(!PerfStudy1.Indexed) { pass(); return; }
            try
            {
                rosters1=Players.ToLookup(x=>x.Team);
                if(international) transfers1=Transactions41.ToLookup(x=>x.Player,StringComparer.Ordinal);
                pass();
            }
            finally { rosters1=null; transfers1=null; }
        }

        bool Recent1(int t,Player p)
        {
            for(int i=Transactions41.Count-1;i>=0 && Transactions41[i].Day>=Day-28;i--)
            {
                var d=Transactions41[i];
                if((d.Kind=="обмен" || d.Kind=="переход") &&
                    (d.Seller==t && d.Player==p.Id || d.Buyer==t && d.Other==p.Id)) return true;
            }
            return false;
        }
    }

    internal static partial class PerfStudy1
    {
        internal static bool Indexed;
        static readonly Queue<string> ids=new Queue<string>();
        static bool replay;
        // Match newly generated bid labels across both arms without changing game RNG or input.
        internal static string BidLabel1()
        {
            if(replay) return ids.Dequeue();
            var id=Guid.NewGuid().ToString("N");
            ids.Enqueue(id);
            return id;
        }

        static void ComparePasses(Career baseline,string input,int days,bool reverse,bool retention=false,
            Action<Career> reduceHistory=null)
        {
            if(reduceHistory==null)reduceHistory=Reduce;
            var fast=Saves.Read(input);
            int start=baseline.Day;
            baseline.DelegateDepth=fast.DelegateDepth=true;
            if(retention)
            {
                reduceHistory(fast);
                ReportRetention("before",fast);
                string path=Path.Combine(home,"trial.xml");
                Saves.Write(fast,path);
                fast=Saves.Read(path);
                // Both passes start from the same number of serialization cycles.
                string full=Path.Combine(home,"full.xml");
                Saves.Write(baseline,full);
                baseline=Saves.Read(full);
                Check(baseline,fast,true);
            }
            void Step(bool indexed,bool second)
            {
                Indexed=indexed && !retention;
                replay=second;
                var c=indexed?fast:baseline;
                Time(indexed?(retention?"retained":"indexed"):"reference",()=>c.Advance());
                if (c.Day!=start+trial) throw new InvalidDataException("day");
            }
            for(trial=1;trial<=days;trial++)
            {
                Step((trial%2==0)^reverse,false);
                Step((trial%2==1)^reverse,true);
                if(ids.Count!=0 || baseline.Transactions41.Count!=fast.Transactions41.Count ||
                    baseline.AgentOffers.Count!=fast.AgentOffers.Count ||
                    baseline.InternationalBids85.Count!=fast.InternationalBids85.Count)
                    throw new InvalidDataException("different offers");
                Check(baseline,fast,retention);
            }
            Indexed=replay=false;
            if(retention)
            {
                // Use the same cutoff on both final worlds, without restoring deleted rows.
                reduceHistory(baseline);
                reduceHistory(fast);
                ReportRetention("end",fast);
                Check(baseline,fast);
            }
            string a=Path.Combine(home,"a.xml"), b=Path.Combine(home,"b.xml");
            Saves.Write(baseline,a);
            Saves.Write(fast,b);
            using(var f=File.OpenRead(a))
            using(var g=File.OpenRead(b))
            using(var sha=SHA256.Create())
                if(!sha.ComputeHash(f).SequenceEqual(sha.ComputeHash(g)))
                    throw new InvalidDataException("final slots differ");
            Check(fast,Saves.Read(b));
            Metric("equalSlot",1,"bool");
        }
    }
}
#endif
