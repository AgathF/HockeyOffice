using System;
using System.Linq;

namespace HockeyOffice
{
    internal struct EconomicFactors41
    {
        internal int Age, Rating, Games, Seconds;
        internal double Load, Form, ExpectedGain, Confidence, RoleScore, Stability;
    }
    internal interface IEconomicFactors41
    {
        EconomicFactors41 Observe(Career c, Player p, int observer, int games, int seconds);
    }
    // Read-only adapter for 0.41.7. G3.3 can replace this provider without
    // changing contracts or advancing fatigue, growth or random state.
    internal sealed class CurrentFactors41 : IEconomicFactors41
    {
        public EconomicFactors41 Observe(Career c, Player p, int observer, int games, int seconds)
        {
            int age=p.AgeIn(c.FinanceYear41);
            double confidence=observer<0 ? .4 : Math.Min(.94, c.ScoutConfidence(observer,p)/100.0);
            bool own=observer>=0 && observer==p.Team;
            int width=own ? 5 : Math.Max(7,18-(int)(confidence*10));
            double potential=own || p.Known || observer==c.Club && c.Best(p)!=null
                ? Math.Max(0,(p.Ceiling/width+.5)*width-p.Overall) : Math.Max(0,84-p.Overall)*.48;
            int k=p.Position=="Вратарь" ? 2 : p.Position=="Защитник" ? 1 : 0;
            double role=p.Overall, stable=.5;
            if(p.Profile31?.Points!=null)
            {
                var pts=p.Profile31.Points;
                role=Skills31.Roles[k].Score(pts)/100.0;
                var keys=p.Profile31.Keys;
                var focus=keys.FirstOrDefault(x=>x.Key==(k==2 ? "g_concentration" : "composure"));
                if(focus!=null)stable=Measurements.Bound((pts[focus.Index]-55)/40.0,0,1);
            }
            return new EconomicFactors41 {
                Age=age, Rating=p.Overall, RoleScore=role, Confidence=confidence, Games=games, Seconds=seconds,
                Load=p.Fatigue, Form=p.Rhythm, Stability=stable,
                ExpectedGain=Measurements.Bound((26-age)/6.0,0,1)*Math.Min(14,potential*confidence+4*(1-confidence))
            };
        }
    }

