using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public sealed class StaffRecord
    {
        public string Name,LastReview;
        public int Delta,Years,LastChange,LastYear,Idle,Games,Team=-1,Joined;
    }
    public partial class Career
    {
        public List<StaffRecord> StaffRecords=new List<StaffRecord>();
        public List<StaffCandidate> Graduates=new List<StaffCandidate>();
        public int Retirements,StaffMoves,HeadMoves;
        internal IEnumerable<StaffCandidate> PeopleMarket {
            get{return Candidates.Concat(Graduates.Where(x=>x.ReadyYear<=SeasonYear));}
        }
        internal int ChangeOf(string name){
            var record=StaffRecords.Find(x=>x.Name==name);return record==null?0:record.Delta;
        }
        internal int Grade(StaffCandidate p){
            var card=p.Role==0?CoachCard.Find(p.Name):null;
            return Math.Max(45,Math.Min(99,(card==null?p.Skill:card.Overall)+ChangeOf(p.Name)));
        }
        internal string Evaluation(StaffCandidate p){
            var record=StaffRecords.Find(r=>r.Name==p.Name);
            return (p.FromId==null?"":"Бывший игрок · "+(p.ReadyYear>SeasonYear?"завершит стажировку в ":"завершил стажировку в ")+p.ReadyYear+". ")+
                (record==null||record.LastYear==0?"":record.LastYear+" · "+record.LastReview+" · изменение "+ProgressRow.Signed(record.LastChange)+" · стаж "+record.Years+" сез.");
        }
        internal void RestoreStaff040(){
            // Earlier saves used fictitious names for several staff positions. Preserve occupied roles where possible.
            foreach(var d in StaffDeals.ToArray()){
                if(PeopleMarket.Any(s=>s.Name==d.Name))continue;
                var replacement=Candidates.FirstOrDefault(c=>c.Native==d.Club&&c.Role==d.Role&&!StaffDeals.Any(x=>x.Name==c.Name));
                if(replacement!=null){d.Name=replacement.Name;SetStaffValue(d.Role,d.Club,Grade(replacement));}
                else{EndStaffContract(d);SetStaffValue(d.Role,d.Club,70);}
            }
        }
        internal double CoachDevelopment(int team,Player p){
            var s=Staff[team];var h=Head(team);var card=h==null?null:CoachCard.Find(h.Name);
            double pedagogy=card==null?(h==null?67:Grade(h)):card.Youth+ChangeOf(h.Name);
            double position=p.Position=="Вратарь"?s.Goalkeeping:p.Position=="Защитник"?.75*s.PenaltyKill+.25*s.PowerPlay:.78*s.PowerPlay+.22*s.PenaltyKill;
            return .39*pedagogy+.41*position+.2*s.Psychology;
        }
        internal void RecordBench(PeriodGame m){
            if(m.Stage!=1)return;
            foreach(var d in StaffDeals.Where(d=>d.Role<5&&(d.Club==m.Home||d.Club==m.Away))){
                var r=StaffRecords.Find(x=>x.Name==d.Name);
                if(r==null){r=new StaffRecord{Name=d.Name,Joined=SeasonYear};StaffRecords.Add(r);}
                if(r.Team!=d.Club){r.Team=d.Club;r.Games=0;}
                r.Games++;
            }
        }
        internal void EvaluateStaff(){
            PreviousRanks=Standings().Select(x=>x.Club).ToArray();
            foreach(var p in PeopleMarket.Where(x=>x.Role!=5&&!x.Name.Contains(" · ")).ToArray()){
                var r=StaffRecords.Find(x=>x.Name==p.Name);
                if(r==null){
                    if(p.FromId==null)continue;
                    r=new StaffRecord{Name=p.Name,Joined=SeasonYear};StaffRecords.Add(r);
                }
                if(r.LastYear==SeasonYear)continue;
                int change=0;
                if(r.Games>=12){
                    int team=r.Team,place=Array.IndexOf(PreviousRanks,team)+1,target=ProfileFor(team).Target;
                    int cup=Series.Any(s=>s.Stage==5&&s.Champion()==team)?2:Series.Any(s=>s.Stage==4&&(s.Home==team||s.Away==team))?1:0;
                    double over=Measurements.Bound((target-place)*.52+cup,-4,4);
                    double learn=r.Years<3?.95:r.Years<7?.35:r.Years>9?-.65:0;
                    change=(int)Math.Round((learn+over*(p.Role==0?1:.65))*Math.Min(1,r.Games/48.0));
                    r.LastReview=Hockey.Clubs[team]+" · план "+target+", место "+place+" · "+r.Games+" игр"+(cup==2?" · Кубок":"");
                    r.Idle=0;r.Years++;
                }else if(r.Games==0&&p.FromId!=null&&p.Role>0&&r.Years<3){
                    // Short-term work in a hockey school while looking for an appointment.
                    int practice=Health.Risk(p.FromId+"school"+SeasonYear);
                    change=Grade(p)>=79?0:practice<25?1:practice<75?2:3;
                    r.Years++;r.Idle=0;r.LastReview="Практика в школе · "+StaffCandidate.Roles[p.Role];
                }else{
                    r.Idle++;change=r.Idle>=2?-1:0;
                    r.LastReview=r.Games==0?"Без практики в КХЛ":"Мало матчей для оценки";
                }
                int old=Grade(p);r.Delta=Math.Max(-18,Math.Min(15,r.Delta+change));
                r.LastYear=SeasonYear;r.LastChange=Grade(p)-old;
                var d=StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
                if(d!=null)SetStaffValue(d.Role,d.Club,Grade(p));
                if(d!=null&&d.Club==Club)Receive("Правление","Итоги работы штаба",p.Name+" · "+Evaluation(p)+". Рейтинг "+Grade(p)+".",Day);
                r.Games=0;
                if(p.FromId!=null&&p.Role>0&&r.Years>=3&&r.Team>=0&&Grade(p)>=76&&p.Profile==1&&
                   (d==null||d.Club!=Club&&d.Until<=Day+1&&Health.Risk(p.FromId+SeasonYear)<45)){
                    if(d!=null){EndStaffContract(d);SetStaffValue(d.Role,d.Club,70);}
                    p.Role=0;p.Price=Math.Max(10,p.Price*2);Log(p.Name+" готов возглавить команду после работы в штабе.");
                }
            }
        }
        internal void RetirePro(Player p){
            EndPlayerCommitments(p);p.Retired=true;p.Team=-1;p.Signed=false;p.Years=0;p.Relief=false;
            AgentOffers.RemoveAll(o=>o.PlayerId==p.Id);Talks.RemoveAll(o=>o.PlayerId==p.Id);Watchlist.Remove(p.Id);
            Retirements++;Log(p.Name+" завершил игровую карьеру.");
            if(p.Id.StartsWith("academy-")||p.Id.StartsWith("rookie-")||p.Id=="free1"||p.Id=="free2"||p.Id=="free3")return;
            double interest=.35*p.Leadership+.23*p.Teamwork+.22*p.Discipline+.2*p.HockeySense;
            int roll=Health.Risk(p.Id+"mentor");
            if(roll>interest-21||Graduates.Any(x=>x.Name==p.Name)||Candidates.Any(x=>x.Name==p.Name))return;
            int role=p.Position=="Вратарь"?3:p.Position=="Защитник"?2:1;
            int skill=(int)Measurements.Bound(44+.28*interest+.11*p.HockeySense+Math.Min(3,p.CareerCups.Count)+(Health.Risk(p.Id+"staff")-50)/6,58,84);
            var coach=new StaffCandidate(p.Name,role,skill,Math.Max(2,(skill-55)/3),p.Leadership>=57?1:0)
                {ReadyYear=SeasonYear+1,FromId=p.Id};
            Graduates.Add(coach);
            Log(p.Name+" начал стажировку. Направление «"+StaffCandidate.Roles[role]+"», выход на рынок летом "+coach.ReadyYear+".");
        }
        internal void ContinueGenerated(Player p,int former=-1){
            if(former>=0&&p.AgeIn(SeasonYear)<=25&&(p.Id.StartsWith("academy-")||p.Id.StartsWith("rookie-"))){
                Players.Remove(p);p.Team=former;p.AffiliateId=ReserveClub(former);p.AssignedDay=Day;
                p.JuniorRights=p.TwoWay=true;p.Signed=false;p.Wage=3;p.Years=2;Farm.Add(p);
                Log(p.Name+" вернулся в резерв по окончании договора.");return;
            }
            if(p.Id.StartsWith("academy-")||p.Id.StartsWith("rookie-")||p.Id=="free1"||p.Id=="free2"||p.Id=="free3"){
                p.Retired=true;Log(p.Name+" покинул систему клуба по окончании договора.");
            }
        }
        internal void RebuildDepartments(){
            foreach(int t in Hockey.Teams.Where(t=>t!=Club)){
                // Compare every feasible upgrade. A shortage of psychologists must not block other hires.
                bool goalieNeed=!Players.Any(p=>p.Team==t&&p.Position=="Вратарь"&&p.Overall>=80);
                int budget=Cash[t]-Reserve(t);
                var hire=PeopleMarket.Where(p=>p.Role>=1&&p.Role<=4&&!p.Name.Contains(" · ")&&p.Price<=budget&&
                    !StaffDeals.Any(d=>d.Name==p.Name||d.Club==t&&d.Role==p.Role&&d.Until>Day+1))
                    .Where(p=>Grade(p)>=StaffValue(p.Role,t)+(p.FromId==null?2:1))
                    .OrderByDescending(p=>Grade(p)-StaffValue(p.Role,t)-p.Price*.22+(p.FromId!=null?2:0)+(p.Role==3&&goalieNeed?4:0))
                    .FirstOrDefault();
                if(hire==null)continue;
                int weakness=hire.Role;
                var current=StaffDeals.FirstOrDefault(d=>d.Club==t&&d.Role==weakness);
                if(current!=null)EndStaffContract(current);
                Post(t,new ClubEntry{Day=Day,StaffCost=hire.Price*Million,Description="Усиление штаба · "+hire.Name});
                StaffDeals.Add(new StaffContract{Name=hire.Name,Club=t,Role=weakness,Previous=70,Salary=hire.Price,Until=Day+365});
                SetStaffValue(weakness,t,Grade(hire));StaffMoves++;
                Log(Hockey.Clubs[t]+" · "+StaffCandidate.Roles[weakness]+" · "+hire.Name);
            }
        }
    }
}
