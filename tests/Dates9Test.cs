using System;
using System.IO;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class Dates9Test
    {
        static void Check(bool test,string reason)
        {
            if(!test)throw new InvalidDataException("G9.1 · "+reason);
        }

        static int Main()
        {
            var early=new Player{BirthYear=2006,BirthMD9=531};
            var day=new DateTime(2026,5,31);
            Check(early.Age9(day.AddDays(-1))<20 && early.Age9(day)==20,"birthday");
            early.Birth9(true);
            Check(early.BirthMD9==531 && !early.ModelBirth9,"do not replace known day");
            var december=new Player{BirthYear=2009,BirthMD9=1231};
            Check(december.AgeIn(2026)==17 && december.Age9(new DateTime(2026,9,1))<17,"season vs actual");
            var leap=new Player{BirthYear=2008,BirthMD9=229};
            Check(leap.Age9(new DateTime(2027,2,28))==19 && leap.Age9(new DateTime(2028,2,29))==20,"leap");
            var legacy=new Player{Id="legacy-9",BirthYear=2009};
            legacy.Birth9();
            Check(legacy.BirthMD9==0 && !legacy.ModelBirth9 && legacy.Age9(new DateTime(2026,1,1))==16.5,"unknown");
            var p=new Player{Id="academy-test-g9",BirthYear=2009};
            p.Birth9(true);
            var same=new Player{Id=p.Id,BirthYear=p.BirthYear};
            same.Birth9(true);
            Check(p.BirthMD9==same.BirthMD9 && p.BirthMD9!=0 && p.ModelBirth9,"stable");
            var serializer=new XmlSerializer(typeof(Player));
            using(var s=new MemoryStream())
            {
                serializer.Serialize(s,p);
                s.Position=0;
                var copy=(Player)serializer.Deserialize(s);
                copy.Birth9();
                Check(copy.ModelBirth9 && copy.BirthMD9==p.BirthMD9 && copy.Age9(day)==p.Age9(day),"save");
            }
            var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Birth9.csv");
            var dates=Dates9.Read(file);
            int aliases=0, matched=0;
            foreach(var r in LeagueData.ReadRows("YouthFull.csv"))
            {
                var j=new Player{Id=r[0],BirthYear=int.Parse(r[3])};
                j.Birth9();
                if(Dates9.Alias(j.Id))aliases++;
                if(j.BirthMD9==0)continue;
                Check(!j.ModelBirth9 && Math.Abs(dates[j.Id])==j.BirthYear*10000+j.BirthMD9,"exact by ID");
                matched++;
                var changed=new Player{Id=j.Id,BirthYear=j.BirthYear-1};
                changed.Birth9();
                Check(changed.BirthMD9==0,"year mismatch");
            }
            Check(!Dates9.Alias(null) && !Dates9.Alias("unknown"),"unknown alias");
            Check(File.Exists(file) ? matched==1044 && aliases==4 : matched==0 && aliases==0,"source coverage");
            Check(Dates9.Read(file+".missing").Count==0,"optional file");
            bool rejected=false;
            try{Dates9.Read(typeof(Dates9Test).Assembly.Location);}
            catch(InvalidDataException){rejected=true;}
            Check(rejected,"reject invalid pack");
            Console.WriteLine("PASS G9.1 dates · matched {0} · senior aliases {1} · unknown day, leap, save, fallback",matched,aliases);
            return 0;
        }
    }
}
