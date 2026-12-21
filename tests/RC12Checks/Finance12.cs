using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        // Advance can post today's trips before moving to tomorrow. Keep an
        // append cursor per office, independent of the transaction's value date.
        static readonly int[] seen13=new int[84];
        static readonly long[] balance13=new long[84];
        static void ResumeJournal13()
        {
            foreach(int t in c.Offices7)
            {
                seen13[t]=c.Accounts[t].Journal.Count;
                balance13[t]=c.Money(t);
            }
        }
        static void Cash()
        {
            var legs=new List<Tuple<int,Bill65>>();
            var ids=new HashSet<string>();
            foreach(int t in c.Offices7.OrderBy(t=>t))
            {
                var a=c.Accounts[t];var b=c.Finance65[t];var shop=a.Retail6;
                var profile=Terms65.All[t];
                int scale=Nhl82.Is(t)?10:1;
                Check(profile.Currency==(scale==10?"USD":"RUB") && ClubMoney86.Scale(t)==scale &&
                    profile.Id==b.Club && b.Key==Registry7.Keys[t],"Units or office "+t);
                // Journals are append-only. Check all history in Validate65 at each checkpoint.
                int i=seen13[t];
                Check(i<=a.Journal.Count,"Journal truncated "+t);
                long opening=c.Day==0?b.Opening:balance13[t];
                long income=0,expense=0,loan=0,principal=0,aid=0,due=0,paid=0,stock=0,merch=0,partner=0,net=0;
                long min=0,relative=0;
                for(;i<a.Journal.Count;i++)
                {
                    var e=a.Journal[i];var r=e.Trace65;
                    Check(r!=null && r.Currency==profile.Currency && r.Value==e.Net && r.Paid==e.Net &&
                        ids.Add(r.Id) && r.LastPayment==e.Day && e.Day<=c.Day &&
                        e.Day>=Math.Max(0,c.Day-1),"Posting "+t);
                    if(e.Day<c.Day)Row("offset13",c.Day,t,e.Day,e.Net,r.Id,r.Year);
                    // Gross sides of compound operations (gate income and expenses may coexist).
                    long credit=e.Founder+e.Region+e.League+e.Events+e.Passes+e.Tickets+e.Food+e.Drinks+
                        e.Merch+e.Parking+e.Partners+Math.Max(0,e.Other)-e.Rescue73;
                    long debit=e.Operations+e.Rent+e.Settlement+e.StaffCost+e.Lodging+e.Camp+e.Interest+e.Bonus+
                        e.Insurance+e.Costs+e.Salary+e.Travel+e.Investment-Math.Min(0,e.Other);
                    Check(credit-debit+e.Rescue73+e.DebtFlow==e.Net,"Category sum "+t);
                    income+=credit;expense+=debit;net+=e.Net;
                    loan+=Math.Max(0,e.DebtFlow);principal-=Math.Min(0,e.DebtFlow);
                    due+=e.Due73;paid+=e.Salary;aid+=e.Rescue73;
                    partner+=e.Partners;stock+=e.Detail6?.StockPaid??0;merch+=e.Merch;
                    relative+=e.Net;min=Math.Min(min,relative);
                    if(r.Source=="farm" || r.Source=="rent" || r.Source=="share")
                        legs.Add(Tuple.Create(t,r));
                    if(r.Source=="charge" || r.Source=="pay" || r.Source=="ad" || r.Source=="owner" ||
                       r.Source=="region" || r.Source=="national" || r.Source=="local" || r.Source=="other")
                        Row("payment",c.Day,t,r.Id,r.Source,r.Contract,r.Due,e.Net,e.Due73,e.Salary);
                }
                long cash=c.Money(t);
                Check(opening+net==cash,"Unreconciled cash "+t);
                seen13[t]=a.Journal.Count;
                balance13[t]=cash;
                Check(a.Accrued73==a.Accrued+a.Unpaid73+a.Paid73 &&
                    a.Unpaid73==-b.Bills.Where(p=>p.Source=="pay").Sum(p=>p.Remaining),"Wage balance "+t);
                Check(!b.Bills.Any(p=>p.Source!="pay" && p.Due<=c.Day && p.Remaining!=0),"Unsettled bill "+t);
                long payable=b.Bills.Where(x=>x.Due==c.Day && x.Source!="pay" && x.Value<0).Sum(x=>-x.Value);
                var wages=b.Bills.Where(x=>x.Source=="pay" && x.Due==c.Day).ToArray();
                Check(wages.Length<=1 && wages.Sum(x=>-x.Value)==due,"Maturity "+t);
                Row("cash",c.Day,t,profile.Id,profile.Currency,scale,b.Opening,cash,a.Debt,a.Unpaid73,a.Accrued,
                    a.Accrued73,a.Paid73,income,expense,loan,principal,aid,due,paid,payable,net,cash-net+min,
                    a.Ticket,shop.Deals.Count(d=>d.Covers(c.SeasonYear)),partner,stock,merch,b.Drawn,b.Year,
                    a.Journal.Count,shop.DelegateDeals,shop.AutoStock,shop.DelegatePrices,b.Loans);
            }
            foreach(var pair in legs.GroupBy(p=>p.Item2.Contract+"/"+p.Item2.Due))
            {
                var a=pair.First();var b=pair.Last();
                if(a.Item2.Value>0){var q=a;a=b;b=q;}
                Check(pair.Count()==2 && a.Item1!=b.Item1 && a.Item2.Value==-b.Item2.Value &&
                    a.Item2.Currency==b.Item2.Currency && a.Item2.From==Terms65.All[a.Item1].Id &&
                    b.Item2.To==Terms65.All[b.Item1].Id && a.Item2.From==b.Item2.From && a.Item2.To==b.Item2.To,
                    "Unmatched cash legs "+pair.Key);
                Row("pair",c.Day,pair.Key,a.Item2.Source,a.Item1,b.Item1,a.Item2.Value,b.Item2.Value);
            }
        }
        static void Payroll(Career game)
        {
            var keys=new HashSet<string>();
            foreach(var x in game.SeasonPay41)
                Check(keys.Add(x.Team+"/"+x.Player) && x.LastDay<=game.Day,"Repeated pay line "+x.Team);
            Check(!game.SeasonPay41.Where(x=>x.LastDay==game.Day).GroupBy(x=>x.Player).Any(x=>x.Count()>1),
                "More than one payer for a player on one day");
            foreach(int t in game.Offices7)
            {
                var a=game.Accounts[t];
                Check(a.Journal.Sum(x=>x.DebtFlow)==a.Debt && a.Journal.Sum(x=>x.Salary)==a.Paid73 &&
                    a.Journal.Sum(x=>x.Due73)==a.Paid73+a.Unpaid73 &&
                    a.Journal.Sum(x=>x.Rescue73)==game.Finance65[t].History.Sum(y=>y.Drawn)+game.Finance65[t].Drawn,
                    "Lifetime ledger "+t);
                if(Nhl82.Is(t))Check(game.AnnualCash82(t)==game.Usd12(t)*10,"USD x10 "+t);
            }
        }
        static void Observe(bool opening)
        {
            Cash();
            if(opening)Row("opening",c.Day,c.BargainingSeed,c.Club,c.SeasonYear,c.Dynamic7,c.DelegateDepth,c.AutoDraft84,
                c.SkillsVersion341,c.SkillsHash341,Field(c,"OpeningHash11"),Field(c,"DataStamp11"),c.Finance65[c.Club].Version);
            Sport(opening);
        }
    }

    public partial class Career
    {
        internal long Usd12(int team)=>Count82(team,CapYear82).Cash;
    }
}
