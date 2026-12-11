using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Xml.Serialization;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckSpatial(){
            var from=new MatchPlayer{X=14,Y=12,PassSkill=80};var to=new MatchPlayer{X=38,Y=12,PuckControl=80};
            var defender=new MatchPlayer{X=24,Y=12,LaneReading=80,Skating=80};
            double blocked=PeriodGame.LaneRisk(from,to.X,to.Y,defender);
            defender.Y=24;double open=PeriodGame.LaneRisk(from,to.X,to.Y,defender);
            double clear=PeriodGame.DeliveryChance(from,to,24,open,0);
            Expect(clear>PeriodGame.DeliveryChance(from,to,24,blocked,0)+.2,"blocking this passing lane matters");
            from.PassSkill+=10;Expect(PeriodGame.DeliveryChance(from,to,24,open,0)>clear,"pass skill matters");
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
                int outcome=m.FrameValue(i,3);
                if(outcome==0)continue;
                attempts++;if(outcome==1)accurate++;
                Expect(m.FrameValue(i,4)!=m.FrameValue(i,5) && m.Squad[m.FrameValue(i,4)].Side==m.Squad[m.FrameValue(i,5)].Side,"named receiver");
                if(outcome==2){Expect(m.Squad[m.FrameValue(i,6)].Side!=m.Squad[m.FrameValue(i,4)].Side,"named opponent cuts pass");
                    if(preview<0 && i>=6 && Enumerable.Range(i-5,6).Count(n=>m.FrameValue(n,3)>0)>=4)preview=i;}
            }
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
