using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using HockeyOffice;

class Bench28
{
    // One profile at a time, regular storage path and no changes to the inputs.
    [STAThread] static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string folder=Directory.CreateDirectory("artifacts/bench28-"+Guid.NewGuid().ToString("N")).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",folder);
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        Console.WriteLine("day,bytes,writeMs,readMs,avgDayMs,firstMs,p50DayMs,maxDayMs");
        try{
            foreach(var input in args){
                var c=Saves.Read(input);
                int start=c.Day;
                string file=Path.Combine(folder,start+".xml");
                Saves.Write(c,file);
                c=Saves.Read(file);
                double[] writes=new double[3],reads=new double[3],days=new double[7];
                for(int i=0;i<3;i++){
                    var t=Stopwatch.StartNew();
                    Saves.Write(c,file);
                    writes[i]=t.Elapsed.TotalMilliseconds;
                    t.Restart();
                    c=Saves.Read(file);
                    reads[i]=t.Elapsed.TotalMilliseconds;
                    if(c.Day!=start || c.Finance65.Length!=84)throw new InvalidDataException("loaded day");
                }
                for(int i=0;i<days.Length;i++){
                    var t=Stopwatch.StartNew();
                    c.Advance();
                    days[i]=t.Elapsed.TotalMilliseconds;
                    if(c.Day!=start+i+1)throw new InvalidDataException("next day");
                }
                Console.WriteLine("{0},{1},{2:F0},{3:F0},{4:F0},{5:F0},{6:F0},{7:F0}",start,new FileInfo(file).Length,
                    writes.OrderBy(x=>x).ElementAt(1),reads.OrderBy(x=>x).ElementAt(1),
                    days.Average(),days[0],days.OrderBy(x=>x).ElementAt(3),days.Max());
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
