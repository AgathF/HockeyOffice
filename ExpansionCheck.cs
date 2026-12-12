using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckExpansion()
        {
            var c=Career.New(3);
            var market=c.Players.Where(p=>p.Team!=3);
            foreach(string query in new[]{"Голдобин","голдоб","Голдоьин","Голдбоин","Галдобен","Голдобин Николай","  голДоБин  николай  "})
                Expect(MarketSearch.Filter(market,query).First().Id=="goldobin","market "+query);
            Expect(!MarketSearch.Filter(market,"несуществующий").Any(),"empty result");
            Expect(MarketSearch.Filter(market,"Семин").First().Id=="semin","accented surname");
            foreach(int home in Hockey.Teams){
                var squad=c.Players.Where(p=>p.Team==home).ToList();
                Expect(squad.All(p=>p.Jersey>0 && p.InjuryRisk>0) && squad.Select(p=>p.Jersey).Distinct().Count()==squad.Count,"club jerseys");
                foreach(int away in Hockey.Teams.Where(t=>t!=home)){
                    var game=c.CreateMatch(home,away,new[]{c.SystemFor(home),c.SystemFor(away)},new Player[2],true,1234);
                    for(int side=0;side<2;side++){
                        var ice=IcePanel.OnIce(game,side);
                        Expect(ice.Length==6 && ice.Count(p=>p.Defender)==2 && ice.Count(p=>p.Goalie)==1,"opening shift");
                        Expect(ice.All(p=>c.Players.Single(x=>x.Id==p.Id).Team==game.TeamAt(side)),"correct club");
                    }
                    game.Step(60);
                    Expect(game.AwayIceIds.SequenceEqual(IcePanel.OnIce(game,1).Select(p=>p.Id)),"live identities");
                }
            }
            var keeper=c.DepthChart("Вратарь").First();
            keeper.ReturnDay=3;
            var styles=new[]{c.SystemFor(3),c.SystemFor(2)};
            var m=c.CreateMatch(3,2,styles,new[]{keeper,null},true,91);
            Expect(m.Squad.All(p=>p.Id!=keeper.Id) && c.Profile(3,styles[0],keeper).Starter!=keeper.Name,"injured keeper excluded");
            c.PlaySlice(m,70);
            var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(c,file);c=Saves.Read(file);m=c.Games.Single();
                Expect(m.Home==3 && m.Visitors==2 && m.ClockSeconds==70 && c.Players.Count==LeagueData.ReadRows("LeaguePlayers.csv").Select(r=>ForeignQuota.Key(new Player{Id=r[0]})).Distinct().Count()+AgentData.Rows.Count(r=>r.Value[13]=="0"),"four clubs survive reload");
                c.Advance();c.Advance();c.Advance();
                Expect(c.DepthChart("Вратарь").Any(p=>p.Id==keeper.Id),"return date");
            }finally{if(File.Exists(file))File.Delete(file);}
            // Exercise the post-game doctor, playoff-independent calendar and save migration path.
            var medical=Career.New(2);
            PeriodGame played;
            int seed=0;
            do{
                medical=Career.New(2);
                played=medical.CreateMatch(2,3,new[]{3,2},new Player[2],true,seed++);
                while(played.Period<3)medical.PlayPeriod(played);
            }while(medical.Injuries.Count==0 && seed<100);
            var first=medical.Injuries.First();
            var unavailable=medical.Players.Single(p=>p.Id==first.PlayerId);
            Expect(played.Squad.Any(p=>p.Id==unavailable.Id && p.IceSeconds>0),"only dressed players get hurt");
            int records=medical.Injuries.Count;
            Expect(!medical.PlayPeriod(played) && medical.Injuries.Count==records,"no duplicate injury");
            try{
                Saves.Write(medical,file);medical=Saves.Read(file);medical.Advance();
                unavailable=medical.Players.Single(p=>p.Id==first.PlayerId);
                var following=medical.CreateMatch(2,3,new[]{3,2},new Player[2],true,15);
                Expect(following.Squad.All(p=>p.Id!=unavailable.Id),"medical exclusion after reload");
                while(medical.Day<first.ReturnDay)medical.Advance();
                Expect(unavailable.ReturnDay==medical.Day && !medical.MissedWithInjury(unavailable,medical.Day),"medical clearance");
            }finally{if(File.Exists(file))File.Delete(file);}
            // Reproducible sample of the medical review using the same full match sheet.
            int cases=0,longCases=0;
            var trial=Career.New(0);
            var template=trial.CreateMatch(0,1,new[]{0,1},new Player[2],true,0);
            while(template.Period<3)template.NextPeriod();
            var rng=new Random(1462);
            for(int i=0;i<2000;i++)
                foreach(var sk in template.Squad.Where(p=>p.IceSeconds>0)){
                    var p=trial.Players.Find(x=>x.Id==sk.Id);
                    var injury=Health.Draw(rng,sk,p.InjuryRisk,0);
                    if(injury==null)continue;
                    cases++;if(injury.ReturnDay-1>21)longCases++;
                }
            Expect(cases>320 && cases<600 && longCases>cases*.15 && longCases<cases*.36,"injury frequency and severity");
            Console.WriteLine("Medical sample with fixed ice time: {0} absences in 2000 matches, {1} over 21 days",cases,longCases);
        }
    }
}
