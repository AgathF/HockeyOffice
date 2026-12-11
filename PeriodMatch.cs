using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public class MatchPlayer
    {
        public string Id,Name;
        public int Side, ShotSkill, PassSkill, Discipline, Goals, Assists, Shots, Minutes, Against, Saves;
        public bool Goalie, Played;
        public double KeeperRating;
    }
    public class PeriodGame
    {
        public int Day,Seed,Home,Period,PenaltyEnd;
        public string InBox;
        public double[] Rates=new double[2];
        public int[] Score=new int[2], PowerGoals=new int[2], ShortGoals=new int[2], Penalties=new int[2];
        public List<MatchPlayer> Squad=new List<MatchPlayer>();
        public List<string> Events=new List<string>();
        public static MatchPlayer Pick(Random random,MatchPlayer[] group,Func<MatchPlayer,int> weight)
        {
            int total=group.Sum(weight);
            if(total<=0)return null;
            int ticket=random.Next(total);
            foreach(var p in group){ticket-=weight(p);if(ticket<0)return p;}
            return null;
        }
        void Event(int second,string description)
        {
            Events.Add(string.Format("{0:00}:{1:00}   {2}",second/60,second%60,description));
        }
        string Club(int side){return Hockey.Clubs[side==0?Home:1-Home];}
        public bool NextPeriod()
        {
            if(Period>=3)return false;
            var random=new Random(unchecked(Seed+104729*Period));
            var skaters=new[]{Squad.Where(p=>p.Side==0&&!p.Goalie).ToArray(),Squad.Where(p=>p.Side==1&&!p.Goalie).ToArray()};
            var keepers=new[]{Squad.Where(p=>p.Side==0&&p.Goalie).ToArray(),Squad.Where(p=>p.Side==1&&p.Goalie).ToArray()};
            var current=keepers.Select(g=>g.Last(p=>p.Played)).ToArray();
            int start=Period*1200;
            int[] previous=(int[])Score.Clone();Period++;
            Events.Add("Период "+Period);
            for(int t=start;t<start+1200;t+=5){
                if(t>=PenaltyEnd)InBox=null;
                if(InBox==null && random.NextDouble()<.011){
                    int side=random.Next(2);
                    var penalized=Pick(random,skaters[side],p=>Math.Max(10,110-p.Discipline));
                    InBox=penalized.Id;PenaltyEnd=t+120;Penalties[side]++;penalized.Minutes+=2;
                    Event(t,Club(side)+" · удаление на 2 минуты · "+penalized.Name);
                }
                for(int side=0;side<2;side++){
                    int opp=1-side;
                    bool pk=InBox!=null && skaters[side].Any(p=>p.Id==InBox);
                    bool pp=InBox!=null && !pk;
                    double manpower=pp?1.65:pk?.40:1;
                    if(random.NextDouble()>=.040*manpower)continue;
                    var eligible=skaters[side].Where(p=>p.Id!=InBox).ToArray();
                    var shooter=Pick(random,eligible,p=>p.ShotSkill);
                    if(shooter==null)continue;
                    shooter.Shots++;
                    var keeper=current[opp];
                    double ratingChange=keepers[opp][0].KeeperRating-keeper.KeeperRating;
                    double conversion=Rates[side]/28.8*Math.Exp(.35*ratingChange/40);
                    if(random.NextDouble()>=conversion){keeper.Saves++;continue;}
                    Score[side]++;shooter.Goals++;keeper.Against++;
                    string helpers="";
                    var passers=eligible.Where(p=>p!=shooter).ToArray();
                    if(passers.Length>0 && random.NextDouble()<.84){
                        var first=Pick(random,passers,p=>p.PassSkill);first.Assists++;helpers=first.Name;
                        passers=passers.Where(p=>p!=first).ToArray();
                        if(passers.Length>0 && random.NextDouble()<.71){
                            var second=Pick(random,passers,p=>p.PassSkill);second.Assists++;helpers+=", "+second.Name;
                        }
                    }
                    if(pp){PowerGoals[side]++;InBox=null;}
                    if(pk)ShortGoals[side]++;
                    Event(t,Score[0]+":"+Score[1]+"   "+Club(side)+" · "+shooter.Name+
                        (helpers==""?"":" ("+helpers+")")+(pp?" · большинство":pk?" · меньшинство":" · равные составы"));
                    if(keeper==keepers[opp][0] && keepers[opp].Length>1 && keeper.Against>=4 && Score[side]-Score[opp]>=3){
                        current[opp]=keepers[opp][1];current[opp].Played=true;
                        Event(t,Club(opp)+" · замена вратаря · "+keeper.Name+" → "+current[opp].Name);
                    }
                }
            }
            Events.Add(string.Format("За период {0}:{1}   ·   после {2} мин {3}:{4}",Score[0]-previous[0],Score[1]-previous[1],Period*20,Score[0],Score[1]));
            return true;
        }
    }
    public partial class Career
    {
        public List<PeriodGame> Games=new List<PeriodGame>();
        public PeriodGame CreateMatch(int home,int[] styles,Player[] goalies,bool homeIce,int seed)
        {
            var sides=new SideProfile[2];
            var match=new PeriodGame{Day=Day,Home=home,Seed=seed};
            for(int i=0;i<2;i++){
                int team=i==0?home:1-home,style=styles[i];
                sides[i]=Profile(team,style,goalies[i]);
                var keepers=Unit(team,"Вратарь",style,int.MaxValue).OrderByDescending(p=>p.Name==sides[i].Starter).Take(2).ToArray();
                var skaters=Unit(team,"Нападающий",style,12).Concat(Unit(team,"Защитник",style,6)).ToArray();
                if(keepers.Length==0 || skaters.Length<2)throw new InvalidOperationException("Для матча клубу нужны вратарь и как минимум два полевых игрока.");
                foreach(var p in skaters.Concat(keepers)){
                    bool goalie=p.Position=="Вратарь";
                    match.Squad.Add(new MatchPlayer{Id=p.Id,Name=p.Name,Side=i,Goalie=goalie,Played=!goalie||p==keepers[0],
                        ShotSkill=Math.Max(1,p.Attributes[1])*(p.Position=="Защитник"?2:5),PassSkill=1+p.Attributes[2],
                        Discipline=p.Discipline,KeeperRating=goalie?Hockey.Weighted(p.Attributes,new[]{2,4,0,3,4,2})+.06*(p.Familiarity[style]-65):0});
                }
            }
            var odds=Forecast(sides[0],sides[1],homeIce);
            match.Rates=new[]{odds.HomeGoals,odds.AwayGoals};
            return match;
        }
        public bool PlayPeriod(PeriodGame match)
        {
            var existing=Games.FirstOrDefault(g=>g.Day==match.Day);
            if(existing!=null && existing!=match)return false;
            if(existing==null){
                if(match.Day!=Day || MatchDays.Contains(Day))return false;
                Games.Add(match);
            }
            if(!match.NextPeriod())return false;
            if(match.Period==3){
                if(!MatchDays.Contains(match.Day))MatchDays.Add(match.Day);
                foreach(var skater in match.Squad.Where(p=>p.Played)){
                    var player=Players.FirstOrDefault(p=>p.Id==skater.Id);
                    int team=skater.Side==0?match.Home:1-match.Home;
                    if(player!=null && player.Team==team && !player.AppearanceDays.Contains(match.Day))player.AppearanceDays.Add(match.Day);
                }
                Log("Контрольный матч · "+Hockey.Clubs[match.Home]+" "+match.Score[0]+":"+match.Score[1]+" "+Hockey.Clubs[1-match.Home]);
            }
            return true;
        }
    }
}
