using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    internal static class Intern9Test
    {
        internal static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
        }
        [STAThread] static int Main(string[] args)
        {
            try
            {
                string home=Directory.CreateDirectory("artifacts/intern9-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                var c=Career.New(0,5126);
                c.AuditIntern9(home);
                var totals=new int[2,4];
                const int n=50000;
                var p=new Player{Discipline=72,HockeySense=72,Teamwork=72};
                for(int i=0;i<n;i++)
                {
                    p.Id="pair-"+i;
                    var low=Vocation9.Draw(p,20261226,0,0);
                    var high=Vocation9.Draw(p,20261226,1,0);
                    Require(low.Teaching==high.Teaching && low.Communication==high.Communication && low.Desire==high.Desire,"paired traits");
                    for(int j=0;j<2;j++)
                    {
                        var v=j==0?low:high;
                        if(v.Study)totals[j,0]++;
                        if(v.Study && v.Pass)totals[j,1]++;
                        if(v.Study && v.Pass && v.Cap>=85)totals[j,2]++;
                        if(v.Cap>=85)totals[j,3]++;
                    }
                }
                Require(totals[0,2]>0 && totals[1,2]>totals[0,2] && totals[1,1]>totals[0,1] &&
                    totals[1,1]<totals[1,0] && totals[1,3]<n,"chance and counterexamples");
                var rows=new[]{"career;n;study;certified;certified_cap85;cap85",
                    "0;"+n+";"+totals[0,0]+";"+totals[0,1]+";"+totals[0,2]+";"+totals[0,3],
                    "1;"+n+";"+totals[1,0]+";"+totals[1,1]+";"+totals[1,2]+";"+totals[1,3]};
                File.WriteAllLines("artifacts/Intern9.csv",rows);
                Console.WriteLine(string.Join(Environment.NewLine,rows));
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal void AuditIntern9(string home)
        {
            StaffCandidate Enter(string prefix,int age,bool goal)
            {
                for(int i=0;i<1000;i++)
                {
                    var p=new Player{Id=prefix+"-g9-"+i,Name="Артём Иванов",Team=-1,Position="Защитник",
                        BirthYear=SeasonYear-age,Ceiling=82,Familiarity=new double[4]};
                    GeneratedSkills342.Create(p,Day,68,new Random(3586+i));
                    p.PrepareDevelopment();p.PreparePhysique();p.Learn9(BargainingSeed);
                    var d=Vocation9.Draw(p,BargainingSeed,0,0);
                    if(!d.Study || d.Pass!=goal)continue;
                    Players.Add(p);
                    RetirePro(p);
                    RetirePro(p);
                    return Graduates.Single(x=>x.FromId==p.Id);
                }
                throw new InvalidDataException("missing example");
            }
            var junior=Enter("academy",20,true);
            var adult=Enter("intake",34,true);
            var failed=Enter("rookie",33,false);
            var legacy=Enter("rook84",35,true);
            legacy.InternStart9=legacy.CoachCap9=legacy.Pass9=0;
            MigrateIntern9();
            int grade=legacy.CoachCap9;
            MigrateIntern9();
            Intern9Test.Require(legacy.CoachCap9==grade && legacy.Pass9==100,"legacy idempotence");
            Intern9Test.Require(Graduates.Where(x=>x.FromId!=null).Select(x=>PersonKey18(x.Name)).Distinct().Count()==4 &&
                !PeopleMarket.Contains(junior) && !MayLead9(junior) && StaffAvailability232(0,junior,null)!=null,
                "same name, hidden trainee and denied hire");
            var data=new JavaScriptSerializer().Serialize(junior);
            Intern9Test.Require(!data.Contains("CoachCap9") && !data.Contains("Teach9") && !data.Contains("Pass9"),"private traits");
            var path=Path.Combine(home,"intern.xml");
            Saves.Write(this,path);
            var copy=Saves.Read(path);
            copy.MigrateIntern9();
            string Step(Career c)
            {
                c.SeasonYear++;
                c.Day=August(c.SeasonYear);
                c.InternYear9();
                c.InternYear9();
                return string.Join(",",c.Graduates.Select(x=>x.FromId+"/"+x.Certified9+"/"+x.Skill));
            }
            Intern9Test.Require(Step(this)==Step(copy),"save replay");
            Intern9Test.Require(PeopleMarket.Contains(adult) && !PeopleMarket.Contains(junior) && !Graduates.Contains(failed) &&
                StaffExits9.Count(x=>x.FromId==failed.FromId)==1 && !MayLead9(adult),"three distinct outcomes");
            var signed=SignStaff(adult);
            Intern9Test.Require(StaffDeals.Count(x=>x.Name==adult.Name)==1,signed);
            Intern9Test.Require(StaffAvailability232(0,adult,null)!=null,"occupied");
            Step(this);
            Intern9Test.Require(PeopleMarket.Contains(junior) && !MayLead9(junior),"assistant only");
            var record=new StaffRecord{Name=adult.Name,Years=3};
            StaffRecords.Add(record);
            Step(this);Step(this);
            Intern9Test.Require(MayLead9(adult),"experienced assistant");
            var held=StaffDeals.Single(x=>x.Name==adult.Name);
            held.Until=August(2084);
            SeasonYear=2081;
            Day=August(SeasonYear);
            InternYear9();
            Intern9Test.Require(Graduates.Contains(adult) && !Graduates.Contains(junior) && !PeopleMarket.Contains(junior) &&
                StaffExits9.Any(x=>x.FromId==junior.FromId),"retirement and protected employment");
            var player=FindPro(adult.FromId);
            player.Retired=false;
            bool blocked=false;
            try{MigrateIntern9();}catch(InvalidDataException){blocked=true;}
            player.Retired=true;
            Intern9Test.Require(blocked,"active duplicate");
            Console.WriteLine("PASS 4 namesakes, all sources, internship, migration, replay, hire, experience, exit");
        }
    }
}
