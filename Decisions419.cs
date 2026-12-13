using System;
using System.Linq;

namespace HockeyOffice
{
    internal struct Trade419
    {
        internal ClubDecision419 Seller, Buyer;
        internal int Minimum, Maximum;
        internal bool Fits(int payment) { return Minimum<=payment && payment<=Maximum; }
    }

    public partial class Career
    {
        // The clerk can reject illegal payments. Only automated managers enforce their own
        // valuation; a human can choose to overpay after seeing the impact on the club.
        internal Trade419 TradeCase419(Player target,Player offered)
        {
            int a=target.Team,b=offered.Team;
            var sell=Assess419(a,target,offered);
            var buy=Assess419(b,offered,target);
            int floor=(int)Math.Ceiling(sell.Required)+RivalPremium(target,b);
            int ceiling=(int)Math.Floor(-buy.Required)-RivalPremium(offered,a);
            return new Trade419 {
                Seller=sell, Buyer=buy,
                Minimum=Math.Max(floor,-Math.Max(0,Cash[a]-ProtectedFunds(a))),
                Maximum=Math.Min(ceiling,Math.Max(0,Cash[b]-ProtectedFunds(b)))
            };
        }

        static string PublicReason419(string issue)
        {
            if(issue==null)return null;
            if(issue.Contains("дефицит"))return "по прогнозу возможен кассовый разрыв.";
            if(issue.Contains("пола"))return "слишком низкие оклады относительно пола.";
            if(issue.Contains("сезона"))return "не хватит места под потолком будущего сезона.";
            if(issue.Contains("премий"))return "не остаётся резерва для премий.";
            if(issue.Contains("денег"))return "не хватает средств на выплату.";
            return "не удастся зарегистрировать состав под потолком.";
        }

        // A brief ranking for the shortlist. Final decisions use the two complete rosters.
        internal double Rank419(Player p,int t,int proposed=0)
        {
            var market=MarketFactors41(p);
            var f=Observe41(p,t);
            var plan=Plan419(t);
            double merit=f.Rating+.24*(f.Fit-f.Rating)+.12*(f.RoleScore-f.Rating);
            double horizon=(.17+.28*plan.Youth)*f.ExpectedGain;
            double cost=proposed>0 ? proposed : p.Team<0 ? market.Value : ExpectedCost419(p,t,FinanceYear41);
            double savings=Measurements.Bound((market.Value-cost)*(.055+.044*plan.Budget),-10,6);
            double record=Measurements.Bound(market.Form+market.Last+market.Trophies,-.28,.65)*6;
            return merit+horizon+savings+record+ScoutDeviation(p,t)-Math.Min(9,Math.Max(0,p.ReturnDay-Day)*.12);
        }
        internal double CallPriority419(Player p,int t)
        {
            var f=Observe41(p,t);
            // Load is temporary: affect how urgently cover is needed, never the sale price.
            return Measurements.Bound((f.Load-40)/22,0,2)+Measurements.Bound(f.Acute-1.6,0,1.2)
                +Measurements.Bound((45-f.Form)/25,0,1);
        }

        internal int PurchaseBid419(Player p,int t,double gain,double deployment)
        {
            var plan=Plan419(t);
            double pressure=FinancialPressure(t);
            double skill=Measurements.Bound((FinanceSkill(t)-55)/45.0,0,1);
            double error=(1-skill)*.12*(Health.Risk("fee/"+t+"/"+p.Id+"/"+SeasonYear)-50)/50.0;
            double share=Measurements.Bound(.88+.06*plan.Win-.12*plan.Budget-.10*pressure+
                .05*Math.Min(1,Math.Max(0,deployment)/10)+error,.58,1);
            int room=Math.Max(0,Cash[t]-ProtectedFunds(t));
            return Math.Min(room,Math.Max(0,(int)Math.Floor(gain*share)));
        }
        internal string SwapAdvice419(Player target,Player give,int payment)
        {
            if(target==null || give==null || give.Team!=Club || target.Team<0 || target.Team==Club)
                return "Проверьте участников обмена.";
            var estimate=Assess419(Club,give,target,binding:false);
            string sport=estimate.Depth>3 ? "Замена слабее на позиции «"+Role419(give,Map419(give,Club))+"»." :
                estimate.Depth< -3 ? "Усилим ротацию." : "Глубина состава почти не изменится.";
            if(PrivatePay41(target))return sport+" Суммы приблизительны до уточнения гарантии.";
            string cost=estimate.Required+payment>4 ? "По оценке штаба уступаем в цене." :
                estimate.Required+payment< -4 ? "Условия выгодны нашему клубу." : "Сопоставимая ценность.";
            return sport+" "+cost;
        }
    }
}
