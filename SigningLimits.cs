namespace HockeyOffice
{
    public partial class Career
    {
        // All comparisons use ledger units. The NHL ledger stores ten units per USD.
        static string SigningMoney(int t,long amount)
        {
            decimal millions=amount/ClubMoney86.Scale(t)/Million41;
            if(amount!=0 && System.Math.Abs(millions)<.01m)return ClubMoney86.Cash(t,amount);
            return millions.ToString("0.##")+" "+ClubMoney86.Million(t);
        }

        static string WageLimit(int t,int requested)
        {
            return "Агент просит "+SigningMoney(t,requested*Million41)+" за сезон. Максимальный оклад — "+
                SigningMoney(t,Pay29.MaxWage*Million41)+". Превышение — "+
                SigningMoney(t,(requested-Pay29.MaxWage)*Million41)+".";
        }

        static string OverLimit(int t,string label,long limit,long after)
        {
            return label+" — "+SigningMoney(t,limit)+". После сделки — "+SigningMoney(t,after)+
                ". Превышение — "+SigningMoney(t,after-limit)+".";
        }

        string PayrollLimit(int t,int year,long limit,long after,bool registration=false)
        {
            string label=BudgetLabel73(t)+" на сезон "+SeasonName(year);
            if(registration && !Lower7(t))
                return "При заявке не хватит "+SigningMoney(t,after-limit)+" под потолком. "+
                    label+" — "+SigningMoney(t,limit)+", с договором — "+SigningMoney(t,after)+".";
            return OverLimit(t,label+(registration?" при заявке":""),limit,after);
        }

        string PaymentShortage(int t,string purpose,long cost)
        {
            long available=Available14(t);
            string why=Active65 && Accounts[t].Unpaid73>0?" Сначала погасите долг по зарплате.":
                Reserved14(t)>0?" Для фарм-клуба зарезервировано "+SigningMoney(t,Reserved14(t))+".":"";
            // Rounded millions can make both figures look identical for a small shortfall.
            string value(long amount)=>cost-available<10000*ClubMoney86.Scale(t)
                ?ClubMoney86.Cash(t,amount):SigningMoney(t,amount);
            return "На "+purpose+" нужно "+value(cost)+". Доступно "+value(available)+
                ". Не хватает "+SigningMoney(t,cost-available)+"."+why;
        }

        string StaffBreakdown(int t,decimal salary,int fee,decimal exit)
        {
            return "Оклад за год "+SigningMoney(t,StaffPay30.Cash(salary))+
                ", выкуп "+SigningMoney(t,fee*Million41)+", компенсация за замену "+
                SigningMoney(t,StaffPay30.Cash(exit))+".";
        }
    }
}
