using System;
using System.Collections.Generic;
using System.Linq;
using static HockeyOffice.EpisodeSkills32;

namespace HockeyOffice
{
    internal sealed class ShotEstimate32
    {
        internal int For, Against;
        internal double Xg, Base, Adjusted;
        internal bool Extra, Lateral;
    }

    // Prior from pre-start aggregate rows of the local game. No post-start season or NHL coefficients.
    internal static class ShotQuality32
    {
        internal static readonly int Players, Goals, Shots;
        internal static readonly double Prior;
        static ShotQuality32()
        {
            var ids=new HashSet<string>();
            foreach(var r in LeagueData.ReadRows("PlayerRates.csv"))
            {
                if(r[1]!="2025" || r[6]!="" || r[5]=="" || int.Parse(r[5])<=0) continue;
                int g=int.Parse(r[3]), shots=int.Parse(r[5]);
                if(g<0 || g>shots || !ids.Add(r[0])) throw new InvalidOperationException("Проверьте PlayerRates за 2025 год.");
                Goals+=g; Shots+=shots;
            }
            Players=ids.Count;
            if(Goals<=0 || Goals>=Shots) throw new InvalidOperationException("Недостаточно данных КХЛ.");
            Prior=(double)Goals/Shots;
        }

        // Conditional on a logged shot on target against a keeper. No shooter or keeper ratings here.
        // Shape reuses the engine's danger zones, geometry and neutral lateral/rebound terms.
        internal static double Estimate(double x,double lane,double startLane,bool pass,bool rebound,
                                        int difference,double danger)
        {
            double ahead=57-x, distance=Math.Sqrt(ahead*ahead+lane*lane);
            double angle=Math.Atan2(Math.Abs(lane),Math.Max(.5,ahead));
            double cross=pass && startLane*lane<0 ? Clamp((Math.Abs(startLane-lane)-3)/16,0,1) : 0;
            double offset=Math.Log(danger)+Clamp((12-distance)*.015-.18*angle,-.55,.30)
                +.35*cross+(rebound?.30:0)+.07*Clamp(difference,-2,2);
            return Odds(Prior,offset);
        }
    }

    internal sealed class EpisodeTotals32
    {
        internal int Seconds, Attempts, Completed, Cross, Exits, BoardLoss, DrawWins, Retained, Recoveries;
        internal int Shots, Goals, Frozen, Rebounds;
        internal double Xg;
        internal double? Rate60 { get { return Seconds==0 ? (double?)null : Xg*3600/Seconds; } }
    }

    // Frozen inputs exist only while an offline match is live. No scout reports or potential.
    public sealed class LiveSkill418
    {
        public string Id, Map;
        // Host-only. An absent version is never interpreted as a 24-field skater.
        public int Schema344, Recovery344;
        public byte[] Points;
        public long Prior;
        public double Fit;
        public string Even42, Power42, Kill42, PowerAlt42, KillAlt42;
        public int Work42;
        public int Initiative342=50;
    }
    public partial class MatchPlayer
    {
        internal double Fit418=1;
        internal double SpeedDelta342, BurstDelta342, TurnDelta342;
        // The match already holds the skating mean with body and readiness.
        // Replace just its skill component, preserving both contextual terms.
        internal void SplitSkating342(EpisodeSkills32 v)
        {
            if(Goalie || !v.Available) return;
            double top=v.Value("speed"), burst=v.Value("acceleration"), turn=v.Value("agility");
            int mean=Skills341.Round((top+burst+turn)/3);
            SpeedDelta342=Fit418*(top-mean);
            BurstDelta342=Fit418*(burst-mean);
            TurnDelta342=Fit418*(turn-mean);
        }
    }
    public partial class PeriodGame
    {
        public LiveSkill418[] Live418;
        public bool ShouldSerializeLive418() { return Period<3 && Live418!=null; }
    }

    internal sealed class EpisodeModel32
    {
        readonly PeriodGame game;
        readonly Dictionary<MatchPlayer,EpisodeSkills32> profiles=new Dictionary<MatchPlayer,EpisodeSkills32>();
        internal readonly bool Apply;
        internal bool UnitsEnabled418=true;
        internal bool Route418=true, Delivery418=true, Pickup418=true, Draw418=true, Shot418=true, Loose418=true;
        internal int Dangerous418, Entries418, Pickups418;
        internal readonly Dictionary<LocatedShot,ShotEstimate32> Forecasts=new Dictionary<LocatedShot,ShotEstimate32>();
        internal readonly EpisodeTotals32[,] Totals=new EpisodeTotals32[2,4];
        internal readonly int[] Counts=new int[2];
        internal bool Extra;
        internal int PlanChanges;
        internal void AddKeeper88(MatchPlayer p,LiveSkill418 frozen)
        {
            profiles.Add(p,new EpisodeSkills32(frozen,true,p.Grip321));
        }
        internal EpisodeSkills32 this[MatchPlayer p] { get { return profiles[p]; } }

