using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        internal static string ItemKey231(Item6 x)=>"item-"+Id(x.Kind+"/"+x.PlayerId);
        internal static string SponsorKey231(Sponsor6 d)=>
            "deal-"+Id(d.Slot+"|"+d.Name+"|"+d.Start+"|"+d.Until+"|"+d.Target+"|"+d.Annual);

        string Cash86(long n)=>ClubMoney86.Cash(t,n);
        string M86(long n)=>ClubMoney86.M(t,n);

        void Budget()
        {
            long cash=c.Money(t);
            var f=c.Forecast41(t);
            var calendar=c.Active65 && !Nhl82.Is(t)?c.Calendar18(t):null;
            Title("Бюджет "+Cash86(cash)+"   ·   резерв "+Cash86(calendar?.Reserve??c.Reserve(t)*1000000L)+"   ·   доступно "+Cash86(calendar?.Free??f.Free),
                  "Статья|Сумма|Условия");
            if(c.Active65)Desk65(calendar);
            Row(Join(c.Funds86(t),c.BudgetText41(t)),"Финансовый план",Cash86(f.End),"Прогноз на "+c.BudgetDate86(t));
            Row(Join(c.PayInfo73(t),"Единая зарплата. Персонал и объекты оплачиваются отдельно."),
                "Игроки",Cash86(c.AnnualWages(t)),"В год");
            Row(Join(a.Review,"Доверие правления "+a.Trust+"/100. Цель в регулярке — топ-"+Career.ProfileFor(t).Target+"."),
                c.Active65?"Базовые договоры":"Учредители и регион",Cash86(c.AnnualSupport(t)+c.AdvanceDeduction7(t)),c.Active65?"Учредители, регион, лига и медиаправа":"За сезон, включая аванс");
            Row("Отдельные наймы и компенсации см. в движении денег.","Аппарат клуба",Cash86(c.AnnualStaff(t)),"В год");
            Row("Экипировка, база и маркетинг","Обеспечение",Cash86(c.AnnualOperations(t)),"В год");
            Row("Включая медицинскую службу","Содержание",Cash86(c.MonthlyUpkeep(t)),"В месяц");
            Row("График доступен в разделе «Арена».","Строительство",Cash86(c.Outstanding63(t)),"Осталось выплатить");
            var loan=Row(ClubMoney86.Amount(t,Career.Loan232)+" на 24 месяца. В месяц "+ClubMoney86.Amount(t,c.Principal7(t))+
                " основного долга и 1% остатка."+(c.Active65?" Один раз за карьеру клуба. Процентов на дефицит нет.":" Овердрафт 1,8% в месяц."),
                "Кредит",Cash86(a.Debt),a.Debt>0?a.DebtMonths+" мес. до погашения":c.Active65 && c.Finance65[t].Loans>0?"Кредит использован":"Можно оформить");
            if(c.Borrow232(actor,false).Ok)Offer(loan,"loan","Взять "+ClubMoney86.Amount(t,Career.Loan232),(v,apply)=>c.Borrow232(actor,apply));
            var due=Row(c.PayInfo73(t)+"\r\nПосле пополнения счёта долг гасится автоматически при обработке дня.",
                "Просрочка зарплаты",Cash86(a.Unpaid73),"Дней в минусе "+a.OverdraftDays);
            if(c.Arrears232(actor,false).Ok)Offer(due,"due","Погасить из бюджета",(v,apply)=>c.Arrears232(actor,apply));
            if(!c.Active65)
            {
            bool available=c.Support232(actor,false).Ok;
            var help=Row("При дефиците или задержке выплат. Помощь поступает в бюджет, затем погашается долг игрокам.",
                "Помощь учредителя","до 60 млн ₽",available?"Доступна":a.RescueYear73==c.SeasonYear?"Получена в этом сезоне":"Нет оснований");
            if(available)Offer(help,"rescue","Запросить помощь",(v,apply)=>c.Support232(actor,apply));
            }
            var ride=Row("Экономичный маршрут дешевле, но игроки сильнее устают. Прямой рейс улучшает восстановление.",
                "Поездки и отели","",Career.TransportOptions[a.Transport]);
            Offer(ride,"ride","Сохранить маршрут",(v,apply)=>c.Travel232(actor,v[0],apply),
                Choice("Режим поездок",a.Transport,Career.TransportOptions));
            var camp=Row(string.Join("\r\n",Career.Camps.Select((x,i)=>x+" · "+Cash86(c.CampCost(t,i)))),
                "Сборы 8–21 августа",Cash86(c.CampCost(t,a.CampMode)),Career.Camps[a.CampMode]);
            if(c.Camp232(actor,a.CampMode,false).Ok)Offer(camp,"camp","Выбрать сборы",(v,apply)=>c.Camp232(actor,v[0],apply),
                Choice("Программа",a.CampMode,Career.Camps));
            if(c.Active65)Schedule65();
        }

        void Wages()
        {
            if(Nhl82.Is(t))
            {
                var sheet=c.CapView82(t);
                Title("НХЛ   ·   заявка "+NhlRules82.Usd(sheet.Used)+" / "+NhlRules82.Usd(sheet.Limit)+
                      "   ·   остаток "+NhlRules82.Usd(sheet.Room),
                      "Игрок / статья|Статус|Базовый оклад, USD|Выплата, USD|AAV, USD|Зачёт, USD");
                foreach(var row in sheet.Rows)
                    Row(Join(row.Position,"Cap hit "+NhlRules82.Usd(row.Cap)+" · удержано "+NhlRules82.Usd(row.Kept),
                        row.Proxy?"Часть условий оценочная.":"","Для изменения заявки откройте «Заявка и ведомость НХЛ»."),
                        row.Name,row.Status,row.Base.ToString("N0"),row.Cash.ToString("N0"),
                        row.Aav.ToString("N0"),row.Charge.ToString("N0"));
                return;
            }
            var limit=c.Limits41(t);
            Title("Под потолком "+M86(limit.Cap)+" / "+c.Cap73(t)+"   ·   зачтено в пол "+M86(c.FinalFloor41(t))+" / "+c.Floor7(t)+" млн ₽",
                "Игрок|Амплуа|Договор до|Оклад, млн ₽|Состав");
            Row(c.BudgetText41(t),"Лимиты и обязательства","","",M86(c.AnnualWages(t)),"За год");
            foreach(var p in c.Payroll232(actor))
                Row(Join(p.Details,"За счёт клуба "+Cash86(p.ClubShare)+" · в потолке до общей льготы "+Cash86(p.Cap)),
                    p.Name,p.Position,p.Until,M86(p.Guarantee),p.Reserve?"Резерв":"Основной");
        }

        void Flow()
        {
            int from=Career.August(year),end=Career.August(year+1);
            var all=c.SummaryAt6(t,from,end);
            bool grouped=a.Journal.Any(e=>e.Day>=from && e.Day<end && Career.Period21(e,null)!=null);
            Title("Приход "+Cash86(all.In)+"   ·   расход "+Cash86(all.Out)+"   ·   изменение "+Cash86(all.ClubFlow)+
                (grouped?"   ·   магазин и выезды показаны сводно":""),
                "Дата|Операция|Поступило|Списано|Остаток");
            long balance=c.Money(t)-a.Journal.Where(x=>x.Day>=end).Sum(x=>x.Net);
            foreach(var e in a.Journal.Where(x=>x.Day>=from && x.Day<end).Reverse())
            {
                var s=new Summary6(); s.Add(e);
                string period=Career.Period21(e,null);
                string note=period!=null || e.Description=="Склад · итог за день"
                    ?"Сводная запись за "+(period??Date(e.Day))+". Порядок отдельных платежей внутри периода не хранится."
                    :Detail65(e.Trace65);
                Row(Join(e.Description+" · "+Cash86(e.Net),note,e.Capacity>0?GateReport(e,t):"",
                    e.Salary+e.Insurance>0?"Оклады "+Cash86(e.Salary)+" · страхование "+Cash86(e.Insurance):"",
                    e.Interest>0?"Проценты "+Cash86(e.Interest):"",e.Investment>0?"Вложения "+Cash86(e.Investment):""),
                    Career.Period21(e,Date(e.Day)),e.Description,Cash86(s.In),Cash86(s.Out),grouped?"—":Cash86(balance));
                balance-=e.Net;
            }
        }

        void Forecast()
        {
            Title("30 дней и три сезона   ·   "+ClubMoney86.Million(t)+"   ·   прогноз без новых сделок, займов и неназначенных матчей",
                "Статья|Базовый|Спрос −20%|Спрос +15%");
            var forecast=c.Forecast232(actor);
            var lines=Career.ForecastLabels232;
            string budget=c.BudgetText41(t);
            for(int i=0;i<lines.Length;i++)
                Row(budget,lines[i],M86(forecast[0][i]),M86(forecast[1][i]),M86(forecast[2][i]));
            foreach(var h in c.SnapshotFor62(t,c.Standings()).Horizon)
                Row(Join(c.SeasonPlan86(t,h),"Доходы "+ClubMoney86.Plan(t,h.Income)+" · работа клуба "+ClubMoney86.Plan(t,h.Operations)+
                    " · штаб "+ClubMoney86.Plan(t,h.Staff)),
                    "Прогноз остатка бюджета · "+Career.SeasonName(h.Year),ClubMoney86.Plan(t,h.FreeCash),"—","—");
        }

        void Sales()
        {
            var s=c.SummaryAt6(t,Career.August(year),Career.August(year+1));
            var future=year==c.SeasonYear?c.Remainder6(t):null;
            Title("Коммерция, "+ClubMoney86.Million(t)+"   ·   выручка "+M86(s.Sales)+"   ·   маржа "+M86(s.Margin)+"   ·   зрителей "+s.Crowd.ToString("N0"),
                "Направление|Выручка|Затраты|Маржа|Поток|План потока ещё");
            for(int i=0;i<s.Rows.Length;i++)
            {
                var r=s.Rows[i]; var next=future?.Rows[i];
                Row(Join("Поток отражает реальные платежи. Производство мерча оплачивается при закупке, себестоимость относится к продажам.",
                    next==null?"":"До конца сезона по текущим условиям · выручка "+Cash86(next.Revenue)+" · маржа "+Cash86(next.Profit)),
                    r.Name,M86(r.Revenue),M86(r.Cost),M86(r.Profit),M86(r.Cash),next==null?"—":M86(next.Cash));
            }
        }

        static string GateReport(ClubEntry e,int team)
        {
            string Cash86(long n)=>ClubMoney86.Cash(team,n);
            var r=e.Detail6;
            return Join("Зрители "+e.Crowd+" / "+e.Capacity+" · билеты "+Cash86(e.Tickets)+" · парковка "+Cash86(e.Parking),
                "Еда "+Cash86(e.Food)+" · напитки "+Cash86(e.Drinks)+" · мерч "+Cash86(e.Merch),
                r==null?"":"Порций "+r.FoodUnits+" / "+r.FoodLimit+" · маржа "+Cash86(e.Food-r.FoodCost)+
                " · стаканов "+r.Cups+" / "+r.DrinkLimit+" · маржа "+Cash86(e.Drinks-r.DrinkCost),
                "Аренда "+Cash86(e.Rent)+" · оператор "+Cash86(e.Settlement)+" · поток за матч "+Cash86(e.Net));
        }

        void Tickets()
        {
            var next=c.HomeDates6(t).FirstOrDefault();
            var book=c.Shop6(t);
            bool open=a.PassYear!=c.SeasonYear;
            Title(c.ArenaName63(t)+"   ·   "+c.Capacity(t)+" мест   ·   лояльность "+a.Loyalty.ToString("F0")+"/100",
                "Условия / матч|Цена|План зрителей|Факт|Билеты");
            int[] suggestion;
            var prices=Row(Join("Прежние продажи сохраняют цену. Скидка на абонемент фиксируется после продажи.",
                c.AdvisorNote(next?.Item1,next?.Item2??1,out suggestion)),
                "Цены и режим",Cash86(a.Ticket),Career.PricePlans[a.PricePlan],"","");
            Offer(prices,"rates","Сохранить цены",(v,apply)=>
                c.Prices232(actor,new Rates232(v[0],v[1],v[2],v[3],v[4],v[5]),apply),
                Num("Билет, ₽",a.Ticket,Rates232.TicketMin,Rates232.TicketMax),Num("Еда, ₽",a.Food,Rates232.FoodMin,Rates232.FoodMax),
                Num("Напиток, ₽",a.Drink,Rates232.DrinkMin,Rates232.DrinkMax),Num("Парковка, ₽",a.ParkingFee,Rates232.ParkingMin,Rates232.ParkingMax),
                Choice("Режим",a.PricePlan,Career.PricePlans),Num("Скидка, %",a.Discount,open?0:a.Discount,open?Rates232.DiscountMax:a.Discount));
            var passes=c.GateForecast232(actor,Rates232.From(a),false);
            if(passes!=null)Row("Продажа 25 августа. Абонементы учитываются отдельно от разовых билетов.","Абонементы",a.Discount+"%",
                open?passes.Passes.ToString():"—",open?"—":passes.Passes.ToString(),Cash86(passes.Sales));
            var what=Row("Проверка выбранных цен до сохранения. Фактическая цена при динамическом спросе может измениться.",
                "Пробный расчёт",Cash86(a.Ticket));
            what.Key="quote/gate";what.Submit="Рассчитать";
            what.Fields=prices.Fields.Where((x,i)=>i!=4).ToArray();
            if(next!=null)
            {
                for(int mode=0;mode<Career.PricePlans.Length;mode++)
                {
                    var game=next.Item1;
                    int rate=c.MatchPrice(t,game.Away,game.Day,next.Item2,mode);
                    var sample=c.Preview6(t,game,next.Item2,rate);
                    Row(GateReport(sample,t),Career.PricePlans[mode],Cash86(rate),sample.Crowd,"—",Cash86(sample.Tickets));
                }
            }
            var auto=Row("Отдел сможет пересматривать цены билетов, питания и товаров. Ручные позиции защищены.",
                "Делегировать цены",Yes(book.DelegatePrices),"","","");
            Offer(auto,"auto","Сохранить режим",(v,apply)=>c.Delegate232(actor,Delegation232.Prices,v[0]==1,apply),
                Flag("Цены ведёт отдел",book.DelegatePrices));
            foreach(var pair in c.HomeDates6(t).Take(6))
            {
                var e=c.Preview6(t,pair.Item1,pair.Item2);
                Row("Прогноз · "+GateReport(e,t),Date(e.Day)+" · "+Hockey.Clubs[e.Opponent],Cash86(e.Price),e.Crowd,"—",Cash86(e.Tickets));
            }
            foreach(var e in a.Journal.Where(x=>x.Capacity>0).Reverse().Take(c.HomeCount7(t)))
                Row(GateReport(e,t),Date(e.Day)+" · "+Hockey.Clubs[e.Opponent],Cash86(e.Price),e.Detail6?.Expected.ToString()??"—",e.Crowd,Cash86(e.Tickets));
        }

        void Store()
        {
            var shop=c.Shop6(t);
            int day=c.WebDate6(t);
            Title("Склад "+Cash86(c.StockValue6(t))+"   ·   спрос на арене и онлайн в штуках   ·   онлайн "+Date(day),
                "Ассортимент|Цена|Себест.|Остаток|Арена|Онлайн|Дефицит");
            var auto=Row("Еженедельное пополнение в пределах бюджета. Ручные и уценённые товары отдел не заказывает.",
                "Автозаказ",Yes(shop.AutoStock));
            Offer(auto,"auto","Сохранить режим",(v,apply)=>c.Delegate232(actor,Delegation232.Stock,v[0]==1,apply),Flag("Автозаказ",shop.AutoStock));
            foreach(var product in c.Products232(actor))
            {
                var x=product.Item;
                var r=Row(Join(Market6.Names[x.Kind]+" · скидка "+x.Markdown+"% · вручную "+Yes(x.Manual)+
                    (x.Kind==1?" · известность "+x.Fame:""),
                    "Продано на арене "+product.Arena+" · маржа "+Cash86(product.GateMargin)+
                    " · онлайн "+product.Online+" · маржа "+Cash86(product.WebMargin),
                    x.Active?"Ноль штук меняет только условия. Оплата заказа сразу из бюджета.":"Игрок ушёл. Доступна распродажа остатков."),
                    x.Label+(x.Active?"":" · ушёл"),Cash86(x.Retail),Cash86(x.Unit),x.Stock,
                    product.ArenaDemand,product.WebDemand,product.Lost);
                Offer(r,ItemKey231(x),"Применить",
                    (v,apply)=>c.Merchandise232(actor,x,v[0],v[1],v[2],v[3]==1,apply),
                    Num("Цена, ₽",x.Price,Career.MinRetail232(x.Kind),Career.MaxRetail232(x.Kind)),Num("Уценка, %",x.Markdown,0,80),
                    Num("Заказ, шт.",0,0,x.Active?10000:0),Flag("Только вручную",x.Manual));
            }
        }

        void Partners()
        {
            var shop=c.Shop6(t);
            Title((c.Active65?"Оплата 28.08, 28.11, 28.02 и 28.05":"Гарантии в месяц "+Cash86(c.PartnerMonth6(t)))+"   ·   проверка посещаемости 31 июля",
                "Место|Партнёр|До июля|В год|Цель|Статус");
            var auto=Row(c.Active65?"Свободные места проверяются при следующем пересмотре.":"С 25 августа отдел сможет выбирать договоры для свободных мест.",
                "Делегировать договоры",Yes(shop.DelegateDeals));
            Offer(auto,"auto","Сохранить режим",(v,apply)=>c.Delegate232(actor,Delegation232.Sponsors,v[0]==1,apply),Flag("Делегировать",shop.DelegateDeals));
            var promo=Row("Стоимость 3 млн ₽. Реклама ближайших трёх домашних матчей.","Реклама клуба","Осталось игр",a.Campaign);
            if(c.Campaign232(actor,false).Ok)Offer(promo,"promo","Запустить за 3 млн ₽",(v,apply)=>c.Campaign232(actor,apply));
            foreach(var d in c.Offers6(t).Concat(shop.Deals.AsEnumerable().Reverse()))
            {
                bool offered=!shop.Deals.Contains(d);
                double occupancy=c.Occupancy6(t,Math.Max(d.Start,Career.August(c.SeasonYear)));
                var r=Row(Join("С сезона "+Career.SeasonName(d.From)+(c.Active65?" · оплата по графику с даты подписания":" · в месяц "+Cash86(d.Annual/12))+
                    " · заполнение "+(occupancy<0?"без матчей":occupancy.ToString("N1")+"%"),
                    (c.Active65?"Возврат 22% полученной суммы при недоборе. Начислено ":"При недоборе посещаемости возврат 22% гарантии за месяцы договора. Начисленный возврат ")+Cash86(d.Fine)+"."),
                    d.Location,d.Name,d.Until+1,Cash86(d.Annual),d.Target+"%",offered?"Предложение":d.Missed?"Невыполнение":
                    d.From>c.SeasonYear?"На продление":d.Until<c.SeasonYear?"Завершён":"Подписан");
                if(offered)Offer(r,SponsorKey231(d),
                    "Подписать",(v,apply)=>c.Sponsor232(actor,d,apply));
            }
            if(a.Agreement>=0 && !shop.Deals.Any(d=>d.Slot==0 && d.Covers(c.SeasonYear)))
                Row("Обязательства до перехода на новые договоры.","Генеральный","Прежний договор",a.ThroughSeason+1,Cash86(a.Guaranteed));
            foreach(string message in shop.Log) Row(message,"Отдел",message);
        }
    }
}
