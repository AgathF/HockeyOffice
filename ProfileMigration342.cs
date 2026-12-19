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
                indices=Skills31.For(goalie).Select(d=>Enumerable.Range(0,old.Length)
                    .Where(i=>!Omitted.Contains(old[i]) && Target(old[i])==d.Key).ToArray()).ToArray();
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

            internal void Player(Player p)
            {
                var v=p.Profile31;
                if(v.Schema!=1 || v.Goalie!=goalie || OpeningSkills341.Modern(v.Model) ||
                    v.Model=="generated-2") throw Broken();
                var a=v.Points;
                v.Points=Convert(a);
                if(goalie) v.Communication342=a[Array.IndexOf(old,"g_communication")];
                else
                {
                    v.Aggression342=p.Contact>0 ? Math.Min(99,p.Contact) : a[Array.IndexOf(old,"aggression")];
                    v.Decisiveness342=Skills341.Round(50+1.6*(a[Array.IndexOf(old,"decisiveness")]-71));
                }
                var o=v.Origin341;
                if(o!=null)
                {
                    string grades=o.Evidence;
                    if(grades==null || grades.Length!=old.Length || grades.Any(x=>"ABCDE".IndexOf(x)<0) ||
                        v.PriorMask!=Skills341.GroupMask(grades)) throw Broken();
                    // Carry the less certain grade across a merged pair.
                    o.Evidence=new string(indices.Select(row=>row.Select(i=>grades[i]).Max()).ToArray());
                }
                v.PriorMask=Mask(v.PriorMask);
                if(!string.IsNullOrEmpty(v.Focus))
                {
                    if(!old.Contains(v.Focus) || p.TrainingFocus<0 || p.TrainingFocus>5) throw Broken();
                    p.Focus31(Target(v.Focus));
                }
                v.Schema=2;
                Skills341.Refresh(p);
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

        internal static void Match(PeriodGame game)
        {
            if(game.Live418==null) return;
            foreach(var frame in game.Live418.Where(v=>v.Points!=null))
            {
                var p=game.Squad.FirstOrDefault(x=>x.Id==frame.Id);
                if(p==null) throw Broken();
                if(!p.Goalie && frame.Points.Length==34)
                    frame.Initiative342=Skills341.Round(50+1.6*(frame.Points[20]-71));
                var layout=For(p.Goalie);
                frame.Points=layout.Convert(frame.Points);
                frame.Prior=layout.Mask(frame.Prior);
            }
        }
    }

    public partial class Career
    {
        [XmlIgnore] internal bool Migrated342;
        internal void MigrateProfiles342()
        {
            if(ProfileSchema31!=1) return;
            if(HasSkills341 && SkillsVersion341!=OpeningSkills341.LegacySchema)
                throw OpeningSkills341.Invalid();
            CheckSkills341();
            foreach(var p in Everyone31().Concat(Reserve82).Where(x=>x.Profile31!=null))
                ProfileMigration342.For(p.Position=="Вратарь").Player(p);
            foreach(var r in Reports) ProfileMigration342.Scan(r.Scan31);
            if(Room!=null)
                foreach(var m in Room.Members.Where(x=>x.Private!=null))
                    foreach(var r in m.Private.Reports) ProfileMigration342.Scan(r.Scan31);
            foreach(var game in Games) ProfileMigration342.Match(game);
            ProfileSchema31=2;
            Migrated342=true;
        }
    }
}
