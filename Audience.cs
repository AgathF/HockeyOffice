using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public sealed class BoxOffice
    {
        public int Day,Opponent,Round;
        public int[] Seats=new int[3];
        public long Revenue,Premium;
        public double Fraction;
    }
    public sealed partial class ClubAccount
    {
        public double Loyalty=55,ReferencePrice;
        public int Campaign,Medics,MedicalUntil,OverdraftDays;
        public long Guaranteed;
        public List<BoxOffice> Orders=new List<BoxOffice>();
    }
    public partial class Career
    {
        internal static readonly string[][] Sponsors=LeagueData.ReadRows("Partners.csv");
        public int AudienceSeed=Guid.NewGuid().GetHashCode();
        internal static bool Derby(int i,int j){
            int pair=Math.Min(i,j)*100+Math.Max(i,j);
            return new[]{20,607,314,1017,1020,1720,1219,313,415,512}.Contains(pair);
        }
        internal double Star(Player p){
            return Math.Min(1,Math.Max(0,(p.Overall-80+.57*MarketReputation(p)+Math.Min(3,p.Wage/32.0))/14));
        }
        double DrawPower(int team,int day){
            return Players.Where(p=>p.Team==team&&p.ReturnDay<=day&&!p.Retired).Select(Star).OrderByDescending(x=>x).Take(4).Sum();
        }
        internal double Commercial(Player p,int team){
            var a=Arena.All[team];
            return Star(p)*34*a.Seats*(a.Ticket*.023*(1.4-.7*a.Demand)+14)/Million;
        }
        internal string Promote(){
            var b=Accounts[Club];
            if(b.Campaign>0||Money(Club)<3*Million)return "Проверьте баланс и срок кампании.";
            b.Campaign=3;Post(Club,new ClubEntry{Day=Day,Costs=3*Million,Description="Реклама • три домашних матча"});
            return "Запущена реклама ближайших трёх домашних матчей.";
        }
        void AfterGate(int i,ClubEntry e,bool won){
            var b=Accounts[i];var a=Arena.All[i];
            double fill=e.Crowd/(double)e.Capacity;
            double change=(won?1.12:-.61)+1.6*(fill-.72)+(Building(i).Condition-80)*.012+
                (b.Campaign>0?.64:0)-Math.Max(0,e.Price/(double)a.Ticket-1.18)*1.45;
            b.Loyalty=Math.Min(100,Math.Max(0,b.Loyalty+change-.034*(b.Loyalty-55)));
            if(b.Campaign>0)b.Campaign--;
            b.ReferencePrice=.82*(b.ReferencePrice>0?b.ReferencePrice:a.Ticket)+.18*Math.Min(a.Ticket*1.6,e.Price);
            b.Orders.RemoveAll(x=>x.Day==e.Day);
        }
        void OpenSales(int i){
            var b=Accounts[i];
            b.Orders.RemoveAll(o=>o.Day<Day);
            foreach(var f in Schedule(SeasonYear).Where(f=>f.Home==i && f.Day>Day && f.Day<=Day+7)){
                int lead=f.Day-Day;
                if(lead!=7&&lead!=3&&lead!=1)continue;
                var o=b.Orders.FirstOrDefault(x=>x.Day==f.Day);
                if(o==null){o=new BoxOffice{Day=f.Day,Opponent=f.Away};b.Orders.Add(o);}
                int round=lead==7?1:lead==3?2:3;
                if(round<=o.Round)continue;
                double target=new[]{0,.17,.42,.67}[round];
                Gate(i,f.Away,f.Day,1,false,null,1,o,target-o.Fraction);
                o.Round=round;o.Fraction=target;
            }
        }
        // Separate purchasing cohorts. Only settled gates enter the journal.
        internal Tuple<int,long,long> Admission(int i,int ticket,int stage,double interest,int day,int opponent,BoxOffice order,double slice,bool forecast=false){
            var b=Accounts[i];var a=Arena.All[i];int capacity=Capacity(i);
            int reserved=stage==1 && b.PassYear==SeasonYear?b.PassCount:0;
            var prior=order??b.Orders.Find(x=>stage==1 && x.Day==day && x.Opponent==opponent)??new BoxOffice();
            if(order==null)slice=1-prior.Fraction;
            int crowd=reserved;long gross=prior.Revenue,premium=prior.Premium;
            double late=Math.Min(1,Math.Max(0,(day-August(SeasonYear)-175)/58.0));
            double eventPull=(Derby(i,opponent)?.19:0)+(stage>1?.25+.05*(stage-2):late*.10);
            double star=.028*DrawPower(i,day)+.019*DrawPower(opponent,day);
            double loyalty=(b.Loyalty-55)/100.0;
            double reference=.68*a.Ticket+.32*(b.ReferencePrice==0?a.Ticket:b.ReferencePrice);
            var noise=new Random(StringSeed(AudienceSeed+"|"+day+"|"+i+"|"+opponent+"|"+prior.Round));
            double shock=forecast?0:(noise.NextDouble()+noise.NextDouble()-1)*.20;
            double demand=(a.Demand<.65?.766:.695)*a.Demand*interest*(a.Seats+.4*Building(i).ExtraSeats)*slice*
                Math.Exp(eventPull+star+loyalty*.5+shock+(b.Campaign>0?.115:0));
            double sensitivity=Math.Max(.48,1-.6*eventPull-.45*star-.55*loyalty-.32*(interest-1)+.08*Math.Cos(day*.13));
            for(int j=0;j<3;j++){
                int seats=j==0?capacity/4:j==1?capacity-capacity/4-capacity/10:capacity/10;
                int taken=j==1?reserved:0;
                double ratio=ticket/reference;
                double pool=demand*seats/capacity*Math.Exp(new[]{1.85,1.42,.97}[j]*sensitivity*(1-ratio));
                int sold=Math.Min(seats-taken-prior.Seats[j],Math.Max(0,(int)Math.Round(pool-taken*slice)));
                long price=ticket*new[]{65L,100L,210L}[j]/100;
                crowd+=sold+prior.Seats[j];gross+=sold*price;
                if(order!=null)order.Seats[j]+=sold;
                if(j==2)premium+=sold*(price-ticket);
            }
            if(order!=null){order.Revenue=gross;order.Premium=premium;}
            return Tuple.Create(crowd,gross,premium);
        }
    }
}
