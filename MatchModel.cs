using System;
using System.Linq;

namespace HockeyOffice
{
    public class SideProfile
    {
        public double Attack,Defence,Goalie,Learning,Tempo;
        public string Starter;
        public int Style;
    }
    public partial class Career
    {
        public int SystemFor(int team){return ClubStyle(team);}
        Player[] Unit(int team,string position,int style,int count)
        {
            return Players.Where(p=>p.Team==team && p.Position==position)
                .OrderByDescending(p=>CoachScore(p,team,style)+(team==Club && p.Id==CoachPick && Day<CoachPickUntil?10:0))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).Take(count).ToArray();
        }
        static double UnitSkill(Player[] unit,int[] weights)
        {
            if(unit.Length==0)return 55;
            double sum=0,minutes=0;
            for(int i=0;i<unit.Length;i++){
                double weight=1-.35*i/Math.Max(1,unit.Length-1);
                sum+=weight*Hockey.Weighted(unit[i].Attributes,weights);
                minutes+=weight;
            }
            return sum/minutes;
        }
        public SideProfile Profile(int team,int style,Player goalie)
        {
            var forwards=Unit(team,"Нападающий",style,12);
            var defenders=Unit(team,"Защитник",style,6);
            if(goalie==null || goalie.Team!=team || goalie.Position!="Вратарь")
                goalie=Unit(team,"Вратарь",style,1).FirstOrDefault();
            var unit=forwards.Concat(defenders).ToArray();
            double learning=unit.Select(p=>p.Familiarity[style]).DefaultIfEmpty(50).Average();
            var attack=new[]{2,4,3,2,0,0};
            var defence=new[]{1,0,1,0,5,2};
            double trust=unit.Select(p=>(double)p.TrustCoach).DefaultIfEmpty(50).Average();
            double communication=(Hockey.CoachCommunication[team]-70)*.045+(trust-50)*.045;
            double execution=(learning-65)*.12+communication;
            return new SideProfile{
                Style=style,Learning=learning,Tempo=new[]{.98,1.06,1.09,.91}[style],
                Attack=.78*UnitSkill(forwards,attack)+.22*UnitSkill(defenders,attack)+execution+new[]{1,2,2,-2}[style],
                Defence=.68*UnitSkill(defenders,defence)+.32*UnitSkill(forwards,defence)+execution+new[]{1,-1,-2,3}[style],
                Goalie=goalie==null?55:Hockey.Weighted(goalie.Attributes,new[]{2,4,0,3,4,2})+.06*(goalie.Familiarity[style]-65),
                Starter=goalie==null?"Резерв (оценка 55)":goalie.Name};
        }
        static double GoalRate(SideProfile attackers,SideProfile opponents,double rink)
        {
            double mismatch=attackers.Attack-.65*opponents.Defence-.35*opponents.Goalie;
            double tempo=Math.Sqrt(attackers.Tempo*opponents.Tempo);
            return Math.Max(.35,Math.Min(8,2.5*tempo*Math.Exp(mismatch/40+rink)));
        }
        public static MatchOdds Forecast(SideProfile home,SideProfile away,bool homeIce)
        {
            return MatchOdds.FromRates(GoalRate(home,away,homeIce?.055:0),GoalRate(away,home,homeIce?-.055:0));
        }
    }
}
