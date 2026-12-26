using System;
using System.IO;
using System.Linq;
namespace HockeyOffice
{
    internal static class IceTest9
    {
        static void Check(bool good,string label)
        {
            if(!good)throw new InvalidDataException(label);
        }
        [STAThread] public static void Main()
        {
            var c=Career.NewOffice31(0,5126,solo73:true);
            foreach(var group in c.Youth41.GroupBy(x=>x.JuniorClub41))
            {
                var ready=group.Where(c.YouthAllowed9).ToList();
                int sk=ready.Count(x=>x.Position!="Вратарь"),g=ready.Count-sk;
                if(g<3 || sk<18)Console.WriteLine("team={0} sk={1} g={2} total={3}",group.Key,sk,g,group.Count());
            }
            var tactics=Career.NewOffice31(0,5126,solo73:true);
            tactics.Day=70;
            var junior=tactics.Youth41.First(p=>p.Team>0 && p.Position!="Вратарь" &&
                tactics.YouthDepth9(p) && tactics.Movement9(p.Team,p,true)==null &&
                tactics.Players.Count(x=>x.Team==p.Team && x.Position==p.Position)>=
                    (p.Position=="Защитник"?7:13));
            int club=junior.Team;
            var line=new JuniorStat41{Id=junior.Id,Year=2026,Team=junior.JuniorClub41,
                Games=8,Minutes=120,Goals=3,Assists=5,Observed9=8,TeamGoals9=20,TeamAgainst9=24,OnAgainst9=6};
            tactics.JuniorStats41.Add(line);
            double trust0=tactics.YouthTrust9(junior);
            string advice=tactics.YouthTip9(junior);
            junior.Ceiling=99;
            junior.Pace9=2;
            Check(advice==tactics.YouthTip9(junior) && trust0==tactics.YouthTrust9(junior),"hidden traits");
            junior.Sights9.Single(x=>x.T==club).V[0]=92;
            tactics.YouthReview9();
            Check(junior.Called9 && !tactics.Youth41.Contains(junior) && !tactics.Move9(club,junior,false).Ok,"call");
            junior.Sights9.Single(x=>x.T==club).V[0]=45;
            tactics.Day+=28;
            tactics.YouthReview9();
            Check(!junior.Called9 && tactics.Youth41.Contains(junior) && !tactics.Players.Contains(junior),"return");
            Console.WriteLine("AI call / cooldown / return pass");
            int reserve=0,played=0,technical=0,used=0,minutes=0,fixtures=0;
            var actors=c.Youth41.ToDictionary(p=>p.Id);
            for(;c.Day<Career.August(2027);c.Day++)
            {
                var old=c.Youth41.ToDictionary(p=>p.Id,p=>p.Progress33?.Practices??0);
                c.YouthDay41();
                int n=c.JuniorGames41.Count;
                c.YouthDay41();
                Check(c.JuniorGames41.Count==n,"duplicate game");
                foreach(var p in c.Youth41)actors[p.Id]=p;
                foreach(var g in c.JuniorGames41.Skip(fixtures))
                {
                    if(g.Missing9!=0){technical++;continue;}
                    var rows=Sheets24.Unpack(g.Sheet82);
                    for(int i=0;i<2;i++)
                    {
                        var bench=(i==0?g.BenchHome9:g.BenchAway9).Split('|');
                        var ice=rows.Where(x=>x.Side==i).ToArray();
                        var ids=ice.Select(x=>x.Id).Concat(bench).ToArray();
                        Check(ice.Length>=14 && ids.Length<=23 && ids.Distinct().Count()==ids.Length &&
                            ice.Count(x=>x.Goalie)==1 && bench.Length>=1 && bench.Length<=2 &&
                            bench.All(id=>actors[id].Position=="Вратарь") &&
                            ids.Count(id=>actors[id].AgeIn(2026)==20)<=5,"roster");
                        int seconds=ice.Single(x=>x.Goalie).Ice;
                        int t=ice.Where(x=>!x.Goalie).Sum(x=>x.Ice);
                        Check(t==18000+(seconds-3600)*(g.Stage<2?3:5),"minutes");
                        reserve+=bench.Length;
                        played+=ice.Length;
                        minutes+=(seconds+t)/60;
                        foreach(var row in ice)
                        {
                            Player p=actors[row.Id];
                            Check(p.Progress33.LastGame==c.Day && p.LastFarmGame==c.Day &&
                                (!old.ContainsKey(p.Id) || old[p.Id]==p.Progress33.Practices),"training collision");
                        }
                        Check(bench.All(id=>actors[id].LastFarmGame!=c.Day),"backup ice");
                    }
                    used+=rows.Sum(x=>x.Goals);
                }
                fixtures=n;
            }
            var completed=c.JuniorGames41.Where(g=>g.Missing9==0).ToArray();
            Check(c.JuniorGames41.Count(g=>g.Stage==0)==918 && technical==0,"calendar");
            Check(used==completed.Sum(g=>g.A+g.B-(g.Extra==2?1:0)) &&
                used==c.JuniorStats41.Sum(s=>s.Goals) && used==c.JuniorStats41.Sum(s=>s.Against),"goals");
            Check(played==c.JuniorStats41.Sum(s=>s.Games) &&
                minutes==c.JuniorStats41.Sum(s=>s.Minutes),"ledger");
            foreach(var group in c.JuniorStats41.GroupBy(x=>x.Id))
                Check(actors[group.Key].Progress33.SecondsM==group.Sum(s=>s.Minutes)*60,"ice ledger");
            var trust=actors.Values.Select(c.YouthTrust9).ToArray();
            Check(trust.Min()>=-5 && trust.Max()<=5 && trust.Min()<0 && trust.Max()>0,"trust");
            Console.WriteLine("fixtures={0} missing={1} bench={2} appearances={3} goals={4} minutes={5} trust={6:F2}..{7:F2}",
                fixtures,technical,reserve,played,used,minutes,trust.Min(),trust.Max());
        }
    }
}
