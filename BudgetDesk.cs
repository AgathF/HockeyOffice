using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        void RenderBudget(ClubAccount b){
            int team=game.Club;
            int width=Math.Max(530,economyBody.Width-65);
            var body=Column();economyBody.Controls.Add(body);
            long available=game.Money(team)-game.Reserve(team)*Career.Million;
            int cap=game.Payroll(team);
            Heading(body,"01    Сколько можно потратить");
            var status=Line("На счету   "+Rubles(game.Money(team))+"      Резерв   "+game.Reserve(team)+" млн ₽      "+
                (available>=0?"Свободно   ":"Не хватает до резерва   ")+Rubles(Math.Abs(available)),width);
            status.ForeColor=available<0?Color.Firebrick:Color.DarkGreen;
            body.Controls.Add(status);
            body.Controls.Add(Line("За месяц   •   стабильные поступления "+Rubles(game.MonthlyGuaranteed(team))+"   /   обязательные расходы ≈ "+Rubles(game.MonthlyFixed(team))+
                "\r\nРезерв покрывает часть расходов и разницу между ними и гарантиями. Касса матчей, перелёты, стройки и новые сделки в расчёт не входят.",width));
            var payroll=Line("Ведомость   "+cap+" млн ₽      Пол   "+game.SalaryFloor+"      Потолок   "+game.SalaryCap+
                "      Остаток   "+(game.SalaryCap-cap)+" млн ₽"+
                (cap<game.SalaryFloor?"\r\nДо минимума не хватает "+(game.SalaryFloor-cap)+" млн ₽. Рассмотрите усиление состава.":""),width);
            if(cap<game.SalaryFloor||cap>game.SalaryCap)payroll.ForeColor=Color.Firebrick;
            body.Controls.Add(payroll);
            Heading(body,"02    Цены на оставшиеся места");
            body.Controls.Add(Line("Базовый билет   "+b.Ticket+" ₽     •     Текущий режим   "+Career.PricePlans[b.PricePlan]+
                "     •     Оценка финансиста   "+game.FinanceSkill(team)+"/100",width));
            Choice(body,Career.PricePlans,b.PricePlan,"Сохранить режим",true,j=>{
                b.PricePlan=j;return "Билетная политика сохранена. "+Career.PricePlans[j]+".";
            });
            var next=game.Schedule(game.SeasonYear).FirstOrDefault(f=>f.Home==team&&(f.Day>game.Day||f.Day==game.Day&&game.PendingFixtures));
            int stage=1;
            var series=game.Series.FirstOrDefault(x=>x.Champion()<0 && x.Venue()==team);
            if(next==null && series!=null){
                next=new Fixture{Day=series.NextDay(),Home=team,Away=series.Home==team?series.Away:series.Home};stage=series.Stage;
            }
            if(next!=null){
                var sold=b.Orders.FirstOrDefault(x=>x.Day==next.Day);
                body.Controls.Add(Line(game.DateOf(next.Day)+"    "+Hockey.Clubs[team]+" — "+Hockey.Clubs[next.Away]+
                    (Career.Derby(team,next.Away)?"   •   дерби":"")+"     Уже продано разовых билетов   "+(sold==null?0:sold.Seats.Sum()),width));
                var table=new ListView{View=View.Details,FullRowSelect=true,Height=Math.Max(147,Font.Height*7+22),Width=width,HeaderStyle=ColumnHeaderStyle.Nonclickable,HideSelection=false};
                foreach(string title in new[]{"Режим","Стандарт","Зрителей","Заполнение","Билеты, млн ₽","Итог, млн ₽"})
                    table.Columns.Add(title,Math.Max(123,title=="Режим"?210:(width-224)/5));
                for(int j=0;j<Career.PricePlans.Length;j++){
                    int price=game.MatchPrice(team,next.Away,next.Day,stage,j);
                    var estimate=game.Gate(team,next.Away,next.Day,stage,false,testPrice:price);
                    var row=new ListViewItem(new[]{Career.PricePlans[j],price+" ₽",estimate.Crowd.ToString("N0"),
                        (estimate.Crowd/(double)estimate.Capacity).ToString("P0"),(estimate.Tickets/1e6).ToString("N2"),(estimate.Net/1e6).ToString("N2")});
                    if(j==b.PricePlan)row.BackColor=Color.FromArgb(211,238,235);
                    table.Items.Add(row);
                }
                body.Controls.Add(table);
                body.Controls.Add(Line("Прогноз на ближайший матч без бонуса за победу. Итог включает торговлю и рекламу за вычетом расходов матча и доли арены. Абонементы оплачены отдельно.",width));
            }
            else body.Controls.Add(Line("Следующая домашняя игра пока не назначена. Режим можно выбрать заранее.",width));

            body.Controls.Add(Line("Фиксированная цена берётся из «Продаж». В остальных режимах клуб пересчитывает цену каждой волны по спросу, дате, сопернику и темпу продаж. «Доход» выбирает максимальный расчётный итог среди пробных тарифов. Диапазон — от 75 до 150% базы с шагом округления 25 ₽ и ограничениями кассы. Проданные места сохраняют цену.",width));
            body.Controls.Add(Line("Годовая поддержка   "+Rubles(game.AnnualSupport(team))+"    •    Поправка правления   "+Rubles(b.SupportAdjustment)+
                "\r\nС 1 августа правление корректирует поддержку в пределах 25% базовой суммы по текущим расходам, доходам и запасу денег за вычетом долга.",width));
            var sales=new Button{Text="Изменить базовые цены",AutoSize=true};
            sales.Click+=(s,e)=>{section=1;RenderEconomy();};body.Controls.Add(sales);
        }
    }
}
