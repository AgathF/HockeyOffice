using System;
using System.Linq;
using System.Collections.Generic;
namespace HockeyOffice {
 public partial class Career {
    public int[] WagePlans41 = new int[22];
    int AiLimit41(int team){
        if(Managed(team) && !Assisted(team) || WagePlans41[team]<=0)return Cap73(team);
        return Math.Min(Cap73(team),WagePlans41[team]);
    }
    void WagePlan41(int team){
        // Use the last 10 completed months. Neutralise debt drawdowns,
        // discretionary construction, cash transfers and non-recurring receipts.
        var account=Accounts[team];
        int start=August(SeasonYear);
        if(Active65 && Lower7(team))
        {
            var p=Terms65.All[team];
            long committed=AnnualSupport(team)+account.Retail6.Deals.Where(x=>x.Covers(SeasonYear+1)).Sum(x=>x.Annual);
            long operating=AnnualStaff(team)+AnnualOperations(team)+12*MonthlyUpkeep(team)+96000000L;
            long margin=committed-operating-account.Unpaid73+Math.Min(0,Money(team)-account.Debt);
            long safe=Math.Max(0,margin)*10000/(10000+p.Bps);
            // Do not budget for transfers or extend a deficit with emergency cash.
            WagePlans41[team]=(int)Math.Min(Cap73(team),Math.Max(12,safe/Million41));
            return;
        }
        long resources=0;int months=0;
        foreach(var e in account.Journal){
            if(e.Day<start||e.Day>=Day)continue;
            resources+=e.Net+e.Investment+e.Salary+e.Insurance-e.DebtFlow-e.Other;
            if(e.Salary>0) months++;
        }
        double skill=Measurements.Bound((FinanceSkill(team)-50)/45.0,.10,1);
        double funds=(Money(team)-account.Debt)/1000000.0;
        double sustainable=months>=8 ? resources/1000000.0*(12.0/months)/1.14 : Payroll(team);
        double buffer=Measurements.Bound(.26*(funds-130),-125,68);
        double target=(.72+.24*skill)*sustainable+(.28-.24*skill)*Payroll(team)+buffer;
        // Room to register up to six reserve players during injury spells.
        double stress=Math.Max(0,-Forecast41(team).Low/1000000.0);
        target-=Math.Min(120,stress*.45);
        WagePlans41[team]=(int)Math.Round(Measurements.Bound(target,Floor7(team)+12,Cap73(team)-22));
        if(team==Club&&DelegateDepth)
            Receive("Финансовая служба","Ориентир летних продлений", "На основе поступлений и расходов за сезон штаб планирует ведомость до "+WagePlans41[team]+" млн ₽. Вы можете самостоятельно предлагать условия в пределах потолка лиги.",Day);
    }
    // Reserve room in every positional group instead of spending first on stars.
    int ReservePayroll41(Player[] roster,int team,Player candidate){
        int reserve=10;
        foreach(string role in FarmRoles){
            int remaining=RoleSlots(role)+1-roster.Count(q=>q.Team==team&&q.Position==role&&
                (q.ContractEnd41>SeasonYear+1||q==candidate)&&!q.InSystem);
            reserve+=3*Math.Max(0,remaining);
        }
        return reserve;
    }
    // At summer camp, compare ready juniors to the last player of their line.
    // The user's roster is untouched unless summer help is enabled.
    void CampProspects41(){
        foreach(int team in Offices7.Where(t=>!Managed(t)||Assisted(t))){
            int calls=0;
            foreach(string role in FarmRoles){
                var current=Players.Where(p=>p.Team==team&&p.Position==role&&!p.Retired).OrderByDescending(p=>p.Overall).ToArray();
                int need=RoleSlots(role);
                if(current.Length>need+1 && current.Any(p=>p.AgeIn(SeasonYear)<=21))continue;
                int threshold=current.Length<need?63:Math.Max(67,current[Math.Min(current.Length-1,need-1)].Overall-5);
                var group=Farm.Where(p=>p.Team==team&&p.Position==role&&!p.Retired&&p.WaiverUntil==0&&p.ReturnDay<=Day&&p.AgeIn(SeasonYear)<=21&&p.JuniorRights&&CanRegister(team,p));
                var pool=Youth41.Where(p=>p.Team==team&&p.Position==role&&p.AgeIn(SeasonYear)>=18&&p.ReturnDay<=Day&&CanRegister(team,p)
                    &&Youth41.Count(q=>q.AffiliateId==p.AffiliateId&&q.Position==role)>need+(role=="Вратарь"?0:1));
                var fit=current.Where(x=>x.ReturnDay<=Day).ToArray();
                var pick=group.Concat(pool).Where(p=>p.Overall>=threshold && PreferCall33(p,fit,SeasonYear,out _))
                    .OrderByDescending(p=>Candidate33(p)+.055*CoachDevelopment(team,p)+.2*Observe41(p,team).ExpectedGain)
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                if(pick==null||Payroll(team)+3>Cap73(team))continue;
                if(Youth41.Contains(pick)){
                    if(!GraduateVhl41(pick,team))continue;
                    Youth41.Remove(pick);
                }
                Recall(pick,automatic:true);
                if(!pick.InSystem&&++calls>=2)break;
            }
        }
    }
 }
}