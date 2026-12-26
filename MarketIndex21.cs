using System;
using System.Linq;
using System.Collections.Generic;
namespace HockeyOffice
{
    public partial class Career
    {
        ILookup<string,Decision41> transfers21;
        ILookup<int,Player> rosters21;

        IEnumerable<Decision41> ByPlayer21(Player p) => transfers21==null ? Transactions41 : transfers21[p.Id];
        IEnumerable<Player> Roster21(int team) => rosters21==null ? Players : rosters21[team];

        // Both passes submit offers but do not complete transfers. Never cache offers or decisions.
        void Pass21(Action pass,bool international)
        {
#if PERF_INDEX1
            if(!PerfStudy1.Indexed) { pass(); return; }
#endif
            try
            {
                rosters21=Players.ToLookup(x=>x.Team);
                if(international) transfers21=Transactions41.ToLookup(x=>x.Player,StringComparer.Ordinal);
                pass();
            }
            finally { rosters21=null; transfers21=null; }
        }

        bool Recent21(int t,Player p)
        {
            for(int i=Transactions41.Count-1;i>=0 && Transactions41[i].Day>=Day-28;i--)
            {
                var d=Transactions41[i];
                if((d.Kind=="обмен" || d.Kind=="переход") &&
                    (d.Seller==t && d.Player==p.Id || d.Buyer==t && d.Other==p.Id)) return true;
            }
            return false;
        }
    }
}
