using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using HockeyOffice;

internal static class CoopChecks
{
    internal static void Check(bool success, string why)
    {
        if(!success) throw new Exception(why);
    }
    internal static Registration[] People(int count)
    {
        return Enumerable.Range(0,count).Select(i=>new Registration { Club=i,Name="Менеджер "+(i+1),Pin=(6100+i).ToString() }).ToArray();
    }
    internal static Overview See(Session s, Authority a)
    {
        return s.Handle(a,new Query { Kind="sync" }).View;
    }
    internal static Order Act(Session s,Authority a,string action,string id=null,int option=0)
    {
        var o=Order.Make(See(s,a),action,id);
        o.Option=option; return o;
    }
    internal static Answer Send(Session s,Authority a, Order command,bool expect=true)
    {
        var reply=s.Handle(a,new Query { Kind="act",Command=command }).Result;
        Check(reply.Ok==expect,command.Kind+" expected "+expect+" got "+reply.Text);
        return reply;
    }
    internal static void Step(Session s, Authority a,int n)
    {
        var o=Act(s,a,"skip",null,n); o.Confirm=true;
        Send(s,a,o);
    }
    internal static void Inspect(Career c)
    {
        var done=c.Games.Where(g=>g.Period==3).Reverse().ToArray();
        var recent=Hockey.Teams.SelectMany(t=>done.Where(g=>g.Home==t||g.Visitors==t).Take(5)).Distinct().ToList();
        Check(done.All(g=>g.SummaryOnly!=recent.Contains(g)), "rolling union");
        Check(c.CurrentImpact.RegularGames==c.SeasonMatches(c.SeasonYear).Count(g=>g.Stage==1),"coach sample");
        Check(c.Players.Select(x=>x.Id).Distinct().Count()==c.Players.Count,"duplicate player");
        Check(c.Room.Members.All(m=>c.Payroll(m.Club)<=c.SalaryCap),"salary cap");
    }
    static string Public(Session s, Authority a)
    {
        return LanSeries.Public(See(s,a));
    }
    [STAThread] public static void Main()
    {
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");
        foreach(int count in new[]{2,3,4})
        {
            using(var s=Session.Create(path+count,count,false,People(count),42191))
            {
                var users=Enumerable.Range(0,count).Select(i=>s.Enter(i,(6100+i).ToString())).ToArray();
                var a=users[0];var b=users[1];
                bool denied=false;
                try{s.Enter(0,"6101");}catch(UnauthorizedAccessException){denied=true;}
                Check(denied,"wrong PIN");
                bool locked=false;
                try{using(Session.Load(path+count)){} }catch(IOException){locked=true;}
                Check(locked,"exclusive host");
                var wrong=Act(s,a,"price",null,3);
                Send(s,b,wrong,false);
                var forced=Act(s,b,"skip",null,1);forced.Confirm=true;
                Send(s,b,forced,false);
                Send(s,a,Act(s,a,"skip",null,1),false);
                var p=s.Model.Players.First(x=>x.Team>=2 && !x.Known && !x.InSystem && !x.Retired);
                var scout=Act(s,b,"scout",p.Id,0);
                Send(s,b,scout);
                Check(Send(s,b,scout).Repeat,"duplicate scout");
                scout.Option=2;Send(s,b,scout,false);
                Check(s.Model.Reports.Count==0 && s.Model.Room.Members[1].Private.Reports.Count==1,"report scope");
                var goalie=s.Model.Players.First(x=>x.Team==1 && x.Position=="Вратарь" && !x.InSystem);
                Send(s,a,Act(s,a,"goalie",goalie.Id),false);
                Send(s,b,Act(s,b,"goalie",goalie.Id));
                Check(See(s,a).Goalie==null && See(s,b).Goalie==goalie.Id,"goalie privacy");
                var invalid=Act(s,b,"offer",p.Id);invalid.Amount=int.MaxValue;invalid.Seller=p.Team;
                Send(s,b,invalid,false);
                Order last=null;
                foreach(var user in users)
                {
                    last=Act(s,user,"ready");Send(s,user,last);
                    Check(s.Model.Day==(user==users.Last()?1:0),"day barrier");
                }
                Check(Send(s,users.Last(),last).Repeat && s.Model.Day==1,"repeat last ready");
                Check(users.All(x=>!See(s,x).League.Seats.Any(y=>y.Ready)),"reset");
                Step(s,a,1);
                var guest=See(s,b);
                Check(guest.Mail.Any(x=>x.Subject=="Отчёт готов") && !See(s,a).Mail.Any(x=>x.Subject=="Отчёт готов"),"mail");
                Check(users.Select(x=>Public(s,x)).Distinct().Count()==1,"public mismatch");
                Check(s.Model.Club==0 && s.Model.Room.Members[0].Private==null,"restore context");
                Console.WriteLine("PASS hotseat "+count+" PIN, lock, role, owner, goalie, reports, tamper, ready, repeat, reload pending");
            }
            using(var s=Session.Load(path+count))
            {
                Check(s.Model.Day==2 && s.Model.Room.Members.Count==count && See(s,s.Enter(1,"6101")).Mail.Any(x=>x.Subject=="Отчёт готов"),"restart mail");
                Console.WriteLine("PASS hotseat restart "+count);
            }
        }
        byte[] impact;
        string digest;
        using(var s=Session.Create(path,4,false,People(4),42191))
        {
            var a=s.Enter(0,"6100");var b=s.Enter(1,"6101");
            var c=s.Model;
            Console.WriteLine(string.Join(" | ",Hockey.Teams.Select(i=>i+":"+c.Payroll(i)+"/"+c.Cash[i])));
            var seller=c.Players.Where(p=>p.Team==0 && p.Position!="Вратарь" && !p.InSystem && !p.Relief && !p.Retired)
                .OrderBy(x=>x.Wage).FirstOrDefault(p=>c.BuyingIssue(p,1,0,85,2,2,12,0)==null);
            Check(seller!=null,"seller");
            var offer=Act(s,b,"offer",seller.Id);
            offer.Seller=0;offer.Amount=85;offer.Years=2;offer.Role=2;offer.Fee=12;offer.Confirm=true;
            Send(s,b,offer);
            Check(seller.Team==0 && See(s,a).Offers.Single().Salary==0 && See(s,s.Enter(2,"6102")).Offers.Length==0,"seller consent/privacy");
            var accept=Act(s,a,"accept",See(s,a).Offers.Single().Id);
            Send(s,b,Act(s,b,"accept",accept.Target),false);
            int before=c.Cash[1];
            Send(s,a,accept);
            Check(Send(s,a,accept).Repeat && seller.Team==1 && c.Cash[1]==before-12,"fee charged once");
            Console.WriteLine("PASS bilateral transfer "+seller.Id+" seller consent + one fee");
            Step(s,a,31);Step(s,a,4);
            var view=See(s,b);
            var g=view.League.Games.First(x=>x.Home==1 || x.Away==1);
            var replay=s.Handle(b,new Query { Kind="game",Target=g.Key }).Broadcast;
            var board=Wire.Json().Deserialize<BroadcastData>(Wire.Json().Serialize(replay)).ForBoard();
            Check(board.FrameCount>=720 && board.PositionFrames.SequenceEqual(c.Games.First(x=>Projection.GameId(x)==g.Key).PositionFrames),"tracks");
            using(var bmp=new Bitmap(680,476)) using(var gfx=Graphics.FromImage(bmp))
                foreach(int i in new[]{0,board.FrameCount/2,board.FrameCount-1}) RinkBoard.Draw(gfx,new Rectangle(0,0,680,476),board,i,0);
            Console.WriteLine("PASS public replay "+g.Key+" frames="+board.FrameCount+" rendered 3 frames");
            Step(s,a,31);Step(s,a,31);Inspect(c);
            impact=c.CurrentImpact.Pack();
            digest=Public(s,a);
            Console.WriteLine("PASS hotseat day "+c.Day+" played="+c.Games.Count+" detailed="+c.Games.Count(gm=>!gm.SummaryOnly)+" regular impact="+c.CurrentImpact.RegularGames);
        }
        using(var s=Session.Load(path))
        {
            Inspect(s.Model);
            Check(s.Model.CurrentImpact.Pack().SequenceEqual(impact),"trainer reload");
            Check(Public(s,s.Enter(0,"6100"))==digest,"reload public state");
            Console.WriteLine("PASS hotseat load, public state + exact coach accumulator");
        }
    }
}
