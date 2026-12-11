using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public class AgentOffer
    {
        public string PlayerId;
        public int Club,Wage,Years,Role,Due;
    }
    public partial class Career
    {
        public List<AgentOffer> AgentOffers=new List<AgentOffer>();
        public string OfferStatus(Player p)
        {
            var open=AgentOffers.Where(o=>o.PlayerId==p.Id).OrderBy(o=>o.Club).ToList();
            if(open.Count==0)return "";
            return "Решение "+DateOf(open[0].Due)+" · "+string.Join(" / ",open.Select(o=>
                o.Club==Club?"Ваше: "+o.Wage+" млн, "+o.Years+" г., "+Hockey.Roles[o.Role]:"Есть предложение "+Hockey.Clubs[o.Club]).ToArray());
        }
        public string Withdraw(Player p)
        {
            return AgentOffers.RemoveAll(o=>o.PlayerId==p.Id && o.Club==Club)>0?
                "Ваше предложение отозвано.":"Действующего предложения нет.";
        }
        string SubmitAgent(Player p,int buyer,int wage,int years,int role)
        {
            var window=AgentOffers.Where(o=>o.PlayerId==p.Id).ToArray();
            var offer=window.FirstOrDefault(o=>o.Club==buyer);
            if(offer==null){
                offer=new AgentOffer{Club=buyer,PlayerId=p.Id,Due=window.Length==0?Day+2:window[0].Due};
                AgentOffers.Add(offer);
            }
            offer.Wage=wage;offer.Years=years;offer.Role=role;
            return "Условия переданы. "+OfferStatus(p)+". До решения их можно изменить.";
        }
        // Utility uses salary in millions, guaranteed term, role and estimated tactical fit.
        double Preference(Player p,AgentOffer o)
        {
            return o.Wage+2*(o.Years-1)+3*o.Role+.15*EstimatedFit(p,o.Club,ClubStyle(o.Club));
        }
        void ComputerAgentDay()
        {
            int buyer=1-Club;
            int room=950-Payroll(buyer), premium=buyer==0?4:2;
            var targets=Players.Where(p=>p.Team<0 && RequestedWage(p,2,1)+premium<=room && BenefitsRoster(p,buyer) &&
                !AgentOffers.Any(o=>o.PlayerId==p.Id && o.Club==buyer));
            // A single sporting director looks at one candidate a day, on its shortlist or the market.
            var player=targets.Where(p=>AgentOffers.Any(o=>o.PlayerId==p.Id && Day<o.Due) || Day%7==2)
                .OrderByDescending(p=>RecruitmentValue(p,buyer)).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
            if(player==null)return;
            int wage=RequestedWage(player,2,1)+premium;
            SubmitAgent(player,buyer,wage,2,1);
            Receive(Hockey.Clubs[buyer],"Конкуренция за игрока",player.Name+" получил предложение. Можно подать свои условия до "+DateOf(AgentOffers.First(o=>o.PlayerId==player.Id).Due)+".",Day);
        }
        void ResolveAgents()
        {
            var due=AgentOffers.Where(o=>o.Due<=Day).Select(o=>o.PlayerId).Distinct().OrderBy(id=>id,StringComparer.Ordinal).ToList();
            foreach(string id in due){
                var p=Players.FirstOrDefault(x=>x.Id==id);
                var offers=AgentOffers.Where(o=>o.PlayerId==id).ToList();
                AgentOffers.RemoveAll(o=>o.PlayerId==id);
                if(p==null || p.Team>=0)continue;
                var ranked=offers.Where(o=>Payroll(o.Club)+o.Wage<=950 && o.Wage>=RequestedWage(p,o.Years,o.Role))
                    .OrderByDescending(o=>Preference(p,o)).ThenByDescending(o=>o.Wage)
                    .ThenBy(o=>(o.Club+Day+p.Id.Length)%2).ToList();
                if(ranked.Count==0){
                    Receive("Агент "+p.Name,"Переговоры завершены","Доступное место под потолком не позволяет заключить контракт.",Day);continue;
                }
                var best=ranked[0];
                p.Team=best.Club;p.Wage=best.Wage;p.Years=best.Years;p.Role=Hockey.Roles[best.Role];
                p.Signed=true;p.ClubEntryDay=Day;p.ReviewFrom=Day;p.AppearanceDays.Clear();
                Talks.RemoveAll(t=>t.PlayerId==id);
                string reason=ranked.Count>1?"Игрок сравнил оклад, срок, роль и совместимость со стилем.":
                    offers.Count>1?"Только одно предложение прошло проверку потолка.":"К сроку решения осталась одна подходящая заявка.";
                if(ranked.Count>1)reason+=" Второй вариант: "+Hockey.Clubs[ranked[1].Club]+", "+ranked[1].Wage+" млн ₽, "+ranked[1].Years+" г., "+Hockey.Roles[ranked[1].Role]+".";
                string deal=Hockey.Clubs[p.Team]+". Подписан "+p.Name+" на "+p.Years+" г. за "+p.Wage+" млн ₽/сезон. "+p.Role+".";
                Log(deal);Receive(p.Name,"Решение по контракту",deal+" "+reason,Day);
                if(p.Team==Club)Receive(p.Name,"После подписания","Готов присоединиться к команде. Подтвердите мою роль: "+p.Role+".",Day);
            }
        }
    }
}
