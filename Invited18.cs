using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        static decimal TrialCost18(decimal salary,bool whole=false)=>StaffPay30.Up(salary*InterimLimitV2/365m,whole);

        // Only an unattached specialist can take a short job. An outside
        // employer requires the normal transfer with its fee and approvals.
        bool FreeForTrial18(StaffCandidate p)
        {
            if(p==null || Pensioned19(p.Name) || p.Role<0 || p.Role>2 || !Named18(p.Name) || Grade(p)<72)return false;
            if(p.Origin!=null)
            {
                string origin=MarketOrigin(p);
                if(origin!="Свободен" && origin!=StaffPool18.Break)return false;
            }
            return !StaffDeals.Any(d=>d.Name==p.Name) && !StaffBids23.Any(x=>x.Name==p.Name);
        }

        decimal TrialRate18(StaffCandidate p,int team=-1)
        {
            int t=team<0?Club:team;
            decimal quote=Request23(p,null,t)*(p.Role==0?1:2);
            return World73 && Lower7(t)?Math.Max(4m,quote):quote;
        }

        internal string Deputy18(StaffContract d)
        {
            if(d.Role!=1 && d.Role!=2 || !Named18(d.Name) || Suspended16(d.Club))return "";
            var s=SnapshotFor62(d.Club);
            if(!EligibleTrial18(s,d,out var fit))
                return "Резерв на пост главного · нужна достаточная квалификация, согласие и договор дольше 45 дней.";
            string style=Hockey.Styles[Preferred41(NamedStaff41(d.Name).ActingHeadV2())];
            return "Кандидат в и. о. · "+style+". При вакансии проверим календарь и возможность передать команду на шесть матчей.";
        }

        internal IEnumerable<StaffCandidate> TrialList18(Snapshot62 s)
        {
            var b=Offices62.Find(o=>o.Team==s.Team)?.Board17;
            if(b==null || b.Closed || b.Interim!=null || b.TrialUsed18 || b.EarlyExitV2!=null ||
                Post23(s.Team,0)!=null || Suspended16(s.Team) || TrialDateV2(s.Team,Day+InterimLimitV2,s.Games)<=Day)
                return Enumerable.Empty<StaffCandidate>();
            return PeopleMarket.Where(FreeForTrial18)
                .GroupBy(p=>PersonKey18(p.Name)).Select(group=>group.First())
                .Where(p=>StaffAvailability232(s.Team,p,null)==null)
                .Select(p=>new{Person=p,Fit=BenchScore62(s,p.ActingHeadV2()),Annual=TrialRate18(p,s.Team)})
                .Where(x=>x.Fit>=68 && x.Annual<=StaffMax232)
                .OrderByDescending(x=>x.Fit-(.06+.001*Office62(s.Team).Manager.Thrift)*(double)x.Annual)
                .ThenBy(x=>x.Person.Name,StringComparer.Ordinal).Select(x=>x.Person);
        }

        internal ClubResult232 Invite18(ClubActor232 actor,StaffCandidate p,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var b=Offices62.Find(o=>o.Team==t)?.Board17;
                if(b==null || b.Closed || b.Interim!=null || b.TrialUsed18 || b.EarlyExitV2!=null ||
                    Post23(t,0)!=null || Suspended16(t) || StaffBids23.Any(x=>x.Team==t && x.Role==0))
                    return Denied232("Пост занят, есть заявка или пробный срок уже использован.");
                if(!FreeForTrial18(p) || StaffAvailability232(t,p,null)!=null)
                    return Denied232("Кандидат недоступен для временной работы.");
                var s=SnapshotFor62(t);
                int end=Day+InterimLimitV2;
                int due=TrialDateV2(t,end,s.Games);
                if(due<=Day || BenchScore62(s,p.ActingHeadV2())<68)
                    return Denied232("Недостаточно матчей или не подходит система тренера.");
                decimal annual=TrialRate18(p,t),advance=TrialCost18(annual,Nhl82.Is(t));
                long cost=StaffPay30.Cash(advance);
                if(Limited20(t) && Room20(t,AnnualWages(t),cost,cost) is string limit20)return Denied232(limit20);
                if(Available14(t)<cost)return Denied232(PaymentShortage(t,"пробный срок",cost));
                if(advance<=0 || annual>StaffMax232 || !CanPayStaff62(s,advance))
                    return Denied232("На пробный срок нужно "+ClubMoney86.Cash(t,cost)+". Причина отказа — "+
                        (StaffBlock18(s,advance)??"недостаточно свободных средств")+".");
                int target=6+(b.Target<=6?1:0);
                string text=p.Name+" · "+Hockey.Styles[Preferred41(p)]+". До "+DateOf(due)+
                    $" набрать {target} очк. за шесть матчей. Гарантия за 45 дней — "+ClubMoney86.Amount(t,cost)+
                    " сразу, без возврата. При утверждении доплата "+ClubMoney86.Amount(t,StaffPay30.Cash(annual)-cost)+
                    " за договор до "+DateOf(Day+365)+".";
                return Plan232(text,()=>{
                    // Annual salary is the quoted rate. The only cash outflow
                    // before approval is the non-refundable pro-rated advance.
                    StaffDeals.Add(new StaffContract{Name=p.Name,Role=0,Club=t,Salary=annual,Until=end,Previous=70});
                    if(p.Origin!=null && !ReleasedOutside.Contains(p.Name))ReleasedOutside.Add(p.Name);
                    Post(t,new ClubEntry{Day=Day,StaffCost=cost,Description="И. о. · оплата пробы · "+p.Name});
                    b.TrialUsed18=true;
                    b.Vacancy18=null;
                    b.Interim=new InterimV2{Name=p.Name,Role=-1,FirstGame=s.Games,Until=end,
                        ByManager=!actor.Automatic,Vacancy=true,Advance=advance,Fine30=!Nhl82.Is(t)};
                    HeadMoves++;
                    Accounts[t].LastBoardReview=Day;
                    ChangeCoach17(t);
                    SetTrialV2(s,due);
                    Record17(t,"назначение и. о.",text,p.Name,-cost);
                    Log("В клубе «"+Hockey.Clubs[t]+"» временно возглавил команду "+p.Name+".");
                },-cost,due);
            });
        }

        bool TryInvite18(Snapshot62 s)
        {
            int t=s.Team;
            if(Managed(t) || Available14(t)<100000L)return false;
            foreach(var p in TrialList18(s))
            {
                var result=Invite18(Computer232(t),p,true);
                if(!result.Applied)continue;
                s.Low-=result.Cost/1e6;
                return true;
            }
            return false;
        }
    }

    internal sealed partial class ClubBoard23
    {
        void Invitations18()
        {
            if(c.Suspended16(t))return;
            var snapshot=c.SnapshotFor62(t);
            int count=Page.Rows.Count;
            foreach(var p in c.TrialList18(snapshot))
            {
                var quote=c.Invite18(actor,p,false);
                string detail=Join(StaffPool18.Background(p),StaffCandidate.Roles[p.Role]+" · "+
                    Career.Specialty41(p)+" · "+c.Grade(p)+"/100",quote.Text);
                var row=Row(detail,"Пригласить и. о.",p.Name,quote.Ok?Date(quote.Until):"—",
                    quote.Ok?StaffPay30.Text(quote.Cost/1000000m):"—",quote.Ok?"6 игр":"Нет покрытия");
                if(quote.Ok)Offer(row,"invite-"+Id(p.Name+"|"+p.Role+"|"+quote.Cost+"|"+quote.Until),
                    "Пригласить",(v,apply)=>c.Invite18(actor,p,apply));
            }
            if(count==Page.Rows.Count)
                Row("Нужны шесть матчей регулярки за 45 дней и согласие свободного тренера. Повторная проба до нового сезона недоступна. Постоянные договоры можно предложить на рынке штаба.",
                    "Пригласить и. о.","Нет вариантов");
        }
    }

    internal partial class Office
    {
        bool StaffFilter18(int index,StaffCandidate p,StaffContract job,string origin,bool trial)
        {
            switch(index)
            {
                case 1:return job==null && p.Role==0 && (p.Origin==null || origin=="Свободен");
                case 2:return job==null?origin=="ВХЛ":game.Lower7(job.Club);
                case 3:return job==null?origin=="НХЛ":Nhl82.Is(job.Club);
                case 4:return job==null && game.MovePremium(p)!=0 && origin!="НХЛ";
                case 5:return job!=null && !Nhl82.Is(job.Club) && !game.Lower7(job.Club);
                case 6:return p.FromId!=null;
                case 7:return job==null && origin==StaffPool18.Break;
                case 8:return job==null && origin=="МХЛ" && p.Role==0;
                case 9:return trial;
                default:return true;
            }
        }

        void ConfirmTrial18(IWin32Window owner,ClubRow23 row,TextBox details)
        {
            var order=Order.ClubLocal231(game,row.Key,new int[6]);
            ClubResult232 Quote()=>ClubBoard23.Decision232(game.Local232(),row.Key,order.ClubFields231(),false);
            var quote=Quote();
            if(!quote.Ok){details.Text=quote.Text;return;}
            Desk14.Ask(owner,"Временный главный тренер",quote.Text+"\r\n\r\nПодтвердить назначение?",
                ()=>details.Text=Decide231(order),()=>{
                    var fresh=Quote();
                    return fresh.Ok && fresh.Text==quote.Text && fresh.Cost==quote.Cost;
                });
        }
    }
}
