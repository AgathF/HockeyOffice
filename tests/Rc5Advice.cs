using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Rc5Advice
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        [STAThread] static int Main()
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                var home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                if(string.IsNullOrEmpty(home))throw new InvalidOperationException("Run the isolated RC5 study.");
                var members=CoopChecks.People(3);
                members[0].Club=0;
                members[1].Club=NhlRules82.Team("CHI");
                members[2].Club=Registry7.Lower.First();
                using(var session=Session.Create(Path.Combine(home,"advice.hcoop"),3,false,members,4204))
                {
                    var c=session.Model;
                    c.Day=3;
                    var json=Wire.Json();
                    var cash=members.Select(x=>c.Money(x.Club)).ToArray();
                    Check(!session.Lan && !json.Serialize(Projection.Public(c)).Contains("Advice86"),"private advice only");
                    for(int i=0;i<3;i++)
                    {
                        int t=members[i].Club;
                        var view=CoopChecks.See(session,session.Enter(i,members[i].Pin));
                        c.AsManager(t,()=>{
                            var recommendations=c.StaffShortlist86();
                            Check(recommendations.Length>0 && recommendations.Length<=3 &&
                                recommendations.All(x=>c.ScoutTarget36(x.Id)!=null && x.Reason.Contains("совместимость") &&
                                    x.Terms.Contains("Бюджет") && x.Terms.Contains(Nhl82.Is(t)?"USD":"₽")) &&
                                json.Serialize(view.Sport.Advice86)==json.Serialize(recommendations),
                                Hockey.Clubs[t]+" · "+string.Join(" / ",recommendations.Select(x=>x.Id+" "+x.Route)));
                            var pool=c.StaffPool86().ToArray();
                            Check(pool.Any(x=>Nhl82.Is(x.Team)) && pool.Any(x=>x.Team>=0 && c.Lower7(x.Team)) &&
                                pool.Any(x=>x.Team>=0 && !Nhl82.Is(x.Team) && !c.Lower7(x.Team)) && pool.Any(x=>x.Team<0),
                                "KHL/VHL/NHL/free agents visible to "+t);
                            if(Nhl82.Is(t))
                            {
                                var right=c.StaffLeadFor86(c.FindPro("vhl37799"));
                                Check(right.Route=="Права НХЛ" && right.Terms.Contains("отдельно") &&
                                    right.Terms.Contains("≈"),right.Text);
                                var active=c.Players.First(x=>Nhl82.Is(x.Team) && x.Team!=t && !x.Relief);
                                Check(c.StaffLeadFor86(active).Route=="Обмен НХЛ","no cash purchase inside NHL");
                            }
                        });
                    }
                    c.AsManager(0,()=>{
                        var p=c.FindPro("nhl:8483567");
                        var row=c.StaffLeadFor86(p);
                        var proposal=c.InternationalRow85(p,c.Club);
                        Check(c.Reserve82.Contains(p) && !row.Conditional && proposal.Fee>0 && proposal.Wage>0 &&
                            row.Terms.Contains(proposal.Wage+" млн ₽ за сезон × "+proposal.Years) &&
                            row.Terms.Contains(ClubMoney86.Amount(0,Career.Cost85(0,proposal.Fee))),row.Text);
                        c.OtherPayroll[0]+=57;
                        var limit=c.StaffLeadFor86(p);
                        c.OtherPayroll[0]-=57;
                        Check(limit.Conditional && limit.Terms.Contains("потолком"),"rechecked registration · "+limit.Terms);
                        int original=c.Cash[0];c.Cash[0]=0;
                        var blocked=c.StaffLeadFor86(p);
                        c.Cash[0]=original;
                        Check(blocked.Conditional && blocked.Terms.Contains("компенсацию"),"rechecked cash · "+blocked.Terms);
                        var target=c.FindPro("sko");
                        c.RatingBand36(target,out int low,out int high);
                        int actual=target.Overall;
                        target.Overall=low;
                        string a=c.StaffLeadFor86(target).Reason+c.CoachOpinion(target);
                        target.Overall=high;
                        string b=c.StaffLeadFor86(target).Reason+c.CoachOpinion(target);
                        target.Overall=actual;
                        Check(a==b && low<high,"no hidden tie breaker in role advice");
                        foreach(var centre in c.Players.Where(x=>x.Team==0 && x.Position=="Нападающий" &&
                            "123".Contains(c.Map419(x,0)[1])))centre.ReturnDay=35;
                        var options=c.StaffShortlist86();
                        Check(options.Length>0 && options.All(x=>x.Reason.Contains("центр нападения") &&
                            x.Reason.Contains("0 из 4")) && options.Any(x=>!x.Conditional),
                            "centre gap · "+string.Join(" / ",options.Select(x=>x.Id+" "+x.Route+" "+x.Reason)));
                    });
                    Check(cash.SequenceEqual(members.Select(x=>c.Money(x.Club))) && !c.InternationalBids85.Any() &&
                        !c.AgentOffers.Any() && !c.LeagueBids24.Any(),"no payments or bids from consultation");
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
