using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckNewMarket(){
            var c=Career.New(0);c.BargainingSeed=806;
            // Budget space is a precondition for this negotiation scenario.
            c.Players.Where(x=>x.Team==0).OrderByDescending(x=>x.Wage).First().Wage=1;
            var p=c.Players.Single(x=>x.Id=="lis");
            var scout=ScoutProfile.Market.First(x=>c.EmployedThrough(x)>c.Day);c.Assign(p,scout);
            string initial=c.AskingTerms(p,2,1);
            var numbers=Regex.Matches(initial,@"(\d+) млн").Cast<Match>().Select(m=>int.Parse(m.Groups[1].Value)).ToArray();
            int wallet=c.Cash[0];string counter=c.Offer(p,1,2,1,1);
            Expect(counter.Contains("Встречный запрос")&&c.Cash[0]==wallet&&p.Team==1,"counter without transfer");
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(c,path);c=Saves.Read(path);p=c.Players.Single(x=>x.Id=="lis");
                Expect(c.AskingTerms(p,2,1)==initial&&c.Talks.Single().LastReply.Replace("\r","")==counter.Replace("\r",""),"quotes survive reopen");
                c.Offer(p,numbers[0]-1,2,1,numbers[1]-1);
                Expect(p.Team==0 && c.Cash[0]==wallet-numbers[1]+1 && c.Reports.Any(r=>r.PlayerId==p.Id),"negotiate below both opening asks during scouting");
                var assistant=StaffCandidate.Pool.Single(x=>x.Role==1&&x.Skill==90);int funds=c.Cash[0],payroll=c.Payroll(0);
                c.SignStaff(assistant);c.SignStaff(assistant);
                Expect(c.Staff[0].PowerPlay==90&&c.Cash[0]==funds-assistant.Price&&c.Payroll(0)==payroll,"specialist contract paid once outside cap");
                var head=StaffCandidate.Pool.First(x=>x.Role==0&&x.Profile==1);c.SignStaff(head);
                var target=c.Players.First(x=>x.Team<0);
                Expect(c.HeadProfile(0)==1&&c.CoachOpinion(target).Contains(head.Name),"new head consulted about external player");
                Saves.Write(c,path);c=Saves.Read(path);Expect(c.StaffDeals.Count(d=>d.Role!=5)==5*Hockey.Clubs.Length,"contracts saved");
                c.Day=364;c.Advance();Expect(c.StaffDeals.Count(d=>d.Role!=5)==5*Hockey.Clubs.Length-2&&c.Staff[0].PowerPlay==70&&c.HeadName(0)=="Исполняющий обязанности","contract expiration restores club staff");

                c=Career.New(0);var styles=new[]{c.SystemFor(0),c.SystemFor(1)};
                var m=c.CreateMatch(0,styles,new Player[2],true,7741);
                var quick=c.CreateMatch(0,styles,new Player[2],true,7741);
                c.PlaySlice(m,65);
                Expect(m.Elapsed==65&&m.Period==0 &&m.HomeIce.Length>=5&&m.AwayIce.Length>=5,"running clock and both lineups");
                Saves.Write(c,path);c=Saves.Read(path);m=c.Games.Single();
                while(m.Period<3)c.PlaySlice(m,35);while(quick.NextPeriod()){}
                Expect(m.Events.SequenceEqual(quick.Events)&&m.Score.SequenceEqual(quick.Score)&&m.ControlSeconds.SequenceEqual(quick.ControlSeconds)
                    &&m.CompletedPasses.SequenceEqual(quick.CompletedPasses)&&m.Squad.Select(x=>x.IceSeconds).SequenceEqual(quick.Squad.Select(x=>x.IceSeconds)),"speed and mid-shift restore preserve game");
                Expect(m.ControlSeconds.Sum()+m.LooseSeconds==m.ClockSeconds&&m.CompletedPasses.All(x=>x>0)&&m.CompletedPasses.Zip(m.PassAttempts,(a,b)=>a<=b).All(x=>x),"possession and pass ledger");
                Expect(!c.PlaySlice(m,5)&&c.MatchDays.Count==1,"one completed match");
                string source=Environment.GetEnvironmentVariable("HOCKEY_012_FIXTURE");
                if(!string.IsNullOrEmpty(source)){
                    var oldCareer=Saves.Read(Path.Combine(source,"old.xml"));var old=oldCareer.Games.Single();
                    Expect(!old.LiveModel&&old.Period==1,"load issued 0.12 game");
                    oldCareer.PlayPeriod(old);oldCareer.PlayPeriod(old);
                    Expect(old.Events.SequenceEqual(File.ReadAllLines(Path.Combine(source,"events.txt"))),"exact 0.12 continuation without invented live data");
                }
            }finally{if(File.Exists(path))File.Delete(path);}
        }
    }
}
