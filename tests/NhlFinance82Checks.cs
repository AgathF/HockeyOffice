using System;
using System.Linq;

namespace HockeyOffice
{
    internal static class NhlFinance82Checks
    {
        static void Check(bool success,string detail)
        {
            if(!success)throw new InvalidOperationException("G8.2 finance · "+detail);
        }

        internal static void Run()
        {
            int Team(string code)=>NhlRules82.Team(code);
            int vgk=Team("VGK"),col=Team("COL"),dal=Team("DAL");
            var c=Career.New(vgk,8203,true);
            Check(c.NhlPayroll82.Count==32 && c.NhlPayBook82.Count(a=>a.Year==2026 && a.Kind==null)==1306,"opening book");
            foreach(var b in c.NhlPayroll82)
            {
                var v=c.CapView82(b.Team);
                string key=NhlData82.Codes[b.Team-52];
                Check(v.Used==b.InitialCap && v.Rows.Sum(r=>r.Charge)==v.Used,key+" projected "+v.Used+" vs "+b.InitialCap);
                Check(c.AnnualCash82(b.Team)==10*v.Rows.Sum(r=>r.Cash),key+" payroll");
                Check(c.Cap73(b.Team)==1144 && c.CheckRegistration82(b.Team)==null,key+" no automatic August violation");
                Check(c.Limits41(b.Team,registered:true).Cap==10*v.Used,key+" common cap adapter");
            }
            Check(c.CapView82(dal).Rows.Any(a=>a.Kept==1500000 && a.Charge==1500000),"Dallas retention");
            Check(c.CapView82(Team("VAN")).Rows.Any(a=>a.Kept==1500000 && !a.Active),"Vancouver retention");
            Check(c.CapView82(col).Rows.Any(a=>a.Charge==2291841),"Colorado carryover");
            Check(c.CapView82(vgk).Room==-8212830 && c.LocalCap82("register",null)!=null,"Vegas unapproved relief");
            c.Day=(new DateTime(2026,9,28)-Fixture.Start).Days;
            c.FinanceDay82();
            Check(c.CheckRegistration82(vgk)!=null && c.CheckRegistration82(col)==null,"AI filing and manager review");
            var med=c.CapView82(vgk).Rows.Single(a=>a.Eligible);
            Check(c.LocalCap82("ltir",med.Id)==null && c.LocalCap82("ltir",med.Id)!=null,"single LTIR scenario");
            Check(c.LocalCap82("register",null)==null && c.CapView82(vgk).Room==587170,"registration");
            Check(Nhl82.Teams.All(t=>c.CheckRegistration82(t)==null),"all clubs ready");
            Console.WriteLine("OK NHL payroll · 32 exact projections, 1306 contracts, cap, retention, shared UI orders and AI registration");
        }
    }
}
