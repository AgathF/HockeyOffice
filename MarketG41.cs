using System;
using System.Linq;

namespace HockeyOffice
{
    internal struct EconomicFactors41
    {
        internal int Age, Rating, Games, Seconds, Vhl, Mhl, Power, Kill, LoggedK;
        internal string Map;
        internal int[] Cups;
        internal double Acute, Practice, Special, Fit;
        internal double Load, Form, ExpectedGain, Confidence, RoleScore, Stability;
    }
    internal interface IEconomicFactors41
    {
        EconomicFactors41 Observe(Career c, Player p, int observer, int games, int seconds);
    }
    internal struct Price41
    {
        internal double Fair, Surplus, Transfer, Club, Upside, Risk, Range;
    }
    public partial class Career
    {
        internal IEconomicFactors41 FactorsG41=new SportingFactors419();
        internal EconomicFactors41 Observe41(Player p,int observer)
        {
            ReadNewMarketResults();
            Production41 r,po;
            regular41.TryGetValue(p.Id,out r); playoffs41.TryGetValue(p.Id,out po);
            var f=FactorsG41.Observe(this,p,observer,(r?.Games??0)+(po?.Games??0),(r?.Ice??0)+(po?.Ice??0));
            // Official sheets only. Neither friendlies nor the practice ledger are extra shifts.
            f.Power=(r?.Power??0)+(po?.Power??0); f.Kill=(r?.Short??0)+(po?.Short??0);
            f.Special=Math.Min(1,(f.Power+f.Kill)/3600.0);
            return f;
        }
        static double ProfileResidual419(EconomicFactors41 f)
        {
            return Measurements.Bound(.007*(f.RoleScore-f.Rating),-.045,.045)+.045*(f.Stability-.5);
        }
        // The injury journal appends completed assessments. Index references,
        // not computed days, so medical estimates still use today's date.
        ILookup<string,Injury> injuriesByPlayer41;
        int injuryCount41=-1;
        Injury newestInjury41;
        double ProfileEffect41(Player p,EconomicFactors41 f)
        {
            var last=Injuries.LastOrDefault();
            if(injuryCount41!=Injuries.Count || newestInjury41!=last)
            {
                injuriesByPlayer41=Injuries.ToLookup(x=>x.PlayerId);
                injuryCount41=Injuries.Count;
                newestInjury41=last;
            }
            double injury=Math.Min(.115, injuriesByPlayer41[p.Id].Where(x=>x.Day>=Day-480)
                .Sum(x=>Math.Max(0,Math.Min(Day,x.ReturnDay)-x.Day))*.0014);
            // The offers are sealed. Price the player once, compare actual bids at closing.
            return -injury;
        }

        // Valuation sees the same bands as scouting. Registration and settlement always use the ledger.
        internal double ExpectedCost419(Player p,int observer,int year)
        {
            double due=year==FinanceYear41 ? Package41.Read(p,payer:observer).Club/1e6 : WageAt41(p,year);
            if(due<=0 || p.Team==observer || (p.TermsG41!=null && p.TermsG41.Evidence!="model"))return due;
            int width=observer==Club ? Math.Max(4,Best(p)?.Span??20) : 20;
            return Low((int)Math.Ceiling(due),width)+(width-1)*.5;
        }

