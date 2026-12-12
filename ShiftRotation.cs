using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // The bench is rebuilt from the frozen match sheet on resume.
    internal class ShiftRotation
    {
        readonly MatchPlayer[][] groups;
        readonly MatchPlayer[][] power,kill;
        readonly int team,attackFrom,defendFrom;
        public readonly double AverageAttack,AverageDefence;
        string lastBox,lastSecondBox;int lastMissing;bool lastFourForwards;
        int lastShift=-1,lastStrength,lastLead;
        MatchPlayer[] current;
        public double Attack,Defence;
        public static MatchPlayer[] SpecialOrder(IEnumerable<MatchPlayer> pool,bool powerPlay)
        {return pool.OrderByDescending(p=>powerPlay?p.PowerSkill:p.KillSkill).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();}
        public ShiftRotation(MatchPlayer[] skaters,int club,int style=0,int skill=0,int flex=75)
        {
            team=club;
            int adjustment=skill<=0?0:Math.Max(-135,Math.Min(135,3*(skill-75)+2*(flex-75)));
            attackFrom=3000-adjustment-(style==2?120:style==1?45:style==3?-60:0);
            defendFrom=3000-adjustment-(style==3?135:style==2?-90:0);
            groups=new[]{skaters.Where(p=>!p.Defender).OrderBy(p=>p.Order).ToArray(),
                skaters.Where(p=>p.Defender).OrderBy(p=>p.Order).ToArray()};
            power=groups.Select(group=>SpecialOrder(group,true)).ToArray();
            kill=groups.Select(group=>SpecialOrder(group,false)).ToArray();
            AverageAttack=skaters.Average(p=>p.AttackSkill);AverageDefence=skaters.Average(p=>p.DefenceSkill);
        }
        static readonly int[] TopHeavy={0,1,2,0,1,3,0,2};
        static readonly int[] Balanced={0,1,2,3,0,1,2,3};
        static readonly int[] AttackLate={0,1,0,2,1,0,3,1};
        static readonly int[] DefendLate={2,0,1,2,3,0,2,1};
        static void AddGroup(int time,List<MatchPlayer> line,MatchPlayer[] pool,int start,int take,string box,string secondBox)
        {
            int initial=line.Count;
            for(int i=0;i<pool.Length && line.Count-initial<take;i++){
                var p=pool[(start+i)%pool.Length];
                if(!p.Dismissed && p.FightUntil<=time && p.Id!=box && p.Id!=secondBox)line.Add(p);
            }
        }
        public MatchPlayer[] OnIce(int time,int lead,int strength,string box,string secondBox=null,int missing=-1,bool fourForwards=false)
        {
            int shift=time/45;
            int situation=time>=(lead<0?attackFrom:defendFrom)?Math.Sign(lead):0;
            if(missing<0)missing=strength<0?1:0;
            if(fourForwards==lastFourForwards && secondBox==lastSecondBox && missing==lastMissing && shift==lastShift && situation==lastLead && strength==lastStrength && box==lastBox&&!current.Any(p=>p.Dismissed||p.FightUntil>time))return current;
            lastFourForwards=fourForwards;lastSecondBox=secondBox;lastMissing=missing;lastShift=shift;lastLead=situation;lastStrength=strength;lastBox=box;
            var pattern=situation<0?AttackLate:situation>0?DefendLate:team==0?TopHeavy:Balanced;
            var list=new List<MatchPlayer>(5);
            int backs=strength>0 && fourForwards?1:2;
            int f=5-missing-backs;
            var pool=strength>0?power:strength<0?kill:groups;
            int rotation=shift+(team==1?1:0);
            int forwardUnit=strength==0?pattern[rotation%pattern.Length]:rotation%2;
            int defenceUnit=strength==0?rotation%3:rotation%2;
            AddGroup(time,list,pool[0],forwardUnit*f,f,box,secondBox);AddGroup(time,list,pool[1],defenceUnit*backs,backs,box,secondBox);
            // A short roster can cover the remaining places with the other position.
            foreach(var group in pool){
                if(list.Count>=f+backs)break;
                foreach(var p in group){
                    if(!p.Dismissed && p.FightUntil<=time && p.Id!=box && p.Id!=secondBox && !list.Contains(p))list.Add(p);
                    if(list.Count>=f+backs)break;
                }
            }
            current=list.ToArray();
            Attack=current.Select(p=>p.AttackSkill).DefaultIfEmpty(AverageAttack).Average();
            Defence=current.Select(p=>p.DefenceSkill).DefaultIfEmpty(AverageDefence).Average();
            return current;
        }
    }
}