    internal struct Price41
    {
        internal double Fair, Surplus, Transfer, Club, Upside, Need, Risk, Range;
    }
    public partial class Career
    {
        internal IEconomicFactors41 FactorsG41=new CurrentFactors41();
        internal EconomicFactors41 Observe41(Player p,int observer)
        {
            Production41 r;
            regular41.TryGetValue(p.Id,out r);
            return FactorsG41.Observe(this,p,observer,r?.Games ?? 0,r?.Ice ?? 0);
        }
        internal string RoleG41(Player p)
        {
            if(p.Position=="Вратарь") return "G";
            var map=PublicPositions32.Recorded(this,p);
            if(PublicPositions32.Rated(map))
            {
                int i=map.IndexOf(map.Where(x=>x>='1' && x<='3').Max());
                if (i>=0 && i<6) return Skills31.Slots[i];
            }
            if(p.Position=="Защитник")return "D";
            return p.FaceoffRating>=76 ? "C" : "W";
        }
        bool Covers41(Player p,string role)
        {
            if(role=="G")return p.Position=="Вратарь";
            if(role=="D")return p.Position=="Защитник";
            if(role=="W")return p.Position=="Нападающий" && RoleG41(p)!="C";
            var map=PublicPositions32.Recorded(this,p);
            int i=Array.IndexOf(Skills31.Slots,role);
            return (map!=null && i>=0 && i<map.Length && map[i]>='2' && map[i]<='3') || RoleG41(p)==role;
        }
        double ProfileEffect41(Player p)
        {
            var f=Observe41(p,-1);
            var map=PublicPositions32.Recorded(this,p);
            int breadth=map==null ? 0 : Math.Max(0,map.Count(x=>x=='2' || x=='3')-1);
            double injury=Math.Min(.115, Injuries.Where(x=>x.PlayerId==p.Id && x.Day>=Day-480)
                .Sum(x=>Math.Max(0,Math.Min(Day,x.ReturnDay)-x.Day))*.0014);
            double demand=Math.Min(.085,AgentOffers.Count(o=>o.PlayerId==p.Id)*.017);
            double skill=Measurements.Bound((f.RoleScore-f.Rating)*.007,-.045,.045);
            return skill + Math.Min(.05,breadth*.021) + (RoleG41(p)=="C" ? .025 : 0)
                + demand + .045*(f.Stability-.5)-injury;
        }
        internal Price41 PriceG41(Player p,int buyer)
        {
            double fair=MarketWage(p);
            var f=Observe41(p,buyer);
            int term=Math.Max(0,p.ContractEnd41-FinanceYear41)+Math.Max(0,p.NextTerm41);
            int left=Math.Min(8,term);
            double surplus=0;
            for(int i=0;i<left;i++)
            {
                double remaining=i==0 ? Math.Max(0,(KhlRules41.End(FinanceYear41)-Date).Days-1)/(double)KhlRules41.Days(FinanceYear41) : 1;
                double change=1+Math.Min(.33,.024*f.ExpectedGain*i)-Math.Min(.55,.038*Math.Max(0,f.Age+i-30)*i);
                double cost=i==0 ? Package41.Read(p,payer:buyer).Club/1e6 : WageAt41(p,FinanceYear41+i);
                surplus+=(fair*change-cost)*remaining*Math.Pow(.86,i);
            }
            string role=RoleG41(p);
            int slots=role=="G" ? 2 : role=="D" ? 6 : role=="W" ? 8 : role=="C" ? 4 : 3;
            var squad=Players.Where(x=>x.Team==buyer && x!=p && !x.Retired).ToArray();
            int alternatives=squad.Count(x=>x.ReturnDay<=Day+10 && Covers41(x,role) && x.Overall>=f.Rating-5);
            double shortage=Measurements.Bound(1-alternatives/(double)slots,-.5,1);
            double rebuild=Measurements.Bound((ProfileFor(buyer).Target-4)/13.0,0,1);
            double old=squad.Length==0 ? 0 : squad.Average(x=>x.AgeIn(FinanceYear41))-27;
            double upside=f.ExpectedGain*(1.9+.72*Math.Min(4,left));
            double risk=Math.Min(.3,Math.Max(0,p.ReturnDay-Day)/220.0)+Math.Max(0,f.Age-32)*.021;
            double value=(.52+.08*Math.Min(3,left)-risk)*fair + .47*surplus + upside;
            double fit=(EstimatedFit(p,buyer,ClubStyle(buyer))-f.Rating)*.58;
            double strategy=upside*(rebuild*.35+Measurements.Bound(.05*old,-.15,.18)) +
                (1-rebuild)*Math.Max(0,f.Rating-81)*1.5;
            double uncertainty=(1-f.Confidence)*.28+.07+Math.Max(0,82-FinanceSkill(buyer))*.002;
            double noise=Measurements.Bound(ScoutDeviation(p,buyer)*.02,-uncertainty,uncertainty);
            return new Price41 {Fair=fair, Surplus=surplus, Transfer=value, Range=uncertainty, Risk=risk,
                Upside=upside, Need=shortage, Club=value+fit+strategy+fair*(.26*shortage+noise)};
        }

