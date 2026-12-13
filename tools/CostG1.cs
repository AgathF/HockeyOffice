using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;

internal struct CostG1 : IDisposable
{
    sealed class Sample { public long Count, Ticks; }
    static readonly Dictionary<string, Sample> Totals = new Dictionary<string, Sample>();
    readonly long start;
    readonly Sample sample;
    public CostG1(string name) {
        if (!Totals.TryGetValue(name, out sample)) Totals[name] = sample = new Sample();
        start = Stopwatch.GetTimestamp();
    }
    public void Dispose() {
        sample.Ticks += Stopwatch.GetTimestamp() - start;
        sample.Count++;
    }
    public static void Dump(string directory, int year) {
        string path = Path.Combine(directory, "profile.csv");
        using (var file = new StreamWriter(path, year != 2026)) {
            if (year == 2026) file.WriteLine("Year;Method;Calls;InclusiveMs");
            foreach (var kv in Totals)
                file.WriteLine("{0};{1};{2};{3:F3}",year,kv.Key,kv.Value.Count,kv.Value.Ticks * 1000.0/Stopwatch.Frequency);
        }
        Totals.Clear();
    }
}
