using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class PortraitAudit424
    {
        public static void Main()
        {
            Environment.SetEnvironmentVariable("HOCKEY_HOME",
                Directory.CreateDirectory(Path.GetFullPath("artifacts/portrait-check")).FullName);
            var c=Career.NewOffice31(0,4204,true);
            var players=c.People84().Concat(c.DeferredAgents84).GroupBy(p=>p.Id).Select(g=>g.First())
                .Where(p=>p.Id!=Mammoth9.Id).ToArray();
            string Group(Player p)=>p.Id.StartsWith("academy-") || p.Id.StartsWith("rook")?"generated":
                c.Youth41.Contains(p)?"MHL":c.Reserve82.Contains(p)?"NHL-reserve":
                c.Draft84.Unsigned.Contains(p)?"draft":c.DeferredAgents84.Contains(p)?"deferred":
                c.Farm.Contains(p) || c.Independent41.Contains(p)?"VHL":
                Nhl82.Is(p.Team)?"NHL":p.Team<0?"agents":c.Lower7(p.Team)?"VHL":"KHL";
            var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits");
            var files=Directory.Exists(folder)?Directory.GetFiles(folder):Array.Empty<string>();
            foreach(var path in files)
            {
                var key=Path.GetFileNameWithoutExtension(path);
                if(key==Mammoth9.Id || !string.Equals(path,Mammoth9.Portrait(key),StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unexpected file "+path);
                using(var image=Mammoth9.LoadHeadshot(key))
                    if(image==null || image.Width<40 || image.Height<40)throw new InvalidDataException(path);
            }
            Console.WriteLine("Files decoded "+files.Length);
            foreach(var group in players.GroupBy(Group))
            {
                int count=0;
                foreach(var p in group.Where(p=>File.Exists(Mammoth9.Portrait(p.Id))))
                    using(var image=Mammoth9.LoadHeadshot(p.Id))
                    {
                        if(image==null || image.Width<40 || image.Height<40)throw new InvalidDataException(p.Id);
                        count++;
                    }
                Console.WriteLine(group.Key+" "+count+"/"+group.Count());
            }
            if(Mammoth9.LoadHeadshot("../test")!=null || Mammoth9.LoadHeadshot("nhl:..")!=null)
                throw new InvalidDataException("Invalid path accepted");
        }
    }
}
