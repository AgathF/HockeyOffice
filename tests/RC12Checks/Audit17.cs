using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using static Acceptance17.Read17;
using static HockeyOffice.Windows17;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        static void Audit17(params object[] fields)=>log.WriteLine("audit17;"+c.Day+";"+Line(fields));
        static int fundCursor,moveCursor;
        static readonly string[] priorCoach=new string[84];
        static readonly string[] priorPlan=new string[84];
        static readonly int[] priorTerm=new int[84];
        static readonly int[] priorWarning=new int[84];
        static Dictionary<int,StaffContract> Heads17()=>c.StaffDeals.Where(d=>d.Role==0).ToDictionary(d=>d.Club);
        static readonly int[] mandateYear=new int[84],sequence=new int[84];
        static void ReadBoard17(OfficePlan62 p,bool resume)
        {
            var b=Mandate(p);
            if(b==null)return;
            int t=p.Team,y=(int)Get(b,"Year"),n=(int)Get(b,"Sequence");
            if(mandateYear[t]!=y){mandateYear[t]=y;sequence[t]=0;}
            if(!resume && sequence[t]!=n){
                foreach(var x in Items(Get(p,"History17")).Where(z=>(int)Get(z,"Year")==y && (int)Get(z,"Number")>sequence[t])){
                    int i=(int)Get(x,"Number");
                    Check(i==sequence[t]+1 && (int)Get(x,"Team")==t && (int)Get(x,"Day")<=c.Day,"board event identity");
                    sequence[t]=i;
                    Audit17("decision",t,y,i,Get(x,"Day"),Get(x,"Fixed"),Get(x,"Target"),Get(x,"Cup"),Get(x,"Before"),
                        Get(x,"After"),Get(x,"Trigger"),Get(x,"Coach"),Get(x,"ReviewDue"),Get(x,"DueGames"),Get(x,"Required"),
                        Get(x,"Games"),Get(x,"Points"),Get(x,"Head"),Get(x,"Action"),Get(x,"Amount"),Get(x,"Reason"),
                        Get(x,"Horizon"),Get(b,"Failures"),Get(b,"Crisis"),Get(b,"CutRentals"),Get(b,"Original"));
                }
                Check(sequence[t]==n,"board event gap");
            }
            if(!resume && (c.Day==August(y+1)-1 || (bool)Get(b,"Closed") && (int)Get(b,"LastGame")==c.Day)){
                foreach(var x in Items(Get(b,"Additions")))
                    Audit17("addition",t,y,Get(x,"Day"),Get(x,"Deal"),Get(x,"Player"),Get(x,"Purpose"),Get(x,"Plan"),
                        Get(x,"Cost"),Get(x,"Annual"),Get(x,"Available"),Get(x,"Starts"),Get(x,"Minutes"),Get(x,"Games"),
                        Get(x,"Points"),Get(x,"Role"));
            }
            sequence[t]=n;
        }
        static void Management17(bool resume)
        {
            var heads=Heads17();
            foreach(var p in c.Offices62){
                int t=p.Team;
                ReadBoard17(p,resume);
                heads.TryGetValue(t,out var d);
                if(!resume && (p.Review==c.Day || priorPlan[t]!=p.Course.ToString() || priorWarning[t]!=p.Warnings ||
                    priorCoach[t]!=d?.Name || priorTerm[t]!=(d?.Until??0) || c.Day==August(c.SeasonYear) ||
                    c.Day==August(c.SeasonYear+1)-1 || p.RenewDay==c.Day)){
                    Audit17("plan",t,c.LeagueName7(t),priorPlan[t],p.Course,p.Pending,p.Since,p.Review,p.Confirm,p.Warnings,
                        p.Games,p.Points,p.RenewDay,priorCoach[t],d?.Name,priorTerm[t],d?.Until,d?.Salary,p.Reason,p.LastMarket);
                }
                priorCoach[t]=d?.Name;priorTerm[t]=d?.Until??0;priorPlan[t]=p.Course.ToString();priorWarning[t]=p.Warnings;
            }
            if(!resume){
                Check(c.Transactions41.Count>=moveCursor,"market history truncated");
                for(int i=moveCursor;i<c.Transactions41.Count;i++){
                    var x=c.Transactions41[i];
                    Audit17("move",x.Day,x.Id,x.Kind,x.Buyer,x.Seller,x.Player,x.Other,x.Fee,x.Wage,x.End,
                        x.Signing,x.CashBefore,x.CashAfter,x.ForecastBefore,x.ForecastAfter,x.PayrollBefore,x.PayrollAfter,
                        x.FutureBefore,x.FutureAfter,x.Public5?.FromLeague,x.Public5?.ToLeague,x.Public5?.Currency);
                    if(x.Public5?.Extra!=null)foreach(var a in x.Public5.Extra)
                        Audit17("asset",x.Id,a.Player,a.Kind,a.Reverse);
                }
            }
            moveCursor=c.Transactions41.Count;
        }

        static void Resume17()
        {
            fundCursor=c.Fund16.Journal.Count;
            Management17(true);
        }
        // Independent of the game's own Validate65/ValidateFund16. Amounts in whole ledger units.
        static void VerifyFund17(Career game)
        {
            var b=game.Fund16;
            Check(b.Version==1 && b.Journal.Count>0 && b.Journal[0].Source=="seed" &&
                b.Journal[0].Amount==500000000 && b.Journal.Count(e=>e.Source=="seed")==1,"fund seed");
            Check(b.Journal.Select(e=>e.Id).Distinct().Count()==b.Journal.Count,"duplicate fund posting");
            long cash=0,principal=0;
            foreach(var e in b.Journal){
                cash=checked(cash+e.Amount);
                Check(cash>=0,"fund negative cash");
                if(e.Source=="seed")continue;
                Check(e.Source=="league" || e.Source=="issue16" || e.Source=="return16" || e.Source=="floor16","fund category");
                if(e.Source=="return16" || e.Source=="issue16")principal-=e.Amount;
            }
            long held=b.Requests.Sum(r=>r.Reserved);
            Check(cash==(long)Get(b,"Cash") && held==(long)Get(b,"Reserved") && cash-held==(long)Get(b,"Free") &&
                cash>=held && held>=0 && principal==b.Requests.SelectMany(r=>r.Parts).Sum(p=>p.Amount-p.Paid) &&
                principal==(long)Get(b,"Receivable"),"fund reconciliation");
            Check(b.Requests.GroupBy(r=>new{r.Team,r.Year}).All(g=>g.Count()==1),"duplicate attempt");
            foreach(var r in b.Requests){
                Check(r.Approved<=Math.Min(250000000L,Math.Min(r.Gap,r.Asked)) && r.Approved>=0 &&
                    r.Issued+r.Reserved<=r.Approved && r.Issued>=0 && r.Reserved>=0,"fund amount");
                Check(b.Requests.Count(q=>q.Team==r.Team && q.Year<=r.Year && q.Year>r.Year-4 && q.Approved>0)<=2,
                    "fund window");
                Check(r.Parts.Count==(r.Issued>0?3:0) && r.Parts.Sum(p=>p.Amount)==r.Issued,"instalments");
                for(int j=0;j<r.Parts.Count;j++){
                    var p=r.Parts[j];
                    Check(p.Paid>=0 && p.Paid<=p.Amount && Epoch.AddDays(p.Due)==Epoch.AddDays(r.IssuedOn).AddYears(j+1),
                        "fund maturity");
                }
            }
        }
        static void Fund17()
        {
            VerifyFund17(c);
            var b=c.Fund16;
            Check(fundCursor<=b.Journal.Count,"fund history truncated");
            for(int i=fundCursor;i<b.Journal.Count;i++){
                var e=b.Journal[i];
                long peer=0;
                if(e.Source!="seed"){
                    var a=c.Accounts[e.Team].Journal;
                    var post=a.Last(x=>x.Trace65.Id==e.CashId);
                    peer=post.Net;
                    Check(post.Day==e.Day && post.Trace65.Contract==e.Contract && post.Trace65.Source==e.Source,
                        "fund linked contract");
                    if(e.Source=="league")Check(e.Amount==(peer+e.Amount)*15/100 && peer==post.League,"retained 15%");
                    else Check(e.Amount==-peer,"fund opposite cash");
                    if(e.Source=="issue16")Check(a.Where(x=>x.Trace65.WageFund16==e.Contract && x.Day==e.Day)
                        .Sum(x=>x.Salary)==-e.Amount,"targeted wage payment");
                }
                Audit17("posting",e.Id,e.Day,e.Team,e.Source,e.Amount,peer,e.Contract);
            }
            fundCursor=b.Journal.Count;
            foreach(var r in b.Requests.Where(r=>r.Day==c.Day || r.Decision==c.Day-1 || r.IssuedOn==c.Day ||
                r.IssuedOn==c.Day-1 || c.Date.AddDays(1).Day==1))
                Audit17("request",r.Team,r.Year,r.Day,r.Decision,r.PayDay,r.IssuedOn,r.Asked,r.Gap,r.Backing,r.Approved,
                    r.Reserved,r.Issued,r.Parts.Sum(p=>p.Amount-p.Paid),r.Repeat);
            Audit17("fund",Get(b,"Cash"),Get(b,"Reserved"),Get(b,"Free"),Get(b,"Receivable"));
        }
        static void Membership17()
        {
            int y=c.SeasonYear;
            var f=c.Leagues.Seasons.Single(x=>x.Year==y);
            var domestic=f.K.Concat(f.V).Concat(f.Paused16).OrderBy(t=>t);
            Check(domestic.SequenceEqual(Enumerable.Range(0,52)) && c.Playing().Count()==84-f.Paused16.Length,"membership");
            if(c.Day==August(y)){
                foreach(int t in c.Offices().OrderBy(x=>x)){
                    var a=c.Accounts[t];
                    Audit17("member",t,Hockey.Clubs[t],c.LeagueName7(t),c.Money(t),a.Debt,a.Unpaid73,
                        Call(c,"FundDebt16",t),a.Accrued,c.Finance65[t].Key);
                }
                if(y>2026 && !c.Dynamic()){
                    var prior=c.Leagues.Seasons.Single(x=>x.Year==y-1);
                    Check(prior.K.OrderBy(x=>x).SequenceEqual(f.K.OrderBy(x=>x)) &&
                        prior.V.OrderBy(x=>x).SequenceEqual(f.V.OrderBy(x=>x)),"fixed league changed");
                }
            }
            var days=new[]{new DateTime(y+1,1,15),new DateTime(y+1,3,1),new DateTime(y+1,3,15),new DateTime(y+1,4,15)};
            int stage=days.Count(d=>d<=c.Date);
            var r=c.Leagues.Reviews.SingleOrDefault(x=>x.Year==y);
            if(y==legacyYear){Check(r==null,"retrospective decision");return;}
            Check((r?.Stage??0)==stage,"hearing date");
            if(!days.Contains(c.Date))return;
            Check(r.Cases.Select(v=>v.Team).OrderBy(x=>x).SequenceEqual(Enumerable.Range(0,52)),"hearing coverage");
            foreach(var v in r.Cases){
                Audit17("hearing",v.Team,stage,v.Rank,v.Arrears,v.Plan,v.Funds,v.CanV,v.Ready,v.Offered,
                    v.Finance16?.Principal,v.Finance16?.Past,v.Finance16?.PlanOk,v.Finance16?.Crisis,
                    r.Plan==null?"":r.Plan.K.Contains(v.Team)?"КХЛ":r.Plan.V.Contains(v.Team)?"ВХЛ":"Приостановлен",v.Decision);
            }
        }
    }
}
