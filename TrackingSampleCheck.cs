using System;
using System.IO;
using System.Linq;
using HockeyOffice;
internal static class TrackingSampleCheck
{
    public static void Main(string[] args){
        var c=Career.New(0);
        using(var file=new StreamWriter(args[0])){
            for(int k=0;k<48;k++){
                var m=c.CreateMatch(0,new[]{k%4,(k/4)%4},new Player[2],true,9209+k*271);
                while(m.NextPeriod()){}
                file.WriteLine(string.Join(",",m.Squad.Select(p=>p.Side.ToString()).ToArray()));
                file.WriteLine(Convert.ToBase64String(m.PositionFrames,0,720*PeriodGame.FrameSize));
            }
        }
    }
}
