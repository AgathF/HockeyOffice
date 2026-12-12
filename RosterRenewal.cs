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
                if(p.Team>=0){
                    int team=p.Team;
                    if(Players.Count(x=>x.Team==team&&!x.Retired&&x.Position==p.Position)<=RoleSlots(p.Position)){
                        var next=Farm.Where(x=>x.Team==team&&x.Position==p.Position&&x.WaiverUntil==0&&x.ReturnDay<=Day)
                            .OrderByDescending(x=>x.Overall).FirstOrDefault();
                        if(next!=null){
                            RetirePro(p);Recall(next);continue;
                        }
                    }
                }
                RetirePro(p);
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
