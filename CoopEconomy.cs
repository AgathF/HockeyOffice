using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        void Budget()
        {
            long cash=c.Money(t);
            var f=c.Forecast41(t);
            Title("Касса "+Rub(cash)+"   ·   резерв "+c.Reserve(t)+" млн ₽   ·   доступно по прогнозу "+Rub(f.Free),
                  "Статья|Сумма, ₽|Условия");
            Row(c.BudgetText41(t),"Финансовый план",Rub(f.End),"Прогноз на 31 мая");
            Row(Join(c.PayInfo73(t),"Единая зарплата. Персонал и объекты оплачиваются отдельно."),
                "Игроки",Rub(c.AnnualWages(t)),"В год");
            Row(Join(a.Review,"Доверие правления "+a.Trust+"/100. Цель в регулярке — топ-"+Career.ProfileFor(t).Target+"."),
                "Учредители и регион",Rub(c.AnnualSupport(t)),"Поддержка за год");
            Row("Отдельные наймы и компенсации см. в движении денег.","Аппарат клуба",Rub(c.AnnualStaff(t)),"В год");
            Row("Экипировка, база и маркетинг","Обеспечение",Rub(c.AnnualOperations(t)),"В год");
            Row("Включая медицинскую службу","Содержание",Rub(c.MonthlyUpkeep(t)),"В месяц");
            Row("График доступен в разделе «Арена».","Строительство",Rub(c.Outstanding63(t)),"Осталось выплатить");
            var loan=Row("120 млн ₽ на 24 месяца. В месяц 5 млн ₽ основного долга и 1% остатка. Овердрафт 1,8% в месяц.",
                "Кредит",Rub(a.Debt),a.Debt>0?a.DebtMonths+" мес. до погашения":"Можно оформить");
            if(a.Debt==0)Offer(loan,"loan","Взять 120 млн ₽",v=>Ok(c.Borrow()));
            var due=Row(c.PayInfo73(t)+"\r\nПосле пополнения счёта долг гасится автоматически при обработке дня.",
                "Просрочка зарплаты",Rub(a.Unpaid73),"Дней в минусе "+a.OverdraftDays);
            if(a.Unpaid73>0 && cash>0)Offer(due,"due","Погасить из кассы",v=>{c.PayDue73(t,false);return Ok(c.PayInfo73(t));});
            bool available=a.RescueYear73!=c.SeasonYear && (cash<0 || a.Unpaid73>0);
            var help=Row("При дефиците или задержке выплат. Помощь поступает в кассу, затем погашается долг игрокам.",
                "Помощь учредителя","до 60 млн",available?"Доступна":a.RescueYear73==c.SeasonYear?"Получена в этом сезоне":"Нет оснований");
            if(available)Offer(help,"rescue","Запросить помощь",v=>Ok(c.Rescue73(t)));
            var ride=Row("Экономичный маршрут дешевле, но игроки сильнее устают. Прямой рейс улучшает восстановление.",
                "Поездки и отели","",Career.TransportOptions[a.Transport]);
            Offer(ride,"ride","Сохранить маршрут",v=>{a.Transport=v[0];return Ok(Career.TransportOptions[a.Transport]);},
                Choice("Режим поездок",a.Transport,Career.TransportOptions));
            var camp=Row(string.Join("\r\n",Career.Camps.Select((x,i)=>x+" · "+Rub(c.CampCost(t,i)))),
                "Сборы 8–21 августа",Rub(c.CampCost(t,a.CampMode)),Career.Camps[a.CampMode]);
            if(a.CampYear!=c.SeasonYear)Offer(camp,"camp","Выбрать сборы",v=>{a.CampMode=v[0];return Ok(Career.Camps[a.CampMode]);},
                Choice("Программа",a.CampMode,Career.Camps));
        }

        void Wages()
        {
            var limit=c.Limits41(t);
            Title("Под потолком "+Mil(limit.Cap)+" / "+c.Cap73(t)+"   ·   зачтено в пол "+Mil(c.FinalFloor41(t))+" / "+c.Floor7(t)+" млн ₽",
                "Игрок|Амплуа|Договор до|Оклад, млн ₽|Состав");
            Row(c.BudgetText41(t),"Лимиты и обязательства","","",Mil(c.AnnualWages(t)),"За год");
            foreach(var p in c.Payroll23().OrderByDescending(x=>x.Wage).ThenBy(x=>x.Name))
                Row(c.DealText41(p),p.Name,p.Position,c.ContractText41(p),p.Wage,p.InSystem?"Резерв":"Основной");
        }

        void Flow()
        {
            int from=Career.August(year),end=Career.August(year+1);
            var all=c.SummaryAt6(t,from,end);
            Title("Приход "+Rub(all.In)+"   ·   расход "+Rub(all.Out)+"   ·   изменение "+Rub(all.ClubFlow),
                "Дата|Операция|Поступило, ₽|Списано, ₽|Остаток, ₽");
            long balance=c.Money(t)-a.Journal.Where(x=>x.Day>=end).Sum(x=>x.Net);
            foreach(var e in a.Journal.Where(x=>x.Day>=from && x.Day<end).Reverse())
            {
                var s=new Summary6(); s.Add(e);
                Row(Join(e.Description+" · "+Rub(e.Net),e.Capacity>0?GateReport(e):"",
                    e.Salary+e.Insurance>0?"Оклады "+Rub(e.Salary)+" · страхование "+Rub(e.Insurance):"",
                    e.Interest>0?"Проценты "+Rub(e.Interest):"",e.Investment>0?"Вложения "+Rub(e.Investment):""),
                    Date(e.Day),e.Description,s.In.ToString("N0"),s.Out.ToString("N0"),balance.ToString("N0"));
                balance-=e.Net;
            }
        }

        void Forecast()
        {
            Title("30 дней и три сезона   ·   млн ₽   ·   прогноз без новых сделок, займов и неназначенных матчей",
                "Статья|Базовый|Спрос −20%|Спрос +15%");
            var normal=c.Outlook(1); var low=c.Outlook(.8); var high=c.Outlook(1.15);
            string[] lines={"Сейчас на счёте","Поддержка и партнёры","Абонементы","Домашние матчи","Зарплаты, сервис","Содержание арены","Поездки, отели и сборы","Обслуживание кредита","Остаток через 30 дней"};
            for(int i=0;i<lines.Length;i++)
                Row(c.BudgetText41(t),lines[i],Mil(normal[i]),Mil(low[i]),Mil(high[i]));
            foreach(var h in c.SnapshotFor62(t,c.Standings()).Horizon)
                Row(Join("Оценка на сезон, млн ₽. Доходы "+h.Income.ToString("N1")+" · расходы на работу клуба "+h.Operations.ToString("N1"),
                    "Штаб "+h.Staff.ToString("N1")+" · долги "+h.DebtService.ToString("N1")+" · истекает договоров "+h.Expiring,
                    "Под потолком "+h.Cap.ToString("N1")+" / "+h.Ceiling+" · пол "+h.Floor),
                    "Свободно · "+Career.SeasonName(h.Year),h.FreeCash.ToString("N2"),"—","—");
        }

        void Sales()
        {
            var s=c.SummaryAt6(t,Career.August(year),Career.August(year+1));
            var future=year==c.SeasonYear?c.Remainder6(t):null;
            Title("Коммерция, млн ₽   ·   выручка "+Mil(s.Sales)+"   ·   маржа "+Mil(s.Margin)+"   ·   зрителей "+s.Crowd.ToString("N0"),
                "Направление|Выручка|Затраты|Маржа|Поток|План потока ещё");
            for(int i=0;i<s.Rows.Length;i++)
            {
                var r=s.Rows[i]; var next=future?.Rows[i];
                Row(Join("Поток отражает реальные платежи. Производство мерча оплачивается при закупке, себестоимость относится к продажам.",
                    next==null?"":"До конца сезона по текущим условиям · выручка "+Rub(next.Revenue)+" · маржа "+Rub(next.Profit)),
                    r.Name,Mil(r.Revenue),Mil(r.Cost),Mil(r.Profit),Mil(r.Cash),next==null?"—":Mil(next.Cash));
            }
        }

        static string GateReport(ClubEntry e)
        {
            var r=e.Detail6;
            return Join("Зрители "+e.Crowd+" / "+e.Capacity+" · билеты "+Rub(e.Tickets)+" · парковка "+Rub(e.Parking),
                "Еда "+Rub(e.Food)+" · напитки "+Rub(e.Drinks)+" · мерч "+Rub(e.Merch),
                r==null?"":"Порций "+r.FoodUnits+" / "+r.FoodLimit+" · маржа "+Rub(e.Food-r.FoodCost)+
                " · стаканов "+r.Cups+" / "+r.DrinkLimit+" · маржа "+Rub(e.Drinks-r.DrinkCost),
                "Аренда "+Rub(e.Rent)+" · оператор "+Rub(e.Settlement)+" · поток за матч "+Rub(e.Net));
        }

        void Tickets()
        {
            var next=c.HomeDates6(t).FirstOrDefault();
            var book=c.Shop6(t);
            bool open=a.PassYear!=c.SeasonYear;
            Title(c.ArenaName63(t)+"   ·   "+c.Capacity(t)+" мест   ·   лояльность "+a.Loyalty.ToString("F0")+"/100",
                "Условия / матч|Цена|План зрителей|Факт|Билеты, ₽");
            int[] suggestion;
            var prices=Row(Join("Прежние продажи сохраняют цену. Скидка на абонемент фиксируется после продажи.",
                c.AdvisorNote(next?.Item1,next?.Item2??1,out suggestion)),
                "Цены и режим",a.Ticket+" ₽",Career.PricePlans[a.PricePlan],"","");
            Offer(prices,"rates","Сохранить цены",v=>{
                a.Ticket=v[0];a.Food=v[1];a.Drink=v[2];a.ParkingFee=v[3];a.PricePlan=v[4];
                if(open)a.Discount=v[5];
                return Ok("Билет "+a.Ticket+" ₽ · "+Career.PricePlans[a.PricePlan]+" · питание "+a.Food+" / "+a.Drink+" ₽.");
            },Num("Билет, ₽",a.Ticket,200,10000),Num("Еда, ₽",a.Food,100,1500),Num("Напиток, ₽",a.Drink,50,1000),
                Num("Парковка, ₽",a.ParkingFee,50,3000),Choice("Режим",a.PricePlan,Career.PricePlans),
                Num("Скидка, %",a.Discount,open?0:a.Discount,open?35:a.Discount));
            Row("Продажа 25 августа. Абонементы учитываются отдельно от разовых билетов.","Абонементы",a.Discount+"%",
                open?c.PassDemand(t,a.Discount).ToString():"—",open?"—":a.PassCount.ToString(),
                Rub(open?c.PassSales(t,a.Discount):a.Journal.Where(e=>e.Day>=Career.August(c.SeasonYear)).Sum(e=>e.Passes)));
            var what=Row("Проверка выбранных цен до сохранения. Фактическая цена при динамическом спросе может измениться.",
                "Пробный расчёт",a.Ticket+" ₽");
            what.Key="quote/gate";what.Submit="Рассчитать";
            what.Fields=prices.Fields.Where((x,i)=>i!=4).ToArray();
            if(next!=null)
            {
                for(int mode=0;mode<Career.PricePlans.Length;mode++)
                {
                    var game=next.Item1;
                    int rate=c.MatchPrice(t,game.Away,game.Day,next.Item2,mode);
                    var sample=c.Preview6(t,game,next.Item2,rate);
                    Row(GateReport(sample),Career.PricePlans[mode],rate,sample.Crowd,"—",Rub(sample.Tickets));
                }
            }
            var auto=Row("Отдел сможет пересматривать цены билетов, питания и товаров. Ручные позиции защищены.",
                "Делегировать цены",Yes(book.DelegatePrices),"","","");
            Offer(auto,"auto","Сохранить режим",v=>{book.DelegatePrices=v[0]==1;return Ok("Делегирование цен · "+Yes(book.DelegatePrices));},
                Flag("Цены ведёт отдел",book.DelegatePrices));
            foreach(var pair in c.HomeDates6(t).Take(6))
            {
                var e=c.Preview6(t,pair.Item1,pair.Item2);
                Row("Прогноз · "+GateReport(e),Date(e.Day)+" · "+Hockey.Clubs[e.Opponent],e.Price,e.Crowd,"—",Rub(e.Tickets));
            }
            foreach(var e in a.Journal.Where(x=>x.Capacity>0).Reverse().Take(34))
                Row(GateReport(e),Date(e.Day)+" · "+Hockey.Clubs[e.Opponent],e.Price,e.Detail6?.Expected.ToString()??"—",e.Crowd,Rub(e.Tickets));
        }

        void Store()
        {
            var shop=c.Shop6(t);
            int day=c.WebDate6(t);
            var web=c.Basket6(t,day,c.AudienceWeb6(t,day),true,true).ToDictionary(x=>x.Item);
            var next=c.HomeDates6(t).FirstOrDefault();
            var gate=next==null?null:c.Preview6(t,next.Item1,next.Item2).Detail6.Lines.ToDictionary(x=>x.Item);
            Title("Склад "+Rub(c.StockValue6(t))+"   ·   спрос на арене и онлайн в штуках   ·   онлайн "+Date(day),
                "Ассортимент|Цена, ₽|Себест.|Остаток|Арена|Онлайн|Дефицит");
            var auto=Row("Еженедельное пополнение в пределах бюджета. Ручные и уценённые товары отдел не заказывает.",
                "Автозаказ",Yes(shop.AutoStock));
            Offer(auto,"auto","Сохранить режим",v=>{shop.AutoStock=v[0]==1;return Ok("Автозаказ · "+Yes(shop.AutoStock));},Flag("Автозаказ",shop.AutoStock));
            foreach(var x in shop.Items.Where(z=>z.Active || z.Stock>0 || z.Months.Any(m=>m.Key>=c.SeasonYear*100+8))
                .OrderBy(z=>z.Kind==1?10:z.Kind).ThenByDescending(z=>z.Fame))
            {
                var period=x.Months.Where(m=>m.Key>=c.SeasonYear*100+8).ToList();
                int home=period.Sum(m=>m.Arena),online=period.Sum(m=>m.Online);
                var r=Row(Join(Market6.Names[x.Kind]+" · скидка "+x.Markdown+"% · вручную "+Yes(x.Manual)+
                    (x.Kind==1?" · известность "+x.Fame:""),
                    "Продано на арене "+home+" · маржа "+Rub(period.Sum(m=>m.SalesGate)-(long)home*x.Unit)+
                    " · онлайн "+online+" · маржа "+Rub(period.Sum(m=>m.SalesWeb)-(long)online*(x.Unit+85)),
                    x.Active?"Ноль штук меняет только условия. Оплата заказа сразу из кассы.":"Игрок ушёл. Доступна распродажа остатков."),
                    x.Label+(x.Active?"":" · ушёл"),x.Retail,x.Unit,x.Stock,
                    gate!=null && gate.ContainsKey(x)?gate[x].Demand:0,web.ContainsKey(x)?web[x].Demand:0,period.Sum(m=>m.LostGate+m.LostWeb));
                Offer(r,"item-"+Id(x.Kind+"/"+x.PlayerId),"Применить",v=>{
                    int count=v[2];
                    if(count>0 && (!x.Active || x.Stock+count>50000 || (long)count*x.Unit>c.Money(t) ||
                       (x.Kind==1 && !c.Players.Any(p=>p.Id==x.PlayerId && p.Team==t && !p.InSystem && !p.Retired))))
                        return No("Заказ отменён. Проверьте остаток, деньги и состав.");
                    int before=x.Stock;
                    string result=count==0?"Условия продажи сохранены.":c.Order6(t,x,count);
                    if(x.Stock!=before+count)return No(result);
                    x.Price=v[0];x.Markdown=v[1];x.Manual=v[3]==1;
                    if(x.Kind==0)a.Shirt=x.Price;
                    return Ok(x.Label+" · "+result);
                },Num("Цена, ₽",x.Price,x.Kind==0?1000:100,x.Kind==0?15000:30000),Num("Уценка, %",x.Markdown,0,80),
                    Num("Заказ, шт.",0,0,x.Active?10000:0),Flag("Только вручную",x.Manual));
            }
        }

        void Partners()
        {
            var shop=c.Shop6(t);
            Title("Гарантии в месяц "+Rub(c.PartnerMonth6(t))+"   ·   проверка посещаемости 31 июля",
                "Место|Партнёр|До июля|В год, ₽|Цель|Статус");
            var auto=Row("С 25 августа отдел сможет выбирать договоры для свободных мест.",
                "Делегировать договоры",Yes(shop.DelegateDeals));
            Offer(auto,"auto","Сохранить режим",v=>{shop.DelegateDeals=v[0]==1;return Ok("Договоры ведёт отдел · "+Yes(shop.DelegateDeals));},Flag("Делегировать",shop.DelegateDeals));
            var promo=Row("Стоимость 3 млн ₽. Реклама ближайших трёх домашних матчей.","Реклама клуба","Осталось игр",a.Campaign);
            if(a.Campaign==0 && c.Money(t)>=3000000)Offer(promo,"promo","Запустить за 3 млн ₽",v=>Ok(c.Promote()));
            foreach(var d in c.Offers6(t).Concat(shop.Deals.AsEnumerable().Reverse()))
            {
                bool offered=!shop.Deals.Contains(d);
                double occupancy=c.Occupancy6(t,Math.Max(d.Start,Career.August(c.SeasonYear)));
                var r=Row(Join("С сезона "+Career.SeasonName(d.From)+" · в месяц "+Rub(d.Annual/12)+
                    " · заполнение "+(occupancy<0?"без матчей":occupancy.ToString("N1")+"%"),
                    "При недоборе посещаемости возврат 22% гарантии за месяцы договора. Начисленный возврат "+Rub(d.Fine)+"."),
                    d.Location,d.Name,d.Until+1,Rub(d.Annual),d.Target+"%",offered?"Предложение":d.Missed?"Невыполнение":
                    d.From>c.SeasonYear?"На продление":d.Until<c.SeasonYear?"Завершён":"Подписан");
                if(offered)Offer(r,"deal-"+Id(d.Slot+"|"+d.Name+"|"+d.Start+"|"+d.Until+"|"+d.Target+"|"+d.Annual),
                    "Подписать",v=>{int n=shop.Deals.Count;string msg=c.Sign6(t,d);return shop.Deals.Count>n?Ok(msg):No(msg);});
            }
            if(a.Agreement>=0 && !shop.Deals.Any(d=>d.Slot==0 && d.Covers(c.SeasonYear)))
                Row("Обязательства до перехода на новые договоры.","Генеральный","Прежний договор",a.ThroughSeason+1,Rub(a.Guaranteed));
            foreach(string message in shop.Log) Row(message,"Отдел",message);
        }
    }
}