        internal EpisodeModel32(Career career,PeriodGame match,bool apply)
        {
            if(match.Episodes32!=null || match.ClockSeconds!=0 || match.Period!=0 || !match.Running321)
                throw new InvalidOperationException("Для сравнения нужен новый матч.");
            game=match;
            Apply=apply;
            for(int i=0;i<2;i++) for(int j=0;j<4;j++) Totals[i,j]=new EpisodeTotals32();
            var players=career.MatchPool73(game.Home).ToDictionary(p=>p.Id,StringComparer.Ordinal);
            foreach(var p in match.Squad)
            {
                var player=players[p.Id];
                if(player.Profile31!=null && player.Profile31.Goalie!=p.Goalie)
                    throw new System.IO.InvalidDataException("Амплуа не совпадает с профилем матча.");
                var s=new EpisodeSkills32(player.Profile31,PublicPositions32.Hand(career,player),
                    PublicPositions32.Recorded(career,player));
                profiles.Add(p,s);
                if(!apply || player.Profile31==null) continue;
                // Keep the public side in the match copy, without modifying the permanent card.
                p.Grip321=s.Hand=="?" ? null : s.Hand;
                if(p.Goalie) continue;
                p.SplitSkating342(s);
                p.PowerSkill=SpecialMark(p.PowerSkill,s.Special(true,p.Defender));
                p.KillSkill=SpecialMark(p.KillSkill,s.Special(false,p.Defender));
            }
            if(match.Units418!=null) match.Live418=match.Squad.Select(p=>{
                var v=players[p.Id].Profile31;
                return new LiveSkill418 { Id=p.Id, Map=this[p].Map, Schema344=EpisodeSkills32.Schema344,
                    Recovery344=v?.Recovery344??0, Points=v==null?null:(byte[])v.Points.Clone(),
                    Prior=v?.Missing341??0, Fit=p.Fit418, Initiative342=v?.Decisiveness342??50 };
            }).ToArray();
            match.Episodes32=this;
        }

        internal EpisodeModel32(PeriodGame match)
        {
            game=match; Apply=true;
            for(int i=0;i<2;i++) for(int j=0;j<4;j++) Totals[i,j]=new EpisodeTotals32();
            if(match.Live418==null || match.Live418.Length!=match.Squad.Count ||
                match.Live418.Any(x=>x==null || string.IsNullOrEmpty(x.Id)) ||
                match.Live418.Select(x=>x.Id).Distinct().Count()!=match.Live418.Length)
                throw new System.IO.InvalidDataException("Повреждён состав матча.");
            var frozen=match.Live418.ToDictionary(x=>x.Id);
            foreach(var p in match.Squad)
            {
                if(!frozen.TryGetValue(p.Id,out var v) || !(v.Fit>0 && v.Fit<4) ||
                    v.Initiative342<1 || v.Initiative342>99 || !Skills31.ValidMap(v.Map) ||
                    !Skills31.Hand(p.Grip321) || v.Points!=null && v.Points.Any(x=>x<1 || x>99))
                    throw new System.IO.InvalidDataException("Повреждён профиль матча.");
                profiles.Add(p,new EpisodeSkills32(v,p.Goalie,p.Grip321));
                p.Fit418=v.Fit;
                p.LoadTactics42(v);
                p.SplitSkating342(profiles[p]);
            }
            match.Episodes32=this;
        }
        // Compare permanent skills to permanent baselines. Condition already affects the action.
        double Raw(MatchPlayer p,double mark) => game.Units418==null?mark:mark/p.Fit418;
        double Load(MatchPlayer p) => this[p].Readiness(p.IceSeconds,game.Units418==null?p.Wear:0);

        internal static int SpecialMark(int old,double role)
        {
            // The original unit grade is in tenths of a point. Preserve the coach's main signal.
            return (int)Math.Round(.70*old+.30*role*10);
        }

        internal int State(int side)
        {
            if(Extra) return 3;
            return Counts[side]==Counts[1-side]?0:Counts[side]>Counts[1-side]?1:2;
        }

        internal void Begin(MatchPlayer[][] units)
        {
            Counts[0]=units[0].Length;
            Counts[1]=units[1].Length;
            Extra=game.EmptyNet[0] || game.EmptyNet[1];
            for(int i=0;i<2;i++) Totals[i,State(i)].Seconds+=5;
        }

