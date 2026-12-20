using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static partial class ReviewRc4
    {
        internal static void Require(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static string Home=>Environment.GetEnvironmentVariable("HOCKEY_HOME");
        static string Slot(string name)=>Path.Combine(Home,name+".xml");
        static Career Start(int team=0)=>Career.NewOffice31(team,4204,true);
        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                Require(!string.IsNullOrEmpty(Home) && Directory.Exists(Home) && !Directory.EnumerateFileSystemEntries(Home).Any() &&
                    Saves.FileFor(0).StartsWith(Home+Path.DirectorySeparatorChar) &&
                    Path.GetTempPath().StartsWith(Path.GetDirectoryName(Home)+Path.DirectorySeparatorChar),"isolated profile and temporary directory");
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(args.Contains("privacy")) Privacy();
                if(args.Contains("coach")) Coach();
                if(args.Contains("rights")) Rights();
                if(args.Contains("move")) Move();
                if(args.Contains("limits")) Limits();
                if(args.Contains("position")) Position();
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
