using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Club-specific design profiles. Values are fictional and travel with the career.
    public class ClubStaff
    {
        public int PowerPlay,PenaltyKill,Goalkeeping,Psychology;
        public int LastSession=-1;
        public static ClubStaff[] Start()
        {
            return new[]{
                new ClubStaff{PowerPlay=85,PenaltyKill=76,Goalkeeping=82,Psychology=78},
                new ClubStaff{PowerPlay=78,PenaltyKill=86,Goalkeeping=79,Psychology=84}};
        }
        public static string Approach(int team)
        {
            return team==0?"Тренер ищет завершителя, распасовщика и партнёра для подстраховки. В концовке чаще доверяет лидерам.":
                "Тренер сочетает скорость с отбором, распределяет смены ровнее и использует сдерживающую тройку.";
        }
    }
    public partial class Career
    {
        public ClubStaff[] Staff=ClubStaff.Start();
        public static string Assignment(int team,string position,int index)
        {
            if(position=="Вратарь")return index==0?"Старт":index==1?"Сменщик":"Резерв";
            if(position=="Защитник")return index>=6?"Резерв":index%2==0?"Первый пас":"Страховка";
            if(index>=12)return "Резерв";
            if(index/3==2)return new[]{"Давление","Отбор","Страховка"}[index%3];
            return (team==0?new[]{"Завершение","Последний пас","Страховка"}:new[]{"Скорость","Последний пас","Отбор"})[index%3];
        }
        static double Takeaway(int defence,int physical){return .55*physical+.45*defence;}
        static double JobSkill(Player p,string job)
        {
            var a=p.Attributes;
            switch(job){
                case "Завершение":return .8*a[1]+.2*a[3];
                case "Последний пас":return .7*a[2]+.3*a[3];
                case "Первый пас":return .7*a[2]+.3*a[0];
                case "Скорость":return .8*a[0]+.2*a[3];
                case "Давление":return .55*a[0]+.45*a[5];
                case "Отбор":return Takeaway(a[4],a[5]);
                default:return .8*a[4]+.2*a[0];
            }
        }
        public double RecentSelection(Player p,int team)
        {
            if(p.Position=="Вратарь"){
                double form=0,weight=1;
                foreach(var m in RecentClubGames(team)){
                    var sk=m.Squad.FirstOrDefault(x=>x.Id==p.Id&&x.Played&&x.IceSeconds>0);
                    if(sk==null)continue;
                    int faced=sk.Against+sk.Saves;
                    double expected=m.TrackLocations?m.ShotLog.Where(s=>s.Keeper==p.Id).Sum(s=>s.Chance):.091*faced;
                    form+=weight*Math.Max(-3.5,Math.Min(2.5,expected-sk.Against))*Math.Min(1,faced/15.0);
                    weight*=.68;
                }
                return Math.Max(-7,Math.Min(4,1.3*form));
            }
            var games=RecentClubGames(team);
            double sum=0;int appearances=0;
            foreach(var m in games){
                var sk=m.Squad.FirstOrDefault(x=>x.Id==p.Id && x.Played && m.TeamAt(x.Side)==team);
                if(sk==null)continue;
                appearances++;
                if(sk.EvenSeconds>=240)sum+=Math.Max(-2,Math.Min(2,1.7*(sk.EvenFor-sk.EvenAgainst)-.3*sk.EvenGoalsAgainst));
                sum+=HeadProfile(team)==0?.8*sk.Goals+.65*sk.Assists+.08*sk.Shots-.07*sk.Minutes:
                    .45*(sk.Goals+sk.Assists)+Math.Min(1.3,sk.KillSeconds/120.0)-.18*sk.Minutes;
            }
            return appearances==0?0:Math.Max(-4,Math.Min(4,sum/appearances));
        }
        System.Collections.Generic.IEnumerable<PeriodGame> RecentClubGames(int team){
            int found=0;
            for(int i=Games.Count-1;i>=0 && found<3;i--){var m=Games[i];if(m.Period==3 && m.Day<Day && (m.Home==team||m.Visitors==team)){found++;yield return m;}}
        }
        double SelectionBase(Player p,int team,int style,CoachCard coach)
        {
            double preferred=team==Club && p.Id==CoachPick && Day<CoachPickUntil?10:0;
            var relationship=Bond(p.Id,CoachKey(HeadName(team)));
            if(relationship!=null && relationship.ReviewGames>0)preferred+=6;
            return .06*BondLevel(relationship)+.50*CoachScore(p,team,style)+.055*(p.Morale-50)+RecentSelection(p,team)+preferred+.08*GroupEffect(coach,p,Date.Year)+70*(p.Efficiency()-1);
        }
        Player[] RankUnit(int team,string position,int style,int count)
        {
            return ProjectUnit(team,position,style,count,Players.Where(p=>p.Team==team && p.Position==position && p.ReturnDay<=Day));
        }
        Player[] ProjectUnit(int team,string position,int style,int count,IEnumerable<Player> candidates)
        {
            var pool=candidates.ToList();
            var coach=HeadCard(team);
            var baseScore=pool.ToDictionary(p=>p,p=>SelectionBase(p,team,style,coach));
            if(position=="Вратарь"){
                var recent=Games.Where(m=>m.Period==3 && m.BenchVersion>0 && m.Day==Day-1)
                    .SelectMany(m=>m.Squad).Where(x=>x.Goalie && x.IceSeconds>=2400).Select(x=>x.Id).ToList();
                return pool.OrderByDescending(p=>baseScore[p]+.5*PreparedKeeper(p,team,style)
                    -(recent.Contains(p.Id)?4.5:0)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(count).ToArray();
            }
            var result=new List<Player>();
            while(result.Count<count && pool.Count!=0){
                string job=Assignment(HeadProfile(team),position,result.Count);
                var best=pool.OrderByDescending(p=>baseScore[p]+.50*(job=="Резерв"?p.Overall:JobSkill(p,job)))
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).First();
                result.Add(best);pool.Remove(best);
            }
            return result.ToArray();
        }
        double PreparedKeeper(Player p,int team,int style,int venue=-1)
        {
            p.PrepareDevelopment();
            int[] weights={2,4,0,3,4,2};
            return .24*(Hockey.Fit(p,style)-p.Overall)+.09*(p.HockeySense-p.Attributes[4])+p.EfficiencyAt(venue)*(Hockey.Weighted(p.Attributes,weights)+p.Body.Weighted(weights))+.06*(p.Familiarity[style]-65)
                +.1*(Staff[team].Goalkeeping-75)+.045*(p.Morale-50);
        }
        static int SpecialSkill(Player p,int team,bool power)
        {
            int[] a=p.Attributes;
            double skill=power?(team==0?.50*a[2]+.30*a[1]+.20*a[3]:.50*a[1]+.30*a[2]+.20*a[0]):
                (team==0?.55*a[4]+.30*a[0]+.15*a[5]:.50*a[4]+.30*a[5]+.20*a[0]);
            return (int)Math.Round(10*skill);
        }
        public string Session(Player p)
        {
            if(p==null || p.Team!=Club)return "Выберите игрока своего клуба.";
            if(p.Morale>=50)return "Настроение игрока устойчивое. Сегодня помощь не требуется.";
            var staff=Staff[Club];
            if(staff.LastSession==Day)return "Сегодня психолог уже провёл индивидуальную встречу.";
            staff.LastSession=Day;
            p.Morale=Math.Min(50,p.Morale+staff.Psychology/14.0);
            string result="Психолог провёл встречу с "+p.Name+". Настроение "+p.Morale.ToString("F0")+"/100.";
            Log(result);return result;
        }
        void RecoverMorale()
        {
            foreach(var p in Players.Where(x=>x.Team>=0)){
                if(p.Morale<50)p.Morale=Math.Min(50,p.Morale+Staff[p.Team].Psychology/100.0);
                else p.Morale=Math.Max(50,p.Morale-.6);
            }
        }
        void MatchMood(PeriodGame m)
        {
            foreach(var sk in m.Squad.Where(s=>s.Played)){
                var p=Players.FirstOrDefault(x=>x.Id==sk.Id);
                int team=m.TeamAt(sk.Side);
                if(p==null || p.Team!=team)continue;
                int difference=m.Score[sk.Side]-m.Score[1-sk.Side];
                double change=Math.Sign(difference)*3+Math.Min(2,sk.Goals+sk.Assists);
                if(sk.Goalie && sk.Against>=4)change-=2;
                if(!sk.Goalie && p.Role==Hockey.Roles[2] && sk.IceSeconds<900)change-=2;
                if(change<0)change*=MoraleLossFactor(team)*(1-.009*GroupEffect(HeadCard(team),p,Date.Year));
                p.Morale=Math.Max(0,Math.Min(100,p.Morale+change));
            }
        }
    }
}
