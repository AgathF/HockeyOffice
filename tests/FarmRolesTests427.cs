using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class FarmRolesTests427
    {
        internal static void Check(bool ok,string label)
        {
            if(!ok)throw new InvalidDataException(label);
            Console.WriteLine("PASS "+label);
        }

        static void Replay(string source,string dir,bool old)
        {
            string path=Path.Combine(dir,old?"old.xml":"new.xml");
            File.Copy(source,path);
            var c=Saves.Read(path);
            var players=c.Farm.Where(p=>p.Team==0 && p.AffiliateId==96 && p.FarmRole427).ToArray();
            Check(c.Date==new DateTime(2026,10,6) && players.Length==3,"SKA, 6 October, three VHL roles");
            foreach(var p in players)
            {
                var u=p.Usage42;
                var stats=c.VhlStats.Where(s=>s.Id==p.Id);
                Check(u.Completed==1 && u.Previous.Games==10 && u.Current.Games==1 &&
                    u.Previous.Played+u.Current.Played==stats.Sum(s=>s.Games) &&
                    u.Previous.Seconds+u.Current.Seconds==60*stats.Sum(s=>s.Minutes) &&
                    u.Misses==0 && !Career.Refuses42(p) && !Career.WantsTrade42(p) &&
                    !c.Decisions().Any(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль"),
                    p.Id+" VHL sheets, minutes, decisions and sanctions");
            }
            var forward=players.Single(p=>p.Id=="vhl41260");
            var fil=players.Single(p=>p.Id=="vhl41188");
            Check(forward.Usage42.Previous.Played==10 && fil.Usage42.Previous.Played==0 &&
                c.RoleCard42(fil).Contains("Мало практики в ВХЛ") && c.RoleCard42(forward).Contains("16:30"),
                "separate VHL assessments");
            var issues=c.Inbox.Where(m=>(m.Subject==Career.Cancelled427 || m.Subject=="Обещанная роль") &&
                players.Any(p=>p.Id==m.PlayerId)).ToArray();
            Check(issues.Length==(old?3:0) && issues.All(m=>m.Seen && !string.IsNullOrEmpty(m.Resolution) &&
                m.Body.Contains("оценка отменена")),"no pending false letters");
            Check(c.Inbox.Count(m=>m.Subject==Career.Chance427 && m.PlayerId==forward.Id)==(old?0:1) &&
                !c.Decisions().Any(m=>m.Subject==Career.Chance427),"chance is optional, never sent retroactively");
            var before=players.Select(p=>new{p.Id,p.TrustOwner,p.TrustCoach,p.Morale,p.Usage42.ChanceYear427}).ToArray();
            Saves.Write(c,path);
            if(old)Check(File.ReadAllBytes(path+".pre-0427.bak").SequenceEqual(File.ReadAllBytes(source)),
                "original save retained byte for byte");
            var copy=Saves.Read(path);
            Check(copy.OldFarmSlot427==null && before.All(b=>{
                var p=copy.Farm.Single(x=>x.Id==b.Id);
                return p.FarmRole427 && p.TrustOwner==b.TrustOwner && p.TrustCoach==b.TrustCoach &&
                    Math.Abs(p.Morale-b.Morale)<.001 && p.Usage42.ChanceYear427==b.ChanceYear427;
            }),"no repeated refund or lost request on reload");
            Saves.Write(copy,path);
            Check(Directory.GetFiles(dir,Path.GetFileName(path)+".pre-0427.bak*").Length==(old?1:0),"backup created once");
            copy.Advance();
            Check(copy.Farm.Single(p=>p.Id==fil.Id).Usage42.Misses==0,"next day after reload");
        }

        static void Hotseat(string dir)
        {
            var people=new[]{Registry7.VSlot(96),0}.Select(t=>new Registration{Club=t,Name="GM"+t,Pin="TEST"+t}).ToArray();
            var file=Path.Combine(dir,"local.hcoop");
            using(var session=Session.Create(file,2,false,people,42191))
            {
                var c=session.Model;
                var home=session.Enter(0,people[0].Pin);
                var owner=session.Enter(1,people[1].Pin);
                var p=c.Farm.Single(x=>x.Id=="vhl41260");
                string card(Authority a)=>session.Handle(a,new Query{Kind="card",Target=p.Id}).Card.Contract;
                Check(!card(home).Contains("Роль в ВХЛ") && card(owner).Contains("Роль в ВХЛ"),"only owner receives private role card");
                c.TestFullFarm427(p);
                Check(!c.Inbox.Any(m=>m.Subject==Career.Chance427) && c.Desk(0).Mail.Count(m=>
                    m.Subject==Career.Chance427 && m.PlayerId==p.Id)==1,"one request for owner in second seat");
            }
        }

        [STAThread] static int Main(string[] args)
        {
            string dir=Directory.CreateDirectory("artifacts/roles-check-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                if(args.Length>0)Replay(args[0],dir,false);
                if(args.Length>1)Replay(args[1],dir,true);
                Career.NewOffice31(0,42191,true).TestFarm427(dir);
                Hotseat(dir);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        static void Check427(bool ok,string label)=>FarmRolesTests427.Check(ok,label);

        void Sheet427(Player p,int ice,bool forfeit=false)
        {
            var rows=new[]{new PublicSkater{Id="other",Name="other",Side=1,Ice=850},
                new PublicSkater{Id=p.Id,Name=p.Name,Side=1,Ice=ice}};
            var card=new VhlGame {Home=77,Away=96,Day=Day,Year=SeasonYear,Forfeit24=forfeit,
                Box=Box21.Create(LowerNames21,rows)};
            RecordFarmRoles427(card,Farm,false);
            RecordFarmRoles427(card,Farm,false);
        }

        void SeniorSheet427()
        {
            var sheet=new PeriodGame {Home=0,Away=1,Day=Day,Stage=1,Period=3};
            sheet.Squad.Add(new MatchPlayer {Side=0,Id="other",Played=true,IceSeconds=940});
            RecordRoles42(sheet);
            RecordRoles42(sheet);
        }

        internal void TestFarm427(string dir)
        {
            var p=Farm.Single(x=>x.Id=="vhl41188");
            Check427(Farm.Count(x=>x.FarmRole427)==Opening11.Rows.Values.Count(r=>r.Assignment>0) &&
                Farm.Where(x=>x.FarmRole427).All(OriginalLoan427) && !Players.Any(x=>x.FarmRole427),
                "all and only opening assignments, including RC11 changes");
            Advance();
            var u=p.Usage42;
            var owner=p.TrustOwner;
            var coach=p.TrustCoach;
            var mood=p.Morale;
            Sheet427(p,850,true);
            Check427(u.Current.Games==0,"no forfeit");
            p.ReturnDay=Day+1;
            Sheet427(p,0);
            p.ReturnDay=0;
            Check427(u.Ignored==1 && u.Current.Games==0,"no duplicate injury day");
            Day++;
            Sheet427(p,850);
            SeniorSheet427();
            Check427(u.Current.Games==1 && u.Current.Seconds==850,"VHL road game once, no KHL overlap");
            for(int i=1;i<30;i++){Day++;Sheet427(p,0);SeniorSheet427();}
            Check427(u.Completed==3 && !Refuses42(p) && !WantsTrade42(p) && owner==p.TrustOwner &&
                coach==p.TrustCoach && mood==p.Morale && !Inbox.Any(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль"),
                "three quiet periods cause no KHL penalty");
            TestUpgrade427(dir,p);

            var move=NewOffice31(0,42191,true);
            move.Advance();
            p=move.Farm.Single(x=>x.Id=="vhl41188");
            void Act(Order o)
            {
                var result=Decision231.Local(move,o);
                Check427(result.Ok,o.Kind+" "+result.Text);
            }
            Order order(string kind)=>Order.Local(move,kind,p.Id);
            Act(order("promote"));
            move.SeniorSheet427();
            Check427(p.FarmRole427 && p.Usage42.Current.Games==0 && move.RoleCard42(p).Contains("приостановлена"),
                "recall alone pauses VHL role");
            Act(order("down").With(96));
            move.Advance();
            move.Sheet427(p,800);
            Check427(p.FarmRole427 && p.Usage42.Current.Played==1,"VHL resumes on return");
            Act(order("promote"));
            var draft=order("role").Terms(0,1,1,0);
            var preview=Decision231.Estimate(move,draft);
            Check427(preview.Result.Ok && preview.Card.Request.Contains("КХЛ") && p.FarmRole427,"KHL preview is read only");
            Act(draft.Confirmed());
            Act(order("down").With(96));
            Check427(!p.FarmRole427 && p.Usage42.WaitForReview && p.Usage42.Current.Games==0,
                "explicit KHL role survives a healthy demotion");
            var slot=Path.Combine(dir,"promised.xml");
            Saves.Write(move,slot);
            move=Saves.Read(slot);
            p=move.Farm.Single(x=>x.Id=="vhl41188");
            owner=p.TrustOwner;
            for(int i=0;i<10;i++){move.Day++;move.Sheet427(p,1000);move.SeniorSheet427();}
            var issue=move.Decisions().Single(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль");
            Check427(!p.FarmRole427 && p.Usage42.Misses==1 && p.TrustOwner==owner-2 &&
                p.Usage42.Previous.Played==0 && issue.Body.Contains("после вызова"),"real KHL promise, no VHL substitution");
            var response=move.Reply232(move.Local232(),issue,"Поддержать выбор тренера",true);
            Check427(response.Ok && issue.Resolution.Contains("в фарме"),"assigned player still belongs to club");
            for(int i=0;i<20;i++){move.Day++;move.SeniorSheet427();}
            Check427(Refuses42(p) && WantsTrade42(p),"genuine breaches still escalate");
        }

        void TestUpgrade427(string dir,Player p)
        {
            var negotiated=Farm.Single(x=>x.Id=="vhl41754");
            var other=Farm.Single(x=>x.Id=="vhl41260");
            FarmRoles427=false;
            foreach(var x in Farm.Where(x=>x.FarmRole427))x.Usage42=null;
            p.Usage42=new RoleUse42{Club=0,Misses=3};
            p.TrustOwner=31;p.TrustCoach=44;p.Morale=36;
            negotiated.Usage42=new RoleUse42{Club=0,Misses=2};
            MailTo(0,negotiated.Name,"Роль согласована","КХЛ",Day-1,negotiated.Id);
            MailTo(0,negotiated.Name,"Обещанная роль","КХЛ",Day,negotiated.Id);
            other.Role=Hockey.Roles[0];
            RestoreFarmRoles427(Path.Combine(dir,"legacy.xml"));
            Check427(p.FarmRole427 && p.TrustOwner==43 && p.TrustCoach==50 && p.Morale==48 &&
                !Refuses42(p) && !WantsTrade42(p),"refund only outstanding false penalties");
            Check427(!negotiated.FarmRole427 && Refuses42(negotiated) &&
                Decisions().Any(x=>x.PlayerId==negotiated.Id && x.Subject=="Обещанная роль") &&
                !other.FarmRole427,"signed changes and negotiated KHL role protected during migration");
            var keeper=Farm.Single(x=>x.FarmRole427 && Keeper42(x));
            Day++;
            var card=new VhlGame {Home=keeper.AffiliateId,Away=96,Day=Day,Year=SeasonYear,Stage=1,
                Box=Box21.Create(LowerNames21,new[]{
                    new PublicSkater{Id="starter",Name="starter",Side=0,Ice=2400,Goalie=true},
                    new PublicSkater{Id=keeper.Id,Name=keeper.Name,Side=0,Ice=1200,Goalie=true}})};
            RecordFarmRoles427(card,Farm,false);
            var w=keeper.Usage42.Current;
            Check427(w.Relief==1 && w.Starts==0 && w.GoalieSeconds==3600 && w.Share==33,"VHL playoff goalie relief");
            p.NextWage41=4;p.NextTerm41=2;p.NextRole41=1;
            ActivateExtension64(p,p.ContractEnd41-1);
            Check427(p.FarmRole427,"future extension does not alter current scope");
            ActivateExtension64(p,p.ContractEnd41);
            Check427(!p.FarmRole427 && Promised42(p)==1,"extension activation starts new senior role");
            var acquired=Farm.First(x=>x.FarmRole427 && !Keeper42(x));
            Farm.Remove(acquired);Players.Add(acquired);acquired.AffiliateId=0;
            acquired.Usage42.Current.Played=4;
            Check427(RolePractice84(acquired)==1,"VHL does not fabricate a KHL line or special teams");
            MovePlayer(acquired,acquired.Team==0?1:0);
            Check427(acquired.Role==null && acquired.Usage42==null,"no invented senior promise after trade");
        }

        internal void TestFullFarm427(Player p)
        {
            var fixture=VhlSchedule41(SeasonYear).First(g=>g.Home==96 || g.Away==96);
            Day=fixture.Day;
            PlayLower24(fixture,null).GetAwaiter().GetResult();
            var row=fixture.Box.Read().FirstOrDefault(x=>x.Id==p.Id);
            Check427(fixture.Full24 && !fixture.Forfeit24 && p.Usage42.Current.Games==1 &&
                p.Usage42.Current.Seconds==(row?.Ice??0),"detailed VHL game counted exactly once");
            for(int i=1;i<30;i++){Day++;Sheet427(p,1000);}
            Check427(p.Usage42.Completed==3 && p.Usage42.ChanceYear427==SeasonYear &&
                p.Usage42.Misses==0,"good VHL play earns a request without a breach");
        }
    }
}
