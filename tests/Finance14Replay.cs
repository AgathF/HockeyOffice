using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Counterfactual ledger, not calendar advancement. Keep daily non-plan transactions
    // and payroll maturities. Use production plans, charges, settlement, aid and year close.
    public partial class Career
    {
        internal void Fixed14(string path,string id,TextWriter output)
        {
            var links=File.ReadLines(path+".links").Select(x=>x.Split(',')).ToLookup(x=>int.Parse(x[0]));
            var events=File.ReadLines(path+".events").Select(x=>x.Split(',').Select(long.Parse).ToArray())
                .ToLookup(x=>(int)x[0]);
            var first=FieldFor7();
            var teams=Offices7.OrderBy(i=>i).ToArray();
            foreach(int i in teams)
            {
                // The constructor has already posted pre-opening expenses. Confirm, never replay day zero.
                long recorded=events[0].Where(x=>x[1]==i).Sum(x=>x[2]);
                if(Money(i)!=Finance65[i].Opening+recorded)throw new InvalidDataException("opening "+id+"/"+i);
                Accounts[i].Accrued73=Accounts[i].Accrued=0;
            }
            for(int y=2026;y<=2029;y++)
            {
                if(y!=2026)
                {
                    SeasonYear=y;Day=August(y);
                    Leagues.Seasons.Add(new Field7{Year=y,K=first.K,V=first.V,West=first.West,Alternative=first.Alternative,
                        ManagedLinks=true,Links=links[y].Select(x=>new Link7{Parent=int.Parse(x[2]),
                            Affiliate=int.Parse(x[1].Substring(1)),Through=y,Dependent=true,Limit=40}).ToList()});
                    NewYear65();
                }
                foreach(var link in links[y])
                    if(Parent14(Terms65.All.Single(p=>p.Id==link[1]).Slot)!=int.Parse(link[2]))
                        throw new InvalidDataException("link "+id+"/"+y);
                var start=teams.Select(i=>Accounts[i].Journal.Count).ToArray();
                var cash=teams.Select(Money).ToArray();
                var debt=teams.Select(i=>Accounts[i].Unpaid73).ToArray();
                var peak=(long[])debt.Clone();var oldPlan=new long[84];var oldFarm=new long[84];
                for(Day=Math.Max(1,August(y));Day<August(y+1);Day++)
                {
                    foreach(int t in teams)Payments65(t);
                    foreach(var line in events[Day])
                    {
                        int t=(int)line[1];
                        var a=Accounts[t];
                        oldPlan[t]+=line[6]+Math.Max(0,line[5]);
                        oldFarm[t]-=Math.Min(0,line[5]);
                        if(line[4]!=0)Finance65[t].Bought=true;
                        if(line[2]!=0)Post(t,new ClubEntry{Day=Day,Description="fixed",Events=Math.Max(0,line[2]),Costs=Math.Max(0,-line[2])});
                        if(line[3]>0)
                        {
                            a.Accrued73+=line[3];a.Accrued=line[3];
                            Mature65(t);
                        }
                    }
                    Sweep14();
                    foreach(int t in teams)
                    {
                        if(Accounts[t].Unpaid73>0 && !Managed(t) && Draw65(t)>0)
                            Support232(Computer232(t),true);
                        peak[t]=Math.Max(peak[t],Accounts[t].Unpaid73);
                        if((id=="V1" && t==24 && Day==91) || (id=="K1" && (t==44 && Day==183 || t==41 && Day==456)))
                            Console.WriteLine("Fixed "+id+" "+Terms65.Club(t)+" "+Date.ToString("yyyy-MM-dd")+" cash "+Money(t)+" arrears "+Accounts[t].Unpaid73);
                    }
                }
                Day--;
                Validate65();
                long balance=0;
                foreach(int t in teams)
                {
                    var p=Terms65.All[t];var b=Finance65[t];var a=Accounts[t];
                    var rows=a.Journal.Skip(start[t]).ToArray();
                    long due=rows.Sum(x=>x.Due73),paid=rows.Sum(x=>x.Salary);
                    if(Money(t)!=cash[t]+rows.Sum(x=>x.Net) || debt[t]+due-paid!=a.Unpaid73)
                        throw new InvalidDataException("balance "+id+"/"+y+"/"+t);
                    var transfers=rows.Where(x=>x.Trace65.Source=="farm" || x.Trace65.Source=="farmAid").ToArray();
                    balance+=transfers.Sum(x=>x.Net);
                    long farm=-transfers.Where(x=>x.Trace65.Source=="farm" && x.Net<0).Sum(x=>x.Net);
                    long extra=-transfers.Where(x=>x.Trace65.Source=="farmAid" && x.Net<0).Sum(x=>x.Net);
                    long sponsor=b.Bills.Where(x=>x.Year==y && (x.Source=="owner" || x.Source=="region" ||
                        x.Source=="farm" && x.Value>0)).Sum(x=>x.Value);
                    long received=rows.Where(x=>x.Net>0 && (x.Trace65.Source=="owner" || x.Trace65.Source=="region" ||
                        x.Trace65.Source=="farm")).Sum(x=>x.Net);
                    output.WriteLine(string.Join(",",id,y,t,Parent14(t),oldPlan[t]+p.Region,sponsor,received,
                        oldFarm[t],farm,extra,b.Drawn,due,paid,a.Unpaid73,peak[t],Money(t),Reserved14(t)));
                }
                if(balance!=0)throw new InvalidDataException("unpaired "+balance);
            }
            Console.WriteLine("PASS fixed transactions "+id+" · 336 club years");
        }
    }
}
