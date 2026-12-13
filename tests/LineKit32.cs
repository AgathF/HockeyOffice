using System;
using System.IO;
using HockeyOffice;

// Standalone local runner. The caller never supplies a profile or save path.
internal static class LineKit32
{
    [STAThread] public static int Main()
    {
        try
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            string output = Directory.CreateDirectory(Path.Combine(root, "results", Guid.NewGuid().ToString("N"))).FullName;
            string temp = Directory.CreateDirectory(Path.Combine(output, "temp")).FullName;
            foreach (string key in new[] { "TEMP", "TMP", "HOCKEY_HOME" }) Environment.SetEnvironmentVariable(key, temp);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31", null);
            Directory.SetCurrentDirectory(output);
            Console.WriteLine(output);
            LineScreens32.Main(new[] { Path.Combine(output, "screens") });
            LineChecks32.Main(new[] { output, Path.Combine(root, "control.csv"), Path.Combine(root, "match.csv") });
            if (Environment.ExitCode != 0) return 1;
            Run.Main(new[] { "TestLines", "RulesCheck321" });
            if (Environment.ExitCode != 0) return 1;
            Console.WriteLine("PASS offline kit");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine(ex); return 1; }
    }
}
