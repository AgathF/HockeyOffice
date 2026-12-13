// Build with ./compile release vhlcheck.exe VhlCheck41 tests/VhlCheck41.cs
// Run mono vhlcheck.exe [optional_0.40_slot_in_regular_season.xml]
// Exercises reserve and youth days and annual transitions in isolation.
// Does not attempt to replay KHL finances, matches or signings.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using HockeyOffice;
namespace HockeyOffice
{
    public partial class Career
    {
        internal void OnlyVhlDay41(){ FarmEvening(); YouthDay41(); }
        internal void OnlyVhlYear41(){ FarmYear(); AcademyYear41(); }
    }
}
public class VhlCheck41
{
    static void Check(bool ok,string s) { if(!ok) throw new Exception(s); }
    static void Counts(Career c)
    {
        var all = c.Players.Concat(c.Farm).Concat(c.Independent41).ToArray();
        Check(all.Select(p=>p.Id).Distinct().Count()==all.Length, "duplicate player IDs");
        Check(!c.Farm.Any(p=>p.Team<0) && !c.Independent41.Any(p=>p.Team>=0),"rosters crossed");
        Check(c.Independent41.All(p=>c.FindPro(p.Id)==p),"missing FindPro");
        Console.WriteLine("players {0}, farm {1}, independent {2}, previous {3}, legacy {4}",c.Players.Count,c.Farm.Count,c.Independent41.Count,c.VhlPlayers41().Count(p=>p.Id.StartsWith("vhl")),c.LegacyVhlYear41);
    }
    static void Season(Career c,bool legacy)
    {
        int season=c.SeasonYear,first=Career.August(season);
        for(int d=c.Day;d<=first+306;d++)
        {
            c.Day=d;
            c.OnlyVhlDay41();
            if(d%13==0)c.OnlyVhlDay41();
            if(d==first+72 && !legacy)
            {
                Check(c.VhlSchedule41(season).Count()==870,"future fixtures");
                Check(c.VhlSchedule41(season).Where(x=>x.Day>d).All(x=>x.A+x.B==0),"future scores");
            }
        }
        var games=c.VhlGames.Where(g=>g.Year==season && g.Stage==0).ToArray();
        int scores=games.Sum(g=>g.A+g.B), goals=c.VhlStats.Where(s=>s.Year==season && s.Stage==0).Sum(s=>s.Goals);
        int missing=c.VhlStats.Where(s=>s.Year==season && s.Stage==0).Sum(s=>s.Against);
        Console.WriteLine("{0} R {1} playoff {2} clubGoals {3} skaterGoals {4} goalieGA {5} totals {6}",season,games.Length,c.VhlGames.Count(g=>g.Year==season&&g.Stage>0),scores,goals,missing,c.VhlStats.Count);
        Check(games.Length==870 && c.VhlTable(season).All(t=>t.Games==58),"calendar size");
        Check(games.GroupBy(g=>new{g.Home,g.Away}).All(g=>g.Count()==1),"duplicate fixtures");
        Check(games.SelectMany(g=>new[]{new{team=g.Home,g.Day},new{team=g.Away,g.Day}}).GroupBy(t=>t).All(t=>t.Count()==1),"same-day collision");
        Check(c.VhlGames.Where(g=>g.Year==season&&g.Stage==4).GroupBy(g=>g.Winner).Count(g=>g.Count()==4)==1,"cup winner");
        if(!legacy)Check(scores==goals && scores==missing,"goal counts");
    }
    static void CheckProtection()
    {
        Career c=Career.New(4,42191);
        int target=Affiliate.All.First(a=>a.Parent==4).Id;
        int other=Affiliate.All.First(a=>a.Parent==-1).Id;
        var template=LeagueData.ReadRows("VhlReserve.csv").First(r=>r[2]=="Вратарь");
        c.Independent41.RemoveAll(p=>p.AffiliateId==other&&p.Position=="Вратарь");
        var recruits=new List<Player>();
        for (int i=0;i<18;i++)
        {
            var p=Career.FromVhl(template);
            p.Id="test-unsigned-"+i;
            p.BirthYear=c.SeasonYear-21;
            Check(c.GraduateVhl41(p,4,target),"ready for promotion");
            recruits.Add(p);
        }
        recruits[0].Signed=true;
        recruits[1].WaiverUntil=c.Day+1;
        recruits[2].Claims.Add(5);
        recruits[3].ReturnDay=c.Day+15;
        recruits[4].AppearanceDays.Add(1);
        c.Watchlist.Add(recruits[5].Id);
        recruits[6].TrainingFocus=1;
        recruits[7].VhlClass41=-c.SeasonYear;
        var pros=c.Players.ToArray();
        c.ThinAcademy41();
        Check(recruits.Take(8).All(p=>c.Farm.Contains(p)),"protected promotion removed");
        Check(c.Players.SequenceEqual(pros),"KHL affected");
        Check(c.Independent41.Count(p=>p.AffiliateId==other&&p.Position=="Вратарь")==3,"fill independent vacancies");
        Check(c.VhlMoves41.Any(m=>m.To==0)&&c.VhlMoves41.Any(m=>m.To==other),"exit and destination records");
        int count=c.VhlMoves41.Count;
        c.ThinAcademy41();
        Check(count==c.VhlMoves41.Count,"double processing");
        Console.WriteLine("OK. Roster protection and depth.");
    }

