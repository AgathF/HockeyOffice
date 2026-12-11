using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // All journal amounts are whole rubles. The existing negotiation API uses whole millions.
    public sealed class ClubEntry
    {
        public int Day,Opponent=-1,Crowd,Capacity;
        public string Description;
        public long Tickets,Food,Drinks,Merch,Parking,Partners,Costs,Salary,Travel,Investment,Other;
        public long Net {get{return Tickets+Food+Drinks+Merch+Parking+Partners+Other-Costs-Salary-Travel-Investment;}}
    }

    public sealed class ClubAccount
    {
        public int Ticket,Food=380,Drink=180,Shirt=3200,ParkingFee=450;
        public int Parking,Plots,UsedPlots,ExtraSeats,Shops,Sponsor,BaseFunding,LastMonth=-1,LastGate=-1;
        public double Condition;
        public int LastTrip=-1,LastFrom=-1,LastTo=-1,LastCash,Opened,OpeningMillions;
        public long Remainder;
        public List<ClubEntry> Journal=new List<ClubEntry>();
    }

    public partial class Career
    {
        public ClubAccount[] Accounts;
        internal void PrepareAccounts(){
            if(Accounts!=null)return;
            Accounts=new ClubAccount[Hockey.Clubs.Length];
            foreach(int team in Hockey.Teams){
                var a=Arena.All[team];
                // An annual owner contribution agreed at career start. Match revenue and wages can then diverge.
                int gate=(int)Math.Round(a.Seats*a.Ticket*a.Demand*34/1000000.0);
                Accounts[team]=new ClubAccount{Ticket=a.Ticket,Condition=a.Condition,Opened=Day,
                    OpeningMillions=Cash[team],LastCash=Cash[team],BaseFunding=Math.Max(120,Payroll(team)+70-(int)(gate*.85))};
            }
        }
        internal int VenueOwner(int team){return team==21?0:team;}
        internal ClubAccount Building(int team){return Accounts[VenueOwner(team)];}
        internal int Capacity(int team){return Arena.All[team].Seats+Building(team).ExtraSeats;}
        internal long Money(int team){return Cash[team]*1000000L+Accounts[team].Remainder;}
        internal void Reconcile(int team){
            var book=Accounts[team];
            if(book.LastCash==Cash[team])return;
            book.Journal.Add(new ClubEntry{Day=Day,Description="Сделки, штаб и скауты",Other=(Cash[team]-book.LastCash)*1000000L});
            book.LastCash=Cash[team];
        }
        void Post(int team,ClubEntry entry){
            Reconcile(team);
            var book=Accounts[team];
            long balance=Money(team)+entry.Net;
            Cash[team]=(int)Math.Floor(balance/1000000m);
            book.LastCash=Cash[team];book.Remainder=balance-Cash[team]*1000000L;
            book.Journal.Add(entry);
        }
        internal void RecordTrip(int team,int from,int to){
            var book=Accounts[team];
            if(book.LastTrip==Day && book.LastFrom==from && book.LastTo==to)return;
            double km=LeagueData.Distance(from,to);
            if(km<=5)return;
            long fare=km<400?60000+(long)(km*120):320000+(long)(km*225);
            book.LastTrip=Day;book.LastFrom=from;book.LastTo=to;
            Post(team,new ClubEntry{Day=Day,Travel=fare,Description=Arena.All[from].City+" → "+Arena.All[to].City+" · "+km.ToString("N0")+" км"});
        }
        internal static readonly string[] SponsorNames={"Фиксированная ставка","За посещаемость","За победы"};
        internal long SponsorFee(int team,int crowd,bool won){
            int deal=Accounts[team].Sponsor;
            return deal==0?1050000L:deal==1?crowd*140L:won?1950000L:250000L;
        }
        internal ClubEntry Gate(int team,int opponent,int day,int stage,bool won){
            var book=Accounts[team];var building=Building(team);var a=Arena.All[team];
            int seats=Capacity(team);
            var date=Fixture.Start.AddDays(day);
            int weekend=date.DayOfWeek==DayOfWeek.Saturday||date.DayOfWeek==DayOfWeek.Sunday?1:0;
            var recent=Games.Where(g=>g.Day<day && g.Day>=August(SeasonYear) && g.Stage>0 && !g.Forfeit &&
                (g.Home==team||g.Visitors==team)).Reverse().Take(8).ToArray();
            int wins=recent.Count(g=>g.Home==team?g.Score[0]>g.Score[1]:g.Score[1]>g.Score[0]);
            double form=(2*wins-recent.Length)*.014;
            double interest=1+form+weekend*.09+(stage>1?.15+.04*(stage-2):0);
            if(LeagueData.Distance(team,opponent)<400)interest+=.075;
            interest+=.22*(Arena.All[opponent].Demand-.8);
            double comfort=.75+.0028*building.Condition+Math.Min(.06,book.Parking*0.00006);
            double price=Math.Exp(-1.22*(book.Ticket/(double)a.Ticket-1));
            double demand=a.Demand*interest*comfort*price*(a.Seats+.4*building.ExtraSeats);
            int crowd=Math.Max(0,Math.Min(seats,(int)Math.Round(demand)));
            double service=1+.14*book.Shops;
            int food=(int)(crowd*Math.Min(.8,.32*service*Math.Exp(1-book.Food/380.0)));
            int drinks=(int)(crowd*Math.Min(1,.51*service*Math.Exp(1-book.Drink/180.0)));
            int merch=(int)(crowd*Math.Min(.10,.024*service*Math.Exp(1-book.Shirt/3200.0)));
            int parked=Math.Min(book.Parking,(int)(crowd*.11*Math.Exp(1-book.ParkingFee/450.0)));
            return new ClubEntry{Day=day,Opponent=opponent,Description=StageName(stage)+" · "+Hockey.Clubs[opponent],
                Crowd=crowd,Capacity=seats,Tickets=(long)crowd*book.Ticket,Food=(long)food*book.Food,
                Drinks=(long)drinks*book.Drink,Merch=(long)merch*book.Shirt,Parking=(long)parked*book.ParkingFee,
                Partners=SponsorFee(team,crowd,won),
                Costs=550000L+seats*85L+crowd*76L+food*165L+drinks*61L+merch*1580L+parked*45L+book.Shops*45000L};
        }
        internal void SettleGate(PeriodGame match){
            if(match.Stage<1||match.Period!=3||match.Forfeit)return;
            int team=match.Home;
            var book=Accounts[team];
            if(match.Day<book.Opened || match.Day<=book.LastGate)return;
            var result=Gate(team,match.Visitors,match.Day,match.Stage,match.Score[0]>match.Score[1]);
            Post(team,result);book.LastGate=match.Day;
            var building=Building(team);
            building.Condition=Math.Max(30,building.Condition-.09-.14*result.Crowd/result.Capacity);
        }
        internal void FinanceDay(){
            foreach(var team in Hockey.Teams){
                Reconcile(team);
                var b=Accounts[team];
                if(Date.Day!=1||Day<=b.Opened||b.LastMonth==Day)continue;
                int gross=OtherPayroll[team]+Players.Where(p=>p.Team==team).Sum(p=>p.Wage-p.OpeningCommercial*(p.Signed?0:1));
                Post(team,new ClubEntry{Day=Day,Description="Финансирование, оклады и содержание",
                    Partners=b.BaseFunding*1000000L/12,Salary=gross*1000000L/12,
                    Costs=1150000L+Capacity(team)*65L+b.Parking*750L+b.Plots*140000L});
                b.LastMonth=Day;
            }
        }
        internal static readonly string[] Projects={"Ремонт · +15 к состоянию","Земля · 1 участок","Парковка · 350 мест","Расширение · 750 кресел","Киоски питания и магазин"};
        internal int ProjectPrice(int team,int type){
            var a=Arena.All[team];
            switch(type){
                case 0:return 9+Capacity(team)/900;
                case 1:return a.LandPrice*(Accounts[team].Plots+2)/2;
                case 2:return 21+a.LandPrice/3;
                case 3:return 85+a.LandPrice/2;
                default:return 14+Accounts[team].Shops*6;
            }
        }
        internal string ProjectLimit(int team,int type){
            var b=Accounts[team];var venue=Building(team);
            if(type==0 && venue.Condition>=99.99)return "Арена в идеальном состоянии";
            if(type==1 && b.Plots>=4)return "Доступно до четырёх участков";
            if(type==2 && b.Parking>=350 && b.UsedPlots>=b.Plots)return "Нужен ещё участок";
            if(type==3 && venue.ExtraSeats>=3000)return "Достигнут предел трибун";
            if(type==3 && b.Plots==b.UsedPlots)return "Нужен участок";
            if(type==4 && b.Shops>=3)return "Все точки открыты";
            return Money(team)<ProjectPrice(team,type)*1000000L?"Недостаточно средств":"";
        }
        internal string Invest(int type){
            if(type<0||type>=Projects.Length)return "Неизвестный проект";
            string reason=ProjectLimit(Club,type);if(reason.Length>0)return reason;
            var b=Accounts[Club];var venue=Building(Club);
            long price=ProjectPrice(Club,type)*1000000L;
            Post(Club,new ClubEntry{Day=Day,Description=Projects[type],Investment=price});
            switch(type){
                case 0:venue.Condition=Math.Min(100,venue.Condition+15);break;
                case 1:b.Plots++;break;
                case 2:if(b.Parking>0)b.UsedPlots++;b.Parking+=350;break;
                case 3:b.UsedPlots++;venue.ExtraSeats+=750;break;
                case 4:b.Shops++;break;
            }
            return "Готово · "+Projects[type];
        }
    }
}
