using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal Order DomesticQuoteRc4(Player p)
        {
            return Order.Local(this,"offer",p.Id).Terms(p.Team,Quote(p,Club,false,2,1,0).Ask,2,1,
                Quote(p,Club,true,2,1,0).Ask).Confirmed();
        }
    }

    internal static partial class ReviewRc4
    {
        const string Target="nhl:8482177", Reserve="nhl:8483567", Domestic="sko";
        static void Privacy()
        {
            var people=CoopChecks.People(2);
            people[0].Club=1;
            people[1].Club=0;
            string file=Path.Combine(Home,"fixture.hcoop");
            using(var s=Session.Create(file,2,false,people,4204))
            {
                Require(!s.Lan,"in-memory session only");
                var c=s.Model;
                c.Day=3;
                c.AsManager(0,()=>CentreGap(c));
                Saves.Write(c,file);
            }
            Pair(file,people[1].Pin,"before");
            using(var s=Session.Load(file))
            {
                var a=s.Enter(1,people[1].Pin);
                var card=s.Handle(a,new Query{Kind="card",Target=Domestic}).Card;
                var plan=card.Options36.First(x=>!x.Deep && x.Issue==null);
                CoopChecks.Send(s,a,Order.Make(CoopChecks.See(s,a),"scout",Domestic).With(plan.Index));
                var c=s.Model;
                c.Day=plan.Due;
                c.AsManager(0,()=>c.ScoutMorning36());
                Saves.Write(c,file);
            }
            Pair(file,people[1].Pin,"after");
        }

        static void Pair(string source,string pin,string stage)
        {
            string Inspect(bool high,out string visible)
            {
                string copy=Path.Combine(Home,stage+(high?"-high":"-low")+".hcoop");
                File.Copy(source,copy);
                using(var s=Session.Load(copy))
                {
                    var c=s.Model;
                    var a=s.Enter(1,pin);
                    var p=c.FindPro(Domestic);
                    string opinion=null;
                    c.AsManager(0,()=>{
                        c.RatingBand36(p,out int lo,out int hi);
                        // Same report state on both copies. Only this in-memory rating is varied.
                        p.Overall=high?hi:lo;
                        opinion=c.CoachOpinion(p);
                        Console.WriteLine($"{stage} {p.Id} {c.Date:yyyy-MM-dd} {c.Rating36(p)} fit {c.VisibleFit(p)} {opinion}");
                    });
                    var card=s.Handle(a,new Query{Kind="card",Target=p.Id}).Card;
                    Require(card.Opinion23==opinion && (card.Reports23!=null)==(stage=="after"),"local and second manager agree");
                    card.Opinion23=null;
                    visible=Wire.Json().Serialize(card);
                    return opinion;
                }
            }
            var first=Inspect(false,out string va);
            var second=Inspect(true,out string vb);
            Require(va==vb,"identical serialized card except opinion "+stage);
            Require(first==second && first.Contains("Ориентировочное место") && first.Contains("совместимость"),
                "no hidden tie breaker in either opinion "+stage);
        }

        static void CentreGap(Career c)
        {
            foreach(var x in c.Players.Where(x=>x.Team==c.Club && x.Position=="Нападающий"))
                if("123".Contains(c.Map419(x,c.Club)[1]))x.ReturnDay=35;
        }

        static Order Terms(Career c,MarketRow85 r)
        {
            var o=Order.Local(c,"intl85",r.Id);
            o.Amount=r.Wage;o.Years=r.Years;o.Role=r.Role;o.Fee=r.Fee;
            return o;
        }

        static void Coach()
        {
            var start=Start();
            start.Day=3;
            start.BargainingSeed=4204;
            CentreGap(start);
            Saves.Write(start,Slot("centre"));
            string body=null, advice=null, local=null;
            foreach(string mode in new[]{"space","cap","cash"})
            {
                var c=Saves.Read(Slot("centre"));
                int t=c.Club;
                var p=c.FindPro(Reserve);
                var q=c.FindPro(Domestic);
                // Simulate an existing payroll obligation or a cash shortage. No player contract changes.
                if(mode=="cap") c.OtherPayroll[t]+=57;
                if(mode=="cash") c.Cash[t]=0;
                c.CoachMail62();
                var msg=c.Inbox.Last(c.IsRequest62);
                var r=c.InternationalRow85(p,t);
                var why=c.CanClose85(p,t,r.Fee,r.Wage,r.Years,r.Role,false,c.Date.AddDays(2));
                Console.WriteLine($"{mode} {c.Date:yyyy-MM-dd} payroll {c.OtherPayroll[t]} cash {c.Money(t)/1e6}, cap {c.Limits41(t).Cap/1e6}/{c.Limits41(t,registered:true).Cap/1e6} of {c.Cap73(t)} next {c.FutureCap41(t,2027)/1e6} fee {r.Fee} wage {r.Wage} term {r.Years} offer {r.CanOffer} close {why??"yes"}");
                Require(r.CanOffer && r.Fee==4 && r.Wage==21 && r.Years==2 && (mode=="space" ? why==null :
                    why!=null && why.Contains(mode=="cap"?"21 млн ₽ под потолком":"компенсацию")), "cash and cap checked at submission");
                if(mode=="space"){
                    var main=c.FindPro(Target);
                    var active=c.InternationalRow85(main,t);
                    string stop=c.CanClose85(main,t,active.Fee,active.Wage,active.Years,active.Role,false,c.Date.AddDays(2));
                    Require(active.CanOffer && stop!=null && stop.Contains("25 млн") && c.CoachOpinion(main).Contains("международном рынке") && !c.CoachOpinion(main).Contains("вратарь-легионер"),
                        "RC4 "+main.Name+" "+main.Id+" "+c.CoachOpinion(main)+" / "+stop);
                    Console.WriteLine($"{p.Name} {p.Id} {c.CoachOpinion(p)}\n{q.Name} {c.CoachOpinion(q)}");
                }
                if(body==null){body=msg.Body;advice=c.CoachOpinion(p);local=c.CoachOpinion(q);Console.WriteLine(body);}
                Require(msg.Body==body && body.Contains("0 из 4") && string.IsNullOrEmpty(msg.PlayerId) &&
                    c.CoachOpinion(p)==advice && c.CoachOpinion(q)==local,"same need and opinions, no external ID");
                int index=mode=="space"?0:mode=="cap"?2:1;
                c.Respond(msg,Career.Answers62[index]);
                Require(!string.IsNullOrEmpty(msg.Resolution) && !c.InternationalBids85.Any(),"reply only: "+msg.Resolution);
                long cash=c.Money(t);
                int old=p.Team;
                var a=Decision231.Local(c,Terms(c,r));
                Require(a.Ok==(why==null) && (a.Ok || a.Text==why && !c.InternationalBids85.Any()),"order "+a.Ok+" "+a.Text);
                if(a.Ok){
                    var b=c.InternationalBids85.Single();
                    var cancel=Decision231.Local(c,Order.Local(c,"cancel85",b.Id));
                    Require(cancel.Ok && !c.InternationalBids85.Any(),"withdraw");
                }
                Require(c.Money(t)==cash && p.Team==old,"no payment or transfer");
                var domestic=c.DomesticQuoteRc4(q);
                var block=c.BidIssue41(q,t,domestic.Amount,2,0,domestic.Fee);
                int seller=q.Team;
                var outcome=Decision231.Local(c,domestic);
                Console.WriteLine($"Domestic {q.Id}, wage {domestic.Amount}, fee {domestic.Fee}, check {block??"ok"} / {outcome.Ok} {outcome.Text}");
                Require(domestic.Amount==58 && domestic.Fee==39 && block!=null && !outcome.Ok && outcome.Text==block && q.Team==seller && c.Money(t)==cash,"refused domestic terms leave registration and funds intact");
                if(index==1){c.Day+=14;c.CoachMail62();Require(c.Inbox.Count(c.IsRequest62)==2,"reminder after 14 days");}
            }
        }
    }
}