    public static void Main(string[] args)
    {
        CheckProtection();
        var scratch=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"vhl41-"+Guid.NewGuid().ToString("N")));
        try
        {
            Run(scratch.FullName,args);
        }
        finally { scratch.Delete(true); }
    }

    static void Run(string temp,string[] args)
    {
        Career c=Career.New(4,42191);
        Counts(c);
        var chosen=c.Youth41.First(p=>p.Team==c.Club&&p.AgeIn(2026)>=18&&p.AgeIn(2026)<=20);
        Console.WriteLine("MANUAL "+c.Graduate41(chosen));
        Check(c.Farm.Contains(chosen)&&!c.Youth41.Contains(chosen),"manual");
        var shortlist=c.Farm.First(p=>p.Team==c.Club&&p.JuniorRights);
        c.Watchlist.Add(shortlist.Id);
        Check(c.VhlPlayers41().Count(p=>p.Id.StartsWith("vhl"))==875,"VHL data");
        Check(c.Independent41.Count>200,"independent");
        Check(!c.GraduateVhl41(c.Farm.First(),4),"duplicate promotion");
        Check(c.VhlSchedule41(2026).First().Home==105 && c.VhlSchedule41(2026).First().Away==89,"first game");
        int farm=c.Farm.Count, independent=c.Independent41.Count;
        c.InitFarm();Check(c.Farm.Count==farm && c.Independent41.Count==independent,"double init");
        for(int i=0;i<10;i++)
        {
            Season(c,false);
            if(i==0)
            {
                string save=Path.Combine(temp,"season.xml");
                Saves.Write(c,save);
                c=Saves.Read(save);
                Counts(c);
                Check(c.Farm.Count==farm && c.Independent41.Count==independent,"persistence");
                Check(c.VhlSchedule41(2026).Count()==c.VhlGames.Count,"loaded results");
            }
            c.SeasonYear++;
            c.Day=Career.August(c.SeasonYear);
            c.OnlyVhlYear41();
            Counts(c);
            var active = c.Players.Concat(c.Farm).Concat(c.Independent41).Concat(c.Youth41).ToArray();
            Check(active.Select(p=>p.Id).Distinct().Count()==active.Length, "league ID duplicate");
            Check(!c.VhlMoves41.Any(m=>m.Id==chosen.Id||m.Id==shortlist.Id),"protected");
            Check(!c.Youth41.Any(p=>p.AgeIn(c.SeasonYear)>20),"aging");
            var moves = c.VhlMoves41.Where(x=>x.Year==c.SeasonYear).ToArray();
            Console.WriteLine("Youth="+c.Youth41.Count+", outside="+moves.Count(m=>m.To==0)+", fill="+moves.Count(m=>m.To!=0)+", junior="+moves.Count(m=>m.Graduate)+", VHL="+c.VhlPlayers41().Count());
            var clubs = c.VhlPlayers41().Where(p=>p.AffiliateId>0).GroupBy(p=>p.AffiliateId);
            Console.WriteLine("Range " + clubs.Min(g=>g.Count())+"-"+clubs.Max(g=>g.Count())+" goalies="+clubs.Min(g=>g.Count(p=>p.Position=="Вратарь")));
            Check(!c.Players.Any(p=>p.Retired && p.Id.StartsWith("vhl") && p.AgeIn(c.SeasonYear)<35),"young retirement");
        }
        Console.WriteLine("Save archive");
        string final = Path.Combine(temp,"archive.xml");
        Saves.Write(c,final);
        int nMoves=c.VhlMoves41.Count;
        c=Saves.Read(final);
        Check(nMoves==c.VhlMoves41.Count,"preserve moves");
        if (args.Length != 0)
        {
            c=Saves.Read(Path.GetFullPath(args[0]));
            Counts(c);
            Season(c,c.LegacyVhlYear41==c.SeasonYear);
        }
        Console.WriteLine("PASS");
    }
}
