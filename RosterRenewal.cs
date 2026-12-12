using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        void RenewRosters()
        {
            foreach(var p in Players.Where(p=>!p.Retired).ToArray()){
                int age=p.AgeIn(SeasonYear);
                if(age<35)continue;
                double risk=.06*(age-35)-.007*(p.NaturalFitness-72)-.012*(p.Overall-76)+.025*p.RecoveryLoss;
                var rng=new Random(unchecked(BargainingSeed+SeasonYear*457+StringSeed(p.Id)));
                if(age<46 && rng.NextDouble()>=Math.Max(0,Math.Min(.92,risk)))continue;
                // Keep a playable core until a real replacement pool exists.
                if(p.Team>=0){
                    int floor=p.Position=="Вратарь"?2:p.Position=="Защитник"?6:12;
                    if(Players.Count(x=>x.Team==p.Team && !x.Retired && x.Position==p.Position)<=floor)continue;
                }
                EndPlayerCommitments(p);p.Retired=true;p.Team=-1;p.Signed=false;p.Years=0;
                AgentOffers.RemoveAll(o=>o.PlayerId==p.Id);Talks.RemoveAll(o=>o.PlayerId==p.Id);
                Watchlist.Remove(p.Id);
                Log(p.Name+" завершил игровую карьеру.");
            }
            PrepareStyles();
        }
        static int StringSeed(string text)
        {
            int hash=17;
            unchecked{foreach(char c in text)hash=hash*31+c;}
            return hash;
        }
    }
}
