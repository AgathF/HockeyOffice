using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal bool HasFundDesk16(int team)=>Active65 &&
            (Member16(team) || Loans16(team).Any() || UnpaidFine16(team)>0);
    }

    internal sealed partial class ClubBoard23
    {
        void FundHeadline16()
        {
            var b=c.Fund16;
            string info="Откройте «Стабилизационный фонд КХЛ» в списке разделов. "+
                "Ведомость и переход в КХЛ финансируются отдельно. Остаток долга клуба "+Rub(c.FundDebt16(t))+
                ", просрочено "+Rub(c.FundPastDue16(t))+".";
            Row(info,"Стабилизационный фонд КХЛ",Rub(b.Free),"Свободно для выдачи");
        }

        void FundPage16()
        {
            const string headers="Статья или действие|Сумма или статус|Условия";
            if(!c.HasFundDesk16(t))
            {
                Title("Стабилизационный фонд КХЛ",headers);
                Row("Взносы и новые займы доступны только участникам КХЛ.","Нет участия","—","Взнос не удерживается");
                return;
            }
            var b=c.Fund16;
            bool member=c.Member16(t);
            long debt=c.FundDebt16(t),late=c.FundPastDue16(t),available=c.Early16(t);
            int count=c.FundApprovals16(t,c.SeasonYear);
            bool used=c.Attempted16(t);
            Title("Фонд КХЛ   ·   свободно "+Rub(b.Free)+"   ·   резерв "+Rub(b.Reserved)+"   ·   долг клуба "+Rub(debt),headers);
            var q=c.QuoteFund16(t,Career.FundMax16);
            var token=Id(string.Join("|",t,c.Day,c.SeasonYear,c.Finance65[t].Serial,b.Journal.Count,b.Free,
                debt,late,available,used,count,q.Age,q.PayDay,q.Gap,q.Cash,q.Receipts,q.Payroll,q.Costs,q.Backing,q.Cuts,
                a.Transport,a.CampMode,a.CampYear,c.Required16(t),q.Denial)).Replace('/','_');
            const string warning="Подтверждение расходует единственную заявку сезона даже при отказе. Решение при переходе дня.";
            const string terms="До 250 млн ₽ без процентов. Только на зарплаты. Возврат через 12, 24 и 36 месяцев с выдачи. "+
                "Очередь по давности задержки, затем по величине разрыва и постоянному номеру клуба. "+
                "Резерв пересчитывается в день оплаты. Неиспользованное возвращается в фонд.";
            if(member)
            {
                var check=Row(terms+"\r\n"+c.Explain16(q),"Проверить условия",Rub(q.Amount),"Без подачи заявки");
                var amount=Num("Запрос, ₽",(int)(q.Amount>0?q.Amount:Career.FundMax16),1,int.MaxValue);
                check.Key="quote/fund";check.Submit="Проверить условия";check.Fields=new[]{amount};
                string plan="Экономичный маршрут и сборы на своей базе, если они ещё не оплачены. "+
                    "Для новой заявки доступно "+(count>0?"20%":"25%")+" суммы договоров учредителя, региона и партнёров "+
                    "после расходов на штат, обеспечение, объекты и фарм. Проверьте раздел «Реклама и спонсоры». "+
                    "Ожидаемые победы, продажи и новые гарантии в расчёт не входят.";
                var economy=Row(plan,"План оздоровления",q.Cuts?"Меры приняты":"Можно сократить",q.Cuts?"Покрытие "+Rub(q.Backing):"Поездки и сборы");
                if(!q.Cuts)Offer(economy,"economy-"+token,"Принять план экономии",(v,apply)=>c.Economy16(actor,apply));
                var send=Row(warning+"\r\n"+c.Explain16(q)+"\r\n"+terms,"Подать заявку",used?"Уже подана":"Осталась 1",
                    used?"Решение ниже":q.Denial==null?"Сумму можно изменить":"Есть риск отказа");
                if(!used)Offer(send,"apply-"+token,"Подать заявку",(v,apply)=>c.ApplyFund16(actor,v[0],apply),amount);
                var receipts=c.Finance65[t].Bills.Where(x=>x.Source=="league" && x.Year==c.SeasonYear).ToArray();
                long net=receipts.Sum(x=>x.Value),held=receipts.Sum(x=>x.Held16);
                Row("15% до зачисления с округлением вниз. Уже исполненные до перехода на RC16 договоры не пересчитываются.",
                    "Валовая выплата КХЛ",Rub(net+held),"В фонд "+Rub(held));
                Row("На счёт поступает только чистая сумма.","Чистая выплата",Rub(net),"Зачислено "+Rub(receipts.Sum(x=>x.Paid)));
            }
            else Row("Старые обязательства сохраняются. Новая помощь недоступна.","Клуб вне КХЛ","—","Только погашение");
            Row(terms,"На зарплаты за 4 сезона",count+" из 2",count>=2?"Третья помощь недоступна":"С "+(c.SeasonYear-3)+"/"+(c.SeasonYear-2));
            Row("Общий денежный остаток включает резервы. Дебиторская задолженность отделена от свободных денег.",
                "Деньги фонда",Rub(b.Cash),"Займы к возврату "+Rub(b.Receivable));
            Row("План проверяет экономию, подтверждённое покрытие и отсутствие просрочки по займу.","Долг клуба",Rub(debt),
                "Просрочено "+Rub(late)+" · план "+(c.FundPlanOk16(t)?"в норме":"нарушен"));
            if(debt>0)
            {
                var pay=Row("Сначала погашаются самые ранние платежи. Зарплатный долг, начисления и взносы фарму защищены.",
                    "Погасить досрочно",Rub(available),available==0?"Нет свободной суммы":"Можно вернуть часть");
                if(available>0)Offer(pay,"return-"+token,"Погасить досрочно",(v,apply)=>c.Repay16(actor,v[0],apply),
                    Num("Возврат, ₽",(int)available,1,(int)available));
            }
            foreach(var r in c.Loans16(t).OrderByDescending(x=>x.Year))
            {
                string detail="Запрос "+Rub(r.Asked)+", дефицит "+Rub(r.Gap)+", подтверждено "+Rub(r.Approved)+
                    ", резерв "+Rub(r.Reserved)+". "+r.Reason;
                Row(detail,Date(r.Day),r.Decision<0?"В очереди":r.Approved==0?"Отказ":r.Repeat?"Повторное одобрение":"Одобрено",
                    (r.Entry!=null?"На переход ":"Игрокам ")+Rub(r.Issued));
                foreach(var p in r.Parts)
                    Row("Начислено "+Rub(p.Amount)+", возвращено "+Rub(p.Paid)+". "+r.Contract,
                        Date(p.Due),Rub(p.Left),p.Left==0?"Погашено":p.Due<c.Day?"Просрочено":"К возврату");
            }
            foreach(var f in b.Fines.Where(x=>x.Team==t).OrderByDescending(x=>x.Year))
                Row("Итоговый пол зарплат. Начислено "+Rub(f.Assessed)+".","Взнос за "+Career.SeasonName(f.Year),
                    Rub(f.Paid),"К уплате "+Rub(f.Assessed-f.Paid));
            foreach(var op in b.Journal.Where(e=>e.Team==t).Reverse())
                Row(op.Contract+" · книга клуба "+op.CashId,Date(op.Day),Rub(op.Amount),
                    op.Source=="issue21"?"На переход":op.Source=="issue16"?"На зарплаты":op.Source=="return16"?"Возврат":op.Source=="floor16"?"Оплаченный взнос":"Доля лиги");
        }
    }
}
