using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;
using System.Globalization;

namespace HockeyOffice
{
    internal static class BenchTest9
    {
        static void Check(bool good,string reason)
        {
            if(!good)throw new InvalidDataException(reason);
        }

        static PeriodGame Match(Career c,int home,int away,int day)
        {
            var m=new PeriodGame{Day=day,Home=home,Away=away,Stage=1,Period=3,
                Score=new[]{4,2},MatchPoints=new[]{2,0},PowerGoals=new[]{2,2},PowerSeconds=new[]{240,240},
                Penalties=new[]{5,2},MatchCoaches=new[]{c.HeadName(home),c.HeadName(away)}};
            for(int side=0;side<2;side++)
            {
                int t=m.TeamAt(side);
                foreach(var p in c.Players.Where(x=>x.Team==t && !x.Retired && !x.InSystem)
                    .OrderBy(x=>x.Position).Take(20))
                    m.Squad.Add(new MatchPlayer{Id=p.Id,Side=side,Played=true,IceSeconds=900});
                m.Squad.Add(new MatchPlayer{Id="test-goalie"+t,Side=side,Goalie=true,Played=true,
                    IceSeconds=3600,Saves=side==0?33:25,Against=m.Score[1-side]});
            }
            return m;
        }

        static StaffCandidate Appoint(Career c,int team,int role,int serial)
        {
            string key="bench-"+team+"-"+role+"-"+serial;
            var p=new StaffCandidate(key,role,74,7,0){Native=team,CoachCap9=92,ReadyYear=2026};
            c.Graduates.Add(p);
            c.StaffDeals.RemoveAll(x=>x.Club==team && x.Role==role);
            c.StaffDeals.Add(new StaffContract{Name=p.Name,Role=role,Until=365,Club=team,Salary=7});
            return p;
        }

        static void Exercise(Career c,int[] teams)
        {
            int home=teams[0],away=teams[1];
            var people=Enumerable.Range(0,5).Select(i=>Appoint(c,home,i,0)).ToArray();
            int rep=c.ReputationBench9(people[1]);
            int size=c.Bench9.Count;
            int prep=c.BenchSkill9(people[1],1);
            Check(c.Bench9.Count==size,"read-only profile");
            StaffCandidate replacement=null;
            for(int i=1;i<=48;i++)
            {
                c.Day=i;
                if(i==41)replacement=Appoint(c,home,0,1);
                var m=Match(c,home,away,i);
                c.RecordBench(m);
                c.RecordBench(m);
            }
            var invalid=Match(c,home,away,49);
            invalid.Forfeit=true;
            c.RecordBench(invalid);
            invalid.Forfeit=false;
            invalid.Stage=0;
            c.RecordBench(invalid);
            invalid.Stage=1;
            invalid.Period=2;
            c.RecordBench(invalid);
            StaffRecord Row(StaffCandidate p)=>c.StaffRecords.Single(x=>x.Name==p.Name);
            Check(Row(people[0]).Games==40 && Row(replacement).Games==8 && Row(people[3]).Games==48,"attribution");
            c.EvaluateStaff();
            var results=people.Select(x=>Row(x).LastChange).ToArray();
            Check(Row(people[0]).Years==1 && Row(replacement).Years==0 && Row(replacement).Idle==0 &&
                Row(replacement).LastYear==2026 && Row(replacement).LastChange==0,"short replacement");
            Check(results[1]>0 && results[2]<0 && results[3]>0 && results[4]<results[1],"role effects");
            Check(c.BenchSkill9(people[1],1)>prep && c.ReputationBench9(people[2])>rep,"separate reputation");
            Check(people.Select((p,i)=>p.Role==i).All(x=>x),"unexpected promotion");
            c.EvaluateStaff();
            Check(Row(people[0]).Years==1 && results.SequenceEqual(people.Select(x=>Row(x).LastChange)),"repeat");
            Console.WriteLine("{0} head/PP/PK/G/psych {1} repPK {2}->{3} PPskill {4}->{5}",
                c.LeagueName7(home),string.Join("/",results),rep,c.ReputationBench9(people[2]),
                prep,c.BenchSkill9(people[1],1));
        }

