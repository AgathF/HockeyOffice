using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class Projection
    {
        // A season report is a public view. Read recorded names even after a
        // change of league. Never advance the calendar to fill an empty final.
        internal static string[][] Champions86(Career c,string league,int through)
        {
            var results = new List<string[]>();
            foreach (var year in c.Years5().Where(y => y <= through))
            {
                var s = c.Closed5(year,league);
                if (s != null)
                {
                    results.Add(new[]{Career.SeasonName(year),s.Name(s.Champion),s.Score,s.Name(s.Runner)});
                    continue;
                }
                // RC4 did not store Season5 for the Petrov Cup. Include a final
                // only once four actual wins by one of its two sides are known.
                bool junior = league == History5.M;
                if (!junior && league != History5.V) continue;
                var games = junior
                    ? c.JuniorGames41.Where(g=>g.Year==year && g.Stage==5 && g.A>=0).Select(JuniorGame82)
                    : c.VhlGames.Where(g=>g.Year==year && g.Stage==4).Select(LowerGame24);
                var final = games.Where(g=>g.Goals!=g.Against).ToArray();
                if (final.Length<4) continue;
                var sides = final.SelectMany(g=>new[]{g.Home,g.Away}).Distinct().ToArray();
                if (sides.Length!=2) continue;
                int wins = final.Count(g=>(g.Goals>g.Against?g.Home:g.Away)==sides[0]);
                int other = final.Length-wins;
                if (Math.Max(wins,other)!=4 || Math.Min(wins,other)>=4) continue;
                int i = wins==4?0:1;
                string Name(int t)=>junior?History5.School(t):History5.Club(t);
                results.Add(new[]{Career.SeasonName(year),Name(sides[i]),"4:"+Math.Min(wins,other),Name(sides[1-i])});
            }
            return results.ToArray();
        }
    }
}
