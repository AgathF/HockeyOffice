using System;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check028(){
            var c=Career.New(0);
            Expect(c.Players.All(p=>p.Id!="sim100435") && c.Players.Any(p=>p.Id=="sim100056"),"one registered Sam Anas");
            Expect(Hockey.Teams.All(t=>c.Payroll(t)<=950),"opening payroll fits the cap after salary assessment");
            var commercial=c.Players.Single(p=>p.Id=="sim100079");
            Expect(commercial.Wage==124 && c.CapCharge(commercial)==100,"guaranteed commercial income distinct from cap charge");
            var x=new MatchPlayer{Id="1",Name="А",Played=true,Goals=1,Assists=2};
            var y=new MatchPlayer{Id="2",Name="Б",Played=true,Defender=true,Goals=2,Assists=1};
            var regular=new PeriodGame{Stage=1,Period=3};regular.Squad.AddRange(new[]{x,y});
            var playoff=new PeriodGame{Stage=2,Period=3};playoff.Squad.Add(new MatchPlayer{Id="3",Name="В",Played=true,Goals=8});
            var awards=SeasonHonours.Rows(new[]{regular,playoff}).ToArray();
            Expect(awards.Single(r=>r[0]=="Бомбардир")[1]=="А, Б" && awards.Single(r=>r[0]=="Снайпер")[1]=="Б","regular season, ties and defensive award");
            var m=c.CreateMatch(0,new[]{0,2},new Player[2],true,7261);m.Stage=1;while(m.NextPeriod()){}
            var copy=c.CreateMatch(0,new[]{0,2},new Player[2],true,7261);copy.Stage=1;while(copy.NextPeriod()){}
            m.MatchCoaches=new[]{"А","Б"};copy.MatchCoaches=new[]{"В","Г"};
            var impact=CoachImpact.Rows(new[]{m,copy}).ToArray();
            Expect(impact.Length==4 && impact.All(r=>double.Parse(r[1])>55 && Math.Abs(double.Parse(r[2]))<.001),"identical shifts have zero contextual coaching difference");
        }
    }
}
