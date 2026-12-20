using System;
using System.IO;
using System.Linq;
using System.Text;
using static CoopChecks;

namespace HockeyOffice
{
    internal static class Rc5Paths
    {
        static void Assert(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                var people=People(3);
                people[0].Club=0;
                people[1].Club=NhlRules82.Team("CHI");
                people[2].Club=Registry7.Lower.First();
                string slot=Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME"),"paths.hcoop");
                using(var s=Session.Create(slot,3,false,people,4287))
                {
                    var c=s.Model;
                    var p=c.FindPro("sko");
                    p.NextWage41=p.Wage;
                    p.NextTerm41=1;
                    long cash=c.Money(0);
                    var path=Projection.Actions82(c,p);
                    Assert(!path.HasFlag(PlayerOptions231.Offer) && path.HasFlag(PlayerOptions231.Swap) &&
                        c.DirectIssue87(p,0)!=null && c.ExchangeIssue87(p,0)==null,
                        "extension preserves swap · "+p.Name+" · "+c.Block87(p,0));
                    var purchase=c.BuyingIssue(p,0,p.Team,p.Wage,2,1,1,0);
                    Assert(purchase!=null && c.Money(0)==cash,"purchase denied on host · "+purchase);
                    var row=Projection.Personal(c,c.Room.Members.Single(x=>x.Club==0),0).League.Players.Single(x=>x.Id==p.Id);
                    Assert(row.Actions==path && row.Block87==c.Block87(p,0),"same private desk projection");
                    p.NextWage41=p.NextTerm41=0;
                    var k=c.InternationalRow85(c.FindPro("nhl:8483567"),0);
                    Assert(k.CanOffer && k.Detail.Contains("освобождение"),"international release · "+k.Name);
                    int n=people[1].Club;
                    c.AsManager(n,()=>{
                        var pair=(from own in c.Players where own.Team==n
                            from other in c.Players where Nhl82.Is(other.Team) && other.Team!=n &&
                            other.Position==own.Position && c.CanSwap82(own,other)==null
                            select new{own,other}).First();
                        var a=pair.own;var b=pair.other;
                        Assert(c.DirectIssue87(b,n)!=null && c.ExchangeIssue87(b,n)==null &&
                            c.Issue41(n,b)!=null && c.Quote42(b.Team,new[]{b},new[]{a},1).Issue!=null,
                            "NHL trade eligible, cash routes closed · "+a.Name+" / "+b.Name);
                        var rights=c.InternationalRow85(c.FindPro("vhl37799"),n);
                        Assert(!rights.CanOffer && rights.CanRights && rights.Detail.Contains("только права"),
                            "NHL rights only · "+rights.Name);
                        int day=c.Day;
                        c.Day=(new DateTime(2026,12,20)-Fixture.Start).Days;
                        Assert(c.CanSwap82(a,b)==Career.FreezeNote87 && c.ExchangeIssue87(b,n)==Career.FreezeNote87,
                            "20 Dec freeze on host and in menu");
                        c.Day+=8;
                        Assert(c.ExchangeIssue87(b,n)==null,"28 Dec reopening");
                        c.Day=day;
                    });
                    Assert(c.Club==0 && c.Money(0)==cash && !c.InternationalBids85.Any(),"read-only checks");
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
