using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal string Readiness65(int t)
        {
            var shop=Accounts[t].Retail6;
            int partners=shop.Deals.Count(x=>x.Covers(SeasonYear) && x.Start<=Day);
            int items=shop.Items.Sum(x=>x.Stock);
            return (partners==0?"Нет партнёров":"Партнёры · "+partners+" из 4")+"   /   "+
                (items==0?"Склад пуст":"На складе "+items.ToString("N0")+" шт.")+"   /   "+
                (shop.DelegatePrices?"Цены ведёт отдел":"Цены у менеджера");
        }

        internal string Risk65(Projection65 v)=>v.Plan.FirstShort.HasValue?
            v.Plan.FirstShort.Value.ToString("dd.MM.yyyy")+" · "+v.Reason:"Дефицита не ожидается";

        internal string Next65(int t)
        {
            var dates=Finance65[t].Bills.Where(b=>b.Remaining>0).OrderBy(b=>b.Due).Take(3)
                .Select(b=>Fixture.Start.AddDays(b.Due).ToString("dd.MM")+"  "+b.Title+"  "+ClubMoney86.Amount(t,b.Remaining));
            return string.Join("   /   ",dates.DefaultIfEmpty("До конца июля траншей нет"));
        }

        internal string Headline65(int t)
        {
            var v=Project65(t,60);
            return Readiness65(t)+"\r\n"+Next65(t)+"\r\nЧерез 30 дней "+ClubMoney86.Amount(t,Project65(t,30).Plan.End)+
                "   /   60 дней "+ClubMoney86.Amount(t,v.Plan.End)+"   /   "+Risk65(v)+
                "\r\nДолг игрокам "+ClubMoney86.Amount(t,Accounts[t].Unpaid73)+"   /   Остаток помощи "+
                ClubMoney86.Amount(t,Finance65[t].Left(Accounts[t].Trust));
        }
    }

    internal sealed partial class ClubBoard23
    {
        string Detail65(Bill65 b)
        {
            if(b==null)return "";
            string date(int day)=>Fixture.Start.AddDays(day).ToString("dd.MM.yyyy");
            return b.From+" → "+b.To+"   /   "+b.Currency+"\r\nНачисление "+date(b.Accrued)+"   /   срок "+date(b.Due)+
                (b.LastPayment<0?"":"   /   оплата "+date(b.LastPayment))+"\r\nСумма "+Cash86(Math.Abs(b.Value))+
                "   /   оплачено "+Cash86(Math.Abs(b.Paid))+"   /   остаток "+Cash86(Math.Abs(b.Remaining))+
                "\r\nДоговор "+b.Contract+"   /   запись "+b.Id;
        }

        void Desk65()
        {
            var b=c.Finance65[t];var shop=a.Retail6;
            FundingRows14();
            var near=c.Project65(t,30);var far=c.Project65(t,60);
            string caution="Учтены долг, действующие договоры, календарь и оценка продаж. Просроченный взнос родителя не считается поступлением. Без новых займов, помощи и неподписанной рекламы. "+
                "После 1 августа показано условное продление базовых поступлений.";
            Row(c.Headline65(t)+"\r\nПоручения независимы. Меняйте их ниже. Сделки проводятся при обработке дня.",
                "Коммерция",shop.Deals.Count(x=>x.Covers(c.SeasonYear))+"/4",c.Readiness65(t));
            void Delegation(string id,string name,string note,Delegation232 area,bool on)
            {
                var row=Row(note,name,on?"Поручено":"Вручную",note);
                Offer(row,id,"Сохранить поручение",(v,apply)=>c.Delegate232(actor,area,v[0]==1,apply),Flag("Поручить отделу",on));
            }
            Delegation("sponsors","Договоры","Занять свободные рекламные места",Delegation232.Sponsors,shop.DelegateDeals);
            Delegation("stock","Склад","Закупать товар из свободной кассы",Delegation232.Stock,shop.AutoStock);
            Delegation("prices","Цены","Управлять тарифами и ценами магазина",Delegation232.Prices,shop.DelegatePrices);
            Row(caution,"Через 30 дней",Cash86(near.Plan.End),c.Risk65(near));
            Row(caution+"\r\nМинимум "+Cash86(far.Plan.Low)+" на "+far.Plan.LowDate.ToString("dd.MM.yyyy"),
                "Через 60 дней",Cash86(far.Plan.End),c.Risk65(far));
            Row(c.PayInfo73(t),"Долг игрокам",Cash86(a.Unpaid73),"Начислено до срока "+Cash86(a.Accrued));
            if(c.HasFundDesk16(t))FundHeadline16();
            if(!c.Member16(t) && (c.Vhl7().Contains(t) || Nhl82.Is(t)))
            Row("В конце месяца лига распределяет до 20% фактического избытка средств клубов с сохранением резерва и прогноза на 90 дней. "+
                "При затяжном долге и умеренной ведомости деньги идут прямо на старейшие счета. Выплаты не гарантированы. "+
                "Предел поступлений за сезон "+Cash86(c.RecoveryLimit15(t))+".",
                "Распределение лиги",Cash86(c.RecoveryUsed15(t)),"С начала сезона, за вычетом взносов");
            var help=Row(c.HelpText65(t),"Линия помощи",Cash86(b.Left(a.Trust)),
                b.Request14!=null?"Запрос отправлен":c.Draw65(t)>0?"Можно запросить "+Cash86(c.Draw65(t)):"Доверие "+a.Trust+"/100 · "+b.Decision);
            if(c.Support232(actor,false).Ok)Offer(help,"rescue","Запросить на зарплаты",(v,apply)=>c.Support232(actor,apply));
            Row(c.HelpText65(t)+"\r\n"+a.Review,"Решение совета",a.Trust+"/100",b.Decision);
            var pending=b.Bills.Where(x=>x.Remaining!=0).OrderBy(x=>x.Due).ToList();
            Row(c.Next65(t)+"\r\nНет повторного зачисления сметы. Включены только подписанные договоры.",
                "Ближайшие транши",Cash86(pending.Where(x=>x.Remaining>0).Sum(x=>x.Remaining)),c.Next65(t));
            foreach(var x in pending.Take(5))Row(Detail65(x),Date(x.Due),Cash86(x.Remaining),x.Title);
        }

        void Schedule65()
        {
            var book=c.Finance65[t];
            foreach(var line in book.Bills.Where(x=>x.Remaining!=0).OrderBy(x=>x.Due).Skip(5))
                Row(Detail65(line),Date(line.Due),Cash86(line.Remaining),line.Title);
            foreach(var h in book.History.AsEnumerable().Reverse())
                Row("До помощи "+Cash86(h.Net)+" · просрочка "+Cash86(h.Arrears)+" · доверие "+h.Trust+"/100",
                    Career.SeasonName(h.Year),Cash86(h.Drawn),h.Review);
        }
    }
}
