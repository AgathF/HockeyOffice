using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Xml.Serialization;

namespace HockeyOffice
{
    static partial class Check
    {
        static void VerifyOvertimeSteps(Career c,int[] styles){
            for(int seed=1;seed<100;seed++){
                var full=c.CreateMatch(12,0,styles,new Player[2],true,seed);
                while(full.NextPeriod()){}
                if(full.OvertimeSeconds<15)continue;
                var live=c.CreateMatch(12,0,styles,new Player[2],true,seed);
                for(int i=0;i<720;i++)live.Step(5,true);
                Expect(live.PlayingOvertime && live.FrameCount==720,"enter overtime without skipping frames");
                live.Step(5,true);
                var serializer=new XmlSerializer(typeof(PeriodGame));
                using(var stream=new MemoryStream()){serializer.Serialize(stream,live);stream.Position=0;live=(PeriodGame)serializer.Deserialize(stream);}
                while(live.Period<3){int before=live.FrameCount;live.Step(5,true);
                    Expect(live.FrameCount==before+1,"one live OT frame");}
                Expect(full.PositionFrames.SequenceEqual(live.PositionFrames) && full.Events.SequenceEqual(live.Events) && full.Score.SequenceEqual(live.Score),
                    "quick versus live including saved overtime");return;
            }
            throw new Exception("missing overtime fixture");
        }
        static void CheckSpatial(){
            var from=new MatchPlayer{X=14,Y=12,PassSkill=80};var to=new MatchPlayer{X=38,Y=12,PuckControl=80};
            var defender=new MatchPlayer{X=24,Y=12,LaneReading=80,Skating=80};
            double blocked=PeriodGame.LaneRisk(from,to.X,to.Y,defender);
            defender.Y=24;double open=PeriodGame.LaneRisk(from,to.X,to.Y,defender);
            double clear=PeriodGame.DeliveryChance(from,to,24,open,0);
            Expect(clear>PeriodGame.DeliveryChance(from,to,24,blocked,0)+.2,"blocking this passing lane matters");
            from.PassSkill+=10;Expect(PeriodGame.DeliveryChance(from,to,24,open,0)>clear,"pass skill matters");
            var keeper=new MatchPlayer{PuckControl=70,Positioning=78,Skating=70,Release=78};
            double frozen=PeriodGame.FreezeChance(keeper,11),cross=PeriodGame.LateralBonus(6,23,keeper);
            keeper.PuckControl=90;keeper.Skating=90;
            Expect(PeriodGame.FreezeChance(keeper,11)>frozen && PeriodGame.LateralBonus(6,23,keeper)<cross,"rebound control and lateral mobility");
            Expect(PeriodGame.LateralBonus(6,10,keeper)==0,"pass on same wing");
            Console.WriteLine("freeze at 11 m, skill 70/90: "+frozen.ToString("P1")+" / "+PeriodGame.FreezeChance(keeper,11).ToString("P1"));
            var career=Career.New(12);var styles=new[]{career.SystemFor(12),career.SystemFor(0)};
            var m=career.CreateMatch(12,0,styles,new Player[2],true,1234);
            var stepped=career.CreateMatch(12,0,styles,new Player[2],true,1234);
            for(int i=0;i<17;i++)stepped.Step(5);
            var serializer=new XmlSerializer(typeof(PeriodGame));
            using(var stream=new MemoryStream()){serializer.Serialize(stream,stepped);stream.Position=0;stepped=(PeriodGame)serializer.Deserialize(stream);}
            while(m.NextPeriod()){}while(stepped.Step(5)){}
            Expect(m.FrameCount==m.ClockSeconds/5 && m.PositionFrames.SequenceEqual(stepped.PositionFrames)
                && m.Events.SequenceEqual(stepped.Events),"deterministic replay after save, regulation and overtime");
            int attempts=0,accurate=0;int preview=-1;
            for(int i=0;i<m.FrameCount;i++){
                for(int j=0;j<12;j++){
                    int k=12+j*3,id=m.FrameValue(i,k);
                    if(id!=PeriodGame.EmptySlot)Expect(id<m.Squad.Count && m.FrameValue(i,k+1)<=240 && m.FrameValue(i,k+2)<=112,"roster and rink bounds");
                }
                int outcome=m.PassOutcome(i);
                if(outcome==0)continue;
                attempts++;if(outcome==1)accurate++;
                Expect(m.FrameValue(i,4)!=m.FrameValue(i,5) && m.Squad[m.FrameValue(i,4)].Side==m.Squad[m.FrameValue(i,5)].Side,"named receiver");
                if(outcome==2){Expect(m.Squad[m.FrameValue(i,6)].Side!=m.Squad[m.FrameValue(i,4)].Side,"named opponent cuts pass");
                    if(preview<0 && i>=6 && Enumerable.Range(i-5,6).Count(n=>m.PassOutcome(n)>0)>=4)preview=i;}
            }
            Expect(Enumerable.Range(0,m.FrameCount).Any(i=>m.PassWall(i)!=0) && m.ShotLog.Any(s=>s.Frozen),"banked pass and frozen save in the match");
            Expect(m.Squad.Sum(p=>p.PassesTried)==attempts && m.Squad.Sum(p=>p.PassesMade)==accurate &&
                m.Squad.Sum(p=>p.DrawsTried)==2*m.Squad.Sum(p=>p.DrawsWon) && m.Squad.Sum(p=>p.Takeaways)==
                Enumerable.Range(0,m.FrameCount).Count(i=>m.PassOutcome(i)==2),"individual action totals");
            VerifyOvertimeSteps(career,styles);
            Expect(attempts==m.PassAttempts.Sum() && accurate==m.CompletedPasses.Sum(),"pass ledger reconciles");
            Expect(m.ShotLog.All(p=>p.X>=1&&p.X<=59&&p.Y>=1&&p.Y<=27),"shots have actual coordinates");
            Console.WriteLine("Spatial replay: {0} frames, {1} passes, {2} complete, {3} shots",m.FrameCount,attempts,accurate,m.ShotLog.Count);
            string image=Environment.GetEnvironmentVariable("HOCKEY_BOARD_PREVIEW");
            if(image!=null){Expect(preview>=0,"interception example");using(var bmp=new Bitmap(850,1500))using(var g=Graphics.FromImage(bmp)){
                g.Clear(Color.White);for(int mode=0;mode<3;mode++)RinkBoard.Draw(g,new Rectangle(0,mode*500,850,500),m,preview,mode);
                bmp.Save(image,System.Drawing.Imaging.ImageFormat.Png);
            }}
        }
    }
}



