using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Player
    {
        public double Fatigue, Rhythm=50, PracticeProgress;
        public int LocationClub=-1;
        public int FormTier(){return Rhythm<25?0:Rhythm<43?1:Rhythm<60?2:Rhythm<80?3:4;}
        public double Efficiency(double travel=0,double? projectedGap=null)
        {
            return Career.FormFactors[FormTier()]*(1-ClockPenalty(projectedGap??ClockGap))*(1-.0015*Math.Min(100,Fatigue+travel))*(1-.004*Math.Min(21,RehabDays));
        }
    }

    public partial class Career
    {
        public static readonly string[] FormNames={"Без практики","Набирает форму","Нейтральная","В тонусе","Пик формы"};
        public static readonly double[] FormFactors={.94,.97,1,1.025,1.05};
        public static readonly string[] Loads={"Восстановление","Лёгкая","Обычная","Интенсивная"};
        public int[] PracticePlan={-1,-1,-1,-1};

        internal static double Trip(Player p,int venue)
        {
            int from=p.LocationClub<0?p.Team:p.LocationClub;
            if(venue<0||from<0||venue==from)return 0;
            double km=LeagueData.Distance(from,venue);
            return km<5?0:Math.Min(14,1.5+km/520);
        }
        public int LoadFor(int team)
        {
            if(PracticePlan[team]>=0)return PracticePlan[team];
            var latest=Games.LastOrDefault(g=>g.Period==3&&(g.Home==team||g.Visitors==team));
            if(latest!=null && Day-latest.Day<=1)return 0;
            double tired=Players.Where(p=>p.Team==team).Select(p=>p.Fatigue).DefaultIfEmpty().Average();
            if(tired>=35)return 1;
            return Day%7==6?0:Day%7==4?1:Date.Month==8 && Day%3==0?3:2;
        }
        internal void Arrive(PeriodGame m)
        {
            foreach(var sk in m.Squad){
                var p=Players.Find(x=>x.Id==sk.Id);
                if(p==null)continue;
                p.Relocate(m.Home);
            }
        }
        internal void MatchLoad(PeriodGame m)
        {
            foreach(var sk in m.Squad.Where(s=>s.IceSeconds>0)){
                var p=Players.Find(x=>x.Id==sk.Id);
                if(p==null)continue;
                double minutes=sk.IceSeconds/60.0;
                p.Fatigue=Math.Min(100,p.Fatigue+minutes*(sk.Goalie?.48:1.28)*p.Body.Load);
                p.Rhythm=Math.Min(100,p.Rhythm+Math.Min(8,minutes/(sk.Goalie?7:2.5)));
            }
        }
        void PracticeDay()
        {
            PruneMentors();
            foreach(var p in Players)p.Acclimate();
            var random=new Random(unchecked(BargainingSeed+Day*7919+167));
            foreach(int team in Hockey.Teams){
                var match=Games.FirstOrDefault(g=>g.Day==Day&&(g.Home==team||g.Visitors==team));
                int mode=LoadFor(team);
                var coach=HeadCard(team);
                int camp=AtCamp(team)?Accounts[team].CampMode:0;
                foreach(var p in Players.Where(x=>x.Team==team)){
                    bool onIce=match!=null && match.Squad.Any(s=>s.Id==p.Id&&s.IceSeconds>0);
                    bool simulated=match==null && p.AppearanceDays.Contains(Day);
                    p.ConditionBody(onIce||simulated,!onIce&&!simulated&&p.ReturnDay>Day,match!=null?0:mode);
                    if(onIce){
                        p.Fatigue=Math.Max(0,p.Fatigue-5);continue;
                    }
                    if(simulated){
                        p.Fatigue=Math.Min(100,p.Fatigue+(p.Position=="Вратарь"?22:17)*p.Body.Load);p.Rhythm=Math.Min(100,p.Rhythm+6);continue;
                    }
                    bool rehab=p.ReturnDay>Day;
                    int load=rehab||match!=null?0:mode;
                    double recovery=new[]{18,12,8,2}[load]+camp*.8;
                    if(p.RecoveryLoss>0 || p.AgeIn(SeasonYear)>30){
                        p.PrepareDevelopment();
                        recovery*=Math.Max(.65,1-.006*Math.Max(0,p.AgeIn(SeasonYear)-30)*(110-p.NaturalFitness)/35.0-.022*p.RecoveryLoss);
                    }
                    p.Fatigue=Math.Min(100,Math.Max(0,p.Fatigue-recovery)+new[]{0,2,7,10}[load]);
                    double target=new[]{24,39,54,67}[load];
                    p.Rhythm=Math.Max(0,Math.Min(100,p.Rhythm+(target-p.Rhythm)*(load==3?.07:.05)));
                    if(p.Fatigue>65)p.Morale=Math.Max(0,p.Morale-.65*MoraleLossFactor(team));
                    if(load==0)continue;
                    double coaching=p.AgeIn(SeasonYear)>25?1:Measurements.Bound(1+.018*(CoachDevelopment(team,p)-75),.60,1.42);
                    p.PracticeProgress+=coaching*new[]{0,.4,1,1.65}[load]*(1+GroupEffect(coach,p,Date.Year)*.009)*MentorPractice(p)*(1+camp*.12);
                    if(p.PracticeProgress>=24){
                        p.PracticeProgress-=24;
                        if(p.Overall<p.Ceiling){
                            var eligible=Enumerable.Range(0,p.Attributes.Length).Where(i=>p.Attributes[i]<Math.Min(99,p.Ceiling+3) && p.CanTrainSkill(Date.Year,i)).ToArray();
                            if(eligible.Length>0){int train=eligible.Contains(p.TrainingFocus) && random.NextDouble()<.55?p.TrainingFocus:eligible[random.Next(eligible.Length)];p.Attributes[train]++;p.Overall=People.Rating(p.Position,p.Attributes);}
                        }
                    }
                    double chance=new[]{0,.00013,.00046,.0011}[load]*(.5+p.InjuryRisk/100.0)*(1+p.Fatigue/100);
                    if(random.NextDouble()<chance){
                        var injury=Health.Diagnose(random,p.Id,Day);
                        injury.Source="Тренировка";RegisterInjury(p,injury,random);
                        string message=p.Name+" · "+injury.Description+". Пропускает "+(injury.ReturnDay-Day-1)+" дн. Допуск "+DateOf(p.ReturnDay)+".";
                        Log("Травма на тренировке · "+message);
                        if(team==Club)Receive("Врач клуба","Травма на тренировке",message,Day);
                    }
                }
                PlanTrip(team);
            }
            // Unattached players maintain their playing weight independently between contracts.
            foreach(var p in Players.Where(x=>x.Team<0&&!x.Retired)){
                if(p.ReturnDay>Day||p.FatChangeKg>0||p.MuscleChangeKg<0||p.LowLoadDays>0)
                    p.ConditionBody(false,p.ReturnDay>Day,2);
            }
        }
        double MoraleLossFactor(int team){return 1-Staff[team].Psychology/300.0;}
    }
}
