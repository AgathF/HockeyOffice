using System;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Deliberately never persisted. The demo bypasses the season only to place the
    // manager on the clock, then uses the real order, authority and rights code.
    internal static class DraftDemo84
    {
        internal static Career Prepare()
        {
            var c=Career.NewOffice31(NhlRules82.Team("WSH"),8411,true);
            c.Day=(new DateTime(2027,6,2)-Fixture.Start).Days;
            c.DraftDay84();
            c.Day=(new DateTime(2027,6,27)-Fixture.Start).Days;
            c.DraftDay84();
            return c;
        }
        internal static Answer Submit(Career c,Order o)
        {
            var answer=Decision231.Local(c,o);
            if(answer.Ok && c.Draft84.Turn==null && c.Date.Month==6)
            {
                c.Day=(new DateTime(2027,7,1)-Fixture.Start).Days;
                c.DraftDay84();c.FinanceDay82();
                answer.Text="Демо · 1 июля. Во вкладке «Права» выберите игрока без клуба и предложите договор.";
            }
            return answer;
        }
        internal static DraftWindow84 Window(Career c)
        {
            DraftView84 Read()
            {
                var v=Projection.Draft84(c,c.Club);
                v.Summary=c.Date.Month==6?
                    "Демо без сохранения · Подготовленная таблица без матчей. Выберите игрока без контракта, затем поручите остальные выборы штабу.\r\nПосле драфта откроется 1 июля. Подписание доступно на вкладке «Права».":
                    "Демо без сохранения · 1 июля 2027 г. · Выбранных игроков без договора можно подписать в резерв.\r\nЗакройте окно для выхода. Основная карьера не изменится.";
                return v;
            }
            return new DraftWindow84(c.Club,Read(),(kind,id)=>Order.Local(c,kind,id),
                o=>Submit(c,o),Read){Text="Демо · Драфт 2027 за Вашингтон · Без сохранения"};
        }
    }
}
