using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Estimate63
    {
        internal int Kind,Days,Seats,Closed;
        internal long Cost,Now,Monthly,Revenue,Contribution,Lost;
        internal double Payback => Contribution<=0 ? double.PositiveInfinity : Days/365.0+(Cost+Lost)/(double)Contribution;
        internal double Value => -Cost-Lost+Contribution*(1-Math.Pow(1.10,-10))/.10/Math.Pow(1.10,Days/365.0);
    }

    public partial class Career
    {
        internal int ProjectDays(int t,int k) => Plan63.All[k].Days+
            (k<Plan63.Base && Rights63(t)==1 ? 20 : 0);
        internal long Advance63(int t,int k) => ProjectPrice(t,k)*Million41/(k==Plan63.Build?5:1);
        internal long Outstanding63(int t) => Accounts[t].Work<0 ? 0 : SiteData63(t).Price-SiteData63(t).Paid;
        internal IEnumerable<KeyValuePair<int,long>> Payments63(int t)
        {
            var f=SiteData63(t);
            if(Accounts[t].Work!=Plan63.Build) yield break;
            for(int j=f.PaidStages;j<5;j++)
                yield return new KeyValuePair<int,long>(f.Start+j*150,f.Price/5);
        }
        long Due63(int t,int day)
        {
            if(Accounts[t].Work!=Plan63.Build) return 0;
            var f=SiteData63(t);
            int after=day-f.Start;
            return after>=150*f.PaidStages && after<=600 && after%150==0 ? f.Price/5 : 0;
        }
        internal string StartWork(int team,int type)
        {
            if(!MaySpend23(team)) return "Нет полномочий на строительство.";
            string issue=ProjectLimit(team,type);
            if(issue!="") return issue;
            var a=Accounts[team]; var f=a.Site63;
            f.Price=ProjectPrice(team,type)*Million41;
            f.Paid=Advance63(team,type); f.PaidStages=1;
            f.Start=f.LastOrder=Day;
            f.Closed=Closed63(team,type);
            a.Work=type;
            a.Completion=Day+ProjectDays(team,type);
            Post(team,new ClubEntry { Day=Day,Description=Projects[type]+(f.Paid<f.Price?" · аванс":""),Investment=f.Paid });
            SiteChanged63(team);
            return "Оплачено "+(f.Paid/1e6).ToString("N2")+" млн ₽. Ввод "+DateOf(a.Completion)+".";
        }

        void SiteChanged63(int team)
        {
            Changed62(team);
            if(team==0 && Shared63(0)) Changed62(21);
        }

        internal void CompleteWorks(int team)
        {
            var a=Accounts[team];
            if(a.Work<0) return;
            var f=a.Site63;
            foreach(var due in Payments63(team).TakeWhile(x=>x.Key<=Day).ToArray())
            {
                Post(team,new ClubEntry {Day=Day,Description=Projects[a.Work]+" · этап "+(f.PaidStages+1),Investment=due.Value});
                f.Paid+=due.Value;
                f.PaidStages++;
                Changed62(team);
                if(Money(team)<0 && Managed(team))
                    MailTo(team,"Финансовый директор","Строительный платёж в дефиците","Включён овердрафт. Проверьте график и резерв.",Day);
            }
            if(Day<a.Completion) return;
            int k=a.Work;
            if(team==0 && Shared63(team) && (k==Plan63.Lease || k==Plan63.Build))
            {
                // The tenant stays at the old site. Its revenues no longer flow to the relocated club.
                Accounts[21].Condition=a.Condition;
                Accounts[21].ExtraSeats=a.ExtraSeats;
                foreach(int id in new[]{Plan63.Stand,Plan63.Comfort,Plan63.Ground})
                    Accounts[21].Site63.Level[id]=f.Level[id];
                Changed62(21);
            }
            Apply63(team,a,k,a.Completion);
            a.Work=-1;
            f.Closed=0;
            SiteChanged63(team);
            if(Managed(team)) AsManager(team,()=>Unlock(42));
            MailTo(team,"Инфраструктура","Объект готов",Projects[k]+" · "+DateOf(Day)+". "+Plan63.All[k].Effect,Day);
        }

        // Also applied to detached copies for projections. Never post, change another club or draw randomness here.
        void Apply63(int t,ClubAccount a,int k,int date)
        {
            var f=a.Site63;
            if(k>=5) { f.Level[k]++; f.Opened[k]=date; }
            switch(k)
            {
                case 0:a.Condition=Math.Min(100,a.Condition+15);break;
                case 1:a.Plots++;break;
                case 2:if(a.Parking>0) a.UsedPlots++; a.Parking+=350;break;
                case 3:a.UsedPlots++; a.ExtraSeats+=750;break;
                case 4:a.Shops++;break;
                case Plan63.Stand:a.Condition=Math.Min(100,a.Condition+10);break;
                case Plan63.Ground:a.UsedPlots++;break;
                case Plan63.Operator:
                    f.LockedUntil=date+5*365; a.Lease=0; a.LeaseSeason=SeasonYear;break;
                case Plan63.Lease:
                case Plan63.Build:
                    int seats=TargetSeats63(t,k);
                    f.Venue=k==Plan63.Build?2:1;
                    f.LockedUntil=k==Plan63.Build?0:date+3*365;
                    f.Seats=seats;
                    f.Level[Plan63.Operator]=0;
                    for(int i=5;i<Plan63.Base;i++) if(i!=Plan63.Store) f.Level[i]=0;
                    a.Condition=k==Plan63.Build?100:87;
                    a.Parking=a.UsedPlots=a.Plots=a.ExtraSeats=0;
                    a.Lease=0; a.LeaseSeason=SeasonYear;
                    break;
            }
        }

        static readonly int[] BuildingRate63={490,205,115,45};
        static readonly int[] RentFactor63={1000,903,1150}, ShareOffset63={0,26,-32};
        int Rent63(int t,ClubAccount a)
        {
            var f=a.Site63;
            if(f.Venue==2) return 0;
            int rent=f.Venue==1 ? 450+f.Seats/8 : ProfileFor(t).Rent;
            return f.Level[Plan63.Operator]==0 ? rent : rent*9/10;
        }
        int Share63(int t,ClubAccount a) => a.Site63.Venue==2?0:a.Site63.Level[Plan63.Operator]>0?18:
            a.Site63.Venue==1?36:ProfileFor(t).Share;
        long RentAt63(int t,ClubAccount a) => (long)Rent63(t,a)*RentFactor63[a.Lease];
        int ShareAt63(int t,ClubAccount a) => Math.Max(0,Math.Min(95,Share63(t,a)+ShareOffset63[a.Lease]));
        long Service63(int t,ClubAccount a,int seats)
        {
            long building=seats*(long)BuildingRate63[Rights63(t,a)];
            long service=(long)(building*(1-.09*Gain63(a.Site63.Level[Plan63.Energy])));
            for(int k=5;k<Plan63.Operator;k++) service+=a.Site63.Level[k]*Plan63.All[k].Service;
            return 3200000L+a.Medics*1500000L+service+a.Parking*750L+a.Plots*140000L+a.Shops*85000L;
        }
        long FutureUpkeep63(int t,int day)
        {
            var a=Accounts[t];
            if(a.Work<0 || day<a.Completion)
            {
                if(t==21 && Shared63(t) && Building(t).Work==3 && day>=Building(t).Completion)
                    return Service63(t,a,Physical63(t)+750);
                return MonthlyUpkeep(t);
            }
            var copy=a.Preview63();
            Apply63(t,copy,a.Work,a.Completion);
            return Service63(t,copy,TargetSeats63(t,a.Work));
        }
        long AnnualSiteCost63(int t,int start,int end)
        {
            var a=Accounts[t];
            if(a.Work<0 && Building(t).Work!=3) return MonthlyUpkeep(t)*12;
            long total=Payments63(t).Where(x=>x.Key>=start && x.Key<end).Sum(x=>x.Value);
            var from=Fixture.Start.AddDays(start);
            for(int m=1;m<=12;m++) total+=FutureUpkeep63(t,(from.AddMonths(m).AddDays(-1)-Fixture.Start).Days);
            return total;
        }
        static double Appeal63(ClubAccount a)
        {
            var l=a.Site63.Level;
            return 1+.032*Gain63(l[Plan63.Stand])+.043*Gain63(l[Plan63.Comfort])+.028*Gain63(l[Plan63.Ground]);
        }
        internal double Crowd63(int t)
        {
            var arena=Arena.All[t];
            var gates=Accounts[t].Journal.Where(x=>x.Capacity>0).Reverse().Take(12).ToArray();
            if(gates.Length==0) return arena.Seats*arena.Demand*Math.Exp(1-Accounts[t].Ticket/(double)arena.Ticket);
            return gates.Average(x=>x.Crowd*(x.Crowd>=.975*x.Capacity ? 1.06 : 1));
        }

        // A single representative home date, with ordinary demand held constant between options.
        ClubEntry Sample63(int t,ClubAccount site,int capacity,double audience)
        {
            int crowd=Math.Max(0,Math.Min(capacity,(int)Math.Round(audience)));
            var tickets=Tuple.Create(crowd,(long)site.Ticket*crowd,(long)site.Ticket*crowd/10);
            return Arena6(t,Offices7.First(x=>x!=t),Day,1,site.Ticket,tickets,site,false,true,capacity);
        }
        static long Sales63(ClubEntry e) => e.Tickets+e.Food+e.Drinks+e.Parking+e.Merch+e.Partners;
        static long Margin63(ClubEntry e) => e.Net-e.Detail6.GoodsCost;
        internal long FutureRent63(int t,int k)
        {
            var next=Accounts[t].Preview63();
            Apply63(t,next,k,Day+ProjectDays(t,k));
            return RentAt63(t,next);
        }
        internal Estimate63 EstimateWork63(int t,int k)
        {
            var a=Accounts[t];
            int seats=Physical63(t);
            var q=new Estimate63 { Kind=k, Cost=ProjectPrice(t,k)*Million41, Now=Advance63(t,k),
                Days=ProjectDays(t,k),Seats=TargetSeats63(t,k),Closed=Closed63(t,k) };
            var next=a.Preview63();
            next.Condition=Building(t).Condition;
            Apply63(t,next,k,Day+q.Days);
            q.Monthly=Service63(t,next,q.Seats)-MonthlyUpkeep(t);
            q.Contribution=-12*q.Monthly;
            if(k>=Plan63.Base && k<Plan63.Operator || k==1) return q;
            double crowd=Crowd63(t);
            if(t==21 && Shared63(t) && k<Plan63.Lease)
                foreach(int id in new[]{Plan63.Stand,Plan63.Comfort,Plan63.Ground})
                    next.Site63.Level[id]=Building(t).Site63.Level[id];
            Func<ClubAccount,int,double> appeal=(site,parking)=>Appeal63(site)*
                (.75+.0028*site.Condition+Math.Min(.06,parking*.00006));
            var before=Sample63(t,a,seats,crowd);
            var after=Sample63(t,next,q.Seats,crowd*appeal(next,next.Parking)/appeal(Building(t),a.Parking));
            q.Revenue=(Sales63(after)-Sales63(before))*HomeCount7(t);
            q.Contribution+=(Margin63(after)-Margin63(before))*HomeCount7(t);
            if(q.Closed>0)
            {
                var closed=Sample63(t,a,seats-q.Closed,crowd);
                q.Lost=(long)(Math.Max(0,Margin63(before)-Margin63(closed))*HomeCount7(t)*q.Days/365.0);
            }
            if(t==0 && Shared63(t) && (k==Plan63.Build || k==Plan63.Lease))
            {
                // The former co-tenant stops paying this club.
                var tenant=Sample63(21,Accounts[21],seats,Crowd63(21));
                q.Revenue-=34*(tenant.Rent+tenant.Settlement);
                q.Contribution-=34*(tenant.Rent+tenant.Settlement-1800000-tenant.Crowd*115L);
            }
            return q;
        }
    }
}
