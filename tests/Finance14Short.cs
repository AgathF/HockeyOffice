using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static partial class Finance14
{
    static void SalePath()
    {
        var c=Copy("K2-1456");
        while(c.Day<1460)c.Advance();
        var signed=c.Players.Concat(c.Farm).Where(p=>p.Team==c.Club && !p.Retired && !p.Relief &&
            !p.JuniorRights && p.ContractEnd41>2030).Select(p=>new{p.Id,p.ContractEnd41,p.Wage}).ToArray();
        c.Advance();
        Check(signed.Length>0 && signed.All(x=>c.Players.Concat(c.Farm).Count(p=>p.Id==x.Id && p.Team==c.Club &&
            p.ContractEnd41==x.ContractEnd41 && p.Wage==x.Wage)==1),"K2 demotion changed an ongoing contract");
        Console.WriteLine("PASS K2 continuing contracts "+signed.Length);
        c=Save(c,"demoted");
        int t=c.Club;
        long cap=c.Cap73(t)*1000000L;
        Check(c.Lower7(t) && c.Limits41(t,registered:true).Cap==565000000,"initial K2");
        int sales=0;
        long debt=c.Accounts[t].Unpaid73;
        foreach(var p in c.Players.Where(x=>x.Team==t && c.Block73(x,t)==null).OrderByDescending(x=>x.Wage).ToList())
        {
            if(c.Limits41(t,registered:true).Cap<=cap)break;
            foreach(int buyer in c.Khl7().Concat(c.Vhl7()).Where(i=>i!=t).OrderByDescending(c.Available14))
            {
                var bid=c.BuyingPrice(p,buyer);
                if(!bid.Available)continue;
                var order=Order.Local(c,"sell",p.Id).Confirmed();order.Seller=buyer;order.Fee=bid.Value;
                Decision231.Local(c,order);
                if(p.Team!=buyer)continue;
                Console.WriteLine("sale -> "+buyer+" fee "+bid.Value+" cap "+c.Limits41(t,registered:true).Cap);
                sales++;break;
            }
        }
        int exchanges=0;
        long pending=c.Limits41(t,registered:true).Cap;
        var incoming=new System.Collections.Generic.List<Player>();
        foreach(var p in c.Players.Where(x=>x.Team==t && c.Block73(x,t)==null).OrderByDescending(x=>x.Wage).ToList())
        {
            if(pending<=cap)break;
            var options=c.Players.Where(x=>x.Team!=t && x.Team>=0 && !Nhl82.Is(x.Team) &&
                x.Position==p.Position && !incoming.Any(q=>q.Team==x.Team) && x.Wage<p.Wage && c.Block73(x,x.Team)==null).OrderBy(x=>x.Wage).ThenBy(x=>x.Overall).ToList();
            foreach(var q in options)
            {
                var d=c.Draft73(q,t,p);
                if(c.Cross73(t,q.Team))
                {
                    d.Years=Math.Min(3,p.ContractEnd41-c.FinanceYear41);
                    d.Wage=Math.Max(c.Wage73(q,t,d.Years,d.Role),(q.Wage*(q.ContractEnd41-c.FinanceYear41)+d.Years-1)/d.Years);
                    d.ReturnYears=4;
                    d.ReturnWage=Math.Max(c.Wage73(p,q.Team,4,d.ReturnRole),(p.Wage*(p.ContractEnd41-c.FinanceYear41)+3)/4);
                }
                d.Fee=0;
                if(!c.ReducingSwap14(d))continue;
                if(!c.Check73(d).Accepted)continue;
                d.Fee=1;Check(!c.Check73(d).Accepted,"purchase despite arrears");d.Fee=0;
                var answer=Decision231.Local(c,Order.Local(c,"leagueTrade").Confirmed(),new Reviewed231{League=d});
                if(!answer.Ok)continue;
                pending-=c.Limits41(t,registered:true).Cap-c.Limits41(t,q,p,d.Wage,registered:true).Cap;
                Console.WriteLine("swap "+p.Position+" "+q.Team+" projection "+pending);
                incoming.Add(q);exchanges++;break;
            }
        }
        c.Advance();c.Validate65();
        Check(incoming.All(p=>p.Team==t) && c.Limits41(t,registered:true).Cap<=cap && c.Accounts[t].Unpaid73==debt &&
            c.Eligible73(t).Count(p=>p.Position=="Вратарь")>=1 && c.Eligible73(t).Count(p=>p.Position!="Вратарь")>=2,
            "K2 registrations "+exchanges+" / "+c.Limits41(t,registered:true).Cap+" debt "+c.Accounts[t].Unpaid73);
        var copy=Save(c,"registered");
        copy.FinanceDay();copy.Sweep14();copy.Validate65();
        Check(copy.Money(t)==c.Money(t) && copy.Accounts[t].Unpaid73==debt && copy.Lower7(t) &&
            copy.Limits41(t,registered:true).Cap==c.Limits41(t,registered:true).Cap &&
            incoming.All(p=>copy.Players.Count(q=>q.Id==p.Id && q.Team==t)==1),"K2 reload after registration");
        Console.WriteLine("PASS K2 sales "+sales+" swaps "+exchanges+" cap "+c.Limits41(t,registered:true).Cap+" debt "+c.Accounts[t].Unpaid73);
    }

    static void Short()
    {
        Window("V1-90",24,new DateTime(2026,10,31));
        Window("K1-180",44,new DateTime(2027,1,31));
        Window("K1-455",41,new DateTime(2027,10,31));
        Window("K1-725",NhlRules82.Team("WPG"),new DateTime(2028,8,10));
        Window("V1-725",24,new DateTime(2028,8,2));
        Window("K2-1456",1,new DateTime(2030,8,2));
    }

    static void Window(string source,int t,DateTime stop)
    {
        var c=Copy(source);
        var a=c.Accounts[t];var b=c.Finance65[t];
        c.Validate65();
        long opening=c.Money(t),arrears=a.Unpaid73;int count=a.Journal.Count;
        var paid=b.Bills.Where(x=>x.Paid!=0).ToDictionary(x=>x.Id,x=>x.Paid);
        Console.WriteLine(source+" "+Hockey.Clubs[t]+" parent "+c.Parent14(t)+" debt "+arrears+" opening "+opening);
        Check(b.Version==1 && (t!=24 && t!=44 || c.Parent14(t)<0) && (t!=41 || c.Parent14(t)==0),"source terms");
        while(c.Date<stop)
        {
            c.Advance();
            c.Validate65();
            Check(a.Journal.Skip(count).Sum(x=>x.Net)+opening==c.Money(t) &&
                a.Journal.Skip(count).Sum(x=>x.Due73-x.Salary)+arrears==a.Unpaid73,"carry and cash");
            Check(a.Journal.Skip(count).All(x=>x.Interest==0 || a.Debt>0),"fictional interest");
            foreach(var x in b.Bills.Where(x=>paid.ContainsKey(x.Id)))
                Check(Math.Abs(x.Paid)>=Math.Abs(paid[x.Id]),"reopened bill");
            if(c.Date.Day==31 || c.Date.Day==1 || c.Date==stop)
                Console.WriteLine(c.Date.ToString("yyyy-MM-dd")+" "+b.Club+" cash="+c.Money(t)+" debt="+a.Unpaid73+
                    " due="+a.Journal.Skip(count).Sum(x=>x.Due73)+" paid="+a.Journal.Skip(count).Sum(x=>x.Salary)+
                    " support="+c.AnnualSupport(t)+" limit="+c.Cap73(t)+" cap="+c.Limits41(t,registered:true).Cap);
            if(c.Date.Month==8 && c.Date.Day==1)
            {
                Check(b.History.Count(x=>x.Year==b.Year-1)==1 && b.Opening==Terms65.All[t].Reserve,"close once");
                if(t==1)
                {
                    Check(c.Lower7(t) && c.Cap73(t)==402 && c.Limits41(t,registered:true).Cap>402000000 &&
                        b.Bills.All(x=>x.Year!=b.Year || x.Source!="league"),"K2 demotion");
                    Console.WriteLine(c.LowerWarning14(t,c.SeasonYear));
                }
                if(Nhl82.Is(t))Check(a.Unpaid73==94195410,"Winnipeg carry");
                int before=a.Journal.Count;c.FinanceDay();
                Check(before==a.Journal.Count,"second pass");
            }
        }
        if(Nhl82.Is(t))
        {
            Check(a.Unpaid73==0 && a.Journal.Skip(count).Sum(x=>x.Salary)==94195410 &&
                c.Money(t)==41177417,"Winnipeg repayment");
            var settled=Save(c,"winnipeg");
            settled.Sweep14();settled.FinanceDay();settled.Validate65();
            Check(settled.Money(t)==c.Money(t) && settled.Accounts[t].Unpaid73==0 &&
                settled.Accounts[t].Journal.Count==a.Journal.Count,"second Winnipeg repayment");
        }
        Console.WriteLine("PASS "+source+" to "+stop.ToString("yyyy-MM-dd"));
    }
}
