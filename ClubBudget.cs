using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal const long LeagueFund=2364825558L;
        internal void FinanceDay(){
            int dayOfSeason=Day-August(SeasonYear);
            foreach(int i in Hockey.Teams){
                var b=Accounts[i];Reconcile(i);
                if(b.LastDay>=Day)continue;
                b.LastDay=Day;
                if(dayOfSeason==0){
                    ReviewSupport(i);
                    b.PassCount=0;b.Lease=0;b.RedDays=0;
                    if(b.ThroughSeason<SeasonYear)b.Agreement=-1;
                }
                CompleteWorks(i);OpenSales(i);
                // A tenant only maintains its own portable retail assets.
                if(dayOfSeason==2 && i!=Club && b.Work<0){
                    var rights=ProfileFor(i).Rights;
                    long free=Money(i)-Reserve(i)*Million;
                    if(rights!=0){
                        var past=b.Journal.Where(e=>e.Capacity>0).Reverse().Take(15).ToArray();
                        double trade=past.Length>0?past.Average(e=>.5*(e.Food+e.Drinks+e.Parking)+.10*e.Tickets):Capacity(i)*Arena.All[i].Demand*(150+.10*Arena.All[i].Ticket);
                        b.Lease=Enumerable.Range(0,3).OrderBy(k=>MatchRent(i,k)+trade*Share(i,k)/100).First();
                        b.LeaseSeason=SeasonYear;
                    }
                    if(rights!=3 && Building(i).Condition<80 && free>ProjectPrice(i,0)*Million)StartWork(i,0);
                    else if(free>Math.Max(245,ProjectPrice(i,4))*Million && b.Shops<2)StartWork(i,4);
                    else if(rights!=3 && free>Math.Max(420,ProjectPrice(i,3))*Million &&
                        b.Journal.Where(e=>e.Capacity>0).Reverse().Take(15).Select(e=>e.Crowd/(double)e.Capacity).DefaultIfEmpty().Average()>.91 && rights<2)StartWork(i,b.Plots>b.UsedPlots?3:1);
                    if(Money(i)<135*Million)b.Transport=1;
                    else b.Transport=0;
                }
                if(dayOfSeason==7)StartCamp(i);
                if(dayOfSeason==24)IssuePasses(i);
                if(i!=Club && Date.Day==1){
                    if(Money(i)<Reserve(i)*2*Million)b.Transport=1;
                    if(Money(i)<0 && b.Debt==0 && Money(i)>-90*Million && MonthlyGuaranteed(i)>=MonthlyFixed(i)*.78){
                        b.Debt=120*Million;b.DebtMonths=24;
                        Post(i,new ClubEntry{Day=Day,DebtFlow=b.Debt,Description="Кредит на 24 месяца"});
                    }
                }
                if(b.Agreement<0 && (i!=Club||dayOfSeason>=24))
                    ContractPartner(i,i==Club?0:SelectSponsor(i));
                if(dayOfSeason==24 && i==Club)Receive("Коммерческий отдел","Абонементы проданы",
                    b.PassCount+" мест на всю регулярку. Касса разовых билетов учитывает оставшиеся места.",Day);
                if(Date.AddDays(1).Month!=Date.Month && b.LastMonth!=Day){
                    PayMonth(i);PayRoster(i);
                }

                if(Money(i)<0){
                    b.RedDays++;b.OverdraftDays++;
                    if(b.OverdraftDays%14==0){
                        foreach(var p in Players.Where(x=>x.Team==i))p.Morale=Math.Max(0,p.Morale-2);
                        if(i==Club)Receive("Финансовый директор","Затяжной дефицит","Каждые две недели непрерывного дефицита состав теряет два пункта настроения. Агенты учитывают риск.",Day);
                    }
                    if(b.RedDays==1 && i==Club)Receive("Финансовый директор","Кассовый разрыв",
                        "Баланс отрицательный. За овердрафт начисляется 1,8% в месяц. Сверьте расходы и условия кредита.",Day);
                }
                else b.OverdraftDays=0;
            }
            if(Date.Month==7 && Date.Day==1 && Accounts.All(b=>b.PoolYear!=SeasonYear))DistributeFund();
        }

        // Accrue the actual roster each day, including players who leave before payday.
        internal void AccrueRoster(){
            int days=August(SeasonYear+1)-August(SeasonYear);
            foreach(int i in Hockey.Teams){
                var b=Accounts[i];
                double amount=AnnualWages(i)/(double)days+b.PayFraction;
                long rubles=(long)Math.Floor(amount+1e-6);
                b.Accrued+=rubles;b.PayFraction=amount-rubles;

            }
        }
        void PayRoster(int i){
            var b=Accounts[i];
            Post(i,new ClubEntry{Day=Day,Salary=b.Accrued,Insurance=b.Accrued*14/100,
                Description="Игроки • оклады, страхование и сервис"});
            b.Accrued=0;
        }
        internal long AnnualOperations(int i){
            var p=ProfileFor(i);
            return (long)(30+p.Media*p.Media/38+Arena.All[i].Seats/190)*Million;
        }
        internal void PayMonth(int i){
            var b=Accounts[i];var p=ProfileFor(i);
            long support=AnnualSupport(i)/12;
            long region=support*p.Public/(p.Owner+p.Public);
            Post(i,new ClubEntry{Day=Day,Founder=support-region,Region=region,Partners=PartnerBase(i,b.Agreement)/12,
                Description="Учредители, регион и спонсор"});
            Post(i,new ClubEntry{Day=Day,StaffCost=AnnualStaff(i)/12,Costs=MonthlyUpkeep(i),Description="Аппарат клуба и инфраструктура"});
            Post(i,new ClubEntry{Day=Day,Operations=AnnualOperations(i)/12,Description="Экипировка, медицина, база и маркетинг"});
            long principal=Math.Min(5*Million,b.Debt);
            long interest=b.Debt/100+Math.Max(0,-Money(i))*18/1000;
            if(interest+principal>0){
                Post(i,new ClubEntry{Day=Day,Interest=interest,DebtFlow=-principal,Description="Обслуживание долга"});
                b.Debt-=principal;if(i==Club&&principal>0&&b.Debt==0)Unlock(41);if(b.DebtMonths>0)b.DebtMonths--;
            }
            b.LastMonth=Day;
            if(i==Club && Date.Month==8)Receive("Правление","План на сезон",
                "Цель в общей таблице — место не ниже "+p.Target+". Бюджет поддержки "+(AnnualSupport(i)/1e6).ToString("N1")+" млн ₽. Проверьте партнёров, сборы и абонементы.",Day);
        }
        internal long StayPrice(int i,int venue,int day){
            if(venue==i || LeagueData.Distance(i,venue)<5)return 0;
            int people=Players.Count(p=>p.Team==i && p.ReturnDay<=day+1)+16;
            return (4400+Arena.All[venue].Ticket*2L)*new[]{100,79,128}[Accounts[i].Transport]/100*people;
        }
        internal void RoadNight(int i,int venue){
            if(venue==i || LeagueData.Distance(i,venue)<5)return;
            Post(i,new ClubEntry{Day=Day,Lodging=StayPrice(i,venue,Day),Description=Arena.All[venue].City+" • ночь и питание"});
        }

        // Scenario totals never post transactions or change contracts.
        internal long[] Outlook(double scale){
            int i=Club;var b=Accounts[i];long[] r=new long[9];r[0]=Money(i);
            long debt=b.Debt;
            double unpaid=b.Accrued;
            int venue=Players.Where(p=>p.Team==i).GroupBy(p=>p.Origin).OrderByDescending(g=>g.Count()).Select(g=>g.Key).DefaultIfEmpty(i).First();
            int end=August(SeasonYear+1);
            var games=Schedule(SeasonYear).Where(f=>f.Home==i||f.Away==i).ToArray();
            for(int d=Day+1;d<=Math.Min(Day+30,end-1);d++){
                int offset=d-August(SeasonYear);
                if(offset==7 && b.CampYear!=SeasonYear)r[6]-=CampCost(i,b.CampMode);
                if(offset==24 && b.PassYear!=SeasonYear)r[2]+=(long)(Capacity(i)*.20*34*Arena.All[i].Ticket*.85*scale);
                var next=games.FirstOrDefault(f=>f.Day>=d);
                int stop=OvernightVenue(i,venue,next,d-1);
                r[6]-=StayPrice(i,stop,d-1)+Fare(i,LeagueData.Distance(venue,stop),b.Transport);
                venue=stop;
                if(next!=null && next.Day==d && next.Home==i){
                    var history=b.Journal.Where(e=>e.Capacity>0).Reverse().Take(6).ToArray();
                    double typical=history.Length==0?Arena.All[i].Ticket*Capacity(i)*.7-MatchRent(i):history.Average(x=>x.Net);
                    r[3]+=(long)(typical+Math.Abs(typical)*(scale-1));
                }
                unpaid+=AnnualWages(i)/(double)(end-August(SeasonYear));
                var date=Fixture.Start.AddDays(d);
                if(date.AddDays(1).Month!=date.Month){
                    r[1]+=AnnualSupport(i)/12+PartnerBase(i,Math.Max(0,b.Agreement))/12;
                    r[4]-=(long)(unpaid*1.14)+AnnualStaff(i)/12+AnnualOperations(i)/12;
                    unpaid=0;
                    r[5]-=MonthlyUpkeep(i);
                    if(b.Work>=0 && b.Completion<=d)
                        r[5]-=new[]{0L,140000L,350*750L,750L*new[]{490,205,115,45}[ProfileFor(i).Rights],85000L}[b.Work];
                    long principal=Math.Min(5*Million,debt);
                    r[7]-=principal+debt/100;debt-=principal;
                }
            }
            r[8]=r.Sum();return r;
        }

        internal void PayBonus(PeriodGame match){
            if(match.Score[0]==match.Score[1])return;
            int winner=match.Score[0]>match.Score[1]?match.Home:match.Visitors;
            Post(winner,new ClubEntry{Day=match.Day,Bonus=(match.Stage==1?350000L:match.Stage*435000L),
                Description="Командная премия за победу"});
        }

        // The league publishes weights, but not all inputs. See docs/Economy-0.30.md.
        internal void DistributeFund(){
            if(Accounts.Any(b=>b.PoolYear==SeasonYear))return;
            var table=Standings();int n=table.Length;
            var sport=new double[n];var rating=new double[n];var ranks=new int[n];
            foreach(int i in Hockey.Teams){
                var b=Accounts[i];var p=ProfileFor(i);
                int rank=ranks[i]=Array.FindIndex(table,r=>r.Club==i)+1;
                var entries=b.Journal.Where(e=>e.Day>=August(SeasonYear)).ToArray();
                var gates=entries.Where(e=>e.Capacity>0).ToArray();
                double fill=gates.Length==0?0:gates.Average(e=>e.Crowd/(double)e.Capacity);
                double revenue=entries.Sum(e=>e.Tickets+e.Food+e.Drinks+e.Merch+e.Passes)/1e6;
                int rounds=Series.Count(s=>s.Champion()==i);
                double result=sport[i]=(n+1-rank)/(double)n+rounds*.25;
                double efficiency=Math.Min(1,result*700/Math.Max(300,entries.Sum(e=>e.Salary)/1e6));
                double media=p.Media/100.0;
                rating[i]=.20*result+.20*efficiency+.10*p.Owner/(p.Owner+p.Public)
                    +.05*Math.Max(0,1-b.RedDays/90.0)+.10*fill+.05*Building(i).Condition/100
                    +.10*media+.10*Math.Min(1,revenue/550)+.10*(.6*media+.4*fill);
            }
            long left=LeagueFund;
            foreach(int i in Hockey.Teams){
                var b=Accounts[i];var p=ProfileFor(i);
                long prize=i==n-1?left:(long)(LeagueFund*(.30*sport[i]/sport.Sum()+.70*rating[i]/rating.Sum()));
                left-=prize;
                Post(i,new ClubEntry{Day=Day,League=prize,Description="Распределение доходов КХЛ"});
                int old=b.Trust;
                b.Trust=Math.Max(0,Math.Min(100,old+(ranks[i]<=p.Target?9:-7)+(b.RedDays>30?-12:2)));
                b.PoolYear=SeasonYear;
                b.Review="Место "+ranks[i]+" при цели "+p.Target+" • выплата КХЛ "+(prize/1e6).ToString("N2")+
                    " млн ₽ • доверие "+old+" → "+b.Trust+" • дней в минусе "+b.RedDays;
                if(i==Club)Receive("Правление","Оценка сезона "+SeasonName(SeasonYear),b.Review,Day);
            }
        }
    }
}
