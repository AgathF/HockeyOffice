using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Schema 1 references live only here. Opening data, skills, scouting intervals and
    // pending decisions use schema 2 thereafter. The unmodified slot is the rollback copy.
    internal static class ProfileMigration342
    {
        const string OldS="dribbling skating reception passing long_shot finishing net_front faceoff " +
            "stick_check shot_block shootout aggression hockey_sense positioning off_puck creativity " +
            "anticipation teamwork concentration leadership decisiveness composure discipline speed " +
            "acceleration agility balance strength endurance recovery dexterity coordination puck_battle natural_fitness";
        const string OldG="g_glove g_blocker g_pads g_stick g_five_hole g_rebound_control g_puck_freeze " +
            "g_angle g_post g_breakaway g_behind_net g_shootout g_shot_read g_pass_read g_positioning " +
            "g_concentration g_composure g_communication g_reaction g_lateral g_flexibility g_balance g_endurance g_recovery";

        internal static string Target(string source)
        {
            switch(source)
            {
                case "anticipation": return "hockey_sense";
                case "dexterity": return "coordination";
                case "g_angle": return "g_positioning";
                case "g_five_hole": return "g_pads";
                case "g_flexibility": return "g_balance";
                // These migrate the *training goal* only. The old marks are
                // behavioural or aggregate and never feed into the new skills.
                case "skating": return "speed";
                case "aggression": return "puck_battle";
                case "decisiveness": return "creativity";
                case "natural_fitness": return "recovery";
                case "g_communication": return "g_pass_read";
                default: return source;
            }
        }

        static readonly string[] Omitted={"skating","aggression","decisiveness","natural_fitness","g_communication"};
        internal sealed class Layout
        {
            readonly int[][] indices;
            readonly string[] old;
            readonly bool goalie;
            internal Layout(bool keeper)
            {
                goalie=keeper;
                old=(goalie?OldG:OldS).Split(' ');
                // Frozen destination of the archived schema-1 reader. Never use schema 3 here.
                var target=(goalie
                    ?"g_glove g_blocker g_pads g_stick g_behind_net g_rebound_control g_puck_freeze g_positioning g_post g_breakaway g_shootout g_shot_read g_pass_read g_concentration g_composure g_reaction g_lateral g_balance g_endurance g_recovery"
                    :"dribbling reception passing long_shot finishing net_front faceoff stick_check shot_block shootout hockey_sense positioning off_puck creativity teamwork concentration composure discipline leadership speed acceleration agility balance strength endurance recovery coordination puck_battle").Split(' ');
                indices=target.Select(d=>Enumerable.Range(0,old.Length)
                    .Where(i=>!Omitted.Contains(old[i]) && Target(old[i])==d).ToArray()).ToArray();
                if(indices.Any(row=>row.Length<1 || row.Length>2)) throw Broken();
            }

            internal byte[] Convert(byte[] a)
            {
                if(a==null || a.Length!=old.Length || a.Any(n=>n<1 || n>99)) throw Broken();
                return indices.Select(row=>(byte)((row.Sum(i=>(int)a[i])+row.Length/2)/row.Length)).ToArray();
            }

            internal long Mask(long before)
            {
                if(before<0 || before>>old.Length!=0) throw Broken();
                long result=0;
                for(int n=0;n<indices.Length;n++)
                    if(indices[n].Any(i=>(before&(1L<<i))!=0)) result|=1L<<n;
                return result;
            }

        }

        static InvalidDataException Broken()=>new InvalidDataException("Сохранение содержит неверный набор характеристик 34/24. Исходный файл сохранён.");
        static readonly Layout field=new Layout(false), net=new Layout(true);
        internal static Layout For(bool goalie)=>goalie?net:field;

        internal static void Scan(ScoutSlice31 s)
        {
            if(s==null) return;
            var layout=For(s.Kind=="G");
            var lo=layout.Convert(s.Min);
            var hi=layout.Convert(s.Max);
            if(s.Min.Where((v,i)=>v>s.Max[i]).Any()) throw Broken();
            // The interval is derived only from the report itself, never from the player.
            s.Min=lo; s.Max=hi; s.Migrated=true; s.Behavior342=0;
        }

    }

    public partial class Career
    {
        [XmlIgnore] internal bool Migrated342;
    }
}
