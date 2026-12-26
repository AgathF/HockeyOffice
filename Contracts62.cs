using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public partial class Career
    {
        bool Deadline62 => WindowG41(Date) && !WindowG41(Date.AddDays(18));

        // Modify the club's valuation, never the league's cap or the public market wage.
        double Preference62(int t,Player p,EconomicFactors41 f,double play)
        {
            if(t<0 || Managed(t)) return 0;
            var state=Office62(t);
            var g=state.Manager;
            double premium=(g.Stars-50)*.0015*Math.Max(0,f.Rating-80)/8+
                (f.Age>=30 ? (g.Veterans-50)*.002 : f.Age<=23 ? (g.Youth-50)*.002 : 0);
            if(p.Team==t)
            {
                premium+=.001*g.Loyalty;
                if(WantsTrade42(p)) premium-=.18;
                if(Promised42(p)>=1 && Misses42(p)==0) premium+=.05;
            }
            if(state.Course==Direction62.Rebuild || state.Course==Direction62.Youth)
            {
                if(f.Age>=31) premium-=state.Course==Direction62.Rebuild ? .32 : .15;
                if(f.Age<=24) premium+=.17;
            }
            if(state.Course==Direction62.Recovery && f.Age>=28) premium-=.15;
            if(state.Course==Direction62.Cup && f.Rating>=80 && Deadline62) premium+=.08+.001*g.Risk;
            double commercial=f.Rating>=82 ? Math.Min(3,QuickValue6(p,t))*.01*g.Stars : 0;
            return play*Measurements.Bound(premium,-.45,.32)+commercial;
        }

        int Term62(int t,Player p)
        {
            var a=Office62(t);
            int age=p.AgeIn(FinanceYear41);
            if(age>=33 || a.Board17?.CutRentals==true && age>=28 || a.Course==Direction62.Recovery || age>=30 && a.Manager.Term<50) return 1;
            return age<=25 && a.Manager.Youth+a.Manager.Term>=100 && MarketRating36(t,p)>=73 ?
                (a.Manager.Term>=78 ? 4 : 3) : a.Manager.Term<27 ? 1 : 2;
        }

        // Include projected raises only once. Signed obligations always take precedence.
        bool Sustainable62(Snapshot62 s,Player p,int wage,int years,bool renewal=false,Player leaving=null)
        {
            int from=renewal ? p.ContractEnd41 : s.Year;
            var g=Office62(s.Team).Manager;
            int buffer=6+(100-g.Thrift)/5;
            foreach(var r in s.Horizon.Skip(1))
            {
                if(r.Year<from || r.Year>=from+years) continue;
                double amount=wage>0 ? wage : WageAt41(p,r.Year);
                double saved=leaving==null?0:WageAt41(leaving,r.Year);
                double forecastShare=renewal ? Math.Min(r.Replacements,Math.Max(p.Wage,LeagueWage42(p,s.Team))) : 0;
                double extra=amount-saved-forecastShare;
                if(extra<=0 || s.Shallow>0 && !renewal && amount<=12) continue;
                if(r.Space-extra< -buffer && g.Risk<70 || r.FreeCash< -150 && extra>8+g.Risk*.30) return false;
            }
            return true;
        }

        internal bool RenewalRisk14(Player player,int wage)
        {
            int t=player.Team;
            if(!Active65 || !Lower7(t))return false;
            // A new contract starts after expiry. Its cost cannot reduce the
            // current payroll and is measured against the next legal roster.
            var cal=Calendar18(t);
            return Accounts[t].Unpaid73>0 || Exposure18(t,cal,player,wage,0,null,true)>cal.Free;
        }

        internal bool Extend62(Snapshot62 s)
        {
            int t=s.Team;
            var a=Office62(t);
            if(Managed(t) || Date.Month==6 || Date.Month==7 || Day-August(SeasonYear)<28 ||
                Day-a.RenewDay<14) return false;
            a.RenewDay=Day;
            RefusedLeaderV2(s);
            if(AgentOffers.Any(o=>o.Club==t) || InternationalBids85.Any(o=>o.Buyer==t))return false;
            var options=ExtensionsV2(s,true).ToList();
            JointV2(s,options);
            var choice=options.OrderByDescending(x=>x.Value).ThenBy(MoveId17,StringComparer.Ordinal).FirstOrDefault();
            if(choice==null)return false;
            var p=choice.Add;
            int years=choice.Years, cost=choice.Wage, role=choice.Role;
            NotePlanV2(t,choice);
            var d=Begin41("продление",p,t,automatic:true);
            p.NextIncluded64=cost-BaseDemand64(p,t,years,role,true);
            p.NextWage41=cost; p.NextTerm41=years; p.NextRole41=role;
            Finish41(d,p);
            Trace62(t,"продление · "+p.Name+" · "+cost+" млн × "+years+" · "+choice.Reason);
            Log(Hockey.Clubs[t]+" · "+p.Name+" остаётся в клубе до мая "+(p.ContractEnd41+years)+".");
            return true;
        }

        // The market can compare against an upcoming renewal, never sign it
        // ahead of schedule. No new offer, clock or RNG draw in this iterator.
        IEnumerable<Move62> ExtensionsV2(Snapshot62 s,bool review)
        {
            if(Date.Month==6 || Date.Month==7 || Day-August(SeasonYear)<28)yield break;
            int t=s.Team, focus=FocusSlotV2(t);
            var a=Office62(t);
            var shortlist=s.Roster.Where(p=>p.ContractEnd41==s.Year+1 && p.NextTerm41==0 &&
                p.Cooldown41<=Day && !p.JuniorRights && !Refuses42(p) && p.Morale>=30 &&
                !ListedByAi62(p) && !Reserved85(p.Id) && p.WaiverUntil==0 &&
                (CoversV2(t,p,focus) || Estimate9(t,p)>=80 || Promised42(p)>=1 || p.AgeIn(s.Year)<=23 && Estimate9(t,p)>=74))
                .OrderByDescending(p=>Rank419(p,t)+Retain64(p)+.12*ReplacementG41(p,null)+.035*a.Manager.Loyalty*
                    (Promised42(p)>0?1:0)+(CoversV2(t,p,focus)?4:0)).ThenBy(p=>p.Id,StringComparer.Ordinal).Take(4);
            foreach(var p in shortlist)
            {
                int age=p.AgeIn(s.Year);
                if((a.Course==Direction62.Rebuild || a.Course==Direction62.Youth) && age>=31) continue;
                int role=RenewalRole64(p), years=Term62(t,p);
                if(Promised42(p)>role && Misses42(p)>0) continue;
                int cost=RenewalAsk41(p,years,role);
                double ceiling=MarketWage(p)*(.99+.0017*a.Manager.Loyalty+(age<=24?.12:0));
                if(a.Course==Direction62.Recovery) ceiling=Math.Min(ceiling,p.Wage);
                if(years>1 && (cost>ceiling || cost>FutureRoom41(p,years) ||
                    !Sustainable62(s,p,cost,years,true) || !Room17(s,p,cost,0,renewal:true)))
                {
                    // A shorter term still requires the agent's real asking price.
                    years=1;
                    cost=RenewalAsk41(p,years,role);
                }
                if(!Room17(s,p,cost,0,renewal:true) || cost>250 || cost>ceiling || !RenewalRoom15(p,cost) || RenewalRisk14(p,cost) || !Sustainable62(s,p,cost,years,true) ||
                    cost>FutureRoom41(p,years) || Enumerable.Range(p.ContractEnd41,years).Any(y=>
                        p.AgeIn(y)>20 && FutureCap41(t,y,drop:p)+Reentry42(t,p,y,cost*Million41)>Cap73(t,y)*Million41))
                {
                    if(review)Trace62(t,"отложили продление · "+p.Name+" · цена или будущая ведомость");
                    continue;
                }
                double merit=5+.45*(Estimate9(t,p)-73)+.01*a.Manager.Loyalty+.2*Math.Min(10,NeedFit62(s,p))
                    -.04*Math.Max(0,cost-p.Wage)+(age<=24?1.2:age>=32?-1.5:0);
                yield return new Move62{Kind="продление",Add=p,Years=years,Wage=cost,Role=role,Value=merit,
                    Reason="сохранение роли · "+cost+" млн × "+years};
            }
        }

        bool SummerKeep62(int t,Player p,int cost,int kept,int need)
        {
            var a=Office62(t);
            int age=p.AgeIn(FinanceYear41);
            if(!Suspended16(t) && a.Board17!=null && Refuses42(p) && (Estimate9(t,p)>=78 || Promised42(p)>=1))
                AlternativeAfterV2(t,p,VacancyV2(SnapshotFor62(t),p),Math.Max(3,p.Wage),true);
            if(kept<MinimumSide15(p.Position)) return true;
            if(a.Board17?.CutRentals==true && age>=29 && cost>12)return false;
            if(Active65 && !Suspended16(t) && a.Board17!=null && cost>(Lower7(t)?5:12))
            {
                var view=SnapshotFor62(t).Cash17;
                if(view.Danger || view.Gap>0 && view.Gap+view.Buffer>Money(t))return false;
            }
            if(kept<RoleSlots(p.Position))return true;
            if(a.Course==Direction62.Recovery && cost>p.Wage && cost>12) return false;
            if((a.Course==Direction62.Rebuild || a.Course==Direction62.Youth) && age>=31 &&
                (kept>=need-1 || cost>MarketWage(p))) return false;
            return kept<need+1 || age<=23 && a.Manager.Youth>=60;
        }

        internal bool ListedByAi62(Player p) => p!=null && p.Team>=0 && !Managed(p.Team) &&
            p.ListedBy42==p.Team && p.ListedUntil42>Day && WindowG41(Date) && !p.Retired && !p.InSystem &&
            !Suspended16(p.Team);

        // A suspended office still has contracts, accounts and rights, but no sporting row.
        // Old slots can contain ads posted just before the field changed.
        internal void ClosePausedAdsV2()
        {
            var paused=FieldFor7()?.Paused16;
            if(paused==null || paused.Length==0)return;
            foreach(var p in Players)
                if(p.ListedUntil42>Day && p.ListedBy42==p.Team && paused.Contains(p.Team))
                    p.ListedUntil42=0;
            Listings87.RemoveAll(a=>paused.Contains(a.Owner) && !Queued87(a));
            foreach(var a in Listings87.Where(a=>!Queued87(a)))
                a.Bids.RemoveAll(b=>paused.Contains(b.Buyer));
            AgentOffers.RemoveAll(o=>paused.Contains(o.Club));
            board62=null;
            foreach(int t in paused)snapshots62.Remove(t);
        }

        internal Player ListAsset62(Snapshot62 s)
        {
            int t=s.Team;
            var a=Office62(t);
            if(Suspended16(t) || Managed(t) || !WindowG41(Date) || Day-a.Listing<28 || s.Roster.Any(ListedByAi62)) return null;
            bool rebuild=a.Course==Direction62.Rebuild, cut=a.Course==Direction62.Recovery || s.Cash17.Gap>0 && s.Low<0;
            var pool=s.Roster.Where(p=>!p.Relief && p.NextTerm41==0 && p.ReturnDay<=Day &&
                (WantsTrade42(p) || rebuild && p.AgeIn(s.Year)>=30 ||
                cut && p.Wage>16 || !s.Needs.Slot.ContainsKey(p) && Estimate9(t,p)>=69 &&
                (p.AgeIn(s.Year)>23 || Misses42(p)>0) && a.Manager.Trade+a.Manager.Activity>=78))
                .OrderByDescending(p=>(WantsTrade42(p)?60:0)+(cut?.9:.2)*p.Wage+
                    (rebuild && p.ContractEnd41==s.Year+1?16:0)+
                    (s.Needs.Slot.ContainsKey(p)?-a.Manager.Loyalty*.22:10)+Misses42(p)*5)
                .Where(p=>CanSpare62(s,p) && Issue41(t,null,p)==null);
            var pick=pool.FirstOrDefault();
            if(pick==null) return null;
            pick.ListedUntil42=Day+28; pick.ListedBy42=t; a.Listing=Day;
            Record17(t,"предложение",cut?"сокращение расходов":rebuild?"смена поколений":"глубина",pick.Id);
            Trace62(t,"выставлен "+pick.Name+" · "+(cut?"сокращение расходов":rebuild?"смена поколений":"глубина и практика"));
            string context=cut ? " По оценке прессы, клуб сокращает расходы." :
                rebuild && pick.AgeIn(s.Year)>=30 ? " По оценке прессы, клуб готовит смену поколений." : "";
            Log("Рынок · клуб «"+Hockey.Clubs[t]+"» · "+AiTag19(pick)+" до "+DateOf(pick.ListedUntil42-1)+" · "+pick.Name+"."+context);
            board62=null;
            return pick;
        }
    }
}
