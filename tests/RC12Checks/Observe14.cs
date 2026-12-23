using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Test assembly only. Never issue an order, change a player or apply a hypothetical lineup.
    public partial class Career
    {
        internal Player[] Signed14Test(int t)=>Main82(t).ToArray();
        internal Player[] Reserves14Test(int t)=>Subs82(t).ToArray();
        internal bool NorthFree14Test(Player p)=>NhlMarket82(p);
        internal IEnumerable<Fixture> LowerCalendar14Test(int y)
        {
            var field=FieldFor7(y);
            if(field.Custom)
                return field.Lower.Select(f=>new Fixture{Day=August(y)+f.Day,Home=f.Home,Away=f.Away});
            return VhlSource41.Dates.Select(r=>VhlFixture41(r,y)).Select(f=>new Fixture{
                Day=f.Day,Home=Registry7.VSlot(f.Home),Away=Registry7.VSlot(f.Away)});
        }
        internal int[] Availability14Test(int t)
        {
            var a=(Lower7(t)?Eligible73(t).Where(p=>p.LastFarmGame!=Day &&
                (p.AffiliateId==0 || p.AssignedDay<Day)):Players.Where(p=>p.Team==t && !p.Retired))
                .Where(p=>p.ReturnDay<=Day).ToArray();
            return new[]{a.Count(Keeper42),a.Where(p=>!Keeper42(p)).Select(ForeignQuota.Key).Distinct().Count()};
        }
    }

    internal static partial class Rc12CareerStudy
    {
        static void AdvanceObserved14()
        {
            // Use the built-in "advance to date" stop. Resume the same slate immediately.
            // There is no opportunity for an order, save or intervention between the calls.
            c.AdvanceToward(c.Day+1);
            if(!c.PendingFixtures)return;
            foreach(var f in c.NhlToday82())
                foreach(int t in new[]{f.Home,f.Away})North14(t,c.NhlStage82(f),"before");
            c.Advance();
            Check(!c.PendingFixtures,"Unfinished slate");
        }

        static void North14(int t,int stage,string phase)
        {
            var b=c.NhlPayroll82.Single(z=>z.Team==t);
            var main=c.Signed14Test(t);var reserve=c.Reserves14Test(t);
            var healthy=main.Where(p=>p.ReturnDay<=c.Day && p.WaiverUntil==0).ToArray();
            var n=c.North12(t);
            int y=NhlRules82.Year(c.Date);
            long cost=0;
            bool summer=c.Date<NhlRules82.Filing(y);
            string issue=stage>1 && phase=="before"?c.PlayoffIssue82(t,out cost):c.CheckRegistration82(t);
            Row("audit14",c.Day,"nhl",t,phase,stage,b.Filed,main.Length+reserve.Length,n.Active,c.Max12(),
                healthy.Count(p=>p.Position=="Вратарь"),healthy.Count(p=>p.Position=="Защитник"),
                healthy.Count(p=>p.Position=="Нападающий"),n.Used,n.Limit(y),n.Floor,NhlRules82.Lower(y),n.Relief,
                n.Exception,n.Carry,n.Cash,string.Join("|",b.Exempt),issue,cost,NhlRules82.Upper(y)-n.Carry,
                main.Count(p=>p.WaiverUntil>c.Day),reserve.Count(p=>p.Position=="Вратарь" && p.ReturnDay<=c.Day),
                main.Count(p=>p.ReturnDay==c.Day && c.Day>0),summer,n.SummerCharge,NhlRules82.SummerLimit(y),
                string.Join("|",main.Select(p=>p.Id).OrderBy(s=>s,StringComparer.Ordinal)));
        }

        static void Extra14()
        {
            int d=c.Day,y=c.SeasonYear;
            if(d==Career.August(y))
            {
                foreach(int t in c.Offices7)
                {
                    Row("audit14",d,"club",t,Hockey.Clubs[t],c.LeagueName7(t),c.Parent14(t),c.Cap73(t),
                        c.Finance65[t].External,c.Finance65[t].Income,c.Finance65[t].Affiliate);
                    foreach(var p in Active(t))
                        Row("audit14",d,"contract",t,p.Id,p.Wage,p.ContractEnd41,p.NextTerm41,p.NextWage41,p.AgeIn(y),p.Overall);
                }
                foreach(bool north in new[]{false,true})
                {
                    var free=c.Players.Where(p=>p.Team<0 && !p.Retired && !p.Relief && !p.JuniorRights &&
                        c.NorthFree14Test(p)==north).ToArray();
                    Row("audit14",d,"free",north,free.Length,free.Count(p=>p.AgeIn(y)<=22),
                        free.Count(p=>p.Overall>=80),free.Count(p=>p.Position=="Вратарь"));
                }
                if(d>0)
                {
                    foreach(var x in c.Transactions41.Where(z=>z.Day>=Career.August(y-1) && z.Day<d))
                        Row("audit14",d,"deal",x.Day,x.Id,x.Kind,x.Seller,x.Buyer,x.Fee,x.Public5?.Currency,
                            x.Previous,x.Wage,x.End,x.Public5?.FromLeague,x.Public5?.ToLeague,x.Public5?.Manager);
                    foreach(var f in c.Schedule(y-1))Row("audit14",d,"plan",History5.K,f.Day,f.Home,f.Away);
                    foreach(var f in c.NhlSchedule82(y-1))Row("audit14",d,"plan",History5.N,f.Day,f.Home,f.Away);
                    foreach(var f in c.LowerCalendar14Test(y-1))Row("audit14",d,"plan",History5.V,f.Day,f.Home,f.Away);
                }
            }
            foreach(var b in c.NhlPayroll82)North14(b.Team,-1,"end");
            foreach(int t in c.Offices7.Where(t=>!Nhl82.Is(t)))
            {
                var r=c.Limits41(t,registered:true);
                Row("audit14",d,"domestic",t,c.LeagueName7(t),r.Cap,c.Cap73(t)*1000000L,r.Floor,c.Minimum41(t),
                    c.Registration41(t,y).ToString("yyyy-MM-dd"));
            }
            foreach(var i in c.Injuries.Where(i=>i.Day==d))
            {
                var p=c.Players.Concat(c.Farm).Concat(c.Reserve82).FirstOrDefault(q=>q.Id==i.PlayerId);
                Row("audit14",d,"injury",p?.Team,i.ReturnDay-d,p?.Position,i.Source,i.PlayerId);
            }
            foreach(var m in c.MatchesOn(d).Where(x=>x.Period==3 || x.Forfeit))
            {
                var sk=m.SummaryOnly?m.SummaryRoster():m.Squad;
                foreach(int side in new[]{0,1})
                {
                    int t=m.TeamAt(side);
                    var own=sk.Where(p=>p.Side==side).ToArray();
                    var eligible=m.Forfeit?c.Availability14Test(t):new[]{-1,-1};
                    Row("audit14",d,"box",t,m.TeamAt(1-side),m.Stage,m.Score[side],m.Score[1-side],
                        m.OvertimeSeconds>0,m.Shootout,m.MatchPoints?[side],own.Length,own.Count(p=>p.Goalie),
                        own.Sum(p=>p.Goals),own.Sum(p=>p.Shots),own.Sum(p=>p.Saves),own.Sum(p=>p.Against),
                        eligible[0],eligible[1],m.Regulation?[side],m.Forfeit?string.Join(" | ",m.Events.Skip(Math.Max(0,m.Events.Count-12))):"");
                }
            }
            foreach(var m in c.VhlGames.Where(x=>x.Day==d))
            {
                var sk=Sheets24.Unpack(m.Sheet24);
                foreach(int side in new[]{0,1})
                {
                    int t=Registry7.VSlot(side==0?m.Home:m.Away);
                    var own=sk.Where(p=>p.Side==side).ToArray();
                    var eligible=m.Forfeit24?c.Availability14Test(t):new[]{-1,-1};
                    Row("audit14",d,"box",t,Registry7.VSlot(side==0?m.Away:m.Home),m.Stage+1,
                        side==0?m.A:m.B,side==0?m.B:m.A,m.Extra,"","",own.Length,own.Count(p=>p.Goalie),
                        own.Sum(p=>p.Goals),own.Sum(p=>p.Shots),own.Sum(p=>p.Saves),own.Sum(p=>p.Against),
                        eligible[0],eligible[1],"","");
                }
            }
        }

        // Compare an observed segment with ordinary Advance(), without writing a slot.
        static void Direct14(string source,string target)
        {
            var g=Saves.Read(source);
            VerifySourceStateFor14(g,source);
            int to=Saves.Read(target).Day;
            Check(to>g.Day && to-g.Day<=30,"Expected neighbouring points");
            while(g.Day<to)g.Advance();
            VerifySourceStateFor14(g,target);
            Console.WriteLine(Line("PASS direct",g.Day,g.BargainingSeed));
        }

        static void VerifySourceStateFor14(Career g,string source)
        {
            c=g;
            VerifySourceState(source);
            g.Validate65();
        }

        // Separate, single-day read-only use of a copy. No segment or matrix is created here.
        static void Beyond14(string file,string sha)
        {
            Check(Integrated && FileHash(file)==sha,"Wrong final copy");
            c=Saves.Read(file);
            Check(c.Day==Career.August(2030) && !c.PendingFixtures,"Not final");
            VerifySourceState(file);
            c.Validate65();
            Check(HaltReason()==null,"Halt on fourth boundary: "+HaltReason());
            c.Advance();
            Check(c.Day==Career.August(2030)+1 && !c.PendingFixtures,"No next day");
            c.Validate65();
            Console.WriteLine(Line("PASS",c.BargainingSeed,c.Date.ToString("yyyy-MM-dd"),c.Seasons5.Count,sha));
        }
    }
}
