using System;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal static class Program
	{
		[STAThread]
		private static void Main()
		{
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			try
			{
				ArenaAudio.Start();
				Application.Run(new Office());
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, "Ошибка клубного офиса");
			}
		}
	}
}
