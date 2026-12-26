using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.ComponentModel;

namespace HockeyOffice
{
    public sealed class Job9
    {
        [XmlAttribute] public string Name,FromId,Title,Club,League,AlumniIds;
        [XmlAttribute] public int Start,End=-1,School,Year,Alumni;
        [XmlAttribute] public int Slot,Post;
        [XmlAttribute] public double Teaching;
        [XmlAttribute,DefaultValue(0)] public int SchoolPay30,SchoolLimit30; // tenths of a million, inside the school budget
    }

    public partial class StaffCandidate
    {
        [XmlAttribute,DefaultValue(0)] public int SchoolJob9;
    }

    public partial class Career
    {
        public List<Job9> Jobs9=new List<Job9>();
        public int ClassJobs9;
        internal bool AtSchool9(StaffCandidate p)=>p!=null && p.SchoolJob9>0;

        void ClosePost9(StaffContract d)
        {
            var j=Jobs9.LastOrDefault(x=>x.School==0 && x.End<0 && x.Slot==d.Club && x.Name==d.Name);
            if(j!=null)j.End=Day;
        }

        void RecordPost9(StaffContract d)
        {
            if(d.Role>=5 || d.Until<=Day || d.Club<0 || d.Name==null)return;
            var person=NamedStaff41(d.Name);
            string title=d.Role==0 && Offices62.Find(o=>o.Team==d.Club)?.Board17?.Interim?.Name==d.Name?
                "И. о. главного":d.Role==0?StaffCandidate.Roles[0]:"Помощник · "+StaffCandidate.Roles[d.Role];
            var prior=Jobs9.LastOrDefault(x=>x.School==0 && x.End<0 && x.Name==d.Name && x.Slot==d.Club);
            if(prior!=null)
            {
                if(prior.Title==title && prior.League==LeagueName7(d.Club))return;
                prior.End=Day;
            }
            Jobs9.Add(new Job9{Name=d.Name,FromId=person?.FromId,Title=title,Club=Hockey.Clubs[d.Club],Slot=d.Club,
                League=LeagueName7(d.Club),Post=d.Role,Start=Day,Year=SeasonYear});
        }

        internal void SyncPosts9()
        {
            var open=new HashSet<string>(StaffDeals.Where(x=>x.Until>Day).Select(x=>x.Club+"/"+x.Name));
            foreach(var j in Jobs9.Where(x=>x.School==0 && x.End<0))
                if(!open.Contains(j.Slot+"/"+j.Name))j.End=Day;
            foreach(var d in StaffDeals)RecordPost9(d);
        }

        StaffRecord Experience9(StaffCandidate p)
        {
            var record=StaffRecords.Find(x=>x.Name==p.Name);
            if(record==null)StaffRecords.Add(record=new StaffRecord{Name=p.Name,Joined=SeasonYear});
            return record;
        }

        void CareerOptions9()
        {
            foreach(var p in Graduates.Where(x=>x.FromId!=null && ReadyStaff9(x) && !AtSchool9(x)))
            {
                if(StaffDeals.Any(d=>d.Name==p.Name) || StaffBids23.Any(b=>b.Name==p.Name))continue;
                var r=Experience9(p);
                double interest=Development33.Sample(p.FromId,BargainingSeed+SeasonYear,"career");
                if(p.Role!=0 && r.Years>=3 && MayLead9(p) && Grade(p)>=73 &&
                    interest<.18+.008*(ReputationBench9(p)-55))
                {
                    p.Role=0;
                    p.PromotedRate30(Math.Max(4,(Grade(p)-59)/2));
                }
                else if(p.Role==0 && r.Idle>=1 && interest<.65)
                {
                    p.Role=BenchSkill9(p,2)>BenchSkill9(p,0)?4:2;
                    p.PromotedRate30(Math.Max(2,p.Price/2));
                }
                else if(r.Years>0 && r.Idle>=1 && (p.Role==1 || p.Role==2) && interest>.58)
                    p.Role=3-p.Role;
            }
        }

