using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Globalization;
using HockeyOffice;

// Standalone driver. Run against the checked Windows executable, never a modified Study.
static class ReplayRosters15
{
    static Career c;
    static int t,id,start,seasonStart;
    static int[] offsets;
    static bool lower,baseline;
    static readonly string[] Roles={"Вратарь","Защитник","Нападающий"};
    static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    static string Hash(string path){
        using(var sha=SHA256.Create())using(var f=File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","");
    }
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static object Call(string method,params object[] args)=>typeof(Career).GetMethod(method,Flags).Invoke(c,args);
    static object Static(string type,string method,object arg)=>typeof(Career).Assembly.GetType("HockeyOffice."+type)
        .GetMethod(method,Flags).Invoke(null,new[]{arg});
    static int Value(object o,string key)=>Convert.ToInt32(o.GetType().GetField(key,Flags).GetValue(o));
    static string RolesOf(IEnumerable<Player> source){
        var a=source.ToList();
        return string.Join("/",Roles.Select(pos=>a.Count(p=>p.Position==pos)));
    }
    static Player[] Pool()=> (lower?(IEnumerable<Player>)Call("Eligible73",t):
        c.Players.Where(p=>p.Team==t && !p.Retired)).Where(p=>p.ReturnDay<=c.Day && p.LastFarmGame!=c.Day &&
        p.WaiverUntil==0 && (p.AffiliateId==0 || p.AssignedDay<c.Day) &&
        (baseline || p.AppearanceDays.Count==0 || p.AppearanceDays.Last()!=c.Day)).ToArray();
    static long Cash()=>c.Cash[t]*1000000L+c.Accounts[t].Remainder;
    static int[] tracked={0,6,8,11,13,16,19,22,44,50,56,81};
    static void Audit(string phase){
        foreach(int team in tracked.Union(new[]{t})){
            var a=c.Accounts[team];var b=c.Finance65[team];
            var window=a.Journal.Skip(offsets[team]).ToArray();
            var e=window.Where(x=>x.Trace65.Source=="solidarity15");
            var annual=a.Journal.Where(x=>x.Day>=seasonStart).ToArray();
            Row("audit",phase,team,c.Day,c.Cash[team]*1000000L+a.Remainder,a.Unpaid73,Call("AnnualWages",team),
                e.Sum(x=>x.Net),b.Bought,window.Where(x=>x.Trace65.Due<=start).Sum(x=>x.Salary),
                window.Where(x=>x.Trace65.Due>start).Sum(x=>x.Salary),annual.Sum(x=>x.Due73),
                annual.Where(x=>x.Trace65.Due<seasonStart).Sum(x=>x.Salary),
                annual.Where(x=>x.Trace65.Due>=seasonStart).Sum(x=>x.Salary),
                window.Sum(x=>x.Due73),window.Sum(x=>Math.Max(0,x.Net)),-window.Sum(x=>Math.Min(0,x.Net)));
        }
        Check(c.Accounts.SelectMany(a=>a.Journal).Where(e=>e.Trace65.Source=="solidarity15").Sum(e=>e.Net)==0,"conservation");
    }
    static void CheckInherited(){
        var book=Call("Limits41",t,null,null,0,0,true,false,false,null,null,null);
        long cap=(long)book.GetType().GetField("Cap",Flags).GetValue(book);
        int limit=(int)Call("Cap73",t,0);
        int bids=0;
        foreach(var p in c.Players.Where(p=>p.Team==t && !p.Retired && !p.InSystem && p.Wage>3)){
            foreach(int buyer in Enumerable.Range(0,52).Where(x=>x!=t)){
                var bid=Call("BuyingPrice",p,buyer,true);
                if((bool)bid.GetType().GetProperty("Available",Flags).GetValue(bid))bids++;
            }
        }
        Row("inherit",cap,limit,bids);
        Check(cap==516000000 && limit==376,"inheritance");
    }
    static void Row(params object[] x)=>Console.WriteLine(string.Join(";",x));
    static void Depth(string when){
        var a=c.Accounts[t];
        var own=c.Players.Where(p=>p.Team==t && !p.Retired && !p.JuniorRights).ToArray();
        var pool=Pool();
        var all=lower?(IEnumerable<Player>)Call("LowerRoster7",id):own;
        int next=c.SeasonYear+1;
        if(when=="start" && lower){
            var rights=c.Farm.Where(p=>p.Team==t && !p.Retired && p.JuniorRights).ToList();
            Row("reserve",t,RolesOf(rights),RolesOf(rights.Where(p=>(bool)Call("CanRegister",t,p,null))),
                RolesOf(all.Where(p=>p.Team!=t && !p.JuniorRights && p.WaiverUntil==0)));
            foreach(var group in rights.GroupBy(p=>(string)Call("Issue41",t,p,p,p.Wage,p.Years,0,0,false,false,true,true,false)))
                Row("eligible",group.Key??"OK",RolesOf(group));
        }
        Row("depth",when,t,c.Date.ToString("yyyy-MM-dd"),RolesOf(own),RolesOf(pool),
            RolesOf(all.Where(p=>p.Team!=t)),RolesOf(own.Where(p=>p.ReturnDay>c.Day)),
            RolesOf(c.Farm.Where(p=>p.Team==t && !p.Retired && p.WaiverUntil==0 && p.ReturnDay<=c.Day)),
            RolesOf(own.Where(p=>p.ContractEnd41==next && p.NextTerm41==0)),
            RolesOf(own.Where(p=>p.NextTerm41>0)),Cash(),a.Unpaid73,Call("AnnualWages",t),c.WagePlans41[t],
            RolesOf(c.Players.Where(p=>p.Team<0 && !p.Retired && !p.JuniorRights && !p.InSystem && p.ReturnDay<=c.Day)));
    }
    static void Verify(){
        Check(c.Finance65.Length==84 && c.Finance65.All(x=>x.Version==2) && c.World73 && !c.PendingFixtures,"world");
        Call("Validate65");
    }
    static void RoundTrip(string file){
        Verify();
        int day=c.Day;long cash=Cash(),owed=c.Accounts[t].Unpaid73;
        string ids=string.Join(",",Pool().Select(p=>p.Id).OrderBy(x=>x));
        int matches=c.VhlGames.Count,tx=c.Transactions41.Count;
        Saves.Write(c,file);
        c=Saves.Read(file);Verify();
        Check(c.Day==day && cash==Cash() && owed==c.Accounts[t].Unpaid73 && matches==c.VhlGames.Count &&
            tx==c.Transactions41.Count && ids==string.Join(",",Pool().Select(p=>p.Id).OrderBy(x=>x)),"roundtrip");
        Row("roundtrip",day,"PASS");
    }
    static void Match(VhlGame g,string before){
        var rows=((Array)Static("Sheets24","Unpack",g.Sheet24)).Cast<object>().ToArray();
        int side=g.Home==id?0:1;
        for(int i=0;i<2;i++){
            int score=i==0?g.A:g.B,against=i==0?g.B:g.A;
            var squad=rows.Where(x=>Value(x,"Side")==i).ToList();
            var active=squad.Where(x=>Value(x,"Ice")>0).ToList();
            int goalies=active.Sum(x=>Value(x,"Goalie"));
            int goals=squad.Sum(x=>Value(x,"Goals")),ga=squad.Sum(x=>Value(x,"Against"));
            if(i==side)Row("match",c.Day,t,before,g.Full24,g.Forfeit24,score,against,
                squad.Sum(x=>Value(x,"Goalie")),squad.Count,goalies,active.Count-goalies,goals,ga);
            if(g.Forfeit24)Check(rows.Length==0,"forfeit stats");
            else if(!baseline){
                Check(goalies>0 && (g.Full24 || goalies==1 && goals==score && ga==against),"sheet");
                Check(squad.Count-goalies>=15,"short");
            }
        }
        if(baseline && c.Day==1134 && t==50)Check((side==0?g.A:g.B)==5 && (side==0?g.B:g.A)==1,"K3");
        if(baseline && c.Day==771 && t==22)Check((side==0?g.A:g.B)==3 && (side==0?g.B:g.A)==4,"V3");
    }
    static int Main(string[] args){
        try{
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=new System.Text.UTF8Encoding(false);
            Check(Hash(typeof(Career).Assembly.Location)==args[0] && Hash(args[1])==args[2],"binary / input digest");
            baseline=args[0]=="2AEC0578FF2DADFC208B30EF85DFAA74C1A9FAB4B933D27FC256DEC78F30FF2A";
            c=Saves.Read(args[1]); Verify();
            start=int.Parse(args[3]);t=int.Parse(args[4]);int days=int.Parse(args[5]);
            Check(c.Day==start && days>=0 && days<=42 && c.Club==int.Parse(args[6]) && c.BargainingSeed==int.Parse(args[7]),"fixture");
            id=(int)Static("Registry7","VId",t);
            lower=(bool)Call("Lower7",t,0);
            seasonStart=start-(c.Date-new DateTime(c.SeasonYear,8,1)).Days;
            offsets=c.Accounts.Select(x=>x.Journal.Count).ToArray();
            Depth("start");
            if(args[8]=="spot"){
                Check(!baseline && lower && ((t==50 && start==1126 && days==8 && c.BargainingSeed==99017) ||
                    (t==22 && start==761 && days==10 && c.BargainingSeed==375019)),"point");
                c.Advance();Verify();Check(c.Day==start+1,"advance");
                RoundTrip("next.xml");
                // Jump only on a disposable copy to isolate the first scheduled game.
                var g=((IEnumerable<VhlGame>)Call("VhlSchedule41",c.SeasonYear))
                    .Where(x=>x.Day>=c.Day && (x.Home==id || x.Away==id)).OrderBy(x=>x.Day).First();
                Check(g.Day==start+days,"date");
                c.Day=g.Day; Call("StaffDomestic15");
                Depth("selected");var before=RolesOf(Pool());
                Check(Pool().Any(p=>p.Position=="Вратарь") && Pool().Count(p=>p.Position!="Вратарь")>=15,"availability");
                Call("FarmGame",g.Home,g.Away,0);
                var actual=c.VhlGames.Last();
                Check(!actual.Full24 && !actual.Forfeit24 && actual.Home==g.Home && actual.Away==g.Away && actual.Day==c.Day,"simplified game");
                Match(actual,before);
                RoundTrip("end.xml");Match(c.VhlGames.Last(),before);
                return 0;
            }
            if(lower && start==1126 && t==13 && c.BargainingSeed==183221)CheckInherited();
            if(days>0)Audit("start");
            var a=c.Accounts[t];long cash=Cash(),owed=a.Unpaid73,accrued=a.Accrued73;
            int late=0,streak=0,longest=0,first=a.Journal.Count,vhl=0,technical=0;
            for(int j=1;j<=days;j++){
                Call("AdvanceToward",c.Day+1);
                string before=RolesOf(Pool());
                if(c.PendingFixtures)c.Advance();
                Check(!c.PendingFixtures && c.Day==start+j,"calendar");
                var today=c.VhlGames.Where(g=>g.Day==c.Day).ToList();
                Check(today.SelectMany(g=>new[]{g.Home,g.Away}).Distinct().Count()==2*today.Count,"duplicate game");
                foreach(var g in today){
                    vhl++;
                    if(g.Forfeit24){technical++;Row("technical",c.Day,g.Home,g.Away,g.GetType().GetField("Reason15")?.GetValue(g));}
                    if(g.Home==id || g.Away==id)Match(g,before);
                }
                if(c.Date.Day==1 || c.Date.Day==31)Depth("step");
                if(c.Accounts[t].Unpaid73>0){late++;longest=Math.Max(longest,++streak);}else streak=0;
                if(args[8]=="save" && j==days-1)RoundTrip("mid.xml");
            }
            Verify();Depth("end");
            if((t==50 && start==1126 && days==8 && c.BargainingSeed==99017) ||
               (t==22 && start==761 && days==10 && c.BargainingSeed==375019) ||
               (t==13 && start==1126 && days==4 && c.BargainingSeed==183221))
                Check(c.VhlGames.Any(g=>g.Day>start && (g.Home==id || g.Away==id) && !g.Forfeit24),"missing game");
            Row("games",vhl,technical);
            if(days>0)Audit("end");
            a=c.Accounts[t];
            var e=a.Journal.Skip(first).ToArray();
            long income=e.Sum(x=>Math.Max(0,x.Net)),cost=-e.Sum(x=>Math.Min(0,x.Net));
            long old=e.Where(x=>x.Trace65.Due<=start).Sum(x=>x.Salary),paid=e.Sum(x=>x.Salary),due=e.Sum(x=>x.Due73);
            Check(cash+income-cost==Cash() && owed+due-paid==a.Unpaid73,"flows "+(cash+income-cost-Cash())+" / "+(owed+due-paid-a.Unpaid73));
            if(days==0){
                var year=a.Journal.Where(x=>x.Day>=start-364 && x.Day<=start).ToArray();
                Row("items",t,year.Sum(x=>x.StaffCost+x.Operations),year.Sum(x=>x.Travel+x.Lodging+x.Camp),year.Sum(x=>x.Insurance),
                    year.Sum(x=>x.Rent+x.Costs),year.Sum(x=>x.Interest),year.Sum(x=>x.Tickets+x.Food+x.Drinks+x.Parking+x.Merch+x.Passes),
                    year.Sum(x=>x.Settlement+x.Investment+x.Bonus),year.Sum(x=>x.League+x.Founder+x.Region+x.Partners),year.Sum(x=>x.Due73));
            }
            Row("finance",t,start,c.Day,cash,Cash(),income,cost,owed,a.Unpaid73,a.Accrued73-accrued,due,old,paid-old,late,longest,
                e.Sum(x=>x.Interest),e.Sum(x=>x.Rescue73),e.Sum(x=>x.DebtFlow));
            foreach(var group in c.Transactions41.Where(x=>x.Day>start && (x.Seller==t || x.Buyer==t)).GroupBy(x=>x.Kind))
                Row("moves",t,group.Key,group.Count(),group.Sum(x=>x.Wage));
            foreach(var b in c.Finance65[t].Bills.Where(b=>b.Source=="farm" && b.Due>start && b.Due<=c.Day)){
                var pair=c.Finance65[b.Peer].Bills.Single(x=>x.Contract==b.Contract && x.Due==b.Due);
                Check(pair.Remaining==-b.Remaining && pair.Paid==-b.Paid,"pair");
                if(t==11 && b.Peer==51 && b.Due==1291 && c.BargainingSeed==71473)
                    Check(b.Value==-2510000 && b.Paid<0 && b.Remaining<0 &&
                        (!baseline || b.Paid==-1271316),"partial contribution");
                Row("farm",t,b.Peer,b.Due,b.Value,b.Paid,b.Remaining);
            }
            if(args[8]=="save"){RoundTrip("end.xml");c.Advance();Verify();Check(c.Day==start+days+1,"next day");}
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
