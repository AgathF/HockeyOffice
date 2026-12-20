using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Rc7Ice
    {
        static void Check(bool ok,string part)
        {
            if(!ok) throw new InvalidDataException("RC7 · эпизод · "+part);
        }

        internal static void Run(Career c)
        {
            // One loose puck behind the net, five seconds before and after the save.
            var m=GoalieDemo322.Setup(c,0);
            var f=m.Squad.First(p=>!p.Goalie && p.Side==1);
            var k=m.Squad.First(p=>p.Goalie && p.Played && p.Side==0);
            var a=m.Episodes32[f]; var b=m.Episodes32[k];
            var v=c.Players.Single(p=>p.Id==f.Id).Profile31;
            var g=c.Players.Single(p=>p.Id==k.Id).Profile31;
            bool Eq(double x,double y)=>Math.Abs(x-y)<1e-8;
            Check(v.Points.Length==24 && g.Points.Length==17 &&
                Eq(a.Receive(),.85*v.Mark("reception")+.15*v.Mark("off_puck")) &&
                Eq(a.Finish(2,true),.63*v.Mark("finishing")+.29*v.Mark("reception")+.08*v.Mark("concentration")) &&
                Eq(a.Support(),(35*v.Mark("teamwork")+24*v.Mark("hockey_sense")+21*v.Mark("puck_battle")+13*v.Mark("acceleration"))/93.0),
                "приём, бросок после перевода и поддержка");
            Check(Eq(a.Readiness(1800,0),EpisodeSkills32.Residual(.62*v.Mark("endurance")+.38*v.Recovery344-78)) &&
                Eq(b.Readiness(1800,0),EpisodeSkills32.Residual(.65*g.Mark("g_endurance")+.35*g.Recovery344-78)) &&
                Eq(b.Retrieve(),.55*g.Mark("g_behind_net")+.45*g.Mark("g_stick")) &&
                Eq(b.Save(2,7,true,false,true),.55*g.Mark("g_hands")+.25*g.Mark("g_reaction")+.20*g.Mark("g_concentration")),
                "нагрузка, подбор и занятая позиция");
            foreach(var side in new[]{"L","R","?"})
            {
                var test=new EpisodeSkills32(g,side,b.Map);
                Check(Eq(test.Solo(true,1),test.Solo(true,-1)) &&
                    Eq(test.Solo(true,1)-test.Solo(false,0),.6*(g.Mark("g_shootout")-g.Mark("g_breakaway"))+
                        .2*(g.Mark("g_hands")-g.Mark("g_pads"))),"сторона ловушки и цель");
            }
            var copy=Saves.ReadOfficial41(Saves.PackOfficial41(m));
            var track=copy.PositionFrames;
            var snap=copy.Live418.Single(s=>s.Id==k.Id);
            Check(snap.Schema344==3 && snap.Recovery344==g.Recovery344 && snap.Points.SequenceEqual(g.Points),
                "снимок вратаря");
            m.Step(5); copy.Step(5);
            var play=m.PlayAt322(1);
            Check(play!=null && play.Contact>0 && play.Release>play.Contact && play.Back>play.Release &&
                copy.PlayAt322(1)?.Back==play.Back && copy.Carrier==m.Carrier &&
                copy.PositionFrames.SequenceEqual(m.PositionFrames),"возврат и продолжение из снимка");
            copy.Period=3;
            c.Games.Add(copy);
            try
            {
                var view=Projection.Replay(c,Projection.GameId(copy));
                string json=Wire.Json().Serialize(view);
                Check(view!=null && !json.Contains("Live418") && !json.Contains("Recovery344") &&
                    !json.Contains("g_hands"),"закрытые поля повтора");
            }
            finally { c.Games.Remove(copy); }
            bool rejected=false;
            try { new EpisodeSkills32(new LiveSkill418{Schema344=1,Points=v.Points,Recovery344=78},false,null); }
            catch(InvalidDataException) { rejected=true; }
            Check(rejected,"24 поля схемы 1");
            Console.WriteLine("PASS RC7 ice · 24/17, readiness, hands, live snapshot, return {0} ms, replay",play.Back);
        }
    }
}
