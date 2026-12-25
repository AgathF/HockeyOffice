using System;
using System.IO;
using System.Linq;
using HockeyOffice;

// Standalone caller compiled against the Windows ZIP. No test hooks in the game.
internal static class CheckStopsV2
{
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            string root=Path.GetDirectoryName(Path.GetFullPath(args[0]));
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"profile"));
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            var career=Saves.Read(args[0]);
            int end=int.Parse(args[1]), from=career.Day;
            for(int i=from+1;i<end;i++)
            {
                career.Advance();
                if(career.Day!=i)throw new InvalidDataException("Date did not advance");
            }
            string file=Path.Combine(root,"after.xml");
            Saves.Write(career,file);
            var loaded=Saves.Read(file);
            career.Advance();
            loaded.Advance();
            if(career.Day!=end || loaded.Day!=end ||
                !career.Players.Select(p=>p.Id+"/"+p.Team+"/"+p.Wage).OrderBy(x=>x,StringComparer.Ordinal)
                    .SequenceEqual(loaded.Players.Select(p=>p.Id+"/"+p.Team+"/"+p.Wage).OrderBy(x=>x,StringComparer.Ordinal)))
                throw new InvalidDataException("Day, roster or wage mismatch");
            Console.WriteLine("PASS Windows ZIP {0} {1} -> {2} save/reload",Path.GetFileName(root),from,end);
            return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
