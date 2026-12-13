using System;
using System.IO;
using System.Linq;
using HockeyOffice;
using System.Diagnostics;
class Reload41{
 public static void Main(string[] args){
    var watch=Stopwatch.StartNew();
    var c=Saves.Read(args[0]);
    var n=c.Games.Count(x=>x.Stage>0);
    var all=c.Players.Concat(c.Farm).Concat(c.Independent41).Concat(c.Youth41);
    if(all.GroupBy(p=>p.Id).Any(x=>x.Count()>1))throw new Exception("Repeated player");
    var old=c.Games.First(x=>!x.SummaryOnly&&!x.Forfeit&&x.Stage>0);
    if(c.Games.Any(x=>x.SummaryOnly&&(x.FrameCount!=0 || x.ArchivedSheet!=null))) throw new Exception("Stale full replay");
    if(old.PositionFrames.Length!=48*old.FrameCount || old.FrameCount==0) throw new Exception("Missing replay");
    Console.WriteLine("OK. "+n+" games loaded in "+watch.Elapsed.TotalSeconds+" s; season "+c.SeasonYear+", line combinations "+c.LineStats41(0,2026,false).Length+", old frames "+old.FrameCount);
    int day=c.Day;
    c.Advance();
    if(c.Day!=day+1)throw new Exception("day");
    Console.WriteLine("OK. Day "+c.Day+" with "+c.Players.Count(p=>p.Team==0)+" on roster");
 }
}