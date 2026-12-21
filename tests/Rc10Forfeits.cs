using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Threading;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Match historical injuries to the same club's nearest actual match sheets.
    // End-of-year reserve membership is deliberately not treated as game-day availability.
    internal static class Rc10Forfeits
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory(args[0]).FullName);
            foreach(string path in args.Skip(1))
            {
                var c=Saves.Read(path);
                int year=c.SeasonYear-1;
                var all=c.SeasonMatches(year).Where(g=>g.Stage>0).OrderBy(g=>g.Day).ToList();
                foreach(var g in all.Where(g=>g.Forfeit))
                {
                    int t=g.Score[0]==0?g.Home:g.Visitors;
                    var adjacent=all.Where(m=>!m.Forfeit && (m.Home==t || m.Visitors==t))
                        .OrderBy(x=>Math.Abs(x.Day-g.Day)).Take(6).ToList();
                    var ids=new HashSet<string>();
                    foreach(var m in adjacent)
                        foreach(var p in (m.SummaryOnly?m.SummaryRoster():m.Squad).Where(x=>x.Goalie && m.TeamAt(x.Side)==t))
                            ids.Add(p.Id);
                    string active=string.Join(",",ids.Where(id=>c.Injuries.Any(i=>i.PlayerId==id && i.Day<=g.Day && g.Day<i.ReturnDay)));
                    Console.WriteLine("{0};{1};{2};{3};{4};{5};{6}",c.BargainingSeed,year,g.Day,t,Hockey.Clubs[t],string.Join(",",ids),active);
                }
                foreach(var g in c.VhlGames.Where(g=>g.Year==year && g.Forfeit24))
                {
                    int id=g.A==0?g.Home:g.Away;
                    int t=Registry7.VSlot(id);
                    var ids=new HashSet<string>();
                    foreach(var m in c.VhlGames.Where(m=>m.Year==year && !m.Forfeit24 && (m.Home==id || m.Away==id))
                        .OrderBy(x=>Math.Abs(x.Day-g.Day)).Take(6))
                        foreach(var p in Sheets24.Unpack(m.Sheet24).Where(x=>x.Goalie && (x.Side==0?m.Home:m.Away)==id))
                            ids.Add(p.Id);
                    string active=string.Join(",",ids.Where(k=>c.Injuries.Any(i=>i.PlayerId==k && i.Day<=g.Day && g.Day<i.ReturnDay)));
                    Console.WriteLine("{0};{1};{2};{3};{4};{5};{6}",c.BargainingSeed,year,g.Day,t,Hockey.Clubs[t],string.Join(",",ids),active);
                }
                Console.WriteLine("READ;{0};{1};{2};{3}",c.BargainingSeed,year,c.Injuries.Count,all.Count(g=>g.Forfeit));
            }
        }
    }
}
