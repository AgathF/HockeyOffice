using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class ClubProfile
    {
        internal readonly string ArenaInfo,Source;
        internal readonly int Rights,Owner,Public,Rent,Share,Target,Media,Air;
        internal static readonly string[] RightsNames={"Управление через концессию","Долгосрочное партнёрство","Региональное соглашение","Матчевая аренда"};
        internal static readonly ClubProfile[] All=LeagueData.ReadRows("ClubProfiles.csv").Select((r,i)=>new ClubProfile(r,i)).ToArray();
        ClubProfile(string[] r,int i){
            if(int.Parse(r[0])!=i)throw new FormatException("ClubProfiles.csv");
            ArenaInfo=r[1];Source=r[2];Rights=int.Parse(r[3]);Owner=int.Parse(r[4]);Public=int.Parse(r[5]);
            Rent=int.Parse(r[6]);Share=int.Parse(r[7]);Target=int.Parse(r[8]);Media=int.Parse(r[9]);Air=int.Parse(r[10]);
        }
    }

    public sealed partial class ClubAccount
    {
        public int Work=-1,Completion,Transport,CampMode=1,CampYear,PassYear,PassCount,Discount=15;
        public int Agreement=-1,ThroughSeason,Lease,LeaseSeason,EventMonth=-1,LastDay=-1,PoolYear;
        public int Trust=60,DebtMonths,RedDays;
        public long Debt,Accrued;
        public double PayFraction;
        public bool Started;
        public string Review;
    }

    public partial class Career
    {
        internal const long Million=1000000L;
        internal static ClubProfile ProfileFor(int team){return ClubProfile.All[team];}
        internal static readonly string[] Camps={"Своя база","Выездной сбор","Расширенный сбор"};
        internal static readonly string[] TransportOptions={"Обычный чартер","Экономичный маршрут","Прямой рейс и восстановление"};
        internal static readonly string[] PartnerOptions={"Гарантия • 2 сезона","За аудиторию • 3 сезона","За победы • 2 сезона"};
        internal static readonly string[] LeasePlans={"Базовые условия","Меньше аренда, больше доля оператора","Выкуп части торговых прав"};
        internal void InitBusiness(){
            foreach(int i in Hockey.Teams){
                var b=Accounts[i];if(b.Started)continue;
                b.Started=true;b.LastDay=Day;
                if(Day>=August(SeasonYear)+7)b.CampYear=SeasonYear;
                if(Day>=August(SeasonYear)+24)b.PassYear=SeasonYear;
                if(Day>=August(SeasonYear+1)-31)b.PoolYear=SeasonYear;
            }
        }
        internal long AnnualWages(int i){
            return (OtherPayroll[i]+Players.Where(p=>p.Team==i).Sum(p=>p.Wage-(p.Signed?0:p.OpeningCommercial)))*Million;
        }
        internal long AnnualStaff(int i){return (46+ProfileFor(i).Media)*Million;}
        internal long AnnualSupport(int i){
            var p=ProfileFor(i);return (p.Owner+p.Public)*Million*(940+Accounts[i].Trust)/1000;
        }
        internal long MonthlyUpkeep(int i){
            var b=Accounts[i];var p=ProfileFor(i);
            return 3200000L+Capacity(i)*new[]{490,205,115,45}[p.Rights]+b.Parking*750L+b.Plots*140000L+b.Shops*85000L;
        }
        internal long MatchRent(int i,int option=-1){
            if(option<0)option=Accounts[i].Lease;
            return ProfileFor(i).Rent*new[]{1000L,903L,1150L}[option];
        }
        internal int Share(int i,int option=-1){
            if(option<0)option=Accounts[i].Lease;
            return Math.Min(95,Math.Max(0,ProfileFor(i).Share+new[]{0,26,-32}[option]));
        }
        internal bool CanLease(int i){
            return ProfileFor(i).Rights!=0 && Accounts[i].LeaseSeason!=SeasonYear && Day<August(SeasonYear)+25;
        }
        internal string SignLease(int option){
            if(!CanLease(Club)||option<0||option>2)return "Соглашение уже действует.";
            Accounts[Club].Lease=option;Accounts[Club].LeaseSeason=SeasonYear;
            return "Условия закреплены до конца сезона.";
        }
        internal long PartnerBase(int i,int kind){
            if(kind<0)return 0;
            return (42+ProfileFor(i).Media)*Million*new[]{100,45,36}[kind]/100;
        }
        internal long PartnerAdd(int i,int kind,int crowd,bool won){
            if(kind==1)return crowd*225L;
            if(kind==2 && won)return (1400000L+ProfileFor(i).Media*31000L);
            return 0;
        }
        internal long SponsorVariable(int i,int crowd,bool won){
            return PartnerAdd(i,Accounts[i].Agreement,crowd,won);
        }
        internal string ContractPartner(int i,int kind){
            var b=Accounts[i];
            if(b.Agreement>=0||kind<0||kind>2)return "Контракт уже подписан.";
            b.Agreement=kind;b.ThroughSeason=SeasonYear+(kind==1?2:1);
            return "Генеральный партнёр до июля "+(b.ThroughSeason+1)+" г.";
        }
        internal static long Fare(int i,double km,int option){
            if(km<=5)return 0;
            if(km<400)return 85000L+(long)(km*180);
            return (1150000L+(long)(km*940))*ProfileFor(i).Air*new[]{100L,79L,124L}[option]/10000;
        }
        internal long CampCost(int i,int kind){
            int people=Players.Count(p=>p.Team==i)+15;
            return people*14L*new[]{6100,15600,26700}[kind]+new[]{0,2,4}[kind]*Fare(i,1450,Accounts[i].Transport);
        }
        internal void StartCamp(int i){
            var b=Accounts[i];
            if(b.CampYear==SeasonYear)return;
            b.CampYear=SeasonYear;
            Post(i,new ClubEntry{Day=Day,Camp=CampCost(i,b.CampMode),Description=Camps[b.CampMode]+" • 14 дней"});
        }
        internal bool AtCamp(int i){
            int d=Day-August(SeasonYear);return d>=7 && d<21 && Accounts[i].CampYear==SeasonYear;
        }
        internal int PassDemand(int i,int discount){
            var a=Arena.All[i];var b=Accounts[i];
            return (int)(Capacity(i)*Math.Min(.48,.23*a.Demand*(.55+discount*.034)*Math.Exp(1-b.Ticket/(double)a.Ticket)));
        }
        internal long PassSales(int i,int discount){
            return PassDemand(i,discount)*34L*Accounts[i].Ticket*(100-discount)/100;
        }
        internal void IssuePasses(int i){
            var b=Accounts[i];if(b.PassYear==SeasonYear)return;
            b.PassYear=SeasonYear;b.PassCount=PassDemand(i,b.Discount);
            Post(i,new ClubEntry{Day=Day,Description="Абонементы • "+b.PassCount+" мест на 34 игры",Passes=PassSales(i,b.Discount)});
        }
        // Three independent price bands. Season seats are booked in the standard block.
        internal Tuple<int,long,long> Admission(int i,int ticket,int stage,double interest,int day){
            var b=Accounts[i];var a=Arena.All[i];int capacity=Capacity(i);
            int reserved=0;
            if(stage==1 && day<August(SeasonYear+1)){
                reserved=b.PassYear==SeasonYear?b.PassCount:day>=August(SeasonYear)+24?PassDemand(i,b.Discount):0;
            }
            int crowd=reserved;long gross=0,premium=0;
            double market=a.Demand*interest*(a.Seats+.4*Building(i).ExtraSeats);
            for(int j=0;j<3;j++){
                int seats=j==0?capacity/4:j==1?capacity-capacity/4-capacity/10:capacity/10;
                int taken=j==1?reserved:0;
                double ratio=ticket/(double)a.Ticket;
                double demand=market*seats/capacity*Math.Exp(new[]{1.64,1.22,.84}[j]*(1-ratio));
                int sold=Math.Min(seats-taken,Math.Max(0,(int)Math.Round(demand)-taken));
                long price=ticket*new[]{65L,100L,210L}[j]/100;
                crowd+=sold;gross+=sold*price;
                if(j==2)premium=sold*(price-ticket);
            }
            return Tuple.Create(crowd,gross,premium);
        }
        internal int SuggestedTicket(int i,int opp,int day,int stage){
            var b=Accounts[i];var quote=new ClubAccount{Food=b.Food,Drink=b.Drink,Shirt=b.Shirt,Parking=b.Parking,
                ParkingFee=b.ParkingFee,Shops=b.Shops,Sponsor=b.Sponsor};
            long best=long.MinValue;int choice=b.Ticket;
            for(int ticket=200;ticket<=Arena.All[i].Ticket*2;ticket+=50){
                quote.Ticket=ticket;var net=Gate(i,opp,day,stage,false,quote).Net;
                if(net>best){best=net;choice=ticket;}
            }
            return choice;
        }
        internal string Borrow(){
            var b=Accounts[Club];
            if(b.Debt>0)return "Сначала погасите действующий кредит.";
            b.Debt=120*Million;b.DebtMonths=24;
            Post(Club,new ClubEntry{Day=Day,DebtFlow=b.Debt,Description="Кредит на 24 месяца"});
            return "Получено 120 млн ₽. В месяц 5 млн ₽ и 1% остатка.";
        }
        internal bool EventAllowed(int i){
            var b=Accounts[i];var p=ProfileFor(i);
            if(p.Rights>1 || b.Work==0 || b.Work==3 || b.EventMonth==DayMonth())return false;
            if(!((Date.Month==7 || Date.Month==8) || Series.Count==0 && Date.Month!=3))return false;
            return !Schedule(SeasonYear).Any(f=>VenueOwner(f.Home)==VenueOwner(i)&&Math.Abs(f.Day-Day)<=2)
                && !Games.Any(m=>VenueOwner(m.Home)==VenueOwner(i)&&Math.Abs(m.Day-Day)<=2);
        }
        int DayMonth(){return Date.Year*12+Date.Month;}
        internal string HoldEvent(){
            if(!EventAllowed(Club))return "В ближайшие даты арена недоступна.";
            var b=Accounts[Club];b.EventMonth=DayMonth();
            var building=Building(Club);
            long receipt=(long)(Capacity(Club)*(ProfileFor(Club).Rights==0?390:265)*building.Condition/100);
            var e=new ClubEntry{Day=Day,Events=receipt,Costs=800000+Capacity(Club)*52,Description="Концерт • доля организатора"};
            Post(Club,e);building.Condition=Math.Max(30,building.Condition-.95);
            return "Концерт проведён. Результат "+e.Net.ToString("N0")+" ₽.";
        }
    }
}
