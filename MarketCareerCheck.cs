using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckCareerValues(){
            var game=Career.New(0);
            var p=game.Players.First(x=>x.Team==0 && x.Position=="Нападающий");
            int wage=game.MarketWage(p),contract=p.Wage;
            var bid=game.BuyingPrice(p,1);p.Overall+=3;
            Expect(game.MarketWage(p)==wage+6 && game.BuyingPrice(p,1).Value>bid.Value && p.Wage==contract,"growth updates quotes while contract is fixed");
            var player=new MatchPlayer{Id=p.Id,Side=0,Played=true,Goals=6};
            var sheet=new PeriodGame{Home=0,Away=1,Period=3,Squad=new List<MatchPlayer>{player}};
            game.Games.Add(sheet);
            int grown=game.MarketWage(p);Expect(grown==wage+6,"friendly excluded from reputation");
            game.Games.Add(new PeriodGame{Home=0,Away=1,Stage=2,Period=3,Squad=sheet.Squad});
            int successful=game.MarketWage(p);
            Expect(successful>grown,"career scoring affects quotes");
            game.Series.Add(new CupSeries{Stage=5,Home=0,Away=1,Winners=new List<int>{0,0,0,0}});
            int champion=game.MarketWage(p);Expect(champion>successful && game.MarketSummary(p).Contains("2027"),"champion premium earned from participation");
            game.OtherPayroll[1]=-500;game.Cash[1]=1000;p.Overall=99;p.Attributes=Enumerable.Repeat(99,6).ToArray();
            int buyer=game.Cash[1],seller=game.Cash[0];var sale=game.BuyingPrice(p,1);
            Expect(sale.Available,"firm offer when buyer has room");
            game.SellTo(p,1);game.SellTo(p,1);
            Expect(game.Cash[1]==buyer-sale.Value && game.Cash[0]==seller+sale.Value && p.Team==1 && p.Wage==contract && game.MarketSummary(p).Contains("2027"),"sale once and title travels with player");
            var cells=PositionStats.Keeper(23,22,1,1800);
            Expect(cells[3]==(100.0*22/23).ToString("F2") && cells[4]==2.0.ToString("F2"),"goalie rate per actual 30 minutes");
            Expect(PositionStats.Keeper(0,0,0,0)[3]=="—" && PositionStats.Keeper(0,0,0,0)[4]=="—","empty denominators");
            var shoot=new PeriodGame();
            shoot.Squad.Add(new MatchPlayer{Id="a",Name="А"});shoot.Squad.Add(new MatchPlayer{Id="b",Name="Б"});
            shoot.Events.Add("01:00   1:0   СКА · А");shoot.Events.Add("Решающий буллит · А");
            shoot.ShotLog.Add(new LocatedShot{Second=30,Shooter="a",Keeper="b",Zone=3,Chance=.25});
            var timeline=shoot.Moments().ToArray();
            Expect(timeline.Length==3 && timeline[0].Contains("Опасный бросок") && timeline[1].Contains("1:0") && timeline[2].StartsWith("Решающий буллит"),"chronological key moments");
        }
    }
}
