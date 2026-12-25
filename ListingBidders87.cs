using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        ListingBid87 Respondent87(Listing87 a,Player p,int buyer)
        {
            bool nhl=Nhl82.Is(Club);
            if(a.Sale)
            {
                var price=BuyingPrice(p,buyer,false);
                if(!price.Available)return null;
                if(Desk73(Club,buyer))
                {
                    var d=Draft73(p,buyer);d.Fee=price.Value;
                    if(!Check73(d).Accepted)return null;
                }
                return new ListingBid87{Buyer=buyer,Cash=price.Value};
            }
            // Shortlist by need and deployment, then check the exact two contracts.
            bool league=!nhl && Desk73(Club,buyer);
            var team=Players.Where(x=>x.Team==buyer && !x.Relief && !x.Retired && !x.InSystem).ToArray();
            int Depth(string position)=>team.Count(x=>x.Position==position && x.ReturnDay<=Day)-RoleSlots(position);
            // Repeated listings in the same week see the same search plans.
            // A legal swap alone does not mean the club is shopping.
            var gm=Office62(buyer).Manager;
            int shortage=Math.Min(2,Math.Max(-2,1-Depth(p.Position)));
            int search=15+Math.Max(4,(gm.Activity+gm.Trade)/9+3*shortage);
            if(Health.Risk("search87/"+buyer+"/"+p.Position+"/"+(Day/7))>search)return null;
            double merit=nhl?0:Rank419(p,buyer);
            var pool=team.Where(x=>(a.Role==0 || x.Position==a.Position) && !x.JuniorRights && x.WaiverUntil==0 &&
                x.ReturnDay<=Day && !Reserved85(x.Id) && (p.Position==x.Position || Depth(x.Position)>0) &&
                (nhl ? x.ContractEnd41>CapYear82 : Available42(x,buyer) && FitsRoster62(buyer,p,x)))
                .Select(x=>new{Player=x,Gain=nhl ? SwapGain82(x,p):merit-Rank419(x,buyer)})
                .Where(x=>x.Gain>=(nhl?.35:-2) && x.Gain<9)
                .OrderBy(x=>Math.Abs(x.Gain-1.6)+.6*Math.Max(0,Depth(p.Position)-Depth(x.Player.Position)))
                .ThenBy(x=>x.Player.Id,StringComparer.Ordinal).Take(3);
            foreach(var pick in pool)
            {
                var q=pick.Player;
                int fee=0;
                if(nhl)
                {
                    if(CanSwap82(p,q)!=null)continue;
                }
                else if(league)
                {
                    if(Block73(q,buyer)!=null)continue;
                    var d=Draft73(q,Club,p);
                    if(d.Fee>15 || !Check73(d).Accepted)continue;
                    fee=d.Fee;
                }
                else
                {
                    var deal=Quote42(buyer,new[]{q},new[]{p},0);
                    if(deal.Us==null || deal.Minimum>15)continue;
                    fee=Math.Max(-40,deal.Minimum);
                    if(!Quote42(buyer,new[]{q},new[]{p},fee).Accepted)continue;
                }
                return new ListingBid87{Buyer=buyer,Other=q.Id,Cash=-fee};
            }
            return null;
        }

        void Collect87(Listing87 a,Player p)
        {
            if(a.Bids.Count!=0 || Queued87(a))return;
            a.Last=Day;a.Percent=100;
            var options=Playing16.Where(t=>!Managed(t) && Nhl82.Is(t)==Nhl82.Is(Club) && RegistrationWindow42(t,Date))
                .Select(t=>Respondent87(a,p,t)).Where(b=>b!=null).ToArray();
            a.Interest=options.Length;
            a.Percent=SellerPercent87(a.Until-a.Start<=7,a.Interest);
            foreach(var b in options.OrderByDescending(x=>x.Cash).ThenBy(x=>x.Buyer))
            {
                Player back=b.Other==null?null:Players.Find(x=>x.Id==b.Other);
                if(a.Sale)
                {
                    b.Cash=ListingPrice87(p,b.Buyer,b.Cash);
                    if(b.Cash<a.Minimum)continue;
                }
                else if(Nhl82.Is(Club))
                {
                    // NMC/NTC and the cap are still checked by CanSwap82. No cash changes hands.
                    if(SwapGain82(back,p)<.35+(100-a.Percent)*.03)continue;
                }
                else
                {
                    // A trade concession changes one signed payment, never player ratings.
                    b.Cash-=(int)Math.Round(Math.Min(30,Math.Max(1,p.Wage))*(100-a.Percent)/100m);
                }
                b.Id=Wire.NewId();b.Until=Math.Min(a.Until-1,Day+5);
                b.Terms=Fingerprint87(p,back,b.Buyer);
                if(CheckBid87(a,p,b)==null)a.Bids.Add(b);
                if(a.Bids.Count==8)break;
            }
            MailTo(Club,"Рынок",ListingSubject87,p.Name+" · "+Headline87(a)+
                "\r\nДвойной щелчок по письму открывает условия и сравнение. Без вашего согласия перехода не будет.",Day,p.Id);
        }

        internal void ListingsDay87()
        {
            foreach(var a in Listings87.Where(x=>x.Owner==Club).ToArray())
            {
                var p=Players.Find(x=>x.Id==a.Player && x.Team==Club);
                if(Queued87(a))continue;
                if(a.Until<=Day || p==null || Ad87(p)!=a || !RegistrationWindow42(Club,Date) || p.WaiverUntil>0)
                {
                    if(p!=null && p.ListedUntil42==a.Until)p.ListedUntil42=0;
                    Listings87.Remove(a);
                    MailTo(Club,"Рынок","Объявление закрыто",(p?.Name??a.Player)+" · "+
                        (a.Until<=Day?"истёк срок публикации.":"изменилась регистрация или закрылось окно."),Day,a.Player);
                    continue;
                }
                if(Day-a.Last<7 || ListingIssue87(p,a.Sale)!=null)continue;
                a.Bids.Clear();
                Collect87(a,p);
            }
        }

        internal string Headline87(Listing87 a)=>(a.Sale?"Продажа · от "+a.Minimum+" млн ₽":"Обмен · "+(a.Position??"любое амплуа"))+
            " до "+DateOf(a.Until-1)+" включительно. Заинтересовано клубов · "+a.Interest+
            ". Действующих предложений · "+a.Bids.Count(b=>!b.Rejected && b.Until>=Day)+
            (Queued87(a)?". Ожидается регистрация.":".");
    }
}
