using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckBench()
        {
            var c=Career.New(0);
            var styles=new[]{c.SystemFor(0),c.SystemFor(1)};
            var m=c.CreateMatch(0,styles,new Player[2],true,813);
            var first=m.Squad.First(x=>x.Side==0&&x.Goalie).Id;
            var rotation=new ShiftRotation(m.Squad.Where(p=>p.Side==0&&!p.Goalie).ToArray(),0);
            var a=rotation.OnIce(3060,-1,0,null);
            var d=rotation.OnIce(3060,1,0,null);
            Expect(!a.Where(p=>!p.Defender).Select(p=>p.Id).SequenceEqual(d.Where(p=>!p.Defender).Select(p=>p.Id)),"score changes late forward line");
            var hidden=a[0].Id;
            var pk=rotation.OnIce(3060,1,-1,hidden);
            Expect(pk.Length==4 && pk.Distinct().Count()==4 && pk.All(p=>p.Id!=hidden),"four on PK and player in box excluded");
            var power=rotation.OnIce(3060,1,1,null);
            Expect(power.Length==5 && power.Count(p=>p.Defender)==2,"powerplay unit");
            for(int i=0;i<3;i++)c.PlayPeriod(m);
            for(int side=0;side<2;side++){
                var sk=m.Squad.Where(p=>p.Side==side&&!p.Goalie).ToArray();
                int seconds=0,powerTime=0,killTime=0;
                for(int frame=0;frame<m.FrameCount;frame++){
                    int own=0,opp=0;
                    for(int j=0;j<5;j++){
                        if(m.FrameValue(frame,12+(6*side+j)*3)!=PeriodGame.EmptySlot)own++;
                        if(m.FrameValue(frame,12+(6*(1-side)+j)*3)!=PeriodGame.EmptySlot)opp++;
                    }
                    int sixth=m.FrameValue(frame,27+18*side);
                    int extra=sixth!=PeriodGame.EmptySlot&&!m.Squad[sixth].Goalie?1:0;
                    seconds+=5*(own+extra);if(own>opp)powerTime+=5*(own+extra);if(own<opp)killTime+=5*own;
                }
                Expect(sk.Sum(p=>p.IceSeconds)==seconds,"skater time through regulation and overtime");
                Expect(sk.Sum(p=>p.KillSeconds)==killTime && sk.Sum(p=>p.PowerSeconds)==powerTime,"special teams time conserved");
                Expect(m.Squad.Where(p=>p.Goalie&&p.Side==side).Sum(p=>p.IceSeconds)+m.ExtraSeconds[side]==m.ClockSeconds,"goalies share all played time");
                Expect(sk.Where(p=>p.Played).All(p=>p.IceSeconds>0),"no bench appearance");
            }
            Expect(c.Players.Any(p=>p.Morale!=50),"match changes individual mood");
            var previous=c.Staff[0].PowerPlay;
            var home=c.Profile(0,styles[0],null);var away=c.Profile(1,styles[1],null);
            double baseForecast=Career.Forecast(home,away,true).HomeGoals;
            c.Staff[0].PowerPlay+=10;
            var stronger=c.CreateMatch(0,styles,new Player[2],true,813);
            Expect(stronger.SpecialFactor[0]>m.SpecialFactor[0] && stronger.SpecialFactor[1]==m.SpecialFactor[1]
                && stronger.Rates[0]>baseForecast,"PP assistant affects forecast and live matchup");
            c.Staff[1].PenaltyKill+=10;
            Expect(Math.Abs(c.CreateMatch(0,styles,new Player[2],true,813).SpecialFactor[0]-m.SpecialFactor[0])<.00001,"PK offsets PP edge");
            c.Staff[1].PenaltyKill-=10;c.Staff[0].PowerPlay=previous;
            // Equal preparation isolates the previous day's workload in the choice of starter.
            c.Advance();
            var scorer=m.Squad.First(p=>!p.Goalie&&p.Played&&p.Side==0);
            var actual=c.Players.Single(p=>p.Id==scorer.Id);
            double prior=c.RecentSelection(actual,0);
            scorer.Goals+=5;
            Expect(c.RecentSelection(actual,0)>=prior && c.RecentSelection(actual,0)>0,"coach considers recent output");
            var keepers=c.Players.Where(p=>p.Team==0&&p.Position=="Вратарь").ToArray();
            foreach(var k in keepers){k.Attributes=(int[])keepers[0].Attributes.Clone();k.Overall=80;k.Morale=50;k.Familiarity=(double[])keepers[0].Familiarity.Clone();}
            var heavy=m.Squad.Single(x=>x.Id==first);heavy.IceSeconds=3600;
            foreach(var backup in m.Squad.Where(x=>x.Goalie&&x.Side==0&&x!=heavy))backup.IceSeconds=0;
            Expect(c.Profile(0,styles[0],null).Starter!=heavy.Name,"rest a busy starter");
            var goalie=c.Players.Single(x=>x.Id==first);
            var profile=c.Profile(0,styles[0],goalie);c.Staff[0].Goalkeeping+=10;
            Expect(c.Profile(0,styles[0],goalie).Goalie>profile.Goalie,"goalie coach preparation");
            var p1=c.Players.First(p=>p.Team==0&&!keepers.Contains(p));p1.Morale=34;
            c.Session(p1);double recovered=p1.Morale;c.Session(p1);
            Expect(recovered>34 && p1.Morale==recovered,"once daily psychology appointment");
            c.Advance();Expect(p1.Morale>recovered,"daily recovery");
            var unit=c.DepthChart("Нападающий").ToList();
            foreach(var p in unit){p.Attributes=new[]{75,75,75,75,75,75};p.Overall=75;p.Morale=50;p.Familiarity=new double[]{60,60,60,60};}
            unit[2].Attributes[1]=94;unit[3].Attributes[2]=95;
            var selected=c.DepthChart("Нападающий").ToArray();
            Expect(selected[0]==unit[2] && selected[1]==unit[3],"finisher and passer occupy distinct jobs");
            var legacy=Environment.GetEnvironmentVariable("HOCKEY_LEGACY_PERIOD");
            if(!string.IsNullOrEmpty(legacy)){
                var career=Saves.Read(Path.Combine(legacy,"old.xml"));var old=career.Games.Single();
                Expect(old.BenchVersion==0&&old.Period==1&&career.Staff.Length==2&&career.Players.All(p=>p.Morale==50),"load original 0.11 file");
                career.PlayPeriod(old);career.PlayPeriod(old);
                Expect(old.Events.SequenceEqual(File.ReadAllLines(Path.Combine(legacy,"events.txt"))),"old match continues with original events");
                Expect(career.CreateMatch(0,styles,new Player[2],true,8).BenchVersion==1,"new match uses coaching after migration");
            }
        }
        static void SampleBench()
        {
            var c=Career.New(0);
            var styles=new[]{c.SystemFor(0),c.SystemFor(1)};
            const int count=600;
            long[] evenByLine=new long[4];int[] ppGoals=new int[2],attempts=new int[2];
            long goals=0;
            for(int seed=1;seed<=count;seed++){
                var match=c.CreateMatch(0,styles,new Player[2],true,unchecked(103991*seed));
                while(match.NextPeriod()){}
                goals+=match.Score.Sum();
                foreach(var p in match.Squad.Where(x=>x.Side==0&&!x.Defender&&!x.Goalie))
                    evenByLine[p.Order/3]+=p.IceSeconds-p.PowerSeconds-p.KillSeconds;
                for(int side=0;side<2;side++){ppGoals[side]+=match.PowerGoals[side];attempts[side]+=match.Penalties[1-side];}
            }
            Console.WriteLine("Bench sample, {0} games: goals {1:F2}, SKA trio EV minutes per player: {2}, PP={3}/{4} and {5}/{6}",
                count,(double)goals/count,string.Join(", ",evenByLine.Select(t=>(t/(180.0*count)).ToString("F2"))),ppGoals[0],attempts[0],ppGoals[1],attempts[1]);
        }
    }
}
