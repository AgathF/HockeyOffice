using System;
using System.IO;
using System.Linq;
using HockeyOffice;
internal static class TrackingSampleCheck
{
    public static void Main(string[] args){
        var c=Career.New(0);
        using(var file=new StreamWriter(args[0])){
            int runs=args.Length>1?int.Parse(args[1]):48;
            for(int k=0;k<runs;k++){
                int home=runs==48?0:k%22;
                int away=runs==48?1:(home+1+(k/22)%21)%22;
                var m=c.CreateMatch(home,away,new[]{k%4,(k/4)%4},new Player[2],true,9209+k*271);
                while(m.NextPeriod()){}
                file.WriteLine(string.Join(",",m.Squad.Select(p=>p.Side.ToString()).ToArray()));
                file.WriteLine(Convert.ToBase64String(m.PositionFrames,0,720*PeriodGame.FrameSize));
            }
        }
    }
}
