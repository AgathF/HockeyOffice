using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Paths9Test
    {
        [STAThread] static void Main()
        {
            var root=Directory.CreateDirectory("artifacts/qa9-jobs-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Career.New(0,5126,true).CheckPath9();
        }
    }

    public partial class Career
    {
        internal void CheckPath9()
        {
            void Check(bool good,string message){if(!good)throw new InvalidDataException(message);}
            // Fixture: retired graduates with ordinary skills. Follow one successful candidate,
            // not an estimate of population probabilities (see Intern9Test).
            for(int i=1;i<2000 && Graduates.Count(x=>x.FromId!=null)<52;i++)
            {
                var kid=new Player{Id="intake-career-"+i,Name="Тест "+i,Team=-1,Position="Нападающий",
                    BirthYear=SeasonYear-35,Ceiling=82,Familiarity=new double[4]};
                GeneratedSkills342.Create(kid,Day,68,new Random(3586+i));
                kid.PrepareDevelopment();kid.PreparePhysique();kid.Learn9(BargainingSeed);
                var result=Vocation9.Draw(kid,BargainingSeed,0,0);
                if(!result.Study || !result.Pass)continue;
                Players.Add(kid);RetirePro(kid);
            }
            int started=Graduates.Count(x=>x.FromId!=null);
            void AugustStep(){FieldFor7().Year=SeasonYear+1;SeasonYear++;Day=August(SeasonYear);InternYear9();}
            AugustStep();
            PlaceMentors9();
            int schools=Jobs9.Count(x=>x.School>0);
            Check(schools>0 && Graduates.Where(AtSchool9).All(x=>!PeopleMarket.Contains(x)),"school hold");
            var tutor=Jobs9.First(x=>x.School>0);
            for(int i=0;i<20;i++)JuniorStats41.Add(new JuniorStat41{Year=SeasonYear,Team=tutor.School,Id="p"+i,Minutes=345,Games=25});
            var coach=Graduates.Single(x=>x.FromId==tutor.FromId);
            int learned=Experience9(coach).Years;
            var hire=PeopleMarket.Where(x=>x.FromId!=null && x.Role==1 && x.CoachCap9>=78 && Grade(x)>=66)
                .OrderByDescending(x=>Grade(x)).First();
            int start=Grade(hire);
            for(int season=0;season<3;season++)
            {
                var text=SignStaff(hire);
                var d=StaffDeals.SingleOrDefault(x=>x.Name==hire.Name);
                Check(d!=null && d.Role==1,text);
                for(int game=1;game<=48;game++){ Day++; RecordBench(new PeriodGame{Day=Day,Home=0,Away=1,Stage=1,Period=3,
                    Score=new[]{4,1},MatchPoints=new[]{2,0},PowerGoals=new[]{2,0},PowerSeconds=new[]{240,240}}); }
                Day+=303-48;
                SchoolReview9();SchoolReview9();
                if(season==0)Check(tutor.End==Day && tutor.Alumni==20 && Experience9(coach).Years==learned+1,"credit");
                EvaluateStaff();
                EndStaffContract(d);
                AugustStep();
            }
            Check(Grade(hire)>start && MayLead9(hire),"assistant growth");
            for(int year=0;hire.Role!=0 && year<12;year++)
            {
                CareerOptions9();
                if(hire.Role!=0)AugustStep();
            }
            Check(hire.Role==0,"head eligibility");
            string reply=SignStaff(hire);
            Check(StaffDeals.Count(x=>x.Name==hire.Name && x.Role==0)==1,reply);
            Check(Jobs9.Count(j=>j.FromId==hire.FromId && j.End<0)==1 && Jobs9.Count(j=>j.FromId==hire.FromId)==4,"history");
            Console.WriteLine("PASS retired to head · start="+started+" school="+schools+" assistant="+start+
                " end="+Grade(hire)+" appointed="+SeasonYear+" school pupils="+tutor.Alumni);
        }
    }
}
