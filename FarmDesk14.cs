using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        void FundingRows14()
        {
            var book=c.Finance65[t];
            var bills=book.Bills.Where(x=>x.Year==book.Year).ToList();
            var payments=book.Bills.Where(x=>x.Source=="farm").ToList();
            int parent=c.PayingParent14(t);
            if(c.Lower7(t))
            {
                if(c.Limits41(t,registered:true).Cap>c.Cap73(t)*1000000L)
                    Row(c.LowerWarning14(t,c.SeasonYear),"Превышен лимит",Cash86(c.Cap73(t)*1000000L),"До заявки снизьте нагрузку");
                string own="Поступления от билетов, абонементов, партнёров, магазина, питания и парковки. "+
                    "До вычета затрат, без трансферов, помощи и взносов.";
                long receipts=a.Journal.Where(e=>e.Day>=Career.August(book.Year)).Sum(e=>
                    e.Tickets+e.Passes+e.Partners+e.Merch+e.Food+e.Drinks+e.Parking);
                foreach(string source in new[]{"owner","region"})
                {
                    var lines=bills.Where(x=>x.Source==source);
                    long amount=lines.Sum(x=>x.Value);
                    Row("Смета на сезон. Зачисление в даты графика.",Terms65.Label(source),Cash86(amount),
                        "Получено "+Cash86(lines.Sum(x=>x.Paid)));
                }
                Row(own,"Своя выручка",Cash86(receipts),parent<0?"Самостоятельное финансирование":"Дополняет план фарма");
            }
            foreach(var group in payments.GroupBy(x=>new{x.Peer,In=x.Value>0}))
            {
                int peer=group.Key.Peer;
                var current=group.Where(x=>x.Year==book.Year);
                long plan=Math.Abs(current.Sum(x=>x.Value)),paid=Math.Abs(current.Sum(x=>x.Paid));
                var next=group.Where(x=>x.Remaining!=0).OrderBy(x=>x.Due).FirstOrDefault();
                long late=Math.Abs(group.Where(x=>x.Due<=c.Day).Sum(x=>x.Remaining));
                string schedule=next==null?"График закрыт":(next.Due<=c.Day?"Срок прошёл · ":"Следующий · ")+c.DateOf(next.Due);
                string alert=late>0?"Не хватает средств у головного клуба. Долг по всем срокам "+Cash86(late)+
                    ". Частями после зарплат, сначала старый долг.":"Просрочки нет.";
                string info="Сезон "+Career.SeasonName(book.Year)+" · план "+Cash86(plan)+
                    " · оплачено "+Cash86(paid)+" · остаток "+Cash86(plan-paid)+". "+schedule+". "+alert;
                Row(info,(group.Key.In?"Родитель · ":"Фарм · ")+Hockey.Clubs[peer],Cash86(plan),
                    (group.Key.In?"Получено ":"Перечислено ")+Cash86(paid)+" · остаток "+Cash86(plan-paid));
                Row(info,"Срок взноса",schedule,alert);
                if(group.Key.In)continue;
                long help=-bills.Where(x=>x.Source=="farmAid" && x.Peer==peer).Sum(x=>x.Paid);
                Row("Целевое перечисление сверх базовых траншей, только на зарплаты.",
                    "Помощь фарму",Cash86(help),Hockey.Clubs[peer]+" · за сезон");
                var request=c.Finance65[peer].Request14;
                if(request==null || request.Parent!=t)continue;
                long offer=c.Offer14(peer);
                string note="Запрошено "+Cash86(request.Amount)+" на ведомость "+c.DateOf(request.Due)+
                    ". Можно направить "+Cash86(offer)+" с учётом обязательств и прогноза на 30 дней. "+
                    "Половина суммы "+Cash86(offer/2)+". После полной выплаты свободно "+Cash86(c.Available14(t)-offer)+
                    ". Расход уменьшит результат года. Остаток долга остаётся у фарма. 0% означает отказ.";
                var row=Row(note,"Ответить · "+Hockey.Clubs[peer],Cash86(offer),"Запрос от "+c.DateOf(request.Day));
                Offer(row,"farm-"+peer+"-"+request.Due+"-"+offer,"Ответить на запрос",
                    (v,apply)=>c.AnswerFarm14(actor,peer,request.Due,v[0],apply),
                    Num("Доля, % (0 — отказ)",0,0,offer==0?0:100));
            }
            if(payments.Any(x=>x.Value<0))
            {
                Row("Все неоплаченные транши удерживаются из средств для покупок. В прогнозе расход списан только в срок.",
                    "Резерв фармов",Cash86(c.Reserved14(t)),"На покупки до "+Cash86(c.Available14(t)));
                if(c.Khl7().Contains(t)){
                    var row=Row("При обработке заявок отдел перечислит доступную сумму в пределах подтверждённой потребности.",
                        "Помощь фармам",book.DelegateFarm14?"Поручено":"Вручную","Решения по запросам на зарплату");
                    Offer(row,"farm-aid","Сохранить поручение",(v,apply)=>c.Delegate232(actor,Delegation232.FarmAid,v[0]==1,apply),
                        Flag("Поручить отделу",book.DelegateFarm14));
                }
            }
        }
    }
}
