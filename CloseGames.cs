using System;
namespace HockeyOffice
{
    internal static class CloseGames
    {
        internal static MatchOdds Forecast(double home,double away,double tiedPace)
        {
            const int size=65,center=32;
            var diff=new double[size];var next=new double[size];
            double hp=Math.Exp(-home*5/6);
            for(int i=0;i<30;i++){
                double ap=Math.Exp(-away*5/6);
                for(int j=0;j<30;j++){diff[center+i-j]+=hp*ap;ap*=away*5/6/(j+1);}
                hp*=home*5/6/(i+1);
            }
            var odds=new MatchOdds{HomeGoals=home*5/6,AwayGoals=away*5/6};
            for(int tick=0;tick<20;tick++){
                Array.Clear(next,0,size);
                double pace=(1-(1-tiedPace)*diff[center])/120;
                odds.HomeGoals+=home*pace;odds.AwayGoals+=away*pace;
                for(int k=1;k<size-1;k++){
                    double scale=(k==center?tiedPace:1)/120;
                    next[k]+=diff[k]*(1-(home+away)*scale);next[k+1]+=diff[k]*home*scale;next[k-1]+=diff[k]*away*scale;
                }
                var swap=diff;diff=next;next=swap;
            }
            odds.Draw=diff[center];
            for(int k=0;k<center;k++){odds.AwayWin+=diff[k];odds.HomeWin+=diff[center+1+k];}
            return odds;
        }
    }
}