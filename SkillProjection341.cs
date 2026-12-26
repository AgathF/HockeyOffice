using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Saved only inside the authoritative PlayerProfileV1. No reference in a card or a wire type.
    public sealed class SkillOrigin341
    {
        [XmlAttribute] public string RatingId, SourceId, Role, Evidence, Selection;
        [XmlAttribute] public int StartAge343, Used100343, Lost343;
        [XmlAttribute] public bool Conflict344, Full11;
        public bool ShouldSerializeFull11()=>Full11;
        internal string Source11 => Selection=="v6" ? (Full11?"PlayerSkills-v6.1-full":"PlayerSkills-v6") : "PlayerSkills-v5.1/bridge";
        [XmlAttribute] public int OpeningRecovery344;
        [XmlAttribute] public int Opening100, Role100, Baseline1000, Adjusted1000, Weight100000;
        internal double BaselinePotential => Baseline1000/1000.0;
        internal double AdjustedPotential => Adjusted1000/1000.0;
        internal void Check(Player p,PlayerProfileV1 v)
        {
            if(v.Model!=OpeningSkills341.Schema || v.Schema!=3 || (Role!="G" && Role!="F" && Role!="D") ||
                StartAge343<0 || StartAge343>99 || Lost343<0 || Lost343>98 || Used100343<0 ||
                Used100343>Math.Max(0,Adjusted1000-Opening100*10)/10 ||
                Skills341.Role(Role).Score(v.Points)>Opening100+Used100343)
                throw OpeningSkills341.Invalid();
            OpeningSkills341.Verify344(p,v,this);
            if(string.IsNullOrEmpty(RatingId) || string.IsNullOrEmpty(SourceId) ||
                Role!=(v.Goalie?"G":p.Position=="Защитник"?"D":"F") || Opening100<100 || Opening100>9900 ||
                Role100<100 || Role100>9900 || Evidence==null || Evidence.Length!=v.Points.Length ||
                Evidence.Any(x=>"ABCDE".IndexOf(x)<0) || v.PriorMask!=Skills341.GroupMask(Evidence) ||
                Opening100!=Role100 || Conflict344!=(Baseline1000<Opening100*10) ||
                !Skills341.ValidPotential(Baseline1000,Adjusted1000,Weight100000))
                throw OpeningSkills341.Invalid();
        }
    }

    internal static class Skills341
    {
        static readonly Role31[] roles=Skills31.Roles.Take(3).ToArray();
        internal static Role31 Role(string kind) => roles.Single(x=>x.Key==kind);
        internal static int Round(double n) => Math.Max(1,Math.Min(99,(int)Math.Round(n,MidpointRounding.AwayFromZero)));
        internal static bool ValidPotential(int original,int adjusted,int weight) =>
            original>=1000 && adjusted<=99000 && (weight==0 ? adjusted==original :
                weight>=10000 && weight<=15000 && adjusted>original);
        internal static long GroupMask(string grades)
        {
            long mask=0;
            for(int i=0;i<grades.Length;i++) if(grades[i]=='E') mask|=1L<<i;
            return mask;
        }

        internal static void Install(Player p,OpeningSkills341.Row r)
        {
            bool g=r.Kind=="G";
            var origin=new SkillOrigin341 { Full11=Snapshots11.UseFull,RatingId=r.Rating,SourceId=r.Id,Role=r.Kind,Evidence=r.Grades,
                Conflict344=r.Conflict, OpeningRecovery344=r.Recovery, StartAge343=r.StartAge,Selection=r.Selection,Opening100=r.Current100,Role100=r.Role100,Baseline1000=r.Base1000,
                Adjusted1000=r.Adjusted1000,Weight100000=r.Future100000 };
            var v=new PlayerProfileV1 { Schema=3,Day=0,Kind=g?"G":"S",Model=OpeningSkills341.Schema,
                Recovery344=r.Recovery,RecoveryGrade344=r.RecoveryGrade,
                Source=origin.Source11,Confidence="per-skill",Origin341=origin,Points=(byte[])r.Points.Clone(),
                PriorMask=GroupMask(r.Grades),Focus=Skills31.Main(g,p.TrainingFocus),Map=r.Map,
                Shoots=g?null:r.Hand,Catches=g?r.Hand:null,PositionSource="PlayerSkills-v6/2026-08-01",
                Aggression342=r.Aggression, Decisiveness342=r.Decisiveness,
                Original=new byte[6] };
            v.Check(p,0);
            p.Profile31=v;
            if(p.BirthYear==0) p.BirthYear=r.GameBirth;
            p.PeakAge=r.Peak;
            p.Ceiling=Round(origin.AdjustedPotential);
            p.VerifiedSize41=r.Height>0 && r.Weight>0;
            p.HeightCm=p.VerifiedSize41?r.Height:Measurements.Height(p);
            p.BaseWeightKg=p.VerifiedSize41?r.Weight:Measurements.Weight(p);
            Refresh(p);
            for(int i=0;i<6;i++) v.Original[i]=(byte)p.Attributes[i];
            p.StartingMarketRating=p.Overall;
        }

        // Normalized role scores in hundredths. Only the current integer marks enter Overall.
        // Old opening values survive migration as archival information, never as offsets.
        internal static double Level(Player p)
        {
            var v=p.Profile31;
            if(v==null) return p.Overall;
            return Role(v.Goalie?"G":p.Position=="Защитник"?"D":"F").Score(v.Points)/100.0;
        }

        // A single compatibility projection for true marks and the scout-visible
        // midpoints used by market AI. Convert names to indices once, never per player.
        static int[][] Bars(bool goalie,params string[] groups) => groups
            .Select(g=>g.Split(' ').Select(key=>Skills31.For(goalie).Single(d=>d.Key==key).Index).ToArray()).ToArray();
        static readonly int[][] field=Bars(false,
            "speed acceleration agility","long_shot finishing net_front","passing creativity off_puck",
            "dribbling dribbling reception reception reception agility","positioning stick_check shot_block concentration",
            "strength balance puck_battle");
        static readonly int[][] net=Bars(true,
            "g_lateral g_balance","g_reaction g_hands g_hands g_pads","g_stick g_behind_net",
            "g_rebound_control g_puck_freeze","g_positioning g_shot_read g_pass_read g_concentration",
            "g_post g_breakaway g_shootout");
        internal static int[] Channels(bool goalie,byte[] marks)
        {
            var matrix=goalie?net:field;
            var result=new int[6];
            for(int i=0;i<matrix.Length;i++)
            {
                int total=0;
                foreach(int j in matrix[i]) total+=marks[j];
                result[i]=(total+matrix[i].Length/2)/matrix[i].Length;
            }
            return result;
        }

        internal static void Refresh(Player p)
        {
            var v=p.Profile31;
            if(v==null)
            {
                p.Overall=People.Rating(p.Position,p.Attributes);
                return;
            }
            p.Overall=Round(Level(p));
            p.Attributes=Channels(v.Goalie,v.Points);
            int Mean(string a,string b) => (v.Mark(a)+v.Mark(b)+1)/2;
            if(v.Goalie)
            {
                p.HockeySense=v.Mark("g_shot_read");
                p.Teamwork=v.Communication342>0 ? v.Communication342 : 65;
                p.NaturalFitness=Mean("g_endurance","g_recovery");
                // Goalies have no discipline skill. Preserve the intake's saved traits.
                if(p.Id!=Mammoth9.Id || p.Discipline==0) { p.Discipline=65; p.Contact=9; }
                p.FaceoffRating=0;
                p.Roughness=8; p.FightTendency=5;
            }
            else
            {
                p.HockeySense=v.Mark("hockey_sense");
                p.FaceoffRating=v.Mark("faceoff"); p.Discipline=v.Mark("discipline");
                p.Teamwork=v.Mark("teamwork"); p.NaturalFitness=Mean("endurance","recovery");
                // Contact affects attempts and penalties, not execution or skill ratings.
                p.Contact=v.Aggression342;
                p.Roughness=Round(28+.38*(71-p.Discipline));
                p.FightTendency=Round(15+.30*(p.Contact-42));
            }
        }
    }

    public partial class Player
    {
        internal bool Detailed341 => Profile31?.Origin341!=null;
        internal double GrowthRoom341
        {
            get
            {
                var o=Profile31?.Origin341;
                if(o==null) return Ceiling-Overall;
                if(Uses343) return Room343/1000.0;
                // Career injuries may lower the legacy integer. Preserve its change, and the
                // original and revised fractional estimates without giving either to the AI.
                return Math.Max(1,o.AdjustedPotential+(Ceiling-Skills341.Round(o.AdjustedPotential)))-Skills341.Level(this);
            }
        }
    }
}
