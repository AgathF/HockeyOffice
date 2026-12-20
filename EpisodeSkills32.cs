using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Frozen projection for a 24/17 match. A previous match belongs to its own decoder.
    internal sealed class EpisodeSkills32
    {
        internal const int Schema344=3;
        static readonly Dictionary<string,int> Keys = Skills31.Skaters.Concat(Skills31.Goalies)
            .ToDictionary(k=>k.Key,k=>k.Index,StringComparer.Ordinal);
        internal readonly string Hand, Map;
        internal readonly int Recovery344;
        readonly byte[] points;
        readonly long prior;
        readonly bool goalie;
        internal bool Available { get { return points!=null; } }

        internal EpisodeSkills32(PlayerProfileV1 profile,string hand,string map)
            : this(profile?.Schema??Schema344,profile?.Goalie??false,profile?.Points,profile?.Missing341??0,
                   profile?.Recovery344??0,hand,map)
        {
        }

        internal EpisodeSkills32(LiveSkill418 snapshot,bool isGoalie,string hand)
            : this(snapshot.Schema344,isGoalie,snapshot.Points,snapshot.Prior,snapshot.Recovery344,hand,snapshot.Map)
        {
        }

        EpisodeSkills32(int schema,bool isGoalie,byte[] marks,long missing,int recovery,string hand,string map)
        {
            if(schema!=Schema344 || (marks==null ? recovery!=0 || missing!=0 :
                marks.Length!=Skills31.For(isGoalie).Length || recovery<1 || recovery>99 ||
                missing<0 || (missing>>marks.Length)!=0))
                throw new System.IO.InvalidDataException("Проверьте версию и данные профиля матча 24/17.");
            Hand=hand=="L" || hand=="R" ? hand : "?";
            Map=Skills31.ValidMap(map) ? map : "??????";
            goalie=isGoalie;
            Recovery344=marks==null ? 78 : recovery;
            if(marks==null) return;
            points=(byte[])marks.Clone();
            prior=missing;
        }

        // A missing measurement contributes zero contrast. Never replace it with overall.
        internal double Value(string key,double reference=78)
        {
            int idx=Keys[key];
            if(points==null || goalie!=key.StartsWith("g_",StringComparison.Ordinal) ||
               idx>=points.Length || (prior & (1L<<idx))!=0 || points[idx]<1 || points[idx]>99)
                return reference;
            return points[idx];
        }

        // Relative side from the attacker's point of view. Home attacks towards X=57.
        internal static double Lane(int side,double y) { return (side==0 ? y-14 : 14-y); }
        internal static double Forward(int side,double x) { return side==0 ? x : 60-x; }
        internal static double Clamp(double x,double min,double max) { return Math.Min(max,Math.Max(min,x)); }
        internal static double Residual(double x) { return Clamp(x,-20,20); }
        internal static double Odds(double probability,double delta)
        {
            if(probability<=0 || probability>=1 || delta==0) return probability;
            return probability/(probability+(1-probability)*Math.Exp(-delta));
        }

        // Positive on the forehand by the boards, negative on the off-wing. Zero in the middle.
        internal double Wall(int side,double y)
        {
            double lane=Lane(side,y);
            return (Hand=="L"?-1:Hand=="R"?1:0)*Math.Sign(lane)*Clamp((Math.Abs(lane)-5)/5,0,1);
        }

        internal double Familiarity(int slot)
        {
            if(slot<0 || slot>4 || Map[slot]=='?') return 0;
            return (Map[slot]-'2')*.5;
        }

        internal double Readiness(int seconds,double wear)
        {
            double load=Clamp(seconds/1800.0+wear/100.0,0,1);
            if(goalie) return load*Residual(.65*Value("g_endurance")+.35*Recovery344-78);
            return load*Residual(.62*Value("endurance")+.38*Recovery344-78);
        }

        internal double Outlet()
        {
            return .32*Value("speed")+.28*Value("acceleration")+
                   .26*Value("agility")+.14*Value("off_puck");
        }

        internal double Protection()
        {
            return .32*Value("dribbling")+.22*Value("balance")+.16*Value("strength")+
                   .15*Value("puck_battle")+.15*Value("agility");
        }

        internal double Pressure()
        {
            return .32*Value("stick_check")+.21*Value("hockey_sense")+.18*Value("positioning")+
                   .11*Value("acceleration")+.09*Value("discipline")+.09*Value("concentration");
        }

        internal double Distribution()
        {
            return .45*Value("passing")+.20*Value("hockey_sense")+.15*Value("creativity")+
                   .12*Value("teamwork")+.08*Value("concentration");
        }

        internal double Receive()
        {
            return .85*Value("reception")+.15*Value("off_puck");
        }

        internal double Support()
        {
            return (35*Value("teamwork")+24*Value("hockey_sense")+21*Value("puck_battle")+
                    13*Value("acceleration"))/93;
        }

        internal double Draw(double legacy)
        {
            // FaceoffRating already contains the faceoff skill. Replace only the secondary component.
            return .70*Value("faceoff",legacy)+.12*Value("strength")+.10*Value("reception")+.08*Value("concentration");
        }

        internal double Finish(int zone,bool cross)
        {
            double core=zone==0 ? Value("long_shot") : zone==3 ?
                .50*Value("net_front")+.50*Value("finishing") : Value("finishing");
            return .63*core+(cross ? .29*Value("reception")+.08*Value("concentration") :
                                    .12*Value("off_puck")+.25*Value("concentration"));
        }

        internal double Special(bool power,bool defender)
        {
            if(power) return .30*Distribution()+.19*Receive()+.16*Value("hockey_sense")+
                .15*Value("off_puck")+.20*Value(defender?"long_shot":"finishing");
            return .30*Pressure()+.22*Value("positioning")+.18*Value("shot_block")+
                   .12*Value("hockey_sense")+.10*Value("discipline")+.08*Value("endurance");
        }

        // The lane still affects shot geometry. Catching side only labels a known contact.
        internal double Hands(double lane) => Value("g_hands");

        internal double Save(int zone,double lane,bool cross,bool rebound,bool positioned=false)
        {
            // The active path has already spent the read, depth and lateral
            // channels. Only the remaining save technique enters the residual.
            if(positioned)
            {
                double technique=zone==3?.65*Value("g_pads")+.35*Value("g_post"):Hands(lane);
                return .55*technique+.25*Value("g_reaction")+.20*Value(rebound?"g_balance":"g_concentration");
            }
            double read=cross ? .55*Value("g_pass_read")+.45*Value("g_lateral") :
                               .55*Value("g_shot_read")+.45*Value("g_reaction");
            double body=zone==3 ? .65*Value("g_pads")+.35*Value("g_post") :
                                   .58*Hands(lane)+.42*Value("g_positioning");
            double set=rebound ? .50*Value("g_balance")+.50*Recovery344 :
                zone==3 ? .6*Value("g_positioning")+.4*Value("g_concentration") : Value("g_concentration");
            return .38*read+.37*body+.25*set;
        }

        internal double Catch()
        {
            return .60*Value("g_puck_freeze")+.22*Value("g_concentration")+.18*Value("g_balance");
        }

        internal double DirectRebound()
        {
            return .55*Value("g_rebound_control")+.20*Value("g_stick")+
                   .15*Value("g_pads")+.10*Value("g_concentration");
        }

        internal double Retrieve()
        {
            return .55*Value("g_behind_net")+.45*Value("g_stick");
        }

        internal double Solo(bool series,int target)
        {
            if(!goalie) return .7*Value("shootout")+.15*Value("concentration")+.15*Value("creativity");
            double save=target==0 ? Value("g_pads") : Hands(target);
            return .60*Value(series?"g_shootout":"g_breakaway")+.20*save+
                   .12*Value("g_concentration")+.08*Value("g_reaction");
        }
    }
}
