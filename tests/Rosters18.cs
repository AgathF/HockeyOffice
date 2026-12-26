using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Rosters18
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Root18();
            try {
                if(args.Length==0)Career.TestDomestic15();
                else foreach(var name in args.Skip(1).DefaultIfEmpty("all"))
                    Career.Scenarios18(args[0],name);
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }

        static void Root18()
        {
            Rosters15.Root=Directory.CreateDirectory("artifacts/qa18-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        }
    }

    public partial class Career
    {
        static void AssertR18(bool value,string label){if(!value)throw new InvalidDataException(label);}
        static Career ReadR18(string folder,string id)
        {
            var c=Saves.Read(Path.Combine(folder,id+".xml"));
            AssertR18(c.Room==null,"solo");
            return c;
        }
        internal static void Scenarios18(string folder,string name)
        {
            bool Run(string label)=>name=="all" || name==label;
            if(Run("cash"))ReadR18(folder,"N2-0").DealsR18();
            if(Run("refusal"))ReadR18(folder,"N2-0").RefusalsR18();
            if(Run("thin"))ReadR18(folder,"N2-0").ThinR18();
            if(Run("manual"))ReadR18(folder,"N2-0").ManualR18();
            if(Run("human"))ReadR18(folder,"K1-60").HumanR18();
            if(Run("loans"))ReadR18(folder,"V3-150").LoansR18();
            if(Run("farm"))ReadR18(folder,"V3-150").FarmR18();
            if(Run("washington"))ReadR18(folder,"K3-210").WashingtonR18();
            if(Run("quota"))ReadR18(folder,"N1-1096").QuotaR18();
            if(Run("nhl"))ReadR18(folder,"K3-60").ReturnsR18();
            if(Run("deadline"))ReadR18(folder,"N2-147").DeadlineR18();
            if(Run("closed"))ReadR18(folder,"N2-177").ClosedR18();
            if(Run("pool")){
                ReadR18(folder,"N2-0").Funnel18(12);
                ReadR18(folder,"N2-147").Funnel18(12);
                ReadR18(folder,"V3-150").Funnel18(11);
            }
        }

        void Funnel18(int t)
        {
            var market=Players.Where(Open18).ToArray();
            var keepers=market.Where(x=>Lower7(x.Team) && Keeper42(x)).ToArray();
            var old=keepers.Where(p=>MarketRating36(t,p)>=70).OrderByDescending(p=>MarketRating36(t,p)+
                .45*Math.Max(0,25-p.AgeIn(SeasonYear))-.14*ExpectedCost419(p,t,FinanceYear41))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).Take(6).ToArray();
            Console.WriteLine("POOL "+t+" "+Day+" signed "+keepers.Length+" budget23 "+
                keepers.Count(p=>Draft73(p,t).Fee*Million41>Money(t)*.23)+" low "+Headroom18(Forecast41(t)));
            foreach(var emergency in new[]{false,true}){
                var offers=Options18(t,Net88,OnDate18(t,Roster18(t),Day+1),market,emergency,false).ToArray();
                var decisions=offers.Select(x=>new{Bid=x.Bid,Reason=ValidateLeague18(x.Bid,true)}).ToArray();
                var viable=decisions.Where(x=>x.Reason==null).Select(x=>x.Bid).ToArray();
                var players=viable.Select(b=>b.Take[0].Resolve(this)).Distinct().ToArray();
                Console.WriteLine("FILTER emergency="+emergency+" targets="+offers.Select(x=>x.Bid.Take[0].Id).Distinct().Count()+
                    " offers="+offers.Length+" viable="+viable.Length+" players="+players.Length+
                    " outside6="+players.Except(old).Count()+" under70="+players.Count(p=>MarketRating36(t,p)<70)+
                    " from63to69="+players.Count(p=>MarketRating36(t,p)>=63 && MarketRating36(t,p)<70)+
                    " feesAbove23="+viable.Count(b=>b.Fee*Million41>Money(t)*.23)+
                    " cash="+viable.Count(b=>b.Give.Length==0)+" exchange="+viable.Count(b=>b.Give.Length==1));
                foreach(var g in decisions.Where(x=>x.Reason!=null).GroupBy(x=>x.Reason).OrderByDescending(g=>g.Count()).Take(4))
                    Console.WriteLine("STOP "+g.Count()+" "+g.Key);
            }
        }

        Player IdR18(string id)=>Players.Single(p=>p.Id==id);
        LeagueBid24 BidR18(int team,string take,params string[] back)=>
            Draft18(team,new[]{IdR18(take)},back.Select(IdR18).ToArray(),false);

        void RequireR18(LeagueBid24 b)
        {
            string reason=ValidateLeague18(b,true);
            AssertR18(reason==null && Queue18(b) && !Queue18(b),"queue "+b.Key42+" "+reason);
            Console.WriteLine("BID "+b.Id+" "+b.Fee+" "+string.Join(" / ",b.All.Select(x=>x.Text(this,true))));
        }

        void PostedR18(LeagueBid24 b)
        {
            var data=Transactions41.Where(x=>x.Day==b.Registration18 &&
                b.All.Any(l=>x.Player==l.Id) && (x.Kind=="переход" || x.Kind=="обмен")).ToArray();
            AssertR18(data.Length==(b.Take.Length==1 && b.Give.Length<=1?1:b.All.Count()) &&
                data.Sum(d=>d.Fee)==b.Fee && !LeagueBids24.Any(x=>x.Id==b.Id),"single posting "+b.Id);
            foreach(var d in data)
                AssertR18(d.CashBefore-d.CashAfter==d.Fee*Million41 &&
                    d.SellerCashAfter-d.SellerCashBefore==d.Fee*Million41,"balanced fee "+d.Id);
            foreach(var leg in b.All){
                var p=IdR18(leg.Id);
                AssertR18(p.Team==(b.Take.Contains(leg)?b.Buyer:b.Seller) && p.Wage==leg.Wage && p.Years==leg.Years &&
                    !Farm.Any(x=>x.Id==p.Id) && !p.Relief && p.Signed,"owner / contract "+p.Name);
            }
            Console.WriteLine("POSTED "+b.Id+" day="+Day+" fee="+b.Fee+" legs="+data.Length+" "+data[0].CashBefore+" -> "+data[0].CashAfter+
                " seller "+data[0].SellerCashBefore+" -> "+data[0].SellerCashAfter+" depth "+DepthR18(b.Buyer)+" vs "+DepthR18(b.Seller));
        }

        string DepthR18(int t)
        {
            var a=OnDate18(t,Roster18(t),Day+1);
            return string.Join("/",FarmRoles.Select(r=>a.Count(p=>p.Position==r)));
        }

        // Isolate exchange and registration rules from the independent choice
        // to preserve payroll. These balances exist only on disposable Study copies.
        void FundingFixture18(IEnumerable<int> clubs)
        {
            foreach(int t in clubs.Distinct())
            {
                var v=Calendar18(t);
                Adjust14(t,Math.Max(v.Cash,v.Reserve+160000000));
                Changed62(t);
            }
            Console.WriteLine("MODEL payroll protected + 160m margin");
        }

        void DealsR18()
        {
            var pack=BidR18(0,"vhl43661","nedop","zaitsev");
            var reverse=BidR18(22,"sim100041","vhl39702");
            var sale=BidR18(1,"vhl40284");
            var rival=BidR18(5,"vhl40284");
            AssertR18(pack.Fee>0 && reverse.Fee>0 && sale.Fee>0,"positive prices");
            var proposals=new[]{pack,reverse,sale,rival};
            FundingFixture18(proposals.SelectMany(x=>new[]{x.Buyer,x.Seller}));
            foreach(var b in proposals)RequireR18(b);
            var winner=Ordered42().First(x=>x.Take[0].Id=="vhl40284");
            var loaded=Reload15(this,"pending");
            AssertR18(StampR18()==loaded.StampR18() && loaded.LeagueBids24.All(b=>b.Registration18==Day+1),"pending terms");
            Advance();loaded.Advance();
            AssertR18(StampR18()==loaded.StampR18(),"same choice and balances "+Day);
            foreach(var b in new[]{pack,reverse,winner})PostedR18(b);
            int n=Transactions41.Count;
            SettleBatch18(true);SettleLeague24();
            AssertR18(Transactions41.Count==n,"duplicate settlement");
            loaded=Reload15(this,"posted");
            loaded.Advance();
            AssertR18(loaded.Transactions41.Count(d=>d.Player=="vhl40284" && d.Kind=="переход")==1,"duplicate sale");
            Console.WriteLine("PASS package, VHL buyer, regular purchase, rival, resume, ledger");
        }

        void RefusalsR18()
        {
            var b=BidR18(0,"vhl43661","nedop","zaitsev");
            var owner=IdR18("vhl43661");
            var release=new InternationalBid85{Player=owner.Id,Approved=true,Due=Day+1,Until=Day+1};
            InternationalBids85.Add(release);
            AssertR18(!Queue18(b),"international conflict");
            InternationalBids85.Remove(release);
            AssertR18(Headroom18(new Outlook41{Low=1,Bids=2,Conditional=3})==-4,"signed shortfall");
            int fee=b.Fee;
            Cash[0]=0;Accounts[0].Remainder=0;Reconcile(0);
            AssertR18(fee>0 && !Queue18(b),"underfunded");
            Console.WriteLine("CASH "+ValidateLeague18(b,true));
            var other=BidR18(22,"sim100041","vhl39702","vhl43540");
            FundingFixture18(new[]{other.Buyer,other.Seller});
            RequireR18(other);
            int n=Transactions41.Count;
            other.Give.Last().Wage=1;
            var reason=ValidateLeague18(other,true);
            AssertR18(reason!=null,"consent");
            Console.WriteLine("REFUSAL "+reason);
            var original=other.All.Select(x=>x.Resolve(this).Team).ToArray();
            Advance();
            AssertR18(other.All.Select(x=>x.Resolve(this).Team).SequenceEqual(original) &&
                !Transactions41.Skip(n).Any(d=>other.All.Any(l=>d.Player==l.Id || d.Other==l.Id)) &&
                owner.Team==34,"atomic refusal");
            Console.WriteLine("PASS no partial transfer");
        }

        void ThinR18()
        {
            // Search an admissible exchange in the actual pool. On this disposable copy
            // every other goalie at the selling club except one is unavailable.
            FundingFixture18(Playing16.Where(t=>!Nhl82.Is(t)));
            var pool=Players.Where(Open18).ToArray();
            foreach(int t in Khl7().Where(t=>!Managed(t)))
            {
                var own=OnDate18(t,Roster18(t),Day+1);
                if(own.Count(Keeper42)!=2)continue;
                foreach(var choice in Options18(t,Net88,own,pool,false,false).Where(x=>x.Bid.Give.Length==1 &&
                    Keeper42(x.Bid.Give[0].Resolve(this)) && x.Bid.Fee>0).OrderByDescending(x=>x.Score))
                {
                    var b=choice.Bid;
                    int s=b.Seller;
                    var p=b.Take[0].Resolve(this);
                    var others=OnDate18(s,Roster18(s),Day+1).Where(x=>Keeper42(x) && x!=p).ToArray();
                    if(others.Length==0)continue;
                    var hurt=others.Skip(1).ToDictionary(x=>x,x=>x.ReturnDay);
                    foreach(var q in hurt.Keys)q.ReturnDay=Day+10;
                    if(ValidateLeague18(b,true)!=null || ValidateLeague18(BidR18(t,p.Id),true)==null){
                        foreach(var pair in hurt)pair.Key.ReturnDay=pair.Value;
                        continue;
                    }
                    Console.WriteLine("THIN "+t+" "+s+" "+DepthR18(t)+" "+DepthR18(s)+" "+ValidateLeague18(BidR18(t,p.Id),true));
                    foreach(var q in Farm.Where(x=>x.Team==t && Keeper42(x)))q.ReturnDay=Day+10;
                    // Scout list contains this seller only. The AI compares the price,
                    // straight sale, alternative returns and free agency itself.
                    PlanRound18(new[]{t},new[]{p});
                    var selected=LeagueBids24.SingleOrDefault(x=>x.Buyer==t);
                    AssertR18(selected!=null && selected.Fee>0 && selected.Key42==b.Key42,"selection "+selected?.Key42);
                    b=selected;
                    Console.WriteLine("CHOICE "+b.Id+" "+string.Join(" / ",b.All.Select(x=>x.Text(this,true))));
                    Advance();PostedR18(b);
                    AssertR18(new[]{t,s}.All(i=>OnDate18(i,Roster18(i),Day+1).Count(Keeper42)>=2),"both pairs");
                    Console.WriteLine("PASS one for one, fee, seller kept two");
                    return;
                }
            }
            throw new InvalidDataException("no thin case");
        }

        void ManualR18()
        {
            Club=0;TakeOffice232(0);
            var b=BidR18(0,"vhl42556","zaitsev");
            AssertR18(!Queue18(b) && !Submit24(b,null).Ok,"no AI authority");
            var d=b.Single(this);
            var answer=Decision231.Local(this,Order.Local(this,"leagueTrade").Confirmed(),new Reviewed231{League=d});
            AssertR18(answer.Ok,"manual "+answer.Text);
            Advance();
            AssertR18(d.Take.Team==0 && d.Give.Team==43 && Transactions41.Count(x=>x.Player==d.Take.Id && x.Other==d.Give.Id)==1,"manual owner");
            Console.WriteLine("PASS manual "+d.Take.Name+" / "+d.Give.Name+" fee "+d.Fee);
        }

        void HumanR18()
        {
            while(Day<81)Advance();
            AssertR18(Players.Count(x=>x.Team==Club && Keeper42(x) && x.ReturnDay<=Day)==1,"no unsolicited call");
            var p=Junior18(Club);
            long prior=AnnualWages(Club);
            AssertR18(Club==0 && p!=null && Managed(Club),"K1");
            var a=Decision231.Local(this,Order.Local(this,"graduate",p.Id));
            AssertR18(a.Ok && Farm.Contains(p),"graduate "+a.Text);
            var b=Decision231.Local(this,Order.Local(this,"promote",p.Id));
            AssertR18(b.Ok && Players.Contains(p) && AnnualWages(Club)==prior+3000000,"promote "+b.Text);
            Console.WriteLine("HUMAN "+p.Name+" "+p.Wage+" x "+p.Years);
            Replay18(Club,84,Rosters15.Root);
            AssertR18(Games.Any(g=>g.Day==82 && (g.Home==Club || g.Visitors==Club) && !g.Forfeit),"K1 saved");
        }

        void LoansR18()
        {
            var p=Farm.Single(x=>x.Team==11 && Keeper42(x) && !x.JuniorRights);
            int host=Registry7.VSlot(p.AffiliateId);
            AssertR18(Loan24(p,host) && RecallReady18(p,Day) && RecallSafe15(p),"legitimate loan");
            p.LastFarmGame=Day;Recall(p);AssertR18(Farm.Contains(p),"double match");
            p.LastFarmGame=-1;
            foreach(var q in Roster18(host).Where(x=>Keeper42(x) && x!=p).Skip(1))q.ReturnDay=Day+5;
            Recall(p);AssertR18(Farm.Contains(p),"host must keep a pair");
            Console.WriteLine("PASS assigned rights, host, no double duty");
        }

        void FarmR18()
        {
            int calls=0;
            while(Day<198){
                var loans=Farm.Where(p=>p.Team==11 && p.AffiliateId>0 && Keeper42(p) && !p.JuniorRights).ToArray();
                var host=loans.ToDictionary(p=>p,p=>Registry7.VSlot(p.AffiliateId));
                Advance();
                foreach(var p in loans.Where(p=>Players.Contains(p) && p.Team==11)){
                    var d=Transactions41.Single(x=>x.Day==Day && x.Player==p.Id && x.Kind=="вызов");
                    AssertR18(d.PayrollAfter==d.PayrollBefore && p.LastFarmGame!=Day &&
                        !Roster18(host[p]).Contains(p) && d.Public5.Conditions.Contains("Регистрация"),"recall registration");
                    Console.WriteLine("RECALL "+Day+" "+p.Name+" direct="+p.CanGoDirect+" twoWay="+p.TwoWay+" "+
                        d.Public5.Conditions+" next "+Hockey.Clubs[host[p]]+" "+DepthR18(host[p])+" / "+DepthR18(11));
                    calls++;
                }
            }
            // With the joint budget the second replacement is a registered
            // youth reserve. Check the whole spell, including return to the farm.
            var sub=Transactions41.Single(d=>d.Day==198 && d.Buyer==11 && d.Kind=="подмена");
            var player=IdR18(sub.Player);
            AssertR18(calls==1 && Keeper42(player) && player.Relief && sub.PayrollAfter==sub.PayrollBefore &&
                Transactions41.Count(d=>d.Kind=="выпуск МХЛ" && d.Player==player.Id && d.Day<177)==1,"reserve call");
            while(Day<217)Advance();
            var games=Games.Where(g=>g.Day>150 && g.Day<=217 && (g.Home==11 || g.Visitors==11)).ToArray();
            AssertR18(games.Length==24 && games.All(g=>!g.Forfeit) && games.Any(g=>g.Day==198) &&
                Farm.Contains(player) && !player.Relief && player.JuniorRights &&
                Transactions41.Count(d=>d.Player==player.Id && d.Kind=="возврат после подмены")==1,
                "reserve spell and return");
            Console.WriteLine("PASS signed recall, post-deadline reserve, return and 24 games");
        }

        void WashingtonR18()
        {
            int club=83;
            while(Day<246){
                Advance();
                if(Day==211){
                    foreach(int t in new[]{71,club}){
                        var v=Count82(t,CapYear82);
                        AssertR18(Valid82(v,CapYear82)==null,"post-trade limits");
                        Console.WriteLine("CHECK "+Hockey.Clubs[t]+" "+v.Active+" "+v.Goalies+" "+
                            (v.Floor-NhlRules82.Lower(CapYear82))+" "+(v.Limit(CapYear82)-v.Used));
                    }
                }
                foreach(var g in Games.Where(x=>x.Day==Day && x.Day>=242 && (x.Home==club || x.Visitors==club))){
                    int side=g.Home==club?0:1;
                    AssertR18(!g.Forfeit,"late game "+Day);
                    Console.WriteLine("GOAL "+Day+" "+g.Dressed88[side]+" "+
                        string.Join("/",g.Squad.Where(x=>x.Side==side && x.Goalie).Select(x=>x.Id)));
                }
            }
            Console.WriteLine("PASS Washington lineups");
        }

        void QuotaR18()
        {
            const int t=1;
            var p=Players.Single(x=>x.Team==t && Keeper42(x) && CountsAt64(t,x));
            var dual=new Player{Id="test-dual",Position=Net88,EligibleNation85="CAN",Citizenships64="CAN|RUS"};
            AssertR18(Lower7(t) && KeeperLimit64(t)==0 && !LowerPool15(t).Contains(p) &&
                ForeignQuota.CountsFor(t,dual,SeasonYear,true) && !ForeignQuota.CountsFor(t,dual,SeasonYear,false) &&
                ForeignQuota.CountsFor(21,dual,SeasonYear,true),"sport eligibility");
            dual.EligibleNation85="CHN";
            AssertR18(!ForeignQuota.CountsFor(21,dual,SeasonYear,true),"Chinese host");
            var rights=Farm.Where(x=>x.Team==t && x.JuniorRights && Keeper42(x)).ToArray();
            AssertR18(rights.Length==5 && rights.All(x=>Issue41(t,x,x,x.Wage,x.Years,automated:true)!=null),"blocked contracts");
            Console.WriteLine("PASS registered "+p.Name+" "+MarketCountry64(p,t)+" "+Issue41(t,rights[0],rights[0],3,2,automated:true));
        }

        void ReturnsR18()
        {
            var a=IdR18("nhl:8477034");var b=IdR18("nhl:8484262");
            AssertR18(!RepeatAllowed18(a,b) && CanSwap82(a,b)!=null,"v2 mirror");
            var prior=Transactions41.Last(x=>x.Kind=="Обмен НХЛ" && x.Player==a.Id);
            prior.Other="extra-contract";
            AssertR18(RepeatAllowed18(a,b),"different package");
            prior.Other=null;
            // Construct a documented change to the terms in the previous receipt.
            // Today's contracts and cap are unmodified. Use the actual execution path.
            prior.Exchange18=View18(a.Team,a,b);
            prior.Exchange18.Wage+=1000000;prior.Exchange18.End++;
            var c=Reload15(this,"terms");
            a=c.IdR18(a.Id);b=c.IdR18(b.Id);
            AssertR18(c.CanSwap82(a,b)==null,"new terms "+c.CanSwap82(a,b));
            int n=c.Transactions41.Count;
            c.ExecuteSwap82(a,b);
            AssertR18(c.Transactions41.Count==n+2 && !c.RepeatAllowed18(a,b),"new receipts");
            c=Reload15(c,"receipt");
            AssertR18(!c.RepeatAllowed18(c.IdR18(a.Id),c.IdR18(b.Id)),"saved mirror");
            Console.WriteLine("PASS NHL old receipts, different package, changed contract, executed, reload");
        }

        void DeadlineR18()
        {
            // Day 176 after the game, a simulated injury with no ready reserve.
            Day=176;
            var p=Players.First(x=>x.Team==12 && Keeper42(x));
            p.ReturnDay=Day+25;
            Round73();
            var b=LeagueBids24.FirstOrDefault(x=>x.Buyer==12 && x.Take.Any(l=>Keeper42(l.Resolve(this))));
            AssertR18(b!=null && b.Registration18==177,"Jan 24 bid");
            int n=LeagueBids24.Count;
            Round73();
            AssertR18(n==LeagueBids24.Count,"same round");
            Advance();PostedR18(b);
            AssertR18(OnDate18(12,Roster18(12),Day+1).Count(Keeper42)>=2,"ready Jan 26");
            Console.WriteLine("PASS Jan 24 -> Jan 25 "+b.Description(this,12,false));
        }

        void ClosedR18()
        {
            Round73();
            AssertR18(!LeagueBids24.Any(b=>b.Registration18>Day),"no late offer");
            Advance();
            AssertR18(!Transactions41.Any(x=>x.Day==178 && x.Buyer==12 && Lower7(x.Seller) &&
                (x.Kind=="переход" || x.Kind=="обмен")),"no late filing");
            Console.WriteLine("PASS closed window");
        }
    }
}
