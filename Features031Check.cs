using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check031(){
            Expect(Career.Sponsors.Length==22&&Career.Sponsors.Count(p=>int.Parse(p[3])>0)==20,"sponsor references");
            var c=Career.New(0);c.AudienceSeed=145;
            var b=c.Accounts[0];var f=c.Schedule(c.SeasonYear).First(x=>x.Home==0);
            c.Day=f.Day-7;c.IssuePasses(0);c.FinanceDay();
            var sale=b.Orders.Single(x=>x.Day==f.Day);
            long locked=sale.Revenue;
            var plan=c.Outlook(1);
            b.Ticket=10000;
            Expect(locked>0&&plan.SequenceEqual(c.Outlook(1)),"no advance price oracle");
            c.Day=f.Day-3;c.FinanceDay();
            var quote=c.Gate(0,f.Away,f.Day,1,false);
            Expect(quote.Tickets>=locked&&b.Orders.First(x=>x.Day==f.Day).Revenue>=locked&&quote.Crowd<=c.Capacity(0),"advance seats and receipts locked");
            long fixedFee=c.PartnerBase(0,b.Agreement);
            b.Loyalty=99;
            Expect(c.PartnerBase(0,b.Agreement)==fixedFee,"sponsor guarantee frozen");
            long cash=c.Money(0);c.Promote();c.Promote();Expect(cash-c.Money(0)==3000000,"one campaign");
            var path=Path.GetTempFileName();
            try{
                Saves.Write(c,path);var saved=Saves.Read(path);
                Expect(saved.Gate(0,f.Away,f.Day,1,false).Tickets==c.Gate(0,f.Away,f.Day,1,false).Tickets,"box office replay stable");
            }finally{File.Delete(path);}
            var auction=ClubWithCapRoom();var free=auction.Players.First(p=>p.Id=="free-kruch");
            int room=auction.Payroll(0);
            auction.Offer(free,40,2,1,0,10);
            Expect(auction.SigningCharge(0)==0&&auction.AgentOffers.Single().Signing==10,"no payment before agreement");
            auction.Advance();auction.Advance();
            Expect(free.Team==0&&auction.SigningCharge(0)==10&&auction.Payroll(0)==room+50&&auction.Accounts[0].Journal.Sum(e=>e.Signing)==10,"bonus once and cap");
            Expect(auction.Badges.BonusSignings.Contains(free.Id),"paid signing bonus linked to the right player");
            var sk=c.Players.First(p=>p.Team==0);
            Func<int,Injury> diagnose=level=>{
                b.Medics=level;var injury=new Injury{PlayerId=sk.Id,Day=c.Day,ReturnDay=c.Day+32};
                c.RegisterInjury(sk,injury,new Random(0));return injury;
            };
            var standard=diagnose(0);var clinic=diagnose(2);
            Expect(clinic.ReturnDay<standard.ReturnDay&&clinic.Reconditioning<standard.Reconditioning,"rehab and clearance");
            var m=new PeriodGame{UnitMovement=true,Home=0,Away=20,Day=c.Day};
            var major=new PenaltyVisit{Side=0,Released=300,Minutes=5};
            var dbl=new PenaltyVisit{Side=0,Released=240,Minutes=4};
            m.BoxVisits.AddRange(new[]{major,dbl});m.ReleasePenalty(35,0);
            Expect(dbl.Released==155&&major.Released==300,"double minor shortened");
            m.ReleasePenalty(80,0);m.ReleasePenalty(95,0);
            Expect(dbl.Released==80&&major.Released==300,"major stays active");
            Expect(ArenaAudio.Audible(10)&&!ArenaAudio.Audible(25)&&!ArenaAudio.Audible(100),"high speed suppression");
            Expect(Broadcast.Fact(c,m,0).Contains(Hockey.Clubs[0])&&Broadcast.Fact(c,m,1).Contains(Hockey.Clubs[20]),"alternating teams");
            foreach(string name in "click close sign goal shot whistle".Split(' '))
                Expect(new FileInfo("Sound/"+name+".mp3").Length>1000,name);
            Expect(Directory.GetFiles("Sound","*.mp3").Length==6,"only six sound effects in the build");
            CheckMedals();
            Console.WriteLine("0.31: 45 career and 5 profile conditions, resets, audio, facts, sales, sponsorship, bonus, penalties and rehab passed.");
        }
        static void CheckMedals(){
            var c=Career.New(0);var b=c.Accounts[0];
            Expect(Career.Awards.Length==75&&Career.Awards.Select((a,i)=>int.Parse(a[0])==i+1).All(x=>x),"75 entries in order");
            foreach(var row in Career.Awards)using(var image=MedalArt.Puck(int.Parse(row[0]),row[3],true))Expect(image.Width==84,row[1]);
            var path=Path.GetTempFileName();
            try{
                var profile=new MedalProfile(path);
                c.NotifyAward=id=>profile.Add(c,id);
                c.PlayedForAwards(new PeriodGame{Home=0,Away=1,Day=1,Period=3,Score=new[]{7,0}});
                Expect(!c.Badges.Earned.Contains(1),"exhibition excluded");
                for(int i=1;i<=68;i++){
                    int side=i>34?1:0;
                    var m=new PeriodGame{Home=side==0?0:20,Away=side==0?20:0,Day=i,Stage=1,Period=3};
                    m.Score[side]=7;m.MatchPoints=new int[2];m.MatchPoints[side]=2;m.PowerGoals[side]=3;m.ShortGoals[side]=1;
                    m.Shootout=i==1;m.OvertimeSeconds=i==1?300:i==2?60:0;
                    if(i<=2){m.Score[1]=6;m.MatchPoints[1]=1;}
                    if(side==1){m.Score[0]=1;m.ShotLog.Add(new LocatedShot{Goal=true,Side=0,Second=200});}
                    m.Squad.Add(new MatchPlayer{Side=side,Goals=3,Assists=4});
                    m.Squad.Add(new MatchPlayer{Side=side,Goalie=true,Saves=40});
                    if(side==0)b.Journal.Add(new ClubEntry{Day=i,Capacity=100,Crowd=100});
                    c.Games.Add(m);c.PlayedForAwards(m);c.PlayedForAwards(m);
                }
                Expect(c.Badges.Won==68,"no duplicate result");
                c.Day=c.Schedule(c.SeasonYear).Last().Day;
                c.Series.Add(new CupSeries{Home=0,Away=3,Stage=2,FirstDay=c.Day+3});c.CheckSeasonAwards();
                c.Series.Clear();
                for(int stage=2;stage<=5;stage++){
                    var set=new CupSeries{Stage=stage,Home=0,Away=stage,FirstDay=c.Day+2};
                    for(int i=0;i<4;i++){set.Winners.Add(0);c.Day+=2;c.Games.Add(new PeriodGame{Home=0,Away=stage,Day=c.Day,Stage=stage,Period=3,Score=new[]{1,0}});}
                    c.Series.Add(set);c.CheckSeasonAwards();
                }
                c.Series.Clear();c.Series.Add(new CupSeries{Stage=2,Home=0,Away=1,FirstDay=c.Day-12,Winners=new List<int>{1,1,1,0,0,0,0}});
                c.CheckSeasonAwards();
                c.StaffDeals.RemoveAll(s=>s.Club==0&&s.Role==0);
                c.StaffDeals.Add(new StaffContract{Club=0,Role=0,Name="Андрей Разин"});c.TrackOffice();
                var players=c.Players.Where(p=>p.Team==0&&p.Position=="Нападающий").Take(4).ToArray();
                players[0].Overall=76;c.TrackDevelopment();players[0].Overall=90;c.TrackDevelopment();
                for(int i=0;i<3;i++)c.Acquisition(players[i],32+i);
                var star=players[3];star.Overall=99;star.Wage=140;star.Signed=true;
                c.Cash[1]=1000;c.OtherPayroll[1]=-500;c.SellTo(star,1);
                c.Cash[0]=1000;b.Loyalty=90;c.TrackOffice();
                c.PlayedForAwards(new PeriodGame{Day=c.Day,Home=0,Away=1,Stage=1,Period=3,Score=new[]{1,0}});
                b.Debt=Career.Million;c.PayMonth(0);
                b.Work=1;b.Completion=c.Day;c.CompleteWorks(0);
                c.Day=Career.August(c.SeasonYear+1)-1;c.CheckSeasonAwards();
                var missing=Enumerable.Range(1,45).Except(c.Badges.Earned).ToArray();
                Expect(missing.Length==0,"missing awards "+string.Join(",",missing));
                foreach(int i in new[]{1,10}){var alt=Career.New(i);profile.Add(alt,1);profile.Add(alt,26);}
                c.ResetAwards();Expect(c.Badges.Earned.Count==0&&new MedalProfile(path).Has(50),"independent reset");
                Expect(Enumerable.Range(46,5).All(profile.Has),"all five cross-career awards");
                c.Unlock(1);profile.Reset();Expect(c.Badges.Earned.Contains(1)&&!new MedalProfile(path).Has(1),"profile cleared separately");
                c.Unlock(1);Expect(profile.Has(1),"win can be earned again");
                c.Unlock(4);profile.Reset();c.Unlock(4);Expect(profile.Has(4),"earn a shutout again after profile reset");
            }finally{File.Delete(path);}
        }
    }
}
