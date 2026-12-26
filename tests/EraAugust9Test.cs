using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Diagnostics;
using System.Text;
namespace HockeyOffice
{
    // A separate branch from an Era9Test snapshot. Never overwrite the source save.
    internal static class EraAugust9Test
    {
        [STAThread] public static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            string root=Directory.CreateDirectory("artifacts/august9-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Console.WriteLine(root);
            using(var output=new StreamWriter(Path.Combine(root,"probe.csv"),false,Encoding.UTF8){AutoFlush=true})
            {
                output.WriteLine("seed,august,days,elapsed_ms,staff,heads,alumni,main,free,below_khl,below_vhl,below_nhl,below_mhl,negative_cash,unpaid,khl_games,vhl_games,khl_technical,vhl_technical");
                foreach(var path in args)
                {
                    var c=Saves.Read(path);
                    c.AugustProbe9(output);
                }
            }
            return 0;
        }
    }

    public partial class Career
    {
        internal void AugustProbe9(StreamWriter output)
        {
            if(Room!=null || Day!=August(SeasonYear))throw new InvalidDataException("solo August 1 expected");
            int first=Day;
            var watch=Stopwatch.StartNew();
            for(int i=0;i<=10;i++)
            {
                if(i>0)Advance();
                if(Day!=first+i)throw new InvalidOperationException("calendar did not advance");
                if(i!=0 && i!=10)continue;
                var staff=StaffDeals.Where(x=>x.Until>Day && x.Role>=0 && x.Role<5 && Named18(x.Name)).ToArray();
                var names=Graduates.Where(x=>x.FromId!=null).Select(x=>x.Name).ToArray();
                var khl=Games.Where(g=>g.Day>first && g.Day<=Day && g.Period==3).ToArray();
                var vhl=VhlGames.Where(g=>g.Day>first && g.Day<=Day).ToArray();
                string row=string.Join(",",BargainingSeed,SeasonYear,i,watch.ElapsedMilliseconds,staff.Length,
                    staff.Count(x=>x.Role==0),staff.Count(x=>names.Contains(x.Name)),
                    Players.Count(p=>!p.Retired && p.Team>=0),Players.Count(p=>!p.Retired && p.Team<0),
                    Khl7().Count(t=>Shortage15(DomesticPool15(t))!=""),
                    Vhl7().Count(t=>Shortage15(DomesticPool15(t))!=""),
                    Nhl82.Teams.Count(t=>Shortage15(Main82(t).Where(Ready88).ToArray())!=""),
                    JuniorData41.Clubs.Keys.Count(t=>Shortage15(Youth41.Where(p=>p.JuniorClub41==t && YouthAllowed9(p)).ToArray())!=""),
                    Playing16.Count(t=>Money(t)<0),Playing16.Count(t=>Accounts[t].Unpaid73>0),
                    khl.Length,vhl.Length,khl.Count(g=>g.Forfeit),vhl.Count(g=>g.Forfeit24));
                output.WriteLine(row);Console.WriteLine(row);
            }
        }
    }
}
