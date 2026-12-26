using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Historical routes stay available on the trips screen. Their seasonal
    // ledger entry is the only amount that participates in cash accounting.
    internal sealed class Trip21
    {
        internal int Day;
        internal string Route;
        internal long Travel,Lodging;
    }

    public partial class Career
    {
        internal static DateTime First21(DateTime date) => new DateTime(date.Year,date.Month,1);
        internal static int Key21(DateTime date) => date.Year*100+date.Month;
        const string StockDay21="Склад · итог за день";
        const string Store21="Интернет-магазин · ";
        const string Stock21="Склад · ";
        internal const string Trips21="Выезды и проживание · итог за сезон";

        // Only self-contained, settled cash operations stamped by Stamp65.
        // Match receipts, mixed entries, debts and contract payments stay individual.
        static bool Simple21(ClubEntry e,string club,bool web,bool trip=false)
        {
            var b=e.Trace65;
            var r=e.Detail6;
            if((r==null)!=trip || b==null || b.Paid!=b.Value || b.Paid!=e.Net || b.Accrued!=e.Day ||
               b.Due!=e.Day || b.LastPayment!=e.Day || b.Peer!=-1 || b.Held16!=0 || b.WageFund16!=null ||
               b.Warned14 || b.Source!=e.Description || e.Description==null ||
               b.Id?.StartsWith(club+"/cash/",StringComparison.Ordinal)!=true ||
               b.Contract!=club+"/"+e.Day+"/"+b.Id.Substring(club.Length+6) ||
               e.Opponent!=-1 || e.Crowd!=0 || e.Capacity!=0 || e.Price!=0 || e.Signing!=0 || e.ExemptSigning41 ||
               (e.Tickets|e.Food|e.Drinks|e.Parking|e.Partners|e.Salary|e.Rescue73|e.Due73|
                e.Investment|e.Other|e.Operations|e.Founder|e.Region|e.League|e.Events|e.Passes|e.Rent|
                e.Settlement|e.StaffCost|e.Camp|e.Interest|e.DebtFlow|e.FundFlow16|e.Bonus|e.Insurance)!=0)return false;
            if(trip)return b.From==club && b.To==b.Source && e.Merch==0 && e.Costs==0 &&
                e.Travel>=0 && e.Lodging>=0 && e.Net<0 && e.Description!=Trips21;
            if(e.Travel!=0 || e.Lodging!=0 ||
               r.Campaign || r.Web!=web || (r.FoodUnits|r.Cups|r.FoodLimit|r.DrinkLimit|r.Expected)!=0 ||
               (r.FoodCost|r.DrinkCost|r.ParkCost|r.Penalty|r.ExpectedGate)!=0)return false;
            if(web)return e.Description.StartsWith(Store21,StringComparison.Ordinal) && e.Merch>=0 &&
                r.StockPaid==0 && e.Costs==r.Handling && (e.Net>=0 ? b.To : b.From)==club;
            return e.Description.StartsWith(Stock21,StringComparison.Ordinal) && b.From==club && b.To==b.Source &&
                e.Merch==0 && e.Costs>0 && r.StockPaid==e.Costs && r.Handling==0 && r.GoodsCost==0 && r.Lost==0;
        }

        // Retain the identity and position of the first payment in the interval.
        // Every purchase still changes cash, serial, inventory and counters immediately.
        static void Total21(ClubEntry row,ClubEntry add,string label,string club)
        {
            var b=row.Trace65;
            if(add!=null)
            {
                checked
                {
                    row.Costs+=add.Costs;
                    row.Merch+=add.Merch;
                    var r=row.Detail6;
                    r.StockPaid+=add.Detail6.StockPaid;
                    r.GoodsCost+=add.Detail6.GoodsCost;
                    r.Handling+=add.Detail6.Handling;
                    r.Lost+=add.Detail6.Lost;
                }
            }
            row.Description=b.Source=label;
            b.Value=b.Paid=row.Net;
            string peer=row.Detail6.Web?"Магазин":label;
            b.From=b.Value<0?club:peer;
            b.To=b.Value<0?peer:club;
        }

        bool MergeStock21(int t,ClubEntry e)
        {
            if(!(e.Detail6?.StockPaid>0) || !Simple21(e,Finance65[t].Club,false))return false;
            var list=Accounts[t].Journal;
            for(int i=list.Count-1;i>=0 && list[i].Day==e.Day;i--)
                if(list[i].Description==StockDay21 && list[i].Trace65?.Year==e.Trace65.Year &&
                    Simple21(list[i],Finance65[t].Club,false))
                {
                    Total21(list[i],e,StockDay21,Finance65[t].Club);
                    return true;
                }
            Total21(e,null,StockDay21,Finance65[t].Club);
            return false;
        }

        internal static string Period21(ClubEntry e,string date)
        {
            if(e.Description==Trips21 || e.Description==Stock21+"итог за сезон" || e.Description==Store21+"итог за сезон")
                return SeasonName(e.Trace65.Year);
            if(e.Description==Stock21+"итог за месяц" || e.Description==Store21+"итог за месяц")
                return Fixture.Start.AddDays(e.Day).ToString("MM.yyyy");
            return date;
        }

        // Run only on migration and month change. Daily accuracy covers current
        // controls, any rolling 365 days and the preceding season to the same date.
        internal void CompactCommerce21()
        {
            if(!Active65)return;
            var current=First21(Date);
            int exact=(current.AddYears(-1)-Fixture.Start).Days;
            int annual=August(SeasonYear-1), keep=Key21(current.AddMonths(-11));
            foreach(int t in Offices7)
            {
                var a=Accounts[t];
                var club=Finance65[t].Club;
                var sums=new Dictionary<Tuple<int,int,int>,ClubEntry>();
                var trips=new Dictionary<int,ClubEntry>();
                var rows=new List<ClubEntry>();
                foreach(var e in a.Journal)
                {
                    if(e.Day<annual && (e.Travel>0 || e.Lodging>0) && Simple21(e,club,false,true) &&
                        e.Day>=August(e.Trace65.Year) && e.Day<August(e.Trace65.Year+1))
                    {
                        a.Routes21.Add(new Trip21 { Day=e.Day,Route=e.Description,Travel=e.Travel,Lodging=e.Lodging });
                        if(trips.TryGetValue(e.Trace65.Year,out var sum))
                        {
                            sum.Travel=checked(sum.Travel+e.Travel);
                            sum.Lodging=checked(sum.Lodging+e.Lodging);
                            sum.Trace65.Value=sum.Trace65.Paid=sum.Net;
                        }
                        else
                        {
                            trips.Add(e.Trace65.Year,e);
                            rows.Add(e);
                            e.Trace65.To=e.Trace65.Source=e.Description=Trips21;
                        }
                        continue;
                    }
                    bool web=e.Detail6?.Web==true;
                    if((web?e.Day>=exact:!(e.Detail6?.StockPaid>0)) || !Simple21(e,club,web))
                    { rows.Add(e); continue; }
                    bool day=e.Day>=exact, season=e.Day<annual;
                    // Preserve positive and negative weeks separately for Review72.
                    var key=Tuple.Create(web?(e.Net>=0?1:2):0,e.Trace65.Year,day?e.Day+1:season?0:-Market6.Key(e.Day));
                    string label=(web?Store21:Stock21)+(day?"итог за день":season?"итог за сезон":"итог за месяц");
                    if(!sums.TryGetValue(key,out var row))
                    {
                        sums.Add(key,e);
                        rows.Add(e);
                        Total21(e,null,label,club);
                    }
                    else Total21(row,e,label,club);
                }
                a.Journal=rows;
                if(a.Retail6!=null)foreach(var item in a.Retail6.Items)item.Months.RemoveAll(m=>m.Key<keep);
            }
        }

        internal void CheckRoutes21()
        {
            if(!Active65)return;
            foreach(int t in Offices7)
            {
                var a=Accounts[t];
                var posted=a.Journal.Where(e=>e.Description==Trips21).ToDictionary(e=>e.Trace65.Year);
                foreach(var year in a.Routes21.GroupBy(r=>Fixture.Start.AddDays(r.Day).AddMonths(-7).Year))
                {
                    Rows21.Require(posted.TryGetValue(year.Key,out var e) && year.Key<SeasonYear-1 &&
                        year.Sum(x=>x.Travel)==e.Travel && year.Sum(x=>x.Lodging)==e.Lodging &&
                        year.All(x=>x.Route!=null && x.Travel>=0 && x.Lodging>=0 && x.Travel+x.Lodging>0));
                    posted.Remove(year.Key);
                }
                Rows21.Require(posted.Count==0);
            }
        }

        internal void RollMonth21()
        {
            CompactCommerce21();
            int keep=Key21(First21(Date).AddMonths(-11));
            foreach(int t in Offices7)Accounts[t].Spending21.RemoveAll(p=>p.Key<keep);
        }
    }
}