        // A season of salaried youth work is covered by the existing school payroll.
        // Foreign work is possible via the professional market, not a second simultaneous post.
        internal void PlaceMentors9()
        {
            if(ClassJobs9==SeasonYear)return;
            ClassJobs9=SeasonYear;
            CareerOptions9();
            var free=Graduates.Where(x=>x.FromId!=null && ReadyStaff9(x) && !AtSchool9(x) &&
                !StaffDeals.Any(d=>d.Name==x.Name) && !StaffBids23.Any(b=>b.Name==x.Name) &&
                Development33.Sample(x.FromId,BargainingSeed+SeasonYear,"school-job")<
                    (Experience9(x).Idle>0?.69:.42)).ToList();
            var slots=JuniorData41.Clubs.Keys.OrderBy(i=>Health.Risk("staffing"+BargainingSeed+"/"+SeasonYear+"/"+i)).ToArray();
            var limits=slots.ToDictionary(i=>i,i=>SchoolLimit30(int.Parse(JuniorData41.Clubs[i][2])));
            foreach(int i in slots)SchoolFor9(i).StaffLimit30=limits[i];
            var heads=SchoolHeads30();
            var available=slots.ToDictionary(i=>i,i=>limits[i]-(heads.TryGetValue(i,out var head)?head.SchoolPay30:0));
            foreach(int post in new[]{0,1,2})
            foreach(int school in slots)
            {
                if(free.Count==0)return;
                if(post==0 && heads.ContainsKey(school))continue;
                int t=int.Parse(JuniorData41.Clubs[school][2]);
                var person=free.Where(x=>post==0?Experience9(x).Years>=2 && MayLead9(x) && Grade(x)>=66:
                    post==1?x.Role>0 && Experience9(x).Years>=1:x.Role>0)
                    .Where(x=>SchoolRate30(x,post)<=available[school])
                    .OrderByDescending(x=>.6*BenchSkill9(x,post==0?0:3)+.4*Grade(x)
                        +8*Development33.Sample(x.FromId,BargainingSeed+school,"school-interview"))
                    .ThenBy(x=>x.FromId,StringComparer.Ordinal).FirstOrDefault();
                if(person==null)continue;
                free.Remove(person);
                person.SchoolJob9=school;
                int rate=SchoolRate30(person,post);
                available[school]-=rate;
                Jobs9.Add(new Job9{Name=person.Name,FromId=person.FromId,School=school,Slot=t,Post=post,
                    SchoolPay30=rate,SchoolLimit30=limits[school],
                    Title=post==2?"Тренер школы":post==0?"Главный тренер":"Помощник · "+StaffCandidate.Roles[person.Role],
                    Club=History5.School(school),League=post==2?"Школа":"МХЛ",Year=SeasonYear,Start=Day,
                    Teaching=.5*BenchSkill9(person,3)+.25*BenchSkill9(person,2)+.25*Grade(person)});
            }
        }

        // End the assignment on 31 May before the professional hiring cycle.
        internal void SchoolReview9()
        {
            foreach(var j in Jobs9.Where(x=>x.End<0 && x.School>0))
            {
                j.End=Day;
                var person=Graduates.Find(x=>x.FromId==j.FromId);
                if(person==null)continue;
                person.SchoolJob9=0;
                if(Day-j.Start<120)continue;
                var students=JuniorStats41.Where(s=>s.Year==SeasonYear && s.Team==j.School && s.Minutes>0)
                    .GroupBy(s=>s.Id).Select(g=>new{Id=g.Key,M=g.Sum(s=>s.Minutes)}).ToArray();
                var ready=students.Where(x=>x.M>=200).OrderByDescending(x=>x.M).ToArray();
                j.Alumni=ready.Length;
                j.AlumniIds=String.Join(",",ready.Select(x=>x.Id));
                var r=Experience9(person);
                if(r.LastYear==SeasonYear)continue;
                r.LastYear=SeasonYear;r.Idle=0;r.Years++; r.Team=j.Slot;
                int delta=ready.Length<8?0:1+(person.Teach9>70 && ready.Length>=16?1:0);
                int max=person.CoachCap9>0?person.CoachCap9:90;
                delta=Math.Max(0,Math.Min(delta,max-Grade(person)));
                int before=Grade(person);
                GetBench9(person);
                r.Delta=Math.Min(20,r.Delta+delta);
                r.LastChange=Grade(person)-before;
                r.LastReview=j.Club+" · "+j.Title+" · "+j.Alumni+" учеников с 200+ мин";
                TrainBench9(person,j.Post==0?0:3,delta,ready.Length>=16?1:0);
                if(delta>0)TrainBench9(person,j.Post==0?4:2,1);
            }
        }

        internal void CloseJobs9()
        {
            SchoolReview9();
            foreach(var p in Graduates.Where(x=>x.FromId!=null && ReadyStaff9(x)))
            {
                var r=Experience9(p);
                if(r.LastYear==SeasonYear || StaffDeals.Any(x=>x.Name==p.Name))continue;
                r.LastYear=SeasonYear;r.Idle++;
                r.LastChange=r.Idle>=2 && r.Delta> -15?-1:0;
                r.Delta+=r.LastChange;
                r.LastReview="Без должности · "+r.Idle+" сез.";
            }
        }

        void JobDay9()
        {
            if(Date.Month==5 && Date.Day==31)SchoolReview9();
            if(Date.Day==1)SyncPosts9();
        }

        int staffCount9=-1,staffDay9=-1;
        ILookup<int,Job9> mentors9;
        double SchoolTeaching9(int school,double baseline)
        {
            if(school<1)return baseline;
            if(staffCount9!=Jobs9.Count || staffDay9!=Day)
            {
                staffCount9=Jobs9.Count;staffDay9=Day;
                mentors9=Jobs9.Where(x=>x.End<0 && x.School>0).ToLookup(x=>x.School);
            }
            return mentors9.Contains(school)?.4*baseline+.6*mentors9[school].Average(x=>x.Teaching):baseline;
        }

        Teaching41 YouthStaff9(int team,int school)
        {
            var a=TeachingStaff41(team);
            a.Head=SchoolTeaching9(school,a.Head);
            return a;
        }
    }
}
