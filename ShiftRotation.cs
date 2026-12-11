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
        readonly int team;
        public readonly double AverageAttack,AverageDefence;
        string lastBox;
        int lastShift=-1,lastStrength,lastLead;
        MatchPlayer[] current;
        public double Attack,Defence;
        public static MatchPlayer[] SpecialOrder(IEnumerable<MatchPlayer> pool,bool powerPlay)
        {return pool.OrderByDescending(p=>powerPlay?p.PowerSkill:p.KillSkill).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();}
        public ShiftRotation(MatchPlayer[] skaters,int club)
        {
            team=club;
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
        static void AddGroup(List<MatchPlayer> line,MatchPlayer[] pool,int start,int take,string box)
        {
            int initial=line.Count;
            for(int i=0;i<pool.Length && line.Count-initial<take;i++){
                var p=pool[(start+i)%pool.Length];
                if(p.Id!=box)line.Add(p);
            }
        }
        public MatchPlayer[] OnIce(int time,int lead,int strength,string box)
        {
            int shift=time/45;
            int situation=time>=3000?Math.Sign(lead):0;
            if(shift==lastShift && situation==lastLead && strength==lastStrength && box==lastBox)return current;
            lastShift=shift;lastLead=situation;lastStrength=strength;lastBox=box;
            var pattern=situation<0?AttackLate:situation>0?DefendLate:team==0?TopHeavy:Balanced;
            var list=new List<MatchPlayer>(5);
            int f=strength<0?2:3;
            var pool=strength>0?power:strength<0?kill:groups;
            int rotation=shift+(team==1?1:0);
            int forwardUnit=strength==0?pattern[rotation%pattern.Length]:rotation%2;
            int defenceUnit=strength==0?rotation%3:rotation%2;
            AddGroup(list,pool[0],forwardUnit*f,f,box);AddGroup(list,pool[1],defenceUnit*2,2,box);
            // A short roster can cover the remaining places with the other position.
            foreach(var group in pool){
                if(list.Count>=f+2)break;
                foreach(var p in group){
                    if(p.Id!=box && !list.Contains(p))list.Add(p);
                    if(list.Count>=f+2)break;
                }
            }
            current=list.ToArray();
            Attack=current.Select(p=>p.AttackSkill).DefaultIfEmpty(AverageAttack).Average();
            Defence=current.Select(p=>p.DefenceSkill).DefaultIfEmpty(AverageDefence).Average();
            return current;
        }
    }
}
