using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Rc8Snapshot
    {
        internal static void Write(Career c,string path)
        {
            var members=c.Players.Concat(c.Farm).Concat(c.Independent41).Concat(c.Reserve82)
                .Where(x=>x.Profile31?.Origin341?.Selection=="v6").ToArray();
            using(var log=new StreamWriter(path,false,Encoding.UTF8))
            {
                log.WriteLine("id;source;rating;owner;loan;wage;term;age;development;yearAge;room;price;eligible;step;spent;lost;practice;ice;marks;base;adjusted;weight;opening;overall;peak;role");
                foreach(var p in members)
                {
                    var v=p.Profile31;
                    var o=v.Origin341;
                    var steps=v.Keys.Where(d=>v.Points[d.Index]<99 && p.Debit344(d.Index)>0)
                        .OrderBy(d=>p.Debit344(d.Index)).ToList();
                    var ok=steps.FirstOrDefault(d=>Development33.Rate(p,c.SeasonYear,d.Key)>-.8 &&
                        (Development33.Curve(d.Key)!=Curve33.Trait || v.Focus==d.Key));
                    int min=10*p.Debit344(steps.First().Index), eligible=ok==null?0:10*p.Debit344(ok.Index);
                    if(p.CanPay343(c.SeasonYear)!=(eligible>0 && eligible<=p.Room343))
                        throw new Exception("Practice filter mismatch");
                    log.WriteLine(string.Join(";",p.Id,o.SourceId,o.RatingId,p.Team,p.AffiliateId,p.Wage,p.ContractEnd41,
                        p.DisplayAge344(c.Date),p.DevelopmentAge343(c.SeasonYear),p.AgeIn(c.SeasonYear),p.Room343,
                        min,eligible,ok?.Key,o.Used100343,o.Lost343,p.PracticeProgress,p.MinutesCredit,Convert.ToBase64String(v.Points),
                        o.Baseline1000,o.Adjusted1000,o.Weight100000,o.Opening100,p.Overall,p.PeakAge,o.Role));
                }
            }
            if(members.Length!=2428)throw new Exception("Missing profiles");
        }

        static void Main()
        {
            string root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            using(var s=Session.Load(Path.Combine(root,"rc7-copy.hcoop")))
            {
                var c=s.Model;
                foreach(var p in c.Players.Concat(c.Reserve82).Where(x=>new[]{"nhl8482661","nhl8482730",
                    "nhl8475200","vhl15802","nhl8482095"}.Contains(x.Profile31?.Origin341?.RatingId)))
                {
                    c.Club=p.Team;
                    Console.WriteLine("{0} · room={1} canPay={2} age={3} Dec31={4} dev={5} today={6} scenario={7} ownAI={8:F3}",
                        p.Id,p.Room343,p.CanPay343(2026),p.DisplayAge344(c.Date),p.DisplayAge344(new DateTime(2026,12,31)),
                        p.DevelopmentAge343(2026),p.Profile31.Mark(Skills31.Main(p.Profile31.Goalie,0)),c.SkillOutlook(p,0,false),
                        c.Observe41(p,p.Team).ExpectedGain);
                }
            }
        }
    }
}
