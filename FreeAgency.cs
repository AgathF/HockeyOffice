using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public class AgentOffer
    {
        public string PlayerId;
        public int Club,Wage,Years,Role,Due,Signing;
    }
    public partial class Career
    {
        public List<AgentOffer> AgentOffers=new List<AgentOffer>();

        // Fictional scouting profiles for the prototype's three generated free agents.
        static int Priority(Player p)
        {
            if(p.Id=="free1")return 1;
            if(p.Id=="free2")return 0;
            if(p.Id=="free3")return 2;
            return 3;
        }
        public static string PlayerPriority(Player p)
        {
            return new[]{"доход по контракту","регулярное игровое время","борьба за Кубок","баланс условий"}[Priority(p)];
        }
        class OfferEvaluation
        {
            public AgentOffer Offer;
            public double Money,Opportunity,Ambition,Term,Fit,Minutes,Strength;
            public double Total {get{return Money+Opportunity+Ambition+Term+Fit;}}
            public string AdvantageOver(OfferEvaluation other)
            {
                var gains=new[]{Money-other.Money,Opportunity-other.Opportunity,Ambition-other.Ambition,Term-other.Term,Fit-other.Fit};
                double best=gains.Max();
                return best<.001?"равенство предложений":new[]{"оклад","ожидаемое игровое время","сила состава в борьбе за Кубок","срок контракта","совместимость со стилем"}[Array.IndexOf(gains,best)];
            }
        }
        OfferEvaluation EvaluateOffer(Player p,AgentOffer o)
        {
            int team=o.Club, style=ClubStyle(team);
            double ability=CoachScore(p,team,style);
            int rank=1+Players.Count(x=>x.Team==team && x.Position==p.Position && CoachScore(x,team,style)>=ability);
            double probable, promised;
            if(p.Position=="Вратарь"){
                probable=rank==1?41:rank==2?19:4;
                promised=new[]{10,28,43}[o.Role];
            }else if(p.Position=="Защитник"){
                probable=rank<=2?23:rank<=4?19:rank<=6?15:6;
                promised=new[]{10,18,23}[o.Role];
            }else{
                probable=rank<=3?20:rank<=6?17:rank<=9?14:rank<=12?10:4;
                promised=new[]{9,16,21}[o.Role];
            }
            var side=Profile(team,style,null);
            double strength=.4*side.Attack+.35*side.Defence+.25*side.Goalie;
            double minutes=.75*probable+.25*promised;
            int priority=Priority(p);
            return new OfferEvaluation{Offer=o,Minutes=minutes,Strength=strength,
                Money=(priority==0?1.55:1)*100.0*(o.Wage+o.Signing/(double)o.Years)/Math.Max(1,p.Wage),
                Opportunity=(priority==1?3.5:1.2)*minutes*(p.Position=="Вратарь"?.5:1),
                Ambition=(priority==2?5:1.1)*strength,Term=(p.AgeIn(SeasonYear)>=31?4:p.AgeIn(SeasonYear)<=23?-2:2)*(o.Years-1)-Math.Min(12,Accounts[team].OverdraftDays/4.0)-Math.Max(0,promised-probable)*.55,
                Fit=.15*EstimatedFit(p,team,style)};
        }
        List<OfferEvaluation> Ranked(Player p,IEnumerable<AgentOffer> offers,int due)
        {
            return offers.Where(o=>CanRegister(o.Club,p) && Payroll(o.Club)+o.Wage+o.Signing<=SalaryCap && (o.Signing==0||Cash[o.Club]>=o.Signing))
                .Select(o=>EvaluateOffer(p,o)).OrderByDescending(v=>v.Total).ThenByDescending(v=>v.Offer.Wage)
                .ThenBy(v=>(v.Offer.Club+due+p.Id.Length)%Hockey.Clubs.Length).ToList();
        }
        public string IceTimeEstimate(Player p,int role)
        {
            var forecast=EvaluateOffer(p,new AgentOffer{Club=Club,Role=role,Years=2});
            return forecast.Minutes.ToString("F1")+" мин/игру";
        }
        public string OfferStatus(Player p)
        {
            var open=AgentOffers.Where(o=>o.PlayerId==p.Id).OrderBy(o=>o.Club).ToList();
            if(open.Count==0)return "";
            int due=open[0].Due;var ranked=Ranked(p,open,due);
            return "Выбор "+DateOf(due)+" · "+(ranked.Count==0?"проверка условий":"предварительно — "+Hockey.Clubs[ranked[0].Offer.Club])+"\r\n"+
                string.Join(" / ",open.Select(o=>o.Club==Club?"Ваше: "+o.Wage+" млн, "+o.Years+" г., "+Hockey.Roles[o.Role]+" • бонус "+o.Signing+" млн": "Есть заявка "+Hockey.Clubs[o.Club]).ToArray());
        }
        public string Withdraw(Player p)
        {
            return AgentOffers.RemoveAll(o=>o.PlayerId==p.Id && o.Club==Club)>0?
                "Ваше предложение отозвано.":"Действующего предложения нет.";
        }
        // One batch per player. Human and computer managers enter through the same order book.
        internal string SubmitFreeAgentOffer(Player p,int buyer,int wage,int years,int role,int signing=0)
        {
            if(p==null || !Players.Contains(p) || p.Retired || p.Team>=0 || buyer<0 || buyer>=Hockey.Clubs.Length || years<1 || years>4 || role<0 || role>2 ||
                signing<0||signing>30||wage<1||signing>Math.Max(0,Cash[buyer])||wage+signing/years<Quote(p,buyer,false,years,role,2).Accept || wage>SalaryCap-Payroll(buyer)-signing)return "Предложение не соответствует условиям агента или потолку.";
            if(!CanRegister(buyer,p))return ForeignQuota.KeeperWarning;
            var window=AgentOffers.Where(o=>o.PlayerId==p.Id).ToArray();
            var offer=window.FirstOrDefault(o=>o.Club==buyer);
            if(offer==null){
                offer=new AgentOffer{Club=buyer,PlayerId=p.Id,Due=window.Length==0?Day+1:window[0].Due};
                AgentOffers.Add(offer);
            }
            offer.Signing=signing;offer.Wage=wage;offer.Years=years;offer.Role=role;
            return "Агент готов обсуждать контракт. "+OfferStatus(p)+".";
        }
        bool ComputerInterested(Player p,int buyer)
        {
            return !p.Retired && p.Team<0 && CanRegister(buyer,p) && BenefitsRoster(p,buyer) && Cash[buyer]>=ProtectedFunds(buyer) && ComputerWage(p,buyer)<=SalaryCap-Payroll(buyer) &&
                !AgentOffers.Any(o=>o.PlayerId==p.Id && o.Club==buyer);
        }
        int ComputerWage(Player p,int buyer){
            int slots=p.Position=="Вратарь"?2:p.Position=="Защитник"?6:12;
            int depth=Players.Count(x=>x.Team==buyer&&x.Position==p.Position&&x.ReturnDay<=Day);
            int room=SalaryCap-Payroll(buyer),ask=RequestedWage(p,2,1);
            double skill=(FinanceSkill(buyer)-60)/40.0;
            double match=EstimatedFit(p,buyer,ClubStyle(buyer))+ScoutDeviation(p,buyer);
            double need=depth<slots?4:1;
            double competition=AgentOffers.Any(o=>o.PlayerId==p.Id&&o.Club!=buyer)?1.5:0;
            double premium=need+competition+Math.Max(-2,Math.Min(4,(match-79)*.35))+(.09-.13*skill)*ask;
            if(room<70)premium-=skill*ask*.04;
            int extra=Math.Max(0,(int)Math.Round(premium));
            return ask+Math.Min(extra,Math.Max(0,(room-ask)/3));
        }
        void SubmitComputerResponses()
        {
            foreach(int buyer in Hockey.Teams.Where(t=>t!=Club))
            foreach(var p in Players.Where(x=>AgentOffers.Any(o=>o.PlayerId==x.Id && o.Due<=Day+1) && ComputerInterested(x,buyer)).ToList())
                SubmitFreeAgentOffer(p,buyer,ComputerWage(p,buyer),2,1);
        }
        void OpenComputerSearch()
        {
            if(Day%7!=2)return;
            foreach(int buyer in Hockey.Teams.Where(t=>t!=Club))OpenSearchFor(buyer);
        }
        void OpenSearchFor(int buyer)
        {
            var player=Players.Where(p=>ComputerInterested(p,buyer)).OrderByDescending(p=>RecruitmentValue(p,buyer))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
            if(player==null)return;
            SubmitFreeAgentOffer(player,buyer,ComputerWage(player,buyer),2,1);
            int due=AgentOffers.First(o=>o.PlayerId==player.Id).Due;
            Receive(Hockey.Clubs[buyer],"Конкуренция за игрока",player.Name+" получил предложение. Подайте свои условия до перехода на "+DateOf(due)+".",Day);
        }
        void ResolveAgents()
        {
            var due=AgentOffers.Where(o=>o.Due<=Day).Select(o=>o.PlayerId).Distinct().OrderBy(id=>id,StringComparer.Ordinal).ToList();
            foreach(string id in due){
                var p=Players.FirstOrDefault(x=>x.Id==id);
                var offers=AgentOffers.Where(o=>o.PlayerId==id).ToList();
                AgentOffers.RemoveAll(o=>o.PlayerId==id);
                if(p==null || p.Team>=0)continue;
                var ranked=Ranked(p,offers,offers[0].Due);
                if(ranked.Count==0){
                    Receive("Агент "+p.Name,"Переговоры завершены","Ни один клуб не смог подтвердить условия и место под потолком.",Day);continue;
                }
                var choice=ranked[0];var best=choice.Offer;
                string reason=ranked.Count>1?"Наибольшее преимущество — "+choice.AdvantageOver(ranked[1])+". Альтернатива: "+Hockey.Clubs[ranked[1].Offer.Club]+", "+ranked[1].Offer.Wage+" млн ₽, "+ranked[1].Minutes.ToString("F1")+" мин/игру.":
                    offers.Count>1?"Остальные заявки не прошли итоговую проверку.":"К сроку решения осталась одна подходящая заявка.";
                p.MarketAdjustmentAtSigning=MarketAdjustment(p);
                MovePlayer(p,best.Club);p.Wage=best.Wage;p.Years=best.Years;p.ContractStartSeason=Date.Month>=6 && Date.Month<8?SeasonYear+1:SeasonYear;p.Role=Hockey.Roles[best.Role];
                p.Signed=true;PaySigning(p,best.Signing);if(p.Team==Club)Acquisition(p,33,best.Signing);p.ClubEntryDay=Day;p.ReviewFrom=Day;p.AppearanceDays.Clear();
                Talks.RemoveAll(t=>t.PlayerId==id);
                string deal=Hockey.Clubs[p.Team]+". Подписан "+p.Name+" на "+p.Years+" г. за "+p.Wage+" млн ₽/сезон. "+p.Role+"."+(best.Signing==0?"":" Подписной бонус "+best.Signing+" млн ₽.");
                Log(deal);Receive(p.Name,"Решение по контракту",deal+"\r\nПриоритет — "+PlayerPriority(p)+". Ожидает "+choice.Minutes.ToString("F1")+" мин/игру. "+reason,Day);
                if(p.Team==Club)Receive(p.Name,"После подписания","Готов присоединиться к команде. Подтвердите мою роль: "+p.Role+".",Day);
            }
        }
    }
}
