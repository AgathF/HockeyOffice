using System;
using System.Linq;

namespace HockeyOffice
{
    // ClubEntry, cash, postings and integer editor payloads keep their RC4 scale.
    // USD values in the CBA book are already whole dollars. Never convert these here.
    internal static class ClubMoney86
    {
        internal static string Unit(int team)=>Nhl82.Is(team)?"USD":"₽";
        internal static string Million(int team)=>"млн "+Unit(team);
        internal static decimal Scale(int team)=>Nhl82.Is(team)?10m:1m;
        internal static string Value(int team,long amount)=>
            (amount/Scale(team)).ToString(Nhl82.Is(team)?"N1":"N0");
        internal static string Cash(int team,long amount)=>Value(team,amount)+" "+Unit(team);
        internal static string M(int team,long amount)=>
            (amount/Scale(team)/1000000m).ToString("N2");
        internal static string Amount(int team,long amount)=>M(team,amount)+" "+Million(team);
        internal static string Plan(int team,double units)=>(units/(double)Scale(team)).ToString("N2");
    }

    public partial class Career
    {
        internal int PayrollYear86(int team)=>Nhl82.Is(team)?CapYear82:FinanceYear41;
        internal static DateTime PayrollStart86(int team,int year)=>Nhl82.Is(team)?
            (year==2026?Fixture.Start:new DateTime(year,7,1)):KhlRules41.Start(year);
        internal static DateTime PayrollEnd86(int team,int year)=>Nhl82.Is(team)?
            new DateTime(year+1,7,1):KhlRules41.End(year);
        internal static int PayrollDays86(int team,int year)=>
            (PayrollEnd86(team,year)-PayrollStart86(team,year)).Days;
        internal string BudgetDate86(int team)=>PayrollEnd86(team,PayrollYear86(team)).AddDays(-1).ToString("dd.MM.yyyy");

        internal string Funds86(int t)
        {
            long advance=AdvanceDeduction7(t);
            string money(long x)=>ClubMoney86.Amount(t,x);
            var sheet=Limits41(t,registered:true);
            return "Бюджет "+money(Money(t))+(Active65?" · базовые договоры на сезон ":" · бюджет учредителей на сезон ")+money(AnnualSupport(t)+advance)+
                (advance>0?" (включая аванс "+money(advance)+")":"")+
                "\r\nВыплаты игрокам по плану "+money(AnnualWages(t))+" · "+BudgetLabel73(t)+
                " при регистрации "+money(sheet.Cap)+" / "+money(Cap73(t,PayrollYear86(t))*Million41)+
                "\r\nСтройка и торговля меняют бюджет клуба. Зарплатный лимит от них не меняется.";
        }

        internal string SeasonPlan86(int t,Season62 h)
        {
            string m(double v)=>ClubMoney86.Plan(t,v);
            return SeasonName(h.Year)+" · "+ClubMoney86.Million(t)+" · выплаты "+m(h.Payroll)+
                " · в лимите "+m(h.Cap)+" / "+m(h.Ceiling)+(h.Floor>0?" · пол "+m(h.Floor):"")+
                " · истекает договоров "+h.Expiring+" · кандидатов из резерва "+h.Graduates+
                "\r\nОценка затрат на замены "+m(h.Replacements)+" · прогноз остатка бюджета "+m(h.FreeCash)+
                " · обслуживание долга "+m(h.DebtService);
        }

        internal string AcademyLabel86(int t)
        {
            if(Nhl82.Is(t))return "Резерв НХЛ до 23 лет · "+Reserve82.Count(p=>p.Team==t && !p.Retired && p.AgeIn(SeasonYear)<23)+
                " игроков. Доплата улучшает занятия. Новые объекты учитываются при смене сезона.";
            if(Lower7(t))return "Свои игроки ВХЛ до 23 лет · "+
                Players.Count(p=>p.Team==t && !p.Retired && p.AgeIn(SeasonYear)<23)+". Важны сыгранные минуты.";
            return "МХЛ · "+Youth41.Count(p=>p.Team==t)+" игроков";
        }

        internal string ProjectEffect86(int t,int k)
        {
            if(k==4)return "Больше заказов еды и напитков. Персонал стоит "+ClubMoney86.Cash(t,45000)+" за матч сверх содержания.";
            if(k==Plan63.School && Nhl82.Is(t))return "Улучшает занятия резервистов младше 23 лет после ежегодной оценки программы.";
            if(k==Plan63.School && Lower7(t))return "Улучшает развитие своих игроков младше 23 лет при наличии игрового времени.";
            return Plan63.All[k].Effect;
        }
    }
}