        // Guaranteed money, present contribution and control of future seasons are separate.
        // PriceG41 does not include roster scarcity. That belongs to a concrete transaction.
        internal Price41 PriceG41(Player p,int buyer,bool binding=false)
        {
            var market=MarketFactors41(p);
            var f=Observe41(p,buyer);
            double fair=market.Value*(1+ProfileResidual419(f)-market.Skills);
            int y=FinanceYear41;
            int left=p.Team<0 || p.JuniorRights || p.Relief ? 0 : Math.Max(0,p.ContractEnd41+p.NextTerm41-y);
            double surplus=0, remaining=Remaining419();
            for(int i=0;i<left;i++)
            {
                double development=Math.Min(.30,.021*f.ExpectedGain*i);
                double decline=Math.Min(.55,.032*Math.Max(0,f.Age+i-(p.Position=="Вратарь"?32:30))*i);
                // Before consent the registrar checks the exact obligation being transferred.
                // No salary is added back into the observer snapshot or the public forecast.
                double cost=binding ? (i==0 ? Package41.Read(p,payer:buyer).Club/1e6 : WageAt41(p,y+i)) : ExpectedCost419(p,buyer,y+i);
                double projected=fair*(1+development-decline)*KhlRules41.Ceiling(y+i)/KhlRules41.Ceiling(y);
                surplus+=(projected-cost)*(i==0 ? remaining : 1)*Math.Pow(.86,i);
            }
            var plan=Plan419(buyer);
            double horizon=left==0 ? 0 : Math.Min(1,remaining+.62*(left-1));
            double growth=f.ExpectedGain*(1.15+.34*Math.Min(4,left))*horizon;
            double risk=Math.Min(.30,Math.Max(0,p.ReturnDay-Day)/220.0)+Math.Max(0,f.Age-32)*.016;
            int kind=p.Position=="Вратарь"?0:p.Position=="Защитник"?1:2;
            // A productive junior can replace an established player even on a low first salary.
            double equivalent=WageCurve41.Estimate(f.Rating,26,kind)*KhlRules41.Ceiling(y)/950.0;
            double contribution=fair+Measurements.Bound((26-f.Age)/6.0,0,1)*.52*Math.Max(0,equivalent-fair);
            double play=(.63+.06*Math.Min(3,left)-risk)*contribution*horizon;
            double value=play+.47*surplus+growth;
            double fit=Measurements.Bound((f.Fit-f.Rating)*.47,-5,5)*horizon;
            double uncertainty=(1-f.Confidence)*.28+.07+Math.Max(0,82-FinanceSkill(buyer))*.002;
            double noise=Measurements.Bound(ScoutDeviation(p,buyer)*.015,-uncertainty,uncertainty);
            double strategy=plan.Youth*growth*.38 + plan.Win*play*.12 + plan.Budget*surplus*.12;
            return new Price41 {Fair=fair, Surplus=surplus, Transfer=value, Range=uncertainty, Risk=risk,
                Upside=growth, Club=value+fit+strategy+play*noise+Preference62(buyer,p,f,play)};
        }

        internal int ReplacementG41(Player lost,Player incoming)
        {
            return (int)Math.Ceiling(Math.Max(0,Depth419(lost.Team,lost,incoming).Cost-1e-6));
        }
        internal int SwapNeed41(Player lost,Player incoming)
        {
            return (int)Math.Ceiling(Assess419(lost.Team,lost,incoming).Required);
        }
        internal double LeagueWage42(Player p,int club)
        {
            double market=MarketWage(p);
            if(!Nhl82.Is(club))return market*(World73 && Lower7(club) ? (Estimate9(club,p)>=81?.90:.68) : 1);
            // Anchor to the player's own recent contract. The shared valuation
            // keeps responding to role, age, usage and form.
            int prior=Math.Max(p.Anchor64,p.StartingMarketWage);
            return Math.Max(NhlRules82.MinOffer(CapYear82),prior>0?.6*prior+.4*market:market);
        }

        internal int Demand41(Player p,int buyer,int years,int role,bool renewal)
        {
            int basis=BaseDemand64(p,buyer,years,role,renewal);
            return renewal && buyer==p.Team ? basis+ImportanceFor64(p).Extra(basis) : basis;
        }