        internal int ReplacementG41(Player lost,Player incoming)
        {
            int t=lost.Team;
            string role=RoleG41(lost);
            double best=Players.Where(q=>q.Team==t && q!=lost && q.ReturnDay<=Day+7 && Covers41(q,role))
                .Select(q=>(double)q.Overall).DefaultIfEmpty(63).Max();
            double internalOption=Farm.Where(q=>q.Team==t && q.ReturnDay<=Day && q.WaiverUntil==0 && Covers41(q,role))
                .Select(q=>q.Overall-2.0).DefaultIfEmpty(60).Max();
            best=Math.Max(best,internalOption);
            if(incoming!=null && Covers41(incoming,role) && incoming.ReturnDay<=Day+7)
                best=Math.Max(best,incoming.Overall);
            double gap=Math.Max(0,lost.Overall-best);
            return (int)Math.Ceiling(gap*(2.5+.015*FinanceSkill(t)));
        }
        internal int SwapNeed41(Player lost,Player incoming)
        {
            int t=lost.Team;
            var a=PriceG41(lost,t);var b=PriceG41(incoming,t);
            double premium=ReplacementG41(lost,incoming);
            double star=lost.Overall>=85 && incoming.Overall<lost.Overall-2 ? .32*a.Fair : 0;
            return (int)Math.Ceiling(a.Club-b.Club+premium+star);
        }
        internal int Demand41(Player p,int buyer,int years,int role,bool renewal)
        {
            var f=Observe41(p,buyer);
            double fair=MarketWage(p);
            int rank=Players.Count(x=>x.Team==buyer && x!=p && x.Position==p.Position && x.Overall>=p.Overall);
            double chance=Measurements.Bound((12-ProfileFor(buyer).Target)/12.0,-.6,1);
            double blocked=Measurements.Bound((rank+1.0)/RoleSlots(p.Position)-.5,-.4,1);
            int goal=Priority(p);
            double term=(years-2)*(f.Age<25 ? .04 : f.Age>=31 ? -.032 : -.01);
            double roleFit=(p.Overall>=83 ? 2 : p.Overall>=75 ? 1 : 0)-role;
            double trust=renewal ? Measurements.Bound(.0018*(50-p.TrustOwner)+.0012*(50-p.TrustCoach)+.0008*(50-p.Morale),-.105,.17) : 0;
            double career=blocked*(goal==1 ? .14 : .052)-chance*(goal==2 || f.Age>=32 ? .075 : .018);
            double rate=1+term+roleFit*.035+career+trust+(goal==0 ? .044 : 0);
            if(p.Team>=0)fair=Math.Max(fair,p.Wage*(renewal ? (f.Age>=34 ? .72 : .89) : 1));
            if(!renewal && p.Team>=0)rate+=.075;
            return Math.Max(1,(int)Math.Ceiling(fair*rate));
        }
        internal int MinimumOffer41(Player p,int buyer,int years,int role)
        {
            double fraction=Measurements.Bound(.82+(p.Overall-72)*.007+
                .018*AgentOffers.Count(o=>o.PlayerId==p.Id && o.Club!=buyer),.80,.985);
            int yearsLeft=Math.Max(1,p.ContractEnd41-FinanceYear41);
            double retained=p.Team<0 ? 0 : Enumerable.Range(0,yearsLeft).Sum(i=>(double)WageAt41(p,FinanceYear41+i));
            int protectedWage=p.Team<0 ? 1 : Math.Max(p.Wage,(int)Math.Ceiling(retained/years));
            return Math.Max(protectedWage,
                (int)Math.Ceiling(Math.Max(MarketWage(p)*fraction,Demand41(p,buyer,years,role,false)*.87)));
        }
        internal string ScoutMoney41(Player p,int span)
        {
            int width=Math.Max(6,span);
            string start=p.Team<0 ? "Свободный агент · без оклада" : "Гарантия "+VisibleWage41(p,width)+" млн ₽ до "+ContractText41(p)+" · "+PayEvidence41(p);
            return start+"\r\nРынок "+MoneyRange(MarketWage(p),width)+" · запрос на 2 года "+MoneyRange(Demand41(p,Club,2,1,p.Team==Club),width)
                +(p.Team<0 ? "" : "\r\nПереход ≈ "+MoneyRange(ClubFee(p),width+4));
        }
    }
}
