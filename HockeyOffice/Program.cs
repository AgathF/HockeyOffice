using System;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal static class Program
	{
		[STAThread]
		private static void Main(string[] args)
		{
            if(Array.IndexOf(args,"--rc6")>=0)
            {
                try { Legacy344.Run(Array.IndexOf(args,"--coop")>=0); }
                catch(Exception ex) { MessageBox.Show(ex.Message,"Сравнение с RC6"); }
                return;
            }
            Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			try
			{
				if (args.Length == 1 && args[0] == "--episodes32")
				{
					Environment.SetEnvironmentVariable("HOCKEY_OPENING31", null);
					Application.Run(new EpisodeWindow32());
					return;
				}
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HOCKEY_HOME")))
                    Environment.SetEnvironmentVariable("HOCKEY_HOME", System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Mammoth9.LocalFolder == null ? "HockeyOffice-042" : "HockeyOffice-042-Tester"));
				if(args.Length==1 && args[0]=="--draft84-demo")
                {
                    using(var demo=DraftDemo84.Window(DraftDemo84.Prepare()))Application.Run(demo);
                    return;
                }
				if (args.Length==1 && args[0]=="--goalie322")
				{
					Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
					Application.Run(new GoalieDemo322());
					return;
				}
                // A Guest directory is deliberately missing all four private host inputs.
                bool guest=Array.IndexOf(args,"--guest")>=0 || System.IO.File.Exists(System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,"Guest.txt")) &&
                    Array.TrueForAll(new[]{"Skills344.gz","Nhl82.dat","Draft84.dat","History51.gz"},
                        name=>!System.IO.File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name)));
                if(guest){Application.Run(new CoopLobby(LanRoutes.Windows,true));return;}
                OpeningSkills341.Require();
                Opening8.Require();
                try { Terms65.Require(); }
                catch(TypeInitializationException) { throw Snapshots11.Broken("ClubFinance65.csv"); }
				if(args.Length==1 && args[0]=="--check-042"){OwnerStart11.Run();return;}
                ArenaAudio.Start();
				if (Array.IndexOf(args, "--coop") >= 0) Application.Run(new CoopLobby());
                else
                {
                    if(args.Length==1 && args[0]=="--g7-demo")Demo7.Install();
                    Application.Run(new Office());
                }
			}
			catch (Exception ex)
			{
				if(args.Length==1 && args[0]=="--check-042")
                {
                    Console.Error.WriteLine(ex);
                    Environment.ExitCode=1;
                    return;
                }
                MessageBox.Show(ex.Message, "Ошибка клубного офиса");
			}
		}
	}
}
