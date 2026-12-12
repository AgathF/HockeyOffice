using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Player
    {
        public int NaturalFitness,PeakAge,HockeySense,RecoveryLoss,RehabDays;
        public bool Retired;
        internal int AgeIn(int year)
        {
            // When the roster has no age, use a reproducible simulation age only.
            return year-(BirthYear>0?BirthYear:2026-(21+Health.Risk(Id)%12));
        }
        internal void PrepareDevelopment()
        {
            if(NaturalFitness>0)return;
            int build=Position=="Вратарь"?Attributes[0]:(Attributes[0]+Attributes[5])/2;
            NaturalFitness=Math.Max(36,Math.Min(97,build+(Health.Risk(Id+"fitness")-50)/3));
            PeakAge=(Position=="Вратарь"?28:Position=="Защитник"?26:25)+(Health.Risk(Id+"peak")%5)-2;
            HockeySense=Attributes[4];
        }
        internal int PhysicalPeak {get{return PeakAge+(NaturalFitness-72)/8;}}
        internal double AgingRate(int year,int index)
        {
            PrepareDevelopment();
            bool goalie=Position=="Вратарь";
            bool fast=index==0 || (goalie?index==1:index==5);
            bool learned=index==4 || index==2;
            int age=AgeIn(year);
            int peak=fast?PhysicalPeak:learned?PeakAge+6:PeakAge+2;
            if(age<=peak){
                double growth=(peak-age+1)*(learned?.21:.44);
                return Math.Min(age<=22?3.2:2,Math.Max(.35,growth));
            }
            int past=age-peak;
            return -Math.Min(fast?5:learned?1.5:2.8,past*(fast?.47:learned?.13:.26))*
                (fast?Math.Max(.65,1-(NaturalFitness-72)/75.0+RecoveryLoss*.035):1);
        }
        internal bool CanTrainSkill(int year,int index)
        {
            return AgingRate(year,index)>-.8;
        }
    }
    public partial class Career
    {
        static int[] NextSkills(Player p,int year,int[] values)
        {
            int room=Math.Max(0,p.Ceiling-People.Rating(p.Position,values));
            var result=new int[values.Length];
            for(int i=0;i<values.Length;i++){
                double rate=p.AgingRate(year,i);
                if(rate>0){
                    double opportunity=p.Team<0?.65:.78+.22*Math.Min(1,p.LastSeasonGames/(p.Position=="Вратарь"?30.0:45.0));
                    double availability=1-.70*p.LastSeasonMissed/365.0;
                    rate=Math.Min(room,rate)*opportunity*availability*(1-Math.Min(.35,p.RecoveryLoss*.035));
                }
                // Deterministic fractional rounding; forecasts and saved careers use the same trajectory.
                int whole=(int)Math.Floor(rate);
                double portion=((Health.Risk(p.Id+i)*37L+year*61L)%101)/101.0;
                result[i]=Math.Max(1,Math.Min(99,values[i]+whole+(portion<rate-whole?1:0)));
            }
            return result;
        }
        void DevelopPlayers()
        {
            foreach(var p in Players.Where(x=>!x.Retired)){
                p.Attributes=NextSkills(p,SeasonYear,p.Attributes);
                p.Overall=People.Rating(p.Position,p.Attributes);
                if(p.LastSeasonGames>=15 && p.HockeySense<96)p.HockeySense++;
            }
        }
        internal string DevelopmentText(Player p)
        {
            p.PrepareDevelopment();
            if(p.Team!=Club && Best(p)==null && !p.Known)return "Возрастная траектория пока не изучена.";
            return (p.BirthYear>0?"Возраст в сезоне ":"Модельный возраст ")+p.AgeIn(SeasonYear)+
                " · физический пик около "+p.PhysicalPeak+" лет · сохранение формы "+VisibleAttribute(p,p.NaturalFitness)+
                " · чтение игры "+VisibleAttribute(p,p.HockeySense);
        }

        internal void RegisterInjury(Player p,Injury injury,Random rng)
        {
            p.PrepareDevelopment();
            int days=injury.ReturnDay-injury.Day-1;
            int care=p.Team<0||Accounts==null?0:Accounts[p.Team].Medics;
            if(days>=22){
                double slower=1+(75-p.NaturalFitness)/140.0+.012*Math.Max(0,p.AgeIn(SeasonYear)-30)+.045*p.RecoveryLoss;
                injury.ReturnDay=injury.Day+1+(int)Math.Round(days*Math.Max(.8,slower));
                injury.Reconditioning=days>=43?21:10;
                if(days>=43 && rng.NextDouble()<Math.Min(.68,.24-.035*care+.012*Math.Max(0,p.AgeIn(SeasonYear)-28)+.045*p.RecoveryLoss)){
                    int loss=rng.Next(1,4);
                    int previous=p.Ceiling;
                    p.Ceiling=Math.Max(1,p.Ceiling-loss);
                    injury.PotentialLoss=previous-p.Ceiling;
                    p.RecoveryLoss=Math.Min(10,p.RecoveryLoss+1);
                    p.Attributes[0]=Math.Max(1,p.Attributes[0]-1);
                    p.Overall=People.Rating(p.Position,p.Attributes);
                }
            }
            if(care>0){
                injury.ReturnDay=injury.Day+1+Math.Max(1,(int)Math.Round((injury.ReturnDay-injury.Day-1)*(1-.075*care)));
                injury.Reconditioning=(int)Math.Round(injury.Reconditioning*(1-.15*care));
            }
            p.ReturnDay=injury.ReturnDay;p.RehabDays=0;Injuries.Add(injury);
        }
    }
}
