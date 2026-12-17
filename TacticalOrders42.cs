using System;
using System.Xml.Serialization;
using System.Linq;

namespace HockeyOffice
{
    // Null means the coach decides at selection time. No copying of calculated grades,
    // positional data, scouting reports or contractual promises into the instruction.
    public sealed class TacticalOrders42
    {
        [XmlAttribute] public int Club;
        [XmlAttribute] public string Even, Power, Kill;
        internal string At(int phase) => phase==0?Even:phase==1?Power:phase==2?Kill:null;
    }

    public partial class Player
    {
        public TacticalOrders42 Instructions42;
        internal string Order42(int phase)
        {
            if(Instructions42==null || Team!=Instructions42.Club || Retired || InSystem) return null;
            return Tactic42.Find(Position,Instructions42.At(phase))?.Key;
        }
    }

    public partial class Career
    {
        internal bool CanOrder42(Player p)
        {
            return p!=null && p.Team==Club && !p.InSystem && !p.Retired && Players.Contains(p);
        }

        // Reset all three contexts together. The promised contractual role stays intact.
        internal bool ReturnRolesToCoach231(Player p)
        {
            if(!CanOrder42(p) || p.Relief || !Enumerable.Range(0,3).Any(i=>p.Order42(i)!=null))return false;
            p.Instructions42=null;
            return true;
        }

        internal bool SetOrder42(Player p,int phase,string key)
        {
            if(!CanOrder42(p) || phase<0 || phase>2 || (key!=null && Tactic42.Find(p.Position,key)==null))
                return false;
            var order=new TacticalOrders42 { Club=Club,
                Even=phase==0?key:p.Order42(0), Power=phase==1?key:p.Order42(1), Kill=phase==2?key:p.Order42(2) };
            p.Instructions42=order.Even==null && order.Power==null && order.Kill==null ? null : order;
            return true;
        }
    }
}
