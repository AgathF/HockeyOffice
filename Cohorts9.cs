using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Only aggregate information is shown to the club, never the candidate's draw.
    public sealed class SchoolHistory9
    {
        [XmlAttribute] public int School, LastMonth, LastClass, Children, Candidates, Selected, Promoted;
        [XmlAttribute] public double Budget, Site, Teaching, Reach, Reputation, Discovery;
        [XmlAttribute] public string Tutor;
        [XmlAttribute,System.ComponentModel.DefaultValue(0)] public int StaffLimit30;
        internal double Quality=>.31*Budget+.24*Site+.34*Teaching+.11*Reputation;
        internal int Depth=>11+(int)Math.Round(5*Reach+11*Quality+2*Budget);
        internal void Month(double spent,double plant,double grade,double region,double careers)
        {
            // Half-life about 19 months. Exposure begins at the next monthly checkpoint.
            const double a=.036;
            Budget+=a*(Math.Sqrt(Math.Min(1,spent/30))-Budget);
            Site+=a*(Math.Min(1,plant)-Site);
            Teaching+=a*(Measurements.Bound((grade-50)/45,0,1)-Teaching);
            Reach+=a*(Math.Min(1,region+.22*Teaching)-Reach);
            Reputation+=a*(Math.Min(1,careers)-Reputation);
        }
    }

    internal sealed class Candidate9
    {
        internal int Age, Max, Seed;
        internal double Ready, Trial;
        internal static Candidate9 Draw(int seed,int age,double quality,double vintage,double scout=0)
        {
            var rng=new Random(seed);
            double aptitude=(rng.NextDouble()+rng.NextDouble()+rng.NextDouble())/3;
            double timing=rng.NextDouble();
            double q=Measurements.Bound(quality+vintage,0,1);
            double ceiling=59+24*aptitude+6*q+8*(rng.NextDouble()-.5);
            // Separate tails for projected excellence and immediate readiness. No annual quota.
            double tail=rng.NextDouble();
            bool elite=tail<.00048+.0031*q*q+.00068*q;
            bool high=tail<.004+.014*q;
            int max=elite?93+rng.Next(7):high?88+rng.Next(5):Math.Min(87,(int)Math.Round(ceiling));
            double basis=49+13*aptitude+1.5*(age-16)+3.6*q+8*(timing-.5);
            if(high)basis+=4;
            if(elite)basis=70+2*(age-16)+9*timing+2*q;
            basis=Math.Min(83,Math.Min(max-1,basis));
            // No access to Max in selection. An independent combine and try-out precede entry.
            return new Candidate9{Seed=seed,Age=age,Max=max,Ready=basis,
                Trial=basis+(rng.NextDouble()+rng.NextDouble()-1)*(10-4*scout)};
        }
        internal void Develop(Player p,int day)
        {
            GeneratedSkills342.Create(p,day,Ready,new Random(Seed^0x6acd21));
            p.Ceiling=Math.Max(Max,p.Overall);
            p.Birth9(true);
            p.Learn9(Seed);
        }
    }

    public partial class Career
    {
        public List<SchoolHistory9> Schools9=new List<SchoolHistory9>();
        internal SchoolHistory9 SchoolFor9(int id)
        {
            var s=Schools9.Find(x=>x.School==id);
            if(s==null)
            {
                s=new SchoolHistory9{School=id,Teaching=.36,Reach=.34,Reputation=.32};
                Schools9.Add(s);
            }
            return s;
        }

        internal void MonthSchools9()
        {
            if(Date.Day!=1 || Accounts==null)return;
            int stamp=Date.Year*12+Date.Month;
            ObserveCapacity9(stamp);
            foreach(var pair in JuniorData41.Clubs)
            {
                var s=SchoolFor9(pair.Key);
                if(s.LastMonth>=stamp)continue;
                int t=int.Parse(pair.Value[2]);
                s.LastMonth=stamp;
                if(t<0 || !Offices7.Contains(t) || Suspended16(t))
                {
                    s.Month(0,.12,SchoolTeaching9(pair.Key,60+Health.Risk("regional"+pair.Key)*.2),.32,.15+.04*s.Promoted);
                    continue;
                }
                var head=CurrentStaff41(t,0);
                s.Discovery+=.075*(Department9(t)/3.0-s.Discovery);
                s.Tutor=Jobs9.LastOrDefault(x=>x.School==pair.Key && x.End<0)?.Name ?? head?.Name;
                double plant=.34*Active63(t,Plan63.School)+.24*Active63(t,Plan63.Ice);
                double region=(.20+Arena.All[t].Seats/48000.0+.24*Active63(t,Plan63.Region))/
                    (1+.075*Rivals63(t)/(1+Active63(t,Plan63.Region)));
                double alumni=.52*Accounts[t].Loyalty/100+.08*s.Promoted;
                s.Month(SchoolSpent41[t],plant,SchoolTeaching9(pair.Key,JuniorStaff63(t)),region,alumni);
            }
        }

        internal void PrepareGrowth9(bool preserve)
        {
            var all=Everyone31().Concat(Reserve82).Concat(DeferredAgents84);
            if(Draft84!=null)all=all.Concat(Draft84.Unsigned);
            foreach(var p in all.Where(x=>!x.Retired))
            {
                var claim=Draft84?.Find(p.Id);
                if(claim!=null && claim.Born>0 && p.BirthYear==claim.Born/10000 && p.BirthMD9==0)
                {
                    p.BirthMD9=claim.Born%10000;
                    p.ModelBirth9=claim.Source=="Модель" || claim.Source?.Contains("оценоч") == true;
                }
                p.Learn9(BargainingSeed);
                p.Body9(SeasonYear,Nhl82.Is(p.Team),preserve);
            }
        }

        internal void AcademyIntake9(int club,string[] given,string[] family)
        {
            var s=SchoolFor9(club);
            if(s.LastClass==SeasonYear)return;
            s.LastClass=SeasonYear;
            int team=int.Parse(JuniorData41.Clubs[club][2]);
            int key=unchecked(BargainingSeed+SeasonYear*571+club*1187);
            var rng=new Random(key);
            var names=new HashSet<string>(Youth41.Where(p=>p.JuniorClub41==club).Select(p=>p.Name));
            double vintage=(rng.NextDouble()+rng.NextDouble()-1)*.19;
            // Include the special enrolment in the normal depth calculation.
            s.Candidates=s.Selected=EnrolMammoth9(club)?1:0;
            if(s.Selected!=0)names.Add(Youth41.Last().Name);
            s.Children=(int)Math.Round((54+48*s.Reach+32*s.Reputation)*(1+vintage));
            int target=s.Depth+rng.Next(-2,3);
            int index=0;
            foreach(string pos in FarmRoles)
            {
                int desired=pos=="Вратарь"?3:pos=="Защитник"?9:15;
                int available=Youth41.Count(p=>p.JuniorClub41==club && p.Position==pos && YouthAllowed9(p));
                int needed=Math.Max(0,desired-available);
                int candidates=Math.Max(needed,(int)Math.Round(target*desired/27.0));
                var pool=new List<Candidate9>();
                for(int i=0;i<candidates;i++)
                {
                    int seed=rng.Next(),age=rng.Next(16,19);
                    pool.Add(Candidate9.Draw(seed,age,s.Quality,vintage,s.Discovery));
                }
                s.Candidates+=pool.Count;
                foreach(var candidate in pool.OrderByDescending(x=>x.Trial).Take(needed))
                {
                    string name;
                    do{name=given[rng.Next(given.Length)]+" "+family[rng.Next(family.Length)];}while(!names.Add(name));
                    NewJunior41("intake-"+SeasonYear+"-"+club+"-"+index++,name,club,pos,
                        SeasonYear-candidate.Age,candidate.Ready,0,0,true,candidate);
                    s.Selected++;
                }
            }
        }

        internal string IntakeText9(int club)
        {
            var s=Schools9.Find(x=>x.School==club);
            if(s==null || s.LastClass==0)return "Идёт подготовка первого набора.";
            return "Школа "+s.LastClass+" · детей "+s.Children+" · кандидатов "+s.Candidates+
                " · отобрано "+s.Selected+" · в старших лигах "+s.Promoted;
        }
    }
}
