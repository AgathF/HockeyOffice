using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using HockeyOffice;

internal static class CoopSeason
{
    static void Check(bool success,string text){CoopChecks.Check(success,text);}
    static string Stats(PeriodGame g)
    {
        return string.Join("|",g.Day,g.Home,g.Visitors,g.Stage,g.Score[0],g.Score[1],g.Forfeit,
            string.Join("/",g.Squad.Select(p=>string.Join(",",p.Id,p.Side,p.Goals,p.Assists,p.Shots,p.Against,p.Saves,p.IceSeconds))));
    }
    static string[] Ratings(IEnumerable<PeriodGame> games)
    {
        return CoachImpact.Rows(games,true).Select(r=>string.Join("|",r)).ToArray();
    }
    static string[] Capture(Career c, IList<byte[]> raw)
    {
        var complete=raw.Select(Career.ReadOfficial).ToArray();
        var rows=Ratings(complete);
        Check(rows.Length>0 && rows.SequenceEqual(Ratings(c.Games)),"coach totals vs full sheets");
        Check(complete.Select(Stats).SequenceEqual(c.Games.Select(Stats)),"full vs compact statistics");
        Console.WriteLine("PASS day {0} regular {1} playoff {2} detailed {3} full protocol reference checks {4} players {5} coach rows {6}",
            c.Day,c.CurrentImpact.RegularGames,complete.Count(g=>g.Stage>1),c.OfficialSheets.Count,raw.Count,complete.Sum(g=>g.Squad.Count),rows.Length);
        return rows;
    }
    static void FailWrite(Session s,string path)
    {
        var a=s.Enter(0,"6100");
        var action=CoopChecks.Act(s,a,"skip",null,1);action.Confirm=true;
        bool failure=false;
        using(var blocker=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            try {CoopChecks.Send(s,a,action);}
            catch(IOException) {failure=true;}
            catch(UnauthorizedAccessException) {failure=true;}
        }
        Check(failure && s.Model.Day==0 && s.Model.Room.Members[0].Receipts.Count==0 && Saves.Read(path).Day==0,"write rollback");
        CoopChecks.Send(s,a,action);
        Check(s.Model.Day==1 && File.Exists(path+".bak") && Saves.Read(path+".bak").Day==0,"backup");
        Console.WriteLine("PASS failed replacement rolls back, no receipt, retry once, readable previous revision");
    }
    public static void Main(string[] args)
    {
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");
        var raw=new List<byte[]>();string[] rows;
        var clock=Stopwatch.StartNew();
        using(var s=Session.Create(path,4,false,CoopChecks.People(4),42191))
        {
            FailWrite(s,path);
            var bystander=s.Enter(3,"6103");
            var rookie=s.Model.Players.First(p=>!p.Known && !p.InSystem && !p.Relief && p.Team!=3 && !p.Retired);
            var card=s.Handle(bystander,new Query {Kind="card",Target=rookie.Id}).Card;
            Check(card.Forecast!=rookie.Ceiling.ToString() && card.Scout==null && card.Positions.Count==6 && card.Positions.Values.All(x=>x=="?") && card.Hand==PublicPositions32.Hand(s.Model,rookie) && PrivacyDesk9Test.Intervals(card),"hidden ceiling");
            Console.WriteLine("PASS unscouted player, no hidden potential or scout report");
            var owner=s.Enter(0,"6100");
            for(int i=0;i<4;i++)
            {
                var a=s.Enter(i,(6100+i).ToString());
                var o=CoopChecks.Act(s,a,"help");o.Confirm=true;CoopChecks.Send(s,a,o);
            }
            while(s.Model.Day<364)
            {
                int old=s.Model.Games.Count;
                CoopChecks.Step(s,owner,s.Model.Day<34 ? Math.Min(31,34-s.Model.Day) : (s.Model.Day>=310?Math.Min(31,364-s.Model.Day):1));
                var c=s.Model;
                foreach(var gm in c.Games.Skip(old))
                {
                    Check(gm.ArchivedSheet!=null,"missing sheet before eviction");
                    raw.Add(gm.ArchivedSheet);
                }
                CoopChecks.Inspect(c);
                if(c.Day%50==0) Console.WriteLine("day {0} matches {1} wall {2:F2}s",c.Day,c.Games.Count,clock.Elapsed.TotalSeconds);
            }
            rows=Capture(s.Model,raw);
        }
        using(var s=Session.Load(path))
        {
            var c=s.Model; Check(c.CurrentImpact.RegularGames==748,"regular season sample");
            Check(Capture(c,raw).SequenceEqual(rows),"ratings after restart");
            CoopChecks.Step(s,s.Enter(0,"6100"),1);
            Check(c.SeasonYear==2027 && c.CurrentImpact.RegularGames==0,"new accumulator");
            Check(Ratings(c.SeasonMatches(2026)).SequenceEqual(rows),"closed year ratings");
        }
        using(var s=Session.Load(path))
        {
            var c=s.Model;
            CoopChecks.Inspect(c);
            Check(c.SeasonYear==2027 && c.Games.Count==raw.Count,"archive count");
            Check(Ratings(c.SeasonMatches(2026)).SequenceEqual(rows),"closed year restart");
            Check(raw.Select(Career.ReadOfficial).Select(Stats).SequenceEqual(c.Games.Select(Stats)),"closed year stats");
            var recipient=s.Enter(2,"6102");
            var events=new List<string>();
            var original=c.Room.Members.Single(x=>x.Slot==2).Feed;
            int pages=0;
            while(events.Count<original.Count)
            {
                var v=s.Handle(recipient,new Query{Kind="sync",After=events.Count,Version=c.Room.Version}).View;
                Check(v.After==events.Count && v.Feed.Length>=1 && v.Feed.Length<=500,"cursor");
                events.AddRange(v.Feed);pages++;
            }
            Check(pages>=3 && events.SequenceEqual(original),"backlog across restart");
            Console.WriteLine("PASS {0} ordered private events in {1} pages after restart",events.Count,pages);
            var year=s.Handle(s.Enter(2,"6102"),new Query { Kind="season",Year=2026 }).Year;
            var shown=Wire.Json().Deserialize<SeasonData>(Wire.Json().Serialize(year));
            Check(shown.Calendar.Length==raw.Count && shown.Coaches.Select(x=>string.Join("|",x)).SequenceEqual(rows),"guest stats");
            Check(shown.Players.Sum(x=>x.Goals)==c.Games.Sum(g=>g.Squad.Sum(x=>x.Goals)),"guest goals");
            Check(shown.Players.Sum(x=>x.Games)==c.Games.Sum(g=>g.Squad.Count(x=>x.Played)),"guest appearances");
            Console.WriteLine("PASS guest requested closed year: {0} season rows, {1} goals, {2} appearances",shown.Players.Length,shown.Players.Sum(x=>x.Goals),shown.Players.Sum(x=>x.Games));
            Check(c.Room.Transfers.Select(x=>x.Id).Distinct().Count()==c.Room.Transfers.Count,"transfer ID");
            Console.WriteLine("PASS 1 Aug 2027: {0} distinct transfers, {1} detailed, all stats and coach rows intact after second restart, size {2} bytes",
                c.Room.Transfers.Count,c.OfficialSheets.Count,new FileInfo(path).Length);
        }
    }
}
