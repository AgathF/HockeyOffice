using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Prepared observations only. No play, market simulation or advancing the calendar.
    internal static class CoachFixture64
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static void Counters()
        {
            var old=new XmlSerializer(typeof(UnitResult418));
            using(var src=new StringReader("<UnitResult418 Seconds=\"120\" Faced=\"2\" />"))
                Check(((UnitResult418)old.Deserialize(src)).CloseFaced64==-1,"RC5 missing locations are unknown");
            var line=Enumerable.Range(0,4).Select(i=>new MatchPlayer{Id="test-"+i,Side=0,Defender=i>=2}).ToArray();
            var game=new PeriodGame { Spatial=true,TrackLocations=true,
                Units418=Career.Defaults418(0).Concat(Career.Defaults418(0)).ToArray(),
                Results418=Enumerable.Range(0,8).Select(i=>new UnitResult418{CloseFaced64=0}).ToArray() };
            game.Units418[2].Ids=line.Select(x=>x.Id).ToArray();
            game.SpecialIce418(0,0,0,line,line,Array.Empty<PenaltyVisit>());
            foreach(var zone in new[]{0,1,2,3})
            {
                game.ShotLog.Add(new LocatedShot{Side=1,Zone=zone});
                game.UnitShot41(1,false);
            }
            Check(game.Results418[2].Faced==4 && game.Results418[2].CloseFaced64==2 &&
                game.Results418.Sum(x=>x.CloseFaced64)==2,"only slot and crease events for active unit");
        }

        [STAThread] static int Main()
        {
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(root))throw new InvalidOperationException("Run in a temporary profile.");
            try
            {
                Counters();
                var lower=Career.NewOffice31(Registry7.Lower.First(),4204,true);
                Prepare(lower,"pk");
                var pk=lower.CoachSignals64().Single(x=>x.Author=="pk");
                Check(pk.Body.Contains("4 из 12") && pk.Body.Contains("с пятака — 8"),"VHL both ends and both dots");
                var file=Path.Combine(root,"coach-"+Guid.NewGuid().ToString("N")+".xml");
                Saves.Write(lower,file);
                var restored=Saves.Read(file);
                Check(restored.LowerReviews64.Count==4 && restored.CoachSignals64().Single(x=>x.Author=="pk").Body==pk.Body,
                    "VHL review survives reload");
                var north=Career.NewOffice31(NhlRules82.Team("CHI"),4204,true);
                Prepare(north,"pp");
                Check(north.CoachSignals64().Any(x=>x.Author=="pp"),"NHL recurring power play problem");
                north.Games.RemoveRange(0,3);
                Check(north.CoachSignals64().All(x=>x.Author!="pp"),"one bad game is insufficient");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }

        internal static void Prepare(Career c,string author)
        {
            int club=c.Club;
            c.Day=Math.Max(c.Day,Career.August(c.SeasonYear)+12);
            var own=c.Players.Where(p=>p.Team==club && !p.InSystem && !p.Relief && !p.Retired).ToArray();
            foreach(var p in own)
            {
                p.ReturnDay=0;
                p.Fatigue=10;
                if(p.Position=="Нападающий")
                    p.Profile31.Map=author=="head" ? "303000" : "333000";
                if(p.Position=="Защитник")p.Profile31.Map="000330";
            }
            if(author=="quiet" || author=="head")return;
            if(author!="pp" && author!="pk" && author!="goalie")
                throw new ArgumentOutOfRangeException(nameof(author));
            var roster=c.ClubSelection();
            var starters=roster.Keepers;
            if(author=="goalie")starters[0].Fatigue=77;
            var groups=c.Pick418(roster.Skaters.ToArray(),c.Style,null);
            int rival=club==0 ? 1 : 0;
            for(int j=4;j>=1;j--)
            {
                int side=j%2;
                var match=new PeriodGame { Home=side==0 ? club : rival,Away=side==0 ? rival : club,
                    Day=c.Day-2*j+1,Stage=1,Period=3,Rules=new State321(),Spatial=true,TrackLocations=true,
                    Units418=groups.Concat(groups).ToArray(),
                    Results418=Enumerable.Range(0,8).Select(i=>new UnitResult418{CloseFaced64=0}).ToArray() };
                int unit=side*4+(author=="pk"?2:0);
                var r=match.Results418[unit];
                if(author=="pp") { r.Seconds=120; r.Shots=j%2; }
                if(author=="pk")
                {
                    r.Seconds=120; r.Faced=4; r.CloseFaced64=2; r.Against=j==1?0:1;
                    for(int draw=0;draw<3;draw++)
                        match.Rules.Calls.Add(new Call321 { Kind=draw==0?"loose":"draw",Dot=Rules321.End(side,draw%2==0),
                            Side=draw==0?side:1-side,Home=4+side,Away=5-side });
                    match.Rules.Calls.Add(new Call321 { Kind="retry",Dot=Rules321.End(side,true),Side=side,Home=4+side,Away=5-side });
                    match.Rules.Calls.Add(new Call321 { Kind="draw",Dot=Rules321.End(1-side,true),Side=side,Home=4+side,Away=5-side });
                    match.Rules.Calls.Add(new Call321 { Kind="draw",Dot=Rules321.End(side,true),Side=side,Home=5,Away=5 });
                }
                if(author=="goalie")
                    foreach(var p in starters)
                        match.Squad.Add(new MatchPlayer { Side=side,Goalie=true,Id=p.Id,Name=p.Name,
                            Played=p==starters[0],IceSeconds=p==starters[0]?3600:0 });
                if(author=="pk")foreach(var id in groups[2].Ids)
                    match.Squad.Add(new MatchPlayer { Id=id,Side=side,Played=true,IceSeconds=900,KillSeconds=120 });
                if(c.World73 && c.Lower7(club))c.CaptureLower64(match);
                else c.Games.Add(match);
            }
        }
    }
}
