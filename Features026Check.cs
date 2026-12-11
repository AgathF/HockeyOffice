using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check026(){
            var c=Career.New(0);c.BargainingSeed=21;
            var outside=Career.Candidates.Where(p=>p.Origin!=null).ToArray();
            Expect(outside.Count(p=>p.Origin=="НХЛ")==32 && outside.Count(p=>p.Origin=="ВХЛ")==30 &&
                outside.All(p=>CoachCard.Find(p.Name)!=null),"external clubs, coaches and dossiers");
            var blocked=outside.First(p=>p.Origin=="НХЛ"&&!c.CanApproach(p));int money=c.Cash[c.Club];
            c.HireOutside(blocked,999);Expect(money==c.Cash[c.Club] && c.HeadName(c.Club)!=blocked.Name,"relocation refusal");
            var hired=outside.First(p=>p.Origin=="ВХЛ");
            int salary=c.RequestedStaffSalary(hired),fee=c.OutsideFee(hired);
            c.HireOutside(hired,salary-1);Expect(c.Cash[c.Club]==money,"counteroffer is atomic");
            c.HireOutside(hired,salary);c.HireOutside(hired,salary);
            Expect(c.HeadName(c.Club)==hired.Name && c.Cash[c.Club]==money-salary-fee && c.HeadStyle(c.Club,2)==CoachCard.Find(hired.Name).Styles[2],"outside appointment once");

            int[] systems={c.SystemFor(0),c.SystemFor(1)};
            var match=c.CreateMatch(0,systems,new Player[2],true,7741);
            while(match.NextPeriod()){}
            c.ReviewDressingRoom(match);int count=c.Relationships.Count;int total=c.Relationships.Sum(b=>b.Games);
            c.ReviewDressingRoom(match);
            Expect(count>40&&total==c.Relationships.Sum(b=>b.Games),"actual shifts and passes update once");
            var link=c.Relationships.First(b=>!b.First.StartsWith("coach:")&&!b.Second.StartsWith("coach:")&&b.Value!=0);
            var pair=c.CreateMatch(0,systems,new Player[2],true,7741);
            var from=pair.Squad.First(p=>p.Id==link.First);var to=pair.Squad.First(p=>p.Id==link.Second);
            Expect(Math.Abs(from.PassAdjustment(to)-link.Value*.0015)<.00001,"chemistry affects named receiver");
            var skater=c.Players.First(p=>p.Team==0&&p.Position!="Вратарь");skater.Role=Hockey.Roles[2];
            string head=c.HeadName(0);
            for(int i=0;i<5;i++){
                var mock=new PeriodGame{Home=0,Away=1,Period=3,MatchCoaches=new[]{head,c.HeadName(1)}};
                c.ReviewDressingRoom(mock);
            }
            var letter=c.Inbox.First(x=>x.PlayerId==skater.Id&&x.Subject=="Разговор о работе с тренером");
            c.Respond(letter,"Согласовать пробу на три матча");var promise=c.Bond(skater.Id,"coach:"+head);
            skater.ReturnDay=1;
            c.ReviewDressingRoom(new PeriodGame{Home=0,Away=1,Period=3,MatchCoaches=new[]{head,c.HeadName(1)}});
            Expect(promise.ReviewGames==3,"injury pauses promise");skater.ReturnDay=0;
            for(int i=0;i<3;i++){var mock=new PeriodGame{Home=0,Away=1,Period=3,MatchCoaches=new[]{head,c.HeadName(1)}};
                mock.Squad.Add(new MatchPlayer{Side=0,Id=skater.Id,IceSeconds=905,Played=true});c.ReviewDressingRoom(mock);}
            Expect(promise.ReviewGames==0&&promise.GoodGames==3&&c.Inbox.Any(x=>x.Subject=="Итог разговора"&&x.PlayerId==skater.Id),"fulfilled three-match promise");
            var veteran=c.Players.First(p=>p.Team==0&&p!=skater);skater.BirthYear=2006;veteran.BirthYear=1990;
            c.LinkMentor(veteran,skater);c.LinkMentor(veteran,skater);Expect(c.Mentoring.Count==1,"unique mentoring pair");
            c.PracticePlan[0]=2;for(int i=0;i<5;i++)c.Advance();
            Expect(c.Mentoring.Single().Sessions>0,"mentoring through practice");
            var box=match.BoxVisits.First(b=>b.Released>b.Start+5);
            Expect(match.BoxAt(box.Side,box.Start+5)==box && match.BoxAt(box.Side,box.Released)!=box,"replay penalty boundaries");
            var shortBox=match.BoxVisits.FirstOrDefault(b=>b.Released<b.Start+120);
            if(shortBox!=null)Expect(match.BoxAt(shortBox.Side,shortBox.Released)!=shortBox,"goal releases penalty");
            using(var form=new Form{Size=new Size(850,760)})using(var view=new MatchIceView(c){Dock=DockStyle.Fill}){
                form.Controls.Add(view);form.Show();view.ShowShift(match);Application.DoEvents();
                var cards=view.Controls.OfType<IcePanel>().Single();var board=view.Controls.OfType<RinkBoard>().Single();
                Expect(cards.Visible && board.Visible && board.Top>=cards.Bottom,"board below visible players");
                var previewPath=Environment.GetEnvironmentVariable("HOCKEY_BOARD_026");
                if(!string.IsNullOrEmpty(previewPath)){
                    var live=c.CreateMatch(0,systems,new Player[2],true,7741);
                    while(live.Period<3&&live.BoxAt(0,live.ClockSeconds)==null&&live.BoxAt(1,live.ClockSeconds)==null)live.Step(5,true);
                    view.ShowShift(live);Application.DoEvents();
                    using(var image=new Bitmap(view.Width,view.Height)){view.DrawToBitmap(image,view.ClientRectangle);image.Save(previewPath,System.Drawing.Imaging.ImageFormat.Png);}
                }
                int height=cards.Height;c.CardsPercent=65;view.Arrange();Expect(cards.Height>height,"card resizing");
                c.BoardFirst=true;view.Arrange();Expect(board.Bottom<=cards.Top,"reorder board");
                c.HideTacticalBoard=true;view.Arrange();Expect(!board.Visible&&cards.Visible,"hide board");
            }
            var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{Saves.Write(c,file);var copy=Saves.Read(file);Expect(copy.CardsPercent==65&&copy.BoardFirst&&copy.Relationships.Count==c.Relationships.Count&&
                copy.HeadName(0)==head&&!copy.CanApproach(blocked),"relationships, preferences and agent answer persist");}
            finally{if(File.Exists(file))File.Delete(file);}
            Console.WriteLine("0.26: external market, transfer fees, chemistry, complaints, promise, penalty replay, layout and persistence passed.");
        }
    }
}
