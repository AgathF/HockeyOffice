using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private to the career/host. The public player row carries only publication status.
    public sealed class Listing87
    {
        [XmlAttribute] public string Id, Player, Queue, Selected;
        [XmlAttribute] public int Owner, Start, Until, Minimum, Role, Interest, Last, Percent=100;
        [XmlAttribute] public bool Sale;
        public List<ListingBid87> Bids=new List<ListingBid87>();
        internal string Position=>Role==0?null:Career.FarmRoles[Role-1];
    }

    public sealed class ListingBid87
    {
        [XmlAttribute] public string Id, Other, Terms;
        [XmlAttribute] public int Buyer, Cash, Until, Negotiated;
        [XmlAttribute] public bool Rejected, Countered;
    }

    internal static partial class Rules23
    {
        static void RegisterListings87()
        {
            Add("post87",o=>Only(o,"tayrfc") && o.Confirm && (o.Years==7 || o.Years==28) &&
                (o.Arg=="sale" && o.Fee>=0 && Money(o.Fee) && o.Role==0 ||
                 o.Arg=="trade" && o.Fee==0 && o.Role>=0 && o.Role<=3),d=>d.Listings87(),Impact231.Public);
            Add("cancel87",o=>Only(o,"tbc") && o.Confirm && Id(o.Ref23),d=>d.Listings87(),Impact231.Public);
            Add("respond87",o=>Only(o,"tabfc") && o.Confirm && Id(o.Ref23) &&
                (o.Arg=="counter" ? o.Fee>0 && Money(o.Fee) : o.Fee==0 && (o.Arg=="accept" || o.Arg=="decline")),
                d=>d.Listings87(),Impact231.Roster);
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Listings87()=>own?game.ReplyListing87(p,o):invalid;
    }

    public partial class Career
    {
        public List<Listing87> Listings87=new List<Listing87>();
        public bool ShouldSerializeListings87()=>Listings87.Count>0;
        internal const string ListingSubject87="Отклики на объявление";

        internal static string MarketTag19(bool sale,bool managed,bool nhl)=>
            nhl?"На обмене":sale?"На продаже":managed?"На обмене":"Продажа / обмен";

        internal string AiTag19(Player p)=>MarketTag19(false,false,Nhl82.Is(p.Team));

        internal Listing87 Ad87(Player p)=>p==null || p.ListedUntil42<=Day ? null :
            Listings87.Find(a=>a.Player==p.Id && a.Owner==p.Team && a.Until==p.ListedUntil42 && a.Start>=p.ClubEntryDay);
        internal bool Advertised87(Player p)=>p.Team>=0 && p.ListedBy42==p.Team && p.ListedUntil42>Day && !Suspended16(p.Team) &&
            (p.ClubEntryDay<=p.ListedUntil42-28 || Ad87(p)!=null);

        bool Queued87(Listing87 a)=>a.Queue!=null && LeagueBids24.Any(x=>x.Id==a.Queue);
        string ListingIssue87(Player p,bool sale,bool settling=false)
        {
            if(p==null || p.Team!=Club || Suspended16(Club) || !Players.Contains(p) || p.Retired || p.InSystem || p.JuniorRights || p.Relief)
                return "Проверьте принадлежность контракта и место в основной команде.";
            if(p.WaiverUntil>0)return "Идёт процедура отказов. Дождитесь решения.";
            if(Reserved85(p.Id))return "Уже согласовано международное освобождение. Сначала отмените запрос.";
            if(!settling && LeagueBids24.Any(x=>x.Approved && x.All.Any(l=>l.Id==p.Id)))
                return "Игрок уже участвует в согласованной сделке. Дождитесь регистрации или отзовите заявку.";
            if(p.ReturnDay>Day)return "Игрок травмирован до "+DateOf(p.ReturnDay)+".";
            if(!RegistrationWindow42(Club,Date))return "Окно переходов закрыто. Дождитесь открытия рынка.";
            if(Nhl82.Is(Club))
            {
                if(TransferFreeze87(Date))return FreezeNote87;
                if(p.ClaimedYear87==CapYear82)return "Игрок получен с отказов. Обмен станет доступен 1 июля.";
                if(sale)return "Внутри НХЛ нельзя продать контракт за деньги. Предложите обмен игроками.";
                string clause=Rate82(p,CapYear82).Clause??"";
                if(clause.Contains("NTC") || clause.Contains("NMC"))return "На обмен нужно согласие игрока по NTC или NMC.";
                return p.ContractEnd41<=CapYear82 ? "Контракт истёк." : null;
            }
            // A KHL exchange carries the renewal to the receiving club.
            if(!sale && !Lower7(Club) && Available42(p,Club) && p.AffiliateId<=0 && p.ShortUntil<=Day)return null;
            return Block73(p,Club);
        }

        // Discount replaces (never compounds) the generic listing coefficient.
        // Count eligible clubs before filtering by the seller's reserve price.
        internal static int SellerPercent87(bool urgent,int demand)=>
            Math.Min(98,(urgent?65:80)+5*Math.Min(6,Math.Max(0,demand-1)));

        int ListingPrice87(Player p,int buyer,int raw)
        {
            var a=Ad87(p);
            if(a==null || !a.Sale || raw<=0)return raw;
            int price=Math.Max(1,raw*a.Percent/100);
            int counter=a.Bids.FirstOrDefault(b=>b.Buyer==buyer && !b.Rejected && b.Until>=Day)?.Negotiated??0;
            return Math.Min(raw,Math.Max(price,counter));
        }

        string Terms87(Player p)
        {
            if(p==null)return "-";
            string value=string.Join("/",p.Id,p.Team,p.ClubEntryDay,p.Wage,p.ContractEnd41,p.NextTerm41,p.NextWage41);
            if(!Nhl82.Is(p.Team))return p.Cut29==0 && p.NextCut29==0?value:value+"/"+p.Cut29+"/"+p.NextCut29;
            var pay=Rate82(p,CapYear82);
            return value+"/"+pay.Net+"/"+pay.Due+"/"+pay.Clause;
        }

        string Fingerprint87(Player p,Player back,int buyer)
        {
            string key=Terms87(p)+"|"+Terms87(back);
            if(Desk73(Club,buyer) && !Nhl82.Is(Club))
            {
                var d=back==null?Draft73(p,buyer):Draft73(back,Club,p);
                key+="|"+string.Join("/",d.Wage,d.Role,d.Years,d.ReturnWage,d.ReturnRole,d.ReturnYears);
            }
            return key;
        }

        string CheckBid87(Listing87 a,Player p,ListingBid87 b,bool settling=false)
        {
            if(b==null || b.Rejected || b.Until<Day || a.Until<=Day)return "Срок ответа истёк. Запросите новые условия.";
            if(a.Owner!=Club || a.Player!=p?.Id || Ad87(p)!=a || Managed(b.Buyer) || !Offices7.Contains(b.Buyer))
                return "Изменился владелец или контрагент. Согласуйте сделку заново.";
            var issue=ListingIssue87(p,a.Sale,settling);
            if(issue!=null)return issue;
            var back=b.Other==null?null:Players.Find(x=>x.Team==b.Buyer && x.Id==b.Other);
            if(!a.Sale && (back==null || back.Retired || back.Relief || back.ReturnDay>Day || back.WaiverUntil>0 ||
                Reserved85(back.Id)))return "Встречный игрок недоступен. Пересогласуйте обмен.";
            if(Fingerprint87(p,back,b.Buyer)!=b.Terms)return "Изменились условия договора или роль. Пересогласуйте сделку.";
            if(a.Sale)
            {
                var price=BuyingPrice(p,b.Buyer);
                if(!price.Available || price.Value<b.Cash)return "Покупатель пересмотрел потребность, цену или бюджет.";
                if(Desk73(Club,b.Buyer))
                {
                    var d=Draft73(p,b.Buyer);d.Fee=b.Cash;
                    return Check73(d).Reason;
                }
                return null;
            }
            if(Nhl82.Is(Club))
                return CanSwap82(p,back)??(SwapGain82(back,p)<.35?"Клуб больше не готов обменять игрока.":null);
            if(Desk73(Club,b.Buyer))
            {
                var d=Draft73(back,Club,p);d.Fee=-b.Cash;
                return Check73(d).Reason;
            }
            var q=Quote42(b.Buyer,new[]{back},new[]{p},-b.Cash);
            return q.Them?.Issue!=null?"Контрагент не подтвердил возможность регистрации.":
                q.Issue??(!q.Accepted?"Контрагент изменил требования к доплате.":null);
        }

        // The signed payment is always shown from the advertising manager's side.
        // Re-use the three registrars. A buyer never gets registered merely by bidding.
        Answer TakeBid87(Listing87 a,Player p,ListingBid87 b)
        {
            if(a.Sale)
            {
                if(Room!=null)return QueueDomestic42(new TransferRequest{Player=p.Id,Buyer=b.Buyer,Seller=Club,
                    Fee=b.Cash,Until=Day},sale:true);
                string sale=SellTo(p,b.Buyer);
                return p.Team==b.Buyer?Answer.Yes(sale):Answer.No(sale);
            }
            if(Nhl82.Is(Club))
            {
                string why=Swap82(p.Id,b.Other,"offer");
                return why==null?Answer.Yes("Обмен НХЛ зарегистрирован."):Answer.No(why);
            }
            var back=Players.Find(x=>x.Team==b.Buyer && x.Id==b.Other);
            if(Desk73(Club,b.Buyer))
            {
                var d=Draft73(back,Club,p);d.Fee=-b.Cash;
                return Submit24(ValueBid42(d),null);
            }
            var q=Quote42(b.Buyer,new[]{back},new[]{p},-b.Cash);
            if(Room!=null)return QueueExchange42(q);
            string result=Execute42(q);
            return p.Team==b.Buyer?Answer.Yes(result):Answer.No(result);
        }

        string SettlementIssue87(LeagueBid24 deal)
        {
            var a=Listings87.Find(x=>x.Queue==deal.Id);
            if(a==null)return null;
            var p=Players.Find(x=>x.Id==a.Player);
            return p==null?"Игрок сменил клуб. Запросите новые условия.":
                CheckBid87(a,p,a.Bids.Find(x=>x.Id==a.Selected),true);
        }

        internal Answer ReplyListing87(Player p,Order o)
        {
            lock(Transactions41)
            {
                var a=Ad87(p);
                if(o.Kind=="post87")
                {
                    bool sale=o.Arg=="sale";
                    string issue=ListingIssue87(p,sale);
                    if(issue!=null)return Answer.No(issue);
                    if(a!=null || Listed42(p))return Answer.No("Объявление уже открыто. Сначала снимите его.");
                    int length=o.Years;
                    while(length>1 && !RegistrationWindow42(Club,Date.AddDays(length-1)))length--;
                    ListForTrade42(p,true);
                    if(p.ListedUntil42<=Day)return Answer.No("Проверьте срок и статус контракта.");
                    Listings87.RemoveAll(x=>x.Player==p.Id);
                    a=new Listing87{Id=Wire.NewId(),Owner=Club,Player=p.Id,Sale=sale,Start=Day,
                        Until=Day+length,Minimum=o.Fee,Role=o.Role};
                    p.ListedUntil42=a.Until;
                    Listings87.Add(a);
                    Collect87(a,p);
                    return Answer.Yes(Headline87(a));
                }
                if(a==null)return Answer.No("Объявление уже закрыто или игрок сменил клуб.");
                if(Queued87(a))return Answer.No("Условия уже приняты. Дождитесь регистрации или отзовите заявку.");
                if(o.Kind=="cancel87")
                {
                    if(a.Id!=o.Ref23)return Answer.No("Объявление изменилось. Обновите окно.");
                    ListForTrade42(p,false);
                    return Answer.Yes("Объявление снято. Отклики по нему закрыты. Игрок остаётся в клубе.");
                }
                var b=a.Bids.Find(x=>x.Id==o.Ref23 && !x.Rejected && x.Until>=Day);
                if(b==null)return Answer.No("Условия изменились или срок предложения истёк. Обновите окно.");
                if(o.Arg=="decline")
                {
                    b.Rejected=true;
                    return Answer.Yes("Предложение отклонено. Остальные отклики сохранены.");
                }
                string blocked=CheckBid87(a,p,b);
                if(blocked!=null)return Answer.No(blocked);
                if(o.Arg=="counter")
                {
                    if(b.Countered || Nhl82.Is(Club))return Answer.No("Денежная контроферта недоступна.");
                    if(a.Sale)
                    {
                        if(o.Fee<=b.Cash)return Answer.No("Укажите цену выше предложенной.");
                        var ceiling=BuyingPrice(p,b.Buyer,false);
                        if(!ceiling.Available || o.Fee>ceiling.Value)
                            return Answer.No("Клуб отказался так повышать цену. Исходная оферта действует.");
                        b.Cash=b.Negotiated=o.Fee;
                    }
                    else
                    {
                        // Positive delta asks the partner for more cash or reduces our outlay.
                        int cash=b.Cash+o.Fee;
                        if(cash>10000 || cash>0 && Desk73(Club,b.Buyer))
                            return Answer.No("Для этой сделки проверьте предел и направление доплаты.");
                        var trial=new ListingBid87{Buyer=b.Buyer,Other=b.Other,Terms=b.Terms,Until=b.Until,Cash=cash};
                        if(CheckBid87(a,p,trial)!=null)
                            return Answer.No("Клуб отклонил встречную доплату. Исходные условия остаются в силе.");
                        b.Cash=cash;
                    }
                    b.Countered=true;b.Id=Wire.NewId();
                    return Answer.Yes("Встречные условия согласованы. "+Payment42(-b.Cash)+". Подтвердите сделку отдельно.");
                }
                if(a.Sale && BuyingPrice(p,b.Buyer).Value!=b.Cash)
                    return Answer.No("Покупатель пересмотрел цену. Получите актуальную оферту.");
                var result=TakeBid87(a,p,b);
                if(result.Ok && p.Team==Club)
                {
                    var pending=LeagueBids24.LastOrDefault(x=>x.Approved && x.Has(Club) && x.Has(b.Buyer) &&
                        x.All.Any(l=>l.Id==p.Id));
                    if(pending!=null){a.Queue=pending.Id;a.Selected=b.Id;}
                }
                return result;
            }
        }

        void ClearAds87(Player p)
        {
            if(Listings87.Count==0)return;
            foreach(var a in Listings87.Where(x=>x.Player==p.Id).ToArray())
            {
                Listings87.Remove(a);
                if(a.Bids.Count(b=>!b.Rejected && b.Until>=Day)>1)
                    MailTo(a.Owner,"Рынок","Другие отклики закрыты",p.Name+
                        " выбыл из переговоров. Остальным клубам потребуется заново согласовать условия.",Day,p.Id);
            }
        }
    }
}