        static void Actual(Career c,int[] teams)
        {
            var participants=teams.Where(x=>c.StaffDeals.Any(d=>d.Club==x && d.Role==0 && d.Until>c.Day)).Take(2).ToArray();
            int h=participants[0],a=participants[1];
            var m=c.CreateMatch(h,a,new int[2],new Player[2],true,42191);
            m.Stage=1;
            while(m.NextPeriod()){}
            c.RecordBench(m);
            Check(m.Period==3 && !m.Forfeit &&
                c.StaffRecords.Any(x=>x.Name==c.HeadName(h) && x.Games==1) &&
                c.StaffRecords.Any(x=>x.Name==c.HeadName(a) && x.Games==1),"real match "+c.LeagueName7(h));
            var jobs=c.Bench9.SelectMany(x=>x.Jobs).Where(j=>participants.Contains(j.Club)).ToArray();
            Check(jobs.Count(j=>j.Role==0)==2 &&
                jobs.Where(j=>j.Role==1).All(j=>j.Seconds==m.PowerSeconds[j.Club==h?0:1]) &&
                jobs.Where(j=>j.Role==2).All(j=>j.Seconds==m.PowerSeconds[j.Club==h?1:0]) &&
                jobs.Where(j=>j.Role==3).All(j=>j.Shots>0),"recorded real exposure");
            Console.WriteLine("ACTUAL {0} contracts={1} PPsec={2} goalieShots={3}",c.LeagueName7(h),jobs.Length,
                m.PowerSeconds.Sum(),jobs.Where(j=>j.Role==3).Sum(j=>j.Shots));
        }

        static void Inputs(Career c)
        {
            int home=c.Khl7()[6],away=c.Khl7()[7];
            var head=Appoint(c,home,0,9);
            var pp=Appoint(c,home,1,9);
            var goalkeeper=Appoint(c,home,3,9);
            goalkeeper.CoachCap9=75;
            var m=Match(c,home,away,1);
            m.PowerSeconds[0]=m.PowerGoals[0]=0;
            var active=c.Players.First(x=>x.Team==home && !x.Retired && !x.InSystem &&
                x.ReturnDay<1 && m.Squad.Any(s=>s.Id==x.Id));
            var missing=c.Players.First(x=>x.Team==home && !x.Retired && !x.InSystem &&
                x.ReturnDay<1 && !m.Squad.Any(s=>s.Id==x.Id));
            double expected=0;
            double Next(int day)
            {
                m.Day=c.Day=day;
                c.RecordBench(m);
                double previous=expected;
                expected=c.Bench9.Single(x=>x.Key=="coach/"+head.Name).Jobs.Single().Expected;
                return expected-previous;
            }
            double basis=Next(1);
            missing.ReturnDay=4;
            double injured=Next(2);
            missing.ReturnDay=0;
            int pay=active.Wage;
            active.Wage+=100;
            double resources=Next(3);
            active.Wage=pay;
            Check(injured<basis && resources>basis,"context");
            for(int i=4;i<=40;i++)Next(i);
            c.EvaluateStaff();
            Check(c.Grade(pp)==74 && c.Grade(goalkeeper)<=75 &&
                c.BenchSkill9(goalkeeper,3)<=75,"no exposure or above cap");
            Console.WriteLine("EXPECT base={0:F3} injured={1:F3} resources={2:F3} PP zero exposure={3} cap={4}",
                basis,injured,resources,c.Grade(pp),c.Grade(goalkeeper));
        }

        [STAThread] public static void Main()
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var c=Career.NewOffice31(0,5126,solo73:true);
            var jobless=Appoint(c,0,1,1);
            jobless.FromId="example-alumnus";
            c.StaffDeals.RemoveAll(x=>x.Name==jobless.Name);
            c.StaffRecords.Add(new StaffRecord{Name=jobless.Name,Joined=2026});
            Exercise(c,c.Khl7().Skip(1).ToArray());
            Exercise(c,c.Vhl7());
            Exercise(c,Nhl82.Teams.ToArray());
            Check(c.StaffRecords.Single(x=>x.Name==jobless.Name).Years==0,"unearned practice");
            var xml=new XmlSerializer(typeof(List<ProBench9>));
            using(var f=new MemoryStream())
            {
                xml.Serialize(f,c.Bench9);
                f.Position=0;
                var copy=(List<ProBench9>)xml.Deserialize(f);
                Check(copy.Count==c.Bench9.Count && copy.Zip(c.Bench9,(a,b)=>
                    a.Key==b.Key && a.Skills.SequenceEqual(b.Skills) && a.Reputation==b.Reputation &&
                    a.Jobs.Sum(j=>j.Residual)==b.Jobs.Sum(j=>j.Residual)).All(x=>x),"bench XML");
            }
            Console.WriteLine("PASS 3 x 48 games, split 40/8, events, jobs, XML");
            var live=Career.NewOffice31(0,5126,solo73:true);
            Actual(live,live.Khl7());
            Actual(live,live.Vhl7());
            Actual(live,Nhl82.Teams.ToArray());
            Inputs(live);
        }
    }
}
