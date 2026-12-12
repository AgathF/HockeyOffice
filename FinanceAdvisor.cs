using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal string AdvisorNote(Fixture next,int stage){
            var hired=StaffDeals.FirstOrDefault(x=>x.Club==Club&&x.Role==5&&x.Until>Day);
            if(hired==null)return "Вакансия. На рынке штаба выберите финансового советника, чтобы получать ценовой ориентир.";
            var p=Candidates.First(x=>x.Name==hired.Name);
            if(next==null)return p.Name+" • ждём назначения следующего матча.";
            // Estimate only from past games, posted prices and public fixture information.
            // Never call Gate or use the hidden random demand seed.
            var b=Accounts[Club];var a=Arena.All[Club];
            var history=b.Journal.Where(x=>x.Capacity>0&&x.Price>0).Reverse().Take(8).ToList();
            double quality=(p.Skill-60)/40.0;
            double fill=history.Count==0?a.Demand:history.Average(x=>x.Crowd/(double)x.Capacity);
            double market=history.Count==0?a.Ticket:.65*a.Ticket+.35*history.Average(x=>x.Price);
            bool derby=Derby(Club,next.Away);
            var date=Fixture.Start.AddDays(next.Day);
            bool weekend=date.DayOfWeek==DayOfWeek.Saturday||date.DayOfWeek==DayOfWeek.Sunday;
            double interest=(derby?.14:0)+(weekend?.04:0)+(stage>1?.15+.035*(stage-2):0);
            double details=(Arena.All[next.Away].Demand-.8)*.21+(b.Loyalty-55)*.0025+.014*DrawPower(next.Away,next.Day);
            double estimate=market*(.98+.45*(fill-.8)+interest+quality*details);
            Func<double,int> round=v=>Math.Max(200,Math.Min(10000,50*(int)Math.Round(v/50)));
            double spread=.17-.12*quality+(history.Count<3?.05:0);
            return p.Name+"  •  "+p.Skill+"/100\r\nЯ бы попробовал "+round(estimate*(1-spread))+"–"+round(estimate*(1+spread))+
                " ₽ за стандарт. "+(derby?"Дерби. ":"")+(weekend?"Выходной. ":"")+(stage>1?"Плей-офф. ":"")+
                (history.Count==0?"Ориентир по рынку, истории клуба пока нет.":"Заполнение за последние "+history.Count+" игр — "+fill.ToString("P0")+".")+
                " Фактический спрос может отличаться.";
        }
    }
}
