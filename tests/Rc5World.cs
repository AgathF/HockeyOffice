using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Rc5World
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static Career Start(int team)
        {
            var c=Career.NewOffice31(team,4286,true);
            Check(c.Club==team && c.HasNhl82 && c.World73 && c.Offices7.Distinct().Count()==84 &&
                c.Fixtures7(team,c.SeasonYear).Any(f=>f.Home==team || f.Away==team),
                "01.08.26 · "+Directory24.Label(team)+" · 84 offices");
            return c;
        }

        static void Morning(Career c)
        {
            int day=(new DateTime(2026,9,2)-Fixture.Start).Days;
            c.Day=day-1;
            c.AdvanceToward(day);
            Check(c.PendingFixtures && c.Day==day && !c.VhlGames.Any() && !c.MatchesOn(day).Any(),
                "pause for VHL-only slate · "+Directory24.Label(c.Club));
            int t=Registry7.VSlot(105);
            long dues=c.Accounts[t].Accrued73;
            c.Advance();
            var g=c.VhlGames.Single(x=>x.Day==day);
            Check(!c.PendingFixtures && c.Day==day && c.Accounts[t].Accrued73==dues &&
                c.Accounts[t].Journal.Count(e=>e.Day==day && e.Capacity>0)==1 &&
                c.ClubRow7(t,2026).Played==1 && g.Full24==(c.Club==t),
                "one VHL game, gate and payroll · "+g.A+"–"+g.B+" · "+(g.Full24?"full":"background"));
        }

        static void Renewal(Career c)
        {
            c.Day=(new DateTime(2027,1,1)-Fixture.Start).Days;
            var p=c.Reserve82.First(x=>x.Team==c.Club && x.ContractEnd41==2027 &&
                c.RenewalWindow82(x)==null && c.RenewalRoster86(x) && !Career.Refuses42(x) && x.NextWage41==0);
            int now=p.Wage, pay=c.RenewalAsk41(p,1,0);
            var draft=Order.Local(c,"renew",p.Id).Terms(c.Club,pay,1,0);
            Check(Projection.Actions82(c,p).HasFlag(PlayerOptions231.Renew) &&
                Decision231.Estimate(c,draft).Result.Ok && p.NextWage41==0,
                "own NHL reserve · shared preview and no early signing");
            var confirm=draft.Confirmed();
            var answer=Decision231.Local(c,confirm);
            Check(answer.Ok && p.Wage==now && p.NextWage41==pay && c.Reserve82.Contains(p) &&
                !Projection.Actions82(c,p).HasFlag(PlayerOptions231.Renew) && Decision231.Local(c,confirm).Repeat,
                "one extension, current salary intact · "+answer.Text);
            long projected=(c.FutureCap41(c.Club,2027)-c.FutureCap41(c.Club,2027,drop:p))/10;
            c.Day=(new DateTime(2027,7,1)-Fixture.Start).Days;
            c.DraftDay84();
            c.FinanceDay82();
            var actual=c.CapView82(c.Club).Rows.Single(x=>x.Id==p.Id);
            Check(actual.Reserve && actual.Charge==projected && p.Wage==pay && p.NextWage41==0 &&
                actual.Cash==(p.TwoWay?90000L:pay*100000L) && p.ContractEnd41==2028,
                "01.07 · reserve extension, cap charge "+actual.Charge+" USD, cash "+actual.Cash+" USD");
        }

        static void Final(Career c)
        {
            int a=105,b=89;
            c.Day=Career.August(2026)+302;
            for(int i=0;i<4;i++)c.VhlGames.Add(new VhlGame{Year=2026,Stage=4,Home=a,Away=b,A=3,B=1,Day=c.Day-6+2*i});
            c.FinishLower7(c.VhlGames.Last());
            c.FinishLower7(c.VhlGames.Last());
            var v=c.Seasons5.Single(x=>x.League==History5.V);
            Check(v.Champion==Registry7.VSlot(a) && v.Score=="4:0" && v.Clubs.Count==30,
                "prepared VHL final · "+v.Headline+" · one award");
            c.Day=(new DateTime(2027,6,2)-Fixture.Start).Days;
            c.DraftDay84();
            c.Day=(new DateTime(2027,6,9)-Fixture.Start).Days;
            int h=NhlRules82.Team("DAL"),r=NhlRules82.Team("BOS");
            var final=new CupSeries{Stage=5,FirstDay=c.Day-12,Home=h,Away=r,Winners={h,h,r,r,h,r}};
            c.NhlCups82.Add(new SeasonBook{Year=2026,Series={final}});
            c.PlayNhl82().GetAwaiter().GetResult();
            c.AdvanceNhlCup82();
            c.PlayNhl82().GetAwaiter().GetResult();
            c.AdvanceNhlCup82();
            var n=c.Seasons5.Single(x=>x.League==History5.N);
            Check(n.Champion==final.Champion() && n.Score=="4:3" &&
                c.MatchesOn(c.Day).Count(x=>x.Stage==5)==1 && final.Winners.Count==7,
                "background NHL final from 3:3 · "+n.Headline+" · one game");
        }

        static void Summer(Career c,string slot)
        {
            c.Day=(new DateTime(2027,6,27)-Fixture.Start).Days;
            c.DraftDay84();
            c.DraftDay84();
            var b=c.Draft84;
            Check(b.Picks.Count==224 && b.Picks.Select(x=>x.PlayerId).Distinct().Count()==224 &&
                b.Picks.All(x=>x.Method=="ИИ" && b.Find(x.PlayerId).Owner==x.Owner),
                "background draft · 224 distinct rights, first pick "+b.Picks[0].Name);
            c.Day=(new DateTime(2027,7,1)-Fixture.Start).Days;
            c.DraftDay84();
            c.FinanceDay82();
            var signed=c.Reserve82.Where(p=>b.Find(p.Id)?.Entry==2027).ToArray();
            c.DraftDay84();
            Check(signed.Length>0 && c.Reserve82.Count(p=>b.Find(p.Id)?.Entry==2027)==signed.Length &&
                signed.All(p=>!b.Find(p.Id).Held && p.Signed && !c.Players.Contains(p)),
                "01.07 · "+signed.Length+" first contracts in reserve without duplicate registration");
            var player=signed.First();
            c.Day=Career.August(2027)-1;
            c.Advance();
            string prior=Convert.ToBase64String(player.Profile31.Points);
            c.AgeForTest33(player);
            Check(c.SeasonYear==2027 && c.NhlSchedule82(2027).Length==1344 &&
                c.VhlSchedule41(2027).Count()==870 && c.Schedule(2027).Length==748 &&
                player.Opening.Year==2027 && player.Progress33.LastAge==2027 &&
                Convert.ToBase64String(player.Profile31.Points)==prior && player.Progress33.Appearances==0,
                "01.08.27 · new K/V/N schedules, one age review, zero invented reserve games");
            Saves.Write(c,slot);
            var copy=Saves.Read(slot);
            Check(copy.SeasonYear==2027 && copy.Club==c.Club && copy.Closed5(2026,History5.V).Score=="4:0" &&
                copy.NhlChampion82(2026)==c.NhlChampion82(2026) && copy.Draft84.Picks.Count==224 &&
                copy.Reserve82.Single(p=>p.Id==player.Id).Progress33.LastAge==2027,
                "reload · both champions, picks and player ledger");
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                var dir=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "..","world86-"+Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                if(args.Length==0 || args.Contains("starts"))
                {
                    var north=Start(NhlRules82.Team("DAL"));
                    var view=Projection.Draft84(north,north.Club);
                    Check(view.Picks.Any(x=>x.Round==2 && x.Origin==Hockey.Clubs[north.Club] &&
                        x.Owner==Hockey.Clubs[NhlRules82.Team("VAN")]) &&
                        view.Pool.First().Detail.Contains("млн USD") && DraftPlan86.Value(1)>DraftPlan86.Value(7) &&
                        Projection.Draft84(north,NhlRules82.Team("VAN"))==null,
                        "draft index, projected USD and private desk · "+view.Summary);
                    Morning(north);
                    Renewal(north);
                    Morning(Start(Registry7.VSlot(105)));
                }
                if(args.Length==0 || args.Contains("summer"))
                {
                    var c=Start(0);
                    Morning(c);
                    Final(c);
                    Summer(c,Path.Combine(dir,"world.xml"));
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
