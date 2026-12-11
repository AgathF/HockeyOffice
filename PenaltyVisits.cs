using System.Collections.Generic;
using System.Linq;
namespace HockeyOffice
{
    public class PenaltyVisit {public string Player;public int Side,Start,Released;}
    public partial class PeriodGame
    {
        public List<PenaltyVisit> BoxVisits=new List<PenaltyVisit>();
        void ReleasePenalty(int second){
            var visit=BoxVisits.LastOrDefault();
            if(visit!=null&&visit.Player==InBox)visit.Released=second;
            InBox=null;
        }
        internal PenaltyVisit BoxAt(int side,int second){
            var v=BoxVisits.LastOrDefault(x=>x.Side==side&&x.Start<second&&second<x.Released);
            if(v==null&&second==ClockSeconds&&second<PenaltyEnd&&Squad.Any(p=>p.Side==side&&p.Id==InBox))
                v=new PenaltyVisit{Side=side,Player=InBox,Start=PenaltyEnd-120,Released=PenaltyEnd};
            return v;
        }
    }
}
