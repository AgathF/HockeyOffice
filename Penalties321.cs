using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        internal void Assess321(PenaltyVisit v,int time)
        {
            var held=Serving(v.Side,time);
            v.Start=time;
            if(!v.Coincidental && held.Length>=2)
            {
                var end=held.Select(p=>p.Released).OrderBy(n=>n).ToArray();
                foreach(var q in BoxVisits.Where(p=>p.Side==v.Side && !p.Coincidental && p.Start>time).OrderBy(p=>p.Start))
                {
                    end[0]=q.Released;
                    Array.Sort(end);
                }
                v.Start=end[0];
            }
            v.Released=v.Start+60*v.Minutes;
            v.Assessed321=time;
            BoxVisits.Add(v);
            var offender=Squad.Single(x=>x.Id==v.Player);
            offender.Minutes+=v.Minutes+v.Misconduct;
            offender.Played=true;
            Penalties[v.Side]++;
            if(v.Start>time || v.Coincidental) offender.FightUntil=Math.Max(offender.FightUntil,v.Released);
            Note321("penalty",time,"Удаление · "+offender.Name+" · "+v.Minutes+" мин · "+v.Reason+
                (v.Start>time?" · отсчёт с "+MatchPlayer.Clock(v.Start):""),v.Side,offender.Id,v.Opponent);
        }

        internal void Coincide321(int t,PenaltyVisit a,PenaltyVisit b)
        {
            bool reduce=(Stage>=2 || t<3600) && a.Minutes==2 && b.Minutes==2 &&
                !Serving(0,t).Any() && !Serving(1,t).Any();
            a.Coincidental=b.Coincidental=!reduce;
            Assess321(a,t);
            Assess321(b,t);
        }

        private void Reschedule321(int t,int side)
        {
            var queue=BoxVisits.Where(v=>v.Side==side && !v.Coincidental && v.Start>=t &&
                v.Assessed321>0 && v.Assessed321<v.Start).OrderBy(v=>v.Start).ToArray();
            if(queue.Length==0)return;
            var ends=BoxVisits.Where(v=>v.Side==side && !v.Coincidental && !queue.Contains(v) && v.Released>t)
                .Select(v=>v.Released).Concat(new[]{t,t}).OrderByDescending(x=>x).Take(2).ToArray();
            foreach(var v in queue)
            {
                int i=ends[0]<=ends[1]?0:1;
                v.Start=ends[i];
                v.Released=ends[i]=v.Start+60*v.Minutes;
                Squad.Single(p=>p.Id==v.Player).FightUntil=v.Released;
            }
        }

        internal void Signal321(PenaltyVisit v,int time)
        {
            rules.Pending=v;
            Note321("signal",time,"Рука поднята · отложенный штраф · "+v.Reason,v.Side,v.Player,v.Opponent);
        }

        internal void Settle321(int time,bool goal)
        {
            var v=rules.Pending;
            if(v==null) return;
            rules.Pending=null;
            var held=Serving(v.Side,time-1);
            bool alreadyMinor=held.Length>Serving(1-v.Side,time-1).Length && held.Any(h=>h.Minutes!=5);
            if(goal && !alreadyMinor && v.Minutes!=5)
            {
                if(v.Minutes==2)
                {
                    Note321("wash",time,"Засчитан гол · отложенный малый снят",v.Side,v.Player);
                    return;
                }
                v.Minutes=2;
            }
            Assess321(v,time);
        }

        private void Extra321(int side,int t,MatchPlayer[][] active,MatchPlayer[] pool,MatchPlayer goalie)
        {
            if(rules!=null && rules.Pending!=null && rules.Pending.Side==1-side && (!EmptyNet[side] || rules.ExtraSide==side))
            {
                var p=pool.Where(x=>!x.Dismissed && x.FightUntil<=t && !active[side].Contains(x) &&
                    !BoxVisits.Any(v=>v.Player==x.Id && v.Released>t)).OrderByDescending(x=>x.Id==ExtraId[side]).ThenByDescending(x=>x.AttackSkill).FirstOrDefault();
                if(p!=null && active[side].Length<6)
                {
                    bool fresh=rules.ExtraSide<0;
                    rules.ExtraSide=side;
                    active[side]=active[side].Concat(new[]{p}).ToArray();
                    EmptyNet[side]=true;
                    ExtraId[side]=p.Id;
                    ExtraSeconds[side]+=5;
                    if(fresh) Note321("extra",t,"Вместо вратаря · "+p.Name,side,p.Id,goalie.Id);
                }
            }
        }

        private void Return321(int t,MatchPlayer[] keepers,MatchPlayer[][] units)
        {
            if(rules==null || rules.ExtraSide<0 || (rules.Pending!=null && t%1200!=0 && (t!=3900 || Stage>=2)))return;
            int side=rules.ExtraSide;
            string id=ExtraId[side];
            units[side]=units[side].Where(p=>p.Id!=id).ToArray();
            RestoreKeeper(side,t,keepers[side]);
            rules.ExtraSide=-1;
            UpdateUnits(units,keepers);
        }

        private void FinishTick321(int t,MatchPlayer[] keepers,MatchPlayer[][] units)
        {
            FinishMove322(keepers);
            RecordPositions(units,keepers);
            Return321(t,keepers,units);
        }
    }
}
