using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class PayrollLine232
    {
        internal string Id,Name,Position,Until,Details;
        internal bool Reserve;
        internal long Guarantee,ClubShare,Cap;
    }

    public partial class Career
    {
        internal const long Loan232=120000000L;
        internal static readonly string[] ForecastLabels232={"Сейчас на счёте","Поддержка и партнёры","Абонементы",
            "Домашние матчи после расходов","Зарплаты, сервис и обеспечение","Содержание арены",
            "Поездки, отели и сборы","Кредит и возврат займов","Остаток через 30 дней"};

        internal long[][] Forecast232(ClubActor232 actor) => CanRead232(actor)
            ? new[]{Outlook(1),Outlook(.8),Outlook(1.15)} : null;

        internal PayrollLine232[] Payroll232(ClubActor232 actor)
        {
            if(!CanRead232(actor))return null;
            int t=actor.Team;
            var registered=Registered41(t);
            return ContractsOf41(t).Select(p=>{
                var pkg=Package41.Read(p,p.InSystem);
                return new PayrollLine232 { Id=p.Id,Name=p.Name,Position=p.Position,Until=ContractText41(p),
                    Details=DealText41(p),Reserve=p.InSystem,Guarantee=pkg.Guarantee,ClubShare=pkg.Club,
                    Cap=Charge41(p,FinanceYear41,p.InSystem,registered) };
            }).OrderByDescending(x=>x.Guarantee).ThenBy(x=>x.Name).ToArray();
        }

        internal ClubResult232 Borrow232(ClubActor232 actor,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var a=Accounts[t];
                if(Suspended16(t) || Limited20(t))return Denied232("Клуб под контролем. Новый кредит недоступен.");
                if(Active65 && Finance65[t].Loans!=0)return Denied232("Разовый кредит этой карьеры уже использован.");
                if(a.Debt!=0)return Denied232("Сначала погасите действующий кредит.");
                return Plan232("Кредит "+ClubMoney86.Amount(t,Loan232)+" на 24 месяца. В месяц "+
                    ClubMoney86.Amount(t,Principal7(t))+" и 1% остатка."+(Active65?" Доступен один раз за карьеру клуба.":""),()=>{
                    if(Active65)Finance65[t].Loans++;
                    a.Debt=Loan232; a.DebtMonths=24;
                    Post(t,new ClubEntry {Day=Day,DebtFlow=Loan232,Description="Кредит на 24 месяца"});
                },Loan232);
            });
        }

        internal ClubResult232 Arrears232(ClubActor232 actor,bool apply)
        {
            return Decide232(actor,apply,t=>{
                long amount=DuePayment232(t,0,Money(t));
                if(amount<=0)return Denied232("Нет просрочки или свободных денег.");
                return Plan232("Погашение задолженности · "+ClubMoney86.Cash(t,amount)+".",()=>PayDue73(t,false),-amount);
            },mandatory:true);
        }

        long DuePayment232(int team,long due,long cash) =>
            Math.Min(due+Accounts[team].Unpaid73,Math.Max(0,cash-due*14/100));

        internal ClubResult232 Support232(ClubActor232 actor,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var a=Accounts[t];
                if(Suspended16(t))return Denied232("Клуб вне соревнований. Подайте документы на восстановление.");
                if(Active65)return Relief65(t);
                long cash=Money(t);
                if(a.RescueYear73==SeasonYear || cash>=0 && a.Unpaid73==0)
                    return Denied232("Экстренная поддержка доступна один раз за сезон при дефиците или задержке выплат.");
                long relief=Math.Min(60*Million41,Math.Max(0,-cash)+a.Unpaid73+5*Million41);
                long paid=DuePayment232(t,0,cash+relief);
                return Plan232("Помощь "+Amount41(relief)+" млн ₽. На долги игрокам "+Amount41(paid)+" млн ₽."+
                    (World73?" Комиссия учитывает повторную зависимость от помощи.":""),()=>{
                    a.RescueYear73=SeasonYear;
                    Post(t,new ClubEntry{Day=Day,Founder=relief,Rescue73=relief,Description="Экстренная помощь учредителя"});
                    PayDue73(t,false);
                },relief-paid,cost:paid);
            });
        }

        internal ClubResult232 Travel232(ClubActor232 actor,int option,bool apply)
        {
            return Decide232(actor,apply,t=>option<0 || option>=TransportOptions.Length ?
                Denied232("Проверьте условия поездок."):
                Plan232(TransportOptions[option],()=>Accounts[t].Transport=option));
        }

        internal ClubResult232 Camp232(ClubActor232 actor,int option,bool apply)
        {
            return Decide232(actor,apply,t=>option<0 || option>=Camps.Length || Accounts[t].CampYear==SeasonYear ?
                Denied232("Проверьте программу и дату начала сборов."):
                Plan232(Camps[option],()=>Accounts[t].CampMode=option,cost:CampCost(t,option)));
        }

        // G7 owns the application window. Money and the underlying settings use club rules.
        internal ClubResult232 Relief232(ClubActor232 actor,Application7 file,string kind,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if((!Dynamic7 && !Active65) || file==null || file.Team!=t || file.Year!=SeasonYear ||
                   !Leagues.Files.Contains(file) || Review7Now?.Stage==4 ||
                   Review7Now==null && Date>new DateTime(SeasonYear+1,3,1))
                    return Denied232("Приём документов завершён или изменился клуб.");
                var a=Accounts[t];
                if(kind=="economy" && !file.Economy)
                {
                    bool camp=a.CampYear!=SeasonYear;
                    var travel=Travel232(actor,1,false);
                    if(!travel.Ok)return Denied232(travel.Text);
                    var training=camp?Camp232(actor,0,false):null;
                    if(training!=null && !training.Ok)return Denied232(training.Text);
                    var prices=actor.Automatic?null:Strategy232(actor,2,false);
                    if(prices!=null && !prices.Ok)return Denied232(prices.Text);
                    return Plan232("Экономичный проезд"+(camp?", своя база":"")+
                        (actor.Automatic?".":", тариф «"+PricePlans[2]+"»."),()=>{
                        Travel232(actor,1,true);
                        if(camp)Camp232(actor,0,true);
                        if(!actor.Automatic)Strategy232(actor,2,true);
                        file.Economy=true;
                    });
                }
                if(kind=="reschedule" && a.Debt>0 && !Leagues.Files.Any(x=>x.Team==t && x.Rescheduled))
                {
                    if(Available14(t)<2*Million41)return Denied232("Недостаточно денег на комиссию.");
                    return Plan232("Основной платёж снижен до 2,5 млн ₽ на текущий и следующий сезоны. Проценты и весь долг сохранены.",()=>{
                        Post(t,new ClubEntry{Day=Day,Costs=2*Million41,Description="Перенос платежей по кредиту"});
                        file.Rescheduled=true; a.DebtMonths=(int)Math.Ceiling(a.Debt/2500000.0);
                    },-2*Million41);
                }
                if(kind=="rent" && !file.Rented)
                {
                    if(Available14(t)<45*Million41)return Denied232("Для аренды нужно 45 млн ₽.");
                    return Plan232("Запасная арена закреплена на следующий сезон.",()=>{
                        Post(t,new ClubEntry{Day=Day,Rent=45*Million41,Description="Запасная арена · "+SeasonName(SeasonYear+1)});
                        file.Rented=true;
                    },-45*Million41);
                }
                if(kind=="pay")
                {
                    // The license file is a snapshot. Wage debt is paid only through the payroll ledger.
                    long wages=World73 ? a.Unpaid73 : Math.Max(0,file.WageArrears);
                    long other=Math.Max(0,file.Overdue);
                    long cost=other+wages;
                    if(cost==0)return Denied232("Задолженность уже погашена.");
                    if(Money(t)<cost)return Denied232("Не хватает средств на погашение.");
                    return Plan232("Задолженность погашена.",()=>{
                        if(World73 && wages>0)PayDue73(t,false);
                        long remaining=World73 ? other : cost;
                        if(remaining>0)Post(t,new ClubEntry{Day=Day,Settlement=remaining,Description="Погашение подтверждённой просрочки"});
                        file.Overdue=0;file.WageArrears=World73?a.Unpaid73:0;
                    },-cost);
                }
                return Denied232("Решение уже использовано или не требуется.");
            },mandatory:kind=="pay");
        }
    }
}
