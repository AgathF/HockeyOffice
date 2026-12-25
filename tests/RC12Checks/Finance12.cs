using static Acceptance17.Read17;
using static HockeyOffice.Windows17;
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
            foreach(int t in c.Offices())
            {
                seen13[t]=c.Accounts[t].Journal.Count;
                balance13[t]=c.Money(t);
            }
        }
        static void Cash()
        {
            var legs=new List<Tuple<int,Bill65>>();
            var ids=new HashSet<string>();
            foreach(int t in c.Offices().OrderBy(t=>t))
            {
                var a=c.Accounts[t];var b=c.Finance65[t];var shop=a.Retail6;
                var profile=Profiles[t];
                int scale=IsNorth(t)?10:1;
                Check(profile.Currency==(scale==10?"USD":"RUB") && Scale(t)==scale &&
                    profile.Id==b.Club && b.Key==((int[])Get(GameType("Registry7"),"Keys"))[t],"Units or office "+t);
                // Journals are append-only. Check all history in Validate65 at each checkpoint.
                int i=seen13[t];
                Check(i<=a.Journal.Count,"Journal truncated "+t);
                long opening=c.Day==0?b.Opening:balance13[t];
                long income=0,expense=0,loan=0,principal=0,aid=0,due=0,paid=0,stock=0,merch=0,partner=0,net=0;
                long min=0,relative=0,fund=0,investment=0,staff=0,travel=0,priorPay=0;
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
                    Check(credit-debit+e.Rescue73+e.DebtFlow+e.FundFlow16==e.Net,"Category sum "+t);
                    if(e.Day<c.Day)
                        Row("audit14",c.Day,"prior",t,e.Day,r.Id,credit,debit,e.Rescue73,e.DebtFlow,e.Due73,e.Salary);
                    fund+=e.FundFlow16;investment+=e.Investment;staff+=e.StaffCost;travel+=e.Travel+e.Lodging+e.Camp;
                    if(e.Salary>0 && r.Due<e.Day)priorPay+=e.Salary;
                    if(e.FundFlow16!=0 || e.League!=0 || e.Due73>0 || e.Salary>0 || e.StaffCost>0 || e.Investment!=0 ||
                       e.Settlement!=0 || e.Trace65.Source=="solidarity15")
                        Audit17("flow",t,e.Day,r.Due,e.Due73,e.Salary,e.FundFlow16,e.League,e.StaffCost,e.Settlement,
                            e.Investment,r.Held16,r.WageFund16,r.Source);
                    income+=credit;expense+=debit;net+=e.Net;
                    loan+=Math.Max(0,e.DebtFlow);principal-=Math.Min(0,e.DebtFlow);
                    due+=e.Due73;paid+=e.Salary;aid+=e.Rescue73;
                    partner+=e.Partners;stock+=e.Detail6?.StockPaid??0;merch+=e.Merch;
                    relative+=e.Net;min=Math.Min(min,relative);
                    if(r.Source=="farm" || r.Source=="farmAid" || r.Source=="rent" || r.Source=="share" || r.Source=="solidarity15")
                        legs.Add(Tuple.Create(t,r));
                    if(e.Other!=0 || e.Rescue73!=0 || e.League!=0 || e.Founder!=0 || e.Region!=0)
                        Row("audit14",c.Day,"entry",t,e.Day,r.Id,r.Source,e.Other,e.Rescue73,e.League,e.Founder,e.Region);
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
                Check(!b.Bills.Any(p=>p.Source!="pay" && p.Source!="farm" && p.Due<=c.Day && p.Remaining!=0),"Unsettled bill "+t);
                var open=b.Bills.Where(p=>p.Source=="farm" && p.Due<=c.Day && p.Remaining!=0).ToArray();
                if(open.Length>0 || b.LastAsk14>=0 || c.Date.Day==1 || c.Date.AddDays(1).Day==1)
                    Row("audit14",c.Day,"book",t,c.Parent14(t),b.LastAsk14,b.Request14?.Amount,Get(b,"Income"),
                        open.Sum(x=>Math.Max(0,x.Remaining)),open.Sum(x=>Math.Max(0,-x.Remaining)),c.Reserved14(t),
                        b.Limit,b.Bad,a.Trust,Get(b,"Affiliate"),b.Year,b.DelegateFarm14);
                if(c.Day==August(c.SeasonYear) || c.Day+1==August(c.SeasonYear+1))
                    foreach(var x in b.Bills.Where(p=>p.Source=="farm" || p.Source=="farmAid"))
                        Row("audit14",c.Day,"bill",t,x.Peer,x.Source,x.Contract,x.Due,x.Value,x.Paid,x.Remaining,x.Year);
                long payable=b.Bills.Where(x=>x.Due==c.Day && x.Source!="pay" && x.Value<0).Sum(x=>-x.Value);
                var wages=b.Bills.Where(x=>x.Source=="pay" && x.Due==c.Day).ToArray();
                Check(wages.Length<=1 && wages.Sum(x=>-x.Value)==due,"Maturity "+t);
                Row("cash",c.Day,t,profile.Id,profile.Currency,scale,b.Opening,cash,a.Debt,a.Unpaid73,a.Accrued,
                    a.Accrued73,a.Paid73,income,expense,loan,principal,aid,due,paid,payable,net,cash-net+min,
                    a.Ticket,shop.Deals.Count(d=>d.Covers(c.SeasonYear)),partner,stock,merch,b.Drawn,b.Year,
                    a.Journal.Count,shop.DelegateDeals,shop.AutoStock,shop.DelegatePrices,b.Loans,fund);
                int age=b.Bills.Where(p=>p.Source=="pay" && p.Remaining<0).Select(p=>c.Day-p.Due).DefaultIfEmpty(-1).Max();
                Audit17("money",t,age,Call(c,"FundDebt16",t),Call(c,"FundPastDue16",t),investment,staff,travel,priorPay,
                    a.Transport,a.CampMode,open.Sum(x=>Math.Max(0,-x.Remaining)));
            }
            foreach(var group in legs.GroupBy(p=>p.Item2.Contract+"/"+p.Item2.Due))
            {
                // Each payment posts both legs consecutively in the two append-only journals.
                // Multiple sweeps can settle a single farm maturity in several instalments.
                var neg=group.Where(x=>x.Item2.Value<0).ToArray();
                var pos=group.Where(x=>x.Item2.Value>0).ToArray();
                Check(neg.Length==pos.Length && neg.Length*2==group.Count() &&
                    (group.First().Item2.Source=="farm" || neg.Length==1),"Pair count "+group.Key);
                for(int j=0;j<neg.Length;j++)
                {
                    var a=neg[j];var b=pos[j];var debit=a.Item2;var credit=b.Item2;
                    Check(a.Item1!=b.Item1 && debit.Value==-credit.Value && debit.Source==credit.Source &&
                        debit.LastPayment==credit.LastPayment && debit.Currency==credit.Currency &&
                        debit.From==Profiles[a.Item1].Id && credit.To==Profiles[b.Item1].Id &&
                        debit.From==credit.From && debit.To==credit.To,"Unmatched cash legs "+group.Key);
                    if(debit.Source=="solidarity15")Check(c.LeagueName7(a.Item1)==c.LeagueName7(b.Item1) &&
                        c.LeagueName7(a.Item1)!="КХЛ" && !c.Suspended16(a.Item1) && !c.Suspended16(b.Item1),"redistribution league");
                    string key=group.Key;
                    if(debit.Source=="farm" || debit.Source=="farmAid")
                    {
                        Row("audit14",c.Day,"transfer",a.Item1,b.Item1,debit.Source,debit.Contract,debit.Due,
                            debit.LastPayment,debit.Id,credit.Id,debit.Value,credit.Value);
                        key+="#"+debit.Id+"#"+credit.Id;
                    }
                    Row("pair",c.Day,key,debit.Source,a.Item1,b.Item1,debit.Value,credit.Value);
                }
            }
        }
        static void Payroll(Career game)
        {
            var keys=new HashSet<string>();
            foreach(var x in game.SeasonPay41)
                Check(keys.Add(x.Team+"/"+x.Player) && x.LastDay<=game.Day,"Repeated pay line "+x.Team);
            Check(!game.SeasonPay41.Where(x=>x.LastDay==game.Day).GroupBy(x=>x.Player).Any(x=>x.Count()>1),
                "More than one payer for a player on one day");
            foreach(int t in game.Offices())
            {
                var a=game.Accounts[t];
                Check(a.Journal.Sum(x=>x.DebtFlow)==a.Debt && a.Journal.Sum(x=>x.Salary)==a.Paid73 &&
                    a.Journal.Sum(x=>x.Due73)==a.Paid73+a.Unpaid73 &&
                    a.Journal.Sum(x=>x.Rescue73)==game.Finance65[t].History.Sum(y=>y.Drawn)+game.Finance65[t].Drawn,
                    "Lifetime ledger "+t);
                if(IsNorth(t))Check(game.AnnualCash82(t)==game.North12(t).Cash*10,"USD x10 "+t);
            }
        }
        static void Observe(bool opening)
        {
            Cash();
            if(opening)Row("opening",c.Day,c.BargainingSeed,c.Club,c.SeasonYear,c.Dynamic(),c.DelegateDepth,c.AutoDraft84,
                c.SkillsVersion341,c.SkillsHash341,Field(c,"OpeningHash11"),Field(c,"DataStamp11"),c.Finance65[c.Club].Version);
            Sport(opening);
            Extra14();
            Fund17();
            Membership17();
            Management17(false);
        }
    }

}
