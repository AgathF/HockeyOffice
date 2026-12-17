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
            var ticket=Number("Цена билета",a.Ticket,200,10000,50);
            var food=Number("Еда",a.Food,100,1500,10);
            var drink=Number("Напиток",a.Drink,50,1000,10);
            var discount=Number("Скидка на абонемент",a.Discount,0,35,1);
            discount.Enabled=a.PassYear!=c.SeasonYear;
            var plan=Pick("Режим",Career.PricePlans,a.PricePlan,185);
            var auto=Switch("Делегировать цены",book.DelegatePrices);
            Row(Caption("Билет, ₽",Ink),ticket,Caption("Еда, ₽",Ink),food,Caption("Напиток, ₽",Ink),drink,
                Caption("Скидка, %",Ink),discount);
            Row(plan,auto,Btn("Сохранить цены",()=>Commit(delegate {
                a.Ticket=(int)ticket.Value;a.Food=(int)food.Value;a.Drink=(int)drink.Value;
                if(discount.Enabled) a.Discount=(int)discount.Value;
                a.PricePlan=plan.SelectedIndex;
                book.DelegatePrices=auto.Checked;
                return auto.Checked?"Цены сохранены. Отдел сможет скорректировать их при очередном пересмотре.":"Цены сохранены.";
            }),true));
            var passes=TextLine("",Teal,true);
            var output=TextLine("",Ink,true);
            var details=TextLine("",Muted);
            Action preview=delegate {
                int price=(int)ticket.Value,off=(int)discount.Value;
                int count=c.PassCount6(t,price,off);
                passes.Text=discount.Enabled?"25 августа   •   34 игры   •   пакет "+Money(34L*price*(100-off)/100)+
                    "   •   прогноз "+Num(count)+" абонементов на "+Money(count*34L*price*(100-off)/100):
                    "Абонементы уже проданы   •   "+Num(a.PassCount)+" мест   •   "+Money(a.Journal.Where(x=>x.Day>=Career.August(c.SeasonYear)).Sum(x=>x.Passes));
                if(next==null){output.Text="Ближайший домашний матч ещё не назначен.";return;}
                var f=next.Item1;
                var terms=new ClubAccount {Ticket=price,Discount=off,Food=(int)food.Value,Drink=(int)drink.Value,
                    Parking=a.Parking,ParkingFee=a.ParkingFee,Shops=a.Shops,Sponsor=a.Sponsor};
                var e=c.Preview6(t,f,next.Item2,price,null,terms);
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
            var g=Table("Дата и соперник|Цена, ₽|Зрители¹|Факт|Касса¹, млн|Факт, млн|Еда, шт.|Напитки",220);
            foreach(var e in a.Journal.Where(x=>x.Capacity>0).Reverse().Take(8))
            {
                var r=e.Detail6;
                g.Rows.Add(c.DateOf(e.Day).Substring(0,5)+"  "+Hockey.Clubs[e.Opponent],Num(e.Price),
                    r==null?"—":Num(r.Expected),Num(e.Crowd),r==null?"—":M(r.ExpectedGate),M(e.Tickets),
                    r==null?"—":Num(r.FoodUnits),r==null?"—":Num(r.Cups));
            }
            if(g.Rows.Count==0) g.Rows.Add("Матчей ещё не было");
            Fit(g);TextLine("¹ Расчёт при закрытии кассы до случайного отклонения последней волны. Билеты указаны без абонементов.",Muted);
        }

        void Store()
        {
            var next=c.HomeDates6(t).FirstOrDefault();
            var day=c.WebDate6(t);
            var web=c.Basket6(t,day,c.AudienceWeb6(t,day),true,true).ToDictionary(x=>x.Item);
            var gate=next==null?null:c.Preview6(t,next.Item1,next.Item2).Detail6.Lines.ToDictionary(x=>x.Item);
            var products=book.Items.Where(x=>x.Active || x.Stock>0 || x.Months.Any(m=>m.Key>=c.SeasonYear*100+8))
                .OrderBy(x=>x.Kind==1?10:x.Kind).ThenByDescending(x=>x.Active?Market6.Appeal(x,c.Day):0).ThenBy(x=>x.Label).ToList();
            var auto=Switch("Автозаказ",book.AutoStock);
            Row(Caption("На складе "+Num(book.Items.Sum(x=>x.Stock))+" шт. на "+Money(c.StockValue6(t)),Ink,true),auto,
                Btn("Сохранить режим",()=>Commit(delegate{book.AutoStock=auto.Checked;return "Автозаказ "+On(book.AutoStock);}),true));
            TextLine("Выберите товар. Для именных свитеров каждая строка относится к одному хоккеисту. Спрос показан в штуках до ограничения запасами.",Muted);
            var g=Table("Товар / игрок|Спрос¹|Онлайн²|Цена, ₽|Затраты³|Остаток|Продано|Дефицит|Скидка",Math.Max(224,Font.Height*12),192,true);
            int focus=0;
            foreach(var x in products)
            {
                var period=x.Months.Where(m=>m.Key>=c.SeasonYear*100+8);
                int demand=gate!=null && gate.ContainsKey(x)?gate[x].Demand:0;
                int online=web.ContainsKey(x)?web[x].Demand:0;
                int i=g.Rows.Add(x.Label+(x.Active?"":" · ушёл"),next==null?"—":Num(demand),Num(online),Num(x.Retail),
                    Num(x.Unit),Num(x.Stock),Num(period.Sum(m=>m.Arena+m.Online)),Num(period.Sum(m=>m.LostGate+m.LostWeb)),x.Markdown+"%");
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
            var submit=Btn("Применить и заказать",()=>Commit(delegate {
                int units=(int)amount.Value;
                if(item.Kind==0 && (price.Value<1000 || price.Value>15000)) return "Цена игрового свитера от 1 000 до 15 000 ₽.";
                if(units>0)
                {
                    if(units*item.Unit>c.Money(t) || !item.Active || item.Stock+units>50000) return "Заказ отменён. Проверьте деньги, остаток и статус игрока.";
                    if(units*item.Unit>c.Money(t)-c.Reserve(t)*1000000L &&
                        MessageBox.Show(this,"Партия затронет резерв клуба. Оплатить "+Money(units*item.Unit)+"?",
                            "Закупка",MessageBoxButtons.YesNo)!=DialogResult.Yes) return "Заказ отменён.";
                }
                item.Price=(int)price.Value; item.Markdown=(int)off.Value; item.Manual=manual.Checked;
                if(item.Kind==0) a.Shirt=item.Price;
                return units==0?"Цена и условия пополнения сохранены.":c.Order6(t,item,units);
            }),true);
            Row(Caption("Цена, ₽",Ink),price,Caption("Скидка, %",Ink),off,Caption("Заказ, шт.",Ink),amount,manual,submit);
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
                var period=item.Months.Where(m=>m.Key>=c.SeasonYear*100+8);
                price.Value=item.Price;off.Value=item.Markdown;amount.Value=0;amount.Enabled=item.Active;manual.Checked=item.Manual;
                headline.Text=Market6.Names[item.Kind]+(item.Kind!=1?"":"   /   "+item.Label+"   •   известность "+item.Fame+
                    "/100"+(item.Active?"   •   интерес "+Market6.Appeal(item,c.Day).ToString("N0")+
                    (Market6.Local(item.PlayerId,t)?"   •   местный":""):"   •   ушёл, доступна распродажа"));
                int home=period.Sum(x=>x.Arena),online=period.Sum(x=>x.Online);
                long hs=period.Sum(x=>x.SalesGate),ws=period.Sum(x=>x.SalesWeb);
                results.Text="Арена   "+Num(home)+" шт.   •   "+Money(hs)+"   •   маржа "+Money(hs-(long)home*item.Unit)+
                    "\r\nИнтернет   "+Num(online)+" шт.   •   "+Money(ws)+"   •   маржа "+Money(ws-(long)online*(item.Unit+85))+
                    "\r\nЗа сезон заказано "+Num(period.Sum(x=>x.Bought))+" шт.   •   на складе "+Money((long)item.Stock*item.Unit);
                update();
            };
            foreach(var field in new[]{price,amount,off}) field.ValueChanged+=delegate{update();};
            g.CurrentCell=g.Rows[focus].Cells[0];
            g.CurrentCellChanged+=delegate{pick();};
            pick();
            TextLine("Автозаказ раз в неделю пополняет базовые товары и свитеры лидеров в пределах бюджета. Скидка останавливает пополнение. Ручной режим защищает цену и остаток позиции от отдела. Укажите ноль штук, чтобы изменить только цену.",Muted);
        }
    }
}
