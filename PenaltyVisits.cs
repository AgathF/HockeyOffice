using System;
using System.Collections.Generic;
using System.Linq;
namespace HockeyOffice
{
    public class PenaltyVisit {public string Player;public int Side,Start,Released;}
    public partial class PeriodGame
    {
        public List<PenaltyVisit> BoxVisits=new List<PenaltyVisit>();
        internal PenaltyVisit[] Serving(int side,int time){
            return BoxVisits.Where(v=>v.Side==side && v.Start<=time && time<v.Released).OrderBy(v=>v.Released).ToArray();
        }
        void AddMinor(int time,Random rng,MatchPlayer[] eligible,int side){
            if(eligible.Length<=1)return;
            var p=Pick(rng,eligible,s=>Math.Max(10,110-s.Discipline));
            InBox=p.Id;PenaltyEnd=time+120;
            BoxVisits.Add(new PenaltyVisit{Player=p.Id,Side=side,Start=time,Released=time+120});
            Penalties[side]++;p.Minutes+=2;Possession(-1);
            Event(time,Club(side)+" · удаление на 2 минуты · "+p.Name);
        }
        static string Occupant(PenaltyVisit[] visits,int i){return i<visits.Length?visits[i].Player:null;}
        void ReleasePenalty(int second,int side){
            if(UnitMovement){
                var active=Serving(side,second-1);
                if(active.Length>0)active[0].Released=second;
                InBox=null;return;
            }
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
