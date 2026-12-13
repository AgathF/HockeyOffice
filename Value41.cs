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
            internal int Games, Goals, Assists, Shots, Saves, Against, Shutouts, Wins, Takes, Recovers, Power, Short, Even, Ice, AgainstEven, BestStage, Team;
            internal double Weight;
            internal int Points { get {return Goals+Assists;} }
            internal void Add(PeriodGame game,MatchPlayer p){
                Games++; Goals+=p.Goals; Assists+=p.Assists; Shots+=p.Shots; Saves+=p.Saves; Against+=p.Against;
                if(p.Goalie&&p.IceSeconds>=3300&&p.Against==0)Shutouts++;
                if(p.Goalie&&p.IceSeconds>=1800&&game.Score[p.Side]>game.Score[1-p.Side])Wins++;
                Takes+=p.Takeaways;Recovers+=p.Recoveries; Power+=p.PowerSeconds; Short+=p.KillSeconds;Even+=p.EvenSeconds;Ice+=p.IceSeconds;
                AgainstEven+=p.EvenGoalsAgainst;BestStage=Math.Max(BestStage,game.Stage);
                Team=game.TeamAt(p.Side);
                Weight+=1+.08*Math.Max(0,game.Stage-2);
            }
            internal double Performance(Player p,bool playoffs) {
                if(Games==0)return 0;
                bool goalie=p.Position=="Вратарь",d=p.Position=="Защитник";
                double equivalent=Math.Min(Games,Ice/(60*Development33.NormalMinutes(p.Position)));
                double sample=equivalent/(equivalent+(playoffs?8.0:19.0));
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
                    double benchmark=(d?.088:.126)*usage*(playoffs?.94:1)+.055*Power/Math.Max(1.0,Ice);
                    double defence=(.016*Takes+.004*Recovers)/Games + Math.Min(.044,Short/(Games*3500.0))
                         -.034*AgainstEven/Games;
                    // Value clean defensive minutes even when no points were recorded.
                    double suppression=d ? .042*Measurements.Bound((Even/1200.0-AgainstEven)/Games,-1,1) : 0;
                    signal=(d?.76:1)*(scoring-benchmark)+(d?1.24:.45)*defence+suppression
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
            var f=Observe41(p,-1);
            int kind=p.Position=="Вратарь"?0:p.Position=="Защитник"?1:2;
            double market=WageCurve41.Estimate(f.Rating,f.Age,kind)*KhlRules41.Ceiling(FinanceYear41)/950.0;
            var e=new Effects41{Base=market*(1+ProfileEffect41(p,f)),Model=market};
            // OVR already reprices permanent growth. Charge only a visible role residual.
            e.Skills=ProfileResidual419(f);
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
            foreach(int y in f.Cups) {
                if(y==SeasonYear+1) e.Trophies+=po==null?0:.095*Math.Min(1,po.Games/12.0);
                else e.Trophies+=.052*Math.Pow(.55,Math.Max(0,SeasonYear-y));
            }
            if(p.LastHonour41>0)e.Trophies+=.06*Math.Pow(.55,Math.Max(0,SeasonYear-p.LastHonour41));
            e.Trophies=Math.Min(.20,e.Trophies);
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
            if(p.Team!=Club)return ScoutMoney41(p,Best(p)?.Span??22);
            var v=PriceG41(p,Club);
            var f=Observe41(p,Club);
            string start=p.Opening!=null && p.Opening.Year==SeasonYear ?
                " с "+p.Opening.MarketWage+" до "+e.Value+" млн ₽/год · рейтинг "+p.Opening.Rating+" → "+p.Overall :
                " "+e.Value+" млн ₽/год";
            string practice="Официальные минуты КХЛ "+f.Seconds/60+" · из них ББ "+f.Power/60+" и БМ "+f.Kill/60+
                " · ВХЛ "+f.Vhl/60+" · МХЛ "+f.Mhl/60;
            string balance=v.Surplus>=0?"Экономия против рынка ≈ ":"Переплата против рынка ≈ ";
            string honour=e.Trophies>0 && f.Cups.Length>0?" ("+string.Join(", ",f.Cups.OrderBy(y=>y))+")":"";
            return "Рыночная гарантия"+start+"\r\n"+
                "Возраст и амплуа "+e.Model.ToString("F1")+" млн ₽ · с учётом спроса и травм "+e.Base.ToString("F1")+
                "\r\nПрофиль "+Pct41(e.Skills)+"  ·  прошлый сезон "+Pct41(e.Last)+"  ·  регулярка "+Pct41(e.Reg)+
                "\r\nПлей-офф "+Pct41(e.CupGames)+"  ·  место и раунд "+Pct41(e.Finish)+"  ·  награды и Кубки "+Pct41(e.Trophies)+honour+
                "\r\n"+line+practice+"\r\n"+(f.LoggedK!=f.Seconds || p.Progress33==null ?
                "Журнал занятий может включать товарищеские матчи или быть неполным.\r\n":"")+
                "Ценность для клуба ≈ "+v.Club.ToString("F1")+" млн ₽   ·   переход ≈ "+ClubFee(p)+" млн ₽\r\n"+
                balance+Math.Abs(v.Surplus).ToString("F1")+" млн ₽ за остаток срока с дисконтом"+
                "\r\n"+(p.NextWage41>0?"Продление подписано · "+p.NextWage41+" млн ₽/год":
                "Запрос на 2 года ≈ "+Demand41(p,Club,2,1,true)+" млн ₽/год при роли «"+Hockey.Roles[1]+"»")+
                "\r\nКратковременная форма влияет на готовность. Действующая гарантия сохраняется.";
        }
    }
}