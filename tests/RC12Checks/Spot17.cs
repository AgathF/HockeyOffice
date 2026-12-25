using System;
using System.IO;
using System.Linq;
using static Acceptance17.Read17;
using static HockeyOffice.Windows17;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        static int legacyYear=-1;
        // Compatibility probes on copies of old days are excluded from all chains.
        static void Spot17(string input,string hash,string folder,int days)
        {
            Check(days>=1 && days<=7 && !Directory.Exists(folder) && FileHash(input)==hash,"spot input");
            Directory.CreateDirectory(folder);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(folder,"profile"));
            c=Saves.Read(input);
            club=c.Club;seed=c.BargainingSeed;mode="delegated";dynamic=c.Dynamic();variant="full";
            Check(c.Room==null && c.Finance65.Length==84 && c.Fund16.Version==1,"spot world");
            log=new StreamWriter(Path.Combine(folder,"audit.csv"),false,Utf8){AutoFlush=true};
            if(c.Format84==5 && c.Date>new DateTime(c.SeasonYear+1,3,1) && c.Leagues.Reviews.All(x=>x.Year!=c.SeasonYear))
                legacyYear=c.SeasonYear;
            ResumeJournal13();Resume17();
            int first=c.Day;
            for(int i=1;i<=days;i++){
                string issue=HaltReason();
                Check(issue==null,issue);
                AdvanceObserved14();
                Check(c.Day==first+i,"spot advance");
                Observe(false);
            }
            c.Validate65();Payroll(c);
            var expected=State(c);
            string file=Path.Combine(folder,"out.xml");
            Saves.Write(c,file);
            var after=Saves.Read(file);
            Check(after.Format84==ExpectedFormat,"spot format");
            var actual=State(after);
            foreach(var pair in expected)Check(actual[pair.Key]==pair.Value,"spot roundtrip "+pair.Key);
            Console.WriteLine(Line("PASS copy",first,c.Day,club,seed,actual.Count));
        }
    }
}
