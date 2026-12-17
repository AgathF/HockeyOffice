using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        static string CandidateKey(Player p)=>Id(p.Id).Replace('/','_');
        static bool Candidate(Player p,int team)=>!p.Retired && !p.InSystem && !p.JuniorRights &&
            !p.Relief && p.Team!=team && p.Team<Hockey.Clubs.Length;

        void Impact()
        {
            Title("До конца сезона   ·   введите свой вариант оклада и компенсации. Расчёт не создаёт предложения.",
                "Хоккеист|Амплуа|Клуб|Известность");
            foreach(var p in c.Players.Where(x=>Candidate(x,t)).OrderByDescending(x=>c.Fame6(x,t)))
            {
                var r=Row("При одинаковом календаре и ценах сравнивается изменение билетов и маржи мерча с расходами на договор.",
                    p.Name,p.Position,p.Team<0?"Свободен":Hockey.Clubs[p.Team],c.Fame6(p,t));
                r.Key="quote/"+CandidateKey(p);r.Submit="Сравнить сценарии";
                r.Fields=new[]{Num("Оклад, млн ₽",50,0,500),Num("Выкуп, млн ₽",0,0,2000)};
            }
        }

        // Query, not act: never spend, open negotiations, reserve inventory or log a receipt.
        internal static Answer Preview(Career game,Manager member,string[] parts,Response response)
        {
            int team=member.Club;
            var bad=No("Проверьте параметры расчёта.");
            if(parts.Length!=8 || game.Club!=team)return bad;
            int[] v=new int[6];
            for(int i=0;i<6;i++)if(!int.TryParse(parts[i+2],out v[i]) || v[i]<0)return bad;
            string report;
            if(parts[1]=="gate")
            {
                var a=game.Accounts[team].Preview63();
                if(v[0]<200 || v[0]>10000 || v[1]<100 || v[1]>1500 || v[2]<50 || v[2]>1000 ||
                   v[3]<50 || v[3]>3000 || v[4]>35 || v[5]!=0 || a.PassYear==game.SeasonYear && v[4]!=a.Discount)return bad;
                a.Ticket=v[0];a.Food=v[1];a.Drink=v[2];a.ParkingFee=v[3];a.Discount=v[4];
                var next=game.HomeDates6(team).FirstOrDefault();
                report=Join("Стандарт "+Rub(v[0])+" · еда "+Rub(v[1])+" · напитки "+Rub(v[2])+" · парковка "+Rub(v[3]),
                    a.PassYear==game.SeasonYear?"Продано абонементов "+a.PassCount:
                        "Ожидается абонементов "+game.PassCount6(team,v[0],v[4])+" при скидке "+v[4]+"%.",
                    next==null?"Домашний матч ещё не назначен.":History5.Date(next.Item1.Day)+" · "+Hockey.Clubs[next.Item1.Away]+"\r\n"+
                        GateReport(game.Preview6(team,next.Item1,next.Item2,v[0],null,a)));
            }
            else
            {
                if(v[0]>500 || v[1]>2000 || v.Skip(2).Any(x=>x!=0))return bad;
                var player=game.Players.FirstOrDefault(x=>Candidate(x,team) && CandidateKey(x)==parts[1]);
                if(player==null)return No("Состав изменился. Обновите список.");
                var scenarios=game.Evaluate6(team,player,v[0],v[1]);
                var first=scenarios[0];
                report=player.Name+" · оклад "+v[0]+" млн ₽ за сезон · компенсация "+v[1]+" млн ₽\r\n"+
                    "Изменение относительно варианта без покупки, млн ₽. Товары считаются доступными.\r\n"+
                    string.Join("\r\n",scenarios.Select(x=>x.Name+" · зрители "+(x.Crowd-first.Crowd).ToString("N0")+
                        " · билеты "+Mil(x.Tickets-first.Tickets)+" · маржа мерча "+Mil(x.Goods-first.Goods)+
                        " · расходы "+Mil(x.Wages+x.Fee)+" · итог "+Mil(x.Net-first.Net)));
            }
            response.Club23=new ClubPage23{Team=team,Day=game.Day,Year=game.SeasonYear,Caption=report,Section="quote"};
            return Ok("Прогноз рассчитан.");
        }

    }
}
