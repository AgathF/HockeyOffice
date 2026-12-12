using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal bool CanReducePayroll(int team,int change){
            return change>=0 || Payroll(team)+change>=SalaryFloor;
        }
        // Only healthy depth players. Each side compares its incoming player with its own
        // marginal starter, factoring in wage cost and its own scouting uncertainty.
        bool ExchangeDepth(Player[] surplus){
            var pool=surplus.Where(p=>p.Overall<86 && p.ReturnDay<=Day &&
                !Inbox.Any(m=>(m.OfferedId==p.Id||m.PlayerId==p.Id)&&string.IsNullOrEmpty(m.Resolution)&&m.Subject=="Предложение обмена"))
                .GroupBy(p=>new{p.Team,p.Position}).Select(g=>g.OrderByDescending(x=>TradeValue(x,x.Team)).First()).ToArray();
            if(pool.Length<2)return false;
            var payroll=Hockey.Teams.ToDictionary(t=>t,t=>Payroll(t));
            var charts=Players.Where(p=>p.Team>=0&&!p.Retired).GroupBy(p=>new{p.Team,p.Position})
                .ToDictionary(g=>g.Key,g=>g.Select(p=>TradeValue(p,p.Team)).OrderByDescending(x=>x).ToArray());
            Func<Player,Player,double> gain=(get,give)=>{
                int team=give.Team;
                var chart=charts[new{Team=team,get.Position}];
                int n=get.Position=="Вратарь"?2:get.Position=="Защитник"?6:12;
                if(chart.Length>=n+(n==2?1:3))return -100;
                double value=TradeValue(get,team);
                double upgrade=value-(chart.Length<n?65:chart[n-1]);
                if(upgrade<.4)return -100;
                return .6*upgrade+.4*(value-TradeValue(give,team))-.001*FinanceSkill(team)*(get.Wage-give.Wage);
            };
            Player a=null,b=null;double best=0;
            for(int i=0;i<pool.Length;i++)for(int j=i+1;j<pool.Length;j++){
                var x=pool[i];var y=pool[j];
                if(x.Team==y.Team || RivalPremium(x,y.Team)>0 || RivalPremium(y,x.Team)>0 || x.Position==y.Position || Math.Abs(x.Overall-y.Overall)>5)continue;
                int change=CapCharge(y)-CapCharge(x);
                if(payroll[x.Team]+change>SalaryCap||payroll[y.Team]-change>SalaryCap ||
                    (change<0 && payroll[x.Team]+change<SalaryFloor)||(change>0 && payroll[y.Team]-change<SalaryFloor))continue;
                if(!CanRegister(x.Team,y,x)||!CanRegister(y.Team,x,y))continue;
                double first=gain(y,x);if(first<=.5)continue;
                double second=gain(x,y);if(second<=.5)continue;
                double score=Math.Min(first,second)+.2*(first+second);
                if(score>best){best=score;a=x;b=y;}
            }
            if(a==null)return false;
            int left=a.Team,right=b.Team;
            foreach(var p in new[]{a,b}){
                EndPlayerCommitments(p);MovePlayer(p,p==a?right:left);p.ClubEntryDay=Day;
                p.AppearanceDays.Clear();p.TrustOwner=p.TrustCoach=50;p.ReviewFrom=Day;p.RoleReview=null;
                Talks.RemoveAll(t=>t.PlayerId==p.Id);SwapTalks.RemoveAll(t=>t.PlayerId.Split('/').Contains(p.Id));
            }
            Log("Обмен · "+Hockey.Clubs[left]+" получает "+b.Name+", "+Hockey.Clubs[right]+" — "+a.Name+". Без доплаты.");
            return true;
        }
    }
}
