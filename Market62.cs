using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Move62
    {
        internal Player Add, Give;
        internal Move62 NextV2;
        internal string Kind, Reason;
        internal double Value;
        internal int Wage, Years, Role, Fee;
        public override string ToString() => Kind+" "+Add?.Name+(Give==null?"":" ⇄ "+Give.Name)+
            (Fee==0?"":" · "+Fee+" млн")+(Wage==0?"":" · "+Wage+" млн × "+Years)+
            " ("+Value.ToString("F1")+") · "+Reason;
    }

    public partial class Career
    {
        Player[] board62;
        int boardDay62=-1;
        Player[] Board62()
        {
            if(board62==null || boardDay62!=Day)
            {
                boardDay62=Day;
                var pool=Players.Where(p=>!p.Retired && !p.Relief && p.ReturnDay<=Day &&
                    (p.Team<0 || ListedByAi62(p))).ToList();
                var free=pool.Where(p=>p.Team<0 && !p.InSystem && !p.JuniorRights).GroupBy(p=>new{p.Position,p.LastMarket85}).SelectMany(group=>
                    group.OrderByDescending(PublicMid17).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(6)
                    .Concat(group.Where(p=>p.AgeIn(FinanceYear41)<=23).OrderByDescending(PublicMid17).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(3))
                    .Concat(group.OrderBy(p=>p.Wage).ThenByDescending(PublicMid17).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(3)));
                board62=pool.Where(p=>p.Team>=0).Concat(free).Distinct().ToArray();
            }
            return board62;
        }

        // Stagger searches. Events may trigger a fresh shortlist but never bypass the registrar.
        // The market runs after the day's games. Discard its lookup before any later fixture.
        ILookup<string,VhlStat> marketStats19;
        internal void MarketDay62()
        {
            marketStats19=VhlStats.Where(s=>s.Year==SeasonYear).ToLookup(s=>s.Id);
            try { SearchClubs19(); }
            finally { marketStats19=null; }
        }

        void SearchClubs19()
        {
            Round73();
            foreach(int t in Playing16.Where(x=>!Managed(x) && !Nhl82.Is(x)))
            {
                var a=Office62(t);
                if(a.Since<0 || (Day+5*t)%21==0 || a.Board17?.Reconsider==Day)
                {
                    var s=SnapshotFor62(t);
                    if(a.Since<0) Revisit62(s);
                    Extend62(s);
                }
                bool forced=a.Urgent || Deadline62 && (Day+t)%5==0;
                int cycle=14-a.Manager.Activity/12;
                if(Day==a.LastMarket || (!forced && (Day+5*t)%cycle!=0)) continue;
                if(!RegistrationWindow42(t,Date))
                {
                    if(a.Urgent)
                    {
                        a.Urgent=false;
                        var cover=SnapshotFor62(t);
                        var reserve=Internal62(cover).FirstOrDefault(p=>Farm.Contains(p) && !p.JuniorRights &&
                            cover.Roster.Count(x=>x.Position==p.Position && x.ReturnDay<=Day)<RoleSlots(p.Position));
                        if(reserve!=null) Recall(reserve,automatic:true);
                    }
                    continue;
                }
                a.Urgent=false;
                a.LastMarket=Day;
                var snapshot=SnapshotFor62(t);
                ListAsset62(snapshot);
                if(AgentOffers.Any(b=>b.Club==t) || InternationalBids85.Any(b=>b.Buyer==t)) continue;
                var best=Choose62(snapshot);
                if(best.Add!=null)
                {
                    NotePlanV2(t,best);
                    if(!Execute62(t,best)) Trace62(t,"при проверке условий вариант стал недоступен");
                }
                if((best.Kind=="ждать" || best.Kind=="состав") && Day-a.PublicDay>=50 &&
                    snapshot.Needs.Gap[snapshot.Needs.Main]>=8 && a.Manager.Activity>=45)
                {
                    Log("По данным прессы · «"+Hockey.Clubs[t]+"» изучает варианты усиления. Приоритет — "+
                        Need62.Names[snapshot.Needs.Main]+".");
                    a.PublicDay=Day;
                }
            }
        }

        // Prefer a real place over a high overall on the bench. No simulated future games.
        double Merit62(Snapshot62 s,Player p,int wage,out string reason)
        {
            int t=s.Team;
            var a=Office62(t);
            var g=a.Manager;
            var f=Observe41(p,t);
            double demand=NeedFit62(s,p);
            int missing=Math.Max(0,RoleSlots(p.Position)-s.Roster.Count(x=>x.Position==p.Position && x.ReturnDay<=Day));
            // An unfilled match slot is urgent even when a star is available elsewhere.
            double urgency=missing>0 ? (Keeper42(p)?12:6)+Math.Min(3,missing-1) : 0;
            double depth;
            if(p.Team==t || missing>0)
            {
                var group=s.Roster.Where(x=>x.Position==p.Position && x.ReturnDay<=Day).ToArray();
                var plan=Plan419(t);
                depth=(Unit419(t,p.Position,group.Concat(new[]{p}).ToArray())-Unit419(t,p.Position,group))*
                    (1.34+.67*plan.Win-.22*plan.Budget)*(.50+.50*Remaining419());
            }
            else depth=-Depth419(t,null,p).Cost;
            double growth=f.ExpectedGain*(.15+.004*g.Youth);
            bool competing=a.Course==Direction62.Cup || a.Course==Direction62.Playoffs;
            double deadline=competing && Deadline62 ? 1+.02*g.Risk : 0;
            double price=wage*(.045+.0007*g.Thrift+(a.Course==Direction62.Recovery?.12:0));
            double score=SystemFit17(s,p)+urgency+.35*(Rank419(p,t,wage)-72)+.42*demand+.49*Math.Min(18,depth)+growth+
                deadline+Math.Min(1.7,f.Special)+Math.Min(2,Math.Max(0,f.Fit-f.Rating)*.35)-price;
            if(p.Team!=t && f.Age>=31 && (a.Course==Direction62.Youth || a.Course==Direction62.Rebuild)) score-=6;
            if(f.Rating>=83) score+=.022*g.Stars;
            if(f.Age>=29) score+=.016*(g.Veterans-50);
            if(p.Team!=t && f.Age<=24)score+=(g.Term-50)*.027;
            if(p.Team!=t) score-=(1-f.Confidence)*(1-g.Risk*.01)*5;
            if(p.Team!=t && depth<.6 && s.Roster.Count(x=>x.Position==p.Position && x.ReturnDay<=Day)>=RoleSlots(p.Position))
                score-=8;
            reason=(missing>0?"вакансия в заявке, ":"")+"потребность "+demand.ToString("F1")+", выигрыш глубины "+depth.ToString("F1")+
                (deadline>0?", близок дедлайн":"");
            return score;
        }

        IEnumerable<Player> Internal62(Snapshot62 s)
        {
            int t=s.Team;
            if(Nhl82.Is(t))
                return s.Reserve.Where(p=>p.Team==Club && ReserveIssue36(p,true)==null &&
                    Limits41(t,p,p,registered:true).Cap<=10*NhlRules82.Upper(CapYear82))
                    .OrderByDescending(p=>Keeper42(p) && !s.Roster.Any(x=>Keeper42(x) && x.ReturnDay<=Day)).ThenByDescending(p=>Estimate9(t,p)+NeedFit62(s,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(4);
            var school=Youth41.Where(p=>p.Team==t && !p.Retired && p.AgeIn(SeasonYear)>=18 &&
                Youth41.Count(q=>q.AffiliateId==p.AffiliateId && q.Position==p.Position)>RoleSlots(p.Position)+1);
            return s.Reserve.Where(p=>Day-p.AssignedDay>=7 || s.Shallow>0).Concat(school)
                .Where(p=>p.WaiverUntil==0 && p.LastFarmGame!=Day && FitsRoster62(t,p) &&
                    PreferCall33(p,s.Roster.Where(q=>q.Position==p.Position && q.ReturnDay<=Day).OrderByDescending(q=>Candidate33(q)).ToArray(),SeasonYear,out _))
                .OrderByDescending(p=>Keeper42(p) && !s.Roster.Any(x=>Keeper42(x) && x.ReturnDay<=Day)).ThenByDescending(p=>Estimate9(t,p)+NeedFit62(s,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(4);
        }

        Move62 Free62(Snapshot62 s,Player p)
        {
            int t=s.Team;
            if(!FitsRoster62(t,p) || p.Team>=0 || Cooling41(p) || AgentOffers.Any(o=>o.Club==t)) return null;
            int role=CredibleRole42(p,t,MarketRating36(t,p)), years=Term62(t,p);
            int healthy=s.Roster.Count(q=>q.Position==p.Position && q.ReturnDay<=Day);
            int ask=Demand41(p,t,years,role,false);
            int wage=ComputerWage(p,t,healthy,Payroll(t),ask);
            if(Office62(t).Course==Direction62.Cup && Deadline62 && healthy<RoleSlots(p.Position))
                wage+=Math.Max(1,ask/12);
            if(wage>250 || role>CredibleRole42(p,t) || !Domestic82(t,p) || wage<MinimumOffer41(p,t,years,role) ||
                wage<Quote(p,t,false,years,role,2).Accept || !RoomForTerm18(s,p,wage,0,years) || !Sustainable62(s,p,wage,years) ||
                Limits41(t,p,null,wage,0,true).Cap>AiLimit41(t)*Million41 ||
                Issue41(t,p,null,wage,years,automated:true)!=null) return null;
            double value=Merit62(s,p,wage,out var why);
            return new Move62{Kind="свободный агент", Add=p,Value=value, Wage=wage,Role=role,Years=years,Reason=why};
        }

        // Also applied to counterbids on the second day of an agent's decision.
        bool Compete62(int t,Player p,int wage)
        {

            if(Suspended16(t) || !FitsRoster62(t,p) || AgentOffers.Any(o=>o.Club==t) || !RegistrationWindow42(t,Date.AddDays(1))) return false;
            var s=SnapshotFor62(t);
            return Eligible17(t,p) && RoomForTerm18(s,p,wage,0,2) && Sustainable62(s,p,wage,2) && Merit62(s,p,wage,out _)>Stay62(s).Value;
        }

        Move62 Stay62(Snapshot62 s)
        {
            var a=Office62(s.Team);
            return new Move62 {Kind="состав",Value=3.6+.024*a.Manager.Loyalty-Math.Min(5,2.5*s.Shallow),
                Reason="сохраняем ротацию и обещанную практику"};
        }

        internal Move62 Choose62(Snapshot62 s)
        {
            int t=s.Team;
            var a=Office62(t);
            if(Suspended16(t))return Stay62(s);
            var options=new List<Move62>{Stay62(s)};
            bool recovering=s.Roster.Any(p=>p.ReturnDay>Day && p.ReturnDay<=Day+9 &&
                p.Position==Need62.Position(s.Needs.Main));
            options.Add(new Move62{Kind="ждать",Value=1+.026*a.Manager.Patience+(recovering?3:0)+
                (a.Course==Direction62.Recovery?4:0)-(Deadline62?1:0),
                Reason=recovering?"скоро вернётся травмированный":"сохранить место и деньги"});
            foreach(var p in Internal62(s))
            {
                bool graduate=Youth41.Contains(p);
                int extra=graduate?3:p.JuniorRights?p.Wage:0;
                if(Issue41(t,p,p,extra,graduate?2:p.Years,automated:true)!=null) continue;
                double merit=Merit62(s,p,extra,out var reason);
                options.Add(new Move62{Add=p,Kind=graduate?"выпуск":"вызов",Reason=reason,
                    Value=merit+(p.AgeIn(s.Year)<=23?.027*a.Manager.Youth:0)});
            }
            bool emptyNet=!s.Roster.Any(x=>Keeper42(x) && x.ReturnDay<=Day);
            var candidates=ScoutBoard36(t);
            if(emptyNet)candidates=candidates.Concat(Players.Where(p=>Keeper42(p) && p.Team<0 && !p.InSystem &&
                !p.Retired && !p.Relief && !p.JuniorRights)).Distinct();
            var board=candidates.Where(p=>p.Team!=t && Domestic82(t,p) && (p.Team<0 || Lower7(p.Team)==Lower7(t)) && p.ReturnDay<=Day && (p.Team<0 || ListedByAi62(p)))
                .OrderByDescending(p=>MarketRating36(t,p)+NeedFit62(s,p)+ScoutDeviation(p,t)+SystemFit17(s,p)+
                    (s.Roster.Count(x=>x.Position==p.Position && x.ReturnDay<=Day)<RoleSlots(p.Position)?12:0))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).ToList();
            if(RegistrationWindow42(t,Date.AddDays(2)))
                foreach(var p in Short17(s,board.Where(x=>x.Team<0)))
                {
                    var bid=Free62(s,p);
                    if(bid!=null) options.Add(bid);
                    else Trace62(t,"отказ от "+p.Name+" · регистрация, бюджет или глубина");
                }

            var surplus=s.Roster.Where(p=>ListedByAi62(p) || !s.Needs.Slot.ContainsKey(p) || WantsTrade42(p))
                .Where(p=>Available42(p,t) && p.ReturnDay<=Day)
                .OrderByDescending(p=>ListedByAi62(p)).ThenByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(3).ToArray();
            double hold=options.Where(x=>x.Add==null).Max(x=>x.Value);
            foreach(var p in Short17(s,board.Where(x=>x.Team>=0)))
            {
                int annual=(int)Math.Ceiling(ExpectedCost419(p,t,s.Year));
                double merit=Merit62(s,p,annual,out var reason);
                // Negative sporting value cannot be rescued solely by the cash
                // leg. Allow measurable savings in a workout or an open net.
                if(merit+4+.04*(a.Manager.Trade-50)<hold && a.Course!=Direction62.Recovery &&
                    !(Keeper42(p) && s.Shallow>0))continue;
                var seller=SnapshotFor62(p.Team);
                if((merit>=hold || Keeper42(p) && s.Shallow>0) && FitsRoster62(t,p) && CanSpare62(seller,p) && Sustainable62(s,p,0,p.ContractEnd41-s.Year))
                {
                    var bid=BuyingPrice(p,t);
                    if(bid.Available && Room17(s,p,0,bid.Value) && bid.Value>=Quote(p,t,true,2,1,1).Accept &&
                        Limits41(t,p,registered:true).Cap<=AiLimit41(t)*Million41)
                        options.Add(new Move62{Kind="покупка",Add=p,Fee=bid.Value,Reason=reason,
                            Value=merit-bid.Value*(.025+a.Manager.Thrift*.0005)});
                    else Trace62(t,"покупка "+p.Name+" · "+(bid.Reason??"цена выше оценки"));
                }
                foreach(var q in surplus)
                {
                    if(!FitsRoster62(t,p,q) || !FitsRoster62(p.Team,q,p) ||
                        !CanSpare62(s,q,p) || !CanSpare62(seller,p,q) ||
                        !Sustainable62(s,p,0,p.ContractEnd41-s.Year,false,q) ||
                        !Sustainable62(seller,q,0,q.ContractEnd41-s.Year,false,p)) continue;
                    var deal=TradeCase419(p,q);
                    if(deal.Maximum<deal.Minimum) continue;
                    int fee=Math.Max(deal.Minimum,Math.Min(0,deal.Maximum));
                    if(!Eligible17(p.Team,q) || !Room17(s,p,0,fee,q) || !Room17(seller,q,0,-fee,p) ||
                        SwapIssue41(p,q,fee)!=null || !SwapBudget62(t,p,q) || !SwapBudget62(p.Team,q,p)) continue;
                    double benefit=-deal.Buyer.Required-fee;
                    options.Add(new Move62{Kind="обмен",Add=p,Give=q,Fee=fee,Reason=reason+
                        ", выгода с учётом потери "+benefit.ToString("F1"),
                        Value=merit+Math.Min(4,benefit*.17)+.04*(a.Manager.Trade-50)-
                            Math.Max(0,deal.Buyer.Depth)*.4-.04*fee});
                }
            }
            // With no fit goalie, a legal immediate replacement outranks discretionary signings.
            if(!emptyNet || !options.Any(m=>m.Add!=null && Keeper42(m.Add) &&
                (m.Give==null || !Keeper42(m.Give))))
                JointV2(s,options,ExtensionsV2(s,false));
            var pick=Pick17(t,options,emptyNet);
            Trace62(t,"выбор "+pick+" · система "+Hockey.Styles[ClubStyle(t)]+" · альтернативы "+string.Join(" / ",
                options.Where(x=>x!=pick).OrderByDescending(x=>x.Value).ThenBy(MoveId17,StringComparer.Ordinal)
                    .GroupBy(m=>m.Add?.Id??m.Kind).Select(g=>g.First().ToString()).Take(5)));
            return pick;
        }

        bool SwapBudget62(int t,Player add,Player drop)
        {
            long after=Limits41(t,add,drop,registered:true).Cap;
            return after<=AiLimit41(t)*Million41 || after<=Limits41(t,registered:true).Cap;
        }

        internal bool Execute62(int t,Move62 move)
        {
            var p=move.Add;
            if(p==null || Suspended16(t) || Managed(t) || !RegistrationWindow42(t,Date)) return false;
            if(p.Team==t)
            {
                if(!FitsRoster62(t,p) || !Farm.Contains(p) && !Youth41.Contains(p)) return false;
                if(Youth41.Contains(p))
                {
                    if(!GraduateVhl41(p,t)) return false;
                    Youth41.Remove(p);
                }
                Recall(p,automatic:true);
                return Players.Contains(p);
            }
            if(p.Team<0)
            {
                if(!Eligible17(t,p) || !RoomForTerm18(SnapshotFor62(t),p,move.Wage,0,move.Years) || AgentOffers.Any(x=>x.Club==t))return false;
                SubmitFreeAgentOffer(p,t,move.Wage,move.Years,move.Role,automatic:true);
                var offer=AgentOffers.FirstOrDefault(b=>b.Club==t && b.PlayerId==p.Id);
                if(offer==null)Declined17(t,p.Id);
                if(offer!=null)ForManagers(()=>{if(Watchlist.Contains(p.Id) || AgentOffers.Any(b=>b.PlayerId==p.Id && b.Club==Club))
                    Receive(Hockey.Clubs[t],"Конкуренция за игрока",p.Name+" получил предложение до "+DateOf(offer.Due)+".",Day);});
                return offer!=null;
            }
            int seller=p.Team;
            var q=move.Give;
            if(!ListedByAi62(p) || Lower7(t)!=Lower7(seller) || !Domestic82(t,p) ||
                !Players.Contains(p) || q!=null && (q.Team!=t || !Players.Contains(q)) ||
                !Eligible17(t,p) || !Room17(SnapshotFor62(t),p,0,move.Fee,q) ||
                q!=null && (!Eligible17(seller,q) || !Room17(SnapshotFor62(seller),q,0,-move.Fee,p)) ||
                !FitsRoster62(t,p,q) ||
                !CanSpare62(SnapshotFor62(seller),p,q)) return false;
            if(q==null)
            {
                var bid=BuyingPrice(p,t);
                if(!bid.Available || bid.Value!=move.Fee || move.Fee<Quote(p,t,true,2,1,1).Accept) return false;
            }
            else if(!CanSpare62(SnapshotFor62(t),q,p) || !FitsRoster62(seller,q,p) ||
                !TradeCase419(p,q).Fits(move.Fee) || SwapIssue41(p,q,move.Fee)!=null) return false;
            var d=Begin41(q==null?"переход":"обмен",p,t,move.Fee,other:q,automatic:true);
            PayFee41(d);
            var group=q==null?new[]{p}:new[]{p,q};
            ClearNegotiations42(group);
            foreach(var player in group)
            {
                EndPlayerCommitments(player);
                MovePlayer(player,player==p?t:seller);
                player.ClubEntryDay=Day;
                player.AppearanceDays.Clear();
                player.ReviewFrom=Day;
            }
            Finish41(d,p);
            Log("Сделка · «"+Hockey.Clubs[t]+"» получает "+p.Name+
                (q==null?" из «"+Hockey.Clubs[seller]+"»":", «"+Hockey.Clubs[seller]+"» получает "+q.Name)+
                (move.Fee==0?".":" · платит «"+Hockey.Clubs[move.Fee>0?t:seller]+"» "+Math.Abs(move.Fee)+" млн ₽."));
            return true;
        }
    }
}
