using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check040(){
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            Func<int,string> file=t=>Path.Combine(dir,"club-"+t+".xml");
            try{
                var c=Career.New(3,72721);
                Expect(Affiliate.All.Length==30&&Affiliate.All.Count(x=>x.Limit==40)==11&&Affiliate.All.Count(x=>x.Limit==10)==10&&
                    Affiliate.All.Count(x=>x.Parent==3)==2&&c.Farm.Count(x=>x.Id.StartsWith("vhl"))==147,"040 real farm clubs");
                Expect(c.Farm.Concat(c.Players).GroupBy(p=>p.Id).All(g=>g.Count()==1)&&c.Farm.All(p=>p.Team>=0&&p.InSystem),"040 distinct reserve");
                var f=c.Schedule(c.SeasonYear).First(m=>m.Home==3||m.Away==3);
                c.Day=f.Day-1;
                int payroll=c.Payroll(3);
                foreach(var keeper in c.Players.Where(p=>p.Team==3&&p.Position=="Вратарь"))keeper.ReturnDay=c.Day+2;
                c.Advance();
                var m1=c.Games.Single(m=>m.Home==3||m.Away==3);
                Expect(!m1.Forfeit&&c.EmergencyCalls==1&&m1.Squad.Any(p=>p.Goalie&&p.Id.StartsWith("vhl")&&p.Played)
                    &&c.Payroll(3)==payroll,"040 Ak Bars emergency goalie");
                var reserve=c.Players.Single(p=>p.Relief);
                Expect(c.Offer(reserve,10,1,1,1).Length>0&&reserve.Team==3,"040 emergency lock");
                Saves.Write(c,file(3));c=Saves.Read(file(3));c.Advance();
                Expect(c.Farm.Any(x=>x.Id==reserve.Id&&!x.Relief)&&c.Payroll(3)==payroll,"040 relief ends after recovery");
                c=Career.New(3,1203);
                var sk=c.Players.First(p=>p.Team==3&&p.Position=="Нападающий");
                payroll=c.Payroll(3);sk.TwoWay=true;
                c.SendDown(sk,78);Expect(sk.InSystem&&sk.WaiverUntil==0&&c.Payroll(3)==payroll&&!c.Players.Contains(sk),"040 direct transfer");
                c.Day=Career.RoundDay(0)-1;c.Advance();
                Expect(c.VhlGames.Count==15&&c.VhlTable(2026).All(t=>t.Games==1)&&c.VhlStats.Any(x=>x.Id==sk.Id&&x.Minutes>0),"040 individual VHL stats");
                c.Recall(sk);Expect(!c.Players.Contains(sk),"040 no double shift");
                c.Advance();c.Recall(sk);Expect(!sk.InSystem&&c.Players.Contains(sk)&&c.Payroll(3)==payroll,"040 return without second contract");
                sk.TwoWay=false;c.SendDown(sk,91,true);
                Expect(!sk.InSystem,"040 rehab loan requires a recent injury");
                sk.ReturnDay=c.Day;c.Injuries.Add(new Injury{PlayerId=sk.Id,Day=c.Day-10,ReturnDay=c.Day});
                c.SendDown(sk,91,true);Expect(sk.ShortUntil==c.Day+21&&sk.WaiverUntil==0,"040 short assignment");
                c.Day=sk.ShortUntil-1;c.Advance();Expect(sk.WaiverUntil==c.Day+2,"040 automatic waiver");
                c.Recall(sk);Expect(sk.InSystem,"040 no recall during waiver");
                var market=Career.New(0,890);
                var early=market.FindPro("free-kruch");early.Team=0;early.TwoWay=true;
                market.SendDown(early,96);market.Day=32;market.ReleaseAgents040();
                Expect(market.Farm.Contains(early)&&market.Players.All(q=>q.Id!=early.Id),"040 early signing not duplicated at next market");
                market.Day=68;market.ReleaseAgents040();market.InviteVerba();market.InviteVerba();
                Expect(AgentData.Rows.Keys.All(id=>market.Players.Concat(market.Farm).Count(q=>q.Id==id)==1),"040 dated releases and optional tryout");
                var w=Career.New(0,456);
                var listed=w.Players.Where(p=>p.Team==3&&p.Position=="Нападающий").OrderBy(p=>p.Wage).First();
                listed.TwoWay=false;w.SendDown(listed,78);
                w.OtherPayroll[0]+=700-w.Payroll(0);w.OtherPayroll[3]+=800-w.Payroll(3);
                listed.WaiverRanks=Hockey.Teams.Reverse().ToArray();
                Expect(w.MayClaim(listed,0),"040 claim available");w.Claim(listed);w.Claim(listed);Expect(listed.Claims.Count==0,"040 withdraw");
                w.Claim(listed);w.Advance();Saves.Write(w,file(0));w=Saves.Read(file(0));
                Expect(w.Farm.Single(x=>x.Id==listed.Id).Claims.Contains(0),"040 open waiver after reload");
                w.Advance();Expect(w.Players.Count(x=>x.Id==listed.Id&&x.Team==0)==1&&w.WaiversWon==1&&!w.Farm.Any(x=>x.Id==listed.Id),"040 waiver priority");
                var prospect=w.Farm.First(x=>x.Team==0&&x.Position=="Вратарь");
                prospect.Ceiling=95;prospect.BirthYear=2006;var staff=w.Staff[0];staff.Goalkeeping=staff.Psychology=50;
                double slow=w.StyleLearning(0);w.FarmGrowth(prospect,0,true);Expect(prospect.MinutesCredit==0,"040 no time credit on bench");
                w.FarmGrowth(prospect,60,true);double baseCredit=prospect.MinutesCredit;staff.Goalkeeping=staff.Psychology=95;
                w.FarmGrowth(prospect,60,true);Expect(prospect.MinutesCredit>baseCredit*2&&w.StyleLearning(0)>slow,"040 youth coaching and adaptation");
                var star=w.Players.Where(p=>p.Team==1).OrderByDescending(p=>p.Overall).First();
                star.Overall=89;Expect(w.RivalPremium(star,0)>0&&w.RivalPremium(star,1)==0,"040 rival star");
                var match=w.CreateMatch(0,new[]{w.SystemFor(0),w.SystemFor(1)},new Player[2],true,7741);
                var a=match.Squad.First(p=>p.Side==0&&!p.Goalie);var b=match.Squad.First(p=>p.Side==1&&!p.Goalie);
                a.Temper=b.Temper=99;a.Discipline=95;b.Discipline=15;
                Expect(match.Restraint(0,10,new[]{a},new[]{b})<1&&match.Restraint(1,10,new[]{b},new[]{a})>1,"040 deterrence is conditional");
                match.Score[1]=1;a.Support=89;
                var random=new Random(531);
                for(int i=0;i<20&&match.Fights==0;i++)match.Fight(90,random,a,b);
                Expect(match.Fights==1&&match.FightSpirit[0]==1&&a.FightUntil==390&&b.FightUntil==390&&match.BoxVisits.Count(v=>v.Coincidental)==2&&
                    !match.Serving(1,110).Any()&&!match.Serving(0,110).Any()&&!match.Fight(100,random,a,b),"040 fight punishment and response");
                var coach=w.Players.First(x=>x.Team==0&&Health.Risk(x.Id+"mentor")<70);
                coach.Leadership=coach.Teamwork=coach.Discipline=coach.HockeySense=97;
                w.RetirePro(coach);
                Expect(coach.Retired&&!w.PeopleMarket.Any(s=>s.FromId==coach.Id)&&w.Graduates.Count==1,"040 training year");
                w.SeasonYear++;var alum=w.PeopleMarket.Single(s=>s.FromId==coach.Id);w.Cash[0]=100;
                w.SignStaff(alum);Saves.Write(w,file(0));w=Saves.Read(file(0));
                Expect(w.StaffDeals.Any(d=>d.Name==coach.Name)&&w.Graduates.Single().FromId==coach.Id,"040 former player hired after training");
                var officeGame=Career.New(0,177);
                while(officeGame.Day<55)officeGame.Advance();
                Saves.Write(officeGame,file(0));
                using(var form=new Office(file)){
                    form.Opacity=0;form.ShowInTaskbar=false;form.Show();Application.DoEvents();
                    Children(form).OfType<Button>().Single(x=>x.Text=="ВХЛ и резерв").PerformClick();Application.DoEvents();
                    var desk=form.Desks.Single();
                    var rows=Children(desk).OfType<ListView>().Single();
                    foreach(var title in new[]{"Таблица ВХЛ","Игра в ВХЛ","Штаб","Драки","Отказы","Резерв"}){
                        Children(desk).OfType<Button>().Single(x=>x.Text==title).PerformClick();Application.DoEvents();
                        if(title=="Таблица ВХЛ"){Expect(rows.Items.Count==30,"040 standings UI");Preview032(desk,"vhl040");}
                        if(title=="Резерв"){Expect(rows.Items.Count>0,"040 reserve UI");Preview032(desk,"farm040");}
                    }
                    Children(desk).OfType<Button>().Single(x=>x.Text=="Карточка игрока").PerformClick();
                    Children(desk).OfType<Button>().Single(x=>x.Text=="История игрока").PerformClick();Application.DoEvents();
                    Expect(form.Desks.Count==3,"040 player and history from reserve");
                    desk.Close();form.Close();Application.DoEvents();
                }
            }finally{
                foreach(var path in Directory.GetFiles(dir))File.Delete(path);
                Directory.Delete(dir);
            }
            Console.WriteLine("0.40: Ak Bars goalie, VHL round, 21 days, 48 h, claim/reload, coaching, retirement, rival premium, fights, UI passed.");
        }
    }
}
