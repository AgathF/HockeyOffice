using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Stagger searches by the existing GM's activity. Randomness is a stable scouting
        // error, not another draw from the match engine or a player's hidden ceiling.
        internal void InternationalAi85()
        {
            if(!HasNhl82 || Draft84==null)return;
            var day=Date.AddDays(2);
            if(!RegistrationWindow42(Nhl82.First,day))return;
            var pool=Players.Concat(Reserve82).Where(p=>!p.Retired && !p.Relief && !p.InSystem && p.ReturnDay<=Day &&
                !p.JuniorRights && p.AgeIn(SeasonYear)>=18).ToArray();
            foreach(int t in Offices7.Where(x=>!Managed(x)))
            {
                var gm=Office62(t).Manager;
                if((Day+17*t)%(59-gm.Activity/4)!=0 || !RegistrationWindow42(t,day) ||
                    AgentOffers.Any(x=>x.Club==t) || InternationalBids85.Any(x=>x.Buyer==t) || Money(t)<=0)continue;
                bool nhl=Nhl82.Is(t),lower=Lower7(t);
                var club=Players.Where(x=>x.Team==t && !x.Retired && !x.Relief).ToLookup(x=>x.Position);
                int span=ScoutSpan84(t);
                double Value(Player p)
                {
                    int age=p.AgeIn(SeasonYear);
                    int rating=Estimate84(p,t,span);
                    var group=club[p.Position];
                    int slots=RoleSlots(p.Position);
                    int ready=group.Count(q=>q.ReturnDay<=Day);
                    double gap=ready<slots?8:ready==slots?3:-Math.Min(6,ready-slots);
                    int floor=group.OrderByDescending(x=>x.Overall).Take(slots).Select(x=>x.Overall).DefaultIfEmpty(lower?67:nhl?79:74).Min();
                    double time=group.Count(x=>x.Overall>rating)<slots?2:-2;
                    var r=Draft84.Find(p.Id);
                    double future=age<=24?(25-age)*(.22+gm.Youth/120.0):-.35*Math.Max(0,age-30);
                    double expiry=r?.Owner==t && r.Held && r.End<=CapYear82+1?6:0;
                    double home=!nhl && (p.NhlCountry82=="RUS" || p.NhlCountry82=="BLR" || p.LastMarket85==2)?3:0;
                    double cost=CurrentRubles85(p)/(double)Math.Max(1,Rubles85(t,Cap73(t)));
                    double relocation=0;
                    if(!nhl && p.Team>=0 && !Reserve82.Contains(p) && !Refuses42(p) && p.ListedUntil42<=Day)
                    {
                        int leader=group.Select(x=>x.Overall).DefaultIfEmpty(lower?67:74).Max();
                        relocation=(lower?8:3)+.85*Math.Max(0,26-age)+1.4*Math.Max(0,p.Years-1)+
                            Math.Max(0,rating-leader)*(1.6-.006*gm.Risk);
                    }
                    if(!nhl && Reserve82.Contains(p) && p.ListedUntil42<=Day && !Refuses42(p))
                    {
                        // Price the likelihood of an NHL call-up against the offer of immediate minutes.
                        double prospect=Math.Max(0,26-age)+.55*Math.Max(0,rating-74);
                        relocation+=(lower?1.95:.64)*prospect*(1.15-gm.Risk*.004);
                    }
                    if(!nhl && p.Team<0 && IsForeign(p))
                        relocation+=(lower?11:2)*Math.Max(0,1.0-Math.Max(0,Day-p.ClubEntryDay)/100.0);
                    return rating-floor+gap+time+future+expiry+home+(p.Team<0?1:0)-cost*(22+gm.Thrift*.12)-relocation;
                }
                var list=pool.Where(p=>Outside85(p,t) && (p.Team<0 || p.Years<=1 || p.ListedUntil42>Day ||
                    p.AgeIn(SeasonYear)<=24 || Reserve82.Contains(p) || Refuses42(p)))
                    .Select(p=>new{p,score=Value(p)}).Where(x=>x.score>=5-gm.Risk*.04)
                    .OrderByDescending(x=>x.score).ThenBy(x=>x.p.Id,StringComparer.Ordinal).Take(12);
                foreach(var pick in list)
                {
                    var p=pick.p;
                    var r=Draft84.Find(p.Id);
                    bool rights=nhl && r?.Held==true && r.Owner!=t;
                    if(CanNegotiate85(p,t,rights)!=null || rights && (gm.Youth<45 || r.End<=CapYear82+1))continue;
                    bool entry=Entry85(p,t);
                    int fee=Price85(p,rights);
                    int years=rights?0:entry?EntryYears84(r.Age(CapYear82)):p.AgeIn(SeasonYear)>=32?1:gm.Term>65?3:2;
                    int role=rights || entry?0:CredibleRole42(p,t);
                    int wage=rights?0:Ask85(p,t,years,role);
                    // Leave resources for the rest of the lineup, even if an individual star is affordable.
                    if(wage>250 || wage>Cap73(t)*(.165-.0008*gm.Thrift+.00045*gm.Stars))continue;
                    double projection=Observe41(p,t).ExpectedGain;
                    double net=pick.score+Math.Min(4,projection*gm.Youth/150.0)-
                        (wage*Million41+Cost85(t,fee))*(6+gm.Thrift*.1)/Math.Max(1L,Money(t));
                    if(net<6.5-gm.Activity*.035)continue;
                    if(Submit85(p,t,fee,wage,years,role,rights).Ok)
                    {
                        Trace62(t,(rights?"права НХЛ":"международные переговоры")+" · "+p.Name);
                        break;
                    }
                }
            }
        }
    }
}
