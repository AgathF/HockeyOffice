using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using HockeyOffice;

// Same file compiles against 527a3e1. Time only the game, exclude setup and packing.
internal static class Series321
{
    internal static PeriodGame Match(Career career,int i)
    {
        int n=(i/2)%3;
        int a=new[]{0,2,20}[n], b=new[]{1,8,3}[n];
        var g=career.CreateMatch(i%2==0?a:b,i%2==0?b:a,new[]{1,2},new Player[2],true,42191+751*i);
        g.Stage=i%12<6?1:2;
        return g;
    }

    public static void Main(string[] args)
    {
        var c=Career.New(0,42191);
        var warm=Match(c,0);
        while(warm.NextPeriod()) {}
        Saves.PackOfficial41(warm);
        using(var file=new StreamWriter(args[0],false,new UTF8Encoding(false)))
        {
            file.WriteLine("seed;stage;home;away;goals;shots;saves;penaltyMin;draws;stops;offside;icing;OT;series;attempts;conversions;penaltyShots;clock;frames;ms;packedBytes");
            for(int i=0;i<(args.Length>1?int.Parse(args[1]):240);i++)
            {
                var g=Match(c,i);
                var sw=Stopwatch.StartNew();
                while(g.NextPeriod()) {}
                sw.Stop();
                var p=g.Squad;
                var tries=g.Events.Where(e=>Regex.IsMatch(e,@"^Б\d+ · ")).ToList();
                var stops=g.Events.Where(e=>e.Contains("Свисток · ")).ToList();
                file.WriteLine(string.Join(";",g.Seed,g.Stage,g.Home,g.Away,p.Sum(x=>x.Goals),p.Sum(x=>x.Shots),
                    p.Sum(x=>x.Saves),p.Sum(x=>x.Minutes),p.Sum(x=>x.DrawsWon),stops.Count,
                    stops.Count(e=>e.Contains("вне игры")),stops.Count(e=>e.Contains("проброс")),g.OvertimeSeconds>0?1:0,
                    g.Shootout?1:0,tries.Count,tries.Count(e=>e.Contains("— гол") || e.Contains("— присуждён гол")),g.Events.Count(e=>e.Contains("Штрафной бросок · ")&&!e.Contains("Повтор · ")),
                    g.ClockSeconds,g.FrameCount,sw.Elapsed.TotalMilliseconds.ToString("F3",CultureInfo.InvariantCulture),Saves.PackOfficial41(g).Length));
                if(i<6 && args.Length>2)
                    File.AppendAllText(args[2],g.Home+";"+g.Visitors+";"+string.Join(",",p.Select(x=>x.Id))+Environment.NewLine);
            }
        }
        Console.WriteLine("Series saved "+args[0]);
    }
}