        internal int BaseDemand64(Player p,int buyer,int years,int role,bool renewal)
        {
            var f=Observe41(p,buyer);
            double fair=LeagueWage42(p,buyer);
            // Pay for years of control, not a scout’s confidential ceiling.
            double projection=Measurements.Bound((25-f.Age)/6.0,0,1)*Math.Min(.26,.035*(years-1)+.08*f.Practice);
            fair*=1+projection;
            int rank=Roster21(buyer).Count(x=>x.Team==buyer && x!=p && x.Position==p.Position && Estimate9(buyer,x)>=Estimate9(buyer,p));
            double chance=Measurements.Bound((12-ProfileFor(buyer).Target)/12.0,-.6,1);
            double blocked=Measurements.Bound((rank+1.0)/RoleSlots(p.Position)-.5,-.4,1);
            int goal=Priority(p);
            double term=(years-2)*(f.Age<25 ? .04 : f.Age>=31 ? -.032 : -.01);
            int feasible=CredibleRole42(p,buyer,renewal:renewal);
            int credible=Math.Min(role,feasible);
            double sensitivity=(goal==1 ? .052 : goal==0 ? .014 : .032)+(f.Age<=23 ? .010 : 0);
            double opportunity=(1-credible)*sensitivity + Math.Max(0,role-feasible)*.034;
            double development=f.Age<=24 && credible>0 ?
                Measurements.Bound((TrainingEstimate62(buyer,p)-72)/400.0,-.015,.038) : 0;
            double fit=Measurements.Bound((f.Fit-f.Rating)*.002 + (HeadCommunication(buyer)-75)*.00065,-.022,.028);
            double trust=renewal ? Measurements.Bound(.0018*(50-p.TrustOwner)+.0012*(50-p.TrustCoach)+.0008*(50-p.Morale),-.105,.17) : 0;
            double career=blocked*(goal==1 ? .14 : .052)-chance*(goal==2 || f.Age>=32 ? .075 : .018);
            double rate=1+term+opportunity+career+trust+(goal==0 ? .044 : 0)-fit-development;
            if(renewal) rate+=Math.Min(2,Misses42(p))*.035;
            if(p.Team>=0)fair=Math.Max(fair,p.Anchor64*(renewal ? (f.Age>=34 ? .72 : .89) : 1));
            if(!renewal && p.Team>=0)rate+=.075;
            // Concessions are bounded even for a perfect fit at a contender.
            int minimum=Nhl82.Is(buyer)?NhlRules82.MinOffer((renewal?p.ContractEnd41:CapYear82)+years-1):1;
            return Math.Max(minimum,(int)Math.Ceiling(fair*Math.Max(Estimate9(buyer,p)>=83 ? .90 : .84,rate)));
        }
        internal int MinimumOffer41(Player p,int buyer,int years,int role)
        {
            double fraction=Measurements.Bound(.82+(Estimate9(buyer,p)-72)*.007,.80,.985);
            int yearsLeft=Math.Max(1,p.ContractEnd41-FinanceYear41);
            double retained=p.Team<0 ? 0 : Enumerable.Range(0,yearsLeft).Sum(i=>(double)WageAt41(p,FinanceYear41+i));
            int protectedWage=p.Team<0 ? 1 : Math.Max(p.Wage,(int)Math.Ceiling(retained/years));
            if(Nhl82.Is(buyer))protectedWage=Math.Max(protectedWage,NhlRules82.MinOffer(CapYear82+years-1));
            return Math.Max(protectedWage,
                (int)Math.Ceiling(Math.Max(LeagueWage42(p,buyer)*fraction,Demand41(p,buyer,years,role,false)*.87)));
        }
        string AgentRange422(Player p,int width)
        {
            int amount=Demand41(p,Club,2,1,p.Team==Club);
            if(!Nhl82.Is(Club))return MoneyRange(amount,width);
            int low=Low(amount,width);
            return (low/10m).ToString("0.0")+"–"+((low+width-1)/10m).ToString("0.0")+" млн USD";
        }

        internal string ScoutMoney41(Player p,int span)
        {
            int width=Math.Max(6,span);
            if(HasNhl82 && !Domestic82(Club,p))
            {
                string agreement=p.Team<0?"Свободный агент":Nhl82.Is(p.Team)?"НХЛ · нагрузка "+VisibleWage41(p)+" млн USD до "+ContractText41(p):
                    "Зарплата "+VisibleWage41(p)+" млн ₽ до "+ContractText41(p);
                return agreement+"\r\nЗапросите условия на международном рынке.";
            }
            if(Nhl82.Is(p.Team) || p.Team<0 && Nhl82.Is(Club) && Domestic82(Club,p))
            {
                string agreement=p.Team<0?"Свободный агент НХЛ":"НХЛ · нагрузка "+VisibleWage41(p)+" млн до "+ContractText41(p);
                return agreement+"\r\nЗапрос на 2 года ≈ "+AgentRange422(p,width)+
                    " за сезон."+(p.Team>=0 && p.Team!=Club?" Обмен с сохранением договора.":"");
            }
            string start=p.Team<0 ? "Свободный агент · без зарплаты" : "Зарплата "+VisibleWage41(p)+" млн ₽ до "+ContractText41(p)+" · "+PayEvidence41(p);
            return start+"\r\nРынок "+MoneyRange(MarketWage(p),width)+" · запрос на 2 года "+AgentRange422(p,width)
                +(p.Team<0 ? "" : "\r\nПереход ≈ "+MoneyRange(ClubFee(p),width+4));
        }
    }
}
