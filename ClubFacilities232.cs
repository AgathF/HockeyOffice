using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal static readonly string[] MedicalPlans232={"Штатный","Расширенный (+1,5 млн ₽)","Клиника (+3 млн ₽)"};

        internal ClubResult232 Lease232(ClubActor232 actor,int option,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(!CanLease(t) || option<0 || option>=LeasePlans.Length)
                    return Denied232("Проверьте срок и условия аренды.");
                return Plan232("Условия закреплены до конца сезона.",()=>{
                    Accounts[t].Lease=option; Accounts[t].LeaseSeason=SeasonYear;
                },until:August(SeasonYear+1)-1,cost:MatchRent(t,option));
            });
        }

        internal ClubResult232 Concert232(ClubActor232 actor,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(!EventAllowed(t))return Denied232("В ближайшие даты арена недоступна.");
                var building=Building(t);
                var entry=new ClubEntry { Day=Day,Description="Концерт • доля организатора",
                    Events=(long)(Capacity(t)*(Rights63(t)==0?390:265)*building.Condition/100.0),
                    Costs=800000+Capacity(t)*52 };
                return Plan232("Концерт · результат "+ClubMoney86.Cash(t,entry.Net)+".",()=>{
                    Accounts[t].EventMonth=DayMonth();
                    Post(t,entry);
                    building.Condition=Math.Max(30,building.Condition-.95);
                    SiteChanged63(VenueOwner(t));
                },entry.Net,cost:entry.Costs);
            });
        }

        internal ClubResult232 Project232(ClubActor232 actor,int type,bool apply)
        {
            return Decide232(actor,apply,t=>{
                string issue=ProjectLimit(t,type);
                if(issue!="")return Denied232(issue);
                var a=Accounts[t]; var f=a.Site63;
                long price=ProjectPrice(t,type)*Million41, advance=Advance63(t,type);
                int end=Day+ProjectDays(t,type),closed=Closed63(t,type);
                return Plan232(Projects[type]+" · первый платёж "+ClubMoney86.Cash(t,advance)+
                    ". Ввод "+DateOf(end)+".",()=>{
                    f.Price=price; f.Paid=advance; f.PaidStages=1;
                    f.Start=f.LastOrder=Day; f.Closed=closed;
                    a.Work=type; a.Completion=end;
                    Post(t,new ClubEntry {Day=Day,Description=Projects[type]+(advance<price?" · аванс":""),Investment=advance});
                    SiteChanged63(t);
                },-advance,end,price);
            });
        }

        internal ClubResult232 Medicine232(ClubActor232 actor,int plan,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var a=Accounts[t];
                if(plan<0 || plan>=MedicalPlans232.Length)return Denied232("Неизвестный уровень медслужбы.");
                if(Day<a.MedicalUntil)return Denied232("Договор действует до "+DateOf(a.MedicalUntil)+".");
                if(plan==a.Medics)return Denied232("Уже действует этот план.");
                return Plan232("Медслужба · "+MedicalPlans232[plan]+" до "+DateOf(Day+90),
                    ()=>{a.Medics=plan; a.MedicalUntil=Day+90;},until:Day+90,cost:plan*1500000L);
            });
        }

        internal ClubResult232 Academy232(ClubActor232 actor,int amount,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(!SchoolLevels41.Contains(amount) || amount<=SchoolSpent41[t])
                    return Denied232("Выберите более высокий уровень. Вложения действуют до конца сезона.");
                int delta=amount-SchoolSpent41[t];
                long cost=delta*Million41;
                if(Active65 && !Managed(t) && (Accounts[t].Unpaid73>0 || !Nhl82.Is(t) && (FieldFor7()==null || Calendar18(t).Free<cost)))return Denied232("Сначала обеспечьте обязательные платежи.");
                if(Available14(t)<cost)return Denied232("Не хватает средств. Для перехода нужны ещё "+delta+" млн ₽.");
                return Plan232("Подготовка · доплата "+ClubMoney86.Amount(t,cost)+" до 31 июля "+(SeasonYear+1)+".",()=>{
                    Post(t,new ClubEntry {Day=Day,Investment=cost,Description="Академия · развитие игроков, сезон "+SeasonName(SeasonYear)});
                    SchoolSpent41[t]=amount;
                },-cost,August(SeasonYear+1)-1);
            });
        }
    }
}
