using System;
using System.Linq;
using HockeyOffice;
public class SimulationProbes
{
    static void Run(Career c,int home,int away,bool reserve,int samples){
        int[] styles={c.SystemFor(home),c.SystemFor(away)};var goalies=new Player[2];
        if(reserve){string first=c.Profile(away,styles[1],null,home).Starter;goalies[1]=c.Players.Where(p=>p.Team==away&&p.Position=="Вратарь"&&p.Name!=first).OrderByDescending(p=>p.Overall).First();}
        var hp=c.Profile(home,styles[0],null,home);var ap=c.Profile(away,styles[1],goalies[1],home);
        var f=Career.Forecast(hp,ap,true);int[] counts=new int[3];int hg=0,ag=0;
        for(int i=1;i<=samples;i++){var m=c.CreateMatch(home,away,styles,goalies,true,unchecked(i*81931));while(m.NextPeriod()){}int a=m.Regulation[0],b=m.Regulation[1];hg+=a;ag+=b;counts[a>b?0:a==b?1:2]++;}
        Console.WriteLine("{0} - {1}, {2}: {3:F1}/{4:F1}/{5:F1} -> {6:F1}/{7:F1}/{8:F1}, xG {9:F2}-{10:F2}, actual {11:F2}-{12:F2}",Hockey.Clubs[home],Hockey.Clubs[away],ap.Starter,100*f.HomeWin,100*f.Draw,100*f.AwayWin,100.0*counts[0]/samples,100.0*counts[1]/samples,100.0*counts[2]/samples,f.HomeGoals,f.AwayGoals,(double)hg/samples,(double)ag/samples);
    }
    public static void RunScenarios(int n){var c=Career.New(0);Run(c,2,16,false,n);Run(c,16,2,false,n);Run(c,0,2,false,n);Run(c,0,2,true,n);Run(c,1,18,false,n);Run(c,18,1,false,n);}
}