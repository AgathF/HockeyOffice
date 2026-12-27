using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    // Also builds against 0.42.6 to make a real pre-upgrade slot without a personal career.
    internal static class FarmRolesReplay427
    {
        [STAThread] static void Main()
        {
            string dir=Directory.CreateDirectory("artifacts/roles-"+Snapshots11.Version).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            var c=Career.NewOffice31(0,42191,true);
            var players=c.Farm.Where(p=>p.Team==0 && p.AffiliateId==96 && !p.JuniorRights).ToArray();
            if(players.Length!=3)throw new Exception("SKA assignments");
            void Show()
            {
                Console.WriteLine("{0} VHL games {1}",c.Date.ToShortDateString(),c.VhlGames.Count(g=>g.Home==96 || g.Away==96));
                foreach(var p in players)
                {
                    var use=p.Usage42;
                    Console.WriteLine("{0} {1}/{2} entered {3} assigned {4} {5} term {6}-{7} role {8}, reviewed {9}x10+{10}, last {11} misses {12}, VHL GP {13} min {14}",
                        p.Id,p.Team,p.AffiliateId,p.ClubEntryDay,p.AssignedDay,p.TwoWay,p.ContractStartSeason,p.ContractEnd41,p.Role,
                        use?.Completed,use?.Current.Games,use?.Previous?.Played,use?.Misses,
                        c.VhlStats.Where(s=>s.Id==p.Id).Sum(s=>s.Games),c.VhlStats.Where(s=>s.Id==p.Id).Sum(s=>s.Minutes));
                }
                foreach(var m in c.Inbox.Where(m=>players.Any(p=>p.Id==m.PlayerId)))
                    Console.WriteLine("{0} {1} {2} {3}",m.Day,m.PlayerId,m.Subject,m.Body);
            }
            Show();
            while(c.Date<new DateTime(2026,10,6))c.Advance();
            Show();
            Saves.Write(c,Path.Combine(dir,"SKA.xml"));
        }
    }
}
