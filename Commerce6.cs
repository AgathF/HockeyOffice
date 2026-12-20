using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Currency identifies the display currency. Cash stays in ClubEntry units.
    public sealed class Commerce6
    {
        [XmlAttribute] public string Currency="RUB";
        [XmlAttribute] public int RosterDay=-1, Since, LegacyArenaUntil=-1, LastWeek=-1, LastReview=-1;
        [XmlAttribute] public bool DelegatePrices, DelegateDeals=true, AutoStock=true;
        [XmlElement("Item")] public List<Item6> Items=new List<Item6>();
        [XmlElement("Deal")] public List<Sponsor6> Deals=new List<Sponsor6>();
        [XmlElement("Log")] public List<string> Log=new List<string>();
        internal void Note(string line)
        {
            Log.Insert(0,line);
            if(Log.Count>12) Log.RemoveAt(Log.Count-1);
        }
    }

    public sealed class Item6
    {
        [XmlAttribute] public int Kind,Price,Stock,Markdown,Arrived=-1,Left=-1,Fame,Sold,Ordered,UnavailableUntil;
        [XmlAttribute] public string PlayerId,Label;
        [XmlAttribute] public bool Manual;
        [XmlElement("Month")] public List<Month6> Months=new List<Month6>();
        internal int Unit => Market6.Costs[Kind];
        internal int Retail => Math.Max(1,Price*(100-Markdown)/100);
        internal bool Active => Left<0;
        internal Month6 Month(int key)
        {
            var m=Months.LastOrDefault(x=>x.Key==key);
            if(m==null) Months.Add(m=new Month6 {Key=key});
            return m;
        }
    }

    public sealed class Month6
    {
        [XmlAttribute] public int Key,Bought,Arena,Online,LostGate,LostWeb;
        [XmlAttribute] public long SalesGate,SalesWeb;
    }

    // Analytics only. ClubEntry.Net stays the single source of cash postings.
    public sealed class Receipt6
    {
        [XmlAttribute] public int FoodUnits,Cups,FoodLimit,DrinkLimit,Lost,Expected;
        [XmlAttribute] public long FoodCost,DrinkCost,ParkCost,GoodsCost,StockPaid,Penalty,Handling,ExpectedGate;
        [XmlAttribute] public bool Web,Campaign;
        internal List<Sale6> Lines;
    }

    internal static class Market6
    {
        internal static readonly string[] Names={"Игровой свитер","Именной свитер","Футболка","Шарф","Сувенир"};
        internal static readonly int[] Prices={3200,4900,1650,990,490};
        internal static readonly int[] Costs={1580,2460,690,390,160};
        internal static readonly string[] Profiles={"Региональный","Средний","Крупный","Антикризисный"};
        // Catchment estimates in thousands, not official city populations.
        static readonly Dictionary<string,int> Markets=new Dictionary<string,int> {
            {"Санкт-Петербург",5600},{"Череповец",300},{"Ярославль",560},{"Казань",1300},
            {"Омск",1100},{"Екатеринбург",1550},{"Владивосток",600},{"Хабаровск",620},
            {"Астана",1500},{"Минск",2000},{"Москва",13200},{"Тольятти",660},
            {"Магнитогорск",410},{"Нижнекамск",240},{"Уфа",1150},{"Новосибирск",1630},
            {"Сириус",550},{"Нижний Новгород",1200},{"Челябинск",1180}
        };
        static readonly Dictionary<string,string> Origins=new Dictionary<string,string> {
            {"zykov","Санкт-Петербург"},{"khl25400","Ярославль"},{"khl16365","Казань"}
        };
        static readonly HashSet<string> Captains=new HashSet<string>(
            LeagueData.ReadRows("PlayerContext.csv").Where(x=>x[1]=="captain").Select(x=>x[0]));
        internal static int Population(int t) => Markets.TryGetValue(Arena.All[t].City,out int x)?x:800;
        internal static bool Local(string id,int t) => Origins.TryGetValue(id,out string city) && Arena.All[t].City==city;
        internal static bool Captain(string id) => Captains.Contains(id);
        internal static double Factor(int t)
        {
            int rivals=Arena.All.Take(t<Registry7.First?Registry7.First:Arena.All.Length).Count(a=>a.City==Arena.All[t].City)-1;
            return Math.Max(.88,Math.Min(1.13,1+.052*Math.Log(Population(t)/800.0)-.035*rivals));
        }
        internal static double Heat(int fame,int elapsed) => elapsed<0?0:Math.Max(0,fame-43)*.85*Math.Exp(-elapsed/36.0);
        internal static double Appeal(Item6 x,int day)
        {
            if(!x.Active) return x.Fame*(.08+.21*Math.Exp(-Math.Max(0,day-x.Left)/32.0));
            return x.Fame+(x.Arrived<0?0:Heat(x.Fame,day-x.Arrived));
        }
        internal static double Weight(Item6 x,int day) => Math.Pow(Math.Max(0,Appeal(x,day)-22)/62,2.4)
            *(x.UnavailableUntil>day ? .35 : 1);
        internal static double Reach(double sum) => 4*(1-Math.Exp(-Math.Max(0,sum)/3));
        internal static int Key(int day)
        {
            var d=Fixture.Start.AddDays(day);
            return d.Year*100+d.Month;
        }
    }

    public partial class Career
    {
        internal Commerce6 Shop6(int t)
        {
            var a=Accounts[t];
            string currency=Nhl82.Is(t)?"USD":"RUB";
            if(a.Retail6!=null)
            {
                // RC4 labelled every store RUB. No historic numeric value is rescaled.
                a.Retail6.Currency=currency;
                return a.Retail6;
            }
            // Do not pay anything or infer historical inventory when loading a pre-G6 career.
            var book=new Commerce6 {Currency=currency,Since=Day,LegacyArenaUntil=a.Started?SeasonYear:-1,
                AutoStock=!Managed(t),DelegateDeals=!Managed(t)};
            foreach(int k in new[]{0,2,3,4}) book.Items.Add(new Item6 {Kind=k,Label=Market6.Names[k],
                Price=k==0?a.Shirt:Market6.Prices[k]});
            a.Retail6=book;
            return book;
        }

        // Public results and context only. No overall, potential or salary.
        internal int Fame6(Player p,int team,Item6 item=null)
        {
            int age=p.AgeIn(SeasonYear);
            double games=0,production=0;
            if(PreviousRegular.TryGetValue(p.Id,out string[] row))
            {
                games=int.Parse(row[7]);
                production=Math.Min(37,int.Parse(row[4])*(p.Position=="Защитник" ? .92 : .64));
            }
            else if(PreviousKeepers.TryGetValue(p.Id,out MarketRecord keeper))
            {
                games=keeper.Games;
                production=Math.Max(0,Math.Min(37,games*.52+keeper.Performance(p)));
            }
            double history=Math.Exp(-.42*Math.Max(0,SeasonYear-2026));
            double value=9+Math.Max(0,Math.Min(10,(age-18)*.9))-Math.Max(0,age-36)*1.1;
            value+=history*(Math.Min(10,games*.16)+production+(Market6.Captain(p.Id)?7:0));
            if(SeasonYear>2026)
                value+=Math.Min(11,p.LastSeasonGames*.2)+Math.Max(0,Math.Min(27,8+1.6*p.LastSeasonPerformance));
            if(marketRecords.TryGetValue(p.Id,out MarketRecord now))
                value+=Math.Min(7,now.Games*.14)+Math.Max(-5,Math.Min(16,now.Performance(p)*1.3));
            value+=Math.Min(17,StartingCups[p.Id].Concat(p.CareerCups).Distinct().Count()*7);
            value+=Math.Min(20,Seasons5.Sum(s=>s.Prizes.Count(x=>x.Player && !x.Medal && x.Id==p.Id))*7);
            if(Market6.Local(p.Id,team)) value+=7;
            if(item!=null)
            {
                value+=Math.Min(9,Math.Max(0,Day-Math.Max(0,item.Arrived))/110.0);
                value+=Math.Min(7,Math.Log(1+item.Sold)*1.05);
            }
            return Math.Max(1,Math.Min(100,(int)Math.Round(value)));
        }

        internal void RefreshShop6(int t)
        {
            var shop=Shop6(t);
            if(Games.Count==0 || Games[Games.Count-1].Period==3) ReadNewMarketResults();
            var players=Players.Where(p=>p.Team==t && !p.Retired && !p.InSystem && !p.JuniorRights)
                .GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>g.First());
            bool markdown=shop.AutoStock && (!Managed(t) || shop.DelegatePrices);
            var named=shop.Items.Where(x=>x.Kind==1).ToDictionary(x=>x.PlayerId);
            foreach(var x in named.Values)
            {
                if(players.ContainsKey(x.PlayerId) || !x.Active) continue;
                x.Left=Day;
                if(markdown && !x.Manual) SetRetail232(Accounts[t],x,x.Price,35);
                if(x.Stock>0) shop.Note(DateOf(Day)+" · "+x.Label+" ушёл. На складе "+x.Stock+" шт.");
            }
            foreach(var p in players.Values)
            {
                if(!named.TryGetValue(p.Id,out Item6 item))
                {
                    bool arrival=shop.RosterDay>=0 && p.ClubEntryDay>=shop.Since && (p.Signed || p.ClubEntryDay>0);
                    item=new Item6 {Kind=1,Price=Market6.Prices[1],PlayerId=p.Id,Label=p.Name,
                        Arrived=arrival?p.ClubEntryDay:-1};
                    shop.Items.Add(item);
                }
                else if(!item.Active)
                {
                    if(p.ClubEntryDay>item.Left && Day-item.Left>14) item.Arrived=p.ClubEntryDay;
                    item.Left=-1;
                    if(markdown && !item.Manual) SetRetail232(Accounts[t],item,item.Price,0);
                }
                item.Fame=Fame6(p,t,item);
                item.UnavailableUntil=p.ReturnDay;
            }
            shop.RosterDay=Day;
        }

        internal double Interest6(int t,int day)
        {
            var shop=Accounts[t].Retail6;
            return shop==null?0:shop.Items.Where(x=>x.Kind==1 && x.Active).Sum(x=>Market6.Weight(x,day));
        }
        internal int Profile6(int t)
        {
            var a=Accounts[t];
            if(Money(t)<0 || a.RedDays>7 || Money(t)-a.Debt<Reserve(t)*Million41/2) return 3;
            var p=ProfileFor(t);
            double budget=AnnualSupport(t)/1e6+Capacity(t)*Arena.All[t].Demand*Arena.All[t].Ticket*28/1e6;
            return budget>=1250 || p.Media>=88 ? 2 : budget<1010 || p.Media<60 ? 0 : 1;
        }
        internal double QuickValue6(Player p,int t)
        {
            if(p==null || Accounts==null || Accounts[t]?.Retail6==null) return 0;
            double own=Interest6(t,Day), add=Market6.Weight(new Item6{Fame=Fame6(p,t)},Day);
            if(p.Team==t) own=Math.Max(0,own-add);
            double change=Market6.Reach(own+add)-Market6.Reach(own);
            var arena=Arena.All[t];
            return change*HomeCount7(t)*Capacity(t)*arena.Demand*(.028*arena.Ticket*(1-.65*arena.Demand)+4.8)/1e6;
        }
    }
}
