using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Text;
using System.Globalization;
using HockeyOffice;

internal static partial class VerifyCompact
{
    static void MoreChecks(Career c, Action<int,string,Action<BinaryWriter>> add)
    {
        add(0,"market",w=>{
            foreach (var p in c.Players.Where(p=>!p.Retired && p.Team>=0))
            {
                var e=c.MarketFactors41(p);
                w.Write(p.Id); w.Write(e.Reg); w.Write(e.CupGames); w.Write(e.Finish);
                w.Write(e.Skills); w.Write(e.Last); w.Write(e.Trophies); w.Write(e.Value);
            }
        });
        add(c.SeasonYear,"production",w=>{
            foreach (var m in c.SeasonMatches(c.SeasonYear))
            foreach (var s in m.Squad.Where(s=>s.Played))
            {
                w.Write(s.Id); w.Write(s.Takeaways); w.Write(s.Recoveries);
                w.Write(s.EvenGoalsAgainst); w.Write(s.EvenSeconds);
            }
        });
        add(c.SeasonYear,"profiles",w=>{
            foreach (var p in c.Players.Where(p=>p.Team==0 && !p.Retired))
                w.Write(PositionStats.Current(c,p));
        });
        add(c.SeasonYear,"extra",w=>{
            foreach (var g in c.SeasonMatches(c.SeasonYear))
            {
                w.Write(g.Fights); Numbers(w,g.FightSpirit); w.Write(g.Seed);
                foreach(var line in g.Units41)
                {
                    w.Write(line.A); w.Write(line.B); w.Write(line.C); w.Write(line.Seconds);
                    w.Write(line.Scored); w.Write(line.Against); w.Write(line.Shots); w.Write(line.Faced);
                }
            }
        });
#if VERIFY_COMPACT
        Check(c.Games.Where(m=>!m.SummaryOnly && m.Stage>0).Select(m=>m.ArchivedSheet).SequenceEqual(c.OfficialSheets),"extra HS41");
        Check(!c.Games.Any(m=>m.SummaryOnly && (m.ArchivedSheet!=null || m.ShotLog.Count>0 ||
            m.BoxVisits.Count>0 || m.Events.Count>0 || m.FrameCount>0 || m.PositionFrames.Length>0)),"discarded details still present");
#endif
    }

    static readonly System.Xml.Serialization.XmlSerializer GameXml =
        new System.Xml.Serialization.XmlSerializer(typeof(PeriodGame));

    static string[] XmlLines(PeriodGame m)
    {
        using (var buffer = new StringWriter(CultureInfo.InvariantCulture))
        {
            GameXml.Serialize(buffer,m);
            return buffer.ToString().Split('\n');
        }
    }

