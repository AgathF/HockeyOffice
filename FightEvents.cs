using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class MatchPlayer { public int FightUntil; }
    public partial class PeriodGame
    {
        public int[] TensionUntil=new int[2];
        public int[] FightSpirit=new int[2];
        public int Fights;
        internal double Restraint(int side,int time,MatchPlayer[] eligible,MatchPlayer[] opponents){
            if(opponents.Length==0||eligible.Length==0)return 1;
            double presence=Math.Max(0,opponents.Max(q=>q.Temper)-65)/35.0;
            if(time<TensionUntil[side])presence+=.8;
            if(presence==0)return 1;
            double discipline=eligible.Average(x=>x.Discipline-.35*x.Roughness);
            return Measurements.Bound(1+presence*(47-discipline)*.002,.90,1.12);
        }
        internal bool Fight(int time,Random rng,MatchPlayer initiator,MatchPlayer other){
            if(initiator.Goalie||other.Goalie||!UnitMovement||time>=3600||Fights>=3||
               initiator.Side==other.Side||initiator.FightUntil>time||other.FightUntil>time||
               initiator.Dismissed||other.Dismissed||Squad.Any(x=>x.FightUntil>time))return false;
            if(Enumerable.Range(0,2).Any(t=>Squad.Count(x=>x.Side==t&&!x.Goalie&&!x.Dismissed)<8))return false;
            int side=initiator.Side;
            double chance=.07+.005*Math.Min(initiator.Temper,other.Temper)+.002*initiator.Temper;
            if(rng.NextDouble()>Math.Min(.83,chance))return false;
            Fights++;
            bool instigator=initiator.Discipline<55&&rng.NextDouble()<.35;
            bool standingUp=BoxVisits.Any(v=>v.Side!=side&&v.Start>=time-180&&v.Impact>=2);
            foreach(var p in new[]{initiator,other}){
                p.FightUntil=time+300;
                bool extra=p==initiator&&instigator;
                bool eject=extra&&time>=3300||p.Minutes>=5&&rng.NextDouble()<.15;
                if(eject)p.Dismissed=true;
                p.Minutes+=5+(extra?2:0)+(eject?20:0);Penalties[p.Side]++;
                BoxVisits.Add(new PenaltyVisit{Player=p.Id,Side=p.Side,Start=time,Released=time+300,Minutes=5,
                    Opponent=p==initiator?other.Id:initiator.Id,Confrontation=true,Impact=2,Coincidental=true,
                    Misconduct=eject?20:0,Reason="Драка · обоюдные большие штрафы"});
                if(extra){
                    BoxVisits.Add(new PenaltyVisit{Player=p.Id,Side=p.Side,Start=time,Released=time+120,Minutes=2,Reason="Зачинщик драки"});
                    p.FightUntil+=120;
                }
                TensionUntil[p.Side]=time+480;
            }
            Possession(-1);
            int reaction=instigator?-2:standingUp&&initiator.Support>=50?2:Score[side]<Score[1-side]&&initiator.Support>=65?1:0;
            FightSpirit[side]+=reaction;
            Event(time,"Драка · "+initiator.Name+" и "+other.Name+" · обоим по 5 мин"+
                (instigator?" · зачинщику ещё 2 мин":" · составы равные")+
                (initiator.Dismissed||other.Dismissed?" · удаление до конца игры":"")+
                (reaction==0?"":reaction>0?" · партнёры поддержали своего":" · скамейка недовольна лишним штрафом"));
            return true;
        }
    }
    public partial class Career
    {
        internal void AfterFight(PeriodGame m){
            if(m.Fights==0)return;
            for(int i=0;i<2;i++){
                int team=m.TeamAt(i);
                int signal=m.FightSpirit[i]-m.BoxVisits.Count(v=>v.Coincidental&&v.Side!=i&&v.TimeLoss);
                foreach(var sk in m.Squad.Where(s=>s.Side==i&&s.Played)){
                    var p=Players.Find(x=>x.Id==sk.Id);if(p==null)continue;
                    double swing=signal>=0?signal*p.Teamwork/100.0:signal*MoraleLossFactor(team);
                    p.Morale=Measurements.Bound(p.Morale+Measurements.Bound(swing,-2,2),0,100);
                }
            }
        }
    }
}
