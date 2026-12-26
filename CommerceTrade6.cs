using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class CommerceDesk6
    {
        void Tickets()
        {
            var next=c.HomeDates6(t).FirstOrDefault();
            var arena=Arena.All[t];
            Title(c.ArenaName63(t)+"   ·   "+arena.City+"   /   "+Num(c.Capacity(t))+" мест");
            TextLine("Оценка рынка "+Num(Market6.Population(t))+" тыс. жителей   •   лояльность "+a.Loyalty.ToString("N0")+
                "/100   •   точки питания "+a.Shops+" доп.   •   доля оператора "+c.Share(t)+"%",Muted);
            var ticket=Number("Цена билета",a.Ticket,Rates232.TicketMin,Rates232.TicketMax,50);
            var food=Number("Еда",a.Food,Rates232.FoodMin,Rates232.FoodMax,10);
            var drink=Number("Напиток",a.Drink,Rates232.DrinkMin,Rates232.DrinkMax,10);
            var discount=Number("Скидка на абонемент",a.Discount,0,Rates232.DiscountMax,1);
            discount.Enabled=a.PassYear!=c.SeasonYear;
            var plan=Pick("Режим",Career.PricePlans,a.PricePlan,185);
            var auto=Switch("Делегировать цены",book.DelegatePrices);
            Row(Caption("Билет, "+EditorUnit,Ink),ticket,Caption("Еда, "+EditorUnit,Ink),food,Caption("Напиток, "+EditorUnit,Ink),drink,
                Caption("Скидка, %",Ink),discount);
            Rates232 Values()=>new Rates232((int)ticket.Value,(int)food.Value,(int)drink.Value,
                a.ParkingFee,plan.SelectedIndex,(int)discount.Value);
            Row(plan,auto,Btn("Сохранить цены",()=>Commit(()=>
                Decision231.Local(c,Order.Pricing231(c,Values(),auto.Checked?"auto":"manual")).Text),true));
            var passes=TextLine("",Teal,true);
            var output=TextLine("",Ink,true);
            var details=TextLine("",Muted);
            Action preview=delegate {
                var q=c.GateForecast232(actor,Values());
                if(q==null){output.Text="Проверьте условия продажи.";return;}
                passes.Text=discount.Enabled?"25 августа   •   игр "+q.Games+"   •   пакет "+Money(q.Package)+
                    "   •   прогноз "+Num(q.Passes)+" абонементов на "+Money(q.Sales):
                    "Абонементы уже проданы   •   "+Num(q.Passes)+" мест   •   "+Money(q.Sales);
                var e=q.Match;
                if(e==null){output.Text="Ближайший домашний матч ещё не назначен.";return;}
                var f=next.Item1;
                int price=e.Price;
                var r=e.Detail6;
                output.Text=c.DateOf(f.Day)+"   •   "+Hockey.Clubs[f.Away]+(Career.Derby(t,f.Away)?"   •   дерби":"")+
                    "   •   при цене "+Money(price)+"   •   "+Num(e.Crowd)+" зрителей ("+Pct(100.0*e.Crowd/e.Capacity)+
                    ")   •   билеты "+Money(e.Tickets);
                details.Text="Еда   "+Num(r.FoodUnits)+" / "+Num(r.FoodLimit)+" порций   •   выручка "+Money(e.Food)+
                    "   •   себестоимость "+Money(r.FoodCost)+"   •   маржа "+Money(e.Food-r.FoodCost)+
                    "\r\nНапитки   "+Num(r.Cups)+" / "+Num(r.DrinkLimit)+" стаканов   •   выручка "+Money(e.Drinks)+
                    "   •   себестоимость "+Money(r.DrinkCost)+"   •   маржа "+Money(e.Drinks-r.DrinkCost);
            };
            foreach(var field in new[]{ticket,discount,food,drink}) field.ValueChanged+=delegate{preview();};
            preview();
            TextLine("Прогноз выше проверяет введённую цену на свободные места. В динамическом режиме фактическая цена меняется с каждой волной. Проданные билеты остаются по прежней цене. Сравнение режимов есть в «Бюджете».",Muted);
            Title("Домашние матчи   /   план и факт");
            var g=Table("Дата и соперник|Цена, "+Unit+"|Зрители¹|Факт|Выручка¹, млн|Факт, млн|Еда, шт.|Напитки",220);
            foreach(var e in a.Journal.Where(x=>x.Capacity>0).Reverse().Take(8))
            {
                var r=e.Detail6;
                g.Rows.Add(c.DateOf(e.Day).Substring(0,5)+"  "+Hockey.Clubs[e.Opponent],ClubMoney86.Value(t,e.Price),
                    r==null?"—":Num(r.Expected),Num(e.Crowd),r==null?"—":M(r.ExpectedGate),M(e.Tickets),
                    r==null?"—":Num(r.FoodUnits),r==null?"—":Num(r.Cups));
            }
            if(g.Rows.Count==0) g.Rows.Add("Матчей ещё не было");
            Fit(g);TextLine("¹ Расчёт к концу продажи билетов до случайного отклонения последней волны. Билеты указаны без абонементов.",Muted);
        }

        void Store()
        {
            var next=c.HomeDates6(t).FirstOrDefault();
            var day=c.WebDate6(t);
            var report=c.Products232(actor);
            var products=report.Select(x=>x.Item).ToList();
            var auto=Switch("Автозаказ",book.AutoStock);
            Row(Caption("На складе "+Num(book.Items.Sum(x=>x.Stock))+" шт. на "+Money(c.StockValue6(t)),Ink,true),auto,
                Btn("Сохранить режим",()=>Commit(()=>Decision231.ClubLocal(c,"store/auto",auto.Checked?1:0)),true));
            TextLine("Выберите товар. Для именных свитеров каждая строка относится к одному хоккеисту. Спрос показан в штуках до ограничения запасами.",Muted);
            var g=Table("Товар / игрок|Спрос¹|Онлайн²|Цена, "+Unit+"|Затраты³|Остаток|Продано|Дефицит|Скидка",Math.Max(224,Font.Height*12),192,true);
            int focus=0;
            foreach(var totals in report)
            {
                var x=totals.Item;
                int demand=totals.ArenaDemand,online=totals.WebDemand;
                int i=g.Rows.Add(x.Label+(x.Active?"":" · ушёл"),next==null?"—":Num(demand),Num(online),ClubMoney86.Value(t,x.Retail),
                    ClubMoney86.Value(t,x.Unit),Num(x.Stock),Num(totals.Arena+totals.Online),Num(totals.Lost),x.Markdown+"%");
                if(state.Item==(x.PlayerId??x.Label)) focus=i;
                if(!x.Active || (x.Stock==0 && demand+online>0)) g.Rows[i].Cells[5].Style.ForeColor=Red;
            }
            TextLine("¹ Арена "+(next==null?"без даты":c.DateOf(next.Item1.Day))+"   •   ² Интернет "+c.DateOf(day)+
                "   •   ³ Производство одной штуки. Продажи и дефицит с августа.",Muted);
            var item=products[focus];
            var headline=TextLine("",Ink,true);
            var price=Number("Цена товара",item.Price,100,30000,50);
            var off=Number("Уценка",item.Markdown,0,80,5);
            var amount=Number("Заказать штук",0,0,10000,10);
            var manual=Switch("Только вручную",item.Manual);
            // The economy page may be rebuilt while a confirmation is open.
            // Compare against the live product editor, never a disposed numeric control.
            state.Matches14=(key,values)=>key=="store/"+ClubBoard23.ItemKey231(item) &&
                values.Take(4).SequenceEqual(new[]{(int)price.Value,(int)off.Value,(int)amount.Value,manual.Checked?1:0});
            state.ClearOrder14=()=>amount.Value=0;
            amount.Disposed+=(s,e)=>{state.Matches14=null;state.ClearOrder14=null;};
            var submit=Btn("Применить и заказать",delegate {
                int units=(int)amount.Value;
                string key="store/"+ClubBoard23.ItemKey231(item);
                var order=Order.ClubLocal231(c,key,(int)price.Value,(int)off.Value,units,manual.Checked?1:0);
                var quoteOrder=ClubBoard23.Decision232(actor,key,order.ClubFields231(),false);
                if(!quoteOrder.Ok){Desk14.Note(this,quoteOrder.Text,"Закупка");return;}
                var selected=item;
                void Apply()=>Commit(()=>{
                    var result=Decision231.Local(c,order);
                    if(result.Ok && !result.Repeat)state.ClearOrder14?.Invoke();
                    return result.Text;
                });
                if(units==0){Apply();return;}
                var stock=item.Stock;
                string risk=quoteOrder.Cost>c.Money(t)-c.Reserve(t)*1000000L?"Партия затронет резерв клуба. ":"";
                Desk14.Ask(this,"Закупка",risk+"Заказать "+units+" шт. и оплатить "+Money(quoteOrder.Cost)+"?",Apply,()=>{
                    var fresh=ClubBoard23.Decision232(actor,key,order.ClubFields231(),false);
                    return fresh.Ok && fresh.Cost==quoteOrder.Cost && selected.Stock==stock &&
                        state.Matches14?.Invoke(key,order.ClubFields231())==true;
                });
            },true);
            Row(Caption("Цена, "+EditorUnit,Ink),price,Caption("Скидка, %",Ink),off,Caption("Заказ, шт.",Ink),amount,manual,submit);
            var quote=TextLine("",Teal,true);
            var results=TextLine("",Muted);
            Action update=delegate {
                int sale=(int)price.Value*(100-(int)off.Value)/100;
                quote.Text="В продаже "+Money(sale)+"   •   маржа на арене "+Money(sale-item.Unit)+
                    "   •   онлайн "+Money(sale-item.Unit-85)+"   •   к оплате сейчас "+Money((long)amount.Value*item.Unit);
                quote.ForeColor=sale-item.Unit-85<0?Red:Teal;
            };
            Action pick=delegate {
                if(g.CurrentRow==null || g.Disposing) return;
                item=products[g.CurrentRow.Index]; state.Item=item.PlayerId??item.Label;
                var totals=report[g.CurrentRow.Index];
                price.Minimum=Career.MinRetail232(item.Kind);price.Maximum=Career.MaxRetail232(item.Kind);
                price.Value=item.Price;off.Value=item.Markdown;amount.Value=0;amount.Enabled=item.Active;manual.Checked=item.Manual;
                headline.Text=Market6.Names[item.Kind]+(item.Kind!=1?"":"   /   "+item.Label+"   •   известность "+item.Fame+
                    "/100"+(item.Active?"   •   интерес "+Market6.Appeal(item,c.Day).ToString("N0")+
                    (Market6.Local(item.PlayerId,t)?"   •   местный":""):"   •   ушёл, доступна распродажа"));
                results.Text="Арена   "+Num(totals.Arena)+" шт.   •   "+Money(totals.GateSales)+"   •   маржа "+Money(totals.GateMargin)+
                    "\r\nИнтернет   "+Num(totals.Online)+" шт.   •   "+Money(totals.WebSales)+"   •   маржа "+Money(totals.WebMargin)+
                    "\r\nЗа сезон заказано "+Num(totals.Bought)+" шт.   •   на складе "+Money((long)item.Stock*item.Unit);
                update();
                Office.Track14(price.Parent);
            };
            foreach(var field in new[]{price,amount,off}) field.ValueChanged+=delegate{update();};
            g.CurrentCell=g.Rows[focus].Cells[0];
            g.CurrentCellChanged+=delegate{pick();};
            pick();
            TextLine("Автозаказ раз в неделю пополняет базовые товары и свитеры лидеров в пределах бюджета. Скидка останавливает пополнение. Ручной режим защищает цену и остаток позиции от отдела. Укажите ноль штук, чтобы изменить только цену.",Muted);
        }
    }
}
