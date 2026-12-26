using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Rate is -1 for a fixed amount, otherwise hundredths of one percent.
    // The base is the manager's original input. Never substitute a live forecast.
    public sealed class Plan21
    {
        [XmlAttribute] public int Key,Category,Rate=-1,Revision;
        [XmlAttribute] public long Basis;
        internal long Amount => Rate<0?Basis:(long)Math.Round(Basis*Rate/10000m,MidpointRounding.AwayFromZero);
    }

    internal sealed class Month21
    {
        internal static readonly string[] Names={
            "Закупка на склад","Доставка магазина","Поездки","Проживание","Сборы","Оклады игроков",
            "Страхование и премии","Штаб","Содержание клуба","Арена и оператор","Матчи и коммерция",
            "Вложения","Проценты","Погашение кредитов","Возврат в фонд","Прочие выплаты"
        };
        internal readonly long[] Paid=new long[Names.Length];
        internal readonly Summary6 All=new Summary6();
        internal readonly DateTime Start;
        internal Month21(DateTime date) { Start=date; }
        internal void Add(ClubEntry e)
        {
            All.Add(e);
            checked
            {
                long purchase=e.Detail6?.StockPaid??0, handling=e.Detail6?.Handling??0;
                Paid[0]+=purchase;
                Paid[1]+=handling;
                Paid[2]+=e.Travel;
                Paid[3]+=e.Lodging;
                Paid[4]+=e.Camp;
                Paid[5]+=e.Salary;
                Paid[6]+=e.Bonus+e.Insurance;
                Paid[7]+=e.StaffCost;
                Paid[8]+=e.Operations;
                Paid[9]+=e.Rent+e.Settlement;
                Paid[10]+=e.Costs-purchase-handling;
                Paid[11]+=e.Investment;
                Paid[12]+=e.Interest;
                Paid[13]-=Math.Min(0,e.DebtFlow);
                Paid[14]-=Math.Min(0,e.FundFlow16);
                Paid[15]-=Math.Min(0,e.Other);
            }
        }
        internal long Sales => All.Rows[5].Revenue+All.Rows[6].Revenue;
    }

    public partial class Career
    {
        internal Month21[] Months21(int t)
        {
            var a=Accounts[t];
            var first=First21(Date).AddYears(-1);
            var open=Fixture.Start.AddDays(Math.Max(0,a.Opened));
            var months=new Month21[13]; // One preceding month for the oldest comparison.
            for(int i=0;i<months.Length;i++)
                if(first.AddMonths(i+1)>open)months[i]=new Month21(first.AddMonths(i));
            int from=(first-Fixture.Start).Days;
            foreach(var e in a.Journal)
            {
                if(e.Day<from || e.Day>Day)continue;
                var d=Fixture.Start.AddDays(e.Day);
                months[12*(d.Year-first.Year)+d.Month-first.Month]?.Add(e);
            }
            return months;
        }

        internal void ValidateSpending21()
        {
            if(Accounts==null)return;
            int first=Key21(First21(Date).AddMonths(-11));
            foreach(var a in Accounts)
            {
                if(a==null)continue;
                var seen=new HashSet<int>();
                foreach(var p in a.Spending21)
                    if(p.Key<first || p.Key>Key21(Date) || p.Key%100<1 || p.Key%100>12 ||
                       p.Category<0 || p.Category>=Month21.Names.Length ||
                       p.Rate< -1 || p.Rate>10000 || p.Basis<0 || p.Basis>1000000000000L ||
                       p.Revision<1 || !seen.Add(p.Key*100+p.Category))
                        throw new InvalidDataException("Проверьте месячный план расходов.");
            }
        }

        internal ClubResult232 SetPlan21(ClubActor232 actor,int key,int index,int revision,int[] v,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(actor.Automatic || key!=Key21(Date) || index<0 || index>=Month21.Names.Length ||
                    v==null || v.Length!=6 || v[0]<0 || v[0]>1 || v[1]<0 || v[1]>1000000 || v[2]<0 ||
                    v[2]>999999 || v[3]<0 || v[3]>10000 || v[4]!=0 || v[5]!=0)
                    return Denied232("Проверьте месяц, сумму и долю.");
                var plans=Accounts[t].Spending21;
                var previous=plans.SingleOrDefault(x=>x.Key==key && x.Category==index);
                if((previous?.Revision??0)!=revision || revision==int.MaxValue)
                    return Denied232("План уже изменён. Обновите раздел.");
                var plan=new Plan21 { Category=index,Key=key,Revision=revision+1,
                    Basis=v[1]*1000000L+v[2],Rate=v[0]==0?-1:v[3] };
                if(plan.Basis>1000000000000L)return Denied232("Слишком большая сумма.");
                return Plan232("План на "+Date.ToString("MM.yyyy")+" · "+Month21.Names[index]+
                    " · "+ClubMoney86.Cash(t,plan.Amount)+".",()=>{
                        if(previous!=null)plans.Remove(previous);
                        plans.Add(plan);
                    });
            });
        }
    }

    internal sealed partial class ClubBoard23
    {
        static string Percent21(long n,long d,bool signed=false) => d<=0?"—":
            (100m*n/d).ToString(signed?"+0.##;-0.##;0":"0.##")+"%";
        static string Used21(long paid,long plan) => plan==0 && paid>0?"Вне плана":Percent21(paid,plan);
        string Signed21(long x) => (x>0?"+":"")+ClubMoney86.Value(t,x);

        void Monthly21()
        {
            var months=c.Months21(t);
            var current=months[12];
            var lines=a.Spending21.ToDictionary(p=>p.Key*100+p.Category);
            Title("Выплаты за "+current.Start.ToString("MM.yyyy")+" по "+c.Date.ToString("dd.MM")+" · "+
                Cash86(current.All.Out)+"   ·   выберите статью текущего месяца для изменения плана",
                "Статья|Месяц|План, "+ClubMoney86.Unit(t)+"|Факт|Факт − план|Исполнено|Отклонение|Доля трат|К прошлому");
            for(int k=0;k<Month21.Names.Length;k++)
            {
                int index=k,covered=0,available=0;
                long known=0,planned=0,unknown=0,total=0;
                string name=Month21.Names[k];
                for(int i=12;i>=1;i--)
                {
                    var m=months[i];
                    if(m==null)continue;
                    available++;
                    int key=Career.Key21(m.Start);
                    lines.TryGetValue(key*100+k,out var p);
                    long value=m.Paid[k], goal=p?.Amount??0;
                    total+=m.All.Out;
                    if(p==null)unknown+=value;
                    else { covered++; known+=value; planned+=goal; }
                    var prev=months[i-1];
                    string change=prev==null?"—":prev.Paid[k]==0 && value>0?"С нуля":
                        Percent21(value-prev.Paid[k],prev.Paid[k],true);
                    string date=m.Start.ToString("MM.yyyy");
                    bool partial=i==12 && c.Date.Day<DateTime.DaysInMonth(c.Date.Year,c.Date.Month);
                    var row=Row(Join(name+" · "+date+(partial?" · неполный месяц по "+c.Date.ToString("dd.MM"):"")+
                        " · все выплаты клуба "+Cash86(m.All.Out),
                        p==null?"План не задан":p.Rate<0?"Утверждена сумма "+Cash86(goal):
                        "Утверждено "+(p.Rate/100m).ToString("0.##")+"% от "+Cash86(p.Basis)+" = "+Cash86(goal),
                        "Плюс к плану означает перерасход. Доля трат рассчитана от всех выплат клуба.",
                        prev==null?"Нет предыдущего месяца": "К "+prev.Start.ToString("MM.yyyy")+" ("+Cash86(prev.Paid[k])+
                            ") · "+Signed21(value-prev.Paid[k])+" "+ClubMoney86.Unit(t)+" · "+change,
                        k>1?"":"Продажи мерча "+Cash86(m.Sales)+" · закупки "+Cash86(m.Paid[0])+" · доставка "+
                            Cash86(m.Paid[1])+" · денежный поток "+Cash86(m.Sales-m.Paid[0]-m.Paid[1]),
                        i==12?"План служит ориентиром. При выборе доли введите базу и сотые доли процента. 1250 означает 12,5%.":""),
                        name,date+(partial?" *":""),p==null?"План не задан":ClubMoney86.Value(t,goal),
                        ClubMoney86.Value(t,value),p==null?"—":Signed21(value-goal),p==null?"—":Used21(value,goal),
                        p==null?"—":Percent21(value-goal,goal,true),Percent21(value,m.All.Out),change);
                    if(i==12)
                    {
                        long basis=p?.Basis??0;
                        int revision=p?.Revision??0;
                        Offer(row,key+"-"+k+"-"+revision,"Сохранить план",
                            (v,apply)=>c.SetPlan21(actor,key,index,revision,v,apply),
                            Choice("Способ",p?.Rate>=0?1:0,"Сумма","Доля от указанной базы"),
                            Num("Сумма или база, млн ₽",(int)(basis/1000000),0,1000000),
                            Num("Остаток, ₽",(int)(basis%1000000),0,999999),
                            Num("Доля × 100",p?.Rate>=0?p.Rate:10000,0,10000));
                    }
                }
                Row(Join("План задан за "+covered+" из "+available+" мес. Факт по этим месяцам "+Cash86(known)+
                    ", без плана "+Cash86(unknown)+".",
                    "Отклонение и исполнение учитывают только месяцы с планом. Факт и доля включают все месяцы."),
                    name,"Итого "+covered+"/"+available,covered==0?"—":ClubMoney86.Value(t,planned),
                    ClubMoney86.Value(t,known+unknown),covered==0?"—":Signed21(known-planned),
                    covered==0?"—":Used21(known,planned),Percent21(known-planned,planned,true),Percent21(known+unknown,total),"—");
            }
        }
    }
}
