using System;
using System.IO;
using System.Linq;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Integration18
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Rosters15.Root=Directory.CreateDirectory("artifacts/joint18-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                foreach(string mode in args.Skip(1))
                {
                    if(mode=="cash")Career.DealJoint18(args[0]);
                    else if(mode=="summer")Career.JuneJoint18(args[0]);
                    else if(mode=="coach")Career.StaffJoint18();
                    else if(mode=="keeper")Career.KeeperJoint18(args[0]);
                    else if(mode=="nhl")Career.NhlJoint18(args[0]);
                    else throw new ArgumentException(mode);
                }
                Console.WriteLine("PASS Integration18 "+Rosters15.Root);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal static void JuneJoint18(string path)
        {
            var c=ReadR18(path,"K1-300");
            var strong=c.Calendar18(17);
            var border=c.Calendar18(13);
            var s=c.SnapshotFor62(13);
            var free=c.Players.First(p=>p.Team<0 && !p.Retired && !Keeper42(p));
            AssertR18(strong.Free>0 && border.Short>0 && !c.RoomForTerm18(s,free,70,30,2),"decline while protected");
            int count=c.Transactions41.Count;
            while(c.Day<304)c.Advance();
            c.Validate65();
            foreach(int t in new[]{11,13,17})
            {
                var moves=c.Transactions41.Skip(count).Where(x=>x.Buyer==t && x.Kind=="продление").ToArray();
                var v=c.Calendar18(t);
                Console.WriteLine($"June {t} renewals={moves.Length} wages={c.AnnualWages(t)} overdue={c.Accounts[t].Unpaid73} low={v.Low} held={v.Reserve} head={v.HeldHead}");
                if(t==17)AssertR18(moves.Length>0 && c.Accounts[t].Unpaid73==0,"affordable core");
            }
            Console.WriteLine("PASS expensive offer declined and actual summer renewal");
        }

        internal static void StaffJoint18()
        {
            var c=Setup18(4,0);
            // Keep the search open. A prepaid interim would fill this post in Staff v3.
            foreach(var x in c.StaffDeals.Where(x=>x.Club==4 && x.Role>0))x.Until=c.Day+40;
            c.FormTest17(4,10,0);
            c.HeadReview62(c.SnapshotFor62(4),true);
            long min=StaffPay30.Cash(c.StaffNeed18(4));
            AssertR18(min>0 && c.Calendar18(4).HeldHead==0,"vacancy without cash");
            c.Day++;
            c.Adjust14(4,3500000000);c.Changed62(4);
            var v=c.Calendar18(4);
            var a=c.Accounts[4];
            int mark=a.Journal.Count;
            long cash=c.Money(4);
            AssertR18(v.HeldHead==min && v.Free+min==v.Low,"one search reserve");
            AssertR18(c.HeadReview62(c.SnapshotFor62(4),true),"appointment");
            long paid=a.Journal.Skip(mark).Sum(x=>x.StaffCost);
            var after=c.Calendar18(4);
            AssertR18(paid>0 && cash-c.Money(4)==paid && after.HeldHead==0 &&
                v.Low-after.Low==paid && after.Free==v.Free+min-paid,"prepayment charged once");
            Console.WriteLine($"PASS head plan {min} actual {paid} reserve released, free {v.Free} -> {after.Free}");
        }

        internal static void KeeperJoint18(string path)
        {
            var c=ReadR18(path,"N2-147");
            // Controlled date, injury and tight discretionary margin. Prices,
            // eligibility and existing obligations still come from the copy.
            int t=12;
            c.Day=176;
            var injured=c.Players.First(p=>p.Team==t && Keeper42(p));
            injured.ReturnDay=c.Day+25;c.Changed62(t);
            long opening=c.Money(t);
            c.Adjust14(t,Math.Min(opening,c.Calendar18(t).Reserve+10000000));c.Changed62(t);
            var v=c.Calendar18(t);
            AssertR18(v.Free<=10000000 && v.Low35>0,"constrained buyer");
            c.Round73();
            var b=c.LeagueBids24.FirstOrDefault(x=>x.Buyer==t && x.Take.Any(l=>Keeper42(l.Resolve(c))));
            AssertR18(b!=null && b.Registration18==177,"keeper before close");
            var held=c.Calendar18(t);
            long pledge=Math.Max(0,b.Fee)*Million41;
            AssertR18(held.Promises>=pledge && c.Calendar18(t,b).Promises+pledge==held.Promises,"one package reservation");
            Console.WriteLine($"keeper cash={v.Cash} low35={v.Low35} low={v.Low} fee={b.Fee} first wage={b.Take[0].Wage} seller={b.Seller} held={held.Promises}");
            var copy=Reload15(c,"keeper-joint");
            c.Advance();copy.Advance();
            c.PostedR18(b);copy.PostedR18(b);
            AssertR18(c.StampR18()==copy.StampR18() && c.OnDate18(t,c.Roster18(t),178).Count(Keeper42)>=2,
                "registration and next game");
            int n=c.Transactions41.Count;
            c.SettleBatch18(true);
            AssertR18(c.Transactions41.Count==n,"duplicate execution");
            Console.WriteLine($"PASS keeper pair day 178, buyer cash {c.Money(t)}, seller cash {c.Money(b.Seller)}");
        }

        internal static void DealJoint18(string path)
        {
            // Fixed offers on a private copy. Exercise price, revalidation,
            // competing bids, release and one fee after verified coverage.
            var c=ReadR18(path,"N2-0");
            var b=c.BidR18(22,"sim100041","vhl39702");
            foreach(int t in new[]{b.Buyer,b.Seller})
            {
                var v=c.Calendar18(t);
                Console.WriteLine($"AKM side={t} cash={v.Cash} low35={v.Low35} low={v.Low} free={v.Free} fee={b.Fee}");
            }
            string issue=c.ValidateLeague18(b,true);
            Console.WriteLine("AKM original "+(issue??"approved"));
            AssertR18(issue!=null && issue.Contains("календарь") && !c.Queue18(b) && c.LeagueBids24.Count==0,"decline without reserving");
            c=ReadR18(path,"N2-0");
            var pack=c.BidR18(0,"vhl43661","nedop","zaitsev");
            var reverse=c.BidR18(22,"sim100041","vhl39702");
            var sale=c.BidR18(1,"vhl40284");
            var rival=c.BidR18(5,"vhl40284");
            var proposals=new[]{pack,reverse,sale,rival};
            c.FundingFixture18(proposals.SelectMany(x=>new[]{x.Buyer,x.Seller}));
            // Keep the original negotiated terms. A richer seller can
            // independently change its valuation at registration.
            foreach(var offer in proposals)c.RequireR18(offer);
            var winner=c.Ordered42().First(x=>x.Take[0].Id=="vhl40284");
            var copy=Reload15(c,"joint-packages");
            c.Advance();copy.Advance();
            AssertR18(c.StampR18()==copy.StampR18(),"same competition and payment");
            foreach(var offer in new[]{pack,reverse,winner})c.PostedR18(offer);
            int count=c.Transactions41.Count;
            c.SettleBatch18(true);
            AssertR18(c.Transactions41.Count==count && c.Transactions41.Count(d=>d.Player=="vhl40284" &&
                d.Kind=="переход")==1,"one winning registration");
            Console.WriteLine("PASS funded competition and package");
            c=ReadR18(path,"N1-1460");
            foreach(int t in c.FieldFor7().Paused16)
            {
                var v=c.Calendar18(t);
                if(c.Money(t)<0)AssertR18(v.Free==0 && v.First==c.Day,"negative dormant balance");
            }
            c.Advance();c.Validate65();
            Console.WriteLine("PASS dormant balances and next season");
        }

        internal static void NhlJoint18(string path)
        {
            var c=ReadR18(path,"K3-210");
            c.Advance();
            var moves=c.Transactions41.Where(x=>x.Kind=="Обмен НХЛ" && x.Buyer>=0 && x.Seller>=0 &&
                c.Players.Any(p=>p.Id==x.Player && p.Team==x.Buyer)).Reverse().ToArray();
            AssertR18(moves.Length>0,"NHL trade receipt");
            var d=moves.First(x=>x.Buyer==83 && x.Day==211);
            Console.WriteLine($"NHL receipt {d.Day} {d.Buyer} from {d.Seller}");
            c.PostTradeSheet18(d.Buyer,d.Seller);
        }

        void PostTradeSheet18(int a,int b)
        {
            var sheet=OfficialLine88(a,b,new[]{SystemFor(a),SystemFor(b)},new Player[2],193,1);
            foreach(int t in new[]{a,b})
            {
                int side=t==a?0:1;
                string error=MatchIssue15(t,1,sheet);
                int goals=sheet.Squad.Count(x=>x.Side==side && x.Goalie);
                var book=Count82(t,CapYear82);
                Console.WriteLine($"NHL {Day} club={t} active={book.Active} goalies={goals} standby={sheet.Dressed88[side]} players={sheet.Squad.Count(x=>x.Side==side)} room={book.Limit(CapYear82)-book.Used} issue={error}");
                AssertR18(error==null && goals==2 && sheet.Squad.Count(x=>x.Side==side)>=20,"post-trade admission");
            }
            Console.WriteLine("PASS NHL match admission after trade");
        }
    }
}
