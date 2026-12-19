using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        static string CandidateKey(Player p)=>Id(p.Id).Replace('/','_');
        void Impact()
        {
            Title("До конца сезона   ·   введите свой вариант оклада и компенсации. Расчёт не создаёт предложения.",
                "Хоккеист|Амплуа|Клуб|Известность");
            foreach(var p in c.Players.Where(x=>Career.ImpactCandidate232(x,t)).OrderByDescending(x=>c.Fame6(x,t)))
            {
                var r=Row("При одинаковом календаре и ценах сравнивается изменение билетов и маржи мерча с расходами на договор.",
                    p.Name,p.Position,p.Team<0?"Свободен":Hockey.Clubs[p.Team],c.Fame6(p,t));
                r.Key="quote/"+CandidateKey(p);r.Submit="Сравнить сценарии";
                r.Fields=new[]{Num("Оклад, млн ₽",50,0,500),Num("Выкуп, млн ₽",0,0,2000)};
            }
        }

        internal static ClubResult232 Quote232(ClubActor232 actor,string target,int[] v)
        {
            var game=actor?.World;
            var bad=ClubResult232.Refuse("Проверьте параметры расчёта.");
            if(game==null || !game.CanRead232(actor) || v==null || v.Length!=6 || v.Any(x=>x<0))return bad;
            int team=actor.Team;
            string report;
            if(target=="gate")
            {
                var a=game.Accounts[team];
                var q=game.GateForecast232(actor,new Rates232(v[0],v[1],v[2],v[3],a.PricePlan,v[4]));
                if(q==null || v[5]!=0)return bad;
                report=Join("Стандарт "+Rub(v[0])+" · еда "+Rub(v[1])+" · напитки "+Rub(v[2])+" · парковка "+Rub(v[3]),
                    a.PassYear==game.SeasonYear?"Продано абонементов "+q.Passes:
                        "Ожидается абонементов "+q.Passes+" при скидке "+v[4]+"%.",
                    q.Match==null?"Домашний матч ещё не назначен.":History5.Date(q.Match.Day)+" · "+Hockey.Clubs[q.Match.Opponent]+"\r\n"+
                        GateReport(q.Match));
            }
            else
            {
                if(v.Skip(2).Any(x=>x!=0))return bad;
                var player=game.Players.FirstOrDefault(x=>Career.ImpactCandidate232(x,team) && CandidateKey(x)==target);
                if(player==null)return ClubResult232.Refuse("Состав изменился. Обновите список.");
                var scenarios=game.Impact232(actor,player,v[0],v[1]);
                if(scenarios==null)return bad;
                var first=scenarios[0];
                report=player.Name+" · оклад "+v[0]+" млн ₽ за сезон · компенсация "+v[1]+" млн ₽\r\n"+
                    "Изменение относительно варианта без покупки, млн ₽. Товары считаются доступными.\r\n"+
                    string.Join("\r\n",scenarios.Select(x=>x.Name+" · зрители "+(x.Crowd-first.Crowd).ToString("N0")+
                        " · билеты "+Mil(x.Tickets-first.Tickets)+" · маржа мерча "+Mil(x.Goods-first.Goods)+
                        " · расходы "+Mil(x.Wages+x.Fee)+" · итог "+Mil(x.Net-first.Net)));
            }
            return new ClubResult232{Ok=true,Text=NhlMoney82.Caption(team,report)};
        }

    }
}
