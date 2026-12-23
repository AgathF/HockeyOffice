using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace HockeyOffice
{
    // Private slot copies are never compiled into or distributed with the game.
    public partial class Career
    {
        string Stamp15(int t)=>Stamp14(t)+"|"+Book82(t).Filed+"|"+Transactions41.Count+"|"+
            EmergencyCalls+"|"+WaiversFiled+"|"+LastAccrual41+"|"+Finance65[t].Serial;

        void DecisionTests15(string path)
        {
            int t=Club;
            Verify14(Room==null && DelegateDepth && CheckRegistration82(t)!=null,"expected blocked copy");
            string stamp=Stamp15(t);
            for(int i=0;i<2;i++)
            {
                Verify14(CapView82(t).Issue.Contains("18") && CheckRegistration82(t)!=null &&
                    RegistrationForAdvance15(t)==null && stamp==Stamp15(t),"pure readiness / view");
            }
            Verify14(Decision231.Local(this,Order.Local(this,"help")).Ok && !DelegateDepth,"cancel assistance");
            Verify14(RegistrationForAdvance15(t)!=null && LocalCap82("register",null)!=null,"manual refusal");
            bool stopped=false;
            try{Advance();}catch(InvalidOperationException e){stopped=e.Message.Contains("18");}
            Verify14(stopped && Stamp15(t)==stamp,"manual stop must be atomic");
            Verify14(LocalCap82("auto",null)==null && CheckRegistration82(t)==null,"explicit command");
            string filed=Stamp15(t);
            Verify14(LocalCap82("auto",null)==null && LocalCap82("register",null)==null && Stamp15(t)==filed,
                "duplicate command");
            var manual=Load14(t,Path.Combine(path,"manual.xml"),true);
            Verify14(!manual.DelegateDepth && manual.Stamp15(t)==filed,"manual save");
            Console.WriteLine("PASS views, cancellation, refusal, explicit auto, repeated command and morning "+t);
        }

        void NegativeTests15()
        {
            int t=Club;
            var b=Book82(t);
            var reserve=Subs82(t).Where(p=>Ready88(p) && p.Position=="Нападающий").ToArray();
            Verify14(PlanCup15(t,out var expected)==null && expected.Length>0,"initial plan");
            long total=b.ChargeTotal;
            b.ChargeTotal=(NhlRules82.Upper(b.Year)+1)*b.ChargeDays;
            string before=Stamp15(t);
            Verify14(RegistrationForAdvance15(t)!=null && LocalCap82("auto",null)!=null &&
                before==Stamp15(t),"failed plan made partial recalls");
            b.ChargeTotal=total;
            var lost=expected.First();
            lost.ReturnDay=Day+5;
            Verify14(PlanCup15(t,out var change)!=null || !change.Contains(lost),"stale injury");
            foreach(var p in reserve)p.ReturnDay=Day+5;
            bool enough=Main82(t).Count(p=>p.Position=="Нападающий")>=12;
            Verify14((RegistrationForAdvance15(t)==null)==enough,"forced injury vs empty contracts");
            while(Main82(t).Count(p=>p.Position=="Нападающий")>=12)
            {
                var outfield=Main82(t).First(p=>p.Position=="Нападающий" && Ready88(p));
                SetActive82(outfield,false);
                outfield.ReturnDay=Day+3;
            }
            before=Stamp15(t);
            Verify14(RegistrationForAdvance15(t)!=null && LocalCap82("auto",null)!=null &&
                Stamp15(t)==before,"no reserve must not bypass shortage");
            Console.WriteLine("PASS synthetic cap, changed availability, injury exception="+enough+", missing reserve "+t);
        }

        void SaveTests15(string path)
        {
            int t=Club,from=Day;
            var g=Load14(t,Path.Combine(path,"before.xml"),false);
            var ids=g.Main82(t).Select(p=>p.Id).ToArray();
            int need=12-g.Main82(t).Count(p=>p.Position=="Нападающий" && g.Ready88(p));
            long cash=g.Money(t);
            var b=g.Book82(t);
            long charge=b.ChargeTotal,carry=b.Emergency88.Deferred;
            g.PrepareAdvance15();
            Verify14(g.Main82(t).Count(p=>!ids.Contains(p.Id))==need && g.CheckRegistration82(t)==null &&
                g.Money(t)==cash && b.ChargeTotal==charge && b.Emergency88.Deferred==carry,"once-only recalls");
            string ready=g.Stamp15(t);
            g.PrepareAdvance15();
            Verify14(ready==g.Stamp15(t),"duplicate readiness");
            g=g.Load14(t,Path.Combine(path,"submitted.xml"),true);
            Verify14(g.Stamp15(t)==ready && g.DelegateDepth,"after filing");
            g.Advance();
            var game=g.MatchesOn(from+1).Single(m=>m.Home==t || m.Visitors==t);
            var dressed=game.Squad.Where(p=>game.TeamAt(p.Side)==t).ToArray();
            Verify14(game.Stage>1 && !game.Forfeit && dressed.Length==20 && dressed.Count(p=>p.Goalie)==2 &&
                g.Main82(t).Count(p=>!ids.Contains(p.Id))==need && g.Book82(t).ChargeTotal==charge &&
                g.Book82(t).Emergency88.Deferred==carry,"manual day duplicate charge or call");
            g=g.Load14(t,Path.Combine(path,"played.xml"),false);
            g.Advance();
            Verify14(g.Day==from+2 && g.MatchesOn(from+1).Count(m=>m.Home==t || m.Visitors==t)==1,"resume day");
            g.Validate65();
            Console.WriteLine("PASS delegated saves before/after, full match, reload, next day "+t+" recalls="+need);
        }

        // Two background opponents, initially legal. Change a submitted
        // sheet, then the cap for both after the morning, in this copy only.
        void DoubleDenial15()
        {
            AdvanceToward(Day+1);
            Verify14(PendingFixtures,"no pending games");
            var f=NhlToday82().First(x=>!Managed(x.Home) && !Managed(x.Away));
            int h=f.Home,a=f.Away,stage=NhlStage82(f);
            var series=NhlBracket82(SeasonYear).Single(s=>s.NextDay()==Day && (s.Home==h || s.Away==h));
            int wins=series.Winners.Count;
            var sheet=OfficialLine88(h,a,new[]{SystemFor(h),SystemFor(a)},new Player[2],193,stage);
            Verify14(stage>1 && MatchIssue15(h,stage,sheet)==null && MatchIssue15(a,stage,sheet)==null,"initial sheet");
            foreach(int side in new[]{0,1})
            {
                var player=sheet.Squad.First(p=>p.Side==side);
                string id=player.Id;
                player.Id="test-unavailable";
                Verify14(MatchIssue15(sheet.TeamAt(side),stage,sheet)!=null &&
                    MatchIssue15(sheet.TeamAt(1-side),stage,sheet)==null,"stale match sheet");
                player.Id=id;
            }
            var prior=new[]{Book82(h),Book82(a)}.ToDictionary(x=>x,x=>x.ChargeTotal);
            foreach(var b in prior.Keys)b.ChargeTotal=(NhlRules82.Upper(b.Year)+1)*b.ChargeDays;
            Advance();
            var g=MatchesOn(Day).Single(x=>x.Home==h && x.Visitors==a);
            var saved=Saves.ReadOfficial41(g.ArchivedSheet);
            Verify14(saved.Forfeit && saved.Score.Sum()==0 && saved.MatchPoints.Sum()==0 && saved.Squad.Count==0 &&
                saved.Events.Count(e=>e.Contains("Отказ в допуске"))==2 && series.Winners.Count==wins &&
                series.NextDay()==Day+1,"double refusal and archived result");
            foreach(var b in prior.Keys)b.ChargeTotal=prior[b];
            Advance();
            Verify14(!MatchesOn(Day).Single(x=>x.Home==h && x.Visitors==a).Forfeit &&
                series.Winners.Count==wins+1,"rescheduled playoff result");
            Console.WriteLine("PASS synthetic stale sheets, double denial, archived reasons and replay next day");
        }

        void BoundaryTests15()
        {
            var today=NhlToday82().SelectMany(f=>new[]{f.Home,f.Away}).ToArray();
            foreach(bool match in new[]{false,true})
            {
                int t=Nhl82.Teams.First(k=>today.Contains(k)==match && MatchIssue15(k,1)==null &&
                    Count82(k,CapYear82).Active==23 && Subs82(k).Any(q=>Ready88(q) && !Exempt87(q,out _) && CanSend82(q)));
                var p=Subs82(t).First(q=>Ready88(q) && !Exempt87(q,out _) && CanSend82(q));
                Change88(p,true);
                Start87(p);
                string before=Stamp15(t);
                Verify14((CheckRegistration82(t)==null)==!match && MatchIssue15(t,1)!=null &&
                    Stamp15(t)==before,"off day grace vs game");
            }
            Console.WriteLine("PASS synthetic off-day grace only, strict match admission");
        }

        // Synthetic clock and injury, with a real expiring exemption. The
        // minimum ordinary goalie fits today but not after the known return.
        void FundingGuard15()
        {
            int t=NhlRules82.Team("FLA");
            var b=Book82(t);
            Day=(NhlRules82.Deadline(b.Year)-Fixture.Start).Days+1;
            var injured=Main82(t).First(p=>Keeper42(p) && Ready88(p));
            injured.ReturnDay=Day+8;
            b.Emergency88.ShortLast=true;
            var v=Count82(t,b.Year);
            b.Emergency88.Carry+=v.Limit(b.Year)-v.Used-1100000;
            var option=Subs82(t).First(p=>Keeper42(p) && Ready88(p));
            var after=Count82(t,b.Year,Main82(t).Concat(new[]{option}),Subs82(t).Where(p=>p!=option));
            Verify14(after.Used<=after.Limit(b.Year) && !FeasibleCall15(b,option),"future cap condition");
            string stamp=Stamp15(t);
            Verify14(!Recall88(b,Net88,true,true) && Stamp15(t)==stamp,"risk converted into exception");
            Console.WriteLine("PASS synthetic future relief cannot create a current exception");
        }

        void TradeTests15()
        {
            int t=NhlRules82.Team("NSH"),y=CapYear82;
            Verify14(Main82(t).Count()+Subs82(t).Count()==50 && ReserveContract15(t,49),"last contract");
            Cover88(Book82(t),false,false);
            var all=Players.Where(p=>Nhl82.Is(p.Team)).ToDictionary(p=>p.Id,p=>new{
                p.Team,p.Position,p.Wage,p.ContractEnd41,Rate=Rate82(p,y).Net,Cost=Rate82(p,y).Due});
            var v=Count82(t,y);
            int original=Club;
            Club=t;
            string stamp=Stamp15(t);
            Verify14(!TradeLimit15(t,y) && Stamp15(t)==stamp,"manager asset");
            Club=original;
            Verify14(TradeLimit15(t,y),"no voluntary trade");
            var moved=Players.Where(p=>all.ContainsKey(p.Id) && p.Team!=all[p.Id].Team).ToArray();
            Verify14(moved.Length==2 && moved[0].Position==moved[1].Position,"both sides");
            foreach(var p in moved)
            {
                var prior=all[p.Id];
                var rate=Rate82(p,y);
                Verify14(!Managed(p.Team) && p.ClubEntryDay==Day && rate.Net==prior.Rate && rate.Due==prior.Cost &&
                    p.Wage==prior.Wage && p.ContractEnd41==prior.ContractEnd41,"contract changed");
            }
            int peer=moved.Single(p=>p.Team!=t).Team;
            Verify14(Valid82(Count82(peer,y),y)==null && Count82(t,y).Floor>v.Floor &&
                Main82(t).Count()+Subs82(t).Count()==50 && !TradeLimit15(t,y),"partner, count and replay");
            Console.WriteLine("PASS synthetic controlled trade step, partner "+peer+" floor "+Count82(peer,y).Floor);
        }

        internal static void Test15(string folder,string root)
        {
            Career Load(string key,string hash)
            {
                string file=Path.Combine(folder,key,"input.xml");
                using(var stream=File.OpenRead(file))
                using(var sha=SHA256.Create())
                    Verify14(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()==hash,key);
                return Saves.Read(file);
            }
            foreach(string id in new[]{"DALstop","WSHstop"})
            {
                string hash=id=="DALstop"?"3e464ef7679216230bbf44707d4d674bb2b4e35d30565ef23c3b3d3205abd1f1":
                    "7e56d0534b20deb2df931067a26797396b7f8889d87bdc17b9d10b50bc2be37e";
                var dir=Directory.CreateDirectory(Path.Combine(root,id)).FullName;
                Load(id,hash).DecisionTests15(dir);
                Load(id,hash).NegativeTests15();
                Load(id,hash).SaveTests15(dir);
                if(id=="DALstop")Load(id,hash).DoubleDenial15();
            }
            Load("BUF","8d3332c3d41c3a3bb6204e65e0a8b700593d6dc6cbe7ac7ee1579c87da048d8d").BoundaryTests15();
            Load("NSH","3eee9e3838731f1b041d10b5860d9c63ef82c791c1ef65de5e5311ec974fe990").TradeTests15();
            Load("FLA","132374bc52b700bd4f4ec08d528641ec1eb823a7f49b9bc7b059f2af714aa131").FundingGuard15();
            NhlFinance82Checks.Run();
            Shootout14.Cases();
            var fresh=NewOffice31(NhlRules82.Team("DAL"),8293,true);
            fresh.IceCheck10();
            NewOffice31(NhlRules82.Team("DAL"),8293,true).LateCheck10();
        }
    }

    internal static class Nhl15
    {
        internal static int Main(string[] args)
        {
            try
            {
                if(args.Length!=2 || Directory.Exists(args[1]))throw new IOException("Use replay and fresh output directories");
                string root=Directory.CreateDirectory(args[1]).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                Career.Test15(args[0],root);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
