using System;
using System.IO;
using System.Linq;
using static HockeyOffice.TacticalSmoke42;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        sealed class DecisionRoll42 : Random
        {
            readonly double first;
            int n;
            public DecisionRoll42(double choice){first=choice;}
            public override double NextDouble(){return n++==0?first:.23;}
        }

        internal static void TestEpisodes42(string home)
        {
            var c=Career.New(0,42191);
            var team=c.ClubSelection();
            int away=Hockey.DefaultOpponent(c.Club);
            var p=team.Forwards.First();
            var d=team.Defenders.First();
            c.SetOrder42(p,0,"sniper");c.SetOrder42(p,1,"creator");c.SetOrder42(p,2,"check");
            c.SetOrder42(d,0,"home");
            var m=c.CreateMatch(c.Club,away,new[]{c.Style,2},new Player[2],true,42191);
            var u=Enumerable.Range(0,2).Select(side=>m.Squad.Where(x=>x.Side==side && !x.Goalie)
                .OrderBy(x=>x.Defender?3+x.Order:x.Order<3?x.Order:100+x.Order).Take(5).ToArray()).ToArray();
            var k=Enumerable.Range(0,2).Select(side=>m.Squad.First(x=>x.Side==side && x.Goalie)).ToArray();
            var a=u[0].First(x=>x.Id==p.Id);
            var b=u[0].First(x=>x.Id==d.Id);
            Check(m.Squad.All(x=>x.IceRole42!=null) && a.IceRole42.Key=="sniper" && b.IceRole42.Key=="home","same assignment engine for both clubs");
            var other=m.Squad.First(x=>x.Side==1 && !x.Goalie);
            m.PrepareUnits32(u,k,1);
            Check(a.IceRole42.Key=="creator","power play switch");
            m.PrepareUnits32(u,k,0);
            Check(a.IceRole42.Key=="check","penalty kill switch");
            m.PrepareUnits32(u,k,-1);
            Check(a.IceRole42.Key=="sniper","return to even strength");
            m.DrawPending=false;
            double PassCase(string code)
            {
                a.IceRole42=Tactic42.Find(p.Position,code);
                m.passResult=0;m.passFrom=null;m.passTo=null;m.passCut=null;
                for(int i=0;i<5;i++)
                {
                    u[0][i].X=49-i; u[0][i].Y=6+i*4;u[1][i].X=26-i;u[1][i].Y=8+i*3;
                }
                a.X=50;a.Y=13;m.Hold(a);
                double pass=m.ChoosePass42(a,m.Systems[0]==0?.78:.66);
                var result=m.SpatialPossession(new DecisionRoll42(.66),u,-1);
                Console.WriteLine(code+" pass={0:F3} carrier={1} passResult={2} shotWeight={3:F3}",pass,m.Carrier,m.passResult,m.Attempt42(a));
                Check(result==0 && (code=="creator"?m.passResult==1 && m.Carrier!=a.Id:m.passResult==0 && m.Carrier==a.Id),code+" spatial possession");
                return pass;
            }
            double s=PassCase("sniper");double creator=PassCase("creator");
            Check(s<creator,"shot or pass decision, fixed roll");
            var shooter=Tactic42.Find(p.Position,"sniper");
            var playmaker=Tactic42.Find(p.Position,"creator");
            a.IceRole42=shooter;
            var shot=m.Episodes32.Shot(a,k[1],50,12,2,17,true,false,.1,80,80);
            a.IceRole42=playmaker;
            var same=m.Episodes32.Shot(a,k[1],50,12,2,17,true,false,.1,80,80);
            Check(same.Xg==shot.Xg && same.Adjusted==shot.Adjusted,"same execution and xG at identical coordinates");
            var mate=u[0].First(x=>x!=a && !x.Defender);
            mate.IceRole42=shooter;double feed=m.Route42(a,mate,52,16,.55);
            mate.IceRole42=Tactic42.Find(p.Position,"check");
            Check(feed>m.Route42(a,mate,52,16,.55),"recipient weighting");
            m.Owner=0;m.Carrier=mate.Id;
            double Aim(MatchPlayer x,string role,out double y)
            {
                x.IceRole42=Tactic42.Find(x.Defender?d.Position:p.Position,role);
                double tx=x.Defender?41:48;y=6;
                m.Aim42(x,u[x.Side],-1,47,10,ref tx,ref y);
                return tx;
            }
            double y1,y2;
            double deep=Aim(b,"home",out y1),rush=Aim(b,"attack",out y2);
            Console.WriteLine("D home={0:F2},{1:F2} attack={2:F2},{3:F2}",deep,y1,rush,y2);
            Check(rush>deep && y1!=y2,"defence pinch");
            double net=Aim(a,"screen",out y1),cover=Aim(a,"check",out y2);
            Console.WriteLine("F screen={0:F2},{1:F2} check={2:F2},{3:F2}",net,y1,cover,y2);
            Check(net>cover && Math.Abs(y1-14)<Math.Abs(y2-14),"net drive and cover");
            m.Owner=1;
            double high=Aim(a,"hunt",out y1),low=Aim(a,"check",out y2);
            Check(Length(high-47,y1-10)<Length(low-47,y2-10),"forecheck pressure");
            m.Owner=-1;
            Aim(a,"power",out y1);Aim(a,"flex",out y2);
            Check(y1>y2,"loose puck pursuit");
            double depth=3.7,angle=14.5;
            k[1].IceRole42=Tactic42.Find("Вратарь","challenge");
            m.Guard42(k[1],12,16,ref depth,ref angle);
            double far=depth;depth=3.7;k[1].IceRole42=Tactic42.Find("Вратарь","deep");
            m.Guard42(k[1],12,16,ref depth,ref angle);
            Check(far>depth,"keeper position");
            k[1].IceRole42=Tactic42.Find("Вратарь","safe");double leave=m.LeaveNet42(1);
            k[1].IceRole42=Tactic42.Find("Вратарь","stick");
            Check(leave<m.LeaveNet42(1),"decision on long dump");
            double Effort(string key)
            {
                var player=new MatchPlayer{IceSeconds=5};
                player.LoadTactics42(new LiveSkill418{Even42=key});
                player.UseOrder42(-1,-1,false);return player.WorkFactor42;
            }
            Check(Effort("hunt")>Effort("check"),"energy cost");
            var live=c.CreateMatch(c.Club,away,new[]{c.Style,2},new Player[2],true,4019);
            Check(c.PlaySlice(live,40) && live.ClockSeconds==40,"40 seconds with rule engine");
            c.SetOrder42(p,0,"hunt");
            string file=Path.Combine(home,"live.xml");
            Saves.Write(c,file);
            var copy=Saves.Read(file);
            var restored=copy.Games.Last(g=>g.Home==c.Club && g.Away==away && g.Period<3);
            Check(restored.Live418.Single(x=>x.Id==p.Id).Even42=="sniper" && copy.FindPro(p.Id).Order42(0)=="hunt","frozen game, next game order separate");
            live.Step(5);restored.Step(5);
            Check(live.Carrier==restored.Carrier && live.PuckX==restored.PuckX && live.PuckY==restored.PuckY &&
                live.Live418.Select(v=>v.Work42).SequenceEqual(restored.Live418.Select(v=>v.Work42)) &&
                live.Score.SequenceEqual(restored.Score),"identical continuation after save");
        }
    }
}
