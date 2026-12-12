using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static bool KeyAt(Office form,Control focus,Keys keys)
        {
            var method=typeof(Office).GetMethod("ProcessCmdKey",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var msg=Message.Create(focus.Handle,0x100,(IntPtr)(int)keys,IntPtr.Zero);
            return (bool)method.Invoke(form,new object[]{msg,keys});
        }
        static void CheckSeasonTools()
        {
            string fixture=Environment.GetEnvironmentVariable("HOCKEY_015_FIXTURE");
            if(fixture!=null){
                foreach(string file in new[]{"v13.xml","v14.xml"}){
                    var old=Saves.Read(Path.Combine(fixture,file));var ongoing=old.Games.Single();
                    Expect(ongoing.ClockSeconds==65&&ongoing.Squad.All(x=>x.Jersey>0),"restore real legacy game and numbers");
                    Expect(old.Players.All(x=>x.Fatigue==0&&x.Rhythm==50)&&old.PracticePlan.All(i=>i==-1),"neutral legacy defaults");
                    while(ongoing.Period<3)old.PlayPeriod(ongoing);
                    Expect(ongoing.Score[0]!=ongoing.Score[1]&&ongoing.MatchPoints.Max()==2,"resolve real legacy fixture");
                }
            }
            var c=Career.New(0);c.BargainingSeed=4571;
            var p=c.Players.Single(x=>x.Id=="chebykin");
            var g=c.CreateMatch(0,new[]{0,1},new Player[2],true,156);
            var shot=g.Squad.FirstOrDefault(x=>x.Id==p.Id);
            if(shot==null){shot=g.Squad.First(x=>x.Side==0);p=c.Players.Single(x=>x.Id==shot.Id);}
            int original=p.Jersey,spare=Enumerable.Range(1,99).First(n=>!c.Players.Any(x=>x.Team==0&&x.Jersey==n));
            int occupied=c.Players.First(x=>x.Team==0&&x!=p).Jersey;c.ChangeNumber(p,occupied);
            Expect(p.Jersey==original,"reject duplicate jersey");
            c.PlaySlice(g,5);c.ChangeNumber(p,spare);Expect(p.Jersey==spare&&shot.Jersey==original,"freeze match number");
            var visitor=c.Players.First(x=>g.Squad.Any(s=>s.Side==1&&s.Id==x.Id));
            double trip=visitor.Fatigue;Expect(trip>0&&visitor.LocationClub==0,"away travel");
            c.PlaySlice(g,5);Expect(visitor.Fatigue==trip,"no repeated travel");
            shot.Jersey=0;c.RepairNumbers();Expect(shot.Jersey==original,"legacy protocol numbers");
            while(g.Period<3)c.PlayPeriod(g);
            Expect(c.Players.Any(x=>x.Fatigue>18&&x.Rhythm>50),"match workload and rhythm");
            var light=Career.New(0);var hard=Career.New(0);light.BargainingSeed=hard.BargainingSeed=786;
            light.PracticePlan[0]=0;hard.PracticePlan[0]=3;
            var l=light.Players.First(x=>x.Team==0);var h=hard.Players.First(x=>x.Id==l.Id);
            light.Advance();hard.Advance();
            Expect(h.Fatigue>l.Fatigue && h.Rhythm>l.Rhythm && h.PracticeProgress>l.PracticeProgress,"training tradeoff");
            h.Fatigue=50;hard.PracticePlan[0]=0;hard.Advance();Expect(h.Fatigue==32,"recovery");
            hard.PracticePlan[0]=3;
            for(int i=0;i<200 && !hard.Injuries.Any(x=>x.Source=="Тренировка"&&hard.Players.Any(a=>a.Id==x.PlayerId&&a.Team==0));i++)hard.Advance();
            var injury=hard.Injuries.Last(x=>x.Source=="Тренировка"&&hard.Players.Any(a=>a.Id==x.PlayerId&&a.Team==0));
            Expect(hard.Players.Single(x=>x.Id==injury.PlayerId).ReturnDay>hard.Day,"training medical restriction");
            var hire=Career.Candidates.Single(x=>x.Native==1&&x.Role==2);
            var deal=c.StaffDeals.Single(d=>d.Name==hire.Name);
            int buyer=c.Cash[0],seller=c.Cash[1],fee=c.AskFee(hire,deal);
            c.TransferStaff(hire,1,1,hire.Price);c.TransferStaff(hire,1,fee,1);
            Expect(c.Cash[0]==buyer&&c.Cash[1]==seller,"no payment on counter");
            c.TransferStaff(hire,1,fee,hire.Price);c.TransferStaff(hire,1,fee,hire.Price);
            Expect(c.Cash[0]==buyer-fee-hire.Price && c.Cash[1]==seller+fee &&
                c.Staff[0].PenaltyKill==hire.Skill&&c.Staff[1].PenaltyKill==70,"poach once and replace both roles");
            int ot=0,so=0,reg=0;
            for(int seed=0;seed<300 && (ot==0||so==0||reg==0);seed++){
                var m=c.CreateMatch(0,new[]{0,1},new Player[2],true,seed);
                while(m.NextPeriod()){}
                Expect(m.Score[0]!=m.Score[1] && m.MatchPoints.Max()==2,"winner");
                if(m.Shootout){
                    so++;Expect(!string.IsNullOrEmpty(m.DecidingShooter)&&m.OvertimeSeconds==300 && m.MatchPoints.Min()==1 && m.Score.Sum()==m.Squad.Sum(x=>x.Goals)+1,"shootout ledger");
                }else if(m.OvertimeSeconds>0){ot++;Expect(m.MatchPoints.Min()==1&&m.Squad.Sum(x=>x.Goals)==m.Score.Sum(),"overtime goal");}
                else {reg++;Expect(m.MatchPoints.Min()==0,"regulation points");}
                Expect(m.Squad.Where(x=>x.Goalie).Sum(x=>x.IceSeconds)+m.ExtraSeconds.Sum()==2*m.ClockSeconds,"keeper exposure");
            }
            Expect(ot>0&&so>0&&reg>0,"all decision types");
            Console.WriteLine("0.15: jersey repair, travel, training, medical restriction, poaching and three result types verified.");
        }
    }
}
