using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Fictional department strengths. Bind by club name, independent of league ordering.
    static class RecruitmentStaff
    {
        static readonly Dictionary<string,int[]> staff=LeagueData.ReadRows("ClubOffices.csv")
            .ToDictionary(r=>r[0],r=>r.Skip(1).Select(int.Parse).ToArray());
        internal static int Rating(int team,int role){return staff[Hockey.Clubs[team]][role];}
        internal static IEnumerable<StaffCandidate> Directors(){
            return Hockey.Teams.Select(team=>{
                int skill=Rating(team,0);
                return new StaffCandidate("Финансист · "+Hockey.Clubs[team],5,skill,Math.Max(2,(skill-60)/3),0){Native=team};
            });
        }
    }

    public partial class Career
    {
        public bool DirectorsAssigned;
        internal void PrepareDirectors(){
            if(DirectorsAssigned)return;
            DirectorsAssigned=true;
            foreach(var p in Candidates.Where(x=>x.Role==5&&x.Native>=0&&x.Native!=Club)){
                if(!StaffDeals.Any(d=>d.Name==p.Name || d.Club==p.Native&&d.Role==5))
                    StaffDeals.Add(new StaffContract{Name=p.Name,Role=5,Club=p.Native,Previous=60,Until=Day+730,Salary=p.Price});
            }
        }
        // A poached director leaves a vacancy until the club's next monthly review.
        internal void ReviewDirectors(){
            if(Day%30!=0)return;
            foreach(var team in Hockey.Teams.Where(t=>t!=Club)){
                if(StaffDeals.Any(d=>d.Club==team&&d.Role==5))continue;
                var hire=Candidates.Where(p=>p.Role==5&&p.Native>=0&&p.Native!=Club && Cash[team]>=p.Price+10 &&
                    !StaffDeals.Any(d=>d.Name==p.Name)).OrderByDescending(p=>p.Native==team).ThenByDescending(p=>p.Skill).FirstOrDefault();
                if(hire==null)continue;
                Cash[team]-=hire.Price;
                StaffDeals.Add(new StaffContract{Name=hire.Name,Role=5,Club=team,Previous=60,Until=Day+365,Salary=hire.Price});
            }
        }
        internal int FinanceSkill(int team){
            var d=StaffDeals.FirstOrDefault(x=>x.Club==team&&x.Role==5&&x.Until>Day);
            if(d==null)return 60;
            var hire=Candidates.FirstOrDefault(p=>p.Role==5&&p.Name==d.Name);
            return hire==null?60:hire.Skill;
        }
        internal int ScoutSkill(int team,string position){
            if(team!=Club)return RecruitmentStaff.Rating(team,position=="Вратарь"?3:position=="Защитник"?2:1);
            var active=ScoutProfile.Market.Where(s=>EmployedThrough(s)>Day).ToArray();
            if(active.Length==0)return 55;
            return Math.Min(97,active.Max(s=>100-4*s.Span)+2*(active.Length-1));
        }
        internal int ScoutConfidence(int buyer,Player p){
            if(p.Team==buyer)return 100;
            int skill=ScoutSkill(buyer,p.Position);
            if(buyer==Club){
                var report=Best(p);
                if(report!=null)skill=Math.Max(skill,100-2*report.Span);
            }
            return p.Known?Math.Max(88,skill):skill;
        }
        // The same club obtains the same estimate throughout a season, even after reloading.
        internal double ScoutDeviation(Player p,int buyer){
            double uncertainty=(100-ScoutConfidence(buyer,p))*.14;
            return uncertainty*(Health.Risk("observe/"+buyer+"/"+SeasonYear+"/"+p.Id)-50)/35.0;
        }
        internal double FinancialPressure(int team){
            return Math.Max(0,Math.Min(1,(140-(950-Payroll(team)))/140.0));
        }
        internal int BidFor(Player p,int buyer,double margin){
            double skill=(FinanceSkill(buyer)-60)/40.0;
            double premium=Math.Max(.60,Math.Min(1.55,1+margin*.025));
            double price=MarketWage(p)*.65*premium;
            double risk=(Math.Min(3,Math.Max(0,p.Years-1))*.03*Math.Max(0,Math.Min(1,(p.AgeIn(SeasonYear)-28)/5.0))
                +Math.Min(.13,Math.Max(0,p.Wage-MarketWage(p))*.008));
            double uncertainty=.14*(1-skill)*(Health.Risk("fee/"+buyer+"/"+p.Id+"/"+SeasonYear)-50)/35.0;
            // Spend less for aging contracts, large cap hits and poorly covered positions on the bench.
            double adjustment=1.09-.13*skill+uncertainty-skill*(risk+.10*FinancialPressure(buyer));
            return Math.Max(1,(int)Math.Round(price*adjustment));
        }
        internal int ProtectedFunds(int buyer){
            return 5+(int)Math.Round((FinanceSkill(buyer)-60)*.28+FinancialPressure(buyer)*8);
        }
        internal double FutureValue(Player p,int buyer){
            int age=p.AgeIn(SeasonYear);
            if(age>24||age<16)return 0;
            double confidence=ScoutConfidence(buyer,p)/100.0;
            double room=(p.Ceiling-p.Overall)*confidence+4*(1-confidence)+1.4*ScoutDeviation(p,buyer);
            return Math.Max(0,Math.Min(4,room*.22));
        }
    }
}
