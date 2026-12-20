using System;
using System.Linq;

namespace HockeyOffice
{
    // Used only outside the opening registries: simulated intake and unlinked juniors/FA.
    // A small number of shared game factors produces coherent trade-offs. Neither the old
    // overall, the six compatibility bars, salary, potential nor an ID hash is an input.
    internal static class GeneratedSkills342
    {
        internal static void Create(Player p,int day,double centre,Random rng)
        {
            if(p.Id==Skills31.Hold || p.Profile31!=null) return;
            bool goalie=p.Position=="Вратарь", defender=p.Position=="Защитник";
            var v=new PlayerProfileV1 { Schema=3, Day=day, Kind=goalie?"G":"S",
                Model="generated-3", Source="simulation", Confidence="low", Map="??????",
                Focus=Skills31.Main(goalie,p.TrainingFocus), Original=new byte[6] };
            double Draw() => 10*(rng.NextDouble()+rng.NextDouble()-1);
            double move=Draw(), hands=Draw(), power=Draw(), read=Draw(), shot=Draw(),
                   patience=Draw(), motor=Draw(), attack=Draw()+(defender?-3:0);
            v.Aggression342=Skills341.Round(42+1.6*power+Draw()*2);
            v.Decisiveness342=Skills341.Round(50+1.7*attack+Draw()*2);
            double Style(string key)
            {
                switch(key)
                {
                    case "speed": return move+.4*motor;
                    case "acceleration": return move+.4*power;
                    case "agility": return move+.4*hands;
                    case "endurance": case "g_endurance": return motor+.25*move;
                    case "recovery": case "g_recovery": return motor+.3*patience;
                    case "balance": case "g_balance": return .7*power+.4*move;
                    case "strength": return power+.2*motor;
                    case "puck_battle": return .7*power+.4*hands;
                    case "net_front": return .7*power+.5*attack;
                    case "long_shot": return shot+.25*power;
                    case "finishing": return .8*shot+.55*attack;
                    case "shootout": case "g_shootout": return .7*hands+.5*patience;
                    case "dribbling": return hands+.4*move;
                    case "reception": case "g_puck_freeze": return hands+.3*read;
                    case "coordination": case "g_glove": return hands+.2*move;
                    case "passing": case "g_stick": return .6*read+.6*hands;
                    case "creativity": return .6*hands+.6*attack;
                    case "off_puck": return .6*read+.6*attack;
                    case "teamwork": case "g_pass_read": return .75*read+.3*patience;
                    case "concentration": case "g_concentration": return .6*patience+.5*read;
                    case "composure": case "g_composure": return patience+.2*hands;
                    case "discipline": return patience-.4*power;
                    case "hockey_sense": case "g_shot_read": return read+.2*hands;
                    case "positioning": case "g_positioning": return .8*read-.45*attack;
                    case "stick_check": return .6*hands-.45*attack+.3*read;
                    case "shot_block": return .5*power-.65*attack+.25*read;
                    case "faceoff": return .6*hands+.4*power+(defender?-20:0);
                    case "g_lateral": return move+.25*motor;
                    case "g_reaction": return .65*move+.6*hands;
                    case "g_blocker": return hands+.3*shot;
                    case "g_pads": return .7*move+.4*power;
                    case "g_behind_net": return .65*read+.5*move;
                    case "g_post": return .7*power+.4*read;
                    case "g_breakaway": return .75*patience+.45*move;
                    case "g_rebound_control": return .7*hands+.4*patience;
                    default: throw new ArgumentOutOfRangeException(nameof(key),key);
                }
            }
            // Preserve each simulated RC6 draw and original integer mark. Only
            // the stored vector changes. No additional noise or factual evidence.
            int Old(string key) => Skills341.Round(centre+Style(key));
            int Blend(string a,string b,int denominator) =>
                ((denominator-1)*Old(a)+Old(b)+denominator/2)/denominator;
            int Mark(string key)
            {
                switch(key)
                {
                    case "agility": return Blend(key,"coordination",defender?5:4);
                    case "reception": return Blend(key,"coordination",defender?9:6);
                    case "concentration": return Blend(key,"composure",4);
                    case "g_concentration": return Blend(key,"g_composure",4);
                    case "g_hands": return Blend("g_glove","g_blocker",2);
                    default: return Old(key);
                }
            }
            v.Recovery344=Old(goalie?"g_recovery":"recovery");
            v.RecoveryGrade344="E";
            v.Points=v.Keys.Select(d=>(byte)Mark(d.Key)).ToArray();
            v.PriorMask=(1L<<v.Keys.Length)-1;
            p.Profile31=v;
            Skills341.Refresh(p);
            for(int i=0;i<6;i++) v.Original[i]=(byte)p.Attributes[i];
            p.StartingMarketRating=p.Overall;
            // Preserve the opening simulation (including its age draw) and RNG
            // position. Subsequent intake uses the position curve without jitter.
            int oldPeak=(goalie?28:defender?26:25)+rng.Next(-2,3);
            p.PeakAge=day==0 ? oldPeak : goalie?27:defender?26:25;
        }
    }

    public partial class Career
    {
        // Keep the original day schedule. The future appearance of an agent does
        // not constitute a measurement at opening or trigger re-import on load.
        private void InitializeAgent342(Player p)
        {
            if(!OpeningSkills341.Modern(SkillsVersion341)) { p.Initialize31(Day); return; }
            var rng=new Random(unchecked(34241+Day*271+Players.Count*137));
            GeneratedSkills342.Create(p,Day,rng.Next(69,78),rng);
        }
    }
}
