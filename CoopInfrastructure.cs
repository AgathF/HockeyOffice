using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        void Venue()
        {
            var site=c.Infrastructure63(t);
            Title(site.City+" · "+site.Arena+"   ·   "+site.Capacity+" / "+site.Seats+" мест   ·   состояние "+site.Condition.ToString("N1")+"/100",
                "Объект|Параметр|Условия");
            Row(Join(c.Origin63(t),site.Rights,site.LockedUntil>c.Day?"Договор до "+Date(site.LockedUntil):"",
                site.VenueClosedUntil>c.Day?"Часть секторов закрыта до "+Date(site.VenueClosedUntil):""),
                "Площадка",site.Rights,"Свободных участков "+(a.Plots-a.UsedPlots));
            var lease=Row(Join("Выбор по 25 августа включительно при доступном договоре.",
                string.Join("\r\n",Career.LeasePlans.Select((x,i)=>x+" · "+Cash86(c.MatchRent(t,i))+" и "+c.Share(t,i)+"%"))),
                "Аренда за матч",Cash86(site.MatchRent),site.OperatorShare+"% · "+Career.LeasePlans[a.Lease]);
            if(c.CanLease(t))Offer(lease,"rent","Закрепить условия",(v,apply)=>c.Lease232(actor,v[0],apply),Choice("Договор",a.Lease,Career.LeasePlans));
            bool allowed=c.EventAllowed(t);
            var concert=Row("Проверяется календарь всех пользователей здания. Износ после мероприятия 0,95.",
                "Концерт",allowed?"Доступен":"Недоступен","До одного в месяц");
            if(allowed) Offer(concert,"concert","Провести концерт",(v,apply)=>c.Concert232(actor,apply));
            Row("Увеличение площади не гарантирует роста спроса.","Средний спрос",c.Crowd63(t).ToString("N0"),"Содержание "+Cash86(site.Monthly)+" в месяц");
            if(a.Work>=0)
            {
                var f=a.Site63;
                Row(Join(c.ProjectEffect86(t,a.Work),"Оплачено "+Cash86(f.Paid)+" из "+Cash86(f.Price)+". Ввод "+Date(a.Completion)),
                    site.Project,"Осталось "+(a.Completion-c.Day)+" дн.","К оплате "+Cash86(site.Outstanding));
                foreach(var bill in c.Payments63(t))Row("Обязательный взнос. При нехватке средств возможен овердрафт.",
                    "Платёж за стройку",Cash86(bill.Value),Date(bill.Key));
            }
            else Row("Выберите проект в разделе «Инвестиции».","Текущая стройка","Нет","Одновременно один проект");
            foreach(var e in a.Journal.Where(x=>x.Investment>0).Reverse())
                Row(e.Description,"Вложения",Cash86(e.Investment),Date(e.Day)+" · "+e.Description);
        }

        internal static string WorkKey231(int kind,long cost,int days)=>"work-"+kind+"-"+cost+"-"+days;

        void Works()
        {
            var s=c.SnapshotFor62(t,c.Standings());
            Title("Бюджет "+Cash86(c.Money(t))+"   ·   "+(a.Work<0?"Выберите проект, чтобы увидеть расчёт":Career.Projects[a.Work]+" до "+Date(a.Completion)),
                "Проект|Направление|Уровень|Смета, "+ClubMoney86.Million(t)+"|Дни|Доступность");
            foreach(int k in Enumerable.Range(0,Plan63.All.Length).OrderBy(i=>Plan63.All[i].Page))
            {
                var p=Plan63.All[k];
                string reason=c.ProjectLimit(t,k);
                var q=c.EstimateWork63(t,k);
                string level=k==0?c.Building(t).Condition.ToString("N0")+"%":p.Limit>0?c.Stage63(t,k)+"/"+p.Limit:"—";
                var r=Row(Join(c.ProjectEffect86(t,k),
                    "Сейчас "+Cash86(q.Now)+" · ввод "+Date(c.Day+q.Days)+" · содержание за месяц изменится на "+Cash86(q.Monthly)+".",
                    "Мест после ввода "+q.Seats+" · закроется "+q.Closed+" · потери за время работ "+Cash86(q.Lost)+".",
                    "Вклад за год "+Cash86(q.Contribution)+" · окупаемость "+(double.IsInfinity(q.Payback)?"—":q.Payback.ToString("N1")+" г.")+
                    " · минимум за 3 года "+Cash86(c.Stress63(t,q,s))+".",c.Advice63(t,q,s),
                    k==Plan63.Build?"Пять взносов по 20% с интервалом 150 дней.":"",
                    c.Shared63(t)?"Общая арена. Ограничения мест действуют на обе команды.":"",reason),
                    p.Name,Plan63.Pages[p.Page],level,M86(q.Cost),q.Days,reason==""?"Доступно":reason);
                if(reason=="")Offer(r,WorkKey231(k,q.Cost,q.Days),"Начать за "+Cash86(q.Now),
                    (v,apply)=>c.Project232(actor,k,apply));
            }
        }

        void HealthDesk()
        {
            int spent=c.SchoolSpent41[t];
            Title("Освоение базы "+c.Infrastructure63(t).Training.ToString("P0")+"   ·   подготовка "+Cash86(spent*1000000L)+"   ·   наставники "+c.JuniorStaff63(t).ToString("N0")+"/100",
                "Направление|Состояние|Условия");
            var plans=Career.MedicalPlans232;
            var med=Row("Оплата ежемесячно. Договор фиксируется на 90 дней. Штат влияет на восстановление после новых травм.",
                "Медслужба",plans[a.Medics],a.MedicalUntil>c.Day?"До "+Date(a.MedicalUntil):"Доступна смена");
            if(a.MedicalUntil<=c.Day)Offer(med,"med","Выбрать медслужбу",(v,apply)=>
                c.Medicine232(actor,v[0],apply),Choice("Уровень",a.Medics,plans));
            foreach(int amount in Career.SchoolLevels41.Where(x=>x>spent))
            {
                int delta=amount-spent;
                var r=Row("Расходы до конца сезона. Доплата только за повышение. Эффект прошлых наборов "+a.Site63.Pipeline.ToString("P0")+".",
                    "Академия",Cash86(amount*1000000L),"Доплатить "+Cash86(delta*1000000L));
                if(c.Academy232(actor,amount,false).Ok)Offer(r,"school-"+amount,"Направить "+Cash86(delta*1000000L),(v,apply)=>c.Academy232(actor,amount,apply));
            }
            Row("Выпускникам нужны практика и подходящая нагрузка. Модернизация объектов доступна в разделе «Инвестиции».",
                "Подготовка",c.AcademyLabel86(t),"Потенциал школы "+c.SchoolCapacity63(t).ToString("P0"));
            foreach(var p in c.Players.Concat(c.Reserve82).Where(x=>x.Team==t && !x.Retired && (x.ReturnDay>c.Day || x.RehabDays>0)))
                Row("Диагностика уточняет прогноз. При неполной готовности высокая нагрузка повышает риск.",
                    p.Name,p.ReturnDay>c.Day?"Ожидаемый допуск":"Набор формы",p.ReturnDay>c.Day?c.Return63(p):p.RehabDays+" дн.");
        }
    }
}
