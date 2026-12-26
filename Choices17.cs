using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        double Selection17(int t,Player p,int style)
        {
            if(Managed(t) || Nhl82.Is(t) || p.Team!=t || Keeper42(p))return 0;
            var a=Offices62.Find(o=>o.Team==t);
            if(a?.Board17==null)return 0;
            double fit=Measurements.Bound(EstimatedFit(p,t,style)-Estimate9(t,p),-6,6);
            bool develop=a.Course==Direction62.Youth || a.Course==Direction62.Rebuild;
            double audition=a.Board17.Additions.Any(x=>x.Player==p.Id && x.Purpose=="усиление" &&
                Day-x.Day<=35 && x.Starts<6)?.8:0;
            if(a.Board17.Additions.Any(x=>x.Player==p.Id && x.TrialUntilV2>=Day && UnusedV2(x)))
                audition=Math.Max(audition,1.6);
            return .22*fit+audition+(develop && p.AgeIn(SeasonYear)<=23?1.4:0);
        }

        static void System17(Need62 n,int style)
        {
            // Possession: centre and PP. Transition: both wings. Forecheck:
            // forechecking forwards and the kill. Neutral zone: defensive pairs.
            if(style==0){n.Gap[1]+=3;n.Power+=2;}
            if(style==1){n.Gap[0]+=2;n.Gap[2]+=2;n.Power+=1;}
            if(style==2){n.Gap[1]+=1;n.Gap[0]+=1.5;n.Gap[2]+=1.5;n.Kill+=2;}
            if(style==3){n.Gap[3]+=2.5;n.Gap[4]+=2.5;n.Kill+=3;}
        }

        static string MoveId17(Move62 x)=>x.Kind+"/"+x.Add?.Id+"/"+x.Give?.Id;
        Move62 Pick17(int t,IEnumerable<Move62> source,bool emptyNet)
        {
            var options=source.OrderByDescending(x=>x.Value).ThenBy(MoveId17,StringComparer.Ordinal).ToArray();
            if(emptyNet)
            {
                var goalies=options.Where(x=>x.Add!=null && Keeper42(x.Add) &&
                    (x.Give==null || !Keeper42(x.Give))).ToArray();
                if(goalies.Length>0)return goalies.FirstOrDefault(x=>x.Add.Team>=0)??goalies.First();
            }
            var best=options.First();
            if(best.Add==null)return best;
            double hold=options.Where(x=>x.Add==null).Select(x=>x.Value).DefaultIfEmpty(0).Max();
            double margin(Move62 m)=>m.Give!=null?1.05:m.Fee>0?.8:m.Kind=="международный"?1.25:1.55;
            var a=Office62(t);
            string key="bid/"+a.Course+"/"+a.Board17?.Coach+"/";
            return options.Where(x=>x.Add!=null && x.Value>=hold && best.Value-x.Value<=Math.Min(margin(best),margin(x)))
                .OrderBy(x=>-Math.Log(Draw17(t,key+MoveId17(x)))*Math.Exp((best.Value-x.Value)*1.8))
                .ThenBy(MoveId17,StringComparer.Ordinal).FirstOrDefault()??best;
        }

        // Union of role, cost, development, fit and ready-now leaders. Do not
        // discard all keepers just because other positions have higher ratings.
        IEnumerable<Player> Short17(Snapshot62 s,IEnumerable<Player> candidates)
        {
            int t=s.Team;
            var pool=candidates.Where(x=>Eligible17(t,x)).ToArray();
            var chosen=new HashSet<Player>();
            foreach(var p in pool.Take(4))chosen.Add(p);
            foreach(var g in pool.GroupBy(x=>x.Position))
            {
                chosen.Add(g.First());
                chosen.Add(g.OrderBy(x=>x.Team<0?x.Wage:ExpectedCost419(x,t,s.Year)).First());
                var young=g.FirstOrDefault(x=>x.AgeIn(s.Year)<=24);
                if(young!=null)chosen.Add(young);
                chosen.Add(g.OrderByDescending(x=>EstimatedFit(x,t,ClubStyle(t))-MarketRating36(t,x)).First());
                if(g.Key=="Вратарь" && !s.Roster.Any(x=>Keeper42(x) && x.ReturnDay<=Day))
                    foreach(var p in g)chosen.Add(p);
            }
            return pool.Where(chosen.Contains);
        }

        double SystemFit17(Snapshot62 s,Player p)
        {
            if(Keeper42(p))return 0;
            int t=s.Team,style=ClubStyle(t);
            double diff=EstimatedFit(p,t,style)-MarketRating36(t,p);
            double unit=Special62(p,t,style<2);
            return .32*Measurements.Bound(diff,-6,6)+.11*Measurements.Bound(unit-76,-6,6);
        }

        double PublicMid17(Player p)
        {
            PublicBand36(p,out int lo,out int hi);
            return (lo+hi)*.5;
        }
    }
}