        internal static int Place(MatchPlayer p,int n,int count)
        {
            if(p.Defender && count==2) return 3+(p.Side==0?n:1-n);
            if(!p.Defender && count==3) return p.Side==0?n:2-n;
            return -1;
        }

        internal double Pass(MatchPlayer from,MatchPlayer to,MatchPlayer cut,double x,double y,
            double risk,bool bank,int slot,double old,out double weight)
        {
            var a=this[from]; var b=this[to];
            weight=1;
            if(!a.Available || !b.Available) return old;
            double wall=b.Wall(to.Side,y);
            double wing=Lane(to.Side,y), start=Lane(to.Side,from.Y);
            double cross=start*wing<0 && Math.Abs(start-wing)>3 ? 1:0;
            double route=Clamp((Forward(to.Side,x)-Forward(from.Side,from.X))/20,-1,1);
            // Choice rewards open players, a possible one-timer and the value of the next location.
            // Pair familiarity (PassAdjustment) is already in old, so it isn't added a second time.
            double outlet=Residual(b.Outlet()-Raw(to,to.Skating));
            double read=Residual(a.Distribution()-Raw(from,from.PassSkill));
            double receive=Residual(b.Receive()-Raw(to,to.PuckControl));
            double defence=cut==null || !this[cut].Available ? 0 : Residual(this[cut].Pressure()-Raw(cut,cut.LaneReading))*Clamp(risk,0,1);
            double fit=b.Familiarity(slot);
            double attack=Forward(to.Side,x);
            double oneTimer=attack>=39 && !bank ? -wall*cross : 0;
            double value=attack>=39 ? ShotQuality32.Estimate(attack,wing,start,!bank,false,
                Extra?0:Counts[to.Side]-Counts[1-to.Side],PeriodGame.DangerAt32(attack,wing)) : ShotQuality32.Prior;
            weight=Math.Exp(Clamp(.004*outlet+.003*read*route+.09*fit+.055*oneTimer+
                .65*(value-ShotQuality32.Prior),-.22,.22));
            if(!Route418) weight=1;
            if(!Delivery418) return old;
            double tired=Load(to);
            double delta=.005*read+.005*receive-.006*defence+.002*tired+.05*fit+
                .055*wall*(bank?1.4:1)+.035*a.Wall(from.Side,from.Y)*route;
            return Clamp(Odds(old,Clamp(delta,-.24,.24)),.08,.98);
        }

        internal double Contest(MatchPlayer attacker,MatchPlayer defender,double old)
        {
            if(!this[attacker].Available || !this[defender].Available) return old;
            double defence=Residual(this[defender].Pressure()-Raw(defender,defender.DefenceSkill));
            double skill=Residual(this[attacker].Protection()-Raw(attacker,.6*attacker.PuckControl+.4*attacker.Strength));
            return Clamp(Odds(old,Clamp(.006*(defence-skill)-.057*this[attacker].Wall(attacker.Side,attacker.Y),-.21,.21)),.015,.76);
        }

        internal double Pickup(MatchPlayer p,MatchPlayer goalie,double x,double old)
        {
            if(!Pickup418 || !this[p].Available) return old;
            double speed=Residual(this[p].Outlet()-Raw(p,p.Skating));
            double battle=Residual(this[p].Protection()-Raw(p,.6*p.PuckControl+.4*p.Strength));
            // Retrieval behind the defending net affects the outlet to the first teammate.
            double help=!game.Active322 && goalie!=null && this[goalie].Available && Forward(p.Side,x)<3 ? Residual(this[goalie].Retrieve()-goalie.PassSkill) : 0;
            if(goalie?.IceRole42?.Key=="stick") help*=1.6;
            if(goalie?.IceRole42?.Key=="safe") help*=.45;
            return old*Math.Exp(Clamp(.005*speed+.004*battle+.006*help,-.19,.19));
        }

        internal double DrawPower(MatchPlayer p,double y,double old)
        {
            if(!Draw418 || !this[p].Available) return old;
            bool top=y<14;
            double hand=String.IsNullOrEmpty(p.Grip321)?0:((p.Grip321=="L")== (top==(p.Side==0))?2:-2);
            double core=.45*p.PuckControl+.30*p.Strength+.25*p.PassSkill;
            double baseSkill=p.FaceoffRating>0 ? .7*p.FaceoffRating+.3*core : core;
            // Do not turn the centre dot into a right-side dot.
            return old-(y==14?hand:0)+.35*Residual(this[p].Draw(baseSkill)-baseSkill);
        }

