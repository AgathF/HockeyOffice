using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal struct ClubPlan419
    {
        internal double Win, Youth, Budget;
        internal string Goal => Budget>.72 ? "резерв бюджета" : Win>.66 ? "борьба за Кубок" :
            Youth>.72 ? "перестройка" : Youth>.44 ? "развитие молодёжи" : "сохранение основы";
    }
    internal struct DepthChange419
    {
        internal double Cost;
        internal string Role, Option;
    }
    internal struct ClubDecision419
    {
        internal double Required, Depth, Contract;
        internal string Reason;
    }

    // Maximum-weight assignment. Rows are shifts by position, columns are distinct players.
    // A vacant slot is priced at replacement level, never at the rating of a duplicate starter.
    internal static class Assignment419
    {
        internal static double Best(double[,] value,int[] assignment=null)
        {
            int n=value.GetLength(0),m=value.GetLength(1);
            if(m<n)throw new ArgumentException("Missing replacement columns");
            var u=new double[n+1];var v=new double[m+1];var owner=new int[m+1];var previous=new int[m+1];
            var slack=new double[m+1];var seen=new bool[m+1];
            for(int i=1;i<=n;i++)
            {
                owner[0]=i;
                Array.Clear(seen,0,seen.Length);
                for(int j=1;j<=m;j++)slack[j]=double.PositiveInfinity;
                int col=0;
                do
                {
                    seen[col]=true;
                    int row=owner[col],next=0;
                    double delta=double.PositiveInfinity;
                    for(int j=1;j<=m;j++)if(!seen[j])
                    {
                        double cost=-value[row-1,j-1]-u[row]-v[j];
                        if(cost<slack[j]){slack[j]=cost;previous[j]=col;}
                        if(slack[j]<delta){delta=slack[j];next=j;}
                    }
                    for(int j=0;j<=m;j++)
                        if(seen[j]) {u[owner[j]]+=delta;v[j]-=delta;}
                        else slack[j]-=delta;
                    col=next;
                }while(owner[col]!=0);
                do
                {
                    int from=previous[col];owner[col]=owner[from];col=from;
                }while(col!=0);
            }
            if(assignment!=null)
                for(int j=1;j<=m;j++) if(owner[j]>0) assignment[owner[j]-1]=j-1;
            return v[0];
        }
    }

    public partial class Career
    {
        internal double Remaining419()
        {
            int y=FinanceYear41;
            return Math.Max(0,(KhlRules41.End(y)-Date).Days-1)/(double)KhlRules41.Days(y);
        }
        internal ClubPlan419 Plan419(int t)
        {
            double target=ProfileFor(t).Target;
            double win=Measurements.Bound((11-target)/10.0,0,1);
            double transition=Measurements.Bound((target-5)/14.0,0,1);
            double pressure=Measurements.Bound((165-(Money(t)-Accounts[t].Debt)/1e6)/170.0,0,1);
            if(WagePlans41[t]>0)pressure=Math.Max(pressure,Measurements.Bound((SalaryCap-AiLimit41(t))/300.0,0,1));
            return StrategyWeights62(t,new ClubPlan419 { Win=win, Youth=transition, Budget=pressure });
        }

        // Public position estimates are not equivalent to the opponent's private depth chart.
        internal string Map419(Player p,int observer)
        {
            if(p.Position=="Вратарь")return "?????3";
            if(p.Team==observer && observer>=0)
                return PublicPositions32.Recommend(p,PublicPositions32.Recorded(this,p))??"??????";
            if(observer==Club)
            {
                var report=Best(p)?.Scan31;
                if(report!=null && report.Club==observer && report.Id==p.Id)return report.Map??"??????";
            }
            // A coarse inference from public skill bands only. This is not a recorded position.
            if(Observed62(p,observer) && p.Position=="Нападающий" && p.Profile31!=null)
            {
                var band=ScoutSlice31.Make(p,Day,observer,ObservationSpan62(p,observer));
                var pts=band.Min.Select((v,i)=>(byte)((v+band.Max[i])/2)).ToArray();
                return Centre419.Score(pts)>Forward419.Score(pts) ? "?1????" : "1?1???";
            }
            return "??????";
        }
        static readonly Role31 Centre419=Skills31.Roles.Single(r=>r.Key=="C");
        static readonly Role31 Forward419=Skills31.Roles.Single(r=>r.Key=="F");
        internal static string Role419(Player p,string map)
        {
            if(p.Position=="Вратарь")return "вратарь";
            if(!PublicPositions32.Rated(map))return p.Position=="Защитник" ? "защитник" : "нападающий";
            int best=map.IndexOf(map.Where(x=>x>='1' && x<='3').Max());
            return new[]{"левый край","центр","правый край","левый защитник","правый защитник","вратарь"}[best];
        }
        static double OutOfRole419(string map,int slot)
        {
            if(slot==5)return 0;
            if(map[slot]=='3' || map[slot]=='2')return 0;
            if(map[slot]=='1')return .65;
            if(!PublicPositions32.Rated(map))return slot==1 ? 3 : 0;
            return slot==1 ? 10 : slot<3 ? 4 : 3;
        }
        static readonly int[] Net419={5,5},Blue419={3,4,3,4,3,4},Attack419={0,1,2,0,1,2,0,1,2,0,1,2};
        double Unit419(int t,string position,Player[] players)
        {
            var slots=position=="Вратарь"?Net419:position=="Защитник"?Blue419:Attack419;
            int n=slots.Length;
            var grid=new double[n,players.Length+n];
            for(int j=0;j<players.Length;j++)
            {
                var p=players[j];string map=Map419(p,t);
                double available=1-Math.Min(.85,Math.Max(0,p.ReturnDay-Day)/90.0);
                // Only established partnerships and assignments of this club are visible.
                double link=0;
                if(p.Team==t)
                {
                    if(Relationships.Count>0)
                    {
                        int best=0;
                        foreach(var q in players)if(p!=q && q.Team==t)best=Math.Max(best,BondLevel(Bond(p.Id,q.Id)));
                        link=.045*best;
                    }
                    var line=t==Club?CurrentAgreement(position=="Защитник"):null;
                    if(line?.Accepted==true && line.Ids.Contains(p.Id))link+=.65;
                    if(t==Club && Request418(t)?.Any(b=>b.Ids.Contains(p.Id))==true)link+=.5;
                }
                for(int i=0;i<n;i++)
                {
                    double minutes=n==2?(i==0?1.32:.68):n==6?1.18-.18*(i/2):1.24-.16*(i/3);
                    grid[i,j]=(p.Overall-62-OutOfRole419(map,slots[i])+link)*minutes*available;
                }
            }
            return Assignment419.Best(grid);
        }

        // Evaluate a single feasible alternative. Salaries, availability and time to sign
        // reduce the benefit. The hypothetical player is never registered or paid here.
        double Alternative419(int t,Player lost,Player incoming,Player[] after,double baseline,double cost,double scale,out string option, Player[] leaving=null, Player[] joining=null)
        {
            option=null;
            if(cost<2 || !WindowG41(Date))return cost;
            var options=Farm.Where(q=>q.Team==t && q.WaiverUntil==0 && q.LastFarmGame!=Day && !q.Relief)
                .Concat(Players.Where(q=>q.Team<0 && WindowG41(Date.AddDays(2)) && !Cooling41(q)))
                .Where(q=>q!=incoming && q!=lost && q.Position==lost.Position && !q.Retired && q.ReturnDay<=Day && q.Overall>62 &&
                    CanRegister(t,q,lost)).OrderByDescending(q=>q.Overall).ThenBy(q=>q.Id,StringComparer.Ordinal).Take(4);
            var proposed=leaving==null ? Limits41(t,incoming,lost,registered:true) :
                Limits41(t,registered:true,leaving:leaving,joining:joining);
            foreach(var q in options)
            {
                double recovered=scale*(Unit419(t,lost.Position,after.Concat(new[]{q}).ToArray())-baseline);
                if(recovered<=.5)continue;
                bool free=q.Team<0;
                int offer=free?Demand41(q,t,2,CredibleRole42(q,t),false):q.JuniorRights?q.Wage:0;
                if(free && AgentOffers.Any(o=>o.PlayerId==q.Id && o.Club==t))continue;
                int term=free?2:q.Years;
                if(Issue41(t,q,free?null:q,offer,term,automated:true)!=null)continue;
                var recall=Limits41(t,q,free?null:q,offer,registered:true);
                var now=Limits41(t,registered:true);
                long extra=Math.Max(0,recall.Cap-now.Cap);
                if(proposed.Cap+extra>AiLimit41(t)*Million41)continue;
                int nextYear=FinanceYear41+1;
                if(offer>0 && term>1 && q.AgeIn(nextYear)>20 &&
                    (leaving==null ? FutureCap41(t,nextYear,incoming,lost) : FuturePackage42(t,nextYear,leaving,joining))+offer*Million41>KhlRules41.Ceiling(nextYear)*Million41)continue;
                double spent=Math.Max(0,recall.Payroll-now.Payroll)/1e6*Remaining419()*1.14;
                double likelihood=free ? .54/(1+.24*AgentOffers.Count(o=>o.PlayerId==q.Id)) : .89;
                double saving=likelihood*(Math.Min(recovered,cost)-spent);
                if(saving<=0)continue;
                option=free?"рынок свободных агентов":"резерв клуба";
                return cost-saving;
            }
            return cost;
        }

        internal DepthChange419 Depth419(int t,Player lost,Player incoming)
        {
            return DepthSet419(t,lost,incoming==null ? Array.Empty<Player>() : new[]{incoming});
        }
        // Also usable by a package quote: grade a group against one common depth chart.
        internal DepthChange419 DepthSet419(int t,Player lost,Player[] additions)
        {
            if(additions.Any(x=>x==null || x.Team==t || x==lost) || additions.Select(x=>x.Id).Distinct().Count()!=additions.Length)
                throw new ArgumentException("Повторяющийся или неверный участник обмена.");
            var result=new DepthChange419();
            var plan=Plan419(t);
            double scale=(1.34+.67*plan.Win-.22*plan.Budget)*(.50+.50*Remaining419());
            foreach(string pos in FarmRoles)
            {
                if(lost?.Position!=pos && !additions.Any(x=>x.Position==pos))continue;
                var before=Players.Where(x=>x.Team==t && x.Position==pos && !x.Retired && !x.Relief && !x.InSystem).ToArray();
                var after=before.Where(x=>x!=lost).ToList();
                after.AddRange(additions.Where(x=>x.Position==pos));
                var proposed=after.ToArray();
                double next=Unit419(t,pos,proposed);
                double cost=scale*(Unit419(t,pos,before)-next);
                if(lost?.Position==pos)
                {
                    result.Role=Role419(lost,Map419(lost,t));
                    if(cost>0 && additions.Length<=1)cost=Alternative419(t,lost,additions.FirstOrDefault(),proposed,next,cost,scale,out result.Option);
                }
                result.Cost+=cost;
            }
            return result;
        }

        // Positive = cash this club needs. Negative = room to pay the counterparty.
        internal ClubDecision419 Assess419(int t,Player lost,Player incoming,bool binding=true)
        {
            var old=lost==null?default(Price41):PriceG41(lost,t);
            var add=incoming==null?default(Price41):PriceG41(incoming,t,binding);
            var depth=Depth419(t,lost,incoming);
            var plan=Plan419(t);
            // Blend league value and marginal deployment. Do not stack a star premium,
            // a second salary penalty, or a second score for the player's reputation.
            double baseValue=old.Club-add.Club;
            double role=depth.Cost;
            double required=baseValue+role-.30*(old.Fair-add.Fair)*Remaining419();
            // Existing high-quality minutes are harder to replace than an empty place on a list.
            if(lost!=null && lost.Team==t && role>0)
            {
                var f=Observe41(lost,t);
                required+=Math.Min(role*.25,4*f.Special+2*f.Practice);
            }
            double contract=old.Surplus-add.Surplus;
            string reason=role>3 ? "Замена слабее на позиции «"+depth.Role+"»." :
                contract>10 ? "Клуб теряет более выгодный договор." :
                old.Upside>add.Upside+2 ? "Клуб рассчитывает на рост игрока." :
                required>0 ? "Клуб выше оценивает своего игрока." : "Состав и условия договора подходят.";
            if(depth.Option!=null && role>3)reason+=" Частичную замену даёт "+depth.Option+".";
            return new ClubDecision419 {Required=required,Depth=role,Contract=contract,Reason=reason};
        }
    }
}
