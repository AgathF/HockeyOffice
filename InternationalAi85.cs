using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Apply the G4.2 growth prior to the buyer's G3.6 view. Only the buyer's
        // completed report can supply a forecast. A draft estimate is not a report.
        internal double ExpectedGain85(Player p,int team,double rating)
        {
            var report=AiReport36(team,p);
            double prior=Measurements.Bound((87-rating)*.43,1,8);
            double youth=Measurements.Bound(((Keeper42(p)?28:26)-p.AgeIn(SeasonYear))/6.0,0,1);
            if(report?.Scan31==null || report.Scan31.FutureLow<=0)return Outlook8.Estimate(p,team,SeasonYear,youth*prior);
            var scan=report.Scan31;
            double mid=SportingFactors419.Mid(FutureTextV2(scan.FutureLow,scan.FutureWidth),rating+prior);
            double confidence=Math.Min(.96,ScoutConfidence(team,p)/100.0)/(1+AgePenaltyV2(report));
            return Outlook8.Estimate(p,team,SeasonYear,
                youth*Math.Min(14,Math.Max(0,mid-rating)*confidence+prior*(1-confidence)));
        }

        internal void InternationalAi85()
        {
            if(!HasNhl82 || Draft84==null)return;
            var day=Date.AddDays(2);
            if(!RegistrationWindow42(Nhl82.First,day))return;
            var teams=Playing16.Where(t=>!Managed(t) && (Day+17*t)%(59-Office62(t).Manager.Activity/4)==0 &&
                RegistrationWindow42(t,day) && !AgentOffers.Any(x=>x.Club==t) && !InternationalBids85.Any(x=>x.Buyer==t) &&
                Money(t)>0).ToArray();
            if(teams.Length==0)return;
            var pool=Players.Concat(Reserve82).Where(p=>!p.Retired && !p.Relief && !p.InSystem && p.ReturnDay<=Day &&
                !p.JuniorRights && p.AgeIn(SeasonYear)>=18).ToArray();
            HashSet<Player> membership=null;
            foreach(int t in teams)
            {
                var gm=Office62(t).Manager;
                if(membership==null)membership=new HashSet<Player>(pool);
                bool nhl=Nhl82.Is(t),lower=Lower7(t);
                var club=Players.Where(x=>x.Team==t && !x.Retired && !x.Relief).ToLookup(x=>x.Position);
                var reserve=nhl?Subs82(t).Where(p=>p.ReturnDay<=Day+14 && !Reserved85(p.Id)).ToLookup(q=>q.Position):null;
                double Value(Player p)
                {
                    int age=p.AgeIn(SeasonYear);
                    double rating=MarketRating36(t,p);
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
                    // Current payroll is private. Compare the same contract quote a manager can request.
                    bool rightsOnly=nhl && r?.Held==true && r.Owner!=t;
                    if(CheckNegotiation85(p,t,rightsOnly,membership)!=null)return double.NegativeInfinity;
                    double transition=0;
                    if(nhl && !rightsOnly && p.Team>=0)
                    {
                        bool vhl=Lower7(p.Team), own=r?.Held==true && r.Owner==t;
                        bool seen=AiReport36(t,p)?.Scan31!=null;
                        int seconds=(p.Progress33?.SecondsK??0)+(p.Progress33?.SecondsV??0);
                        // Lower-league minutes without a report carry more translation risk.
                        double risk=(vhl?2.6:.65)+(seen?0:vhl?1.8:.6);
                        if(seconds>=18000 || p.AppearanceDays.Count>=20)risk*=.72;
                        if(own)risk*=.65;
                        double now=rating-risk;
                        int blocked=reserve[p.Position].Count(q=>q.Overall>=now);
                        bool need=ready+reserve[p.Position].Count()<slots;
                        bool entry=Entry85(p,t);
                        double growth=age<=24?ExpectedGain85(p,t,rating):0;
                        bool path=age<=23 && (seen || own || seconds>=18000) &&
                            now+Math.Min(6,growth)>=floor-1 && blocked<2 && (entry || now>=floor-2);
                        if(!need && !path && now<floor-1 || vhl && now<floor-3 && !path)
                            return double.NegativeInfinity;
                        transition=risk+Math.Min(4,blocked*1.25)+(ready>=slots && !entry && now<floor?2:0);
                        if(need && now>=floor-2)transition-=Keeper42(p)?2:1;
                        if(ready<slots && !need)gap=2;
                    }
                    double cost=(rightsOnly?Price85(p,true):Rubles85(t,Ask85(p,t,2,1)))/(double)Math.Max(1,Rubles85(t,Cap73(t)));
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
                    return rating-floor+gap+time+future+expiry+home+(p.Team<0?1:0)-cost*(22+gm.Thrift*.12)-relocation-transition;
                }
                var list=pool.Where(p=>Outside85(p,t) && (p.Team<0 || p.Years<=1 || p.ListedUntil42>Day ||
                    p.AgeIn(SeasonYear)<=24 || Reserve82.Contains(p) || Refuses42(p)))
                    .Select(p=>new{p,score=Value(p)}).Where(x=>x.score>=5-gm.Risk*.04)
                    .OrderByDescending(x=>x.score).ThenBy(x=>x.p.Id,StringComparer.Ordinal).ToArray();
                var valid=new List<Move62>();
                var view=nhl || list.Length==0?null:SnapshotFor62(t);
                foreach(var pick in list)
                {
                    var p=pick.p;
                    if(!nhl && !Eligible17(t,p,true))continue;
                    var r=Draft84.Find(p.Id);
                    bool rights=nhl && r?.Held==true && r.Owner!=t;
                    if(CanNegotiate85(p,t,rights)!=null || rights && (gm.Youth<45 || r.End<=CapYear82+1))continue;
                    bool entry=Entry85(p,t);
                    int fee=Price85(p,rights);
                    int years=rights?0:entry?EntryYears84(r.Age(CapYear82)):p.AgeIn(SeasonYear)>=32?1:gm.Term>65?3:2;
                    int role=rights || entry?0:CredibleRole42(p,t,MarketRating36(t,p));
                    int wage=rights?0:Ask85(p,t,years,role);
                    // Leave resources for the rest of the lineup, even if an individual star is affordable.
                    if(wage>250 || wage>Cap73(t)*(.165-.0008*gm.Thrift+.00045*gm.Stars))continue;
                    double projection=ExpectedGain85(p,t,MarketRating36(t,p));
                    double net=pick.score+Math.Min(4,projection*gm.Youth/150.0)-
                        (wage*Million41+Cost85(t,fee))*(6+gm.Thrift*.1)/Math.Max(1L,Money(t));
                    if(net<6.5-gm.Activity*.035)continue;
                    if(!nhl)
                    {
                        if(!RoomForTerm18(view,p,wage,fee,years) || !Sustainable62(view,p,wage,years) ||
                            CanClose85(p,t,fee,wage,years,role,false,day)!=null)continue;
                        net+=SystemFit17(view,p)+.26*NeedFit62(view,p);
                        if(net<Math.Max(Stay62(view).Value,6.5-gm.Activity*.035))continue;
                        valid.Add(new Move62{Kind="международный",Add=p,Years=years,Wage=wage,Role=role,Fee=fee,Value=net,
                            Reason=p.Position+" · "+Hockey.Styles[ClubStyle(t)]});
                        if(valid.Count==8)break;
                        continue;
                    }
                    if(Submit85(p,t,fee,wage,years,role,rights).Ok)
                    {
                        Trace62(t,(rights?"права НХЛ":"международные переговоры")+" · "+p.Name);
                        break;
                    }
                }
                while(valid.Count>0)
                {
                    var choice=Pick17(t,valid,!view.Roster.Any(p=>Keeper42(p) && p.ReturnDay<=Day));
                    valid.Remove(choice);
                    if(Submit85(choice.Add,t,choice.Fee,choice.Wage,choice.Years,choice.Role,false).Ok)
                    {
                        Trace62(t,"международные переговоры · "+choice+" · альтернативы "+string.Join(" / ",valid.Take(3)));
                        break;
                    }
                    Declined17(t,choice.Add.Id);
                }
            }
        }
    }
}