        internal double Support(MatchPlayer p,double y,bool loose)
        {
            if(!Draw418 || !this[p].Available) return p.Support;
            double flank=this[p].Wall(p.Side,y);
            double support=Residual(this[p].Support()-p.Support);
            return Math.Max(1,p.Support+.32*support+(loose?0:1.6*flank));
        }

        internal ShotEstimate32 Shot(MatchPlayer p,MatchPlayer k,double x,double y,int zone,double fromY,
                                      bool pass,bool rebound,double old,double release,double keeping)
        {
            int side=p.Side;
            var ice=game.IceFor322(1-side);
            double lane=Lane(side,y)*ice.WidthScale, start=Lane(side,fromY)*ice.WidthScale;
            double forward=57-(57-Forward(side,x))*ice.LengthScale;
            bool lateral=pass && start*lane<0 && Math.Abs(start-lane)>3;
            double xg=ShotQuality32.Estimate(forward,lane,start,pass,rebound,
                Extra?0:Counts[side]-Counts[1-side],PeriodGame.DangerAt32(forward,lane));
            var a=this[p]; var b=this[k];
            // Only contrasts against the channels already used in ResolveShot. No second team or OVR term.
            double finish=Residual(a.Finish(zone,lateral)-Raw(p,release));
            double save=Residual(b.Save(zone,lane,lateral,rebound,game.Set322)-Raw(k,keeping));
            double stamina=Load(p)-Load(k);
            double delta=.005*(finish-save)+.0015*stamina-(lateral?.052*a.Wall(side,y):0);
            if(!Shot418 || !a.Available || !b.Available) delta=0;
            return new ShotEstimate32 { For=Counts[side], Against=Counts[1-side], Extra=Extra,
                Xg=xg,Base=old,Adjusted=Clamp(Odds(old,Clamp(delta,-.18,.18)),.002,.85), Lateral=lateral };
        }

        internal double Freeze(MatchPlayer k,double old)
        {
            return Loose418 && this[k].Available?Clamp(Odds(old,.009*Residual(this[k].Catch()-k.PuckControl)),.12,.78):old;
        }

        internal double Deflect(MatchPlayer k,double old)
        {
            return Loose418 && this[k].Available?Clamp(Odds(old,.01*Residual(this[k].DirectRebound()-k.PuckControl)),.18,.85):old;
        }

        internal double Solo(MatchPlayer p,MatchPlayer k,bool series,int target,double old,double shot,double save)
        {
            if(!this[p].Available || !this[k].Available) return old;
            int lane=p.Side==0 ? target : -target;
            double delta=.008*(Residual(this[p].Solo(series,lane)-shot)-Residual(this[k].Solo(series,lane)-save));
            return Clamp(Odds(old,Clamp(delta,-.2,.2)),.08,.72);
        }

        internal void DrawResult(MatchPlayer winner,MatchPlayer receiver)
        {
            var s=Totals[winner.Side,State(winner.Side)];
            s.DrawWins++;
            if(winner.Side==receiver.Side) s.Retained++;
            Totals[receiver.Side,State(receiver.Side)].Recoveries++;
        }

        internal void PassResult(int side,double x,double y,double aimX,double aimY,int result,bool bank)
        {
            if(result==0) return;
            var s=Totals[side,State(side)];
            s.Attempts++;
            if(result==1)
            {
                s.Completed++;
                if(!bank && (y-14)*(aimY-14)<0 && Math.Abs(y-aimY)>3) s.Cross++;
                if(Forward(side,x)<37.5 && Forward(side,aimX)>=37.5) Entries418++;
                if(Forward(side,x)<22.5 && Forward(side,aimX)>=22.5) s.Exits++;
            }
            else if(Math.Abs(y-14)>=9) s.BoardLoss++;
        }

        // Filter by the final log so reviews, shootouts, penalty shots and empty nets cannot leak in.
        internal void Finish()
        {
            Dangerous418=0;
            foreach(var t in Totals) { t.Goals=t.Shots=t.Frozen=t.Rebounds=0; t.Xg=0; }
            foreach(var shot in game.ShotLog)
            {
                ShotEstimate32 f;
                if(!Forecasts.TryGetValue(shot,out f)) continue;
                var t=Totals[shot.Side,f.Extra?3:f.For==f.Against?0:f.For>f.Against?1:2];
                if(f.Xg>=.12) Dangerous418++;
                t.Shots++;
                t.Xg+=f.Xg;
                if(shot.Goal) t.Goals++;
                if(shot.Frozen) t.Frozen++;
                if(shot.Rebound) t.Rebounds++;
            }
        }
    }
}
