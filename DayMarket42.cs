using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One saved queue for league transfers and domestic agreements. Old saves use League.
    public enum TermsKind42 { League, Purchase, Exchange, Sale }

    public sealed partial class LeagueBid24
    {
        public TermsKind42 Kind42;
        public int Steps42;
        public bool ShouldSerializeKind42()=>Kind42!=TermsKind42.League;
        public bool ShouldSerializeSteps42()=>Steps42!=0;
        internal int Desk42=>Kind42==TermsKind42.Sale ? Seller : Buyer;
        internal string Key42 => string.Join("/",Take.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal))+"|"+
            string.Join("/",Give.Select(x=>x.Id).OrderBy(x=>x,StringComparer.Ordinal));
        internal bool Covers42(PackageQuote42 q,int club) => Kind42==TermsKind42.Exchange && Approved &&
            Buyer==club && Seller==q.Partner && Fee==q.Fee && Take.Select(x=>x.Id).SequenceEqual(q.Take.Select(x=>x.Id))
            && Give.Select(x=>x.Id).SequenceEqual(q.Give.Select(x=>x.Id));
    }

    public partial class Career
    {
        // A seller may have several proposals on the desk, but only one binding choice.
        // Overlapping offers to AI sellers may compete for the same asset.
        internal bool PromisedElsewhere42(LeagueBid24 b)
        {
            var ids=new HashSet<string>(b.All.Where(leg=>Managed(b.Take.Contains(leg)?b.Seller:b.Buyer))
                .Select(leg=>leg.Id));
            return ids.Count>0 && LeagueBids24.Any(x=>x!=b && x.Approved && x.All.Any(p=>ids.Contains(p.Id)));
        }

        internal Answer QueueDomestic42(TransferRequest r,int steps=0,bool sale=false)
        {
            bool exchange=r.Bundle23!=null;
            var b=new LeagueBid24{Id=r.Id??Wire.NewId(),Buyer=r.Buyer,Seller=r.Seller,Fee=r.Fee,
                Steps42=steps,Until=r.Until,Approved=true,
                Kind42=sale?TermsKind42.Sale:exchange?TermsKind42.Exchange:TermsKind42.Purchase,
                Take=exchange?r.Bundle23.Take.Select(id=>new Leg24{Id=id}).ToArray():
                    new[]{new Leg24{Id=r.Player,Wage=r.Salary,Years=r.Term,Role=r.Role}},
                Give=exchange?r.Bundle23.Give.Select(id=>new Leg24{Id=id}).ToArray():Array.Empty<Leg24>()};
            if(Room==null || !b.Has(Club) || !Managed(b.Desk42) ||
                Managed(b.Seller) && Managed(b.Buyer) && (!Room.Requests.Contains(r) || r.Recipient23!=Club))
                return Answer.No("Нужно согласие второго менеджера.");
            if(PromisedElsewhere42(b))return Answer.No("Один из игроков уже участвует в согласованной сделке. Измените состав заявки.");
            if(LeagueBids24.Any(x=>x.Buyer==b.Buyer && x.Take.Any(a=>b.Take.Any(d=>a.Id==d.Id))))
                return Answer.No("Есть заявка на этого игрока. Сначала отзовите её.");
            string issue=null;
            AsManager(b.Desk42,()=>issue=DomesticIssue42(b));
            if(issue!=null)return Answer.No(Managed(b.Seller) && Managed(b.Buyer)
                ? "Состав, договор или бюджет изменились. Согласуйте условия заново." : issue);
            Room.Requests.Remove(r);
            LeagueBids24.Add(b);
            Changed62(b.Buyer);
            Changed62(b.Seller);
            Room.Version++;
            int other=Club==b.Seller?b.Buyer:b.Seller;
            if(Managed(other)) Notify24(b,other,"Условия приняты · регистрация при смене дня");
            return Answer.Yes("Заявка принята до смены дня. Регистрация после проверки договоров и бюджета.");
        }

        internal Answer QueueExchange42(PackageQuote42 q,ClubMessage letter=null)
        {
            if(!q.Accepted)return Answer.No(q.Issue??q.Them.Need+" Встречные условия · "+Payment42(q.Minimum)+".");
            var r=new TransferRequest{Player=q.Take[0].Id,Buyer=Club,Seller=q.Partner,Fee=q.Fee,Until=Day,
                Bundle23=new PackageBid42{Take=q.Take.Select(x=>x.Id).ToArray(),Give=q.Give.Select(x=>x.Id).ToArray(),Fee=q.Fee}};
            var result=QueueDomestic42(r);
            if(result.Ok && letter!=null)Resolve(letter,"Обмен передан на регистрацию");
            return result;
        }

        PackageQuote42 DomesticQuote42(LeagueBid24 b) => Quote42(b.Seller,b.Take.Select(x=>x.Resolve(this)).ToArray(),
            b.Give.Select(x=>x.Resolve(this)).ToArray(),b.Fee);

        string DomesticIssue42(LeagueBid24 b)
        {
            if(b.Until<Day || b.Desk42!=Club || b.Take.Any(x=>x.Resolve(this)?.Team!=b.Seller) ||
                b.Give.Any(x=>x.Resolve(this)?.Team!=b.Buyer))return "Истёк срок или сменился владелец.";
            var a=b.Take[0];var p=a.Resolve(this);
            if(b.Kind42==TermsKind42.Sale)
            {
                var price=BuyingPrice(p,b.Buyer);
                if(!price.Available || price.Value!=b.Fee)return "У покупателя изменились потребности или бюджет. Запросите новую цену.";
                if(Desk73(b.Seller,b.Buyer))
                {
                    var d=Draft73(p,b.Buyer);d.Fee=b.Fee;
                    return Check73(d).Reason;
                }
                return null;
            }
            if(Desk73(b.Buyer,b.Seller))return "Изменилась лига. Пересогласуйте договор.";
            if(b.Kind42==TermsKind42.Exchange)
            {
                var q=DomesticQuote42(b);
                return q.Issue??(q.Accepted ? null : q.Them.Need+" Пересогласуйте доплату.");
            }
            string issue=BuyingIssue(p,b.Buyer,b.Seller,a.Wage,a.Years,a.Role,b.Fee,0);
            if(issue!=null)return issue;
            if(a.Wage<Quote(p,b.Buyer,false,a.Years,a.Role,b.Steps42).Accept)
                return "Агент не подтвердил оклад после изменения состава. Предложите другие условия.";
            if(!Managed(b.Seller))
            {
                string cover=Protection42(b.Seller,new[]{p},Array.Empty<Player>());
                if(cover!=null)return cover;
                if(b.Fee<Quote(p,b.Buyer,true,a.Years,a.Role,0).Accept)
                    return "Продавец пересмотрел цену замены. Запросите новые условия.";
            }
            return null;
        }

        string RegisterDomestic42(LeagueBid24 b)
        {
            string issue=DomesticIssue42(b);
            if(issue!=null)return issue;
            var a=b.Take[0];var p=a.Resolve(this);
            if(b.Kind42==TermsKind42.Sale)
            {
                string result=SellTo(p,b.Buyer);
                return p.Team==b.Buyer?null:result;
            }
            if(b.Kind42==TermsKind42.Exchange)
            {
                string result=Execute42(DomesticQuote42(b),approved42:b);
                return p.Team==b.Buyer?null:result;
            }
            CompleteRequest(new TransferRequest{Id=b.Id,Player=a.Id,Buyer=b.Buyer,Seller=b.Seller,
                Fee=b.Fee,Salary=a.Wage,Term=a.Years,Role=a.Role},p);
            Acquisition(p,32);
            return null;
        }

        // All tie keys come from the proposal and stable club keys, never insertion order or a new Guid.
        double Surplus42(LeagueBid24 b)
        {
            if(!b.Approved || Managed(b.Seller))return 0;
            if(b.Take.Any(x=>x.Resolve(this)?.Team!=b.Seller) || b.Give.Any(x=>x.Resolve(this)?.Team!=b.Buyer))
                return double.MinValue;
            if(b.Registration18!=0)return b.Fee-LeaguePrice42(b);
            double cost=0;
            AsManager(b.Desk42,()=>{
                if(b.Kind42==TermsKind42.Exchange)cost=DomesticQuote42(b).Them?.Required??double.MaxValue;
                else if(b.Kind42==TermsKind42.Purchase)
                {
                    var p=b.Take[0].Resolve(this);
                    cost=ClubFee(p)+RivalPremium(p,b.Buyer);
                }
                else cost=LeaguePrice42(b);
            });
            return b.Fee-cost;
        }

        internal IEnumerable<LeagueBid24> Ordered42() => LeagueBids24
            .OrderByDescending(b=>b.Approved).ThenByDescending(b=>Managed(b.Seller))
            .ThenByDescending(Surplus42).ThenByDescending(x=>x.Take.Sum(p=>p.Wage*p.Years+p.Role))
            .ThenBy(x=>Registry7.Keys[x.Buyer]).ThenBy(x=>Registry7.Keys[x.Seller])
            .ThenBy(x=>x.Key42,StringComparer.Ordinal);
    }
}
