using System;
using System.Linq;
using HockeyOffice;

public static class ModelComparisonCheck
{
    // Build separately against each released executable. Inputs mirror the same 11 pairings.
    public static void Main(string[] args){
        int runs=args.Length==0?64:int.Parse(args[0]);
        var c=Career.New(0);
        int n=0,hg=0,ag=0,hwin=0,draw=0,shots=0;double expH=0,expA=0,expW=0,expD=0,error=0,variance=0;
        for(int club=0;club<22;club++){
            int away=(club+(args.Length>1?int.Parse(args[1]):11))%22;
            var styles=new[]{c.SystemFor(club),c.SystemFor(away)};
            var forecast=Career.Forecast(c.Profile(club,styles[0],null,club),c.Profile(away,styles[1],null,club),true);
            int localHome=0,localAway=0,localTies=0,localWins=0;
            for(int i=0;i<runs;i++){
                var m=c.CreateMatch(club,away,styles,new Player[2],true,42101*i+13*club+(args.Length>2?int.Parse(args[2]):0));
                m.Stage=1;while(m.NextPeriod()){}
                int h=m.Regulation[0],a=m.Regulation[1];localHome+=h;localAway+=a;
                if(h>a)localWins++;if(h==a)localTies++;
                shots+=m.ShotLog.Count(s=>s.Second<=3600);variance+=(h+a)*(h+a);n++;
            }
            if(args.Length>3)Console.WriteLine("{0}-{1}: {2:F1} {3:F1} vs {4:F1} {5:F1}",club,away,(double)localHome/runs,(double)localAway/runs,forecast.HomeGoals,forecast.AwayGoals);
            hg+=localHome;ag+=localAway;draw+=localTies;hwin+=localWins;
            expH+=forecast.HomeGoals*runs;expA+=forecast.AwayGoals*runs;
            expW+=forecast.HomeWin*runs;expD+=forecast.Draw*runs;
            error+=Math.Abs(localHome-runs*forecast.HomeGoals)+Math.Abs(localAway-runs*forecast.AwayGoals);
        }
        Console.WriteLine("n={0} home={1:F3} away={2:F3} total={3:F3} shots={4:F3} W={5:F2} D={6:F2} L={7:F2} MAEteam={8:F3} SEtotal={9:F3}",n,(double)hg/n,(double)ag/n,(double)(hg+ag)/n,(double)shots/n,100.0*hwin/n,100.0*draw/n,100.0*(n-draw-hwin)/n,error/(2*n),Math.Sqrt((variance/n-Math.Pow((double)(hg+ag)/n,2))/(n-1)));
        Console.WriteLine("forecast home={0:F3} away={1:F3} total={2:F3} W={3:F2} D={4:F2} L={5:F2}",expH/n,expA/n,(expH+expA)/n,100*expW/n,100*expD/n,100*(n-expD-expW)/n);
    }
}

