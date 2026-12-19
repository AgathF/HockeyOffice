using System;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal static class Program
	{
		[STAThread]
		private static void Main(string[] args)
		{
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
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HockeyOffice-042-RC3-G85-International"));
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
				MessageBox.Show(ex.Message, "Ошибка клубного офиса");
			}
		}
	}
}
