using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using static HockeyOffice.Cross9Test;

namespace HockeyOffice
{
    // One authoritative model with local managers. No transport, login, client or guest.
    // Branch A never reloads. Branch B resumes the same pending decisions from disk.
    internal static class Cross9Test
    {
        internal static void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidDataException(reason);
        }

        [STAThread] static int Main()
        {
            try
            {
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                var home=Directory.CreateDirectory("artifacts/cross9-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                var people=CoopChecks.People(4);
                people[2].Club=9;
                people[3].Club=NhlRules82.Team("DAL");
                string path=Path.Combine(home,"career.hcoop"),backup=Path.Combine(home,"checkpoint.hcoop");
                string[] first,second;
                using(var original=Session.Create(path,4,false,people,5126))
                {
                    Require(!original.Lan,"offline only");
                    var scenario=original.Stage9();
                    File.Copy(path,backup);
                    Require(File.Exists(path+".bak"),"automatic backup");
                    first=original.Complete9(scenario);
                    using(var resumed=Session.Load(backup))second=resumed.Complete9(scenario);
                    Require(first.Length==second.Length,"trace size");
                    for(int i=0;i<first.Length;i++)
                        Require(first[i]==second[i],"resume differs at "+i+" "+first[i].Split('|')[0]);
                    Console.WriteLine("PASS {0} identical checkpoints, continued vs reloaded",first.Length);
                }
                using(var done=Session.Load(path))done.VerifyEnd9();
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal sealed class CrossState9
    {
        internal string Kid,Up,Intern;
        internal Order Bid,Call;
        internal int Cost;
    }

    internal sealed partial class Session
    {
        Order New9(int seat,string kind,string id=null,int option=0)
        {
            var actor=Data.Members[seat];
            return Order.Make(new Overview{Club=actor.Club,Next=actor.Receipts.Count+1,
                League=new LeagueView{Room=Data.Id,Day=game.Day,Version=Data.Version}},kind,id).With(option);
        }
        Answer Act9(int seat,Order order,bool accepted=true,bool repeat=false)
        {
            // Call the same validation, per-seat receipts and world update used by
            // the desk. The test deliberately does not open a client connection.
            Require(Rules23.Valid(DeskCommands231.Request(order)),"wire command "+order.Kind);
            var result=Execute(Data.Members[seat],order);
            Require(result.Ok==accepted && result.Repeat==repeat,
                order.Kind+" seat="+seat+" accepted="+result.Ok+" expected="+accepted+" repeat="+result.Repeat+" "+result.Text);
            return result;
        }

        internal CrossState9 Stage9()
        {
            var c=game;
            var state=c.CrossStage9();
            var kid=c.ScoutTarget36(state.Kid);
            int seller=kid.Team;
            var young=c.ScoutTarget36(state.Up);
            var contract=young.JuniorDeal9;
            young.JuniorDeal9=JuniorDeal9.YouthOnly;
            Act9(0,New9(0,"callMhl",young.Id),false);
            young.JuniorDeal9=contract;
            var abroad=c.Youth41.First(p=>p.Team==9 && p.AgeIn(c.SeasonYear)==17 && c.Movement9(9,p,true)==null);
            abroad.Medical9=false;
            Act9(2,New9(2,"callMhl",abroad.Id),false);
            abroad.Medical9=true;
            Require(c.Movement9(9,abroad,true)==null,"medical clearance");
            var blocked=New9(1,"youthBid",kid.Id);
            var call=state.Call=New9(0,"callMhl",young.Id);
            Act9(1,call,false);
            Act9(0,call);Act9(0,call,true,true);
            Act9(0,New9(0,"returnMhl",young.Id),false);
            Act9(1,blocked,false);
            Require(young.Called9 && c.Players.Contains(young) && !c.Youth41.Contains(young) &&
                c.Transactions41.Count(d=>d.Player==young.Id && d.Kind=="Вызов МХЛ")==1,"one call");
            var bid=state.Bid=New9(1,"youthBid",kid.Id);
            var rival=New9(2,"youthBid",kid.Id);
            Act9(1,bid);Act9(2,rival);
            Act9(1,bid,true,true);
            Act9(1,New9(1,"youthBid",kid.Id),false);
            Act9(0,New9(0,"youthAccept",kid.Id),false);
            Act9(0,New9(0,"callMhl",kid.Id),false);
            Act9(3,New9(3,"youthBid",kid.Id),false);
            Require(c.YouthOffers9.Count(q=>q.Id==kid.Id)==2 && kid.Owner9==seller,"two offers");
            for(int i=1;i<=2;i++)
            {
                int team=Data.Members[i].Club;
                var card=Projection.Card(c,Data.Members[i],kid.Id);
                var plan=card.Options36.First(q=>q.Issue==null && q.Deep);
                var command=New9(i,"scoutDeep",kid.Id,plan.Index);
                long before=c.Money(team);
                int n=c.Accounts[team].Journal.Count;
                Act9(i,command);Act9(i,command,true,true);
                Act9(i,New9(i,"scoutDeep",kid.Id,plan.Index),false);
                var writes=c.Accounts[team].Journal.Skip(n).ToArray();
                Require(writes.Length==1 && writes[0].StaffCost==1000000 && before-c.Money(team)==1000000,
                    "scout charge exactly once");
            }
            Require(c.Graduates.Any(x=>x.FromId==state.Intern && !x.Certified9),"ongoing internship");
            Console.WriteLine("PASS four managers, foreign clearance, wrong club, stale order, youth-only deal, call, two bids and two open deep studies");
            return state;
        }

        internal string[] Complete9(CrossState9 state)
        {
            var c=game;
            var trace=new List<string>();
            var kid=c.ScoutTarget36(state.Kid);
            var up=c.ScoutTarget36(state.Up);
            var intern=c.Graduates.Single(x=>x.FromId==state.Intern);
            Require(!intern.Certified9 && !c.PeopleMarket.Contains(intern) && c.FindPro(intern.FromId).Retired,
                "trainee linked only to retired player");
            Act9(0,state.Call,true,true);Act9(1,state.Bid,true,true);
            Require(c.YouthOffers9.Count(x=>x.Id==kid.Id)==2 && up.Called9,"pending state");
            int due=0;
            for(int i=1;i<=2;i++)
                c.AsManager(Data.Members[i].Club,()=>{
                    var job=c.PendingV2(kid);
                    Require(job!=null && job.Scan31==null,"unfinished observation");
                    due=Math.Max(due,job.ReadyDay);
                });
            Require(due>c.Day && due-c.Day<=16,"short staging window");
            void Capture(string stage)
            {
                c.Validate65();
                trace.Add(string.Join("|",stage,c.Day,kid.Owner9,kid.Team,kid.Years,kid.Registered9,kid.PaidCoaches9,
                    up.Team,up.Called9,up.MoveDay9,intern.ReadyYear,intern.Role,intern.Pass9,intern.CoachCap9,
                    c.YouthOffers9.Count(x=>x.Id==kid.Id),Convert.ToBase64String(kid.Profile31.Points),
                    Convert.ToBase64String(up.Profile31.Points),c.Transactions41.Count(x=>x.Player==kid.Id || x.Player==up.Id)));
                foreach(var m in Data.Members)
                    c.AsManager(m.Club,()=>trace.Add(string.Join("|",stage+"-seat"+m.Slot,m.Receipts.Count,c.Money(m.Club),
                        c.Accounts[m.Club].Journal.Count,c.Rating36(kid),c.Potential(kid),
                        string.Join(",",c.View31(kid).Skills.Values),c.Reports.Count(x=>x.PlayerId==kid.Id))));
            }
            Capture("pending");
            var old=New9(0,"returnMhl",up.Id);
            Advance(1);
            Act9(0,old,false);
            var back=New9(0,"returnMhl",up.Id);
            Act9(0,back);Act9(0,back,true,true);
            Require(!up.Called9 && c.Youth41.Contains(up) && !c.Players.Contains(up) &&
                c.Transactions41.Count(d=>d.Player==up.Id && d.Kind=="Возврат МХЛ")==1,"one return");
            int seller=kid.Team;
            long[] money=Data.Members.Select(m=>c.Money(m.Club)).ToArray();
            int[] lines=Data.Members.Select(m=>c.Accounts[m.Club].Journal.Count).ToArray();
            var accept=New9(0,"youthAccept",kid.Id);
            Act9(0,accept);Act9(0,accept,true,true);
            Act9(0,New9(0,"youthAccept",kid.Id),false);
            int buyer=kid.Owner9,index=Data.Members.Single(m=>m.Club==buyer).Slot;
            Require(index==1 || index==2,"buyer rights");
            int other=index==1?2:1,loser=Data.Members[other].Club;
            long cost=state.Cost*1000000L,school=cost/5;
            var payments=c.Accounts[buyer].Journal.Skip(lines[index]).ToArray();
            Require(payments.Length==2 && payments[0].Investment==cost-school && payments[1].Investment==school &&
                money[index]-c.Money(buyer)==cost && c.Money(seller)-money[0]==cost-school &&
                c.Accounts[seller].Journal.Skip(lines[0]).Single().Other==cost-school &&
                money[other]==c.Money(loser) && c.Accounts[loser].Journal.Count==lines[other],"80/20 split");
            Require(kid.Team==seller && c.Youth41.Contains(kid) && !c.PendingYouth9(kid.Id) &&
                c.Transactions41.Count(d=>d.Player==kid.Id && d.Kind=="Права на выпускника")==1,"rights only");
            Act9(index,New9(index,"youthSign",kid.Id),false);
            Act9(0,New9(0,"callMhl",kid.Id),false);
            Capture("rights");
            Advance(1);
            Act9(other,New9(other,"youthSign",kid.Id),false);
            long bonus=c.TutorPay9(kid,3,Math.Max(3,20-kid.AgeIn(c.FinanceYear41))),before=c.Money(buyer);
            int n=c.Accounts[buyer].Journal.Count;
            var sign=New9(index,"youthSign",kid.Id);
            Act9(index,sign);Act9(index,sign,true,true);
            Act9(index,New9(index,"youthSign",kid.Id),false);
            Require(kid.Team==buyer && kid.Signed && !kid.JuniorRights && !kid.Registered9 && !c.Youth41.Contains(kid) &&
                c.People84().Count(p=>p.Id==kid.Id)==1 && kid.PaidCoaches9 && bonus>0 && before-c.Money(buyer)==bonus &&
                c.Accounts[buyer].Journal.Skip(n).Single().Investment==bonus &&
                c.Transactions41.Count(d=>d.Player==kid.Id && d.Kind=="первый договор")==1,"single first contract and bonus");
            Capture("signed");
            while(c.Day<due){Advance(1);Capture("day-"+c.Day);}
            foreach(int i in new[]{1,2})
            {
                int t=Data.Members[i].Club;
                c.AsManager(t,()=>{
                    var report=c.Reports.Single(r=>r.PlayerId==kid.Id);
                    Require(report.ReadyDay<=c.Day && report.Scan31?.Club==t && report.Scan31.Intel9 &&
                        (t==buyer?PrivacyDesk9Test.Exact(c.View31(kid),kid):PrivacyDesk9Test.Intervals(c.View31(kid))),"independent completed studies");
                });
            }
            Require(c.Reports.All(r=>r.PlayerId!=kid.Id),"no leaked report");
            Console.WriteLine("PASS day {0}, rights {1}, school {2}, owner {3}, first-contract tutors {4}, no double payment",c.Day,cost,school,cost-school,bonus);
            // Isolate the draft boundary without inventing match results or a season.
            c.Day=(new DateTime(2027,6,27)-Fixture.Start).Days;
            c.OfficeDay9(); // settle reviews already due after the isolated calendar jump
            c.DraftDay84();
            var book=c.Draft84;
            Require(book.Turn!=null && book.Turn.Owner==Data.Members[3].Club && book.Pool.Contains(kid.Id),"draftable domestic junior");
            var turn=book.Turn;
            var claim=book.Find(kid.Id);
            var terms=string.Join("|",kid.Team,kid.Wage,kid.ContractEnd41,kid.Years,kid.Signed,kid.Owner9);
            var pick=New9(3,"pick84",kid.Id,turn.Number);
            pick.Years=book.Year;
            Act9(0,pick,false);
            Act9(3,pick);Act9(3,pick,true,true);
            var elc=New9(3,"elc84",kid.Id,1);
            elc.Years=book.Year;
            Act9(3,elc,false);
            Require(turn.PlayerId==kid.Id && claim.Held && claim.Owner==Data.Members[3].Club &&
                terms==string.Join("|",kid.Team,kid.Wage,kid.ContractEnd41,kid.Years,kid.Signed,kid.Owner9) &&
                c.People84().Single(p=>p.Id==kid.Id)==kid && !book.Unsigned.Contains(kid),"draft does not change employment");
            Capture("draft");
            trace.Add(string.Join("|","draft-order",claim.Pick,claim.End,string.Join(",",book.Picks.Select(x=>x.PlayerId))));
            Console.WriteLine("PASS draft pick {0}, one ID, domestic terms unchanged, no ELC",turn.Number);
            return trace.ToArray();
        }

        internal void VerifyEnd9()
        {
            var c=game;
            var id=c.Transactions41.Single(t=>t.Kind=="первый договор" && Data.Members.Any(m=>m.Club==t.Buyer)).Player;
            Require(c.Draft84.Find(id).Held && c.People84().Single(p=>p.Id==id).Signed,"draft reload");
            var intern=c.Graduates.Single(x=>x.FromId!=null && x.InternStart9==2026);
            c.SeasonYear=intern.ReadyYear;c.Day=Career.August(c.SeasonYear);
            c.InternYear9();c.InternYear9();
            Require((c.Graduates.Count(x=>x.FromId==intern.FromId && x.Certified9)+
                c.StaffExits9.Count(x=>x.FromId==intern.FromId))==1,"one internship outcome");
            Console.WriteLine("PASS final slot, draft and one internship outcome");
        }
    }

    public partial class Career
    {
        internal CrossState9 CrossStage9()
        {
            var retired=Players.First(x=>x.Team<0 && !x.Relief && !x.Retired && x.AgeIn(SeasonYear)>27 &&
                !NhlMarket82(x) && Vocation9.Draw(x,BargainingSeed,PlayingRecord9(x),x.Letter64).Study);
            RetirePro(retired);
            var up=Youth41.First(p=>p.Team==Club && p.AgeIn(SeasonYear)==17 && Movement9(Club,p,true)==null);
            var kid=Youth41.Where(p=>p.Team==Club && p.AgeIn(SeasonYear)>=18 && p.Registered9 && YouthDepth9(p) &&
                Draft84.Pool.Contains(p.Id) && p.JuniorRights && !p.Signed && ConsentYouth9(1,p) && ConsentYouth9(9,p) &&
                YIssue9(1,p,"youthBid")==null && YIssue9(9,p,"youthBid")==null && CanRegister(1,p) && CanRegister(9,p))
                .OrderBy(p=>Estimate9(-1,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).First();
            return new CrossState9{Kid=kid.Id,Up=up.Id,Intern=retired.Id,Cost=YouthCost9(kid)};
        }
    }
}
