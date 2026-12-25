using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Rates232
    {
        internal const int TicketMin=200,TicketMax=10000,FoodMin=100,FoodMax=1500,DrinkMin=50,DrinkMax=1000,
            ParkingMin=50,ParkingMax=3000,DiscountMax=35,ShirtMin=1000,ShirtMax=15000;
        internal readonly int Ticket,Food,Drink,Parking,Strategy,Discount;
        internal Rates232(int ticket,int food,int drink,int parking,int strategy,int discount)
        {
            Ticket=ticket; Food=food; Drink=drink; Parking=parking; Strategy=strategy; Discount=discount;
        }
        internal static Rates232 From(ClubAccount a,int? strategy=null,int? discount=null) =>
            new Rates232(a.Ticket,a.Food,a.Drink,a.ParkingFee,strategy??a.PricePlan,discount??a.Discount);
        internal void Write(ClubAccount a)
        {
            a.Ticket=Ticket; a.Food=Food; a.Drink=Drink; a.ParkingFee=Parking;
            a.PricePlan=Strategy; a.Discount=Discount;
        }
    }

    internal sealed class GateQuote232
    {
        internal int Passes,Games;
        internal long Package,Sales;
        internal ClubEntry Match;
    }

    // Short-lived local binding. Only the projected ClubRow23 is shared outside Career.
    internal sealed class Product232
    {
        internal Item6 Item;
        internal int ArenaDemand,WebDemand,Arena,Online,Bought,Lost;
        internal long GateSales,WebSales;
        internal long GateMargin=>GateSales-(long)Arena*Item.Unit;
        internal long WebMargin=>WebSales-(long)Online*(Item.Unit+85);
    }

    public partial class Career
    {
        internal Product232[] Products232(ClubActor232 actor)
        {
            if(!CanRead232(actor))return null;
            int t=actor.Team, day=WebDate6(t);
            var next=HomeDates6(t).FirstOrDefault();
            var web=Basket6(t,day,AudienceWeb6(t,day),true,true).ToDictionary(x=>x.Item,x=>x.Demand);
            var gate=next==null?null:Preview6(t,next.Item1,next.Item2).Detail6.Lines.ToDictionary(x=>x.Item,x=>x.Demand);
            int start=SeasonYear*100+8;
            return Shop6(t).Items.Where(x=>x.Active || x.Stock>0 || x.Months.Any(m=>m.Key>=start))
                .OrderBy(x=>x.Kind==1?10:x.Kind).ThenByDescending(x=>x.Active?Market6.Appeal(x,Day):0)
                .ThenBy(x=>x.Label).Select(x=>{
                    var period=x.Months.Where(m=>m.Key>=start).ToArray();
                    return new Product232 { Item=x,ArenaDemand=gate!=null && gate.ContainsKey(x)?gate[x]:0,
                        WebDemand=web.ContainsKey(x)?web[x]:0,Arena=period.Sum(m=>m.Arena),Online=period.Sum(m=>m.Online),
                        Bought=period.Sum(m=>m.Bought), Lost=period.Sum(m=>m.LostGate+m.LostWeb),
                        GateSales=period.Sum(m=>m.SalesGate), WebSales=period.Sum(m=>m.SalesWeb) };
                }).ToArray();
        }

        internal static bool ImpactCandidate232(Player p,int team) => p!=null && !p.Retired && !p.InSystem &&
            !p.JuniorRights && !p.Relief && p.Team!=team && p.Team<Hockey.Clubs.Length;
        internal Return6[] Impact232(ClubActor232 actor,Player p,int salary,int fee)
        {
            if(!CanRead232(actor) || !ImpactCandidate232(p,actor.Team) || !Players.Contains(p) ||
               salary<0 || salary>500 || fee<0 || fee>2000 ||
               fee>0 && Nhl82.Is(actor.Team) && !Outside85(p,actor.Team))return null;
            return Evaluate6(actor.Team,p,salary,fee);
        }

        string RateIssue232(int t,Rates232 v)
        {
            if(v==null || v.Ticket<Rates232.TicketMin || v.Ticket>Rates232.TicketMax ||
               v.Food<Rates232.FoodMin || v.Food>Rates232.FoodMax || v.Drink<Rates232.DrinkMin ||
               v.Drink>Rates232.DrinkMax || v.Parking<Rates232.ParkingMin || v.Parking>Rates232.ParkingMax ||
               v.Strategy<0 || v.Strategy>=PricePlans.Length || v.Discount<0 || v.Discount>Rates232.DiscountMax)
                return "Проверьте диапазоны цен, скидку и режим продаж.";
            var a=Accounts[t];
            return a.PassYear==SeasonYear && v.Discount!=a.Discount?"Абонементы уже проданы. Скидка зафиксирована.":null;
        }

        internal ClubResult232 Prices232(ClubActor232 actor,Rates232 rates,bool apply,int? shirt=null,bool? auto=null)
        {
            return Decide232(actor,apply,t=>{
                string issue=RateIssue232(t,rates);
                if(issue!=null)return Denied232(issue);
                var a=Accounts[t];
                var shop=a.Retail6;
                var jersey=shop?.Items.FirstOrDefault(x=>x.Kind==0);
                if(shop==null || actor.Automatic && (auto.HasValue || shirt.HasValue))
                    return Denied232("Проверьте доступ к коммерческому отделу.");
                if(shirt.HasValue && (jersey==null || !ValidRetail232(0,shirt.Value)))
                    return Denied232("Цена игрового свитера от 1 000 до 15 000 ₽.");
                return Plan232("Билет "+ClubMoney86.Cash(t,rates.Ticket)+" · "+PricePlans[rates.Strategy]+" · питание "+ClubMoney86.Cash(t,rates.Food)+
                    " / "+ClubMoney86.Cash(t,rates.Drink)+"."+(auto==true?" Отдел сможет пересматривать цены.":""),()=>{
                        rates.Write(a);
                        if(auto.HasValue) shop.DelegatePrices=auto.Value;
                        if(shirt.HasValue) SetRetail232(a,jersey,shirt.Value,jersey.Markdown);
                    });
            },Delegation232.Prices);
        }

        internal ClubResult232 Strategy232(ClubActor232 actor,int strategy,bool apply)
        {
            lock(Transactions41)
            {
                if(!CanAct232(actor,Delegation232.Prices,false))return ClubResult232.Refuse("Нет права менять цены.");
                return Prices232(actor,Rates232.From(Accounts[actor.Team],strategy),apply);
            }
        }

        // Round once after multiplying by the number sold, as in the actual posting.
        internal long PassRevenue232(int t,int ticket,int discount,int count) =>
            (long)count*HomeCount7(t)*ticket*(100-discount)/100;

        internal GateQuote232 GateForecast232(ClubActor232 actor,Rates232 rates,bool withMatch=true)
        {
            if(!CanRead232(actor) || RateIssue232(actor.Team,rates)!=null)return null;
            int t=actor.Team;
            var terms=Accounts[t].Preview63();
            rates.Write(terms);
            var next=withMatch?HomeDates6(t).FirstOrDefault():null;
            bool sold=terms.PassYear==SeasonYear;
            int count=sold?terms.PassCount:PassCount6(t,rates.Ticket,rates.Discount);
            return new GateQuote232 { Passes=count, Games=HomeCount7(t), Package=PassRevenue232(t,rates.Ticket,rates.Discount,1),
                Sales=sold?terms.Journal.Where(e=>e.Day>=August(SeasonYear)).Sum(e=>e.Passes):PassRevenue232(t,rates.Ticket,rates.Discount,count),
                Match=next==null?null:Preview6(t,next.Item1,next.Item2,rates.Ticket,null,terms) };
        }

        internal static int MinRetail232(int kind) => kind==0?Rates232.ShirtMin:100;
        internal static int MaxRetail232(int kind) => kind==0?Rates232.ShirtMax:30000;
        static bool ValidRetail232(int kind,int price) => price>=MinRetail232(kind) && price<=MaxRetail232(kind);
        static void SetRetail232(ClubAccount a,Item6 item,int price,int markdown)
        {
            item.Price=price; item.Markdown=markdown;
            if(item.Kind==0)a.Shirt=price;
        }

        internal ClubResult232 Merchandise232(ClubActor232 actor,Item6 item,int price,int markdown,
            int units,bool manual,bool apply)
        {
            // A stock mandate cannot edit price/markdown. A pricing mandate cannot buy a batch.
            var scope=units>0?Delegation232.Stock:Delegation232.Prices;
            return Decide232(actor,apply,t=>{
                var a=Accounts[t];
                if(item==null || a.Retail6?.Items.Contains(item)!=true ||
                   item.Kind<0 || item.Kind>=Market6.Prices.Length)return Denied232("Товар недоступен.");
                if(!ValidRetail232(item.Kind,price) || markdown<0 || markdown>80)
                    return Denied232("Проверьте цену и уценку товара.");
                if(units<0 || units>10000 || units>0 && item.Stock>50000-units)
                    return Denied232("Проверьте размер партии и остаток.");
                if(actor.Automatic && (manual || item.Manual || markdown!=item.Markdown ||
                   units>0 && (price!=item.Price || markdown!=0)))
                    return Denied232("Ручная позиция или условия вне поручения.");
                if(units>0 && (!item.Active || item.Kind==1 && !Players.Any(p=>p.Id==item.PlayerId &&
                        p.Team==t && !p.InSystem && !p.Retired && !p.JuniorRights)))
                    return Denied232("Повторный тираж недоступен. Проверьте состав.");
                long cost=(long)units*item.Unit;
                if(cost>0 && cost>Available14(t))return Denied232("Недостаточно денег. Партия не оплачена.");
                return Plan232(units==0?"Условия продажи сохранены.":
                    item.Label+" · "+units+" шт. · оплата "+ClubMoney86.Cash(t,cost)+".",()=>{
                    if(units>0)
                    {
                        Post(t,new ClubEntry {Day=Day,Costs=cost,Description="Склад · "+item.Label+" × "+units,
                            Detail6=new Receipt6 {StockPaid=cost}});
                        item.Stock+=units; item.Ordered+=units;
                        item.Month(Market6.Key(Day)).Bought+=units;
                    }
                    SetRetail232(a,item,price,markdown);
                    item.Manual=manual;
                },-cost);
            },scope);
        }

        internal ClubResult232 Campaign232(ClubActor232 actor,bool apply)
        {
            return Decide232(actor,apply,t=>{
                const long cost=3000000;
                if(Accounts[t].Campaign!=0 || Available14(t)<cost)return Denied232("Проверьте баланс и срок кампании.");
                return Plan232("Реклама ближайших трёх домашних матчей · 3 млн ₽.",()=>{
                    Accounts[t].Campaign=3;
                    Post(t,new ClubEntry {Day=Day,Costs=cost,Detail6=new Receipt6 {Campaign=true},
                        Description="Реклама • три домашних матча"});
                },-cost);
            });
        }

        internal ClubResult232 Sponsor232(ClubActor232 actor,Sponsor6 quote,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(Suspended16(t) || quote==null || Accounts[t].Retail6==null)return Denied232("Предложение недоступно.");
                var d=Offers6(t).FirstOrDefault(x=>x.Slot==quote.Slot && x.Name==quote.Name && x.Target==quote.Target
                    && x.Annual==quote.Annual && x.Until==quote.Until && x.Start==quote.Start && x.From==quote.From);
                if(d==null)return Denied232("Условия изменились или место уже занято.");
                string note=d.Location+" · "+d.Name+" до июля "+(d.Until+1)+".";
                return Plan232(note,()=>{
                    var shop=Accounts[t].Retail6;
                    shop.Deals.Add(d);
                    if(Active65)Signed65(t,d);
                    if(d.Slot==0 && d.From==SeasonYear) Activate6(t,d);
                    shop.Note(DateOf(Day)+" · "+note);
                },until:August(d.Until+1)-1);
            },Delegation232.Sponsors);
        }

        // Retained only for old careers/tools which still select the pre-G6 general partner.
        internal ClubResult232 LegacyPartner232(ClubActor232 actor,int kind,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var a=Accounts[t];
                if(Active65 || a.Agreement>=0 || kind<0 || kind>2 || a.Retail6.Deals.Any(x=>x.Slot==0 && x.Until>=SeasonYear))
                    return Denied232("Контракт уже подписан или недоступен.");
                long guarantee=PartnerBase(t,kind);
                int year=SeasonYear+(kind==1?2:1);
                return Plan232("Генеральный партнёр до июля "+(year+1)+" г.",()=>{
                    a.Guaranteed=guarantee; a.Agreement=kind; a.ThroughSeason=year;
                },until:August(year+1)-1);
            },Delegation232.Sponsors);
        }
    }
}
