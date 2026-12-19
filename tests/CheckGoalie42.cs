using System;
using System.IO;
using System.Linq;
using static HockeyOffice.TacticalSmoke42;

namespace HockeyOffice
{
    internal static class CheckGoalie42
    {
        public static void Main()
        {
            string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            PeriodGame.GoalieCases42(dir);
        }
    }

    public partial class PeriodGame
    {
        sealed class RollGK : Random
        {
            readonly double[] rolls; int n;
            public RollGK(params double[] a){rolls=a;}
            public override double NextDouble(){return n<rolls.Length?rolls[n++]:.5;}
        }

        internal static void GoalieCases42(string dir)
        {
            var c=Career.New(0,42191);
            Func<int,PeriodGame> game=seed=>c.CreateMatch(c.Club,Hockey.DefaultOpponent(c.Club),new[]{c.Style,2},new Player[2],true,seed);
            var m=game(42191);
            Check(m.GoaliePlay42,"new game");
            // Exercise the unmodified outlet for in-progress GK1 saves.
            m.IceRules322=League322.Legacy;
            var u=Enumerable.Range(0,2).Select(s=>m.Squad.Where(p=>p.Side==s&&!p.Goalie).Take(5).ToArray()).ToArray();
            var k=Enumerable.Range(0,2).Select(s=>m.Squad.First(p=>p.Side==s&&p.Goalie)).ToArray();
            m.PrepareUnits32(u,k,-1); m.DrawPending=false;
            foreach(var p in u.SelectMany(a=>a)) {p.X=p.StartX=32;p.Y=p.StartY=6;}
            var d=u[0][0]; var other=u[1][0];
            k[0].X=4;k[0].Y=14; d.X=13;d.Y=14;
            k[0].IceRole42=Tactic42.Find("Вратарь","stick");
            m.Drop(4,14);
            m.SpatialPossession(new RollGK(0,0),u,-1);
            Check(m.Carrier==d.Id && m.passFrom==k[0] && m.passResult==1 && m.LastPass==k[0].Id &&
                m.CompletedPasses[0]==1 && k[0].PassesMade==1,"goalie to teammate");
            m.CreditPasses(u[0],d);
            Check(k[0].Assists==1,"goalie eligible for assist");
            m.Drop(4,14);other.X=8;other.Y=14;
            Check(m.Outlet42(new RollGK(0,.999,0),u) && m.Carrier==other.Id && m.passResult==2 &&
                k[0].PassesTried==2 && k[0].PassesMade==1 && other.Takeaways==1 && m.LastPass==null,"interception");
            m.Drop(4,14);other.Y=6;
            Check(m.Outlet42(new RollGK(0,.999),u)&&m.Owner<0&&m.passResult==3,"missed outlet");
            m.Drop(4,14);m.EmptyNet[0]=true;
            Check(!m.Outlet42(new RollGK(0),u),"empty net");
            m.EmptyNet[0]=false;m.DrawPending=true;
            Check(!m.Outlet42(new RollGK(0),u),"whistle");
            m.DrawPending=false;m.Drop(2,20);
            Check(!m.Outlet42(new RollGK(0),u),"outside puck handling area");
            m.Drop(4,14);k[0].IceRole42=Tactic42.Find("Вратарь","safe");
            Check(!m.Outlet42(new RollGK(.43),u),"cautious goalie stays");
            m.passResult=0; m.LastPass=null;
            k[1].X=56;k[1].Y=14;d.X=44;d.Y=14;m.Hold(d);
            LocatedShot Fire()
            {
                m.ResolveShot(new RollGK(.99),25,0,d,k[1],.09,out string log,u[1],u[0]);
                return m.ShotLog.Last();
            }
            var open=Fire();var mate=u[0][1];mate.X=54;mate.Y=14;
            var screened=Fire();
            Check(open.ScreenBy42==null && screened.ScreenBy42==mate.Id && screened.Chance>open.Chance &&
                m.Episodes32.Forecasts[open].Xg==m.Episodes32.Forecasts[screened].Xg,"obstruction changes execution, baseline unchanged");
            Console.WriteLine("Fixed shot {0:P2} -> {1:P2}",open.Chance,screened.Chance);
            other.X=54;other.Y=14; Check(Fire().Chance==screened.Chance,"no stacking");
            mate.X=57;Check(Fire().ScreenBy42==other.Id,"defensive screen");
            other.Y=15;Check(Fire().Chance==open.Chance,"off axis and behind keeper ignored");
            m.GoaliePlay42=false;mate.X=54;Check(Fire().Chance==open.Chance,"legacy match");
            m.GoaliePlay42=true;m.EmptyNet[1]=true;Check(Fire().ScreenBy42==null,"no keeper no screen");
            var live=game(4331);
            Check(c.PlaySlice(live,40),"start live");
            var path=Path.Combine(dir,"gk.xml");Saves.Write(c,path);
            var copy=Saves.Read(path).Games.Last(x=>x.Home==live.Home&&x.Away==live.Away&&x.Period<3);
            Check(copy.GoaliePlay42,"GK1 saved");
            live.Step(5);copy.Step(5);
            Check(live.Carrier==copy.Carrier&&live.PuckX==copy.PuckX&&live.Score.SequenceEqual(copy.Score),"resume");
            for(int n=0;n<720 && live.Period<3;n++) live.Step(5);
            Console.WriteLine("In play: {0} attempts, {1} completed, {2} screened of {3} shots",
                live.Squad.Where(p=>p.Goalie).Sum(p=>p.PassesTried),live.Squad.Where(p=>p.Goalie).Sum(p=>p.PassesMade),
                live.ShotLog.Count(x=>x.ScreenBy42!=null),live.ShotLog.Count);
            Check(live.ShotDetails().Any(),"shot details");
        }
    }
}
