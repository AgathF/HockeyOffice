using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Shootout14
    {
        static void Check(bool ok,string text)
        {
            if(!ok)throw new InvalidDataException(text);
        }

        static PeriodGame Game(bool detailed)
        {
            var g=new PeriodGame { Home=56,Away=67,Stage=1,Rules=new State321 {First=0},
                OvertimeSeconds=300,Seed=42201,Spatial=detailed,DetailedActions=detailed };
            foreach(int s in new[]{0,1})
            {
                for(int n=0;n<2;n++)
                    g.Squad.Add(new MatchPlayer { Id="K"+s+n,Name="K"+s+n,Side=s,Goalie=true,KeeperRating=80-n });
                for(int n=0;n<5;n++)
                    g.Squad.Add(new MatchPlayer {Id="P"+s+n,Name="P"+s+n,Side=s,Duel321=83-n});
            }
            return g;
        }

        static void Finish(PeriodGame g)
        {
            for(int i=0;i<100;i++)if(g.ResolveShootout())return;
            throw new InvalidDataException("Shootout did not finish");
        }

        internal static void Cases()
        {
            foreach(bool detail in new[]{false,true})
            {
                var g=Game(detail);
                Finish(g);
                Check(!g.Forfeit && g.Score.Sum()==1 && g.Rules.Attempts.Count(a=>a.Deciding)==1,"ordinary SO");
                g=Game(detail);
                g.Squad.RemoveAll(q=>q.Side==0 && !q.Goalie);
                Check(g.ResolveShootout() && g.Forfeit && g.Score[1]==1 && g.Rules.Calls.Last().Side==0 &&
                    g.Events.Last().Contains("исполнителя"),"no shooter");
                g=Game(detail);
                g.Squad.RemoveAll(q=>q.Side==1 && q.Goalie);
                Check(g.ResolveShootout() && g.Forfeit && g.Score[0]==1 && g.Rules.Calls.Last().Side==1 &&
                    g.Events.Last().Contains("вратаря"),"no keeper");
                g=Game(detail);
                Check(!g.ResolveShootout(),"first");
                var first=g.Rules.Attempts.Last().Keeper;
                var other=g.Squad.Single(p=>p.Id!=first && p.Side==1 && p.Goalie);
                other.KeeperRating=99;
                Check(g.Choose321(1,3900,true,true).Id==first,"no tactical change");
                g.Squad.Single(p=>p.Id==first).Dismissed=true;
                Check(!g.ResolveShootout(),"second");
                int prev=g.Rules.Attempts.Count;
                g.ResolveShootout();
                Check(!g.Forfeit && g.Rules.Attempts.Skip(prev).All(a=>a.Keeper==other.Id) &&
                    g.Rules.Calls.Any(c=>c.Kind=="keeperSO"),"forced replacement");
                g.Exits88=new System.Collections.Generic.List<GoalieExit88>{new GoalieExit88{Id=other.Id,Second=3900}};
                Check(g.Choose321(1,3900,true,true)==null,"no injured or dismissed keeper");
                g=Game(detail);
                g.Squad.RemoveAll(p=>p.Side==1 && !p.Goalie);
                Check(!g.ResolveShootout() && g.ResolveShootout() && g.Forfeit && g.Score[0]==1,"opponent shooter");
            }
            Console.WriteLine("PASS ordinary, forced change, no keeper, no shooter (both sides), injured, no tactical rotation");
        }

        internal static void Detailed(Career career)
        {
            // Real detailed lineup and frames, prepared transition to a tied
            // shootout. Compare the next-attempt UI path with the fast loop.
            var g=career.OfficialLine88(career.Club,NhlRules82.Team("BOS"),new int[2],new Player[2],42201,1);
            g.Step(60,true);
            Check(g.Spatial && g.FrameCount>0,"detailed frames");
            g.Period=2;g.Elapsed=3600;g.OvertimeSeconds=300;g.MatchPoints=null;
            g.Score=new[]{4,4};g.Regulation=new[]{4,4};
            g.Shootout=true;g.Rules.First=0;
            g.Step(5,true);
            var keeper=g.Rules.Attempts.Last().Keeper;
            g.Squad.Single(p=>p.Id==keeper).Dismissed=true;
            var fast=Saves.ReadOfficial41(Saves.PackOfficial41(g));
            fast.Step(1200);
            for(int i=0;i<100 && g.Period<3;i++)g.Step(5,true);
            Check(!g.Forfeit && g.Period==3 && fast.Period==3 && fast.Score.SequenceEqual(g.Score) &&
                fast.MatchPoints.SequenceEqual(g.MatchPoints) && g.DecidingShooter==fast.DecidingShooter &&
                g.Rules.Calls.Count(c=>c.Kind=="keeperSO")==1 && PublicMatch321.From(g)?.Winner()==g.DecidingShooter &&
                g.Playback321==g.FrameCount+g.Rules.Attempts.Count(a=>a.Series),"detailed vs fast finish");
            Console.WriteLine("PASS detailed step / full finish and replay with replacement");
        }

        internal static void Legacy(Career c)
        {
            var g=c.MatchesOn(861).Single(m=>m.Home==56 && m.Visitors==67);
            Check(g.Forfeit && g.Rules.Attempts.Last().A==1 && g.Rules.Attempts.Last().B==2,"pre-attempt input");
            var previous=g.Rules.Attempts.Last(a=>a.Series && a.Side==0);
            Check(previous.Result=="присуждён гол" && g.Squad.Single(p=>p.Id==previous.Keeper).Dismissed,"legacy dismissal");
            // Discard only the terminal result on this in-memory diagnostic copy.
            int index=g.Rules.Attempts.Count;
            g.Forfeit=false;g.Score=(int[])g.Regulation.Clone();
            g.ResolveShootout();
            var next=g.Rules.Attempts[index];
            Check(!g.Forfeit && next.Side==0 && next.Keeper!=previous.Keeper &&
                g.EligibleShootout82(g.Squad.Single(p=>p.Id==next.Keeper),3900),"legacy continuation");
            Console.WriteLine("PASS historical 1:2 → legal home attempt with alternate keeper");
        }

        internal static void Replay(Career c,bool old)
        {
            var g=c.MatchesOn(861).Single(m=>m.Home==56 && m.Visitors==67);
            var shots=g.Rules.Attempts.Where(a=>a.Series).ToArray();
            Check(g.Shootout && g.Period==3 && !g.Spatial && g.OvertimeSeconds==300 &&
                g.Regulation.SequenceEqual(new[]{4,4}),"N2 65:00");
            if(old)
            {
                Check(g.Forfeit && shots.Length==5 && shots.Last().A==1 && shots.Last().B==2,"legacy N2 event");
                Console.WriteLine("PASS baseline N2 4:5 flagged");
                return;
            }
            Check(!g.Forfeit && g.Score.Sum()==9 && Math.Abs(g.Score[0]-g.Score[1])==1,"N2 result");
            var exit=shots.Single(a=>a.Result=="третий ранний выход");
            int i=Array.IndexOf(shots,exit);
            var sub=shots[i+1];
            Check(i==3 && shots.Skip(1).Take(3).All(a=>a.Voided && a.Keeper==exit.Keeper) &&
                g.Squad.Single(p=>p.Id==exit.Keeper).Dismissed && exit.Shooter==sub.Shooter &&
                sub.Keeper!=exit.Keeper && sub.Round==exit.Round && sub.Goal && sub.A==1 && sub.B==1,"N2 retake");
            var next=shots[i+3];
            Check(shots[i+2].Side==1 && shots[i+2].A==1 && shots[i+2].B==2 &&
                next.Side==0 && next.Keeper==sub.Keeper && shots.Skip(i+1).All(a=>a.Keeper!=exit.Keeper) &&
                g.EligibleShootout82(g.Squad.Single(p=>p.Id==sub.Keeper),3900),"N2 1:2 home attempt");
            int winner=g.Score[0]>g.Score[1]?0:1;
            var decision=shots.Single(a=>a.Deciding);
            Check(decision.Side==winner && decision.Shooter==g.DecidingShooter &&
                g.Squad.Single(p=>p.WinningShootout).Id==decision.Shooter &&
                g.MatchPoints[winner]==2 && g.MatchPoints[1-winner]==1 &&
                g.Rules.Calls.Count(x=>x.Kind=="keeperSO")==1 && g.Rules.Calls.Count(x=>x.Kind=="serveSO")==1 &&
                g.Events.Any(x=>x.Contains("Решающий буллит")) && !g.Events.Any(x=>x.Contains("Технический результат")),"protocol");
            foreach(int s in new[]{0,1})
            {
                var own=g.Squad.Where(p=>p.Side==s).ToArray();
                var opp=g.Squad.Where(p=>p.Side!=s && p.Goalie).ToArray();
                Check(own.Sum(p=>p.Goals)==4 && opp.Sum(p=>p.Against)+g.EmptyNetGoals[s]==4 &&
                    own.Sum(p=>p.Shots)==4+opp.Sum(p=>p.Saves),"shootout excluded from player totals");
                int t=g.TeamAt(s);
                var row=c.NhlStandings82().Single(r=>r.Club==t);
                var games=c.SeasonMatches(c.SeasonYear).Where(m=>m.Stage==1 && (m.Home==t || m.Visitors==t)).ToArray();
                Check(row.Played==games.Length && row.Points==games.Sum(m=>m.MatchPoints[m.Home==t?0:1]) &&
                    row.For==games.Sum(m=>m.Score[m.Home==t?0:1]),"standing");
            }
            var restored=Saves.ReadOfficial41(Saves.PackOfficial41(g));
            Check(restored.DecidingShooter==g.DecidingShooter && restored.Score.SequenceEqual(g.Score) &&
                restored.Events.SequenceEqual(g.Events) && restored.Rules.Attempts.Select(a=>a.Keeper)
                .SequenceEqual(g.Rules.Attempts.Select(a=>a.Keeper)),"HS41");
            Console.WriteLine("PASS N2 1:2 → {0}:{1}, match {2}:{3}, {4} attempts incl repeats, standings, stats, HS41",
                shots.Last().A,shots.Last().B,g.Score[0],g.Score[1],shots.Length);
        }
    }
}
