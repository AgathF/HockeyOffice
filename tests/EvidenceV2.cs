using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class EvidenceV2
    {
        internal static void Run()
        {
            if(string.IsNullOrEmpty(Rosters15.Root))
            {
                Rosters15.Root=Directory.CreateDirectory("artifacts/evidence-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            }
            Career.TestEvidenceV2();
        }
    }

    public partial class Career
    {
        // Controlled inputs: the game code reads real roster objects and applies the
        // actual office decisions. Score sheets and the playoff outcomes are synthetic.
        internal static void TestEvidenceV2()
        {
            var c=Fresh15(0);
            var home=c.Office62(c.Club);
            var count=home.History17.Count;
            var journal=ClubBoard23.Read232(c.Local232(),"staff",c.SeasonYear,null,0);
            var viewed=ClubBoard23.Read232(c.Local232(),"staff",c.SeasonYear,null,0);
            Assert15(journal.Rows.Any(r=>r.Cells[0].StartsWith("Правление · ") && r.Info.Contains(home.Board17.Goal)) &&
                ClubBoard23.Public232(c,"staff",c.SeasonYear,null,0)==null && count==home.History17.Count &&
                journal.Rows.Select(x=>x.Info).SequenceEqual(viewed.Rows.Select(x=>x.Info)),"private diary, no side effects");
            var team=Enumerable.Range(1,21).Select(t=>c.SnapshotFor62(t)).First(s=>s.Roster.Take(4)
                .Any(p=>p.Position=="Нападающий" && OutOfRole419(c.Map419(p,s.Team),1)<3));
            int club=team.Team;
            var incoming=c.Players.First(p=>p.Team<0 && !p.Retired && p.Position=="Нападающий" && c.Domestic82(club,p));
            c.Purpose17(club,incoming,24,0,1,2,3);
            var quote=c.Office62(club).Board17.RequestsV2.Single(x=>x.Player==incoming.Id);
            var restored=Reload15(c,"quote-v2").Office62(club).Board17.RequestsV2.Single(x=>x.Player==incoming.Id);
            Assert15(quote.SummaryV2==restored.SummaryV2 && quote.ReviewAfter==6 && quote.Alternative!=null,"request on disk");
            Console.WriteLine("request "+restored.SummaryV2);
            var dates=c.Schedule(c.SeasonYear).Select(g=>g.Day).Distinct().OrderBy(x=>x).Take(6).ToArray();
            int rival=club==11?10:11;
            string youngContracts=null;
            foreach(string kind in new[]{"long","late","young","old","unused","used","wrong","price"})
            {
                var z=Saves.Read(Path.Combine(Rosters15.Root,"quote-v2.xml"));
                z.Adjust14(club,3500000000L);
                var a=z.Office62(club);var b=a.Board17;
                a.Course=Direction62.Cup;b.Cup=4;b.Target=3;b.Crisis=false;
                var start=z.SnapshotFor62(club);
                var leader=start.Roster.Take(4).First(p=>p.Position=="Нападающий" && OutOfRole419(z.Map419(p,club),1)<3);
                var player=start.Roster.First(p=>p!=leader && p.Position=="Нападающий");
                var keeper=start.Roster.First(Keeper42);
                foreach(var p in start.Roster){p.ReturnDay=0;p.RehabDays=p.ShortUntil=p.WaiverUntil=0;}
                var addition=new Addition17{Day=0,Deal="sample",Purpose="усиление",Player=player.Id,Annual=48000000,
                    RequestV2=new RequestV2{Player=player.Id,Estimate=player.Overall,Years=2,Slot=1,Role=2}};
                var signedGoalie=new Addition17{Day=0,Deal="keeper",Purpose="развитие",Player=keeper.Id,
                    RequestV2=new RequestV2{Player=keeper.Id,Goalie=true,Slot=5,Role=2,Years=2}};
                b.Additions.Add(addition);b.Additions.Add(signedGoalie);
                bool bench=kind=="unused" || kind=="wrong" || kind=="price";
                if(kind=="price")addition.RequestV2.Estimate+=5;
                for(int i=0;i<6;i++)
                {
                    z.Day=dates[i];
                    bool missing=kind=="long"?i<5:kind=="late" && i==5;
                    leader.ReturnDay=missing?z.Day+2:0;
                    z.BeforeGamesV2();
                    var sheet=new[]{
                        new MatchPlayer{Id=player.Id,Played=true,IceSeconds=bench?180:900,Order=0,PowerSeconds=bench?0:80},
                        new MatchPlayer{Id=keeper.Id,Played=true,IceSeconds=1600,Goalie=true},
                        new MatchPlayer{Id="second",Played=true,IceSeconds=2000,Goalie=true}};
                    z.SheetV2(club,rival,2,0,i==0?2:0,sheet,null);
                    z.SheetV2(club,rival,2,0,i==0?2:0,sheet,null);
                }
                Assert15(b.ResultsV2.Count==6 && b.ResultsV2.Count(x=>x.StarOut)==(kind=="long"?5:kind=="late"?1:0),"series availability");
                Assert15(addition.Available==6 && addition.PracticeV2.Played==6 && addition.PracticeV2.Power==(bench?0:480),"actual role");
                Assert15(UnusedV2(addition)==bench && !UnusedV2(new Addition17{Available=10,Starts=1}),"minutes and unknown role");
                Assert15(signedGoalie.PracticeV2.Starts==6 && signedGoalie.PracticeV2.Share==44 && UnusedV2(signedGoalie),"goalie share despite starts");
                if(kind=="used" || kind=="unused" || kind=="price")
                {
                    var current=z.SnapshotFor62(club);
                    double initial=z.Selection17(club,player,z.ClubStyle(club));
                    var review=z.EvidenceV2For(current,new[]{new Form17{Day=z.Day,Rival=rival}});
                    double trial=z.Selection17(club,player,z.ClubStyle(club));
                    Assert15(review.Bench==(kind=="unused"?1:0) && review.Recruiting==(kind=="price"?1:0),"responsibility "+kind);
                    Assert15((trial>initial)==(kind=="unused") && (z.FocusSlotV2(club)>=0)==(kind=="price"),"follow-up "+kind);
                    Console.WriteLine(kind+" usage="+addition.Minutes+"/6, staff="+review.Bench+" selection="+(trial-initial).ToString("F1")+
                        " recruitment="+review.Recruiting+" slot="+z.FocusSlotV2(club));
                    if(kind=="unused")
                    {
                        var loaded=Reload15(z,"usage-v2").Office62(club).Board17;
                        Assert15(loaded.ResultsV2.Count==6 && loaded.Additions[0].PracticeV2.Seconds==1080 &&
                            loaded.Additions[0].TrialUntilV2==z.Day+14,"evidence reload");
                    }
                    continue;
                }
                if(kind=="wrong")
                {
                    z.ChangeCoach17(club);
                    Assert15(addition.PracticeV2==null && addition.Minutes==18 && !UnusedV2(addition),"no inherited penalty");
                    continue;
                }
                var view=z.SnapshotFor62(club);
                view.Strength=83;view.Expiring=4;view.Young=3;view.Shallow=0;view.Rank=2;view.Games=68;
                view.Cash17.Danger=false;view.Cash17.Gap=0;
                view.Needs.Gap[1]=100;
                b.IceV2=200000;b.AgeIceV2=b.IceV2*(kind=="young"?26:31);
                z.FinishSeason17(view,1,rival,1);
                bool retain=kind=="long" || kind=="young";
                Assert15((a.Course==Direction62.Cup)==retain && (z.FocusSlotV2(club)==1)==(kind=="young"),"course "+kind+" "+b.Outcome);
                Console.WriteLine(kind+" "+a.Course+" focus="+z.FocusSlotV2(club)+" "+b.Outcome);
                if(kind!="young" && kind!="old")continue;
                int first=z.Transactions41.Count;
                z.Day=(new DateTime(z.SeasonYear+1,6,1)-Fixture.Start).Days;
                z.ReviewDeals41();
                var renewed=z.Transactions41.Skip(first).Where(d=>d.Buyer==club && d.Kind=="продление").ToArray();
                var ids=string.Join(",",renewed.Select(d=>d.Player+"/"+d.Wage+"/"+d.End));
                Console.WriteLine("June "+Hockey.Clubs[club]+" "+kind+" "+renewed.Length+" payroll="+z.AnnualWages(club)+" "+ids);
                if(kind=="young")youngContracts=ids;
                else Assert15(ids!=youngContracts,"different executed renewal plans");
            }
        }
    }
}
