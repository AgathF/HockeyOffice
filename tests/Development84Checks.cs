using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Career
    {
        internal void ReserveForTest84(Player p)=>ReserveDrill84(p,TeachingStaff41(p.Team),2);
    }

    internal static class Development84Checks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok) throw new InvalidDataException("Development84 · "+detail);
        }

        // Detached copies of genuine v5.1 players. No change to contracts, the
        // live squad or the medical log in the calling draft scenario.
        static readonly XmlSerializer Codec=new XmlSerializer(typeof(Player));
        static Player Copy(Player source)
        {
            using(var file=new MemoryStream())
            {
                Codec.Serialize(file,source);
                file.Position=0;
                var p=(Player)Codec.Deserialize(file);
                p.Fatigue=p.MinutesCredit=p.PracticeProgress=0;
                p.Progress33=null;p.Usage42=null;p.RehabDays=p.ReturnDay=0;
                p.Intensity418=-1;
                return p;
            }
        }

        static string Stamp(Player p)=>string.Join("|",Wire.Json().Serialize(p.Progress33),
            p.MinutesCredit,p.PracticeProgress,p.Fatigue,p.Room343,Convert.ToBase64String(p.Profile31.Points));
        static double Ice(Player p)=>p.MinutesCredit+105*p.Progress33.IceGains;

        internal static void Run(Career c)
        {
            int day=c.Day,year=c.SeasonYear;
            try
            {
                var young=c.Players.Concat(c.Reserve82).Where(p=>Nhl82.Is(p.Team) && p.Uses343 &&
                    p.DevelopmentAge343(c.SeasonYear)<=25 && !p.Retired && p.Room343>=1000 && p.CanPay343(c.SeasonYear))
                    .OrderBy(p=>p.DevelopmentAge343(c.SeasonYear)).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
                var pair=young.Where(p=>p.Position=="Нападающий").Take(2).Select(Copy).ToArray();
                var a=pair[0];var b=pair[1];var g=Copy(young.First(p=>p.Profile31.Goalie));
                b.Team=a.Team;
                var control=Copy(a);
                var reserve=Copy(b);
                c.Day=Career.August(c.SeasonYear)+Enumerable.Range(1,28).First(i=>
                    new DateTime(c.SeasonYear,8,1).AddDays(i).DayOfWeek==DayOfWeek.Tuesday &&
                    Development33.Sample(b.Id,unchecked(c.BargainingSeed+(Career.August(c.SeasonYear)+i)*7919),"reserve-injury")>.01);
                c.Minutes343Test(a,18,League33.Nhl);
                c.Minutes343Test(b,1,League33.Nhl);
                c.Minutes343Test(control,1,League33.Nhl);
                c.Minutes343Test(g,60,League33.Nhl);
                Check(Ice(a)>Ice(control) && Ice(a)>Ice(b) && Ice(b)>0 && Ice(g)>0 &&
                    a.Progress33.SecondsN84==1080 && a.Progress33.SecondsK==0 &&
                    g.Progress33.SecondsN84==3600 && g.Progress33.Appearances==1,"actual exposure");
                string initial=Stamp(a);
                c.Minutes343Test(a,8,League33.Vhl);
                Check(initial==Stamp(a),"extra minutes on transfer");
                c.ReserveForTest84(a);
                Check(a.Progress33.Practices==0 && a.Progress33.Appearances==1,"demotion after match");
                c.ReserveForTest84(reserve);
                Check(reserve.PracticeProgress>0 && reserve.MinutesCredit==0 &&
                    reserve.Progress33.ReservePractices84==1 && reserve.Progress33.Appearances==0,"reserve practice");
                string same=Stamp(reserve);
                c.ReserveForTest84(reserve);
                Check(same==Stamp(reserve),"second session");
                var injured=Copy(b);
                injured.ReturnDay=c.Day+1;
                c.ReserveForTest84(injured);
                Check(injured.PracticeProgress==0 && injured.Progress33.Misses==0,"medical absence");
                double full=Ice(a),brief=Ice(b),net=Ice(g);
                c.SeasonYear++;
                c.Day=Career.August(c.SeasonYear);
                c.AgeForTest33(g);
                same=Stamp(g);
                c.AgeForTest33(g);
                Check(same==Stamp(g),"annual duplicate");
                var away=Copy(b);
                away.Signed=false;away.Team=-1;away.AssignedDay=Career.August(c.SeasonYear)-35;
                c.TrainingUnsigned84(away);
                same=Stamp(away);
                c.TrainingUnsigned84(away);
                Check(away.PracticeProgress>0 && away.MinutesCredit==0 && same==Stamp(away),"unsigned duplicate");
                Console.WriteLine("PASS G84 · {0} 18 min {1:F3}, {2} 1 min {3:F3}, {4} 60 min {5:F3}, reserve practice {6:F3} / zero games. Duplicates and injury blocked.",
                    a.Name,full,b.Name,brief,g.Name,net,reserve.PracticeProgress);
            }
            finally { c.Day=day;c.SeasonYear=year; }
        }
    }
}
