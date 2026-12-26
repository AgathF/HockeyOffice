using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Sale6
    {
        internal Item6 Item;
        internal int Demand,Quantity;
        internal long Revenue => (long)Quantity*Item.Retail;
        internal long Cost => (long)Quantity*Item.Unit;
    }

    public partial class Career
    {
        internal int AudienceWeb6(int t,int day)
        {
            int m=Fixture.Start.AddDays(day).Month;
            double season=m==12?1.55:m==8?1.25:m==6||m==7 ? .54 : 1;
            return (int)(Arena.All[t].Seats*Arena.All[t].Demand*Market6.Factor(t)*(.16+.002*Accounts[t].Loyalty)
                *(.65+ProfileFor(t).Media*.005)*season);
        }

        // Named products compete for one share of a finite pool per channel.
        internal List<Sale6> Basket6(int t,int day,int audience,bool web,bool supplied=false,Item6 extra=null,ClubAccount venue=null)
        {
            var shop=Shop6(t);
            var catalog=extra==null?shop.Items:shop.Items.Where(x=>x.PlayerId!=extra.PlayerId).Concat(new[]{extra}).ToList();
            var active=catalog.Where(x=>x.Kind==1 && x.Active).OrderByDescending(x=>Market6.Appeal(x,day))
                .ThenBy(x=>x.PlayerId,StringComparer.Ordinal).Take(6).ToList();
            var items=catalog.Where(x=>x.Kind!=1 || active.Contains(x) || x.Stock>0 || (x.Active && x.Manual)).ToList();
            double heat=Market6.Reach(Interest6(t,day)+(extra==null?0:Market6.Weight(extra,day)));
            double buyers=audience*(web ? .047 : .032)*(1+.12*heat)*(.78+.004*Accounts[t].Loyalty);
            if(!web) buyers*=1+.15*Gain63((venue??Accounts[t]).Site63.Level[Plan63.Store]);
            double[] shares=web?new[]{.19,.34,.21,.13,.13}:new[]{.16,.22,.19,.22,.21};
            double names=items.Where(x=>x.Kind==1).Sum(x=>NameWeight6(x,day));
            var lines=new List<Sale6>();
            var demand=new List<double>();
            foreach(var x in items)
            {
                double share=shares[x.Kind];
                if(x.Kind==1) share*=NameWeight6(x,day)/Math.Max(1.0,names);
                demand.Add(buyers*share*Math.Exp(1.52*(1-(double)x.Retail/Market6.Prices[x.Kind])));
            }
            double limit=Math.Min(1,audience*(web ? .084 : .057)/Math.Max(1,demand.Sum()));
            double pending=0;
            for(int j=0;j<items.Count;j++)
            {
                var item=items[j];
                pending+=demand[j]*limit;
                int units=(int)Math.Round(pending);
                pending-=units;
                lines.Add(new Sale6 {Item=item,Demand=units,Quantity=supplied?units:Math.Min(units,item.Stock)});
            }
            return lines;
        }

        static double NameWeight6(Item6 x,int day)
        {
            double appeal=Market6.Appeal(x,day);
            return x.Active ? .03+Math.Pow(appeal/65,3) : .016+.18*appeal/65;
        }
        static void Trade6(ClubEntry e,List<Sale6> lines,bool web)
        {
            var r=e.Detail6;
            r.Lines=lines;
            r.Web=web;
            r.Lost=lines.Sum(x=>x.Demand-x.Quantity);
            r.GoodsCost=lines.Sum(x=>x.Cost);
            e.Merch=lines.Sum(x=>x.Revenue);
            e.Costs-=r.Handling;
            r.Handling=web?lines.Sum(x=>x.Quantity)*85L:0;
            e.Costs+=r.Handling;
        }

        // Called only inside the once-per-date guards, never by a forecast.
        void Deliver6(ClubEntry e)
        {
            var r=e.Detail6;
            if(r?.Lines==null) return;
            foreach(var s in r.Lines)
            {
                if(s.Demand==0) continue;
                var item=s.Item;
                var m=item.Month(Market6.Key(e.Day));
                item.Stock-=s.Quantity;
                item.Sold+=s.Quantity;
                if(r.Web)
                {
                    m.Online+=s.Quantity;
                    m.SalesWeb+=s.Revenue;
                    m.LostWeb+=s.Demand-s.Quantity;
                }
                else
                {
                    m.Arena+=s.Quantity;
                    m.SalesGate+=s.Revenue;
                    m.LostGate+=s.Demand-s.Quantity;
                }
            }
            r.Lines=null;
        }

        internal string Order6(int t,Item6 item,int units,bool department=false)
        {
            if(item==null || units<=0)return "Проверьте размер партии и товар.";
            return Merchandise232(department?Computer232(t):Legacy232(t),item,item.Price,item.Markdown,
                units,item.Manual,true).Text;
        }
        internal long StockValue6(int t) => Shop6(t).Items.Sum(x=>(long)x.Stock*x.Unit);

        void Restock6(int t,int profile)
        {
            var shop=Shop6(t);
            if(!shop.AutoStock && Managed(t)) return;
            long surplus=Money(t)-Reserve(t)*Million41-Accounts[t].Debt/8-Accounts[t].Unpaid73;
            if(surplus<=0) return;
            long free=Forecast41(t).Free;
            if(!Managed(t) && !Nhl82.Is(t) && Office62(t).Board17?.Crisis==true)return;
            long budget=Math.Min(surplus/8,Math.Min(free/12+Math.Min(450000,surplus/50),
                new long[]{1650000,3200000,6000000,450000}[profile]));
            // Weekly replenishment is short-cycle working capital. Protect the
            // next payroll, including bids, without blocking a profitable sale
            // on the basis of an unsigned annual subsidy.
            if(Active65 && !Nhl82.Is(t) && budget>0)budget=Math.Min(budget,Project65(t,35).Plan.Free);
            if(budget<=0) return;
            // Use the club's own schedule. Commerce runs before today's fixtures.
            int games=Fixtures7(t,SeasonYear).Count(f=>f.Home==t && f.Day>=Day && f.Day<Day+7 && f.Day>Accounts[t].LastGate);
            games+=HomeDates6(t).Count(x=>x.Item2>=2 && x.Item1.Day>=Day && x.Item1.Day<Day+7);
            int crowd=(int)(Capacity(t)*Arena.All[t].Demand);
            var gate=Basket6(t,Day,crowd,false,true).ToDictionary(x=>x.Item,x=>x.Demand);
            var web=Basket6(t,Day,AudienceWeb6(t,Day),true,true);
            double cover=new[]{1.14,1.30,1.55,1.0}[profile];
            foreach(var s in web.OrderByDescending(x=>(double)(x.Item.Retail-x.Item.Unit)/x.Item.Unit))
            {
                var x=s.Item;
                if(!x.Active || x.Manual || x.Markdown>0 || x.Retail<=x.Unit+85) continue;
                int target=(int)Math.Ceiling(cover*(s.Demand+games*gate[x]));
                int units=(int)Math.Min(Math.Min(10000,target-x.Stock),budget/x.Unit);
                if(units<=0) continue;
                var order=Merchandise232(Computer232(t),x,x.Price,x.Markdown,units,x.Manual,true);
                if(order.Applied)budget-=order.Cost;
            }
        }
        void WebWeek6(int t,int profile)
        {
            var shop=Shop6(t);
            if(Day<shop.LastWeek+7 && shop.LastWeek>=0) return;
            shop.LastWeek=Day;
            Restock6(t,profile);
            var e=new ClubEntry {Day=Day,Description="Интернет-магазин · за неделю",Detail6=new Receipt6()};
            Trade6(e,Basket6(t,Day,AudienceWeb6(t,Day),true),true);
            Deliver6(e);
            if(e.Merch>0 || e.Detail6.Lost>0) Post(t,e);
        }
        ClubEntry Arena6(int t,int opponent,int day,int stage,int price,Tuple<int,long,long> gate,
            ClubAccount a,bool won,bool preview,int seats63=0)
        {
            var site=seats63==0 ? Accounts[t] : a;
            int crowd=gate.Item1,capacity=seats63==0 ? Available63(t,day) : seats63;
            var profile=ProfileFor(t);
            double throughput=.83+.002*profile.Media+.11*a.Shops;
            var r=new Receipt6 {FoodLimit=(int)(capacity*.31*throughput),DrinkLimit=(int)(capacity*.46*throughput)};
            r.FoodUnits=Math.Min(r.FoodLimit,(int)(crowd*Math.Min(.8,.32*(1+.07*a.Shops)*Math.Exp(1.24*(1-a.Food/380.0)))));
            r.Cups=Math.Min(r.DrinkLimit,(int)(crowd*Math.Min(1,.51*(1+.07*a.Shops)*Math.Exp(1.23*(1-a.Drink/180.0)))));
            int cars=Math.Min(a.Parking,(int)(crowd*.11*Math.Exp(1-a.ParkingFee/450.0)));
            r.FoodCost=165L*r.FoodUnits;
            r.DrinkCost=61L*r.Cups;
            r.ParkCost=45L*cars;
            var e=new ClubEntry {
                Day=day,Opponent=opponent,Price=price,Crowd=crowd,Capacity=capacity,Detail6=r,
                Description=StageName(stage)+" · "+Hockey.Clubs[opponent],Tickets=gate.Item2,Rent=RentAt63(t,site),
                Food=(long)a.Food*r.FoodUnits,Drinks=(long)a.Drink*r.Cups,Parking=(long)a.ParkingFee*cars,
                Costs=540000L+capacity*(Rights63(t,site)==0?130L:55L)+crowd*76L+r.FoodCost+r.DrinkCost+r.ParkCost+a.Shops*45000L,
                Partners=(Shop6(t).LegacyArenaUntil>=SeasonYear?SponsorFee(a.Sponsor,crowd,won):0L)+SponsorVariable(t,crowd,won)
            };
            // VIP service and local boards are separate from base tickets and season sponsors.
            long boxes=(long)(Math.Min(crowd*.016,capacity*.012)*Gain63(site.Site63.Level[Plan63.Box])*a.Ticket*1.45);
            long boards=(long)(crowd*18*Gain63(site.Site63.Level[Plan63.Boards]));
            e.Tickets+=boxes;
            e.Partners+=boards;
            long operatorBase=gate.Item3+boxes+boards+e.Food+e.Drinks+e.Parking-r.FoodCost-r.DrinkCost-r.ParkCost;
            e.Settlement=Math.Max(0L,operatorBase)*ShareAt63(t,site)/100;
            var lines=Basket6(t,day,crowd,false,venue:site);
            if(preview && Shop6(t).AutoStock)
                foreach(var line in lines.Where(x=>x.Item.Active && !x.Item.Manual && x.Item.Markdown==0 && x.Item.Retail>x.Item.Unit+85))
                    line.Quantity=line.Demand;
            Trade6(e,lines,false);
            return e;
        }

        void FinishGate6(int t,int away,int stage,ClubEntry e)
        {
            if(e.Detail6==null) return;
            var estimate=Gate(t,away,e.Day,stage,false,testPrice:e.Price);
            e.Detail6.Expected=estimate.Crowd;
            e.Detail6.ExpectedGate=estimate.Tickets;
            Deliver6(e);
        }
    }
}
