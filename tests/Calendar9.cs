using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Calendar9
    {
        static void Validate(Career c)
        {
            c.Validate65();c.CheckOffice9();c.CheckIntel9();
            if(c.Offices7.Distinct().Count()!=84 || !c.Active65)throw new InvalidDataException("clubs");
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];
                if(c.Money(t)!=c.Finance65[t].Opening+a.Journal.Sum(x=>x.Net) ||
                    a.Journal.Sum(x=>x.Due73-x.Salary)!=a.Unpaid73 ||
                    a.Journal.Any(x=>x.Trace65.Value!=x.Net || x.Trace65.Paid!=x.Net))
                    throw new InvalidDataException("ledger "+t);
            }
        }

        static string Signature(Career c)=>string.Join("|",c.Offices7.Select(t=>c.Money(t)+"/"+c.Accounts[t].Unpaid73+
            "/"+c.Department9(t)+"/"+c.Accounts[t].Journal.Count))+"|"+
            string.Join("|",c.SeasonMatches(c.SeasonYear).Select(g=>g.Home+"/"+g.Visitors+"/"+g.Score[0]+"/"+g.Score[1]+"/"+g.Forfeit))+
            "|"+c.VhlGames.Count+"/"+c.JuniorGames41.Count+"/"+c.Transactions41.Count;

        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Directory.CreateDirectory("artifacts/calendar9-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            var results=new List<string>{"seed,day,league,clubs,official,forfeits,exhibitions,exhibition_forfeits,due,paid,owed,clubs_owing,negative_balance,departments_above_base,setup,operating"};
            try
            {
                if(args.FirstOrDefault()=="recall")
                {
                    var c=Saves.Read(args[1]);
                    var d=Saves.Read(args[1]);
                    int start=c.Day;
                    var goalie=d.YouthKeeper9(0);
                    if(goalie==null || !Decision231.Local(d,Order.Local(d,"callMhl",goalie.Id)).Ok)throw new Exception("call");
                    for(int i=0;i<2;i++){c.Advance();d.Advance();}
                    bool Failed(Career w)=>w.SeasonMatches(w.SeasonYear).Any(g=>g.Day>=start &&
                        (g.Home==0 || g.Visitors==0) && g.Forfeit);
                    if(!Failed(c) || Failed(d) || !d.SeasonMatches(d.SeasonYear).Any(g=>g.Day>=start &&
                        (g.Home==0 || g.Visitors==0) && g.Period==3))throw new Exception("admission");
                    Validate(d);
                    Console.WriteLine("PASS same two days, technical without action, played after MHL recall");
                    return 0;
                }
                if(args.FirstOrDefault()=="inspect")
                {
                    foreach(var name in Directory.GetFiles(args[1],"*.xml"))
                    {
                        var world=Saves.Read(name);
                        var lineup=world.SelectSquad(0,world.SystemFor(0),null);
                        Console.WriteLine("day {0}, skaters={1}, keepers={2}, unavailable={3}",
                            world.Day,lineup.Skaters.Count(),lineup.Keepers.Length,
                            world.Players.Count(x=>x.Team==0 && !x.InSystem && x.ReturnDay>world.Day));
                        foreach(var role in new[]{"Вратарь","Защитник","Нападающий"})
                            Console.WriteLine("call {0} youth={1}, farm={2}",role,
                                world.Youth41.Count(p=>p.Team==0 && p.Position==role && world.Movement9(0,p,true)==null),
                                world.Farm.Count(p=>p.Team==0 && p.Position==role && !p.Retired && p.ReturnDay<=world.Day));
                        foreach(var g in world.SeasonMatches(world.SeasonYear).Where(x=>x.Forfeit))
                            Console.WriteLine("{0} D{1} {2}/{3} {4}:{5} {6}",Path.GetFileName(name),g.Day,g.Home,g.Visitors,
                                g.Score[0],g.Score[1],string.Join(" ",g.Events.Take(2)));
                    }
                    return 0;
                }
                int horizon=args.Length>1?int.Parse(args[1]):86;
                foreach(var seed in args.Length>2?args.Skip(2).Select(int.Parse):new[]{5126,9127,20261226})
                {
                    var c=Career.NewOffice31(0,seed,solo73:true);
                    Validate(c);
                    while(c.Day<horizon-2)
                    {
                        c.Advance();
                        if(c.Day%7==0){Validate(c);Console.WriteLine(seed+" day "+c.Day);}
                    }
                    var path=Path.Combine(root,seed+".xml");
                    Saves.Write(c,path);
                    var copy=Saves.Read(path);
                    Validate(copy);
                    if(Signature(c)!=Signature(copy))throw new Exception("round trip");
                    for(int i=0;i<2;i++)
                    {
                        c.Advance();copy.Advance();
                        Validate(c);Validate(copy);
                        if(Signature(c)!=Signature(copy))throw new Exception("replay "+c.Day);
                    }
                    string League(int t)=>Nhl82.Is(t)?"N":c.Lower7(t,c.SeasonYear)?"V":"K";
                    var resultsNow=c.SeasonMatches(c.SeasonYear).Where(m=>m.Period==3 || m.Forfeit).ToArray();
                    foreach(var league in new[]{"K","V","N","M"})
                    {
                        var teams=c.Offices7.Where(t=>League(t)==league).ToArray();
                        var staff=c.Departments9.Where(d=>teams.Contains(d.Team)).ToArray();
                        var accounts=teams.Select(t=>c.Accounts[t]).ToArray();
                        var rows=accounts.SelectMany(a=>a.Journal).ToArray();
                        var games=resultsNow.Where(g=>League(g.Home)==league).ToArray();
                        int played=league=="V"?c.VhlGames.Count:league=="M"?c.JuniorGames41.Count:games.Count(g=>g.Stage>0);
                        int tech=league=="V"?c.VhlGames.Count(g=>g.Forfeit24):league=="M"?c.JuniorGames41.Count(g=>g.Missing9!=0):games.Count(g=>g.Stage>0 && g.Forfeit);
                        if(played==0)throw new Exception("calendar "+league);
                        string row=string.Join(",",seed,c.Day,league,league=="M"?34:teams.Length,played,tech,
                            games.Count(g=>g.Stage==0),games.Count(g=>g.Stage==0 && g.Forfeit),
                            rows.Sum(x=>x.Due73),rows.Sum(x=>x.Salary),accounts.Sum(a=>a.Unpaid73),
                            accounts.Count(a=>a.Unpaid73>0),teams.Count(t=>c.Money(t)<0),
                            staff.Count(d=>d.Level>0),staff.Sum(d=>d.Investment),staff.Sum(d=>d.Running));
                        Console.WriteLine(row);results.Add(row);
                    }
                    if(args.Length>0)File.WriteAllLines(args[0],results);
                }
                Console.WriteLine("PASS calendar, journal, salary and replay");
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
