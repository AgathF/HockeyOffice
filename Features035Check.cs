using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static PeriodGame Fixture035(int day){
            return new PeriodGame{Day=day,Home=0,Away=20,Period=3,Stage=1,Score=new[]{2,1}};
        }
        static void Check035(){
            Expect(Career.Awards.All(r=>r.Length==4&&r[2].Length>0&&!r[2].Contains("·")),"plain achievement conditions");
            var c=Career.New(0);
            Expect(!c.Badges.Earned.Any(),"starting budget does not earn an achievement");
            c.Cash[0]=500;c.Day=29;c.CheckSeasonAwards();
            Expect(!c.Badges.Earned.Contains(40),"not the end of the month");
            c.Day=30;c.Accounts[0].Debt=1;c.CheckSeasonAwards();
            Expect(!c.Badges.Earned.Contains(40),"outstanding debt");
            c.Accounts[0].Debt=0;c.CheckSeasonAwards();
            Expect(c.Badges.Earned.Contains(40),"month end with 500 million");
            c=Career.New(0);
            var game=Fixture035(1);game.Shootout=true;game.OvertimeSeconds=300;game.Score=new[]{7,6};
            c.PlayedForAwards(game);
            Expect(c.Badges.Earned.Contains(8)&&!c.Badges.Earned.Contains(6),"shootout winner is not a seventh goal");
            game=Fixture035(2);game.Forfeit=true;c.PlayedForAwards(game);
            game=Fixture035(3);game.Stage=0;c.PlayedForAwards(game);
            game=Fixture035(4);game.Period=2;c.PlayedForAwards(game);
            game=Fixture035(5);game.Home=1;c.PlayedForAwards(game);
            Expect(c.Badges.Won==1&&c.Badges.LastGame==1,"only completed official games of our club");
            game=Fixture035(6);game.ShortGoals[0]=1;
            game.BoxVisits.Add(new PenaltyVisit{Side=0,Player="a",Start=10,Released=130});
            game.BoxVisits.Add(new PenaltyVisit{Side=0,Player="b",Start=130,Released=250});
            c.PlayedForAwards(game);
            Expect(!c.Badges.Earned.Contains(59)&&!c.Badges.Earned.Contains(62),"adjacent penalties and no power play");
            game.Day=7;game.PowerSeconds[0]=90;game.PowerGoals[0]=1;game.BoxVisits[1].Start=125;
            c.PlayedForAwards(game);
            Expect(!c.Badges.Earned.Contains(59)&&!c.Badges.Earned.Contains(62),"short overlap and scored on power play");
            var shortHanded=Career.New(0);
            game.BoxVisits[1].Start=70;
            game.BoxVisits.Add(new PenaltyVisit{Side=1,Player="c",Start=60,Released=140});
            shortHanded.PlayedForAwards(game);
            Expect(!shortHanded.Badges.Earned.Contains(59),"three against four");
            game.Day++;game.BoxVisits.RemoveAt(2);
            game.ShotLog.Add(new LocatedShot{Goal=true,Side=1,Second=130});
            shortHanded.PlayedForAwards(game);
            Expect(!shortHanded.Badges.Earned.Contains(59),"goal on last second of penalty");
            game.Day++;game.ShotLog.Clear();shortHanded.PlayedForAwards(game);
            Expect(shortHanded.Badges.Earned.Contains(59),"one full minute three against five");
            game=Fixture035(8);game.OvertimeSeconds=65;
            game.Squad.Add(new MatchPlayer{Id="f",Goals=2,Shots=2});
            game.ShotLog.Add(new LocatedShot{Goal=true,Side=1,Second=200});
            game.ShotLog.Add(new LocatedShot{Goal=true,Shooter="f",Second=3540,AfterPass=true});
            game.ShotLog.Add(new LocatedShot{Goal=true,Shooter="f",Second=3665});
            c.PlayedForAwards(game);
            Expect(!new[]{7,68,70}.Intersect(c.Badges.Earned).Any(),"OT minute, assisted shot, 59:00 boundary");
            game.Day=9;game.ShotLog[1].Side=1;game.ShotLog[0].Side=0;game.ShotLog[1].Second=3595;
            c.PlayedForAwards(game);
            Expect(!c.Badges.Earned.Contains(70),"opponent equalizer");
            game=Fixture035(10);game.Stage=2;game.OvertimeSeconds=1200;
            c.PlayedForAwards(game);Expect(!c.Badges.Earned.Contains(71),"last second of first overtime");
            game=Fixture035(11);game.Score=new[]{7,1};
            for(int i=1;i<=7;i++)game.ShotLog.Add(new LocatedShot{Goal=true,Zone=i==7?2:0,Second=i*200});
            c.PlayedForAwards(game);
            Expect(!c.Badges.Earned.Contains(66)&&!c.Badges.Earned.Contains(69),"seventh from slot, no building");
            c=ClubWithCapRoom();
            var prospects=c.ProspectClass().OrderBy(x=>x.Overall).ToArray();
            c.PickRookie(prospects.Last().Id);
            Expect(c.DraftYear==2026&&!c.Badges.Earned.Contains(75),"ordinary draft pick");
            var players=c.Players.Where(x=>x.Team==0).Take(3).ToArray();
            foreach(var p in players)c.Acquisition(p,32);
            Expect(!c.Badges.Earned.Contains(38),"three purchases are not three transaction types");
            c.Accounts[0].Journal.Add(new ClubEntry{Day=10,Investment=1000000});
            c.PlayedForAwards(Fixture035(12));c.PlayedForAwards(Fixture035(18));
            Expect(!c.Badges.Earned.Contains(69),"eighth day falls outside construction week");
            c.Acquisition(players[0],33,5);
            var file=Path.GetTempFileName();
            try{
                Saves.Write(c,file);c=Saves.Read(file);
                var away=new PeriodGame{Home=20,Away=0,Day=19,Stage=1,Period=3,Score=new[]{0,1},
                    Squad={new MatchPlayer{Id=players[1].Id,Side=1,Goals=1}}};
                c.PlayedForAwards(away);
                Expect(!c.Badges.Earned.Contains(72)&&!c.Badges.Earned.Contains(3),"wrong scorer and no comeback");
                away.Day=20;away.Squad[0].Id=players[0].Id;c.PlayedForAwards(away);
                Expect(c.Badges.Earned.Contains(72)&&c.Badges.DealTypes.Count==2,"signing survives save/load");
                c.SeasonYear++;c.TrackOffice();
                Expect(c.Badges.Won==0&&c.Badges.DealTypes.Count==0&&c.Badges.HomeWinDays.Count==0&&
                    c.Badges.BonusSignings.Count==0&&c.Badges.Earned.Contains(72),"reset seasonal progress only");
            }finally{File.Delete(file);}
            Console.WriteLine("0.35: conditions, exclusions, goal timing, penalties, signings, draft and save/load passed.");
        }
    }
}
