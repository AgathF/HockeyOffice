// Fixture generator for a separate, authorized RC18 integration checkout ONLY.
// Copy into tests/ at d89ac0bd1150bd5125ef046d0fd5ff63beab21da.
using System;
using System.IO;
using System.Linq;
namespace HockeyOffice
{
    internal static class Slots9
    {
        [STAThread] static void Main()
        {
            var root=Directory.CreateDirectory("artifacts/old9-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            Console.WriteLine(root);
            var c=Career.New(0,5126,true);
            Saves.Write(c,Path.Combine(root,"opening.xml"));
            while(c.Day<364)c.Advance();
            Saves.Write(c,Path.Combine(root,"july.xml"));
            c.Advance();
            Saves.Write(c,Path.Combine(root,"after.xml"));
            if(!c.World73 || c.Offices7.Count()!=84 || c.SeasonYear!=2027 ||
               c.Youth41.Count(p=>p.AgeIn(2027)>20 && p.Team<0)!=34)
                throw new InvalidDataException("Unexpected RC18 fixture");
            Console.WriteLine("Reproduced 34 overage independent players");
        }
    }
}
