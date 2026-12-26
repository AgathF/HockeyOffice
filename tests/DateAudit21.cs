using System;
using System.IO;
using System.Linq;
namespace HockeyOffice
{
    internal static class DateAudit21
    {
        static void Check(bool ok,string scope)
        {
            if(!ok)throw new InvalidDataException(scope);
        }
        static void Main()
        {
            var c=Career.NewOffice31(0,42191,solo73:true);
            var people=c.People84().Concat(c.DeferredAgents84).Distinct().ToArray();
            var data=people.Select(p=>{
                DateTime date;
                string src=Opening8.Birthday(p,out date)?"opening":Career.BirthVhl344(p,out date)?"vhl":
                    p.BirthMD9==0?"absent":p.ModelBirth9?"model":"known";
                string birth=date==default(DateTime)?(p.BirthMD9>0?(p.BirthYear*10000+p.BirthMD9).ToString():""):date.ToString("yyyyMMdd");
                var i=p.Profile31?.Origin341;
                return string.Join(";",p.Id,p.Name,p.Position,p.Team,p.BirthYear,birth,src,i?.SourceId,i?.RatingId,p.JuniorClub41,p.HeightCm,p.BaseWeightKg,p.Retired);
            });
            File.WriteAllLines("artifacts/people21.csv",new[]{"id;name;pos;team;year;dob;type;src;rating;school;height;weight;retired"}.Concat(data));
            int count=people.Count(p=>p.ModelBirth9);
            int added=people.Count(p=>Birth21.Lookup(p,out _));
            Console.WriteLine("Cohort {0}, generated {1}, supplement {2}",people.Length,count,added);
            Check(people.Length==4548 && count==494,"opening population or Birth9.csv");
            if(added==0){Console.WriteLine("Baseline only. Run tools/Import-Birth21.ps1 and rebuild.");return;}
            Check(added==589,"new dates");
            foreach(var p in people)
            {
                int year=p.BirthYear,md=p.BirthMD9,age=p.AgeIn(2026);
                Check(p.DisplayBirth21(out var date) && date.Year<2026,p.Id);
                Check(p.AgeText344(c.Date).Contains(p.BirthLabel21(date)),"card "+p.Id);
                var day=date.AddYears(2027-date.Year);
                Check(p.DisplayAge344(day)==2027-date.Year &&
                    p.DisplayAge344(day.AddDays(-1))==2026-date.Year,"birthday "+p.Id);
                Check(year==p.BirthYear && md==p.BirthMD9 && age==p.AgeIn(2026),"mutation "+p.Id);
            }
            var junior=people.Single(p=>p.Id=="sim100254");
            Check(junior.BirthYear==2007 && junior.AgeText344(c.Date).Contains("23.12.2006"),"MHL season year");
            var unknown=new Player{Id="missing-21",BirthYear=2004};
            Check(unknown.AgeText344(c.Date).Contains("2004 г. р.") && !unknown.DisplayBirth21(out _),"year only");
            var leap=new Player{Id="leap-21",BirthYear=2004,BirthMD9=229};
            Check(leap.DisplayAge344(new DateTime(2026,2,28))==22 && leap.DisplayAge344(new DateTime(2028,2,28))==23,"leap");
            var path="artifacts/broken-birth21.csv";
            File.WriteAllText(path,"bad");
            try{Birth21.Read(path);throw new Exception("invalid extract accepted");}
            catch(InvalidDataException){}
            finally{File.Delete(path);}
            Check(Birth21.Read(path).Count==0,"optional missing file");
            Console.WriteLine("PASS 4054 opening bios, generated dates separate, before/on birthdays, season age unchanged, fallback and bad file");
        }
    }
}
