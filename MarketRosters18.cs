using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        sealed class Option18
        {
            internal LeagueBid24 Bid;
            internal double Score;
        }

        bool Busy18(Player p)=>Reserved85(p.Id) || RightsPending85(p.Id) ||
            AgentOffers.Any(o=>o.PlayerId==p.Id) || InternationalBids85.Any(b=>b.Player==p.Id && b.Until>=Day);

        bool Open18(Player p)=>p.Team>=0 && !Nhl82.Is(p.Team) && !Managed(p.Team) &&
            !Suspended16(p.Team) && p.AgeIn(SeasonYear)>=18 && p.ReturnDay<=Day && !p.InSystem && Block73(p,p.Team)==null &&
            !Busy18(p) && Ad87(p)==null;

        // Test the post-deal rosters rather than rejecting a sale before seeing
        // the return. Re-evaluate the exact same terms on the registration day.
        string Terms18(LeagueBid24 b)
        {
            int due=b.Registration18;
            if(!WindowG41(Fixture.Start.AddDays(due)) || !Window73(b.Buyer,b.Seller))
                return "Окно закроется до регистрации.";
            foreach(var leg in b.All)
            {
                var player=leg.Resolve(this);
                if(!Open18(player) || player.LastFarmGame==due || player.AppearanceDays.Contains(due))
                    return "Игрок занят, недоступен или уже сыграл.";
                if(leg.Years<1 || leg.Years>4 || leg.Wage<1 || leg.Wage>250 || leg.Role<0 || leg.Role>2)
                    return "Недопустимые условия договора.";
            }
            foreach(int t in new[]{b.Buyer,b.Seller})
            {
                var given=(t==b.Buyer?b.Give:b.Take).Select(l=>l.Resolve(this)).ToArray();
                var terms=t==b.Buyer?b.Take:b.Give;
                var incoming=terms.Select(l=>l.Resolve(this)).ToArray();
                var roster=Roster18(t).Where(p=>!p.Relief && !p.JuniorRights).ToArray();
                var after=roster.Except(given).Concat(incoming).ToArray();
                if(after.Select(ForeignQuota.Key).Distinct().Count()!=after.Length)return "Дублирование игрока.";
                int next=Fixtures7(t,SeasonYear).Where(f=>f.Day>=due && (f.Home==t || f.Away==t))
                    .Select(f=>f.Day).DefaultIfEmpty(due).Min();
                bool needed=false;
                foreach(int day in new[]{due,next}.Distinct())
                {
                    var current=OnDate18(t,roster,day);
                    var ready=OnDate18(t,after,day);
                    if(incoming.Any(p=>!ready.Contains(p)))return "Встречный игрок не попадёт в заявку.";
                    foreach(string role in FarmRoles)
                    {
                        int n=ready.Count(p=>p.Position==role);
                        int before=current.Count(p=>p.Position==role);
                        if(before<MinimumSide15(role) && n>before)needed=true;
                        if(n<Math.Min(MinimumSide15(role),current.Count(p=>p.Position==role)))
                            return "После сделки не хватает игроков · "+role;
                    }
                    if(t==b.Buyer && Keeper42(incoming[0]) && ready.Count(Keeper42)<2)
                        return "Обмен не восстановит пару.";
                    if(given.Any(Keeper42) && !incoming.Any(Keeper42) && ready.Count(Keeper42)<3 &&
                        !Backups18(t,day).Any())return "Продавец теряет страхующего вратаря.";
                }
                if(!Lower7(t) && after.Count(p=>p.ReturnDay<=due && p.AgeIn(SeasonYear)>21)>25 &&
                    after.Length>roster.Length)return "Нет места в основной команде.";
                if(LowerSoon18(t) && after.Count(p=>LowerKeeper18(t,p))<Math.Min(2,roster.Count(p=>LowerKeeper18(t,p))))
                    return "Потеря пары при переходе в ВХЛ.";
                string refusal=Protection42(t,given,incoming);
                if(refusal!=null)return refusal;
                int fee=t==b.Buyer?b.Fee:-b.Fee;
                if(fee>0 && Available14(t)<fee*Million41)return "Компенсация не обеспечена.";
                if(!PackageRoom18(t,b,given,terms,incoming,fee,needed))
                    return "Не покрыт платёжный календарь после регистрации.";
                if(terms.Length!=0){
                    var wages=terms.ToDictionary(l=>l.Id,l=>l.Wage);
                    long delta=Limits41(t,leaving:given,joining:incoming,agreed24:p=>wages[p.Id]).Payroll-AnnualWages(t);
                    if(delta>0 || fee>0){
                        var plan=Forecast41(t,delta,fee,given,incoming);
                        if(Accounts[t].Unpaid73>0 || Available14(t)<Math.Max(0,fee*Million41+Math.Max(0,delta)/12) ||
                            Headroom18(plan)<Math.Min(0,Headroom18(Forecast41(t))))return "Не покрыты оклады и обязательства.";
                    }
                }
            }
            if(Loop18(b,false,false) && !new[]{b.Buyer,b.Seller}.Any(t=>{
                var now=OnDate18(t,Roster18(t).Where(p=>!p.Relief),due);
                var added=t==b.Buyer?b.Take:b.Give;
                var lost=t==b.Buyer?b.Give:b.Take;
                return FarmRoles.Any(r=>now.Count(p=>p.Position==r)<MinimumSide15(r) &&
                    added.Count(l=>l.Resolve(this).Position==r)>lost.Count(l=>now.Contains(l.Resolve(this)) && l.Resolve(this).Position==r));
            }))return "Повтор пакета без изменения потребности.";
            return null;
        }

        Leg24 Leg18(Player p,int dest,int years)
        {
            int role=CredibleRole42(p,dest,MarketRating36(dest,p));
            int ask=Wage73(p,dest,years,role);
            // Do not assume a player will abandon his remaining guarantee.
            int guarantee=(p.Wage*Math.Max(1,p.ContractEnd41-FinanceYear41)+years-1)/years;
            return new Leg24{Id=p.Id,Role=role,Years=years,Wage=Math.Max(ask,guarantee)};
        }

        LeagueBid24 Draft18(int t,Player[] take,Player[] give,bool reduce)
        {
            int seller=take[0].Team;
            int years=reduce?Math.Min(2,Math.Max(1,give[0].ContractEnd41-FinanceYear41)):2;
            var b=new LeagueBid24 {Buyer=t,Seller=seller,Approved=true,Registration18=Day+1,Until=Day+1,
                Take=take.Select(p=>Leg18(p,t,years)).ToArray(),
                Give=give.Select(p=>Leg18(p,seller,reduce?3:2)).ToArray()};
            b.Fee=LeaguePrice42(b);
            return b;
        }

        double Form18(Player p)
        {
            var v=marketStats19?[p.Id]??VhlStats.Where(s=>s.Id==p.Id && s.Year==SeasonYear).ToArray();
            int shots=v.Sum(s=>s.Shots),games=v.Sum(s=>s.Games);
            double form=Keeper42(p)?80*(.09*shots-v.Sum(s=>s.Against))/(shots+300):
                6*(v.Sum(s=>s.Goals+s.Assists)-games*(p.Position=="Защитник"?.22:.43))/(games+24.0);
            return Math.Max(-3,Math.Min(3,form));
        }

        // A package must improve the buyer's actual unit or remedy a vacancy.
        // Price the return at the selling club independently via LeaguePrice42.
        double Merit18(int t,LeagueBid24 b,Player[] own,bool shortage,bool reduce)
        {
            var give=b.Give.Select(l=>l.Resolve(this)).ToArray();
            var take=b.Take.Select(l=>l.Resolve(this)).ToArray();
            var plan=Plan419(t);
            double result=0;
            foreach(string role in give.Concat(take).Select(p=>p.Position).Distinct())
            {
                var old=own.Where(p=>p.Position==role).ToArray();
                var after=old.Except(give).Concat(take.Where(p=>p.Position==role)).ToArray();
                int need=role==Net88?3:RoleSlots(role);
                double Skill(Player p)=>p.Team==t?Estimate9(t,p):MarketRating36(t,p)+
                    Math.Min(1.5,Math.Max(-1.5,(EstimatedFit(p,t,ClubStyle(t))-MarketRating36(t,p))*.12));
                double Value(Player[] unit)=>unit.Select(Skill).OrderByDescending(x=>x).Take(need)
                    .Select((v,i)=>(v-(Lower7(t)?63:68))*(i<RoleSlots(role)?1:.5)).Sum();
                result+=(Value(after)-Value(old))*(.65+plan.Win*.4);
                result+=(Math.Min(need,after.Length)-Math.Min(need,old.Length))*(shortage?13:5);
            }
            double youth(Player p)=>Math.Max(0,25-p.AgeIn(SeasonYear))*plan.Youth*.63;
            result+=take.Sum(youth)-give.Sum(youth);
            double cost=b.Take.Sum(l=>l.Wage*(1+.18*(l.Years-1)))-give.Sum(p=>p.Wage);
            result-=(Lower7(t)?.24:.13)*(cost+b.Fee*.55)*(1+plan.Budget*.2);
            if(reduce)result+=.45*(give[0].Wage-b.Take[0].Wage);
            if(shortage)result+=10;
            return result;
        }

        // A relegated club cannot buy its way out of an inherited excess.
        // Invite a bid for a skater instead. The other GM must actually upgrade
        // that position and retain a pair plus a usable organisational backup.
        LeagueBid24 ReliefTrade18(int seller,Player[] pool)
        {
            var skaters=pool.Where(p=>p.Team==seller && !Keeper42(p))
                .OrderByDescending(p=>p.Wage).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(5).ToArray();
            var choices=new List<Option18>();
            foreach(var group in pool.Where(p=>!Lower7(p.Team)).GroupBy(p=>p.Team))
            {
                int t=group.Key;
                if(LeagueBids24.Any(x=>x.Buyer==t) || Accounts[t].Unpaid73>0)continue;
                var roster=OnDate18(t,Roster18(t),Day+1);
                var keepers=roster.Where(Keeper42).ToArray();
                if(keepers.Length<3 || keepers.Length==3 && !Backups18(t,Day+1).Any())continue;
                var spare=group.Where(p=>Keeper42(p) && !CountsAt64(seller,p) && keepers.Contains(p))
                    .OrderBy(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                if(spare==null || keepers.Count(x=>Estimate9(t,x)>=Estimate9(t,spare) && x!=spare)<2)continue;
                foreach(var star in skaters.Where(p=>Eligible17(t,p)))
                {
                    var replacement=group.Where(x=>x.Position==star.Position)
                        .OrderBy(x=>Estimate9(t,x)).ThenBy(x=>x.Id,StringComparer.Ordinal).Take(3);
                    foreach(var q in replacement)
                    {
                        double quality=MarketRating36(t,star);
                        double upgrade=quality-Estimate9(t,q);
                        if(upgrade<=0 || roster.Count(p=>p.Position==star.Position && Estimate9(t,p)>=quality)>=RoleSlots(star.Position))continue;
                        var bid=Draft18(t,new[]{star},new[]{spare,q},false);
                        int savings=star.Wage-bid.Give.Sum(l=>l.Wage);
                        if(savings<=0 || bid.Fee*Million41>Available14(t))continue;
                        var plan=Plan419(t);
                        double value=upgrade*(.7+plan.Win)-.16*bid.Fee-.24*Math.Max(0,bid.Take[0].Wage-q.Wage-spare.Wage)
                            +plan.Youth*(q.AgeIn(SeasonYear)-star.AgeIn(SeasonYear));
                        if(value>0 && !Loop18(bid,false,false))
                            choices.Add(new Option18{Bid=bid,Score=value+.3*savings});
                    }
                }
            }
            return choices.OrderByDescending(x=>x.Score).ThenBy(x=>x.Bid.Key42,StringComparer.Ordinal)
                .Select(x=>x.Bid).FirstOrDefault(b=>ValidateLeague18(b,true)==null);
        }

        // Stable owner, direction, complete package and price. Only an actual
        // roster shortfall, changed terms or a new injury reopens an old route.
        bool Loop18(LeagueBid24 b,bool shortage,bool reduce)
        {
            if(shortage || reduce)return false;
            var ids=new HashSet<string>(b.All.Select(x=>x.Id));
            var d=Transactions41.FindLast(x=>(x.Kind=="переход" || x.Kind=="обмен") &&
                (x.Seller==b.Buyer && x.Buyer==b.Seller && b.Take.Any(l=>l.Id==x.Player) ||
                 x.Seller==b.Seller && x.Buyer==b.Buyer && b.Take.Any(l=>l.Id==x.Other)));
            if(d==null)return false;
            var legs=Transactions41.Where(x=>x.Day==d.Day && x.Kind==d.Kind &&
                (x.Seller==b.Buyer && x.Buyer==b.Seller || x.Seller==b.Seller && x.Buyer==b.Buyer)).ToArray();
            return ids.SetEquals(legs.SelectMany(x=>new[]{x.Player,x.Other}).Where(x=>!string.IsNullOrEmpty(x))) &&
                !Injuries.Any(i=>i.Day>d.Day && i.ReturnDay>Day && Players.Any(p=>p.Id==i.PlayerId && b.Has(p.Team))) &&
                b.All.All(l=>l.Resolve(this).ContractStartSeason<=KhlRules41.Year(Fixture.Start.AddDays(d.Day)));
        }

        // Depth and scarcity first. Include inexpensive and overlooked players
        // alongside the leaders, then try another legal bid after refusal.
        IEnumerable<Option18> Options18(int t,string pos,Player[] own,Player[] pool,bool shortage,bool reduce)
        {
            bool minor=Lower7(t);
            var active=Players.Where(x=>x.Team==t && Open18(x)).ToArray();
            var returns=active.Where(p=>p.Position==pos || own.Count(x=>x.Position==p.Position)>RoleSlots(p.Position))
                .Where(p=>!reduce || p.Position==pos && !own.Contains(p))
                .OrderBy(p=>own.Contains(p)).ThenBy(p=>p.Position!=pos)
                .ThenBy(p=>Estimate9(t,p)-.18*p.Wage).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            var group=pool.Where(p=>p.Position==pos && Lower7(p.Team)!=minor && Eligible17(t,p) &&
                !(Keeper42(p) && KeeperLimit64(t)==0 && CountsAt64(t,p)))
                .Select(p=>new{P=p,Value=MarketRating36(t,p)+.36*Math.Max(0,24-p.AgeIn(SeasonYear))-
                    (minor?.40:.22)*ExpectedCost419(p,t,FinanceYear41)+(ListedByAi62(p)?3:0)+
                    (p.AppearanceDays.Count(d=>d>Day-30)<5?1:0)+
                    .15*(EstimatedFit(p,t,ClubStyle(t))-MarketRating36(t,p))+
                    .25*Form18(p)-(LeagueBids24.Any(x=>x.Take.Any(l=>l.Id==p.Id))?4:0)})
                .OrderByDescending(x=>x.Value).ThenBy(x=>x.P.Id,StringComparer.Ordinal).ToArray();
            var shortlist=group.Take(shortage?10:4).Concat(group.OrderBy(x=>x.P.Wage).Take(shortage?6:2))
                .Select(x=>x.P).Distinct();
            if(reduce)shortlist=group.GroupBy(x=>x.P.Team).Select(g=>g.OrderBy(x=>x.P.Wage).First().P);
            foreach(var p in shortlist)
            {
                var target=new[]{p};
                IEnumerable<LeagueBid24> Bids()
                {
                    if(!reduce && !Thin73(p.Team,p,null))yield return Draft18(t,target,Array.Empty<Player>(),false);
                    var back=returns.Where(x=>CanRegister(p.Team,x,p) && CanRegister(t,p,x)).ToArray();
                    var same=back.Where(x=>x.Position==pos).Take(2);
                    var spare=back.Where(x=>x.Position!=pos).OrderByDescending(x=>RoleSlots(x.Position)-
                        Players.Count(q=>q.Team==p.Team && q.Position==x.Position && q.ReturnDay<=Day))
                        .ThenBy(x=>x.Wage).Take(2);
                    foreach(var q in same.Concat(spare)){
                        if(Keeper42(q) && own.Contains(q) && (own.Count(Keeper42)<2 ||
                            !Keeper42(p) && own.Count(Keeper42)<3))continue;
                        yield return Draft18(t,target,new[]{q},reduce);
                    }
                    if(reduce)yield break;
                    // A second useful skater can replace part of the transfer fee.
                    var extra=spare.FirstOrDefault();
                    var peer=same.FirstOrDefault();
                    if(extra==null || peer==null)yield break;
                    yield return Draft18(t,target,new[]{peer,extra},false);
                    var second=pool.Where(x=>x.Team==p.Team && x!=p && x.Position==extra.Position)
                        .OrderByDescending(x=>MarketRating36(t,x)-.22*x.Wage).ThenBy(x=>x.Id,StringComparer.Ordinal).FirstOrDefault();
                    if(second!=null)yield return Draft18(t,new[]{p,second},new[]{peer,extra},false);
                }
                foreach(var b in Bids())
                {
                    if(reduce && !ReducingSwap14(b.Single(this)) || b.Fee*Million41>Available14(t))continue;
                    double score=Merit18(t,b,own,shortage,reduce);
                    if(score<=0 && !shortage && !reduce || Loop18(b,shortage,reduce))continue;
                    yield return new Option18{Bid=b,Score=score};
                }
            }
        }

        bool Queue18(LeagueBid24 b)
        {
            if(b.Registration18!=Day+1 || b.Until!=Day+1 || LeagueBids24.Any(x=>x.Buyer==b.Buyer &&
                x.Take.Any(l=>b.Take.Any(k=>k.Id==l.Id))) || ValidateLeague18(b,true)!=null)return false;
            b.Id=b.Buyer.ToString("D2")+b.Seller.ToString("D2")+Day.ToString("D4")+"-AI18-"+b.Key42;
            LeagueBids24.Add(b);Changed62(b.Buyer);Changed62(b.Seller);
            Trace62(b.Buyer,"Предложение · "+b.Key42+" · "+b.Fee+" млн ₽ · регистрация "+DateOf(b.Registration18));
            return true;
        }

        bool Free18(int t,string pos,double best)
        {
            if(!RegistrationWindow42(t,Date.AddDays(2)) || AgentOffers.Any(o=>o.Club==t))return false;
            if(Fixtures7(t,SeasonYear).Any(f=>f.Day==Day+1 && (f.Home==t || f.Away==t)) &&
                !double.IsNegativeInfinity(best) && OnDate18(t,Roster18(t),Day+1).Count(p=>p.Position==pos)<MinimumSide15(pos))
                return false;
            var agents=Players.Where(p=>p.Team<0 && p.Position==pos && Ready88(p) && !p.InSystem &&
                !Cooling41(p) && CanRegister(t,p) && !InternationalBids85.Any(x=>x.Player==p.Id))
                .Select(p=>new{P=p,Ask=Quote(p,t,false,1,0,0).Ask})
                .OrderByDescending(x=>MarketRating36(t,x.P)-.32*x.Ask).ThenBy(x=>x.P.Id,StringComparer.Ordinal);
            foreach(var a in agents.Take(5)){
                if(a.Ask<1 || a.Ask>250 || a.Ask*Million41/12>Available14(t) ||
                    MarketRating36(t,a.P)-.32*a.Ask-(Lower7(t)?63:68)+12<best)continue;
                bool needed=OnDate18(t,Roster18(t),Day+2).Count(p=>p.Position==pos)<MinimumSide15(pos);
                if(!RosterRoom18(t,a.P,a.Ask,1,needed) || Headroom18(Forecast41(t,a.Ask*Million41))<0 || BidIssue41(a.P,t,a.Ask,1,0)!=null)continue;
                SubmitFreeAgentOffer(a.P,t,a.Ask,1,0,automatic:true);
                if(AgentOffers.Any(o=>o.Club==t && o.PlayerId==a.P.Id))return true;
            }
            return false;
        }
    }
}
