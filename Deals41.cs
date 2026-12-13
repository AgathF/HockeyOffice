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
        internal static readonly Dictionary<string,string[]> Pay=LeagueData.ReadRows("SalaryYears41.csv").ToDictionary(r=>r[0]+":"+r[1]);
    }
    void FixAge41(Player p){
        int age;
        if(p.BirthYear==0&&MoneyData41.Age.TryGetValue(p.Id,out age))p.BirthYear=2026-age;
    }
    IEnumerable<Player> ContractsOf41(int t){
        return Players.Concat(Farm).Where(x=>x.Team==t&&!x.Retired&&!x.JuniorRights&&!x.Relief);
    }
    internal int ExtraCap41(int t,Player add=null,Player drop=null){
        int commercial=0;
        foreach(var p in Players) if(p.Team==t&&p!=drop&&!p.Signed&&!p.Relief&&!p.JuniorRights)commercial+=p.OpeningCommercial;
        foreach(var p in Farm)if(p.Team==t&&p!=drop&&!p.Signed&&!p.JuniorRights)commercial+=p.OpeningCommercial;
        if(add!=null&&!add.Signed)commercial+=add.OpeningCommercial;
        return Math.Max(0,commercial-50);
    }
    int TradeCharge41(int t,Player add,Player drop=null){
        return CapCharge(add)-(drop==null?0:CapCharge(drop))+ExtraCap41(t,add,drop)-ExtraCap41(t);
    }
    void BalanceOpening41(bool old) {
        foreach(int team in Hockey.Teams) {
            var a=ContractsOf41(team).ToArray();
            int raw=a.Sum(p=>CapCharge(p))+ExtraCap41(team)+SigningCharge(team);
            int excess=raw-SalaryCap;
            if(excess>0){
                var modeled=a.Where(p=>!p.Signed&&!LeagueAssessment.Pay.ContainsKey(p.Id)&&p.Wage>1&&CapCharge(p)>0).OrderByDescending(p=>p.Wage).ToArray();
                int remaining=modeled.Sum(p=>p.Wage-1);
                foreach(var p in modeled){
                    if(excess<=0)break;
                    int room=p.Wage-1;
                    int cut=Math.Min(room,(int)Math.Ceiling(excess*(double)room/Math.Max(1,remaining)));
                    p.Wage-=cut;p.StartingMarketWage=p.Wage;
                    excess-=cut;remaining-=room;raw-=cut;
                }
            }
            OtherPayroll[team]=Math.Max(old?0:Math.Max(0,SalaryFloor-raw),Math.Min(OtherPayroll[team],Math.Max(0,SalaryCap-raw)));
        }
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
                if(!fresh&&p.ClubEntryDay<=0) {
                    LeagueAssessment.OpeningPay(p);p.StartingMarketWage=p.Wage;
                }
                if(p.Id=="sim100024")p.TopThreeBonus41=50;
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
        if(SeasonYear==2026)BalanceOpening41(!fresh);
        SeedAcademies41();
        if(Date.Month==6||Date.Month==7)ReviewDeals41();
    }
    internal string ContractText41(Player p) {
        if(p.Retired)return "Завершил";
        if(p.JuniorRights||p.Relief)return "Резерв";
        if(p.Team<0)return "Свободен";
        int end=p.ContractEnd41;
        if(end<=0)end=Math.Max(SeasonYear,p.ContractStartSeason)+Math.Max(1,p.Years);
        return (p.EstimatedEnd41||p.ContractEnd41==0?"≈":"")+"31.05."+end;
    }
    internal string DealText41(Player p) {
        if(p.JuniorRights||p.Relief)return "Права клуба · условия основной команды при вызове.";
        string pay=p.OpeningCommercial>0&&!p.Signed?(p.Wage-p.OpeningCommercial)+" оклад + "+p.OpeningCommercial+" реклама = "+p.Wage:p.Wage.ToString();
        string text="Доход за сезон · "+pay+" млн ₽"+(p.Signed?" · "+p.Role:LeagueAssessment.Pay.ContainsKey(p.Id)?" · оценка прессы":" · игровая оценка");
        if(p.TopThreeBonus41>0)text+="\r\nЕщё "+p.TopThreeBonus41+" млн ₽ за топ-3 бомбардиров регулярки"+(p.PaidBonus41>0?" · выплачено":"");
        if(!p.Signed&&p.OpeningCommercial>0)text+="\r\nПод потолком до учёта лимита клуба · "+CapCharge(p)+" млн ₽. Реклама сверх 50 млн ₽ на клуб учитывается в ведомости.";
        if(p.EstimatedEnd41)text+="\r\n≈ Срок оценён по годам выплат или игровой модели.";
        if(p.NextWage41>0)text+="\r\nПродлён с 01.06."+p.ContractEnd41+" по 31.05."+(p.ContractEnd41+p.NextTerm41)+" · "+p.NextWage41+" млн ₽ · "+Hockey.Roles[p.NextRole41];
        return text;
    }
    void StartContract41(Player p) {
        p.ContractEnd41=p.ContractStartSeason+Math.Max(1,p.Years);
        p.EstimatedEnd41=false;
        p.TopThreeBonus41=p.NextWage41=p.NextTerm41=p.NextRole41=p.OpeningCommercial=p.Cooldown41=0;
        p.OpeningExempt=false;
    }
    internal int RenewalAsk41(Player p,int years,int role) {
        double conflict=Measurements.Bound(.002*(50-p.TrustOwner)+.0015*(50-p.TrustCoach)+.001*(50-p.Morale),-.07,.19);
        double term=p.AgeIn(SeasonYear)<25?.037*(years-1):p.AgeIn(SeasonYear)>31?-.026*(years-1):0;
        int expected=p.Overall>=83?2:p.Overall>=75?1:0;
        double rate=(1+conflict+term+.046*Math.Max(-1,expected-role));
        return Math.Max(2,(int)Math.Ceiling(Math.Max(MarketWage(p),p.Wage*(p.AgeIn(SeasonYear)>=34?.72:.90))*rate));
    }
    static int WageYear41(Player p,int end,out int ad){
        ad=0;
        if(p.ContractEnd41<end)return end<=p.ContractEnd41+p.NextTerm41?p.NextWage41:0;
        string[] data;
        if(!p.Signed&&MoneyData41.Pay.TryGetValue(p.Id+":"+end,out data)){
            ad=string.IsNullOrEmpty(data[3])?0:(int)Math.Round(LeagueData.Number(data[3]));
            return Math.Max(1,(int)Math.Round(LeagueData.Number(data[2])))+ad;
        }
        ad=p.Signed?0:p.OpeningCommercial;return p.Wage;
    }
    internal int FutureRoom41(Player p,int years){
        int min=1000;
        for(int yr=p.ContractEnd41+1;yr<=p.ContractEnd41+years;yr++){
            int total=OtherPayroll[p.Team],ad=0;
            foreach(var q in ContractsOf41(p.Team).Where(q=>q!=p)){
                int part;total+=WageYear41(q,yr,out part);ad+=part;
            }
            min=Math.Min(min,1000-total+Math.Min(50,ad));
        }
        return min;
    }
    internal string Renew41(Player p,int years,int wage,int role){
        if(p==null||p.Team!=Club||p.Retired||p.JuniorRights||p.Relief||!ContractsOf41(Club).Contains(p))return "Игрок недоступен для продления.";
        if(p.NextWage41>0)return "Продление уже подписано.";
        if(years<1||years>4||role<0||role>2||wage<1||wage>250)return "Проверьте параметры предложения.";
        if(Day<p.Cooldown41)return "Агент вернётся к переговорам "+DateOf(p.Cooldown41)+".";
        if(wage>FutureRoom41(p,years))return "Предложение превышает доступный лимит будущего сезона.";
        int ask=RenewalAsk41(p,years,role);
        if(wage<ask){
            if(wage<ask*.82){p.Cooldown41=Day+7;p.TrustOwner=Math.Max(0,p.TrustOwner-5);p.Morale=Math.Max(0,p.Morale-3);
                return "Агент счёл сумму слишком низкой. Доверие снизилось. Вернуться можно "+DateOf(p.Cooldown41)+".";}
            return "Встречное требование · "+ask+" млн ₽ за сезон. Можно изменить срок или роль.";
        }
        p.NextWage41=wage;p.NextTerm41=years;p.NextRole41=role;
        string result=p.Name+" · продление до 31.05."+(p.ContractEnd41+years)+", "+wage+" млн ₽/сезон. Вступит в силу 01.06."+p.ContractEnd41+".";
        Receive("Службы клуба","Продление контракта",result,Day);Log(result);return result;
    }
    void TopBonus41(){
        if(ReviewedBonus41==SeasonYear||Day<Schedule(SeasonYear).Last().Day)return;
        ReviewedBonus41=SeasonYear;
        ReadNewMarketResults();
        var top=regular41.OrderByDescending(x=>x.Value.Points).ThenByDescending(x=>x.Value.Goals).ThenBy(x=>x.Value.Games).ThenBy(x=>x.Key,StringComparer.Ordinal).Take(3);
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
        if((Date.Month==3&&Date.Day==1)||(Date.Month==5&&Date.Day==15)){
            var pending=ContractsOf41(Club).Where(q=>q.ContractEnd41==SeasonYear+1&&q.NextWage41==0).OrderByDescending(q=>q.Overall).Select(q=>q.Name).ToArray();
            if(pending.Length>0)Receive("Службы клуба","Истекают контракты · "+pending.Length,
                "До 31 мая откройте карточку игрока и нажмите «Продлить контракт».\r\n"+string.Join(", ",pending)+".",Day);
        }
        if(Date.Month<6||Settled41==SeasonYear)return;
        Settled41=SeasonYear;
        foreach(int team in Hockey.Teams){
            WagePlan41(team);
            var roster=ContractsOf41(team).ToArray();
            int available=AiLimit41(team)-OtherPayroll[team]-SigningCharge(team),ads=0;
            foreach(var q in roster.Where(q=>q.ContractEnd41>SeasonYear+1||q.NextWage41>0)){
                if(q.ContractEnd41<=SeasonYear+1){
                    q.Wage=q.NextWage41;q.Years=q.NextTerm41;q.Role=Hockey.Roles[q.NextRole41];
                    q.Signed=true;q.ContractStartSeason=SeasonYear+1;q.ReviewFrom=August(SeasonYear+1);q.RoleReview=null;
                    StartContract41(q);
                }else {
                    int ad;q.Wage=WageYear41(q,SeasonYear+2,out ad);
                    q.OpeningCommercial=ad;q.OpeningExempt=false;q.Years=q.ContractEnd41-SeasonYear-1;
                }
                available-=q.Wage;ads+=q.OpeningCommercial;
            }
            available+=Math.Min(50,ads);
            foreach(var q in roster.Where(q=>q.ContractEnd41<=SeasonYear+1).OrderByDescending(q=>q.Overall+.09*(q.Ceiling-q.Overall))){
                int need=q.Position=="Вратарь"?3:q.Position=="Защитник"?8:14;
                int kept=roster.Count(x=>x.Position==q.Position&&x.Team==team&&x.ContractEnd41>SeasonYear+1&&!x.InSystem);
                int role=q.Overall>=83?2:q.Overall>=75?1:0;
                int term=(Managed(team)||q.AgeIn(SeasonYear)>=33)?1:2;
                int cost=RenewalAsk41(q,term,role);
                bool keep=Managed(team)?Assisted(team)&&kept<need:(kept<need||q.Overall>=81||q.AgeIn(SeasonYear)<=23&&q.Ceiling>=82&&kept<need+2);
                if(keep && cost+ReservePayroll41(roster,team,q)<=available && cost<=FutureRoom41(q,term) && q.Morale>=15 && q.Cooldown41<=Day){
                    q.Wage=cost;q.Years=term;q.Role=Hockey.Roles[role];q.Signed=true;
                    q.ContractStartSeason=SeasonYear+1;q.ReviewFrom=August(SeasonYear+1);q.RoleReview=null;
                    StartContract41(q);available-=cost;
                    if(team==Club)Log("Штаб продлил договор · "+q.Name+" · "+cost+" млн ₽.");
                    continue;
                }
                EndPlayerCommitments(q);
                if(Farm.Remove(q)){Players.Add(q);q.AffiliateId=0;}
                q.Team=-1;q.Signed=q.OpeningExempt=false;
                q.Years=q.ContractEnd41=q.TopThreeBonus41=q.OpeningCommercial=q.WaiverUntil=q.ShortUntil=0;
                q.Claims.Clear();q.ReviewFrom=q.ClubEntryDay=-1;q.Role=null;q.AppearanceDays.Clear();
                q.Wage=MarketWage(q);
                ContinueGenerated(q,team);
                if(team==Club||q.Overall>=84)Log(q.Name+" · контракт истёк. "+(q.Team<0?"Игрок покинул клуб.":"Вернулся в резерв."));
            }
        }
    }
 }
}