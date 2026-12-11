using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static class CareerSimulationCheck
{
    static void Require(bool value,string name){if(!value)throw new Exception(name);}
    public static void Main(string[] args)
    {
        var c=Career.New(0);c.BargainingSeed=42191;
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
        try{
            for(int year=2026;year<=2027;year++){
                int end=Career.August(year+1);
                while(c.Day<end-1)c.Advance();
                var table=c.Standings();
                Require(table.All(r=>r.Played==68),"68 regular games per club in "+year);
                Require(c.Series.Single(s=>s.Stage==5).Champion()>=0,"champion "+year);
                var older=c.Players.Where(p=>!p.Retired && p.AgeIn(year)>=34).ToArray();
                var youth=c.Players.Where(p=>!p.Retired && p.AgeIn(year)<=22).ToArray();
                int youthRating=youth.Sum(p=>p.Overall);
                int skating=older.Sum(p=>p.Attributes[0]),passing=older.Sum(p=>p.Attributes[2]),sense=older.Sum(p=>p.HockeySense);
                Require(!c.Players.Any(p=>p.Id.StartsWith("academy-")),"no synthetic recruits");
                foreach(var team in Hockey.Teams){
                    c.Reconcile(team);
                    var account=c.Accounts[team];
                    Require(c.Money(team)==account.OpeningMillions*1000000L+account.Journal.Sum(j=>j.Net),"cash reconciliation");
                    Require(account.Journal.Count(j=>j.Day>=Career.August(year) && j.Capacity>0)==
                        c.SeasonMatches(year).Count(m=>m.Home==team && m.Stage>0 && !m.Forfeit),"one settlement per home game");
                }
                Console.WriteLine("Cash min {0}, max {1}, mean {2:F1}, clubs in debt {3}",c.Cash.Min(),c.Cash.Max(),c.Cash.Average(),c.Cash.Count(m=>m<0));
                var champion=c.Series.Last().Champion();
                c.Advance();
                Require(c.Day==end && c.SeasonYear==year+1 && c.Standings().All(r=>r.Played==0) && c.Series.Count==0,"separate seasons");
                Require(c.Standings(year).All(r=>r.Played==68) && c.Bracket(year).Last().Champion()==champion,"archived bracket and table");
                Require(c.NextClubGame().Day>end && c.Players.Any(p=>p.CareerCups.Contains(year+1)),"opening day and cup winners");
                Console.WriteLine("{0}: {1} regular, {2} playoff, champion {3}; {4} players aged 34+, mean annual change skate {5:F2}, pass {6:F2}, sense {7:F2}; rookies {8}, retired {9}",year,
                    c.SeasonMatches(year).Count(m=>m.Stage==1),c.SeasonMatches(year).Count(m=>m.Stage>=2),Hockey.Clubs[champion],older.Length,
                    (older.Sum(p=>p.Attributes[0])-skating)/(double)older.Length,(older.Sum(p=>p.Attributes[2])-passing)/(double)older.Length,
                    (older.Sum(p=>p.HockeySense)-sense)/(double)older.Length,c.Players.Count(p=>p.Id.StartsWith("academy-"+(year+1)+"-")),c.Players.Count(p=>p.Retired));
                Console.WriteLine("Age 22 and under {0}: mean August overall change {1:F2}",youth.Length,(youth.Sum(p=>p.Overall)-youthRating)/(double)youth.Length);
                if(year==2026){
                    Saves.Write(c,path);c=null;GC.Collect();c=Saves.Read(path);
                    var replay=c.SeasonMatches(year).First(g=>g.FrameCount>0);
                    Require(replay.PositionFrames.Length==replay.FrameCount*PeriodGame.FrameSize && replay.PassCaption(1).Length>0,"old replay from archived sheet");
                    Require(c.Standings(year).All(t=>t.Played==68) && c.PastSeasons.Count==1 && c.NextClubGame().Day>end,"reload");
                }
            }
            while(c.Day<c.Schedule(2028)[0].Day)c.Advance();
            Require(c.Games.Any(g=>g.Day==c.Day && g.Stage==1),"third season opener");
            Console.WriteLine("Third season opener "+c.Date.ToString("yyyy-MM-dd")+".");
        }finally{if(File.Exists(path))File.Delete(path);}
    }
}