    // Keep the full XML hash in the cross-version check. On .NET Framework,
    // a double can be printed differently after an XML roundtrip. Check the
    // actual stored protocol and replay byte-for-byte, and inspect every XML
    // difference instead of dropping the category from the test.
    static void CheckReplayReload(Career previous, Career c)
    {
        var retained = new System.Collections.Generic.HashSet<PeriodGame>();
        foreach(int team in Hockey.Teams)
            retained.UnionWith(previous.Games.AsEnumerable().Reverse().Where(g=>g.Home==team || g.Visitors==team).Take(5));
        int floats=0;
        var fields = new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<previous.Games.Count;i++)
        {
            var a=previous.Games[i];
            if(!retained.Contains(a)) continue;
            var b=c.Games[i];
            Check(a.ArchivedSheet.SequenceEqual(b.ArchivedSheet) &&
                a.PositionFrames.SequenceEqual(b.PositionFrames) && a.Events.SequenceEqual(b.Events),
                "sheet, frames or events changed on "+a.Day);
            var x=XmlLines(a);
            var y=XmlLines(b);
            Check(x.Length==y.Length,"XML length");
            for(int j=0;j<x.Length;j++)
            {
                if(x[j]==y[j])continue;
                var pattern = new System.Text.RegularExpressions.Regex("(?<=[>\"])-?[0-9]+(?:[.][0-9]+)?(?:[Ee][+-]?[0-9]+)?(?=[<\"])");
                var left=pattern.Matches(x[j]);
                var right=pattern.Matches(y[j]);
                Check(left.Count>0 && left.Count==right.Count && pattern.Replace(x[j],"#")==pattern.Replace(y[j],"#"),
                    "changed XML field "+x[j]+" => "+y[j]);
                for(int k=0;k<left.Count;k++)
                {
                    string l=left[k].Value,r=right[k].Value;
                    if(l==r)continue;
                    Check(l.Contains(".")||r.Contains("."),"changed integer");
                    double v=double.Parse(l,CultureInfo.InvariantCulture),u=double.Parse(r,CultureInfo.InvariantCulture);
                    Check(Math.Abs(BitConverter.DoubleToInt64Bits(v)-BitConverter.DoubleToInt64Bits(u))<=2,
                          "XML difference "+l+" "+r);
                    fields.Add(x[j].Trim().Split('>',' ')[0]);
                }
                ++floats;
            }
        }
        Console.WriteLine("Reload day {0}, verified {1} complete sheets, frames and events. XML last-digit differences {2} {3}",
            c.Day,retained.Count,floats,string.Join(" ",fields));
    }

    static void Rolling(string[] args)
    {
        string dir=args[0];
        if(args.Length>1 && args[1]=="timing")
        {
            var watch=Stopwatch.StartNew();
            var d=Saves.Read(args[2]);
            double read=watch.Elapsed.TotalMilliseconds;
            watch.Restart(); Saves.Write(d,Path.Combine(dir,"timing.xml")); watch.Stop();
            Console.WriteLine("{0};{1};{2:F3};{3:F3}",d.Day,d.Games.Count,read,watch.Elapsed.TotalMilliseconds);
            return;
        }
        var c=args.Length>1?Saves.Read(args[1]):Career.New(0,42191);
        c.DelegateDepth=true;
        var points=args.Length==1 ? new[]{70,150,231,275,364,365,407,515} :
            c.Day == Career.August(c.SeasonYear) ? new[]{c.Schedule(c.SeasonYear).Max(m=>m.Day),Career.August(c.SeasonYear+1)-1} : new[]{c.Day,c.Day+42};
        using(var file=new StreamWriter(Path.Combine(dir,"hashes.csv"),false,new UTF8Encoding(true)))
        using(var sizes=new StreamWriter(Path.Combine(dir,"sizes.csv"),false,new UTF8Encoding(true)))
        {
            file.WriteLine("Stage;Day;Year;Category;SHA256");
            sizes.WriteLine("Day;Date;Games;Full;Summaries;Frames;Bytes;SaveMs;LoadMs;Coaches");
            foreach(int target in points)
            {
                var days=Hash(w=>{
                    while(c.Day<target) {
                        int n=c.Games.Count;
                        c.Advance();
                        Selection(w,c);
                        for (int i=n;i<c.Games.Count;i++) {
                            var g=c.Games[i];
                            if(g.Stage>0)w.Write(g.ArchivedSheet);
                        }
                    }
                });
                file.WriteLine("daily;{0};0;lineupAndAllNewSheets;{1}",target,days);
                string p=Path.Combine(dir,"day-"+target+".xml");
                var watch=Stopwatch.StartNew();
                Saves.Write(c,p);
                double save=watch.Elapsed.TotalMilliseconds;
                Report(file,"before",c,0);
                var previous=c;watch.Restart();c=Saves.Read(p);watch.Stop();
                CheckReplayReload(previous,c);
                Report(file,"after",c,0);
                var rows=CoachImpact.Rows(c.SeasonMatches(c.SeasonYear),true).ToArray();
                File.WriteAllLines(Path.Combine(dir,"coaches-"+target+".csv"),rows.Select(r=>string.Join(";",r)),new UTF8Encoding(true));
                sizes.WriteLine("{0};{1:yyyy-MM-dd};{2};{3};{4};{5};{6};{7:F2};{8:F2};{9}",
                    target,Fixture.Start.AddDays(target),c.Games.Count,c.Games.Count(m=>!m.SummaryOnly),c.Games.Count(m=>m.SummaryOnly),
                    c.Games.Sum(m=>m.FrameCount),new FileInfo(p).Length,save,watch.Elapsed.TotalMilliseconds,rows.Length);
                sizes.Flush();
            }
        }
    }
}
