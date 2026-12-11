using System;
using System.Linq;
namespace HockeyOffice
{
    internal static class Calibration
    {
        static readonly double[][] Data=LeagueData.ReadRows("TeamCalibration.csv").Select(row=>row.Skip(1).Select(LeagueData.Number).ToArray()).ToArray();
        internal static double TiedPace {get{return Data[0][10];}}
        internal static double Goals(SideProfile attack,SideProfile opponent,int home)
        {
            var a=Data[attack.Team];var d=Data[opponent.Team];
            double difference=attack.Attack-a[4]-.65*(opponent.Defence-d[5])-.35*(opponent.Goalie-d[6]);
            double pace=Math.Sqrt((attack.Tempo/a[7])*(opponent.Tempo/d[7]));
            double special=Career.ExpectedSpecialFactor(Math.Exp((attack.PowerPlay-opponent.PenaltyKill)/100.0));
            double normal=Career.ExpectedSpecialFactor(Math.Exp((a[8]-d[9])/100));
            return Math.Max(.35,Math.Min(8,Math.Exp(a[0]+home*a[1]+a[2]+d[3]+difference/40)*pace*special/normal));
        }
    }
}