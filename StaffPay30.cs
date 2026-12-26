using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Quote and store millions as decimals. Only integer currency amounts enter the ledger.
    internal static class StaffPay30
    {
        internal static long Cash(decimal millions)=>checked((long)(millions*1000000m));
        internal static decimal Up(decimal amount,bool whole=false)=>
            whole?Math.Ceiling(amount):Math.Ceiling(amount*10m)/10m;
        internal static bool Grid(decimal amount,int team)=>amount>=0 && amount<=10000 &&
            amount%(Nhl82.Is(team)?1m:.1m)==0;
        internal static int Digit(decimal amount)=>(int)(amount%1m*10);
        internal static string Text(decimal amount)=>amount.ToString("0.#");

        internal static decimal Band(int grade,decimal low,decimal high)
        {
            int steps=Math.Max(0,Math.Min(20,grade-65));
            return Up(low+(high-low)*steps/20);
        }
    }

    public partial class StaffCandidate
    {
        // Price is also used as an integer scouting input. Keep the exact rate
        // of a promoted coach separately without changing the shared pool.
        [XmlAttribute,DefaultValue(0)] public int PromotionDigit30;
        internal void PromotedRate30(decimal amount)
        {
            Price=(int)amount;
            PromotionDigit30=StaffPay30.Digit(amount);
        }
    }

    public partial class Career
    {
        bool Novice30(StaffCandidate p)=>p.FromId!=null &&
            (StaffRecords.FirstOrDefault(r=>r.Name==p.Name)?.Years??0)<2;

        // Only domestic candidates willing to work at this level use the VHL scale.
        // Transfer fees, the NHL and the demands of established foreign coaches keep their rules.
        decimal Rate30(int t,StaffCandidate p,StaffContract source)
        {
            decimal basis=Math.Max(1,p.Price)+p.PromotionDigit30/10m;
            if(Nhl82.Is(t))return Math.Max(1,source==null && p.Origin!=null?RequestedStaffSalary(p):p.Price);
            if(source==null && p.Origin!=null && MovePremium(p)>0)
                return StaffPay30.Up(basis*(100+MovePremium(p))/100m);
            if(!World73 || !Lower7(t) || p.Role==5 || source!=null && !Lower7(source.Club) ||
                p.Origin=="НХЛ" || p.Native>=0 && !Lower7(p.Native) && p.FromId==null && p.Origin!="МХЛ")
                return basis;
            int grade=Grade(p);
            if(p.Role==0)return Math.Max(4m,Math.Min(basis,StaffPay30.Band(grade,4m,16m)));
            if(Novice30(p))return StaffPay30.Band(grade,.8m,2m);
            var rate=p.Role==3?StaffPay30.Band(grade,1m,5m):StaffPay30.Band(grade,1.2m,6m);
            return Math.Min(basis,rate);
        }

        internal bool TwoRates30(StaffContract d)=>d.Until-Day>365 && d.FirstSalary30>0;
        internal decimal BaseStaff30(StaffContract d)
        {
            if(TwoRates30(d))return d.FirstSalary30;
            if(d.Salary>0)return d.Salary;
            var p=NamedStaff41(d.Name);
            return p==null?0:Rate30(d.Club,p,d);
        }

        // Weighted salary-days before applying the severance or promotion
        // factor. Round once, after both parts of the contract are included.
        decimal RemainingStaff30(StaffContract d)
        {
            int days=Math.Max(0,d.Until-Day);
            return TwoRates30(d)?d.FirstSalary30*(days-365)+d.Salary*365:BaseStaff30(d)*days;
        }

        // Schools have no separate cash ledger. Earmark part of the existing
        // school programme. At placement the closing year's investment is
        // still available, before AcademyYear41 resets it for the new intake.
        internal int SchoolLimit30(int t)
        {
            if(t<0 || t>=SchoolSpent41.Length)return 50;
            int schools=JuniorData41.Clubs.Values.Count(row=>int.Parse(row[2])==t);
            return 50+Math.Min(45,SchoolSpent41[t]*15/(10*Math.Max(1,schools)));
        }

        internal int SchoolRate30(StaffCandidate p,int post)
        {
            int grade=Grade(p);
            decimal rate=post==0?StaffPay30.Band(grade,1.5m,5m):
                post==2 || Novice30(p)?StaffPay30.Band(grade,.5m,1m):
                p.Role==3?StaffPay30.Band(grade,.6m,2m):StaffPay30.Band(grade,.7m,2.5m);
            return (int)(rate*10);
        }

        // A named MHL head in the outside market already has a job. Resolve
        // it from its actual employer, without a second candidate or contract.
        internal Dictionary<int,Job9> SchoolHeads30()
        {
            var result=new Dictionary<int,Job9>();
            if(!World73)return result;
            foreach(var p in PeopleMarket.Where(p=>p.Role==0 && p.Origin=="МХЛ" &&
                MarketOrigin(p)=="МХЛ" && !Pensioned19(p.Name)))
            {
                var row=JuniorData41.Clubs.FirstOrDefault(x=>x.Value[1]==p.Employer || x.Value[1]=="МХК "+p.Employer);
                if(row.Value==null || result.ContainsKey(row.Key) || StaffDeals.Any(d=>d.Name==p.Name) ||
                    Jobs9.Any(j=>j.School==row.Key && j.End<0 && j.Post==0))continue;
                int limit=Schools9.FirstOrDefault(x=>x.School==row.Key)?.StaffLimit30??0;
                result.Add(row.Key,new Job9{Name=p.Name,Slot=int.Parse(row.Value[2]),School=row.Key,
                    Year=SeasonYear,Club=row.Value[1],League="МХЛ",Title="Главный тренер",
                    SchoolPay30=SchoolRate30(p,0),SchoolLimit30=limit>0?limit:50});
            }
            return result;
        }

        internal IEnumerable<Job9> SchoolPayroll30()=>SchoolHeads30().Values.Concat(
            Jobs9.Where(j=>j.School>0 && j.SchoolPay30>0 && j.Year==SeasonYear && j.End<0));

        // The archive uses the old integer fields until the first new value
        // needs a newer reader. A legacy trial retains its prepaid advance.
        internal bool StaffArchive30()=>StaffDeals.Any(d=>d.Salary%1!=0 || d.FirstSalary30>0) || StaffBids23.Any(b=>b.Salary%1!=0) ||
            Offices62.Any(o=>o.Board17?.Interim?.Fine30==true || (o.Board17?.Vacancy18?.Need??0)%1!=0) ||
            Schools9.Any(s=>s.StaffLimit30>0) || Jobs9.Any(j=>j.SchoolPay30!=0) || Graduates.Concat(Promoted18).Any(p=>p.PromotionDigit30!=0);

        internal void ValidateStaff30()
        {
            if(StaffDeals.Any(d=>!StaffPay30.Grid(d.Salary,d.Club) || d.Salary>StaffMax232 ||
                    d.Salary>0 && d.Salary<.8m || d.FirstSalary30!=0 && (d.FirstSalary30<.8m || d.Salary==0 ||
                        !StaffPay30.Grid(d.FirstSalary30,d.Club) || d.FirstSalary30>StaffMax232 || Nhl82.Is(d.Club))) ||
                StaffBids23.Any(b=>!StaffPay30.Grid(b.Salary,b.Team) || b.Salary<.8m || b.Salary>StaffMax232) ||
                Graduates.Concat(Promoted18).Any(p=>p.PromotionDigit30<0 || p.PromotionDigit30>9) ||
                Schools9.Any(s=>s.StaffLimit30!=0 && (s.StaffLimit30<50 || s.StaffLimit30>95)) ||
                Jobs9.Any(j=>j.SchoolPay30<0 || j.SchoolPay30>50 || j.SchoolPay30>0 && (j.School<=0 || j.SchoolPay30<5 || j.SchoolLimit30<50 || j.SchoolLimit30>95)) ||
                Jobs9.Where(j=>j.SchoolPay30>0).GroupBy(j=>new{j.School,j.Year}).Any(g=>
                    g.Any(j=>j.SchoolLimit30!=g.First().SchoolLimit30) || g.Sum(j=>j.SchoolPay30)>g.First().SchoolLimit30) ||
                Offices62.Any(o=>!StaffPay30.Grid(o.Board17?.Vacancy18?.Need??0,o.Team) ||
                    !StaffPay30.Grid(o.Board17?.Vacancy18?.Trigger35??0,o.Team) ||
                    !StaffPay30.Grid(o.Board17?.Interim?.Advance??0,o.Team)))
                throw new InvalidDataException("Проверьте суммы договоров штаба в сохранении.");
        }
    }
}
