using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check039(){
            var c=Career.New(0);
            Expect(c.SalaryCap==950 && c.SalaryFloor==525,"season limits");
            c.AudienceSeed=123;
            var f=c.Schedule(c.SeasonYear).First(m=>m.Home==0);
            var b=c.Accounts[0];
            c.Day=f.Day-7;c.FinanceDay();
            var sale=b.Orders.Single(o=>o.Day==f.Day);
            long prior=sale.Revenue,money=c.Money(0);
            int seats=sale.Seats.Sum(),basePrice=b.Ticket;
            var prices=Enumerable.Range(0,4).Select(j=>c.MatchPrice(0,f.Away,f.Day,1,j)).ToArray();
            var forecasts=prices.Select(v=>c.Gate(0,f.Away,f.Day,1,false,testPrice:v)).ToArray();
            Expect(prices[0]==basePrice&&forecasts[1].Crowd==forecasts.Max(e=>e.Crowd)&&forecasts[3].Net>=forecasts.Max(e=>e.Net),"pricing objectives");
            c.AudienceSeed=7615;
            Expect(c.MatchPrice(0,f.Away,f.Day,1,3)==prices[3] && sale.Revenue==prior && sale.Seats.Sum()==seats &&
                c.Money(0)==money && b.Ticket==basePrice,"no knowledge of future shocks or changes to sold seats");
            b.PricePlan=3;c.Day=f.Day-3;c.FinanceDay();
            Expect(sale.Revenue>prior && sale.Seats.Sum()>seats&&sale.Fraction==.42,"new sales wave");
            c.FinanceDay();Expect(sale.Fraction==.42,"idempotent wave");
            var d=c.StaffDeals.Single(x=>x.Role==5&&x.Club==1);
            var p=c.Players.First(x=>x.Team==0&&x.Position=="Нападающий");
            int initialReserve=c.Reserve(1);int early=c.BidFor(p,1,5);
            d.Name=StaffCandidate.Pool.Single(x=>x.Role==5&&x.Skill==70).Name;
            Expect(c.Reserve(1)<initialReserve && c.Players.Where(x=>x.Team==0).Any(x=>{
                d.Name=StaffCandidate.Pool.Single(a=>a.Role==5&&a.Skill==94).Name;int high=c.BidFor(x,1,5);
                d.Name=StaffCandidate.Pool.Single(a=>a.Role==5&&a.Skill==70).Name;return high!=c.BidFor(x,1,5);
            }) && early>0,"director changes reserve and fee");
            c.Scouts.Clear();c.StarterScoutGranted=false;
            p=c.Players.First(x=>x.Team==1 && Health.Risk("observe/0/"+c.SeasonYear+"/"+x.Id)!=50);p.Known=false;
            double error=c.ScoutDeviation(p,0);c.GrantStarterScout();
            Expect(Math.Abs(c.ScoutDeviation(p,0))<Math.Abs(error),"scout uncertainty");
            var legacy=Career.New(0);legacy.Day=91;
            foreach(var x in legacy.Players)x.Opening=null;
            legacy.RestoreProgress();
            var current=legacy.Players.First(x=>x.Team==0);
            Expect(current.Opening.Day==0&&current.Opening.Source.Contains("базе"),"legacy 2026");
            legacy.Day=Career.August(2027);legacy.OpenNewSeason(false);
            Expect(legacy.SalaryCap==1000 && legacy.SalaryFloor==600 && current.Opening.Year==2027 &&
                legacy.Progress(current).Gain==0,"reset annual baseline");
            current.Opening=null;legacy.Day+=12;legacy.RestoreProgress();
            Expect(current.Opening.Day==legacy.Day,"unknown old season");
            var ai=legacy.StaffDeals.Single(x=>x.Role==0&&x.Club==1);ai.Until=legacy.Day;legacy.ReviewBench();
            Expect(ai.Until>legacy.Day,"renewal");
            var staff=legacy.StaffDeals.Count;
            var path=Path.GetTempFileName();
            try{
                Saves.Write(legacy,path);var copy=Saves.Read(path);
                Expect(copy.StaffDeals.Count==staff && copy.Players.Single(x=>x.Id==current.Id).Opening.Day==legacy.Day,"snapshot and staff restored once");
            }finally{File.Delete(path);}
            Console.WriteLine("0.39: dynamic ticket prices, director, scouts, staff contracts, salary limits and old careers passed.");
        }
    }
}
