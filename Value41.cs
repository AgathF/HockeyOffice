using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
namespace HockeyOffice
{
    public partial class Player {
        [XmlAttribute] public double LastForm41;
        [XmlAttribute] public int ContractEnd41;
        [XmlAttribute] public bool EstimatedEnd41;
        [XmlAttribute] public int NextWage41;
        [XmlAttribute] public int NextTerm41;
        [XmlAttribute] public int NextRole41;
        [XmlAttribute] public int Cooldown41;
        [XmlAttribute] public int TopThreeBonus41;
        [XmlAttribute] public int PaidBonus41;
    }
    public partial class Career {
        internal sealed class Production41 {
            internal int Games, Goals, Assists, Shots, Saves, Against, Shutouts, Wins, Takes, Recovers, Short, Even, Ice, AgainstEven, BestStage, Team;
            internal double Weight;
            internal int Points { get {return Goals+Assists;} }
            internal void Add(PeriodGame game,MatchPlayer p){
                Games++; Goals+=p.Goals; Assists+=p.Assists; Shots+=p.Shots; Saves+=p.Saves; Against+=p.Against;
                if(p.Goalie&&p.IceSeconds>=3300&&p.Against==0)Shutouts++;
                if(p.Goalie&&p.IceSeconds>=1800&&game.Score[p.Side]>game.Score[1-p.Side])Wins++;
                Takes+=p.Takeaways;Recovers+=p.Recoveries; Short+=p.KillSeconds;Even+=p.EvenSeconds;Ice+=p.IceSeconds;
                AgainstEven+=p.EvenGoalsAgainst;BestStage=Math.Max(BestStage,game.Stage);
                Team=game.TeamAt(p.Side);
                Weight+=1+.08*Math.Max(0,game.Stage-2);
            }
            internal double Performance(Player p,bool playoffs) {
                if(Games==0)return 0;
                bool goalie=p.Position=="Вратарь",d=p.Position=="Защитник";
                double sample=Games/(Games+(playoffs?8.0:19.0));
                double minutes=Ice/(60.0*Games);
                double signal;
                if(goalie) {
                    int faced=Saves+Against;
                    sample=faced/(faced+(playoffs?205.0:420.0));
                    double savesAbove=(Saves-(playoffs?.920:.915)*faced)/Math.Max(1,faced);
                    signal=8.1*savesAbove+.16*Shutouts/Games+.065*(Wins/(double)Games-.5)+.018*(minutes-46)/14;
                }else {
                    double scoring=((d?.44:.355)*Goals+(d?.34:.27)*Assists)/Games;
                    // Expected scoring depends on role and minutes. A sheltered cameo is not a full game.
                    double usage=Measurements.Bound(minutes/(d?18.0:14.5),.60,1.3);
                    double benchmark=(d?.088:.126)*usage*(playoffs?.94:1);
                    double defence=(.016*Takes+.004*Recovers)/Games + Math.Min(.044,Short/(Games*3500.0))
                         -.034*AgainstEven/Games;
                    signal=scoring-benchmark+(d?1.12:.45)*defence
                        +.009*(Shots/(double)Games-(d?1.25:1.75))+.052*(usage-1);
                }
                return Measurements.Bound(signal*sample*(playoffs?.76*Weight/Games:1),playoffs?-.09:-.18,playoffs?.22:.42);
            }
        }
        readonly Dictionary<string,Production41> regular41=new Dictionary<string,Production41>();
        readonly Dictionary<string,Production41> playoffs41=new Dictionary<string,Production41>();
        int tableCount41=-1;
        int[] ranks41;
        internal void TrackStats41(PeriodGame g,MatchPlayer s){
            var dict=g.Stage==1?regular41:playoffs41;
            Production41 value;
            if(!dict.TryGetValue(s.Id,out value))dict[s.Id]=value=new Production41();
            value.Add(g,s);
        }
        internal struct Effects41 {
            internal double Reg, CupGames, Finish, Trophies, Last, Skills, Model, Base;
            internal double Form {get{return Reg+CupGames+Finish;}}
            internal int Value {get{return Math.Max(1,Math.Min(210,(int)Math.Round(Base*(1+Measurements.Bound(Form+Last+Skills+Trophies,-.28,.85)))));}}
        }
        internal Effects41 MarketFactors41(Player p){
            ReadNewMarketResults();
            int grade=p.StartingMarketRating>0?p.StartingMarketRating:p.Overall;
            double anchor=Math.Max(1,p.StartingMarketWage>0?p.StartingMarketWage:p.Wage);
            int kind=p.Position=="Вратарь"?0:p.Position=="Защитник"?1:2;
            int age=p.AgeIn(SeasonYear);
            double market=WageCurve41.Estimate(p.Overall,age,kind);
            double past=WageCurve41.Estimate(grade,Math.Max(18,age-Math.Max(0,SeasonYear-2026)),kind);
            double delta=p.Overall-grade;
            // Keep the relationship monotone beyond the sparsely populated ends of the training sample.
            double linked=anchor*Math.Pow(1.055,Math.Max(-20,Math.Min(18,delta)))*Math.Pow(market/Math.Max(1,past),.35);
            bool measured=LeagueAssessment.Pay.ContainsKey(p.Id);
            double retention=measured?.77:.43;
            if (anchor<=5 && p.Overall<70)retention=.88;
            retention*=Math.Pow(.69,Math.Max(0,SeasonYear-2026));
            double baseValue=linked*retention+market*(1-retention);
            if(p.Team>=0&&!p.JuniorRights&&!p.Signed&&p.ContractEnd41>SeasonYear&&measured)
                baseValue=Math.Max(baseValue,.94*p.Wage);
            if(p.Signed && p.Wage>0) baseValue=Math.Max(baseValue,Math.Min(1.24*market,p.Wage*.87));
            var e=new Effects41{Base=baseValue,Model=market};
            var start=p.Opening;
            if(start!=null&&start.Year==SeasonYear&&start.Skills!=null&&start.Skills.Length==6&&p.Attributes!=null){
                // Only residual development not already represented by rounded OVR.
                double skill=0;
                for(int i=0;i<6;i++)skill+=(p.Attributes[i]-start.Skills[i])/6.0;
                e.Skills=Measurements.Bound(.034*(skill-(p.Overall-start.Rating)),-.04,.04);
            }
            Production41 r,po;
            regular41.TryGetValue(p.Id,out r);playoffs41.TryGetValue(p.Id,out po);
            int games=r==null?0:r.Games;
            e.Last=(SeasonYear==2026?.009*Measurements.Bound(MarketPrior41(p),-5,10):.60*p.LastForm41)*(1-.83*Math.Min(1,games/60.0));
            if(r!=null) {
                e.Reg=r.Performance(p,false);
                if(tableCount41!=Games.Count||ranks41==null){
                    ranks41=new int[Hockey.Clubs.Length]; int rank=0;
                    foreach(var tr in Standings()) ranks41[tr.Club]=++rank;
                    tableCount41=Games.Count;
                }
                double credit=Math.Min(1,games/(kind==0?32.0:60.0));
                e.Finish=credit*(ranks41[r.Team]<=1?.05:ranks41[r.Team]<=4?.028:ranks41[r.Team]<=8?.014:0);
            }
            if(po!=null){
                e.CupGames=po.Performance(p,true);
                e.Finish+=.012*Math.Max(0,po.BestStage-2)*Math.Min(1,po.Games/10.0);
            }
            foreach(int y in CupYears(p)) {
                if(y==SeasonYear+1) e.Trophies+=po==null?0:.095*Math.Min(1,po.Games/12.0);
                else e.Trophies+=.052*Math.Pow(.55,Math.Max(0,SeasonYear-y));
            }
            e.Trophies=Math.Min(.16,e.Trophies);
            return e;
        }
        static readonly Dictionary<string,double> priors41 = new Dictionary<string,double>();
        double MarketPrior41(Player p) {
            double prior;
            if(priors41.TryGetValue(p.Id,out prior))return prior;
            MarketRecord keeper;
            string[] row;
            if (p.Position=="Вратарь"&&PreviousKeepers.TryGetValue(p.Id,out keeper))prior=keeper.Performance(p);
            else if(p.Position!="Вратарь"&&PreviousRegular.TryGetValue(p.Id,out row))
                prior=new MarketRecord{Games=int.Parse(row[7]),Points=int.Parse(row[4])}.Performance(p);
            else if(SeasonReview.For(p.Id)!=null)prior=SeasonReview.For(p.Id).PreviousPerformance(p);
            prior=Math.Max(prior,SeasonReview.ScoringPremium(p.Id)>0?SeasonReview.ScoringPremium(p.Id):-10);
            if(!p.Id.StartsWith("intake-"))priors41[p.Id]=prior;
            return prior;
        }
        void ArchiveForm41(){
            foreach(var p in Players.Concat(Farm.Where(x=>!x.JuniorRights))){
                if(!p.Retired)p.LastForm41=MarketFactors41(p).Form;
            }
        }
        internal int MarketWage(Player p) {return MarketFactors41(p).Value;}
        private int MarketAdjustment(Player p) {return MarketWage(p)-Math.Max(1,p.StartingMarketWage);}
        static string Pct41(double x){return (100*x).ToString("+0.#;-0.#;0")+"%";}
        internal string MarketSummary(Player p) {
            var e=MarketFactors41(p);
            Production41 r;
            string line="";
            if(regular41.TryGetValue(p.Id,out r))line= "Регулярка · "+r.Games+" игр · "+(p.Position=="Вратарь"
                ? (100.0*r.Saves/Math.Max(1,r.Saves+r.Against)).ToString("F1")+"% ОБ · "+r.Shutouts+" на ноль"
                : r.Goals+" + "+r.Assists+" = "+r.Points+" · отборы "+r.Takes+" · меньшинство "+r.Short/60+" мин")+"\r\n";
            return "Рыночный ориентир · "+e.Value+" млн ₽ за сезон"+(p.Team<0?"":"   /   переход ≈ "+ClubFee(p)+" млн ₽")+"\r\n"+
              "Сопоставимые игроки ≈ "+e.Model.ToString("F1")+" млн ₽ · база с учётом договора и роста "+e.Base.ToString("F1")+" млн ₽\r\n"+
              line+"Навыки сверх рейтинга "+Pct41(e.Skills)+"  ·  прошлый сезон "+Pct41(e.Last)+"  ·  регулярка "+Pct41(e.Reg)+
              "\r\nПлей-офф "+Pct41(e.CupGames)+"  ·  место и раунд "+Pct41(e.Finish)+"  ·  Кубки "+Pct41(e.Trophies)+
              (e.Trophies>0?" ("+string.Join(", ",CupYears(p).OrderBy(y=>y))+")":"")+"\r\nЭто оценка для переговоров. Действующий оклад сохраняется.";
        }
    }
}