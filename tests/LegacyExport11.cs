using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Private regression fixture for RC7/RC11, compiled only into Study.exe.
    internal static partial class OwnerStart11
    {
        internal static void Export(Career c,string root)
        {
            var all=c.Everyone31().Concat(c.Reserve82).Concat(c.DeferredAgents84).Concat(c.Draft84.Unsigned).ToArray();
            int rows=0,roles=0;
            using(var output=new StreamWriter(Path.Combine(root,"loaded.tsv"),false,Encoding.UTF8))
            {
                foreach(var p in all)
                {
                    var v=p.Profile31;
                    if(v==null) { Check(p.Id==Skills31.Hold,"HOLD");continue; }
                    v.Check(p,c.Day);
                    var o=v.Origin341;
                    bool club=o?.Selection=="v6";
                    var results=new List<string>();
                    if(club)
                    {
                        rows++;
                        Check(p.Room343==Math.Max(0,o.Adjusted1000-10*o.Opening100) &&
                            o.Used100343==0 && o.Lost343==0 && p.Ceiling==Skills341.Round(o.AdjustedPotential),"initial budget "+p.Id);
                        foreach(var role in Skills31.Roles.Where(x=>x.Applies344(p.Position)))
                            results.Add(role.Key+"="+role.Score(v.Points));
                        foreach(var tactic in Tactic42.For(p.Position)) results.Add("t_"+tactic.Key+"="+tactic.Grade.Score(v.Points));
                        results.Add((v.Goalie?"G_load":"load")+"="+Skills31.Load100344(v));
                        roles+=results.Count;
                    }
                    string pool=c.DeferredAgents84.Contains(p)?"deferred":c.Reserve82.Contains(p)?"reserve":
                        c.Draft84.Unsigned.Contains(p)?"draft":c.Youth41.Contains(p)?"youth":c.Farm.Contains(p)?"farm":p.Team<0?"free":"active";
                    output.WriteLine(string.Join("\t",p.Id,o?.RatingId,o?.SourceId,pool,p.Team,p.Position,
                        v.Model,Convert.ToBase64String(v.Points),o?.Evidence,o?.Baseline1000,o?.Adjusted1000,o?.Weight100000,
                        o?.Opening100,p.Overall,p.PeakAge,p.Uses343?p.Room343:-1,v.Recovery344,
                        v.RecoveryGrade344,Archive51.For(p.Id,v.Goalie).Count(),p.DisplayAge344(c.Date),p.DevelopmentAge343(2026),
                        Tactic42.Leading344(p.Position,v.Points).Title,string.Join(",",results),p.Wage,p.ContractEnd41,
                        v.Aggression342,v.Decisiveness342,p.BirthYear,ForeignQuota.Country(p),v.Map,v.Catches,v.Shoots));
                }
            }
            Check(rows==2428 && roles==38263,"club count or roles "+rows+" "+roles);
            Console.WriteLine("PASS loaded {0} entries · {1} statistical rows · {2} role scores",all.Length,rows,roles);
        }

    }

}
