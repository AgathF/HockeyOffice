using System;
using System.Linq;

namespace HockeyOffice
{
    public sealed partial class ClubAccount
    {
        public int PricePlan;
        public long SupportAdjustment;
        public int LastBoardReview=-1;
    }

    public partial class Career
    {
        public int SalaryCap {get{return SeasonYear>=2027?1000:950;}}
        public int SalaryFloor {get{return SeasonYear>=2027?600:525;}}
        internal static readonly string[] PricePlans={"Фиксированная цена","Заполняемость","Баланс","Доход"};
        internal long MonthlyFixed(int i){
            var b=Accounts[i];
            return (AnnualWages(i)*114/100+AnnualStaff(i)+AnnualOperations(i))/12+MonthlyUpkeep(i)
                +Math.Min(b.Debt,5*Million)+b.Debt/100+Math.Max(0,-Money(i))*18/1000;
        }
        internal long MonthlyGuaranteed(int i){
            return AnnualSupport(i)/12+PartnerBase(i,Accounts[i].Agreement)/12;
        }
        internal int Reserve(int i){
            double skill=Math.Max(0,Math.Min(1,(FinanceSkill(i)-60)/40.0));
            double fixedCost=MonthlyFixed(i)/(double)Million;
            double gap=Math.Max(0,fixedCost-MonthlyGuaranteed(i)/(double)Million);
            return (int)Math.Ceiling(fixedCost*(.12+.18*skill)+gap*(.6+.7*skill));
        }
        // The AI uses past settlements and known sales only. Never read the crowd RNG.
        internal int MatchPrice(int i,int opponent,int day,int stage,int plan=-1){
            var b=Accounts[i];var arena=Arena.All[i];
            if(plan<0)plan=i==Club?b.PricePlan:ProfileFor(i).Target<=6?3:b.Loyalty<48?1:2;
            if(plan<=0||plan>3)return b.Ticket;
            double skill=Math.Max(0,Math.Min(1,(FinanceSkill(i)-55)/40.0));
            var recent=b.Journal.Where(e=>e.Capacity>0).Reverse().Take(6).ToArray();
            double occupancy=recent.Length>0?recent.Average(e=>e.Crowd/(double)e.Capacity):arena.Demand;
            double trend=.35*(occupancy-.8);
            DayOfWeek weekday=Fixture.Start.AddDays(day).DayOfWeek;
            double pull=(Derby(i,opponent)?.10:0)+(weekday==DayOfWeek.Saturday||weekday==DayOfWeek.Sunday?.05:0)
                +(stage>1?.13+.035*(stage-2):0)+.32*(Arena.All[opponent].Demand-.83);
            var prior=b.Orders.Find(o=>o.Day==day && o.Opponent==opponent);
            if(prior!=null && prior.Fraction>0){
                int passes=b.PassYear==SeasonYear?b.PassCount:0;
                double sold=prior.Seats.Sum()/(prior.Fraction*Math.Max(1,Capacity(i)-passes));
                trend+=.32*(Math.Min(1.2,sold)-.77);
            }
            Func<double,int> price=ratio=>Math.Max(200,Math.Min(10000,25*(int)Math.Round(b.Ticket*Math.Max(.75,Math.Min(1.5,ratio))/25)));
            int fan=price(.89+pull+skill*trend),balanced=price(1+pull+skill*trend);
            if(plan==2)return balanced;
            // Look at remaining seats and contribution after venue fees. The fixed tariff is always an option.
            var trial=new[]{b.Ticket,fan,balanced,price(.8),price(.95),price(1.1),price(1.25),price(1.40),price(1.5)}
                .Distinct().Select(v=>Gate(i,opponent,day,stage,false,testPrice:v)).ToArray();
            if(plan==1)return trial.OrderByDescending(g=>g.Crowd).ThenByDescending(g=>g.Net).ThenBy(g=>g.Price).First().Price;
            return trial.OrderByDescending(g=>g.Net).First().Price;
        }
        internal void ReviewSupport(int team){
            var b=Accounts[team];var profile=ProfileFor(team);
            // Adjust next year's commitment, never inject cash or reimburse capital purchases and transfer fees.
            var entries=b.Journal.Where(e=>e.Day>=August(SeasonYear-1)&&e.Day<Day).ToArray();
            if(entries.Count(e=>e.Salary>0)<10)return;
            long baseAmount=(profile.Owner+profile.Public)*Million;
            long operating=entries.Sum(e=>e.Net+e.Investment-e.DebtFlow-e.Other+e.Interest);
            long liquidity=Money(team)-b.Debt;
            long buffer=MonthlyFixed(team)*2;
            long delta=-operating*65/100+(buffer-liquidity)*20/100;
            long cap=baseAmount*25/100;
            b.SupportAdjustment=Math.Max(-cap,Math.Min(cap,b.SupportAdjustment+delta));
            if(team==Club)Receive("Правление","Финансирование на новый сезон",
                "Операционный результат до процентов "+(operating/1e6).ToString("N1")+" млн ₽. Новая поддержка "+
                (AnnualSupport(team)/1e6).ToString("N1")+" млн ₽ в год. Учтены запас средств и задолженность. Стройки и разовые сделки не возмещаются.",Day);
        }
        internal int SelectSponsor(int team){
            var b=Accounts[team];
            var history=b.Journal.Where(e=>e.Capacity>0).Reverse().Take(15).ToArray();
            int seats=(int)(history.Length>0?history.Average(x=>x.Crowd):Capacity(team)*Arena.All[team].Demand);
            double win=.5+(11.5-ProfileFor(team).Target)*.012;
            double risk=Cash[team]<Reserve(team)*2?.32:.08;
            double weight=(FinanceSkill(team)-55)/45.0;
            return Enumerable.Range(0,3).OrderByDescending(k=>PartnerBase(team,k)+
                34*(1-risk)*(k==1?PartnerAdd(team,k,seats,false):win*PartnerAdd(team,k,seats,true))+
                (1-weight)*Million*(Health.Risk("sponsor/"+SeasonYear+"/"+team+"/"+k)-50)*.5).First();
        }
        // Opening data lacks reliable expiry dates. One excess depth contract per AI
        // club is reviewed each summer. User-owned contracts are never changed here.
        internal bool RetainStarter(Player p){
            if(p.Team<0||p.Team==Club&&!DelegateDepth||Payroll(p.Team)>SalaryCap)return false;
            int min=p.Position=="Вратарь"?3:p.Position=="Защитник"?6:12;
            if(Players.Count(x=>x.Team==p.Team&&x.Position==p.Position&&!x.Retired)>min)return false;
            p.Years=1;p.ContractStartSeason=SeasonYear;
            Log(Hockey.Clubs[p.Team]+" продлевает контракт на год · "+p.Name+" · резерв на позиции.");
            return true;
        }
        internal void ReviewPayroll(){
            foreach(var team in Hockey.Teams.Where(t=>t!=Club||DelegateDepth)){
                var roster=Players.Where(p=>p.Team==team&&!p.Retired).ToArray();
                var excess=roster.GroupBy(p=>p.Position).SelectMany(g=>g.OrderByDescending(p=>TradeValue(p,team))
                    .Skip(g.Key=="Вратарь"?3:g.Key=="Защитник"?8:14))
                    .Where(p=>!p.Signed && p.LastSeasonGames<20 && p.Overall<83 && p.ReturnDay<=Day && Day-p.ClubEntryDay>=180 &&
                        CanReducePayroll(team,-CapCharge(p))).OrderByDescending(p=>p.Wage-MarketWage(p)).FirstOrDefault();
                if(excess!=null&&team!=Club){
                    EndPlayerCommitments(excess);excess.Team=-1;excess.Role=null;excess.ClubEntryDay=-1;
                    ContinueGenerated(excess);excess.Years=0;excess.ReviewFrom=-1;excess.AppearanceDays.Clear();
                    Log(Hockey.Clubs[team]+" не продлевает соглашение · "+excess.Name+" выходит на рынок.");
                }
                int gap=SalaryFloor-Payroll(team);
                if(gap<=0)continue;
                // Adjust estimated base salaries, never overwrite a signed deal or spend twice.
                var core=roster.Where(p=>!p.Signed&&p.Team==team && CapCharge(p)>0)
                    .OrderByDescending(p=>MarketWage(p)-CapCharge(p)).ThenByDescending(p=>p.LastSeasonGames).ToArray();
                int start=gap;
                foreach(var p in core){
                    int raise=Math.Min(gap,Math.Max(1,Math.Min(14,MarketWage(p)-CapCharge(p))));
                    p.Wage+=raise;gap-=raise;
                    if(gap<=0)break;
                }
                if(gap>0 && core.Length>0){
                    for(int i=0;i<core.Length && gap>0;i++){
                        int raise=(gap+core.Length-i-1)/(core.Length-i);
                        core[i].Wage+=raise;gap-=raise;
                    }
                }
                if(start>gap)Log(Hockey.Clubs[team]+" · пересмотр окладов на "+(start-gap)+" млн ₽ для выполнения минимума лиги.");
            }
        }
        internal void ReviewBench(){
            int offset=Day-August(SeasonYear);
            bool review=offset==130||offset==266;
            var order=review?Standings().Select(x=>x.Club).ToArray():null;
            foreach(int team in Hockey.Teams.Where(t=>t!=Club)){
                var deal=StaffDeals.FirstOrDefault(d=>d.Club==team&&d.Role==0);
                bool expiring=deal!=null && deal.Until<=Day;
                if(deal!=null&&!expiring&&!review)continue;
                var b=Accounts[team];
                bool replace=review && Array.IndexOf(order,team)+1-ProfileFor(team).Target>=(offset==130?8:5)
                    && (b.LastBoardReview<0 || Day-b.LastBoardReview>=240);
                if(deal!=null && !replace){
                    if(expiring)deal.Until=Day+365;
                    continue;
                }
                int preferred=deal==null?Hockey.StartingStyle[team]:ClubStyle(team);
                var available=PeopleMarket.Where(p=>p.Role==0 && (p.Origin==null||MarketOrigin(p)=="Свободен") && !StaffDeals.Any(d=>d.Name==p.Name)
                    && (deal==null || Cash[team]>=Reserve(team)+p.Price))
                    .OrderByDescending(p=>p.StyleRating(preferred)+ChangeOf(p.Name)+.25*Grade(p)-.18*p.Price).FirstOrDefault();
                if(available==null){if(expiring)deal.Until=Day+365;continue;}
                if(deal!=null)EndStaffContract(deal);
                if(available.Origin!=null&&!ReleasedOutside.Contains(available.Name))ReleasedOutside.Add(available.Name);
                // The permanent staff budget covers a normal renewal, replacements cost extra.
                if(deal!=null)Post(team,new ClubEntry{Day=Day,StaffCost=available.Price*Million,Description="Перестройка штаба · "+available.Name});
                StaffDeals.Add(new StaffContract{Name=available.Name,Role=0,Club=team,Previous=70,Until=Day+365,Salary=available.Price});
                b.LastBoardReview=Day;HeadMoves++;
                Log(Hockey.Clubs[team]+" · "+(deal==null?"назначение главного тренера":deal.Name+" покидает пост по итогам выступления")+" · новый тренер "+available.Name);
            }
        }
    }
}
