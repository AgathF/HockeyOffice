using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HockeyOffice
{
    public partial class Career
    {
        // One scheduled game only. Do not advance the other leagues or start a session.
        internal PeriodGame OfficialGoalie85(Fixture f, OfficialViewer view) =>
            OfficialMatch(NhlStage82(f), f.Home, f.Away, view).GetAwaiter().GetResult();
    }

    internal static class GoalieNhl85Checks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok) throw new InvalidDataException("G85 goalie: "+detail);
        }

        [STAThread] static void Main()
        {
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            Run();
        }

        internal static void Run()
        {
            var c=Career.NewOffice31(NhlRules82.Team("DAL"),8293,true);
            Check(c.LocalCap82("register",null)==null,"Dallas registration");
            var f=c.NhlSchedule82(2026).First(x=>x.Home==c.Club || x.Away==c.Club);
            c.Day=f.Day;
            var background=c.NhlSchedule82(2026).First(x=>x.Home!=c.Club && x.Away!=c.Club);
            var other=c.CreateMatch(background.Home,background.Away,new[]{0,0},new Player[2],true,42191);
            Check(!other.Spatial && other.Live418==null && !other.Active322 &&
                other.IceRules322==League322.Legacy,"background mode");

            var match=c.OfficialGoalie85(f,lineup=>{
                var game=lineup(null);
                Check(game.IceRules322==League322.Nhl && game.Active322,"activation at puck drop");
                for(int end=0;end<2;end++)
                {
                    var ice=game.IceFor322(end);
                    var centre=new Spot322(30,14);
                    Check(Math.Abs(ice.D(centre)-27*60.96/60)<1e-8 &&
                        Math.Abs(ice.L(new Spot322(30,28))-25.908/2)<1e-8 &&
                        ice.Legal(ice.At(-.02,3.35)) && !ice.Legal(ice.At(-.02,3.38)),
                        "physical NHL geometry at end "+end);
                }
                return Task.FromResult(game);
            });
            Check(match.Stage==1 && match.Period==3 && !match.Forfeit && match.FrameCount>=720 &&
                match.Plays322!=null && match.Plays322.Count>0 && match.ShotLog.Any(s=>s.Move322!=null),
                "official result and keeper decisions");
            var saved=Saves.ReadOfficial41(match.ArchivedSheet);
            var json=Wire.Json().Serialize(Projection.Replay(c,Projection.GameId(match)));
            Check(!json.Contains("Live418") && !json.Contains("Returning322") && !json.Contains("Seed"),
                "private state in replay");
            var guest=Wire.Json().Deserialize<BroadcastData>(json).ForBoard();
            foreach(var copy in new[]{saved,guest})
            {
                Check(copy.IceRules322==League322.Nhl && match.PositionFrames.SequenceEqual(copy.PositionFrames)
                    && Wire.Json().Serialize(match.Plays322)==Wire.Json().Serialize(copy.Plays322),
                    "NHL sheet and board anchors");
                foreach(var clip in match.Plays322.Where(x=>x.G.Count>1))
                {
                    var original=new IceMotion(match,clip.Frame,.5f);
                    var replay=new IceMotion(copy,clip.Frame,.5f);
                    Check(original.Puck==replay.Puck &&
                        original.Players[clip.Keeper].Point==replay.Players[clip.Keeper].Point,
                        "mid-step motion "+clip.Frame);
                }
            }
            var summary=CompactYear.Summarize(match);
            Check(summary.SummaryOnly && summary.FrameCount==0 && summary.Plays322==null,"summary without paths");
            var legacy=new PeriodGame{Home=f.Home,Away=f.Away};
            Check(!legacy.Active322 && legacy.IceFor322(0).LengthScale==1 &&
                legacy.IceFor322(0,shot:true).LengthScale==match.IceFor322(0).LengthScale,
                "G82 unmarked match");
            Console.WriteLine("PASS NHL {0:yyyy-MM-dd} {1}:{2}, frames {3}, keeper clips {4}, outlets {5}, HS41 + in-memory board, background + legacy.",
                c.Date,match.Score[0],match.Score[1],match.FrameCount,match.Plays322.Count,
                match.Plays322.Count(x=>x.Contact>0 && x.Move!=Move322.Stick));
        }
    }
}
