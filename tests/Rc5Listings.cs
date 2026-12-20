using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Rc5Listings
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static Order Post(Order o,bool sale,int days=28,int min=0)
        {
            o.Years=days;o.Fee=min;
            return o.With(confirm:true,arg:sale?"sale":"trade");
        }

        static Order Respond(Order o,string id,string arg="accept")
        {
            o.Ref23=id;
            return o.With(confirm:true,arg:arg);
        }

        static string Home=>Environment.GetEnvironmentVariable("HOCKEY_HOME");

        static void Sales()
        {
            var people=CoopChecks.People(2);
            people[1].Club=Nhl82.First;
            var slot=Path.Combine(Home,"listings.hcoop");
            string id;int buyer=0,fee=0;
            long ours=0,theirs=0;
            using(var s=Session.Create(slot,2,false,people,4204))
            {
                var c=s.Model;
                var seller=s.Enter(0,people[0].Pin);
                var other=s.Enter(1,people[1].Pin);
                var p=c.Players.Single(x=>x.Team==c.Club && x.Id=="ivanov");
                id=p.Id;
                Order Local(string kind)=>CoopChecks.Act(s,seller,kind,id);
                var post=Post(Local("post87"),true);
                CoopChecks.Send(s,seller,post);
                var a=c.Ad87(p);
                Check(a!=null && a.Bids.Count>=2 && p.Team==c.Club && c.Transactions41.All(x=>x.Player!=id),
                    "no automatic sale · "+p.Name+" · interested "+a?.Interest+" · bids "+a?.Bids.Count);
                var own=s.Handle(seller,new Query{Kind="card",Target=id}).Card;
                var rival=s.Handle(other,new Query{Kind="card",Target=id}).Card;
                Check(own.Listing87.Rows.Length==a.Bids.Count && rival!=null && rival.Listing87==null &&
                    !CoopChecks.See(s,other).Mail.Any(m=>m.Subject==Career.ListingSubject87),"only the seller sees offers");
                Check(CoopChecks.Send(s,seller,post).Repeat && c.Listings87.Count==1,"idempotent post");
                var stale=a.Bids[0].Id;
                CoopChecks.Send(s,other,Respond(CoopChecks.Act(s,other,"respond87",id),stale),false);
                CoopChecks.Send(s,seller,Respond(Local("respond87"),stale,"decline"));
                CoopChecks.Send(s,seller,Respond(Local("respond87"),stale),false);
                var cancel=Local("cancel87").Confirmed();cancel.Ref23=a.Id;
                CoopChecks.Send(s,seller,cancel);
                Check(!c.Listed42(p) && c.Ad87(p)==null && p.Team==c.Club,"decline and withdraw without registration");
                CoopChecks.Send(s,seller,Post(Local("post87"),true,7,10000));
                a=c.Ad87(p);
                Check(a.Bids.Count==0 && a.Until==c.Day+7 && !Decision231.SalePrice(c,p,1).Available,"reserve price can leave no bidders");
                var restart=Local("cancel87").Confirmed();restart.Ref23=a.Id;
                CoopChecks.Send(s,seller,restart);
                CoopChecks.Send(s,seller,Post(Local("post87"),true,7));
                a=c.Ad87(p);
                var b=a.Bids.First(x=>!c.Lower7(x.Buyer));
                buyer=b.Buyer;fee=b.Cash;
                int raw=c.BuyingPrice(p,buyer,false).Value;
                Check(fee==Math.Max(1,raw*a.Percent/100) && a.Percent<100 &&
                    Career.SellerPercent87(true,1)<Career.SellerPercent87(false,1) &&
                    Career.SellerPercent87(true,1)<Career.SellerPercent87(true,3),
                    "one adjustment · "+raw+" -> "+fee+" at "+a.Percent+"%");
                if(fee<raw)
                {
                    var counter=Respond(Local("respond87"),b.Id,"counter");counter.Fee=fee+1;
                    CoopChecks.Send(s,seller,counter);
                    CoopChecks.Send(s,seller,Respond(Local("respond87"),counter.Ref23),false);
                    Check(b.Cash==++fee && p.Team==c.Club,"counter requires separate acceptance");
                }
                ours=c.Money(c.Club);theirs=c.Money(buyer);
                var accept=Respond(Local("respond87"),b.Id);
                CoopChecks.Send(s,seller,accept);
                Check(CoopChecks.Send(s,seller,accept).Repeat && c.LeagueBids24.Count==1 && p.Team==c.Club,
                    "accepted once and queued before save");
                CoopChecks.Send(s,seller,Respond(Local("respond87"),a.Bids.First(x=>x!=b).Id),false);
            }
            using(var s=Session.Load(slot))
            {
                var c=s.Model;
                Check(c.Listings87.Count==1 && c.LeagueBids24.Single().Id==c.Listings87[0].Queue,"binding choice restored");
                c.SettleLeague24();c.SettleLeague24();
                Check(c.Players.Single(x=>x.Id==id).Team==buyer && c.Transactions41.Count(x=>x.Player==id)==1 &&
                    c.Money(c.Club)==ours+fee*1000000L && c.Money(buyer)==theirs-fee*1000000L && c.Listings87.Count==0,
                    "one sale and one fee after reload · "+Hockey.Clubs[buyer]+" · "+fee);
            }
        }

        static void Nhl()
        {
            var c=Career.NewOffice31(Nhl82.First,4204,true);
            // A cheap, highly rated active contract. The first roster slot need not attract a bid.
            var p=c.Players.Where(x=>x.Team==c.Club && c.ListingView87(x).Issue==null)
                .OrderByDescending(x=>c.MarketRating36(NhlRules82.Team("CHI"),x)-.033*x.Wage)
                .ThenBy(x=>x.Id,StringComparer.Ordinal).First();
            Check(!Decision231.Local(c,Post(Order.Local(c,"post87",p.Id),true)).Ok,"NHL cash sale denied");
            var result=Decision231.Local(c,Post(Order.Local(c,"post87",p.Id),false));
            var a=c.Ad87(p);
            Check(result.Ok && a!=null && a.Interest<31 && a.Bids.Count>0 && a.Bids.All(x=>x.Cash==0 && Nhl82.Is(x.Buyer) && x.Other!=null),
                "NHL listing · no cash · "+p.Name+" · "+result.Text);
            if(a.Bids.Count>0)
            {
                var b=a.Bids[0];
                var cmd=Respond(Order.Local(c,"respond87",p.Id),b.Id);
                var accepted=Decision231.Local(c,cmd);
                Check(accepted.Ok && p.Team==b.Buyer && c.Players.Single(x=>x.Id==b.Other).Team==c.Club &&
                    Decision231.Local(c,cmd).Repeat,"NHL exchange once · "+accepted.Text);
            }
        }

        static void Vhl()
        {
            var c=Career.NewOffice31(Registry7.First,4204,true);
            var p=c.Players.Where(x=>x.Team==c.Club && c.ListingView87(x).Issue==null)
                .OrderByDescending(x=>x.Overall).First();
            var cmd=Post(Order.Local(c,"post87",p.Id),false);
            cmd.Role=Array.IndexOf(Career.FarmRoles,p.Position)+1;
            var result=Decision231.Local(c,cmd);
            var a=c.Ad87(p);
            Check(result.Ok && a!=null && a.Bids.Count>0 && a.Bids.All(b=>!Nhl82.Is(b.Buyer) &&
                c.Players.Single(q=>q.Id==b.Other).Position==p.Position),"VHL position filter · "+p.Name+" · "+result.Text);
            if(a.Bids.Count>0)
            {
                var b=a.Bids[0];
                var yes=Decision231.Local(c,Respond(Order.Local(c,"respond87",p.Id),b.Id));
                Check(yes.Ok && p.Team==c.Club && a.Queue!=null,"VHL queued for registration · "+yes.Text);
                var other=c.Players.Single(q=>q.Id==b.Other);
                other.ReturnDay=c.Day+1;
                c.SettleLeague24();
                Check(p.Team==c.Club && other.Team==b.Buyer && !c.LeagueBids24.Any() &&
                    c.Inbox.Any(x=>x.Subject=="Сделка закрыта" && x.Body.Contains("недоступен")),
                    "VHL conflict · registration cancelled before payment");
            }
        }

        [STAThread] static void Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            Check(!string.IsNullOrEmpty(Home) && Directory.Exists(Home) && Saves.FileFor(0).StartsWith(Home+Path.DirectorySeparatorChar),
                "isolated home");
            if(args.Length==0 || args.Contains("vhl"))Vhl();
            if(args.Length==0 || args.Contains("sales"))Sales();
            if(args.Length==0 || args.Contains("nhl"))Nhl();
        }
    }
}
