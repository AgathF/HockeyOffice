using System;
using System.Linq;
using HockeyOffice;
using System.Globalization;
using System.Threading;

internal static class DecadeStudy
{
    // Run on a separate in-memory copy. Do not write to the source career.
    static void CheckEmergency(string path){
        var c=Saves.Read(path);
        int start=c.EmergencyCalls;
        var schedule=c.Schedule(c.SeasonYear);
        var first=schedule.First(f=>f.Day>c.Day);
        while(c.Day<first.Day-1)c.Advance();
        int due=c.Day+17;
        foreach(var p in c.Players.Where(p=>p.Team>=0&&!p.Retired&&p.Position=="Вратарь"))p.ReturnDay=due;
        int last=Hockey.Teams.Max(t=>schedule.First(f=>f.Day>=first.Day&&(f.Home==t||f.Away==t)).Day);
        while(c.Day<last)c.Advance();
        var games=c.SeasonMatches(c.SeasonYear).Where(m=>m.Day>=first.Day&&m.Stage==1).ToArray();
        int protectedClubs=Hockey.Teams.Count(t=>games.Any(m=>(m.Home==t||m.Away==t)&&!m.Forfeit&&m.Squad.Any(p=>p.Goalie&&p.Played&&m.TeamAt(p.Side)==t)));
        Console.WriteLine("Crisis {0}: {1} clubs fielded a goalkeeper. {2} emergency calls, {3} forfeits, {4} games.",c.SeasonYear,
            protectedClubs,c.EmergencyCalls-start,games.Count(m=>m.Forfeit),games.Length);
        if(protectedClubs!=Hockey.Clubs.Length||games.Any(m=>m.Forfeit))throw new Exception("incomplete crisis cover");
    }
    static void Main(string[] args){
        if(args.Length==2&&args[0]=="crisis"){CheckEmergency(args[1]);return;}
        Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        int n=args.Length>0?int.Parse(args[0]):10;
        if(args.Length>1){
            Console.SetOut(new System.IO.StreamWriter(args[1]+".csv",false,new System.Text.UTF8Encoding(true)){AutoFlush=true});
            Console.SetError(new System.IO.StreamWriter(args[1]+".log"){AutoFlush=true});
        }
        var c=Career.New(0,42191);c.DelegateDepth=true;
        Console.WriteLine("Year;KHL;Forfeit;GoalsGame;VHL;VHLplayoffs;Emergency;Called;Sent;Waivers;Claims;Retired;Training;FormerHired;StaffUpgrades;Stars;Gmin;Dmin;Fmin;OverCapDays;Fights;FightInjuries;KHLchampion;VHLchampion;Reserve;BelowFloorDays;MaxPayroll;Young86;HeadMoves;FormerHeads;OfficialGames;FormerHeadJobs;Rich5Stars;KHLGoals;Openings");
        for(int y=0;y<n;y++){
            int t=c.SeasonYear,from=Career.August(t),e=c.EmergencyCalls,up=c.FarmCalls,down=c.FarmSends,w=c.WaiversFiled,taken=c.WaiversWon,r=c.Retirements,h=c.Graduates.Count,s=c.StaffMoves,coaches=c.HeadMoves;
            int[] minima={100,100,100};int over=0,under=0,maxPay=0;
            while(c.Day<Career.August(t+1)-1){
                c.Advance();
                if((c.Day-from)%90==0)Console.Error.WriteLine(t+" +"+(c.Day-from)+" days "+DateTime.UtcNow.ToString("HH:mm:ss"));
                foreach(var team in Hockey.Teams){
                    int payroll=c.Payroll(team);if(payroll>c.SalaryCap)over++;if(payroll<c.SalaryFloor){if(under++==0)Console.Error.WriteLine("Below floor "+team+" "+payroll+" "+c.Day);}
                    maxPay=Math.Max(maxPay,payroll);
                    var a=c.Players.Where(p=>p.Team==team&&!p.Retired).ToArray();
                    for(int i=0;i<3;i++)minima[i]=Math.Min(minima[i],a.Count(p=>p.Position==Career.FarmRoles[i]));
                }
            }
            if(c.StaffDeals.GroupBy(d=>d.Name).Any(x=>x.Count()>1)||c.StaffDeals.GroupBy(d=>new {d.Club,d.Role}).Any(x=>x.Count()>1))throw new Exception("duplicate staff");
            int vacancies=Hockey.Teams.Count(team=>!c.StaffDeals.Any(d=>d.Role==0&&d.Club==team));
            var rich=Hockey.Teams.OrderByDescending(c.AnnualSupport).Take(5).ToArray();
            var regular=c.SeasonMatches(t).Where(g=>g.Stage==1).ToArray();
            var all=c.SeasonMatches(t).Where(g=>g.Stage>0).ToArray();
            var second=c.VhlGames.Where(g=>g.Year==t).ToArray();
            var cup=c.Series.FirstOrDefault(b=>b.Stage==5);
            if(regular.Length!=748||second.Count(g=>g.Stage==0)!=870||c.VhlTable(t).Any(v=>v.Games!=58)||
                cup==null||cup.Champion()<0||c.Players.Concat(c.Farm).GroupBy(p=>p.Id).Any(x=>x.Count()>1))throw new Exception("incomplete or duplicate roster "+t);
            var vh=Affiliate.NameOf(second.Last(m=>m.Stage==4).Winner);
            c.Advance();
            Console.WriteLine(string.Join(";",new object[]{t,regular.Length,all.Count(g=>g.Forfeit),
                regular.Average(g=>g.Score.Sum()-(g.Shootout?1:0)).ToString("F3"),second.Count(g=>g.Stage==0),second.Count(g=>g.Stage!=0),
                c.EmergencyCalls-e,c.FarmCalls-up,c.FarmSends-down,c.WaiversFiled-w,c.WaiversWon-taken,c.Retirements-r,c.Graduates.Count-h,
                c.StaffDeals.Count(d=>c.Graduates.Any(u=>u.Name==d.Name)),c.StaffMoves-s,c.Players.Count(p=>p.Team>=0&&!p.Retired&&p.Overall>=86),
                minima[0],minima[1],minima[2],over,all.Sum(g=>g.Fights),all.Sum(g=>g.BoxVisits.Count(v=>v.Coincidental&&v.TimeLoss)),
                Hockey.Clubs[cup.Champion()],vh,c.Farm.Count,under,maxPay,c.Players.Count(p=>p.Team>=0&&p.AgeIn(c.SeasonYear)<=25&&p.Overall>=86),c.HeadMoves-coaches,c.Graduates.Count(a=>a.Role==0),all.Length,
                c.StaffDeals.Count(d=>d.Role==0&&c.Graduates.Any(u=>u.Name==d.Name)),
                c.Players.Count(p=>rich.Contains(p.Team)&&p.Overall>=86),regular.Sum(g=>g.Score.Sum()-(g.Shootout?1:0)),vacancies}));
            Console.Out.Flush();
            if(y==4&&args.Length>2){
                int first=c.Players.Count,secondCount=c.Farm.Count;
                Saves.Write(c,args[2]);c=Saves.Read(args[2]);
                if(c.Players.Count!=first||c.Farm.Count!=secondCount||c.SeasonYear!=t+1)throw new Exception("reload changed roster");
                Console.Error.WriteLine("Year 5 reload OK: "+first+" + "+secondCount+" players");
            }
        }
    }
}
