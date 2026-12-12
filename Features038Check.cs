using System;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check038(){
            var match=new PeriodGame{Seed=301};
            match.BenchSkill[0]=85;
            match.Flexibility[0]=75;
            match.Systems[0]=2;
            int early=match.PullWindow(0,1);
            Expect(match.PullWindow(0,2)>early && match.PullWindow(0,3)==0,"038 deficit window");
            var strong=new MatchPlayer{AttackSkill=80,PassSkill=65,Strength=95,Skating=75,Release=80,PuckControl=65};
            var passer=new MatchPlayer{AttackSkill=80,PassSkill=95,Strength=65,Skating=75,Release=80,PuckControl=95};
            Expect(match.TacticalChoice(0,strong)>match.TacticalChoice(0,passer),"038 net front");
            match.Systems[0]=0;
            Expect(match.TacticalChoice(0,strong)<match.TacticalChoice(0,passer),"038 possession");
            match.Systems[0]=3;
            Expect(early-match.PullWindow(0,1)==30,"038 tactics");
            int changed=0;
            for(int seed=1;seed<=200;seed++){
                match.Seed=seed;
                match.BenchSkill[0]=60;
                int first=match.PullWindow(0,2);
                Expect(first==match.PullWindow(0,2),"038 repeatable decision");
                match.BenchSkill[0]=95;
                if(first!=match.PullWindow(0,2))changed++;
            }
            Expect(changed>160,"038 coach judgement");
            var c=Career.New(0);
            var p=c.Players.First(a=>a.Team==c.Club);
            int n=p.Attributes[0];
            p.Attributes[0]=n+1;
            Expect(c.Progress(p).Change(0)==1,"038 frozen skills");
            Expect(c.ClubProgress().Count()==c.Players.Count(a=>a.Team==c.Club),"038 own roster");
            foreach(int team in Hockey.Teams.Where(a=>a!=c.Club)){
                Expect(int.Parse(c.MarketDirectorGrade(team))>0 && int.Parse(c.MarketScoutGrade(team,"Вратарь"))>0,"038 staff coverage");
            }
            Console.WriteLine("0.38: coach decisions changed in "+changed+"/200 paired scenarios.");
        }
    }
}
