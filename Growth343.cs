using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Player
    {
        internal bool Uses343 => Profile31?.Model==OpeningSkills341.Schema;
        internal int DevelopmentAge343(int year)
        {
            int age=Profile31?.Origin341?.StartAge343 ?? 0;
            if(Uses343 && age>0) return age+year-2026;
            if(Uses343 && Career.BirthVhl344(this,out _)) return DisplayAge344(new DateTime(year,8,1));
            if(BirthYear>0 && BirthMD9>0)return year-BirthYear-(BirthMD9>801?1:0);
            return AgeIn(year);
        }

        // Integer thousandths. Skill weights cost hundredths. Age/rust losses don't refill
        // the career budget and a legacy integer refresh cannot undo an injury.
        internal int Room343
        {
            get
            {
                var o=Profile31.Origin341;
                int loss=Math.Max(o.Lost343,Skills341.Round(o.AdjustedPotential)-Ceiling);
                int high=Math.Max(o.Opening100+o.Used100343,Skills341.Role(o.Role).Score(Profile31.Points));
                return Math.Max(0,o.Adjusted1000-1000*loss-10*high);
            }
        }

        internal bool CanPay343(int year)
        {
            var v=Profile31;
            int room=Room343;
            if(room<10) return false;
            foreach(var d in v.Keys)
            {
                int w=Debit344(d.Index);
                if(w>0 && w*10<=room && v.Points[d.Index]<99 &&
                   (v.Focus==d.Key || Development33.Curve(d.Key)!=Curve33.Trait) &&
                   Development33.Rate(this,year,d.Key)>-.8) return true;
            }
            return false;
        }

        // The rounding residue belongs to this vector, not to the named skill.
        // Re-evaluate the exact debit after every paid increment, including in one session.
        internal int Debit344(int index)
        {
            var v=Profile31;
            var role=Skills341.Role(v.Origin341.Role);
            if(v.Points[index]>=99 || role.Cost343(index)==0) return 0;
            var next=(byte[])v.Points.Clone();
            next[index]++;
            return role.Score(next)-role.Score(v.Points);
        }

        internal bool Gain343(int index)
        {
            var v=Profile31;
            var o=v.Origin341;
            int cost=Debit344(index);
            if(v.Points[index]>=99 || cost<=0 || cost*10>Room343) return false;
            v.Points[index]++;
            o.Used100343+=cost;
            return true;
        }
    }

    public partial class Career
    {
        // Old slots keep their exact previous model. One permanent backup on overwrite.
        [XmlAttribute] public bool Compatible343;
        [XmlIgnore] internal bool Preserve343;

        private bool Improve343(Player p,int first,int seed,out int channel)
        {
            var v=p.Profile31;
            for(int j=0;j<6;j++)
            {
                channel=(first+j)%6;
                string main=Skills31.Main(v.Goalie,channel);
                bool gained=false;
                // Focus first, then the channel's main skill and eligible secondary skills.
                // A zero-weight specialty may accompany a paid gain, never consume it alone.
                int free=-1;
                foreach(var d in v.Keys.OrderBy(x=>x.Key==v.Focus ? 0 : x.Key==main ? 1 : 2))
                {
                    if(d.Channel!=channel || v.Points[d.Index]>=99) continue;
                    bool target=d.Key==v.Focus;
                    double rate=Development33.Rate(p,SeasonYear,d.Key);
                    if(rate<=-.8 || (Development33.Curve(d.Key)==Curve33.Trait && !target)) continue;
                    if(!target && d.Key!=main && Development33.Sample(p.Id,seed,d.Key)>=.58+Math.Min(.30,.11*rate)) continue;
                    if(target && Skills341.Role(v.Origin341.Role).Cost343(d.Index)==0) free=d.Index;
                    else gained|=p.Gain343(d.Index);
                }
                if(!gained) continue;
                if(free>=0) v.Points[free]++;
                Skills341.Refresh(p);
                return true;
            }
            channel=-1;
            return false;
        }
    }
}
