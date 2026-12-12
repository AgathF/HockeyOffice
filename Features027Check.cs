using System;
using System.Linq;
using System.IO;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check027(){
            var c=Career.New(0);
            var p=c.Players.First(x=>x.Team==0);
            var mild=new Injury{PlayerId=p.Id,Day=0,ReturnDay=5};
            int ceiling=p.Ceiling;
            c.RegisterInjury(p,mild,new Random(1));
            Expect(ceiling==p.Ceiling && mild.Reconditioning==0,"minor injury recovery");
            var heavy=new Injury{PlayerId=p.Id,Day=0,ReturnDay=80};
            int seed=Enumerable.Range(0,100).First(k=>new Random(k).NextDouble()<.2);
            c.RegisterInjury(p,heavy,new Random(seed));
            Expect(heavy.PotentialLoss>0 && ceiling-p.Ceiling==heavy.PotentialLoss && p.RecoveryLoss==1,"lasting injury");
            c.Day=heavy.ReturnDay-1;c.Advance();
            Expect(p.RehabDays==21,"post-clearance conditioning");
            double rehab=p.Efficiency();p.RehabDays=0;Expect(rehab<p.Efficiency(),"conditioning changes match efficiency");
            var young=c.Players.First(x=>x.Id=="free-kruch");young.BirthYear=2008;young.NaturalFitness=80;young.PeakAge=25;
            Expect(young.AgingRate(2027,0)>0,"young skater progression");
            young.BirthYear=1990;double fit=young.AgingRate(2027,0);young.NaturalFitness=56;
            Expect(fit>young.AgingRate(2027,0) && young.AgingRate(2027,0)<young.AgingRate(2027,2),"fitness and skill-specific decline");
            var career=Career.New(0);
            int fiveThree=0,fourFour=0,n=0;double ppWidth=0,pkWidth=0;
            for(int k=0;k<36;k++){
                var m=career.CreateMatch(0,new[]{k%4,(k/4)%4},new Player[2],true,7247+k*199);
                while(m.NextPeriod()){}
                for(int f=0;f<720;f++){
                    int t=f*5;
                    var visits=new[]{m.Serving(0,t),m.Serving(1,t)};
                    if(visits[0].Length+visits[1].Length==0)continue;
                    double[] widths=new double[2];
                    for(int side=0;side<2;side++){
                        int offset=12+side*18,count=0;double low=28,high=0;
                        for(int i=0;i<5;i++){
                            int j=offset+i*3,id=m.FrameValue(f,j);if(id==PeriodGame.EmptySlot)continue;
                            Expect(!visits[side].Any(v=>v.Player==m.Squad[id].Id),"penalized player off ice");
                            count++;double y=m.FrameValue(f,j+2)/4.0;low=Math.Min(low,y);high=Math.Max(high,y);
                        }
                        Expect(count==5-visits[side].Length,"strength in recorded frame");widths[side]=high-low;
                    }
                    int difference=visits[1].Length-visits[0].Length;
                    if(Math.Abs(difference)==2)fiveThree++;
                    if(visits[0].Length==1 && visits[1].Length==1)fourFour++;
                    int power=difference>0?0:1,carrier=m.FrameValue(f,2);
                    if(Math.Abs(difference)!=1 || visits[power].Length>0 || carrier==PeriodGame.EmptySlot || m.Squad[carrier].Side!=power)continue;
                    double x=m.FrameValue(f,0)/4.0;
                    if((power==0?x:60-x)<42)continue;
                    ppWidth+=widths[power];pkWidth+=widths[1-power];n++;
                }
            }
            Expect(fiveThree>0&&fourFour>0 && n>100 && ppWidth/n>pkWidth/n+2,"actual shorthanded geometry");
            Console.WriteLine("0.27: {0} offensive-zone 5v4 possession frames. Width PP {1:F2} m; PK {2:F2} m. 5v3 frames {3}, 4v4 frames {4}.",n,ppWidth/n,pkWidth/n,fiveThree,fourFour);
        }
    }
}
