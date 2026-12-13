using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check033(){
            var c=ClubWithCapRoom();
            c.BargainingSeed=717171;
            var options=c.ProspectClass();
            Expect(options.Length==6&&options.Select(p=>p.Id).SequenceEqual(c.ProspectClass().Select(p=>p.Id)),"fixed six prospects");
            int cap=c.Payroll(0),count=c.Players.Count;
            c.OtherPayroll[0]+=950-cap;
            c.PickRookie(options[1].Id);
            Expect(c.DraftYear==0&&c.Players.Count==count&&!c.Badges.Earned.Contains(75),"draft blocked at salary cap");
            c.OtherPayroll[0]-=950-cap;
            c.PickRookie(options[1].Id);c.PickRookie(options[2].Id);
            var pick=c.Players.Last();
            Expect(c.Payroll(0)==cap+3&&c.Players.Count==count+1&&pick.Id==options[1].Id&&pick.Jersey>0&&pick.Familiarity.Length==4,"one signed rookie");
            var mentor=c.Players.First(x=>x.Team==0&&x!=pick);mentor.BirthYear=1991;
            c.LinkMentor(mentor,pick);
            c.PracticePlan[0]=2;
            for(int i=0;i<20;i++)c.Advance();
            Expect(c.Mentoring.Single().Sessions>=10&&c.Badges.Earned.Contains(73),"ten mentoring sessions");
            var head=c.HeadName(0);
            c.Receive(pick.Name,"Разговор о работе с тренером",head,c.Day);
            var complaint=c.Inbox.Last();complaint.CoachAtIssue=head;complaint.PlayerId=pick.Id;
            c.Respond(complaint,"Отстранить главного тренера");
            Expect(c.HeadName(0)!=head&&!string.IsNullOrEmpty(complaint.Resolution),"dismissal from complaint");
            var file=Path.GetTempFileName();
            try{
                Saves.Write(c,file);c=Saves.Read(file);c.PickRookie(options[0].Id);
                Expect(c.DraftPick==pick.Id&&c.Players.Count==count+1,"draft persists after reload");
                c.Advance();
            }finally{File.Delete(file);}
            for(int i=0;i<3;i++){
                var m=new PeriodGame{Day=42+i*2,Stage=1,Period=3,Home=0,Away=1,Score=new[]{3,2},OvertimeSeconds=18,PeriodStart=new[]{1,2}};
                m.Squad.Add(new MatchPlayer{Side=0,Goals=3,Shots=3});
                c.PlayedForAwards(m);
            }
            c.PlayedForAwards(new PeriodGame{Day=49,Stage=1,Period=3,Home=0,Away=1,Score=new[]{7,1}});
            c.PlayedForAwards(new PeriodGame{Day=51,Stage=1,Period=3,Home=1,Away=0,Score=new[]{0,2},
                Squad={new MatchPlayer{Side=1,Goalie=true,Saves=31}}});
            Expect(!Enumerable.Range(66,10).Except(c.Badges.Earned).Any(),"ten game references");
            var art=MedalArt.Sheets();
            try{
                Expect(art.All(x=>x!=null),"three illustrated sources");
                for(int id=51;id<=75;id++)using(var icon=MedalArt.Icon(id,"",true,art,200)){
                    Expect(icon.GetPixel(0,0).A==0&&icon.GetPixel(100,100).A==255,"puck clipping");
                }
            }finally{foreach(var img in art)if(img!=null)img.Dispose();}
            CheckClosingDay();
            Console.WriteLine("0.33: ten awards, draft cap, reloading, mentor, head coach and artwork passed.");
        }
        static void CheckClosingDay(){
            string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Func<int,string> slot=t=>Path.Combine(root,"club-"+t+".xml");
            try{
                var c=ClubWithCapRoom();
                c.BargainingSeed=717171;
                while(c.Day<34)c.Advance();
                Saves.Write(c,slot(0));
                using(var office=new Office(slot)){
                    office.Opacity=0;office.ShowInTaskbar=false;office.Show();Application.DoEvents();
                    var view=Children(office).OfType<Button>().Single(b=>b.Text=="Драфт новичков");
                    view.PerformClick();Application.DoEvents();
                    var draft=office.Desks.Single();
                    var grid=Children(draft).OfType<ListView>().Single();
                    Expect(grid.Items.Count==6,"draft grid");grid.Items[0].Selected=true;
                    Preview032(draft,"draft");
                    Children(draft).OfType<Button>().Single().PerformClick();
                    Expect(Saves.Read(slot(0)).DraftYear==2026,"selection saved");
                    Children(office).OfType<Button>().Single(b=>b.Text=="Следующий день").PerformClick();
                    Expect(office.busyDesk!=null&&!office.busyDesk.Modal&&office.Enabled&&draft.Enabled,"live match independent title bars");
                    draft.Close();office.Close();WaitForDay(office);Application.DoEvents();
                    Expect(office.IsDisposed&&office.Desks.Count==0,"main closes during official game");
                    var loaded=Saves.Read(slot(0));
                    Expect(loaded.Day==35&&loaded.Games.Count(m=>m.Stage==1)==6&&loaded.Games.All(m=>m.Period==3),"closing safely commits the whole matchday");
                }
            }finally{Directory.Delete(root,true);}
        }
    }
}
