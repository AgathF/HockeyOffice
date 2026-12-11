using System;
using System.Linq;
using HockeyOffice;

internal static class TravelSampleCheck
{
    // Matched pairs: only the visitors' clock and travel fatigue differ. No home-ice bonus change.
    public static void Main(string[] args){
        int runs=args.Length==0?100:int.Parse(args[0]);
        int[][] routes={new[]{0,6},new[]{0,7},new[]{6,0},new[]{7,0}};
        foreach(int rest in new[]{-1,0,1,3,7}){
            double goals=0,against=0,forecast=0,efficiency=0;
            foreach(var pair in routes){
                int home=pair[1],away=pair[0];var c=Career.New(away);c.BargainingSeed=42191;
                var group=c.Players.Where(p=>p.Team==away).ToArray();
                foreach(var p in group){
                    if(rest<0)p.LocationClub=home;
                    else p.Relocate(home);
                    for(int d=0;d<rest;d++){p.Acclimate();p.Fatigue=Math.Max(0,p.Fatigue-12);}
                }
                efficiency+=group.Average(p=>p.Efficiency());
                var systems=new[]{c.SystemFor(home),c.SystemFor(away)};
                var odds=Career.Forecast(c.Profile(home,systems[0],null,home),c.Profile(away,systems[1],null,home),true);
                forecast+=odds.AwayGoals;
                for(int n=0;n<runs;n++){
                    var game=c.CreateMatch(home,away,systems,new Player[2],true,7501+n*2741+away*353+home);
                    game.Stage=1;while(game.NextPeriod()){}
                    goals+=game.Regulation[1];against+=game.Regulation[0];
                }
            }
            Console.WriteLine("Rest {0} n={1} efficiency={2:F4} forecast={3:F3} scored={4:F3} allowed={5:F3}",
                rest,runs*routes.Length,efficiency/routes.Length,forecast/routes.Length,goals/(runs*routes.Length),against/(runs*routes.Length));
        }
    }
}
