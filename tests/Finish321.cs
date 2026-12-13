using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static partial class RulesCheck321
{
    static void Attempt(Career c)
    {
        foreach(var result in new[]{"гол","сейв","мимо","каркас","потеря","ранний старт","ранний выход"})
        {
            var g=Series321.Match(c,0);
            g.Rules=new State321();
            var p=g.Choose321(0,0,false,false);
            var k=g.Choose321(1,0,false,true);
            var a=new Attempt321{Side=0,Shooter=p.Id,Keeper=k.Id,Result=result,Goal=result=="гол",
                Voided=result.StartsWith("ранний"),ShotX=51};
            g.Post321(a,p,k);
            Check(g.ClockSeconds==0 && g.DrawPending!=a.Voided && k.Saves==(result=="сейв"?1:0) &&
                p.Shots==(result=="гол"||result=="сейв"?1:0) && g.Score[0]==p.Goals &&
                g.BoxVisits.Count==0 && (a.Voided || g.Rules.Dot==(a.Goal?0:Rules321.End(1,false))),"penalty shot "+result);
        }
        Check(Rules321.Outcome321(.1,.3,false,true,0)=="гол" && Rules321.Outcome321(.8,.3,false,true,0)=="ранний выход" &&
            Rules321.Outcome321(.8,.3,false,true,2)=="присуждён гол" && Rules321.Outcome321(.1,.3,true,false,0)=="ранний старт","violations");
        var game=Series321.Match(c,0);
        game.Rules=new State321();
        var chosen=game.Choose321(0,3900,true,false);
        var goalie=game.Choose321(1,3900,true,true);
        game.BoxVisits.Add(new PenaltyVisit{Player=chosen.Id,Side=0,Start=3800,Released=3920});
        goalie.Dismissed=true;
        Check(!game.Eligible321(chosen,3900)&&game.Eligible321(chosen,3920)&&
            game.Choose321(0,3900,true,false)!=chosen && game.Choose321(1,3900,true,true)!=goalie,"eligibility");
        Check(game.Breakaway321(3900,0,"foul",new Random(20)) && game.Rules.Attempts.Last().Series==false,"in-game award");
    }

    static void Overtime(Career c)
    {
        var g=Series321.Match(c,0);
        g.Rules=new State321();
        g.StrengthOT321(3600,0,2,true);
        Check(g.Rules.HomeOT==5 && g.Rules.AwayOT==3,"5x3");
        g.StrengthOT321(3610,0,1,false);
        Check(g.Rules.HomeOT==5 && g.Rules.AwayOT==4,"5x4");
        g.StrengthOT321(3615,0,1,true);
        Check(g.Rules.HomeOT==4 && g.Rules.AwayOT==3,"4x3");
        g.StrengthOT321(3620,0,0,false);
        Check(g.Rules.HomeOT==4 && g.Rules.AwayOT==4,"4x4");
        g.StrengthOT321(3625,0,0,true);
        Check(g.Rules.HomeOT==3 && g.Rules.AwayOT==3,"3x3");
        g.Stage=2;
        g.StrengthOT321(3600,1,1,true);
        Check(g.Rules.HomeOT==4 && g.Rules.AwayOT==4,"playoff strength");
        g.Period=2;g.Regulation=new int[2];g.Elapsed=3600;g.OvertimeSeconds=1200;
        g.Step(5,true);
        Check(g.Rules.Calls.Any(x=>x.Kind=="draw" || x.Kind=="loose") && g.Rules.HomeOT==5 &&
            !g.Shootout && g.OvertimeSeconds==1205,"second playoff OT");
        bool blocked=false;
        try{g.ResolveShootout();}catch(InvalidOperationException){blocked=true;}
        Check(blocked,"playoff series rejected");
    }

    static void Series(Career c)
    {
        Check(Rules321.Decided(2,0,2,2)&&!Rules321.Decided(1,0,2,2),"early");
        Check(!Rules321.Decided(2,2,3,3)&&!Rules321.Decided(3,2,4,3)&&Rules321.Decided(3,2,4,4),"pairs");
        Check(Rules321.NextSide(0,6)==1 && Rules321.NextSide(1,7)==1,"reverse order");
        bool early=false,late=false,repeat=false;
        for(int i=0;i<100;i++)
        {
            var g=Series321.Match(c,i);
            g.Stage=1;g.Period=2;g.Regulation=new int[2];g.Elapsed=3600;g.OvertimeSeconds=300;
            g.Rules=new State321();
            g.Step(5,true);
            Check(g.PlayingOvertime && g.Shootout && g.MatchPoints==null,"live series");
            var copy=Copy(g);
            while(g.Period!=3)
            {
                if(g.Rules.Attempts.Count>200)throw new Exception("hang");
                g.Step(5,true);
                copy.Step(5,true);
            }
            var log=g.Rules.Attempts.Where(a=>a.Series && !a.Voided).ToArray();
            early|=log.Length<6; late|=log.Length>6; repeat|=g.Rules.Attempts.Any(a=>a.Voided);
            Check(Digest(g)==Digest(copy)&&g.Score.Sum()==1 && g.Squad.Sum(p=>p.Shots+p.Goals+p.Saves+p.Against)==0 &&
                g.ClockSeconds==3900 && g.MatchPoints.Sum()==3 && g.Squad.Count(p=>p.WinningShootout)==1,"series resume, scoring");
            int winner=g.Score[0]==1?0:1;
            Check(log.Single(a=>a.Deciding)==log.Last(a=>a.Goal && a.Side==winner) &&
                log.Single(a=>a.Deciding).Shooter==g.DecidingShooter,"last successful attempt");
            foreach(int s in new[]{0,1})
            {
                var initial=log.Where(a=>a.Side==s).Take(3);
                Check(initial.Select(a=>a.Shooter).Distinct().Count()==initial.Count(),"repeat too early");
            }
        }
        Check(early&&late&&repeat,"early, extra pair and retake");

        // A real HM44 slot, not just the standalone PeriodGame serializer.
        var solo=Career.New(0,42191);
        var match=solo.CreateMatch(0,1,new int[2],new Player[2],true,71480);
        solo.PlaySlice(match,5,true);
        match.Period=2;match.Elapsed=3600;match.OvertimeSeconds=300;match.Regulation=new int[2];
        solo.PlaySlice(match,5,true);
        string file=Path.Combine(Path.GetTempPath(),"series-"+Guid.NewGuid().ToString("N")+".xml");
        Saves.Write(solo,file);
        var owner=Saves.Read(file);
        var restored=owner.Games.Single();
        Check(match.Shootout && restored.Shootout && match.Period==2 && owner.PlaySlice(restored,5,true) &&
            solo.PlaySlice(match,5,true) && Digest(restored)==Digest(match),"HM44 between attempts");
    }

    static void Public321(Career c)
    {
        var g=Series321.Match(c,39);
        while(g.NextPeriod()) {}
        var view=PublicMatch321.From(g);
        var json=Wire.Json().Serialize(view);
        foreach(var key in new[]{"ShotChance","Duel321","Grip321","Skill","Profile","Credentials","Rating","Pending","Wear"})
            Check(!json.Contains(key),"private "+key);
        Check(Wire.Json().Deserialize<PublicMatch321>(json).ForBoard().Calls.Count==g.Rules.Calls.Count,"projection");
        view.Version=2;
        Check(view.ForBoard()==null && view.Winner()==null,"unknown extension");
        var old=new BroadcastData{Game=new GameRow(),Squad=new PublicSkater[0],Tracks="",Shots=new PublicShot[0],Box=new PublicPenalty[0]};
        Check(old.ForBoard().Rules==null,"legacy board");
        Check(PublicMatch321.From(new PeriodGame{Period=3})==null,"no invented legacy actions");
    }
}
