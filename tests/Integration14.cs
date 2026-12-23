using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // K2, 26 September. Keep an independent control in which the club
        // belongs to a manager. Exercise only the registrar on this copy.
        void FloorControl14(int t)
        {
            int y=CapYear82;
            var v=Count82(t,y);
            long Gain(Player p)=>Rate82(p,y).Net-Rate82(p,y).Charge(true);
            long best=Subs82(t).Where(Ready88).Select(Gain).OrderByDescending(x=>x).Take(23-v.Active).Sum();
            Verify14(!Managed(t) && Main82(t).Count()+Subs82(t).Count()==50 && v.Active==21 &&
                v.Floor==75650000 && best==2000000 && Subs82(t).Max(Gain)<=Main82(t).Min(Gain) &&
                NhlRules82.Lower(y)-v.Floor-best==6250000,"CGY cannot reach floor internally");
            Club=t;
            DelegateDepth=true;
            for(int i=0;i<2;i++){Day++;FinanceDay82();}
            Verify14(Date==NhlRules82.Filing(y) && CheckRegistration82(t)!=null &&
                Count82(t,y).Floor==v.Floor && LocalCap82("register",null)!=null,
                "lineup assistance must not trade or bypass the floor");
            Console.WriteLine("CONTROL CGY managed refusal, deficit 8250000, recalls 2000000, remaining 6250000");
        }

        void FloorResult14(int t,Career before)
        {
            int y=CapYear82;
            Player[] Contracts(Career c,int team)=>c.Main82(team).Concat(c.Subs82(team)).ToArray();
            var was=Contracts(before,t);
            var now=Contracts(this,t);
            var left=was.Single(p=>!now.Any(q=>q.Id==p.Id));
            var joined=now.Single(p=>!was.Any(q=>q.Id==p.Id));
            var other=before.Players.Single(p=>p.Id==joined.Id);
            int peer=other.Team;
            Verify14(!before.Managed(peer) && !before.Managed(t) && left.Position==joined.Position &&
                Players.Single(p=>p.Id==left.Id).Team==peer && before.CanSwap82(left,other)==null &&
                before.SwapGain82(left,other)>=.35 && before.SwapGain82(other,left)>=.35,
                "voluntary AI exchange, both approvals");
            foreach(var p in new[]{left,other})
            {
                var current=Players.Single(q=>q.Id==p.Id);
                var a=before.Rate82(p,y);
                var b=Rate82(current,y);
                Verify14(a.Net==b.Net && a.Due==b.Due && p.ContractEnd41==current.ContractEnd41 &&
                    p.Wage==current.Wage && current.ClubEntryDay==Day-1,"unchanged traded contract");
            }
            Verify14(now.Length==50 && Count82(t,y).Floor==84650000 && Count82(peer,y).Floor>=NhlRules82.Lower(y) &&
                Nhl82.Teams.All(x=>CheckRegistration82(x)==null && Book82(x).Filed==y),"all 32 filed");
            Validate65();
            Console.WriteLine("PASS CGY 50 contracts, same-position trade, floor {0}/{1}, partner {2} floor {3}, all 32 filed",
                Count82(t,y).Floor,NhlRules82.Lower(y),peer,Count82(peer,y).Floor);
        }
    }
}
