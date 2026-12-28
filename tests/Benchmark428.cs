using System;
using System.IO;
using System.Diagnostics;
using HockeyOffice;

// Can also be compiled in 0.42.7 to make an isolated migration fixture.
internal static class Benchmark428
{
    static void Main(string[] args)
    {
        string path=Path.GetFullPath(args[0]);
        if(File.Exists(path))throw new IOException("Use a new fixture path");
        var c=Career.New(0,42191,true);
        var timer=new Stopwatch();
        for(int i=0;i<4;i++)
        {
            timer.Restart(); Saves.Write(c,path); timer.Stop();
            long save=timer.ElapsedMilliseconds;
            timer.Restart(); c=Saves.Read(path); timer.Stop();
            Console.WriteLine("pass={0} bytes={1} write={2}ms read={3}ms",i,new FileInfo(path).Length,save,timer.ElapsedMilliseconds);
        }
    }
}
