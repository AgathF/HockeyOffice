using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Stream6
    {
        internal string Name;
        internal long Revenue,Cost,Paid;
        internal long Profit => Revenue-Cost;
        internal long Cash => Revenue-Paid;
        internal void Add(long income,long cost,long? paid=null)
        {
            Revenue+=income;
            Cost+=cost;
            Paid+=paid??cost;
        }
    }

    internal sealed class Summary6
    {
        internal Stream6[] Rows=new[]{"Билеты и матч","Абонементы","Еда","Напитки","Парковка",
            "Мерч · арена","Интернет-магазин","Закупка на склад","Реклама клуба","Другие события"}
            .Select(s=>new Stream6{Name=s}).ToArray();
        internal long Sales => Rows.Sum(x=>x.Revenue);
        internal long Costs => Rows.Sum(x=>x.Cost);
        internal long Margin => Sales-Costs;
        internal long Cash => Rows.Sum(x=>x.Cash);
        internal long ClubFlow,In,Out;
        internal int Crowd,Games;

        internal void Add(ClubEntry e)
        {
            var r=e.Detail6;
            ClubFlow+=e.Net;
            long income=e.Founder+e.Region+e.League+e.Events+e.Passes+e.Tickets+e.Food+e.Drinks+e.Merch+
                e.Parking+e.Partners+Math.Max(0,e.DebtFlow)+Math.Max(0,e.FundFlow16)+Math.Max(0,e.Other);
            In+=income;
            Out+=income-e.Net;
            if(e.Capacity>0)
            {
                Games++; Crowd+=e.Crowd;
                long food=r?.FoodCost??0,drink=r?.DrinkCost??0,parking=r?.ParkCost??0;
                Rows[0].Add(e.Tickets,e.Costs-food-drink-parking+e.Settlement+e.Rent);
                Rows[2].Add(e.Food,food);
                Rows[3].Add(e.Drinks,drink);
                Rows[4].Add(e.Parking,parking);
            }
            Rows[1].Add(e.Passes,0);
            long handling=r?.Handling??0;
            Rows[r!=null && r.Web?6:5].Add(e.Merch,(r?.GoodsCost??0)+handling,handling);
            Rows[7].Add(0,0,r?.StockPaid??0);
            Rows[8].Add(e.Partners,(r?.Penalty??0)+(r!=null && r.Campaign?e.Costs:0));
            if(e.Events!=0) Rows[9].Add(e.Events,e.Costs);
        }
    }

    internal sealed class Return6
    {
        internal string Name;
        internal int Crowd;
        internal long Tickets,Goods,Wages,Fee;
        internal long Net => Tickets+Goods-Wages-Fee;
    }

    public partial class Career
    {
        internal int PassCount6(int t,int ticket,int discount)
        {
            var a=Accounts[t];
            var arena=Arena.All[t];
            double baseDemand=.23*arena.Demand*(.78+.004*a.Loyalty)*Market6.Factor(t);
            double seats=baseDemand*(.55+discount*.034)*Math.Exp(1-ticket/(double)arena.Ticket)
                *(1+.025*Market6.Reach(Interest6(t,Day)));
            return (int)Math.Min(Capacity(t)*.48,arena.Seats*seats);
        }

        internal Summary6 SummaryAt6(int t,int from,int until)
        {
            var result=new Summary6();
            foreach(var e in Accounts[t].Journal.Where(x=>x.Day>=from && x.Day<until)) result.Add(e);
            return result;
        }

        internal IEnumerable<Tuple<Fixture,int>> HomeDates6(int t)
        {
            foreach(var f in Fixtures7(t,SeasonYear).Where(f=>f.Home==t &&
                (f.Day>Day || (f.Day==Day && PendingFixtures)) && f.Day>Accounts[t].LastGate))
                yield return Tuple.Create(f,Nhl82.Is(t)?NhlStage82(f):1);
            if(Lower7(t))
            {
                var cup=NextCup73(t);
                if(cup!=null && Registry7.VSlot(cup.Home)==t && cup.Day>Accounts[t].LastGate)
                    yield return Tuple.Create(new Fixture{Day=cup.Day,Home=t,Away=Registry7.VSlot(cup.Away)},cup.Stage+1);
                yield break;
            }
            foreach(var s in (Nhl82.Is(t)?NhlBracket82(SeasonYear):Series).Where(s=>s.Champion()<0 && s.Venue()==t && s.NextDay()>=Day && s.NextDay()>Accounts[t].LastGate))
                yield return Tuple.Create(new Fixture {Day=s.NextDay(),Home=t,Away=s.Home==t?s.Away:s.Home},s.Stage);
        }

        internal ClubEntry Preview6(int t,Fixture f,int stage,int price=0,GateDemand demand=null,ClubAccount terms=null)
        {
            demand=demand??DemandFor(t,f.Away,f.Day);
            if(price==0) price=MatchPrice(t,f.Away,f.Day,stage,-1,demand);
            if(terms!=null) demand.Reserved6=terms.PassYear==SeasonYear?terms.PassCount:PassCount6(t,terms.Ticket,terms.Discount);
            return Gate(t,f.Away,f.Day,stage,false,terms,testPrice:price,demand:demand);
        }
        internal int WebDate6(int t) => Shop6(t).LastWeek<0 ? Day+1 : Math.Max(Day+1,Shop6(t).LastWeek+7);

        // No simulated match results. Use one virtual stock balance across all channels.
        internal Summary6 Remainder6(int t)
        {
            var a=Accounts[t]; var shop=Shop6(t);
            var result=new Summary6();
            var events=new List<ClubEntry>();
            int end=August(SeasonYear+1);
            foreach(var pair in HomeDates6(t)) events.Add(Preview6(t,pair.Item1,pair.Item2));
            for(int d=WebDate6(t);d<end;d+=7)
            {
                var e=new ClubEntry {Day=d,Detail6=new Receipt6()};
                Trade6(e,Basket6(t,d,AudienceWeb6(t,d),true,true),true);
                events.Add(e);
            }
            var stock=shop.Items.ToDictionary(x=>x,x=>x.Stock);
            foreach(var e in events.OrderBy(x=>x.Day).ThenByDescending(x=>x.Detail6.Web))
            {
                var r=e.Detail6;
                foreach(var line in r.Lines)
                {
                    var item=line.Item;
                    int missing=Math.Max(0,line.Demand-stock[item]);
                    if(missing>0 && shop.AutoStock && item.Active && !item.Manual && item.Markdown==0 && item.Retail>item.Unit+85)
                    {
                        r.StockPaid+=(long)missing*item.Unit;
                        stock[item]+=missing;
                    }
                    line.Quantity=Math.Min(stock[item],line.Demand);
                    stock[item]-=line.Quantity;
                }
                Trade6(e,r.Lines,r.Web);
                result.Add(e);
            }
            if(a.PassYear!=SeasonYear && Day<August(SeasonYear)+24) result.Rows[1].Add(PassSales(t,a.Discount),0);
            int months=0;
            for(var d=Date.AddDays(1);d<Fixture.Start.AddDays(end);d=d.AddDays(1))
                if(d.AddDays(1).Month!=d.Month) months++;
            result.Rows[8].Add(Active65?Finance65[t].Bills.Where(b=>b.Source=="ad" && b.Due<end).Sum(b=>b.Remaining):
                months*PartnerMonth6(t),0);
            return result;
        }

        // Common dates, form, posted prices, pass holders and advance receipts in all four cases.
        // Assume available stock and subtract cost of goods sold, never gross shirt sales.
        internal Return6[] Evaluate6(int t,Player player,int annualMillions,int compensationMillions)
        {
            int year=PayrollYear86(t),days=PayrollDays86(t,year);
            int remaining=Math.Min(days,Math.Max(0,(PayrollEnd86(t,year)-Date).Days-1));
            if(year!=SeasonYear) remaining=0;
            var rows=new[]{new Return6{Name="Без покупки"},new Return6{Name="Слабый интерес"},
                new Return6{Name="Ожидаемый"},new Return6{Name="Ажиотаж"}};
            var extras=new Item6[4];
            for(int i=1;i<4;i++)
            {
                rows[i].Wages=annualMillions*Million41*remaining/days;
                rows[i].Fee=Cost85(t,compensationMillions);
                extras[i]=new Item6 {Kind=1,Price=Market6.Prices[1],PlayerId=player.Id,Arrived=Day,
                    UnavailableUntil=player.ReturnDay,Fame=Math.Min(100,(int)Math.Round(Fame6(player,t)*new[]{0,.70,1,1.22}[i]))};
            }
            foreach(var pair in HomeDates6(t))
            {
                var f=pair.Item1; int stage=pair.Item2;
                var d=DemandFor(t,f.Away,f.Day);
                int price=MatchPrice(t,f.Away,f.Day,stage,-1,d);
                for(int i=0;i<rows.Length;i++)
                {
                    var x=extras[i];
                    double sum=Interest6(t,f.Day);
                    double away=Interest6(f.Away,f.Day);
                    if(x!=null)
                    {
                        sum+=Market6.Weight(x,f.Day);
                        if(player.Team==f.Away)
                        {
                            var current=Shop6(f.Away).Items.FirstOrDefault(z=>z.PlayerId==player.Id && z.Active);
                            if(current!=null) away-=Market6.Weight(current,f.Day);
                        }
                    }
                    var factors=new GateDemand {Home=Market6.Reach(sum),Away=Market6.Reach(away),Form=d.Form};
                    var e=Preview6(t,f,stage,price,factors);
                    var sales=Basket6(t,f.Day,e.Crowd,false,true,x);
                    rows[i].Crowd+=e.Crowd;
                    rows[i].Tickets+=e.Tickets;
                    rows[i].Goods+=sales.Sum(z=>z.Revenue-z.Cost);
                }
            }
            for(int d=WebDate6(t);d<August(SeasonYear+1);d+=7)
                for(int i=0;i<rows.Length;i++)
                    rows[i].Goods+=Basket6(t,d,AudienceWeb6(t,d),true,true,extras[i]).Sum(x=>x.Revenue-x.Cost-x.Quantity*85L);
            return rows;
        }
    }
}
