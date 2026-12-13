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
				ArenaAudio.Start();
				if (Array.IndexOf(args, "--coop") >= 0) Application.Run(new CoopLobby());
                else Application.Run(new Office());
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "Ошибка клубного офиса");
			}
		}
	}
}
