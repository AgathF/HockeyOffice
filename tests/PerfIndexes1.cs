#if PERF_INDEX1
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace HockeyOffice
{
    internal static partial class PerfStudy1
    {
        internal static bool Indexed,FullHistory21;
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
            Action<Career> reduceHistory=null,bool combined=false)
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
                FullHistory21=combined && !indexed;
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
                Check(baseline,fast,retention || combined);
            }
            Indexed=replay=FullHistory21=false;
            if(combined)
            {
                if(!Snapshot2(baseline).SequenceEqual(Snapshot2(fast)) ||
                   !Reports2(baseline).SequenceEqual(Reports2(fast)))
                    throw new InvalidDataException("cash or stock differs");
                baseline.CompactCommerce21();
                fast.CompactCommerce21();
                Check(baseline,fast);
            }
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
