using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class Sponsor6
    {
        [XmlAttribute] public string Name;
        [XmlAttribute] public int Slot,Start,From,Until,Target,CheckedYear=-1;
        [XmlAttribute] public long Annual,Fine;
        [XmlAttribute] public bool Missed;
        internal static readonly string[] Slots={"Генеральный","Партнёр клуба","На форме","На арене"};
        internal string Location => Slots[Slot];
        internal bool Covers(int y) => From<=y && y<=Until;
        internal int Term => Until-From+1;
    }

    public partial class Career
    {
        internal double Occupancy6(int t,int since)
        {
            var rows=Accounts[t].Journal.Where(e=>e.Capacity>0 && e.Day>=since && e.Day<=Day).ToList();
            return rows.Count==0 ? -1 : 100.0*rows.Sum(x=>x.Crowd)/rows.Sum(x=>x.Capacity);
        }
        internal IEnumerable<Sponsor6> Offers6(int t)
        {
            var a=Accounts[t];
            var shop=Shop6(t);
            var p=ProfileFor(t);
            double market=.77*(42+p.Media)+.23*(int.TryParse(Sponsors[t][3],out int amount) && amount>0?amount:80);
            if(Active65)market=Terms65.All[t].Partner/1300000.0;
            double recent=Occupancy6(t,August(SeasonYear));
            double expected=recent<0?Arena.All[t].Demand*100:recent;
            double image=Market6.Factor(t)*(.93+.035*Market6.Reach(Interest6(t,Day))+.003*(a.Loyalty-55));
            for(int k=0;k<4;k++)
            {
                if(k==3 && shop.LegacyArenaUntil>=SeasonYear) continue;
                var old=shop.Deals.FirstOrDefault(d=>d.Slot==k && d.Covers(SeasonYear));
                bool occupied=old!=null || (k==0 && a.Agreement>=0);
                if(occupied && (old==null || old.Until!=SeasonYear || Date.Month<6 || Date.Month>7)) continue;
                int from=SeasonYear+(occupied?1:0);
                if(shop.Deals.Any(d=>d.Slot==k && d.Covers(from))) continue;
                var last=shop.Deals.LastOrDefault(d=>d.Slot==k);
                bool broken=last!=null && (last.Missed || (occupied && recent>=0 && recent<last.Target));
                double share=new[]{1.0,.085,.097,.118}[k];
                string[] regular={"Северный капитал","Маяк","Точка льда","Городской маршрут"};
                string[] ambitious={"Полярная группа","Вектор связи","Девятый сектор","Линия города"};
                for(int level=0;level<2;level++)
                {
                    bool renew=last!=null && !broken && last.Until==from-1 && level==0;
                    int target=Math.Max(30,Math.Min(96,(int)Math.Round(.55*Arena.All[t].Demand*100+.45*expected)
                        +(level==0?-17:4)));
                    double factor=(level==0 ? .96 : 1.16)*(broken ? .84 : renew?1.05:1);
                    long annual=(long)Math.Round(market*image*share*factor*1e6/12000)*12000;
                    yield return new Sponsor6 { Slot=k,Name=renew?last.Name:(level==0?regular[k]:ambitious[k]),
                        Start=occupied?August(from):Day,From=from,Until=from+(level==0?(k==0?2:1):0),
                        Target=target,Annual=annual };
                }
            }
        }
        internal string Sign6(int t,Sponsor6 quote,bool department=false) =>
            Sponsor232(department?Computer232(t):Legacy232(t),quote,true).Text;
        void Activate6(int t,Sponsor6 d)
        {
            var a=Accounts[t];
            a.Agreement=0;
            a.Guaranteed=d.Annual;
            a.ThroughSeason=d.Until;
        }

        // PayMonth is the sole payer. Slot zero is already counted by PartnerBase.
        internal long PartnerMonth6(int t)
        {
            var a=Accounts[t];
            long general=PartnerBase(t,a.Agreement)/12;
            if(a.Retail6==null) return general;
            return general+a.Retail6.Deals.Where(x=>x.Slot!=0 && x.Covers(SeasonYear) && x.Start<=Day).Sum(x=>x.Annual/12);
        }
        void CloseSponsors6(int t,Commerce6 shop)
        {
            if(Day!=August(SeasonYear+1)-1) return;
            foreach(var d in shop.Deals.Where(x=>x.Covers(SeasonYear) && x.CheckedYear!=SeasonYear))
            {
                int since=Math.Max(d.Start,August(SeasonYear));
                double occupancy=Occupancy6(t,since);
                d.CheckedYear=SeasonYear;
                d.Missed=occupancy>=0 && occupancy<d.Target;
                d.Fine=0;
                if(!d.Missed) continue;
                var date=Fixture.Start.AddDays(since);
                int months=12-((date.Month+4)%12);
                d.Fine=Active65?Finance65[t].Bills.Where(b=>b.Source=="ad" && b.From==d.Name && b.Year==SeasonYear).Sum(b=>b.Paid)*22/100:
                    d.Annual/12*months*22/100;
                string message=d.Name+" · посещаемость "+occupancy.ToString("N1")+"% при плане "+d.Target+
                    "%. Возврат "+ClubMoney86.Cash(t,d.Fine)+". Следующие предложения будут дешевле.";
                Post(t,new ClubEntry {Day=Day,Costs=d.Fine,Detail6=new Receipt6{Penalty=d.Fine},
                    Description="Возврат спонсору · "+d.Name});
                shop.Note(DateOf(Day)+" · "+message);
                if(Managed(t)) MailTo(t,"Коммерческий отдел","Условия рекламы не выполнены",message,Day);
            }
            shop.Deals.RemoveAll(d=>d.Until<SeasonYear-2);
        }
        void ChooseDeals6(int t,int profile)
        {
            double fill=Occupancy6(t,August(SeasonYear));
            if(fill<0) fill=100*Arena.All[t].Demand;
            double risk=new[]{.32,.19,.11,.52}[profile];
            if(!Managed(t) && !Nhl82.Is(t))
            {
                var gm=Office62(t).Manager;
                risk=Measurements.Bound(risk+.003*(gm.Thrift-gm.Risk)+(profile==3?.22:0),.05,.94);
            }
            foreach(var group in Offers6(t).ToArray().GroupBy(x=>x.Slot))
            {
                var best=group.OrderByDescending(x=>x.Annual*(1-risk*Math.Max(0,Math.Min(1,(x.Target-fill+7)/14)))
                    *(1+.012*(x.Term-1))).First();
                if(!Sponsor232(Computer232(t),best,true).Applied)continue;
                if(!Managed(t))Record17(t,"спонсор",best.Location+" · условие "+best.Target+"% мест",best.Name);
                var other=group.FirstOrDefault(x=>x!=best);
                if(other!=null) Shop6(t).Note(best.Location+" · выбор "+best.Name+" при ожидаемых "+fill.ToString("N0")+
                    "% мест. Альтернатива "+other.Name+" требует "+other.Target+"%, ставка "+ClubMoney86.Amount(t,other.Annual)+".");
            }
        }
        void CommerceDay6(int t)
        {
            var a=Accounts[t];
            var shop=Shop6(t);
            RefreshShop6(t);
            int elapsed=Day-August(SeasonYear);
            if(elapsed==0)
            {
                var general=shop.Deals.FirstOrDefault(x=>x.Slot==0 && x.Covers(SeasonYear));
                if(general!=null) Activate6(t,general);
            }
            bool ai=!Managed(t);
            if(!ai && elapsed==21)
            {
                bool empty=!shop.AutoStock && shop.Items.All(x=>x.Stock==0);
                bool free=!shop.DelegateDeals && a.Agreement<0 && Offers6(t).Any(x=>x.Slot==0);
                if(free || empty)MailTo(t,"Коммерческий отдел","Перед началом продаж",
                    (free?"Нет генерального партнёра. В разделе «Партнёры» выберите предложение или поручите договоры отделу. ":"")+
                    (empty?"Склад пуст. Для продаж мерча закажите первую партию или включите автозаказ. ":"")+
                    "Помощь с составом не управляет коммерцией.",Day);
            }
            bool review=Date.Day==1 || elapsed==24 || shop.LastReview<0 || (a.RedDays==1 && shop.LastReview<Day-1);
            if(review || shop.LastWeek<0 || Day-shop.LastWeek>=7)
            {
                int profile=Profile6(t);
                if(review)
                {
                    shop.LastReview=Day;
                    if(ai || shop.DelegatePrices) SetPrices6(t,profile);
                    if(ai || (shop.DelegateDeals && (Active65 || elapsed>=24))) ChooseDeals6(t,profile);
                }
                WebWeek6(t,profile);
            }
            CloseSponsors6(t,shop);
        }
        internal void SetPrices6(int t,int profile)
        {
            var a=Accounts[t];
            var shop=Shop6(t);
            var last=a.Journal.Where(x=>x.Capacity>0).Reverse().Take(5).ToList();
            double filled=last.Count==0?Arena.All[t].Demand:last.Average(e=>(double)e.Crowd/e.Capacity);
            double multiplier=new[]{.91,1,1.08,.96}[profile]+Math.Max(-.12,Math.Min(.10,(filled-.8)*.45));
            var actor=Computer232(t);
            var rates=new Rates232(Math.Max(Rates232.TicketMin,Math.Min(Rates232.TicketMax,25*(int)Math.Round((Active65?Terms65.All[t].Ticket:Arena.All[t].Ticket)*multiplier/25))),
                (int)Math.Round(new[]{384,432,475,440}[profile]*multiplier),
                (int)Math.Round(new[]{175,195,220,200}[profile]*multiplier),
                a.Parking>0?(int)Math.Round(450*multiplier):a.ParkingFee,new[]{2,2,3,3}[profile],
                a.PassYear!=SeasonYear?new[]{24,17,12,19}[profile]:a.Discount);
            if(!Prices232(actor,rates,true).Applied)return;
            foreach(var x in shop.Items.Where(x=>!x.Manual && x.Active))
                Merchandise232(actor,x,(int)Math.Round(Market6.Prices[x.Kind]*multiplier),x.Markdown,0,false,true);
            shop.Note(Market6.Profiles[profile]+" · загрузка "+filled.ToString("P0")+
                ", долг "+ClubMoney86.Amount(t,a.Debt)+". Билет "+ClubMoney86.Cash(t,a.Ticket)+", режим «"+PricePlans[a.PricePlan]+"». "+
                new[]{"Сохраняем доступные цены.","Учитываем выручку и заполняемость.","Используем высокий спрос.","Сокращаем партии, бережём резерв."}[profile]);
        }
    }
}
