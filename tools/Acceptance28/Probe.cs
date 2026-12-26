using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Reflection;
using System.Globalization;
using HockeyOffice;

class Probe28
{
    static string Hash(string path){
        using(var s=File.OpenRead(path))using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(s));
    }
    static string State(Career c)=>string.Join("|",c.Day,c.SeasonYear,c.Club,c.Players.Count,c.Exits9.Count,c.Youth41.Count,
        c.Pensions19.Count,c.StaffDeals.Count,c.Transactions41.Count,c.Games.Count,c.VhlGames.Count,c.JuniorGames41.Count,
        c.Fund16.Requests.Count,c.Fund16.Journal.Sum(a=>a.Amount),
        string.Join("/",Enumerable.Range(0,84).Select(t=>string.Join(",",c.Cash[t],c.Accounts[t].Remainder,c.Accounts[t].Unpaid73,
            c.Accounts[t].Paid73,c.Accounts[t].Accrued73,c.Accounts[t].Debt,c.Accounts[t].Journal.Count))));
    static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
    static void Roster(Career c,int team)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var pool=(Player[])typeof(Career).GetMethod("DomesticPool15",flags).Invoke(c,new object[]{team});
        var r=typeof(Career).GetMethod("SelectSquad",flags).Invoke(c,new object[]{team,c.SystemFor(team),null});
        int N(string f)=>((Player[])r.GetType().GetField(f,flags).GetValue(r)).Length;
        Console.WriteLine("day {0} team {1} {2} available {3} selected G/D/F {4}/{5}/{6}",c.Day,team,Hockey.Clubs[team],
            string.Join(" ",pool.GroupBy(a=>a.Position).Select(g=>g.Key+"="+g.Count())),N("Keepers"),N("Defenders"),N("Forwards"));
    }
    // On copies only. Query the actual eligibility counts after each day.
    static void Freeze(Career c)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        foreach(var b in c.NhlPayroll82){
            var v=typeof(Career).GetMethod("Count82",flags).Invoke(c,new object[]{b.Team,b.Year,null,null,null,0,null,null});
            int active=(int)v.GetType().GetField("Active",flags).GetValue(v);
            var team=c.Players.Where(x=>x.Team==b.Team && !x.Retired).ToArray();
            if(active>23 || b.Team==56 || b.Team==69 || b.Team==72)
                Console.WriteLine("active {0} team {1} {2} IR={3} returning={4} waivers={5}",c.Day,b.Team,active,b.Emergency88.Ir.Count,
                    team.Count(p=>p.ReturnDay==c.Day),team.Count(p=>p.WaiverUntil>c.Day));
        }
    }
    static void CheckForwards(Career c)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        const int club=22;
        bool open=(bool)typeof(Career).GetMethod("RegistrationWindow42",flags).Invoke(c,new object[]{club,c.Date});
        var pool=(Player[])typeof(Career).GetMethod("DomesticPool15",flags).Invoke(c,new object[]{club});
        var own=c.Players.Where(p=>p.Team==club && !p.Retired && p.Position=="Нападающий").ToArray();
        var farm=c.Farm.Where(p=>p.Team==club && !p.Retired && p.Position=="Нападающий").ToArray();
        Console.WriteLine("day {0} open={1} eligibleF={2} ownF={3} unavailableUntil={4} farmF={5} unpaid={6} state={7} {8}",c.Day,open,
            pool.Count(p=>p.Position=="Нападающий"),own.Length,string.Join(",",own.Where(p=>p.ReturnDay>c.Day).Select(p=>p.ReturnDay)),
            farm.Length,c.Accounts[club].Unpaid73,c.Finance65[club].Control?.Phase,
            string.Join(" ",c.VhlGames.Where(g=>g.Day==c.Day && (g.Home==77||g.Away==77)).Select(g=>g.Reason15)));
    }
    [STAThread] static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        var dir=Directory.CreateDirectory("artifacts/probe28-"+Guid.NewGuid().ToString("N")).FullName;
        Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        try {
            string mode=args[0];
            foreach(string src in args.Skip(mode=="replay"?2:1)){
                string path=Path.Combine(dir,Guid.NewGuid().ToString("N")+".xml");
                File.Copy(src,path);
                string hash=Hash(path);
                var c=Saves.Read(path);
                Console.WriteLine("START club={0} day={1} size={2}",c.Club,c.Day,new FileInfo(path).Length);
                if(mode=="replay"){
                    int end=int.Parse(args[1]);
                    while(c.Day<end){
                        int day=c.Day;
                        c.Advance();
                        Check(c.Day==day+1,"calendar");
                        if(c.Day>=913 && c.Day<=948 && (c.Day<=918 || c.Day>=945 || c.VhlGames.Any(g=>g.Day==c.Day && g.Forfeit24 && (g.Home==77||g.Away==77))))CheckForwards(c);
                        if(c.Day>=503 && c.Day<=519)Freeze(c);
                        foreach(var g in c.Games.Where(g=>g.Day==c.Day && g.Forfeit && g.Stage>0)){
                            int team=g.Score[0]==0?g.Home:g.Visitors;
                            Console.WriteLine("forfeit {0} {1}",c.Day,string.Join(" ",g.Events));
                            if(team<52)Roster(c,team);
                        }
                    }
                    Console.WriteLine("REPLAY end "+c.Day);
                    continue;
                }
                Check(mode=="legacy"||mode=="next","mode");
                string state=State(c);
                var sw=Stopwatch.StartNew();
                Saves.Write(c,path);
                long write=sw.ElapsedMilliseconds;
                sw.Restart();
                var copy=Saves.Read(path);
                long read=sw.ElapsedMilliseconds;
                Check(state==State(copy),"first reload");
                if(mode=="legacy")Check(Hash(path+".pre-perf21.bak")==hash,"migration backup");
                int prev=copy.Day;
                copy.Advance();
                Check(copy.Day==prev+1,"advance");
                Saves.Write(copy,path);
                Check(State(copy)==State(Saves.Read(path)),"post-advance reload");
                Check(Hash(src)==hash,"source");
                if(mode=="legacy")Check(Hash(path+".pre-perf21.bak")==hash,"backup retention");
                Console.WriteLine("PASS {0} {1} day={2} sizeAfterMove={3} writeMs={4} readMs={5}",mode,c.Club,copy.Day,new FileInfo(path).Length,write,read);
            }
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
