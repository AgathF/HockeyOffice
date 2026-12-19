using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Saved only inside the authoritative PlayerProfileV1. No reference in a card or a wire type.
    public sealed class SkillOrigin341
    {
        [XmlAttribute] public string RatingId, SourceId, Role, Evidence, Selection;
        [XmlAttribute] public int Opening100, Role100, Baseline1000, Adjusted1000, Weight100000;
        internal double BaselinePotential => Baseline1000/1000.0;
        internal double AdjustedPotential => Adjusted1000/1000.0;
        internal void Check(Player p,PlayerProfileV1 v)
        {
            if(string.IsNullOrEmpty(RatingId) || string.IsNullOrEmpty(SourceId) ||
                Role!=(v.Goalie?"G":p.Position=="Защитник"?"D":"F") || Opening100<100 || Opening100>9900 ||
                Role100<100 || Role100>9900 || Evidence==null || Evidence.Length!=v.Points.Length ||
                Evidence.Any(x=>"ABCDE".IndexOf(x)<0) || v.PriorMask!=Skills341.GroupMask(Evidence) ||
                (Selection!="group" && Selection!="v3" && Selection!="faceoff") ||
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
            var origin=new SkillOrigin341 { RatingId=r.Rating,SourceId=r.Id,Role=r.Kind,Evidence=r.Grades,
                Selection=r.Selection,Opening100=r.Current100,Role100=r.Role100,Baseline1000=r.Base1000,
                Adjusted1000=r.Adjusted1000,Weight100000=r.Future100000 };
            var v=new PlayerProfileV1 { Schema=1,Day=0,Kind=g?"G":"S",Model=OpeningSkills341.Schema,
                Source="PlayerSkills-v3",Confidence="per-skill",Origin341=origin,Points=(byte[])r.Points.Clone(),
                PriorMask=GroupMask(r.Grades),Focus=Skills31.Main(g,p.TrainingFocus),Map=r.Map,
                Shoots=g?null:r.Hand,Catches=g?r.Hand:null,PositionSource="PlayerSkills-v3/2026-08-01",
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

        // Overall includes the historical practice component exactly once. Only subsequent changes
        // in the base F/D/G role move it. Integer hundredths avoid accumulating rounding drift.
        internal static double Level(Player p)
        {
            var v=p.Profile31;
            var o=v?.Origin341;
            if(o==null) return p.Overall;
            return Math.Max(1,Math.Min(99,(o.Opening100+Role(o.Role).Score(v.Points)-o.Role100)/100.0));
        }

        internal static void Refresh(Player p)
        {
            var v=p.Profile31;
            if(v?.Origin341==null)
            {
                p.Overall=People.Rating(p.Position,p.Attributes);
                return;
            }
            double level=Level(p);
            p.Overall=Round(level);
            // Each detailed skill belongs to one channel. Align the weighted centre with
            // the calibrated level, preserving contrasts for older tactics/line calculations.
            var sums=new int[6];
            var counts=new int[6];
            var q=v.Points;
            foreach(var d in v.Keys){ sums[d.Channel]+=q[d.Index]; counts[d.Channel]++; }
            var bars=Enumerable.Range(0,6).Select(i=>Round((double)sums[i]/counts[i])).ToArray();
            double shift=level-People.RawRating(p.Position,bars);
            for(int i=0;i<6;i++) bars[i]=Round(bars[i]+shift);
            p.Attributes=bars;
            p.HockeySense=q[12];
            if(v.Goalie)
            {
                p.Teamwork=q[17]; p.NaturalFitness=q[23];
                p.Discipline=65; p.Leadership=50; p.FaceoffRating=0;
                p.Contact=9; p.Roughness=8; p.FightTendency=5;
            }
            else
            {
                p.FaceoffRating=q[7]; p.Leadership=q[19]; p.Discipline=q[22];
                p.Teamwork=q[17]; p.NaturalFitness=q[33];
                // Contact frequency and discipline are distinct. These are legacy tendencies,
                // not extra contributions to the player's rating.
                p.Contact=Round(42+1.6*(q[11]-71));
                p.Roughness=Round(28+0.38*(71-q[22]));
                p.FightTendency=Round(15+0.30*(q[11]-71));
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
                // Career injuries may lower the legacy integer. Preserve its change, and the
                // original and revised fractional estimates without giving either to the AI.
                return Math.Max(1,o.AdjustedPotential+(Ceiling-Skills341.Round(o.AdjustedPotential)))-Skills341.Level(this);
            }
        }
    }
}
