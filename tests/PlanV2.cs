using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static class PlanV2
    {
        internal static void Run()=>Career.CheckPlanV2();
    }

    public partial class Career
    {
        internal static void CheckPlanV2()
        {
            var c=Fresh15(0);int t=4;
            var s=c.SnapshotFor62(t);
            // Synthetic shortlist. Hold everyone else fixed and vary only the budget.
            var wings=c.Players.Where(x=>x.Team!=t && x.Position=="Нападающий").GroupBy(x=>x.Team)
                .Select(g=>g.First()).Take(2).ToArray();
            var defender=c.Players.First(x=>x.Team!=t && x.Position=="Защитник" && wings.All(w=>x.Team!=w.Team));
            LegV2 leg(Player p,int slot,int wage,double score)
            {
                var m=new Move62{Kind="покупка",Add=p,Value=score};
                var bid=new LegV2{Move=m,Slot=slot,Score=score,Current=wage,Payroll=wage};
                bid.Cap[0]=bid.Cap[1]=wage;
                bid.Fill[0]=bid.Fill[1]=1;
                return bid;
            }
            var top=leg(wings[0],1,36,13);
            var second=leg(wings[1],1,16,11);
            var blue=leg(defender,3,24,12);
            var cap=new EnvelopeV2{Cash=100,Wages35=.12};
            cap.Room[0]=cap.Room[1]=40;
            Check17(cap.Fits(top) && !cap.Fits(top,blue) && cap.Fits(second,blue),"two needs under one ceiling");
            var calendar=new CashCalendar18{Until=90};
            var sheet=new Payroll18{Year=s.Year,Days=365,Vacancies=3000000};
            sheet.Missing[2]=1;calendar.Sheets.Add(sheet);
            top.Move.Wage=second.Move.Wage=3;
            calendar.Low=0;
            Check17(!c.PairRoom18(t,calendar,top,second),"cannot credit one opening twice");
            calendar.Low=1000000;
            Check17(c.PairRoom18(t,calendar,top,second),"one remaining wage fits");
            top.Move.Wage=second.Move.Wage=0;
            cap.Room[1]=39;
            Check17(!cap.Fits(second,blue),"second year binds");
            cap.Room[1]=40;
            cap.Missing[0,0]=1;
            Check17(!cap.Fits(second,blue),"keeper minimum protected");
            cap.Missing[0,0]=0;
            var even=leg(wings[0],1,0,9);
            even.Move.Give=defender;even.Leave[1]=1;
            cap.Room[1]=0;
            Check17(!cap.Fits(even),"salary-neutral swap still needs a replacement defender");
            cap.Room[1]=40;
            cap.Cash=4;
            Check17(!cap.Fits(second,blue),"near salary cash protected");
            cap.Cash=100;
            var asset=s.Roster.First();
            second.Move.Give=blue.Move.Give=asset;
            Check17(!cap.Fits(second,blue),"outgoing asset counted once");
            second.Move.Give=blue.Move.Give=null;
            string pair(double room,bool reverse)
            {
                cap.Room[0]=cap.Room[1]=room;
                var all=new List<LegV2>{top,second,blue};
                if(reverse)all.Reverse();
                var options=all.Select(x=>x.Move).ToList();
                foreach(var m in options){m.NextV2=null;m.Reason="";}
                c.PairChoicesV2(s,options,all,cap,4);
                var best=c.Pick17(t,options,false);
                var following=best.NextV2;
                Check17(following!=null && (best==blue.Move || following==blue.Move) &&
                    (room<60?best==second.Move || following==second.Move:best==top.Move || following==top.Move),
                    "partner changes with room");
                return best.Add.Id+"/"+following.Add.Id;
            }
            var tight=pair(40,false);
            Check17(tight==pair(40,true),"stable joint choice");
            Console.WriteLine("PlanV2: 40 -> "+tight+"; 60 -> "+pair(60,false));

            // The one healthy goalie must not be a trade chip. A shortlist can legally be empty.
            var isolated=Fresh15(0);
            var keepers=isolated.Players.Where(p=>p.Team==t && !p.InSystem && Keeper42(p)).ToArray();
            Check17(keepers.Length>=2,"keeper control");
            foreach(var k in keepers)k.ReturnDay=isolated.Day+35;
            keepers[0].ReturnDay=isolated.Day;
            isolated.Changed62(t);
            var shallow=isolated.SnapshotFor62(t);
            var only=shallow.Roster.Single(p=>Keeper42(p) && p.ReturnDay<=isolated.Day);
            Check17(!isolated.CanSpare62(shallow,only),"do not give up the sole healthy goalkeeper");
            var external=isolated.Players.First(p=>p.Team<0 && !p.Retired && Keeper42(p));
            var emergency=new Move62{Kind="свободный агент",Add=external,Value=1};
            var wait=new Move62{Kind="ждать",Value=4};
            var one=new[]{wait,emergency};
            Check17(isolated.Pick17(t,one,true)==emergency && isolated.Pick17(t,one.Reverse(),true)==emergency,
                "one available goalie when the net is empty");
            long balance=isolated.Money(t);
            var impossible=new List<Move62>{wait,new Move62{Kind="свободный агент",Add=external,Value=20,
                Wage=70,Years=2,Fee=100000}};
            isolated.JointV2(shallow,impossible);
            Check17(impossible.Count==1 && isolated.Pick17(t,impossible,false)==wait && isolated.Money(t)==balance &&
                !isolated.AgentOffers.Any(o=>o.Club==t),"no affordable move, wait without spending");
            Console.WriteLine("PlanV2: protected sole keeper, unique emergency candidate, no affordable offer");

            // Controlled refusal, then ordinary scout-board candidates, registration and actual bid.
            foreach(int team in c.Playing16.Where(i=>!c.Managed(i) && !Nhl82.Is(i) && !c.Lower7(i)).OrderBy(i=>i))
            {
                // This is a controlled refusal test. Fund the calendar as well
                // as the 35-day window, leaving 100m for a live alternative.
                var budget=c.Calendar18(team);
                if(budget.Free<100000000)
                {
                    c.Adjust14(team,budget.Reserve+100000000);
                    c.Changed62(team);
                }
                var snap=c.SnapshotFor62(team);
                if(c.Office62(team).Board17.Crisis || snap.Cash17.Danger || c.AgentOffers.Any(o=>o.Club==team))continue;
                foreach(var p in c.ScoutBoard36(team).Where(x=>x.Team<0 && !x.Relief && !x.Retired && x.ReturnDay<=c.Day &&
                    c.Domestic82(team,x) && c.Eligible17(team,x)).OrderBy(x=>x.Id,StringComparer.Ordinal).Take(24))
                {
                    int slot=c.VacancyV2(snap,p);
                    if(!c.CoversV2(team,p,slot))continue;
                    var m=c.Free62(snap,p);
                    if(m==null)continue;
                    var leader=snap.Needs.Slot.Where(x=>x.Value==slot && x.Key.Wage>=m.Wage && x.Key.NextTerm41==0 &&
                        (x.Key.Overall>=78 || Promised42(x.Key)>=1)).OrderByDescending(x=>x.Key.Wage).Select(x=>x.Key).FirstOrDefault();
                    if(leader==null || !c.EnvelopeForV2(snap).Fits(c.PriceV2(snap,m)))continue;
                    leader.ContractEnd41=c.SeasonYear+1;
                    leader.Usage42=new RoleUse42{Club=team,Misses=2};
                    c.Changed62(team);
                    snap=c.SnapshotFor62(team);
                    c.RefusedLeaderV2(snap);
                    var brief=c.BriefV2(team);
                    Check17(brief!=null && brief.Lost==leader.Id && brief.Slot==slot && !c.ExtensionsV2(snap,false).Any(x=>x.Add==leader),"refused renewal");
                    // Artificially equal sporting assessments isolate the effect of the brief.
                    m.Value=5;
                    var stay=new Move62{Kind="состав",Value=5.5};
                    var choices=new List<Move62>{stay,m};
                    c.JointV2(snap,choices);
                    Check17(c.Pick17(team,choices,false)==m && m.Wage<=brief.Limit,"matching alternative beats waiting");
                    int before=c.Transactions41.Count;
                    long money=c.Money(team);
                    Check17(c.Execute62(team,m) && !c.Execute62(team,m),"submit once");
                    var offer=c.AgentOffers.Single(x=>x.Club==team && x.PlayerId==p.Id);
                    Check17(offer.Wage==m.Wage && c.Money(team)==money && c.Transactions41.Count==before,
                        "unanswered offer has not spent cash or signed a contract");
                    var copy=Reload15(c,"plan-v2-pending");
                    Check17(copy.BriefV2(team)?.Lost==leader.Id && copy.AgentOffers.Count(x=>x.Club==team &&
                        x.PlayerId==p.Id && x.Wage==offer.Wage && x.Due==offer.Due)==1,"brief and open bid reloaded");
                    Console.WriteLine("PlanV2: club "+team+" lost "+leader.Id+" slot "+slot+" limit "+brief.Limit+
                        " bid "+p.Id+" wage "+offer.Wage+" due "+offer.Due+" cash delta "+(c.Money(team)-money));
                    while(c.Day<offer.Due){c.Advance();copy.Advance();}
                    c.Validate65();copy.Validate65();
                    var award=c.Transactions41.Skip(before).FirstOrDefault(d=>d.Player==p.Id);
                    Check17(award!=null && award.Buyer==team && award.Wage==offer.Wage && c.BriefV2(team)==null &&
                        Products17(c)==Products17(copy) &&
                        !c.AgentOffers.Any(x=>x.PlayerId==p.Id && x.Club==team) &&
                        c.BriefV2(team)?.Lost==copy.BriefV2(team)?.Lost,"same outcome after load");
                    Console.WriteLine("PlanV2: settlement day "+c.Day+" buyer "+(award?.Buyer.ToString()??"none")+
                        " signed wage "+(award?.Wage??0)+" brief "+(c.BriefV2(team)!=null));
                    return;
                }
            }
            throw new InvalidOperationException("No eligible live alternative for refusal test.");
        }
    }
}
