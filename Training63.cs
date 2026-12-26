using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal double Practice63(Player p)
        {
            int t=p.Team;
            if(t<0) return 1;
            double capacity=.042*Active63(t,Plan63.Base)+.031*Active63(t,Plan63.Ice)
                +(Keeper42(p)?.056*Active63(t,Plan63.Keeper):0);
            // School spending affects real reserve sessions, never fictitious AHL minutes.
            if(Nhl82.Is(t) && p.AgeIn(SeasonYear)<23 && Reserve82.Contains(p))
                capacity+=SchoolBoost41(t)-1;
            if(capacity<=0) return 1;
            // Staff have already set the ordinary practice rate. Only scale the increment.
            return 1+capacity*Measurements.Bound(TeachingGrade41(TeachingStaff41(t),p)/85,.55,1.08);
        }
        int SafeLoad63(Player p,int load)
        {
            if(load<2) return load;
            double monitor=Active63(p.Team,Plan63.Monitor);
            if(monitor<=0) return load;
            return p.Fatigue>63-7*monitor || (p.Progress33?.Acute??0)>3.3-.42*monitor ?
                Math.Max(1,load-1):load;
        }
        void Recover63(Player p,int load,int camp,bool played)
        {
            Development33.Recover(p,SeasonYear,Day,load,Medicine33(p),camp,played,
                Active63(p.Team,Plan63.Rest),Active63(p.Team,Plan63.Gym));
        }
        internal int Window63(Player p)
        {
            if(p.ReturnDay<=Day+1) return 1;
            double lab=p.Team==Club ? Active63(Club,Plan63.Lab):0;
            return Math.Min(p.ReturnDay-Day,Math.Max(2,8-(int)Math.Round(3*lab)));
        }
        internal int Earliest63(Player p)
        {
            int width=Window63(p);
            int start=p.ReturnDay-Health.Risk(p.Id+"/exam/"+p.ReturnDay)%width;
            return Math.Max(Day+1,start);
        }
        internal string Return63(Player p)
        {
            int low=Earliest63(p),width=Window63(p);
            if(width<=1) return DateOf(p.ReturnDay);
            return Fixture.Start.AddDays(low).ToString("dd.MM")+"–"+Fixture.Start.AddDays(low+width-1).ToString("dd.MM");
        }
        void Rehab63(Player p,Injury injury)
        {
            double help=Active63(p.Team,Plan63.Rehab);
            if(help<=0 || injury.Reconditioning<2) return;
            double response=Development33.Sample(p.Id,injury.Day,"rehab63");
            if(response<.23) return;
            injury.Reconditioning=Math.Max(2,(int)Math.Round(injury.Reconditioning*(1-.12*help*response)));
        }
        internal int Rivals63(int t) => Offices7.Count(i=>i!=t && Nhl82.Is(i)==Nhl82.Is(t) && (Arena.All[t].City==Arena.All[i].City ||
            LeagueData.Distance(i,t)<310));
        internal double JuniorStaff63(int t) => Math.Min(96,48+.27*TeachingStaff41(t).Head+
            (Health.Risk("school/"+BargainingSeed+"/"+t)-50)*.21+9*Active63(t,Plan63.Tutors));
        internal double SchoolCapacity63(int t)
        {
            double plant=Active63(t,Plan63.School)+.45*Active63(t,Plan63.Ice)+
                .55*Active63(t,Plan63.Tutors)+.35*Active63(t,Plan63.Region);
            double market=1/(1+.08*Rivals63(t)/(1+Active63(t,Plan63.Region)));
            return Math.Min(1,plant/3.6*market*JuniorStaff63(t)/80*(.65+.35*Math.Sqrt(SchoolSpent41[t]/30.0)));
        }
        // The last day of the season cannot retroactively fund a year of training.
        void ObserveCapacity9(int stamp)
        {
            foreach(int t in Offices7)
            {
                var f=SiteData63(t);
                if(f.LastMonth9>=stamp)continue;
                f.LastMonth9=stamp;
                if(!Suspended16(t))f.YearCapacity9+=SchoolCapacity63(t)/12;
            }
        }
        void Mature63()
        {
            if(Accounts==null) return;
            foreach(int t in Offices7)
            {
                var f=SiteData63(t);
                if(f.PipelineYear==SeasonYear) continue;
                f.PipelineYear=SeasonYear;
                f.Pipeline=.60*f.Pipeline+.40*Math.Min(1,f.YearCapacity9);
                f.YearCapacity9=0;
            }
        }
    }
}
