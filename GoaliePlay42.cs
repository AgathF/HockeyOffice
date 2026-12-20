using System;
using System.Linq;
using static HockeyOffice.EpisodeSkills32;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        // Frozen on creation. A live match from an older save keeps its old rules.
        [System.ComponentModel.DefaultValue(false)]
        public bool GoaliePlay42 { get; set; }

        // A loose-puck outlet occupies the entire tick. No automatic shot or second pickup.
        private bool Outlet42(Random rng, MatchPlayer[][] units)
        {
            if (!GoaliePlay42 || !Experiment32 || !Episodes32.Pickup418 || !Episodes32.Delivery418 ||
                keepers32 == null || DrawPending || Owner >= 0 || (Running321 && rules?.Pending != null)) return false;
            int side = PuckX < 30 ? 0 : 1;
            var k = keepers32[side];
            double x = Forward(side,PuckX);
            if (EmptyNet[side] || k == null || !Episodes32[k].Available || x > 7 ||
                (x < 3 && Math.Abs(PuckY-14) > 3.3) || (x <= 3 && Math.Abs(PuckY-14)<1.1)) return false;
            double distance = Length(k.X-PuckX,k.Y-PuckY);
            if (distance > 4.2) return false;
            var rivals = units[1-side];
            double eta = distance / 3.6;
            double rivalTime = 6;
            for (int s=0; s<2; s++)
                foreach (var p in units[s])
                {
                    double t = Length(p.StartX-PuckX,p.StartY-PuckY)/(2+.035*p.Skating);
                    if (t < eta) return false;
                    if (s != side) rivalTime = Math.Min(t,rivalTime);
                }
            double pressure = Clamp(1-(rivalTime-eta)/1.8,0,1);
            var skill = Episodes32[k];
            double ability = .75*skill.Retrieve()+.25*skill.Value("g_concentration");
            double play = k.IceRole42?.Key=="stick" ? .79 : k.IceRole42?.Key=="safe" ? .19 : .46;
            MatchPlayer target=null, interceptor=null;
            double best=double.NegativeInfinity, risk=0, choice=0;
            foreach (var p in units[side])
            {
                double depth = Forward(side,p.X);
                double len = Length(p.X-PuckX,p.Y-PuckY);
                if (depth < 4 || depth >= 30 || len < 2 || len > 25) continue;
                // Don't send a pass through the back of the cage.
                if (x<=3 && Math.Abs(PuckY+(p.Y-PuckY)*(3-x)/(depth-x)-14)<1.35) continue;
                double danger=0;
                MatchPlayer cut=null;
                foreach (var d in rivals)
                {
                    double f = Clamp(((d.X-PuckX)*(p.X-PuckX)+(d.Y-PuckY)*(p.Y-PuckY))/(len*len),0,1);
                    double gap = Length(d.X-PuckX-f*(p.X-PuckX),d.Y-PuckY-f*(p.Y-PuckY));
                    double cover = Clamp((2.8+.07*f*len+.012*(d.LaneReading-78)-gap)/3.2,0,1);
                    if (cover>danger) { danger=cover; cut=d; }
                }
                double accuracy=Clamp(.944+.003*(ability-78)+.002*(p.PuckControl-78)-.006*len
                    -.38*danger-.13*pressure,.18,.98);
                double merit=accuracy+.003*depth+(p.Defender?.035:0);
                if (merit>best) { best=merit; target=p; interceptor=cut; risk=danger; choice=accuracy; }
            }
            if (target==null || choice<.45 || rng.NextDouble()>=Clamp(play+.004*(ability-78)-.24*pressure-.12*risk,.04,.94))
                return false;

            passChance=choice; passFrom=k; fromX=PuckX; fromY=PuckY; passTo=target; aimX=target.X; aimY=target.Y;
            bankWall=0; passCut=null;
            k.Recoveries++; k.PassesTried++; PassAttempts[side]++;
            ReboundSide=-1; PressuredRecovery=null;
            if (rng.NextDouble()<passChance)
            {
                passResult=1; k.PassesMade++; CompletedPasses[side]++;
                Hold(target); LastPass=k.Id; SecondPass=null;
            }
            else if (interceptor!=null && rng.NextDouble()<risk)
            {
                passResult=2; passCut=interceptor; interceptor.Takeaways++;
                Possession(1-side); Hold(interceptor);
            }
            else
            {
                passResult=3;
                Drop(aimX+(rng.NextDouble()-.5)*4,aimY+(rng.NextDouble()-.5)*4);
            }
            return true;
        }

        // Visibility at release. The strongest occlusion wins, with no additive stacking.
        private double Screen42(MatchPlayer shooter, MatchPlayer keeper, MatchPlayer[] attack,
            MatchPlayer[] defence, out string blocker)
        {
            blocker=null;
            if (!GoaliePlay42 || !Spatial || !Experiment32 || !Episodes32.Shot418 ||
                EmptyNet[keeper.Side] || attack==null || defence==null || Forward(shooter.Side,PuckX)>=57) return 0;
            var ice=IceFor322(keeper.Side);
            double dx=(PuckX-keeper.X)*ice.LengthScale, dy=(PuckY-keeper.Y)*ice.WidthScale, len=Length(dx,dy);
            if (len<2.5) return 0;
            double best=0;
            for(int i=0;i<2;i++)
                foreach(var p in i==0?attack:defence)
                {
                    if (p.Goalie || p.Id==shooter.Id) continue;
                    double px=(p.X-keeper.X)*ice.LengthScale, py=(p.Y-keeper.Y)*ice.WidthScale;
                    double along=(px*dx+py*dy)/len;
                    if (along<.45 || along>len-.75 || along>6) continue;
                    double gap=Math.Abs(px*dy-py*dx)/len;
                    double cover=Clamp(1-gap/.56,0,1)*Clamp((6-along)/4.5,0,1);
                    if (cover>best) { best=cover; blocker=p.Id; }
                }
            if (best==0) return 0;
            var g=Episodes32[keeper];
            double read=Set322?g.Value("g_concentration"):.55*g.Value("g_shot_read")+.45*g.Value("g_concentration");
            return best*Clamp(.155-.0018*(read-78),.10,.20);
        }
    }
}
