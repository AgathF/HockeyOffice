using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class CapAudit13
    {
        internal static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
        }
        internal static string Path13(string name)=>Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME"),name);
        static void Take(Career game,Order o)
        {
            var r=Decision231.Local(game,o);
            Require(r.Ok && !r.Repeat,r.Text);
        }
        static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            try
            {
                Require(Directory.Exists(Path13(".")) && !Directory.EnumerateFileSystemEntries(Path13(".")).Any(),"Use a fresh HOCKEY_HOME");
                var c=Career.NewOffice31(0,42191,true);
                if(!c.DelegateDepth)Take(c,Order.Local(c,"help").Confirmed());
                foreach(var k in new[]{"budget/sponsors","budget/stock","budget/prices"})
                    Take(c,Order.ClubLocal231(c,k,1));
                Require(!c.Dynamic7 && c.Active65 && c.DelegateDepth && c.Finance65.Length==84 && c.ValidData11,"K1");
                int t=NhlRules82.Team("VGK");
                c.Opening13();
                if(args.Contains("check"))
                {
                    var g=Career.NewOffice31(t,42191,true);
                    g.Manual13(t);
                    g=Career.NewOffice31(t,42191,true);
                    Require(g.LocalCap82("auto",null)==null,"auto plan");
                    var path=Path13("human.xml");
                    Saves.Write(g,path);
                    var copy=Saves.Read(path);
                    Require(copy.Format84==6 && copy.Total13(t).Relief==8800000 && copy.Total13(t).SummerCharge==107226554 &&
                        copy.NhlPayroll82.Single(z=>z.Team==t).Filed==2026 && copy.LocalCap82("ltir",copy.NhlPayroll82.Single(z=>z.Team==t).Exempt.Single())!=null,
                        "LTIR roundtrip");
                    foreach(var b in copy.NhlPayroll82)
                        Require(copy.Total13(b.Team).Low==b.SummerMin && copy.Total13(b.Team).High==b.SummerMax,"Summer precision after load "+b.Team);
                    copy.Filing13(t);
                    Console.WriteLine("PASS 32 low/high, neutral, projected and cash, LTIR and precision after load");
                    return 0;
                }
                var first=c.NhlSchedule82(2026).Where(f=>f.Home==t || f.Away==t).Min(f=>f.Day);
                using(var output=File.CreateText(Path13("trajectory.csv")))
                {
                    output.WriteLine("date,summer,regular,relief,carry,filed,active,goalies,registrationIssue,score,forfeit");
                    for(;;)
                    {
                        var v=c.Total13(t);
                        var b=c.NhlPayroll82.Single(z=>z.Team==t);
                        var m=c.MatchesOn(c.Day).SingleOrDefault(x=>x.Stage>0 && (x.Home==t || x.Visitors==t));
                        string line=string.Join(",",c.Date.ToString("yyyy-MM-dd"),c.Limits41(t,registered:false).Cap/10,v.Used,v.Relief,v.Carry,b.Filed,v.Active,v.Goalies,
                            c.CheckRegistration82(t)!=null,m==null?"":m.Score[0]+"-"+m.Score[1],m==null?"":m.Forfeit.ToString());
                        output.WriteLine(line);output.Flush();
                        if(c.Day<=1 || c.Day==first || c.Day>=56 && c.Day<=59)Console.WriteLine(line);
                        if(c.Day==first){Require(m!=null && !m.Forfeit && m.Period==3,"First game");break;}
                        c.Advance();
                    }
                }
                Console.WriteLine("PASS K1 to first game");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal NhlTotals82 Total13(int t)=>Count82(t,CapYear82);
        internal void Filing13(int t)
        {
            Day=(NhlRules82.Filing(2026)-Fixture.Start).Days;
            FinanceDay82();
            var sub=Subs82(t).First(x=>Ready88(x) && Rate82(x,2026).Net>587170 && !Rate82(x,2026).TwoWay);
            CapAudit13.Require(CheckRegistration82(t)==null && LocalCap82("recall",sub.Id)!=null &&
                Subs82(t).Contains(sub) && CheckRegistration82(t)==null,"over-limit recall at filing");
            Console.WriteLine("PASS filing and recall refusal after load");
        }
        internal void Manual13(int t)
        {
            var view=CapView82(t);
            var held=view.Rows.Single(r=>r.Eligible);
            var b=Book82(t);
            long cash=Total13(t).Cash;
            CapAudit13.Require(view.SummerExcess==1626554 && view.Room==-8212830 && view.Issue.Contains("Летний") &&
                b.Exempt.Count==0 && LocalCap82("register",null)!=null && b.Filed==0,"human summer warning");
            Console.WriteLine("Manual VGK "+view.Issue);
            CapAudit13.Require(LocalCap82("ltir",held.Id)==null && LocalCap82("ltir",held.Id)!=null &&
                Total13(t).Relief==8800000 && Total13(t).Cash==cash && LocalCap82("register",null)==null &&
                CapView82(t).Room==587170 && CapView82(t).SummerExcess==0,"manual relief");
            var p=Subs82(t).First(x=>Ready88(x) && Rate82(x,2026).Net>587170 && !Rate82(x,2026).TwoWay);
            long before=Total13(t).SummerCharge;
            CapAudit13.Require(LocalCap82("recall",p.Id)==null && Total13(t).SummerCharge==before &&
                LocalCap82("register",null)!=null,"reserve summer stays, filing fails");
            Console.WriteLine("PASS recall unchanged summer, rejected registration");
            foreach(var code in new[]{"SJS","WSH"})
            {
                int team=NhlRules82.Team(code);
                var low=Total13(team).Low;
                var player=new Player{Id="test-projection",Team=-1,Position="Нападающий"};
                int wage=(int)((NhlRules82.SummerLimit(2026)-low)/100000);
                long left=Limits41(team,add:player,wage:wage,registered:false).Cap;
                long right=Limits41(team,add:player,wage:wage+1,registered:false).Cap;
                CapAudit13.Require(left<=1144000000 && right>1144000000 && right-left==1000000 &&
                    left==10*(low+100000L*wage) && Total13(team).Low==low,"bid crossing "+code);
                Console.WriteLine(code+" preview USD "+left/10+" -> "+right/10);
            }
            // Controlled boundary on a detached estimate. No slot or contract edit.
            var v=new NhlTotals82{Low=NhlRules82.SummerLimit(2026)+1};
            CapAudit13.Require(SummerIssue13(v,2026)!=null,"+1 USD");
            v.Relief=1;
            CapAudit13.Require(SummerIssue13(v,2026)==null,"at limit");
            v.Carry=1;
            CapAudit13.Require(SummerIssue13(v,2026)!=null,"carry counted");
        }
        internal void Opening13()
        {
            CapAudit13.Require(NhlPayroll82.Count==32 && NhlPayBook82.Count(a=>a.Year==2026 && a.Kind==null)==1306,"contracts");
            using(var ledger=File.CreateText(CapAudit13.Path13("private-ledger.csv")))
            {
                ledger.WriteLine("team,kind,key,twoWay,medical,net,retained,summerCents,high,regular,cash,existingBonus");
                foreach(var b in NhlPayroll82)
                {
                    int t=b.Team;
                    var ids=new HashSet<string>();
                    void Emit(NhlPay82 a,bool reserve)
                    {
                        CapAudit13.Require(ids.Add(a.Id),"duplicate "+t);
                        ledger.WriteLine(string.Join(",",t,reserve?"reserve":"active",a.Id,a.TwoWay,a.Medical,a.Net,a.Kept,
                            a.SummerLow*100+a.SummerCents,a.SummerHigh,a.Charge(reserve),a.Cost(reserve),a.Bonus));
                    }
                    foreach(var p in Main82(t))Emit(Rate82(p,2026),false);
                    foreach(var p in Subs82(t))Emit(Rate82(p,2026),true);
                    foreach(var a in Other82(t,2026))
                    {
                        if(a.Retainer!=t && a.Kind==null){Emit(a,true);continue;}
                        long amount=a.Retainer==t?a.Kept:a.Cap;
                        ledger.WriteLine(string.Join(",",t,a.Kind??"retained",a.Id,"","",amount,0,100*amount,amount,
                            amount,a.Retainer==t?a.Cash-a.Due:0,0));
                    }
                }
            }
            using(var output=File.CreateText(CapAudit13.Path13("opening.csv")))
            {
                output.WriteLine("team,slot,sourceLow,sourceHigh,initial,low,high,used,relief,carry,cap,neutral,kept,bought,over,bonus,cash");
                foreach(var b in NhlPayroll82.OrderBy(x=>x.Team))
                {
                    int t=b.Team;
                    var v=Total13(t);
                    var view=CapView82(t);
                    long raw=Limits41(t).Cap/10,neutral=Limits41(t,leaving:new Player[0]).Cap/10;
                    CapAudit13.Require(raw==neutral && raw==v.SummerCharge && v.Low==b.SummerMin && v.High==b.SummerMax &&
                        v.SummerGap(2026)<=0 && (t!=81 || v.Relief==8800000 && raw==107226554),
                        "Summer mismatch "+t+" "+raw+"/"+neutral+" "+v.Low+"/"+b.SummerMin+" "+v.High+"/"+b.SummerMax);
                    var sub=Subs82(t).FirstOrDefault();
                    if(sub!=null)CapAudit13.Require(Limits41(t,add:sub,drop:sub).Cap==raw*10,"Neutral recall "+t);
                    var line=string.Join(",",NhlData82.Codes[t-52],t,b.SummerMin,b.SummerMax,b.InitialCap,v.Low,v.High,v.Used,v.Relief,v.Carry,raw,neutral,v.Kept,v.Bought,v.Over,v.Bonuses,v.Cash);
                    output.WriteLine(line);
                    if(raw!=neutral || t==81 || t==74 || t==58)Console.WriteLine(line);
                    CapAudit13.Require(v.Used==b.InitialCap && v.Used==view.Rows.Sum(x=>x.Charge) &&
                        v.Cash==view.Rows.Sum(x=>x.Cash) && v.Cash*10==AnnualCash82(t) &&
                        Limits41(t,registered:true).Cap==10*(v.Used+v.Carry-v.Relief),"Opening "+t);
                }
            }
        }
    }
}
