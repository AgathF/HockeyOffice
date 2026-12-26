using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public partial class Career
    {
        // Reservation price and depth use the selling club's information.
        // A voluntary listing, a disappearing contract or financial distress can change its decision.
        internal string Protection42(int t,Player[] leaving,Player[] joining)
        {
            if(Managed(t) || leaving.Length==0)return null;
            var cover=ReleaseKeeper18(t,leaving,joining);
            if(cover!=null)return cover;
            var roster=Players.Where(x=>x.Team==t && !x.Retired && !x.Relief && !x.InSystem).ToArray();
            var after=roster.Except(leaving).Concat(joining).Where(x=>x.ReturnDay<=Day+7).ToArray();
            var plan=Plan419(t);
            var alternatives=Farm.Where(x=>x.Team==t && !x.Retired && !x.Relief && !x.JuniorRights &&
                x.WaiverUntil==0 && x.AffiliateId<=0 && x.ReturnDay<=Day && x.LastFarmGame!=Day).ToArray();
            foreach(var pos in leaving.Select(x=>x.Position).Distinct())
            {
                int available=roster.Count(x=>x.Position==pos && x.ReturnDay<=Day+7);
                int depth=after.Count(x=>x.Position==pos);
                if(depth<Math.Min(available,RoleSlots(pos)) && depth+alternatives.Count(x=>x.Position==pos)<RoleSlots(pos))
                    return "Продавцу не хватает здоровых игроков на позиции «"+pos+"». Предложите замену.";
            }
            if(Money(t)<=0 || Accounts[t].Unpaid73>0)return null;
            var replacements=after.Concat(alternatives).ToList();
            foreach(var p in leaving.OrderByDescending(x=>Estimate9(t,x)))
            {
                if(ListedByAi62(p) || Listed42(p) || WantsTrade42(p) || p.ReturnDay>Day+7)continue;
                bool expiring=p.ContractEnd41+p.NextTerm41==FinanceYear41+1;
                if(expiring && plan.Win<.5 && Remaining419()<.6)continue;
                bool leader=Estimate9(t,p)>=(Lower7(t)?74:80) && roster.Count(x=>Estimate9(t,x)>Estimate9(t,p))<2;
                string map=Map419(p,t);
                bool center=p.Position=="Нападающий" && map[1]>='2' && map[1]<='3';
                int margin=leader ? (plan.Win>.65?3:5) : 7;
                if(!leader && (!center || Estimate9(t,p)<(Lower7(t)?72:78)))continue;
                var match=replacements.Where(q=>q.Position==p.Position && Estimate9(t,q)>=Estimate9(t,p)-margin &&
                    (!center || Map419(q,t)[1]>='1' && Map419(q,t)[1]<='3'))
                    .OrderByDescending(q=>Estimate9(t,q)).FirstOrDefault();
                if(match!=null){replacements.Remove(match);continue;}
                return center?"Продавец не нашёл замену сильному центру. Включите центра в обмен.":
                    "Клуб хочет сохранить лидера. Нужна сопоставимая замена по амплуа.";
            }
            return null;
        }

        // All incoming players compete for places on one depth chart. Grade incremental
        // minutes, the actual new salary and term, not their former club's asset value.
        internal int LeaguePrice42(LeagueBid24 b)
        {
            var lost=b.Take.Select(x=>x.Resolve(this)).ToArray();
            if(b.Rights)return Price73(lost[0],b.Seller);
            int t=b.Seller;
            var plan=Plan419(t);
            double cost=lost.Sum(p=>Price73(p,t));
            foreach(string pos in lost.Select(p=>p.Position).Concat(b.Give.Select(x=>x.Resolve(this).Position)).Distinct())
            {
                var old=Players.Where(x=>x.Team==t && x.Position==pos && !x.Retired && !x.InSystem && !x.Relief).ToArray();
                var group=old.Except(lost).ToList();
                double before=Unit419(t,pos,old),score=Unit419(t,pos,group.ToArray());
                foreach(var leg in b.Give.Where(x=>x.Resolve(this).Position==pos)
                    .OrderByDescending(x=>Estimate9(t,x.Resolve(this))).ThenBy(x=>x.Id,StringComparer.Ordinal))
                {
                    var p=leg.Resolve(this);
                    group.Add(p);
                    double next=Unit419(t,pos,group.ToArray());
                    double use=Measurements.Bound((next-score)/Math.Max(4,Estimate9(t,p)-62),0,1);
                    double value=Price73(p,t,leg);
                    var f=Observe41(p,t);
                    double future=Math.Min(.28,.025*f.ExpectedGain*(1+plan.Youth));
                    double market=LeagueWage42(p,t);
                    double term=Remaining419()+.72*(leg.Years-1);
                    double liability=Math.Max(0,leg.Wage-market)*term;
                    // Contract duration is already included in the price.
                    cost-=value*Math.Min(1,.12+.88*use+future);
                    cost+=liability*(.36+.32*plan.Budget);
                    score=next;
                }
                cost+=Math.Max(0,before-score)*(.32+.45*plan.Win)*(.5+.5*Remaining419());
            }
            return Math.Max(0,(int)Math.Ceiling(cost));
        }

        LeagueBid24 ValueBid42(Proposal73 d)
        {
            return new LeagueBid24{Buyer=d.Buyer,Seller=d.Seller,Rights=d.Rights,Fee=d.Fee,Until=Day+5,
                Take=new[]{new Leg24{Id=d.Take.Id,Wage=d.Wage,Years=d.Years,Role=d.Role}},
                Give=d.Give==null ? Array.Empty<Leg24>():
                new[]{new Leg24{Id=d.Give.Id,Wage=d.ReturnWage,Years=d.ReturnYears,Role=d.ReturnRole}}};
        }

        internal string SellerIssue42(LeagueBid24 b)
        {
            if(b.Rights)return null;
            var lost=b.Take.Select(x=>x.Resolve(this)).ToArray();
            var added=b.Give.Select(x=>x.Resolve(this)).ToArray();
            if(Cross73(b.Seller,b.Buyer) && Lower7(b.Seller) && lost.Length>added.Length)
            {
                int sales=Transactions41.Count(x=>x.Seller==b.Seller && x.Day>=August(SeasonYear) &&
                    (x.Kind=="переход" || x.Kind=="обмен") && x.Buyer>=0 && !Lower7(x.Buyer));
                int returns=Transactions41.Count(x=>x.Kind=="обмен" && x.Buyer==b.Seller && x.Day>=August(SeasonYear)
                    && x.Seller>=0 && !Lower7(x.Seller));
                if(sales-returns+lost.Length-added.Length>3)
                    return "Клуб ВХЛ сохраняет глубину. Предложите игрока взамен.";
            }
            return Protection42(b.Seller,lost,added);
        }
    }
}
