using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace HockeyOffice {
 public partial class Career {
    public int Revision41;
    public int Settled41;
    public int ReviewedBonus41;
    static class MoneyData41 {
        internal static readonly Dictionary<string,int> Age=LeagueData.ReadRows("Age41.csv").ToDictionary(r=>r[0],r=>int.Parse(r[1]));
        internal static readonly Dictionary<string,string[]> End=LeagueData.ReadRows("Contracts41.csv").ToDictionary(r=>r[0]);
    }
    void FixAge41(Player p){
        int age;
        if(p.BirthYear==0&&MoneyData41.Age.TryGetValue(p.Id,out age))p.BirthYear=2026-age;
    }
    IEnumerable<Player> ContractsOf41(int t){
        return Players.Concat(Farm).Where(x=>x.Team==t&&!x.Retired&&!x.JuniorRights&&!x.Relief);
    }
    internal int ExtraCap41(int t,Player add=null,Player drop=null){
        return (int)(Math.Max(0,Limits41(t,add,drop).EligibleAd-50000000)/Million41);
    }
    int TradeCharge41(int t,Player add,Player drop=null){
        return (int)Math.Ceiling(Limits41(t,add,drop).Cap/1e6)-Payroll(t);
    }
    internal void Migrate41(bool fresh=false){
        if(Revision41>=41)return;
        Revision41=41;
        if(SeasonYear==2026&&FindPro("free-verba")==null) {
            Player v=AgentData.Create(AgentData.Rows["free-verba"]); Players.Add(v);PrepareStyles();CaptureOpening(v,"Выход на рынок");
        }
        foreach(var p in Players.Concat(Farm)){
            FixAge41(p);
            if(p.Id=="free-verba"&&p.Team<0)p.Source="Рынок КХЛ · август 2026. Сумма запроса оценочная.";
            if(p.Team<0||p.Retired||p.JuniorRights||p.Relief)continue;
            string[] row;
            if(p.Signed){
                p.ContractEnd41=Math.Max(SeasonYear,p.ContractStartSeason)+Math.Max(1,p.Years);
                p.OpeningCommercial=0;p.OpeningExempt=false;
            }else if(SeasonYear==2026&&MoneyData41.End.TryGetValue(p.Id,out row)){
                p.ContractEnd41=int.Parse(row[1]);p.EstimatedEnd41=row[2].Contains("/money/");
                // Existing slots already contain their package. Never replay a public rate.
                if(ContractPolicy42.Bonuses && p.Id=="sim100024")p.TopThreeBonus41=50;
            }else{
                p.ContractEnd41=SeasonYear+1+(Health.Risk(p.Id+"term")%((p.AgeIn(SeasonYear)>=33)?2:3));
                p.EstimatedEnd41=true;
            }
            p.Years=p.ContractEnd41-SeasonYear;
        }
        if (fresh) {
            // These three members of the two-league player pool start on the Omsk farm roster.
            foreach (string id in new []{"sim100464","sim100465","sim100467"}){
                Player r = Players.Find(x=>x.Team==4 && x.Id==id);
                if (r==null) continue;
                Players.Remove(r);
                r.AffiliateId=93; r.JuniorRights=r.TwoWay=true; r.Years=2;
                r.ContractEnd41=0; r.Wage=r.StartingMarketWage=3;
                r.Source="Омские Крылья · права клуба. Начальная заявка ВХЛ смоделирована.";
                Farm.Add(r);
            }
        }
        if(fresh && SeasonYear==2026)OpeningEconomy41();
        SeedAcademies41();
        if(Date.Month==6||Date.Month==7)ReviewDeals41();
    }
    internal string ContractText41(Player p) {
        if(p.Retired)return "Завершил";
        if(p.JuniorRights||p.Relief)return "Резерв";
        if(p.Team<0)return "Свободен";
        int end=p.ContractEnd41;
        if(end<=0)end=Math.Max(SeasonYear,p.ContractStartSeason)+Math.Max(1,p.Years);
        return (p.EstimatedEnd41||p.ContractEnd41==0?"≈":"")+(Nhl82.Is(p.Team)?"30.06.":"31.05.")+end;
    }
    internal string DealText41(Player p) { return PackageText41(p); }
    void StartContract41(Player p,int included64=0,int cut29=0) {
        p.NextCut29=0;
        p.Included64=included64;p.NextIncluded64=0;
        p.Usage42=null; p.RoleReview=null;
        p.ContractEnd41=p.ContractStartSeason+Math.Max(1,p.Years);
        p.EstimatedEnd41=false;
        p.TopThreeBonus41=p.NextWage41=p.NextTerm41=p.NextRole41=p.OpeningCommercial=p.Cooldown41=0;
        p.OpeningExempt=false; p.PaidBonus41=0; p.TermsG41=new PayTerms41{Cut29=cut29};
        if(Nhl82.Is(p.Team)){p.TermsG41.Currency="USD";p.TermsG41.League="NHL";}
        p.TwoWay=NewTwoWay41(p,p.Wage);
    }
    internal int RenewalAsk41(Player p,int years,int role) {
        int ask=Demand41(p,p.Team,years,role,true);
        return Nhl82.Is(p.Team)?Math.Max(ask,NhlRules82.MinOffer(p.ContractEnd41+years-1)):ask;
    }
    // The payroll changes only when the pending contract actually starts.
    internal void ActivateExtension64(Player p,int year){
        if(p.NextWage41<=0 || p.ContractEnd41>year)return;
        p.Wage=p.NextWage41;p.Years=Math.Max(1,p.NextTerm41);p.Role=Hockey.Roles[p.NextRole41];
        p.Signed=true;p.ContractStartSeason=year;
        if(!Nhl82.Is(p.Team))p.ReviewFrom=August(year);
        StartContract41(p,p.NextIncluded64,p.NextCut29);
    }
    static int WageYear41(Player p,int end,out int ad){
        ad=0;
        if(p.ContractEnd41<end)return end<=p.ContractEnd41+p.NextTerm41?p.NextWage41:0;
        var data=RatesG41.Rate(p,end);
        if(!p.Signed && p.TermsG41!=null && p.TermsG41.Evidence!="model" && data!=null){
            ad=RatesG41.Millions(data,4);
            return RatesG41.Millions(data,3);
        }
        ad=p.OpeningCommercial;
        return p.Wage;
    }
    internal int FutureRoom41(Player p,int years){
        int min=1000;
        for(int yr=p.ContractEnd41;yr<p.ContractEnd41+years;yr++){
            if(!Nhl82.Is(p.Team) && p.AgeIn(yr)<=20) continue;
            min=Math.Min(min,Cap73(p.Team,yr)-(int)Math.Ceiling(FutureCap41(p.Team,yr,drop:p)/1e6));
        }
        return min;
    }
    internal bool RenewalRoster86(Player p){
        return p!=null && p.Team==Club && !p.Retired && !p.JuniorRights && !p.Relief &&
            (Nhl82.Is(Club)?Players.Contains(p)||Reserve82.Contains(p):ContractsOf41(Club).Contains(p));
    }
    internal string RenewalIssue86(Player p,int years,int wage,int role,int cut29=0){
        if(!RenewalRoster86(p))return "Игрок недоступен для продления.";
        if(p.WaiverUntil>0)return "До решения по отказам договор нельзя менять.";
        if(p.NextWage41>0)return "Продление уже подписано.";
        if(years<1||years>4||role<0||role>2||wage<1||wage>Pay29.MaxWage)return "Проверьте параметры предложения.";
        if(Reserved85(p.Id))return "Сначала завершите или отмените международную заявку.";
        if(!Pay29.Valid(p.Team,wage,cut29) || wage==1 && cut29!=0 && !Lower7(p.Team))return "Проверьте сумму оклада.";
        if(Renewal20(p,wage,cut29) is string limit20)return limit20;
        bool nhl=Nhl82.Is(p.Team);
        if(nhl && RenewalWindow82(p)!=null)return RenewalWindow82(p);
        if(nhl && wage<NhlRules82.MinOffer(p.ContractEnd41+years-1))return "Минимальный оклад НХЛ на этот срок — "+
            Salary85(p.Team,NhlRules82.MinOffer(p.ContractEnd41+years-1))+" за сезон. Предложено "+Salary85(p.Team,wage)+".";
        if(Day<p.Cooldown41)return "Агент вернётся к переговорам "+DateOf(p.Cooldown41)+".";
        if(Refuses42(p))return "Игрок отказывается от продления. Сначала выполните договорённость о роли.";
        for(int y=p.ContractEnd41;y<p.ContractEnd41+years;y++){
            if(!nhl && p.AgeIn(y)<=20)continue;
            long limit=nhl?10*NhlRules82.Upper(y):Cap73(p.Team,y)*Million41;
            long after=nhl?limit-10*ExtensionSpaceYear86(p,y,wage,Reserve82.Contains(p)):
                FutureCap41(p.Team,y,drop:p)+Reentry42(p.Team,p,y,Pay29.Rub(wage,cut29));
            if(after>limit)return PayrollLimit(p.Team,y,limit,after);
        }
        return null;
    }
    internal string Renew41(Player p,int years,int wage,int role,int cut29=0){
        var issue=RenewalIssue86(p,years,wage,role,cut29);
        if(issue!=null)return issue;
        bool nhl=Nhl82.Is(p.Team);
        int ask=RenewalAsk41(p,years,role);
        long minimum=ExtensionAsk29(p,ask,role);
        if(Pay29.Rub(wage,cut29)<minimum){
            string demand=ask>Pay29.MaxWage?WageLimit(p.Team,ask):
                "Встречное требование · "+(nhl?NhlRules82.Usd(ask*100000L):Amount41(minimum)+" млн ₽")+" за сезон.";
            if(Pay29.Rub(wage,cut29)*100<minimum*82){p.Cooldown41=Day+7;p.TrustOwner=Math.Max(0,p.TrustOwner-5);p.Morale=Math.Max(0,p.Morale-3);
                return demand+" Агент счёл сумму слишком низкой. Доверие снизилось. Вернуться можно "+DateOf(p.Cooldown41)+".";}
            return demand+" Можно изменить срок или роль.";
        }
        var decision=Begin41("продление",p,p.Team);
        p.NextIncluded64=ask-BaseDemand64(p,p.Team,years,role,true);
        p.NextWage41=wage;p.NextCut29=cut29;p.NextTerm41=years;p.NextRole41=role;
        Finish41(decision,p);
        string result=nhl?p.Name+" · продление до 30.06."+(p.ContractEnd41+years)+", "+NhlRules82.Usd(wage*100000L)+" за сезон с 01.07."+p.ContractEnd41+".":
            p.Name+" · продление до 31.05."+(p.ContractEnd41+years)+", "+Pay29.Text(wage,cut29)+" млн ₽/сезон. Вступит в силу 01.06."+p.ContractEnd41+".";
        Receive("Службы клуба","Продление контракта",result,Day);Log(result);return result;
    }
    void TopBonus41(){
        if(ReviewedBonus41==SeasonYear||Day<Schedule(SeasonYear).Last().Day)return;
        ReviewedBonus41=SeasonYear;
        SettleExtras41(false);
        ReadNewMarketResults();
        MarketAwards41();
        if(!ContractPolicy42.Bonuses)return;
        var top=regular41.Where(x=>x.Value.Points>0).OrderByDescending(x=>x.Value.Points).ThenByDescending(x=>x.Value.Goals).ThenBy(x=>x.Value.Games).ThenBy(x=>x.Key,StringComparer.Ordinal).Take(3);
        foreach(var r in top){
            var p=FindPro(r.Key);
            if(p==null||p.Team<0||p.TopThreeBonus41<=0||p.PaidBonus41>0)continue;
            p.PaidBonus41=p.TopThreeBonus41;
            Post(p.Team,new ClubEntry{Day=Day,Bonus=p.PaidBonus41*1000000L,Description=p.Name+" · премия за топ-3 бомбардиров"});
            Log(p.Name+" · "+r.Value.Points+" очк. Премия за топ-3 составила "+p.PaidBonus41+" млн ₽.");
        }
    }
    void ReviewDeals41(){
        if(Date.Month<3||Date.Month>7)return;
        if(!Nhl82.Is(Club) && ((Date.Month==3&&Date.Day==1)||(Date.Month==5&&Date.Day==15))){
            var pending=ContractsOf41(Club).Where(q=>q.ContractEnd41==SeasonYear+1&&q.NextWage41==0).OrderByDescending(q=>Estimate9(Club,q)+Retain64(q)).Select(q=>q.Name).ToArray();
            if(pending.Length>0)Receive("Службы клуба","Истекают контракты · "+pending.Length,
                "До 31 мая откройте карточку игрока и нажмите «Продлить контракт».\r\n"+string.Join(", ",pending)+".",Day);
        }
        if(Date.Month<6||Settled41==SeasonYear)return;
        Settled41=SeasonYear;
        foreach(int team in Offices7.Where(i=>!Nhl82.Is(i))){
            WagePlan41(team);
            var roster=ContractsOf41(team).ToArray();
            int available=AiLimit41(team)-OtherPayroll[team]-SigningCharge(team);
            bool lowerPlan=Active65 && Lower7(team);
            long cashRoom=available*Million41;
            foreach(var q in roster.Where(q=>q.ContractEnd41>SeasonYear+1||q.NextWage41>0)){
                if(q.ContractEnd41<=SeasonYear+1){
                    ActivateExtension64(q,SeasonYear+1);
                }else {
                    int ad;q.Wage=WageYear41(q,SeasonYear+2,out ad);
                    q.OpeningCommercial=ad;q.OpeningExempt=false;q.Years=q.ContractEnd41-SeasonYear-1;
                    var row=RatesG41.Rate(q,SeasonYear+2);
                    if(!q.Signed && row!=null && q.TermsG41!=null && q.TermsG41.Evidence!="model") q.TermsG41=RatesG41.Terms(row);
                    q.PaidBonus41=0;q.TopThreeBonus41=0;
                }
                available-=(int)Math.Ceiling(Charge41(q,FinanceYear41,q.InSystem,true)/1e6);
                if(lowerPlan)cashRoom-=Package41.Read(q,q.InSystem).Club;
            }

            var plan=Plan419(team);
            foreach(var q in RenewalOrder15(roster,team)){
                int need=q.Position=="Вратарь"?3:q.Position=="Защитник"?8:14;
                int kept=roster.Count(x=>x.Position==q.Position&&x.Team==team&&x.ContractEnd41>SeasonYear+1&&!x.InSystem);
                if(World73 && !Managed(team) && Keeper42(q) && (Lower7(team) || LowerSoon18(team))){
                    kept=roster.Count(x=>x.Team==team && x.ContractEnd41>SeasonYear+1 && !x.InSystem &&
                        x.ReturnDay<=August(SeasonYear+1) && LowerKeeper18(team,x));
                }
                int role=RenewalRole64(q);
                int term=(Managed(team)||q.AgeIn(FinanceYear41)>=33)?1:
                    plan.Youth>.44 && q.AgeIn(FinanceYear41)<=23 && Observe41(q,team).ExpectedGain>1.5?3:2;
                if(!Managed(team)) term=Term62(team,q);
                int cost=RenewalAsk41(q,term,role);
                bool keep=Managed(team)?Assisted(team)&&kept<need:(kept<need||Estimate9(team,q)>=81||q.AgeIn(SeasonYear)<=23&&Estimate9(team,q)+Observe41(q,team).ExpectedGain>=81&&kept<need+2);
                if(World73 && !Managed(team) && Keeper42(q) && (Lower7(team) || LowerSoon18(team)) &&
                    !LowerKeeper18(team,q))keep=false;
                if(!Managed(team)) keep=keep && SummerKeep62(team,q,cost,kept,need) &&
                    SummerRoom18(team,q,cost,kept,roster);
                int charge=q.AgeIn(FinanceYear41)<=20?0:cost;
                int reserve=lowerPlan?VacancyCost15(roster,team,q):ReservePayroll41(roster,team,q);
                if(!Suspended16(team) && keep && Renewal20(q,cost)==null && !Refuses42(q) && charge+reserve<=available && (!lowerPlan || (cost+reserve)*Million41<=cashRoom) &&
                    cost<=FutureRoom41(q,term) && q.Morale>=15 && q.Cooldown41<=Day && !Reserved85(q.Id)){
                    var renewal=Begin41("продление",q,team,automatic:true);
                    int included=cost-BaseDemand64(q,team,term,role,true);
                    q.Wage=cost;q.Years=term;q.Role=Hockey.Roles[role];q.Signed=true;
                    q.ContractStartSeason=SeasonYear+1;q.ReviewFrom=August(SeasonYear+1);q.RoleReview=null;
                    StartContract41(q,included);Finish41(renewal,q);available-=charge;cashRoom-=cost*Million41;
                    if(team==Club)Log("Штаб продлил договор · "+q.Name+" · "+cost+" млн ₽.");
                    continue;
                }
                var expiration=Begin41("истечение",q,-1,automatic:true);
                EndPlayerCommitments(q);
                if(Farm.Remove(q)){Players.Add(q);q.AffiliateId=0;}
                q.Team=-1;q.Signed=q.OpeningExempt=false;
                q.Spell64=null;q.Included64=q.NextIncluded64=0;
                q.Years=q.ContractEnd41=q.TopThreeBonus41=q.OpeningCommercial=q.WaiverUntil=q.ShortUntil=0;
                q.Claims.Clear();q.ReviewFrom=q.ClubEntryDay=-1;q.Role=null;q.AppearanceDays.Clear();
                q.Wage=MarketWage(q);
                Finish41(expiration,q);q.TermsG41=null;
                ContinueGenerated(q,team);
                if(team==Club||Estimate9(-1,q)>=84)Log(q.Name+" · контракт истёк. "+(q.Team<0?"Игрок покинул клуб.":"Вернулся в резерв."));
            }
        }
    }
 }
}
