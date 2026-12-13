using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using HockeyOffice;

// Standalone offline observer. Default is a short window. Long studies require an explicit year count.
internal static class Cohorts33
{
    static string League(Career c, Player p)
    {
        if(p.Retired) return "retired";
        if(p.AffiliateId>=1000) return "MHL";
        if(p.InSystem || c.Farm.Contains(p) || c.Independent41.Contains(p)) return "VHL";
        return p.Team>=0 ? "KHL" : "FA";
    }

    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        int years=args.Length>0 ? int.Parse(args[0]) : 0;
        int seed=args.Length>1 ? int.Parse(args[1]) : 42191;
        int club=args.Length>2 ? int.Parse(args[2]) : 0;
        if(years<0 || years>20) throw new ArgumentOutOfRangeException(nameof(years));
        var c=Career.New(club,seed);
        c.DelegateDepth=true;
        var seen=new HashSet<string>();
        using(var summary=new StreamWriter("cohorts33.csv"))
        using(var paths=new StreamWriter("paths33.csv"))
        {
            summary.WriteLine("seed;season;days;position;openingKHL;age;U22;U22fraction;86plus;90plus;KHLseconds;U22seconds;U22share;firstInRun");
            paths.WriteLine("seed;season;birth;position;from;to;people;endingContract;Kminutes;Vminutes;Mminutes;noMinutes;belowDepth;blockedByDepth");
            for(int i=0;i<Math.Max(1,years);i++)
            {
                int year=c.SeasonYear, first=c.Day, end=years==0 ? first+44 : Career.August(year+1)-1;
                var before=c.Everyone31().Where(p=>!p.Retired).Select(p=>new{
                    p.Id, p.BirthYear, Age=p.AgeIn(year), p.Position, p.Overall, From=League(c,p),
                    Expiring=p.ContractEnd41==year+1 && p.NextWage41<=0}).ToArray();
                var start=before.Where(x=>x.From=="KHL").ToArray();
                while(c.Day<end) c.Advance();
                var skaters=c.SeasonMatches(year).Where(g=>g.Stage>0 && g.Period==3 && !g.Forfeit)
                    .SelectMany(g=>g.Squad).Where(s=>s.IceSeconds>0).ToArray();
                var khl=skaters.ToLookup(x=>x.Id);
                var vhl=c.VhlStats.Where(s=>s.Year==year).ToLookup(x=>x.Id);
                var mhl=c.JuniorStats41.Where(s=>s.Year==year).ToLookup(x=>x.Id);
                var pool=c.Everyone31().ToDictionary(p=>p.Id);
                foreach(var pos in new[]{"Все","Нападающий","Защитник","Вратарь"})
                {
                    var roster=start.Where(x=>pos=="Все" || x.Position==pos).ToArray();
                    var onIce=skaters.Where(s=>pos=="Все" || (s.Goalie ? "Вратарь" : s.Defender ? "Защитник" : "Нападающий")==pos).ToArray();
                    int total=onIce.Sum(x=>x.IceSeconds);
                    int junior=onIce.Where(x=>pool.ContainsKey(x.Id) && pool[x.Id].AgeIn(year)<=22).Sum(x=>x.IceSeconds);
                    int n=roster.Count(p=>p.Age<=22);
                    summary.WriteLine(string.Join(";",seed,year,end-first,pos,roster.Length,roster.Average(p=>p.Age).ToString("F2"),
                        n,(n/(double)roster.Length).ToString("F5"),roster.Count(x=>x.Overall>=86),roster.Count(x=>x.Overall>=90),
                        total,junior,total==0 ? "NA" : (junior/(double)total).ToString("F5"),
                        onIce.Select(x=>x.Id).Distinct().Count(id=>!seen.Contains(id))));
                }
                seen.UnionWith(khl.Select(x=>x.Key));
                if(years>0) c.Advance();
                var after=c.Everyone31().ToDictionary(p=>p.Id);
                var depth=c.Players.Where(p=>!p.Retired && p.Team>=0 && p.ReturnDay<=c.Day)
                    .ToLookup(p=>new {p.Team,p.Position});
                var moves=before.Where(x=>x.Age<=23).Select(x=>{
                    Player p;
                    bool found=after.TryGetValue(x.Id,out p);
                    string to=found ? League(c,p) : c.VhlMoves41.Any(move=>move.Id==x.Id && move.To==0) ? "outside" : "unresolved";
                    if(to=="unresolved") throw new InvalidDataException("Unexplained transition "+x.Id);
                    int k=khl[x.Id].Sum(s=>s.IceSeconds), v=vhl[x.Id].Sum(s=>s.Minutes), m=mhl[x.Id].Sum(s=>s.Minutes);
                    bool below=false,blocked=false;
                    if(to=="VHL" && p.Team>=0)
                    {
                        var rows=depth[new {p.Team,p.Position}].OrderByDescending(q=>q.Overall).ToArray();
                        int places=p.Position=="Вратарь" ? 2 : p.Position=="Защитник" ? 6 : 12;
                        if(rows.Length>=places)
                        {
                            below=p.Overall<rows[places-1].Overall;
                            blocked=!below;
                        }
                    }
                    return new{x.BirthYear,x.Position,x.From,To=to,x.Expiring,k,v,m,below,blocked};
                }).ToArray();
                foreach(var g in moves.GroupBy(x=>new{x.BirthYear,x.Position,x.From,x.To})
                    .OrderBy(x=>x.Key.BirthYear).ThenBy(x=>x.Key.Position,StringComparer.Ordinal)
                    .ThenBy(x=>x.Key.From,StringComparer.Ordinal).ThenBy(x=>x.Key.To,StringComparer.Ordinal))
                    paths.WriteLine(string.Join(";",seed,year,g.Key.BirthYear,g.Key.Position,g.Key.From,g.Key.To,g.Count(),
                        g.Count(x=>x.Expiring),(g.Sum(x=>x.k)/60.0).ToString("F2"),g.Sum(x=>x.v),g.Sum(x=>x.m),
                        g.Count(x=>x.k+x.v+x.m==0),g.Count(x=>x.below),g.Count(x=>x.blocked)));
                c.ValidateProfiles31();
                summary.Flush(); paths.Flush();
                Console.WriteLine("OK cohorts {0} seed {1}, {2} days, {3} young, {4} KHL players on ice",year,seed,end-first,moves.Length,khl.Count);
            }
        }
    }
}
