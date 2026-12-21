using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Threading;
namespace HockeyOffice
{
    internal static class Rc10Checks
    {
        internal static void Require(bool ok,string message)
        { if(!ok)throw new Exception(message); }
        internal static void DelegateCommerce(Career c)
        {
            var a=c.Accounts[c.Club].Retail6;
            if(!a.DelegateDeals)Require(Decision231.Local(c,Order.ClubLocal231(c,"partners/auto",1)).Ok,"partners");
            if(!a.AutoStock)Require(Decision231.Local(c,Order.ClubLocal231(c,"store/auto",1)).Ok,"stock");
        }
        static void Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            string dest=Directory.CreateDirectory(args[1]).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dest);
            foreach(string mode in args.Skip(2))
            {
                if(mode=="k1"){
                    var c=Saves.Read(Path.Combine(args[0],"runA/K1/opening.xml"));
                    var a=c.Accounts[c.Club];
                    Require(c.Club==0 && !a.Retail6.DelegateDeals && !a.Retail6.AutoStock,"K1 baseline");
                    DelegateCommerce(c);
                    for(int i=0;i<32;i++)c.Advance();
                    long partners=a.Journal.Sum(x=>x.Partners),stock=a.Journal.Sum(x=>x.Detail6?.StockPaid??0);
                    Console.WriteLine("K1 partners {0}, stock {1}, merch {2}, debt {3}",partners,stock,a.Journal.Sum(x=>x.Merch),a.Unpaid73);
                    Require(partners>0 && stock>0 && a.Accrued73==a.Paid73+a.Accrued+a.Unpaid73,"accrual/commerce");
                    string path=Path.Combine(dest,"k1.xml");Saves.Write(c,path);
                    var x1=Saves.Read(path).Accounts[c.Club];
                    Require(x1.Retail6.DelegateDeals && x1.Retail6.AutoStock && x1.Paid73==a.Paid73,"finance reload");
                }
                if(mode=="offline")
                {
                    var people=CoopChecks.People(2);
                    people[0].Club=NhlRules82.Team("BOS");people[1].Club=NhlRules82.Team("DAL");
                    using(var s=Session.Create(Path.Combine(dest,"room-"+Guid.NewGuid().ToString("N")+".hcoop"),2,false,people,8293))
                    {
                        Require(!s.Lan,"offline only");
                        s.Model.RoomCheck10(people[1].Club);
                    }
                }
                if(mode=="pair")Saves.Read("artifacts/base9/v2-71.xml").PairCheck10();
                if(mode=="ltir")Saves.Read("artifacts/base9/v2-58.xml").LongCheck10();
                if(mode=="v3")Saves.Read(Path.Combine(args[0],"runA/V3/year-2027.xml")).LocalCheck10();
                if(mode=="camp30")Saves.Read(Path.Combine(args[0],"runI/N2/camp-2030.xml")).Camp10();
                if(mode=="camp")Saves.Read(Path.Combine(args[0],"runL/N2/camp-2031.xml")).Camp10();
                if(mode=="cap")Saves.Read("artifacts/base9/v2-58.xml").CapCheck10(dest);
                if(mode=="game" || mode=="late" || mode=="draft"){
                    var c=Career.NewOffice31(NhlRules82.Team("DAL"),8293,true);
                    Require(c.NhlPayroll82.Count(x=>x.Emergency88!=null)==32,"registry");
                    if(mode=="game")c.IceCheck10();
                    if(mode=="late")c.LateCheck10();
                    if(mode=="draft")c.ContractCheck10();
                }
                Console.WriteLine("PASS "+mode);
            }
        }
    }

    public partial class Career
    {
        static void Must10(bool ok,string s)=>Rc10Checks.Require(ok,s);
        internal void Camp10()
        {
            int t=Club;
            for(int i=0;i<=10;i++){
                var v=Count82(t,CapYear82);
                Console.WriteLine("{0:d} {1} {2} floor {3}, gap {4}, offers {5} {6}",Date,Hockey.Clubs[t],v.Active,v.Floor,
                    NhlRules82.Lower(CapYear82)-v.Floor,string.Join(" ",AgentOffers.Where(o=>o.Club==t).Select(o=>o.Wage)),CheckRegistration82(t));
                if(i!=10)Advance();
            }
            Must10(CheckRegistration82(t)==null && Count82(t,CapYear82).Floor>=NhlRules82.Lower(CapYear82),"camp");
        }
        internal void ContractCheck10()
        {
            var choices=Draft84.Unsigned.Where(p=>{var r=Draft84.Find(p.Id);return r.Held && !Managed(r.Owner) && EntryIssue84(r,p,r.Owner)==null;}).ToArray();
            Console.WriteLine("Eligible: "+choices.Length);
            ComputerContracts84();
            var group=choices.Where(p=>Reserve82.Contains(p)).ToList();
            Must10(group.Count!=0 && group.All(p=>Draft84.Find(p.Id).Entry==CapYear82 && !Players.Contains(p) && p.TwoWay),"ELC");
            Console.WriteLine("New ELC "+group.Count);
            Day+=45;
            int up=0;
            foreach(var team in Nhl82.Teams.Where(t=>!Managed(t)))
            {
                var old=Subs82(team).ToArray();
                if(!Promote88(team))continue;
                var winner=old.Single(p=>Players.Contains(p));
                Must10(winner.AssignedDay==Day && Valid82(Count82(team,CapYear82),CapYear82)==null,"trial guard");
                up++;
            }
            Console.WriteLine("Trials "+up);
            Must10(up>0,"trial selected");
        }
        internal void RoomCheck10(int t)
        {
            var f=NhlSchedule82(2026).First(x=>x.Home==t && x.Away==Club || x.Away==t && x.Home==Club);
            Day=f.Day;
            var g=OfficialGoalie85(f,lineup=>{
                var m=lineup(null);
                m.Unfit88.Clear();
                foreach(var k in m.Squad.Where(x=>x.Goalie && m.TeamAt(x.Side)==t))m.Unfit88[k.Id]=300;
                return System.Threading.Tasks.Task.FromResult(m);
            });
            var e=Book82(t).Emergency88;
            Must10(Club==NhlRules82.Team("BOS") && e.Appearances==1 && Desk(t).Mail.Any(x=>x.Subject.Contains("Вратарская бригада")) &&
                !Inbox.Any(x=>x.Subject.Contains("Вратарская бригада")),"private injury mail");
            var restored=Saves.ReadOfficial41(g.ArchivedSheet);
            Must10(restored.Squad.Single(p=>p.Id==e.Id).IceSeconds>0,"official archived appearance");
            string json=Wire.Json().Serialize(Projection.Replay(this,Projection.GameId(g)));
            Must10(json.Contains(e.Id) && !json.Contains("Unfit88") && !json.Contains("Deferred") &&
                !json.Contains("Bench88") && !json.Contains("Emergency88"),"public replay");
            Console.WriteLine("Shared local session, guest injury, mailbox and archived public replay");
        }
        internal void IceCheck10()
        {
            Day=NhlSchedule82(2026).First().Day;
            int other=NhlRules82.Team("BOS");
            var e=Book82(Club).Emergency88;
            Must10(e.Eligible(Day),"eligible");
            e.ProGames=81;Must10(!e.Eligible(Day),"pro");e.ProGames=15;
            e.LastPro=2023;Must10(!e.Eligible(Day),"recent");e.LastPro=2022;
            e.NhlSpc=1;Must10(!e.Eligible(Day),"SPC");e.NhlSpc=0;
            PeriodGame Sim(int home,int away,int count,bool awayInjury=false)
            {
                var g=OfficialLine88(home,away,new int[2],new Player[2],42191,1);
                g.Unfit88.Clear();
                foreach(var k in g.Squad.Where(p=>p.Side==(awayInjury?1:0) && p.Goalie).Take(count))g.Unfit88[k.Id]=300;
                while(g.NextPeriod()){}
                Must10(g.Exits88?.Count==count,"exits "+g.Exits88?.Count);
                Must10(g.Squad.Any(x=>IsEbug88(x.Id) && x.IceSeconds>0)==(count==2),"activation");
                return g;
            }
            Sim(Club,other,1);
            Sim(other,NhlRules82.Team("SJS"),2,true);
            var first=Sim(Club,other,2);
            var second=Sim(Club,other,2);
            Must10(first.Score.SequenceEqual(second.Score) && first.Squad.Select(x=>x.IceSeconds).SequenceEqual(second.Squad.Select(x=>x.IceSeconds)),"determinism");
            Games.Add(first);FinishPlayedMatch(first);Complete88(first);RecordGame5(first);
            var ebug=first.Squad.Single(p=>p.Id==e.Id);
            var saved=Saves.ReadOfficial41(Saves.PackOfficial41(first));
            Must10(saved.Squad.Single(x=>x.Id==e.Id).IceSeconds==ebug.IceSeconds && saved.Exits88.Count==2,"replay");
            Must10(e.UsedLast && e.Appearances==1 && !Everyone31().Concat(Reserve82).Any(p=>p.Id==e.Id),"scope");
            Must10(new YearStats5(this,SeasonYear).Rows.Any(x=>x.Id==e.Id && x.Games==1 && x.Seconds==ebug.IceSeconds),"stats");
            Must10(Main82(Club).Count(p=>Keeper42(p) && p.ReturnDay>Day)>=2,"medical");
            Day++;Morning88(Book82(Club));Cover88(Book82(Club),true,true);
            Must10(Standby88(Club,1)==null,"no repeat");
            Console.WriteLine("EBUG seconds {0}, saves {1}, next regular G {2}",ebug.IceSeconds,ebug.Saves,Main82(Club).Count(p=>Keeper42(p) && p.ReturnDay<=Day));
        }
        internal void LateCheck10()
        {
            Day=NhlSchedule82(2026).First().Day;
            foreach(var p in Main82(Club).Where(Keeper42)){
                p.ReturnDay=Day+10;Injuries.Add(new Injury{Day=Day,PlayerId=p.Id,ReturnDay=p.ReturnDay});
            }
            Must10(Standby88(Club,2)==null && Standby88(Club,1)!=null && CanStart88(Club,1),"warm-up check");
            var g=OfficialLine88(NhlRules82.Team("BOS"),Club,new int[2],new Player[2],42201,1);
            while(g.NextPeriod()){}
            Must10(g.Squad.Any(p=>p.Side==1 && IsEbug88(p.Id) && p.IceSeconds>0),"warm-up start");
        }
        internal void LocalCheck10()
        {
            while(Date.Day%7!=2)Day++;
            foreach(var p in Players.Where(x=>x.Team==Club && Keeper42(x)).Skip(1))p.ReturnDay=Day+20;
            DomesticDepth88();
            var bid=AgentOffers.FirstOrDefault(o=>o.Club==Club && o.Automatic41 && Players.Any(p=>p.Id==o.PlayerId && Keeper42(p)));
            Must10(bid!=null && bid.Due>Day && bid.Due<=Day+2,"domestic goalie offer");
        }
        internal void PairCheck10()
        {
            int t=NhlRules82.Team("SJS"),op=NhlRules82.Team("BOS");
            var b=Book82(t);var e=b.Emergency88;
            foreach(var p in Main82(t).Where(Keeper42))
                Injuries.Add(new Injury{Day=Day,PlayerId=p.Id,ReturnDay=p.ReturnDay});
            var g=OfficialLine88(op,t,new int[2],new Player[2],42201,1);
            while(g.NextPeriod()){}
            Complete88(g);
            Must10(e.UsedLast && e.Appearances==1,"late EBUG");
            Day++;Morning88(b);BeforeGame88(t,1,42191);
            Must10(Main82(t).Count(p=>Keeper42(p) && p.ReturnDay<=Day)>=2 && Standby88(t,1)==null && CheckRegistration82(t)==null,"restore pair");
            var next=OfficialLine88(t,op,new int[2],new Player[2],42191,1);
            Must10(next.Squad.Count(x=>x.Side==0 && x.Goalie && !IsEbug88(x.Id))==2,"regular pair");
            next.Unfit88.Clear();
            foreach(var k in next.Squad.Where(x=>x.Side==0 && x.Goalie))next.Unfit88[k.Id]=300;
            while(next.NextPeriod()){}
            Complete88(next);
            Must10(e.Appearances==2 && next.Exits88.Count==2,"second game two new injuries");
        }
        internal void LongCheck10()
        {
            Day+=5;
            int t=NhlRules82.Team("SJS");
            var b=Book82(t);
            var p=Main82(t).First(Keeper42);
            p.ReturnDay=Day+55;
            ResetCalls88(b,false);
            var v=Count82(t,b.Year);
            Known82(Main82(t).First(x=>!Keeper42(x) && Known82(x,b.Year)!=null),b.Year).Cap+=v.Limit(b.Year)-v.Used-100000;
            Cover88(b,true,true);
            Must10(b.Exempt.Contains(p.Id) && b.Emergency88.Calls.Any(c=>c.Role==Net88 && !c.Exception) &&
                Count82(t,b.Year).Exception==0 && Standby88(t,1)==null,"LTIR first");
        }
        internal void CapCheck10(string dest)
        {
            Day+=5;
            int t=NhlRules82.Team("SJS");
            var b=Book82(t);var e=b.Emergency88;
            var injured=Main82(t).First(Keeper42);
            injured.ReturnDay=Day+10;
            ResetCalls88(b,false);
            var v=Count82(t,b.Year);
            Known82(Main82(t).First(p=>!Keeper42(p) && Known82(p,b.Year)!=null),b.Year).Cap+=v.Limit(b.Year)-v.Used-100000;
            Cover88(b,true,true);
            Must10(!e.Calls.Any() && Standby88(t,1)!=null,"first emergency bench");
            var g=OfficialLine88(t,NhlRules82.Team("BOS"),new int[2],new Player[2],42191,1);
            g.Unfit88.Clear();while(g.NextPeriod()){}
            ChargeDay88(b);Complete88(g);
            Must10(e.ShortLast && e.UsedLast && e.Deferred==0 && e.Appearances==0,"bench only");
            Day++;Cover88(b,true,false);ChargeDay88(b);
            Must10(e.Calls.Count==0 && e.Deferred==0,"rest before second game");
            Day++;
            Cover88(b,true,true);
            var call=e.Calls.Single(x=>x.Exception);
            ChargeDay88(b);long cost=e.Deferred;ChargeDay88(b);
            v=Count82(t,b.Year);
            Console.WriteLine("Exception {0}, excess {1} carry {2}",call.Id,cost,Carry88(t,b.Year+1));
            Must10(v.Used==v.Limit(b.Year) && v.Exception==cost && cost>0 && e.Deferred==cost && Carry88(t,b.Year+1)>0,"cap");
            string path=Path.Combine(dest,"cap.xml");
            Saves.Write(this,path);
            var reloaded=Saves.Read(path);
            var check=reloaded.Book82(t).Emergency88;
            Must10(check.Deferred==cost && check.Calls.Single(c=>c.Exception).Id==call.Id &&
                check.UsedLast && reloaded.Count82(t,b.Year).Exception==cost,"call reload");
            Day=injured.ReturnDay;ResetCalls88(b,false);
            Must10(!e.Calls.Any() && Subs82(t).Any(p=>p.Id==call.Id),"automatic return");
            long carry=Carry88(t,b.Year+1);
            RenewEmergency88(b,b.Year+1);b.Year++;
            Must10(b.Emergency88.Carry==carry && b.Emergency88.Deferred==0 &&
                Count82(t,b.Year).Limit(b.Year)==NhlRules82.Upper(b.Year)-carry,"season rollover");
        }
    }
}
